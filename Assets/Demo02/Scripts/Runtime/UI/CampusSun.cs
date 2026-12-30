using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

namespace Altaius.Demo02.UI
{
    // A fixed sun and bounded campus let all cameras share a stable light-space grid.
    // Cache only the depth of rigid scenery. Moving geometry uses the original
    // material's ShadowCaster pass with the same wind, pose and normal bias.
    public sealed class CampusSun : ScriptableRendererFeature
    {
        [Range(60,100)] public float Span = 80;
        public int Resolution = 4096;
        SunPass pass;

        // Rebuild the depth cache on the next camera render after an authored edit.
        public void Invalidate() => pass?.Release();

        public override void Create()
        {
            pass?.Release();
            pass = new SunPass {renderPassEvent=RenderPassEvent.BeforeRenderingOpaques};
        }
        protected override void Dispose(bool disposing) => pass?.Release();
        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data)
        {
            if(!Application.isPlaying){if(pass!=null && pass.Allocated)pass.Release();return;}
            var camera=data.cameraData.camera;
            if(camera.cameraType!=CameraType.Game ||
               camera.gameObject.scene.name!="BeforeYouPublish_Campus" || !camera.TryGetComponent<Gameplay.CampusCamera>(out _) ||
               !data.shadowData.supportsMainLightShadows || data.lightData.mainLightIndex<0 ||
               !SystemInfo.supportsShadows || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Shadowmap) ||
               Resolution<2048 || SystemInfo.maxTextureSize<Resolution || !SystemInfo.usesReversedZBuffer ||
               (SystemInfo.copyTextureSupport & CopyTextureSupport.Basic)==0 ||
               GraphicsSettings.GetRenderPipelineSettings<RenderGraphSettings>()?.enableRenderCompatibilityMode!=false) return;
            var sun=data.lightData.visibleLights[data.lightData.mainLightIndex].light;
            if(!sun || sun!=RenderSettings.sun || sun.type!=LightType.Directional || sun.shadows!=LightShadows.Soft) return;
            if(!pass.Prepare(camera,sun,Span,Resolution))return;
            data.shadowData.supportsMainLightShadows=false;
            renderer.EnqueuePass(pass);
        }

        sealed class SunPass:ScriptableRenderPass
        {
            sealed class Job { public SunPass owner; public Matrix4x4 view,proj; public Rect rect; }
            readonly struct Caster
            {
                readonly Renderer part;
                readonly int sub,slot;
                readonly Material material;
                readonly bool windOnly;
                readonly Bounds reach;
                public Caster(Renderer r, Material m, int i, int p, bool sway, Vector3 ray)
                {
                    part=r;material=m;sub=i;slot=p;
                    // Only fixed-root planting is eligible. The possible shadow
                    // extends downsun to below the lowest campus receiver. Include
                    // extra room for the full gust, caster bias and filter taps.
                    windOnly=sway && ray.y<-.05f;
                    var bounds=r.bounds;
                    if(windOnly)
                    {
                        var distance=Mathf.Max(0,(bounds.max.y+1f)/-ray.y);
                        var end=bounds.center+ray*distance;
                        bounds.Encapsulate(new Bounds(end,bounds.size));
                        bounds.Expand(.65f);
                    }
                    reach=bounds;
                }
                public bool MayReach(Plane[] planes) => !windOnly || GeometryUtility.TestPlanesAABB(planes,reach);
                public static int Compare(Caster a,Caster b)
                {
                    int delta=a.material.shader.GetInstanceID().CompareTo(b.material.shader.GetInstanceID());
                    return delta!=0?delta:a.material.GetInstanceID().CompareTo(b.material.GetInstanceID());
                }
                public void Draw(CommandBuffer cmd)
                {
                    if(part && part.enabled && !part.forceRenderingOff && part.gameObject.activeInHierarchy && material)
                        cmd.DrawRenderer(part,material,sub,slot);
                }
            }
            readonly CampusOpening opening=new CampusOpening();
            readonly List<Caster> rigid=new List<Caster>(2200),live=new List<Caster>(600);
            readonly List<Caster> visible=new List<Caster>(480);
            readonly Plane[] planes=new Plane[6];
            Matrix4x4 lastView;
            readonly Matrix4x4[] matrices=new Matrix4x4[5];
            RenderTexture stone,full;
            Matrix4x4 view,projection;
            Light sun;
            Camera owner;
            Transform laneRoot;
            int laneCount;
            int layers;
            float lightBias,normalBias;
            float span;
            int size;
            Quaternion angle;
            bool bake;
            public bool Allocated => stone!=null;
            static RenderTexture NewDepth(int n,string name)
            {
                var r=new RenderTexture(n,n,16,RenderTextureFormat.Shadowmap,RenderTextureReadWrite.Linear)
                {name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
                r.Create();
                return r;
            }
            public void Release()
            {
                opening.Release();
                if(stone){stone.Release();CoreUtils.Destroy(stone);}
                if(full){full.Release();CoreUtils.Destroy(full);}
                stone=full=null;rigid.Clear();live.Clear();visible.Clear();lastView=default;owner=null;laneRoot=null;sun=null;
            }
            public bool Prepare(Camera cam,Light light,float width,int n)
            {
                var rp=UniversalRenderPipeline.asset;
                int mask=cam.cullingMask & light.cullingMask;
                if(owner==cam && layers==mask && lightBias==rp.shadowDepthBias && normalBias==rp.shadowNormalBias &&
                   (!laneRoot||laneRoot.childCount==laneCount) && sun==light && angle==light.transform.rotation && span==width &&
                   size==n && stone && full && stone.IsCreated() && full.IsCreated())return true;
                Release();
                layers=mask;lightBias=rp.shadowDepthBias;normalBias=rp.shadowNormalBias;
                size=n;span=width;angle=light.transform.rotation;owner=cam;sun=light;
                stone=NewDepth(n,"Campus static sunlight");
                full=NewDepth(n,"Campus live sunlight");
                if(!stone.IsCreated() || !full.IsCreated()){Release();return false;}
                var centre=new Vector3(0,3,0);
                view=Matrix4x4.Scale(new Vector3(1,1,-1))*Matrix4x4.TRS(centre-light.transform.forward*80,angle,Vector3.one).inverse;
                projection=Matrix4x4.Ortho(-span/2,span/2,-span/2,span/2,.1f,160);
                var sample=projection;
                if(SystemInfo.usesReversedZBuffer)sample.SetRow(2,-sample.GetRow(2));
                var uv=Matrix4x4.TRS(Vector3.one*.5f,Quaternion.identity,Vector3.one*.5f);
                for(int j=0;j<5;j++)matrices[j]=uv*sample*view;
                var movers=new HashSet<Transform>();
                var roots=cam.gameObject.scene.GetRootGameObjects();
                PresentationView ui=null;
                foreach(var root in roots)
                {
                    if(!ui)ui=root.GetComponentInChildren<PresentationView>(true);
                    foreach(var desk in root.GetComponentsInChildren<Gameplay.CampusExperimentProjection>(true))
                    {
                        laneRoot=desk.AdditionalLaneRoot;
                        laneCount=laneRoot?laneRoot.childCount:0;
                        if(laneRoot)movers.Add(laneRoot);
                        if(desk.ExpandedLaneRoot)movers.Add(desk.ExpandedLaneRoot);
                        foreach(var lane in desk.AuthoredLanes)if(lane)movers.Add(lane.transform);
                    }
                    foreach(var openingSet in root.GetComponentsInChildren<OpeningTableau>(true))
                        movers.Add(openingSet.transform);
                    foreach(var air in root.GetComponentsInChildren<CourtAir>(true))
                        foreach(var flag in air.Standards)if(flag)movers.Add(flag);
                    // The release cabinet is driven by the receipt projection,
                    // so the moving door has no Animator in its hierarchy.
                    foreach(var cabinet in root.GetComponentsInChildren<PublicationCabinetProjection>(true))
                        if(cabinet.Hinge)movers.Add(cabinet.Hinge);
                    foreach(var cast in root.GetComponentsInChildren<NpcInteractionDirector>(true))
                        {
                            if(cast.Packet)movers.Add(cast.Packet);
                            if(cast.PacketCover)movers.Add(cast.PacketCover);
                        }
                    foreach(var student in root.GetComponentsInChildren<CampusContactDirector>(true))
                        foreach(var b in student.Bindings)if(b.Prop)movers.Add(b.Prop);
                }
                foreach(var root in roots)
                foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if(!(r is MeshRenderer || r is SkinnedMeshRenderer) || r.shadowCastingMode==ShadowCastingMode.Off ||
                       ((1<<r.gameObject.layer)&mask)==0)continue;
                    bool moving=r is SkinnedMeshRenderer || r.GetComponentInParent<Animator>(true);
                    for(var t=r.transform;t&&!moving;t=t.parent)moving=movers.Contains(t);
                    // Exclude the dormant source variants, but retain initially hidden
                    // task pages, animated props and criteria that can appear in play.
                    if(!moving && (!r.enabled || !r.gameObject.activeInHierarchy))continue;
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)
                    {
                        var m=mats[i];if(!m)continue;
                        int slot=m.FindPass("ShadowCaster");
                        bool wind=m.shader.name=="Altaius/Demo02/College grove" && m.GetFloat("_Bark")<.5f;
                        if(!moving && mats.Length==1 && r is MeshRenderer mesh)
                            opening.Register(mesh,m,wind);
                        if(slot<0)continue;
                        (moving||wind?live:rigid).Add(new Caster(r,m,i,slot,wind&&!moving,light.transform.forward));
                    }
                }
                opening.Arm(cam,ui,light.transform.forward);
                rigid.Sort(Caster.Compare);
                live.Sort(Caster.Compare);
                bake=true;
                return true;
            }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
            {
                var camera=frame.Get<UniversalCameraData>();
                var vp=camera.camera.cullingMatrix;
                if(!lastView.Equals(vp))
                {
                    lastView=vp;
                    GeometryUtility.CalculateFrustumPlanes(vp,planes);
                    visible.Clear();
                    foreach(var caster in live)if(caster.MayReach(planes))visible.Add(caster);
                }
                using(var builder=graph.AddUnsafePass<Job>("College sunlight",out var job))
                {
                    job.owner=this;job.view=camera.GetViewMatrix();job.proj=camera.GetProjectionMatrix();
                    job.rect=camera.camera.pixelRect;
                    builder.AllowGlobalStateModification(true);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (Job data,UnsafeGraphContext context)=>
                        data.owner.Render(CommandBufferHelpers.GetNativeCommandBuffer(context.cmd),data));
                }
            }
            void Render(CommandBuffer cmd,Job job)
            {
                cmd.DisableShaderKeyword("_CASTING_PUNCTUAL_LIGHT_SHADOW");
                cmd.SetGlobalVector("_LightDirection",-sun.transform.forward);
                var texel=span/size;
                cmd.SetGlobalVector("_ShadowBias",new Vector4(-lightBias*texel*3.5f,-normalBias*texel*3.5f,(float)LightType.Directional,0));
                cmd.SetGlobalDepthBias(1,2.5f);
                cmd.SetViewProjectionMatrices(view,projection);
                if(bake)
                {
                    cmd.SetRenderTarget(stone);
                    cmd.ClearRenderTarget(true,false,Color.clear);
                    foreach(var item in rigid)item.Draw(cmd);
                    bake=false;
                }
                cmd.CopyTexture(stone,full);
                cmd.SetRenderTarget(full,RenderBufferLoadAction.Load,RenderBufferStoreAction.Store);
                foreach(var item in visible)item.Draw(cmd);
                cmd.SetGlobalDepthBias(0,0);
                cmd.SetViewProjectionMatrices(job.view,job.proj);
                cmd.SetViewport(job.rect);
                cmd.SetGlobalMatrixArray("_MainLightWorldToShadow",matrices);
                cmd.SetGlobalTexture("_MainLightShadowmapTexture",full);
                float half=.5f/size;
                cmd.SetGlobalVector("_MainLightShadowmapSize",new Vector4(1f/size,1f/size,size,size));
                cmd.SetGlobalVector("_MainLightShadowOffset0",new Vector4(-half,-half,half,-half));
                cmd.SetGlobalVector("_MainLightShadowOffset1",new Vector4(-half,half,half,half));
                var rp=UniversalRenderPipeline.asset;
                float far=rp.shadowDistance*rp.shadowDistance;
                float edge=1-rp.cascadeBorder;float near=far*edge*edge;
                float fade=1/Mathf.Max(.001f,far-near);
                cmd.SetGlobalVector("_MainLightShadowParams",new Vector4(sun.shadowStrength,3,fade,-near*fade));
                cmd.DisableShaderKeyword("_MAIN_LIGHT_SHADOWS_CASCADE");
                cmd.EnableShaderKeyword("_MAIN_LIGHT_SHADOWS");
                cmd.EnableShaderKeyword("_SHADOWS_SOFT");
            }
        }
    }
}
