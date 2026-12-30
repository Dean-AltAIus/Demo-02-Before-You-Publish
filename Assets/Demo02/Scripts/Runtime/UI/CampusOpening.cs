using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Altaius.Demo02.UI
{
    // A single remembered opening view. Cull triangles within large meshes
    // after the complete rigid shadow map has been rendered. The original
    // assets, renderer bounds, vertex streams and triangle order are retained.
    sealed class CampusOpening
    {
        sealed class Part
        {
            public MeshFilter filter;
            public Mesh original, clipped;
            public MeshRenderer renderer;
            public Matrix4x4 matrix;
            public bool wind, oneSided;
        }

        readonly List<Part> candidates=new List<Part>();
        readonly List<Part> ready=new List<Part>();
        readonly Plane[] planes=new Plane[6];
        Matrix4x4 view;
        Camera owner;
        PresentationView ui;
        Vector3 ray;
        int next, steady, mask, away;
        bool applied;

        public void Register(MeshRenderer renderer, Material material, bool wind)
        {
            if(renderer.isPartOfStaticBatch || renderer.forceRenderingOff || renderer.HasPropertyBlock() ||
               !renderer.TryGetComponent<MeshFilter>(out var filter))return;
            var mesh=filter.sharedMesh;
            if(!mesh || !mesh.isReadable || mesh.vertexBufferCount!=1 || mesh.GetVertexBufferStride(0)%4!=0 || mesh.subMeshCount!=1 || mesh.vertexCount<1050 ||
               mesh.vertexCount>65535 || mesh.GetTopology(0)!=MeshTopology.Triangles || mesh.GetIndexCount(0)>300000)return;
            string shader=material.shader.name;
            bool planting=shader=="Altaius/Demo02/College grove";
            if(!planting && shader!="Altaius/Demo02/College surfaces" && shader!="Altaius/Demo02/Worn flags" &&
               shader!="Altaius/Demo02/Cumulus" && shader!="Altaius/Demo02/Polished oak" &&
               shader!="Universal Render Pipeline/Lit")return;
            if(renderer.GetComponentInParent<Gameplay.CampusExperimentProjection>())return;
            candidates.Add(new Part{filter=filter,renderer=renderer,original=mesh,wind=wind,
                oneSided=!planting && material.HasProperty("_Cull") && material.GetFloat("_Cull")==2});
        }

        public void Arm(Camera camera,PresentationView presentation,Vector3 sunlight)
        {
            if(!presentation || candidates.Count==0 || sunlight.y>=-.05f ||
               SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D11)return;
            owner=camera;ui=presentation;ray=sunlight;mask=camera.cullingMask;
            candidates.Sort((a,b)=>b.original.vertexCount.CompareTo(a.original.vertexCount));
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;
        }

        public void Restore()
        {
            if(!applied)return;
            foreach(var p in ready)
                if(p.filter && p.filter.sharedMesh==p.clipped)p.filter.sharedMesh=p.original;
            applied=false;
        }

        void DropCopies()
        {
            Restore();
            foreach(var p in ready){CoreUtils.Destroy(p.clipped);p.clipped=null;}
            ready.Clear();next=steady=away=0;
        }

        public void Release()
        {
            RenderPipelineManager.beginCameraRendering-=BeforeCamera;
            DropCopies();
            candidates.Clear();owner=null;ui=null;
        }

        void BeforeCamera(ScriptableRenderContext context,Camera camera)
        {
            // A separate portrait camera never sees any campus layers.
            if((camera.cullingMask&mask)==0)return;
            if(camera!=owner || !owner || !Application.isPlaying || camera.stereoEnabled ||
               camera.orthographic || camera.cullingMask!=mask || !ui)
            {Restore();return;}

            var vp=camera.cullingMatrix;
            if(steady<12)
            {
                if(ui.SurfaceId!="title" || camera.targetTexture)return;
                if(!view.Equals(vp)){view=vp;steady=0;}
                if(++steady<12)return;
                GeometryUtility.CalculateFrustumPlanes(view,planes);
            }
            if(!view.Equals(vp))
            {
                Restore();
                if(++away>=8)DropCopies();
                return;
            }
            away=0;
            if(!applied)
            {
                foreach(var part in ready)
                    if(part.filter && part.filter.sharedMesh==part.original &&
                       part.matrix.Equals(part.renderer.localToWorldMatrix))
                        part.filter.sharedMesh=part.clipped;
                applied=true;
            }
            if(next>=candidates.Count)return;
            // Spread the one-time preparation over idle menu frames. A
            // practice start or camera move never has to wait for the batch.
            if(ui.SurfaceId!="title")return;
            double deadline=Time.realtimeSinceStartupAsDouble+.0008;
            do
            {
                var p=candidates[next++];
                if(!p.filter || !p.renderer || p.filter.sharedMesh!=p.original ||
                   !GeometryUtility.TestPlanesAABB(planes,p.renderer.bounds))continue;
                p.matrix=p.renderer.localToWorldMatrix;
                var mesh=Clip(p,camera.transform.position);
                if(!mesh)continue;
                p.clipped=mesh;
                ready.Add(p);
                p.filter.sharedMesh=mesh;
            }while(next<candidates.Count && Time.realtimeSinceStartupAsDouble<deadline);
        }

        Mesh Clip(Part part,Vector3 eye)
        {
            var src=part.original;
            int count=(int)src.GetIndexCount(0);
            using var data=Mesh.AcquireReadOnlyMeshData(src);
            using var vertices=new NativeArray<Vector3>(src.vertexCount,Allocator.TempJob,NativeArrayOptions.UninitializedMemory);
            using var indices=new NativeArray<int>(count,Allocator.TempJob,NativeArrayOptions.UninitializedMemory);
            using var excluded=new NativeArray<byte>(vertices.Length,Allocator.TempJob,NativeArrayOptions.UninitializedMemory);
            using var sides=new NativeArray<Plane>(planes,Allocator.TempJob);
            using var result=new NativeArray<int>(2,Allocator.TempJob);
            using var map=new NativeArray<int>(vertices.Length,Allocator.TempJob);
            data[0].GetVertices(vertices);
            data[0].GetIndices(indices,0);
            new Filter{points=vertices,triangles=indices,outside=excluded,planes=sides,kept=result,remap=map,
                matrix=part.matrix,observer=part.matrix.inverse.MultiplyPoint3x4(eye),sun=ray,
                sway=part.wind,back=part.oneSided && part.matrix.determinant>0}.Run();
            int n=result[0];
            if(n==0 || count-n<180 || n>.8f*count)return null;
            // Keep only referenced vertices. Copy whole records so normals,
            // material masks and UV seams remain bit-identical.
            var output=Mesh.AllocateWritableMeshData(1);
            try
            {
                var dst=output[0];
                dst.SetVertexBufferParams(result[1],src.GetVertexAttributes());
                dst.SetIndexBufferParams(n,IndexFormat.UInt16);
                new Pack{remap=map,source=data[0].GetVertexData<uint>(),packed=dst.GetVertexData<uint>(),
                    words=src.GetVertexBufferStride(0)/4}.Run();
                // The two output streams share one MeshData safety handle.
                new IndexPack{remap=map,indices=indices,destination=dst.GetIndexData<ushort>()}.Run();
                dst.subMeshCount=1;
                dst.SetSubMesh(0,new SubMeshDescriptor(0,n){bounds=src.bounds,vertexCount=result[1]},MeshUpdateFlags.DontRecalculateBounds);
            }
            catch
            {
                output.Dispose();
                throw;
            }
            var copy=new Mesh{name=src.name+" (opening)",hideFlags=HideFlags.HideAndDontSave};
            Mesh.ApplyAndDisposeWritableMeshData(output,copy,MeshUpdateFlags.DontRecalculateBounds);
            copy.bounds=src.bounds;
            copy.UploadMeshData(true);
            return copy;
        }

        [BurstCompile]
        struct Pack:IJob
        {
            [ReadOnly] public NativeArray<uint> source;
            [ReadOnly] public NativeArray<int> remap;
            [WriteOnly] public NativeArray<uint> packed;
            public int words;
            public void Execute()
            {
                for(int i=0;i<remap.Length;i++)
                {
                    int target=remap[i]-1;
                    if(target<0)continue;
                    for(int j=0;j<words;j++)packed[target*words+j]=source[i*words+j];
                }
            }
        }

        [BurstCompile]
        struct IndexPack:IJob
        {
            [ReadOnly] public NativeArray<int> remap,indices;
            [WriteOnly] public NativeArray<ushort> destination;
            public void Execute()
            {
                for(int k=0;k<destination.Length;k++)destination[k]=(ushort)(remap[indices[k]]-1);
            }
        }

        [BurstCompile]
        struct Filter:IJob
        {
            [ReadOnly] public NativeArray<Vector3> points;
            [ReadOnly] public NativeArray<Plane> planes;
            public NativeArray<int> triangles,kept,remap;
            public NativeArray<byte> outside;
            public Matrix4x4 matrix;
            public Vector3 observer,sun;
            public bool sway,back;
            public void Execute()
            {
                for(int i=0;i<points.Length;i++)
                {
                    var start=matrix.MultiplyPoint3x4(points[i]);
                    // A leaf outside the eye frustum can still cast a moving
                    // shadow. Test the whole ray down to below the lowest
                    // receiver, with slack for wind, caster bias and filtering.
                    var end=sway?start+sun*Mathf.Max(0,(start.y+1)/-sun.y):start;
                    byte bits=0;
                    for(int k=0;k<6;k++)
                    {
                        var plane=planes[k];
                        if(plane.GetDistanceToPoint(start)<-.4f && plane.GetDistanceToPoint(end)<-.4f)
                            bits|=(byte)(1<<k);
                    }
                    outside[i]=bits;
                }
                int n=0;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    if((outside[a]&outside[b]&outside[c])!=0)continue;
                    if(back)
                    {
                        var normal=Vector3.Cross(points[b]-points[a],points[c]-points[a]);
                        if(Vector3.Dot(normal,observer-points[a])<-.0003f*normal.magnitude)continue;
                    }
                    triangles[n++]=a;triangles[n++]=b;triangles[n++]=c;
                }
                int used=0;
                for(int i=0;i<n;i++)if(remap[triangles[i]]==0)remap[triangles[i]]=++used;
                kept[0]=n;kept[1]=used;
            }
        }
    }
}
