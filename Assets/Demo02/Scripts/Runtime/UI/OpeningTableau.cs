using UnityEngine;

namespace Altaius.Demo02.UI
{
    // All geometry and the camera mark are authored in the opening prefab.
    // Only chest and neck rotate. The hands and book share the same parent
    // chain and the lower body never receives a movement or animation delta.
    [DefaultExecutionOrder(86), DisallowMultipleComponent]
    public sealed class OpeningTableau : MonoBehaviour
    {
        public Transform View, Scholar, Arcade, Chest, Neck, Pennant;
        public FacultyLightStudy Face;
        [Range(22,60)] public float FieldOfView=32;
        [Range(0,1)] public float Gesture=1;
        [Range(0,1)] public float TipSway=.86f;
        SkinnedMeshRenderer locks;
        int nearTips=-1,farTips=-1;
        void BindTips()
        {
            locks=Face.Actor as SkinnedMeshRenderer;
            var hair=locks?locks.sharedMesh:null;
            nearTips=hair?hair.GetBlendShapeIndex("Breeze near ends"):-1;
            farTips=hair?hair.GetBlendShapeIndex("Breeze far ends"):-1;
        }
        void SetTips(float near,float far)
        {
            if(!locks)return;
            if(nearTips>=0)locks.SetBlendShapeWeight(nearTips,near*TipSway*100);
            if(farTips>=0)locks.SetBlendShapeWeight(farTips,far*TipSway*100);
        }
        PresentationView ui;
        Camera lens;
        Quaternion chest, neck, pennant;
        Vector3 scholar, arcade;
        float clock, nextBlink, blinkAge, aspect;
        int blink;
        bool active;
        [Header("Late sunlight")]
        public Vector3 SunRay=new Vector3(.38f,-.44f,1);
        public Color SunColour=new Color(1,.813f,.607f);
        [Range(0,8)] public float SunPower=4.5f;
        Light key;
        Color previousColour;
        Quaternion previousAngle;
        float previousPower;
        static readonly int Beam=Shader.PropertyToID("_ArcadeSun");
        Vector4 previousBeam;

        void Afternoon()
        {
            key=RenderSettings.sun;
            previousBeam=Shader.GetGlobalVector(Beam);
            if(!key || SunRay.sqrMagnitude<.01f){key=null;return;}
            previousColour=key.color;previousAngle=key.transform.rotation;previousPower=key.intensity;
            key.color=SunColour;key.intensity=SunPower;
            key.transform.rotation=Quaternion.LookRotation(SunRay.normalized);
            var source=-SunRay.normalized;
            Shader.SetGlobalVector(Beam,new Vector4(source.x,source.y,source.z,1));
        }
        void RestoreDaylight()
        {
            Shader.SetGlobalVector(Beam,previousBeam);
            if(key)
            {
                key.transform.rotation=previousAngle;key.color=previousColour;key.intensity=previousPower;
                key=null;
            }
        }
        void OnDisable()
        {
            if(active)RestoreDaylight();
        }
        public void Present(Camera cameraRig, PresentationView owner)
        {
            if(active)return;
            ui=owner; lens=cameraRig;
            scholar=Scholar.position; arcade=Arcade.position;
            chest=Chest.localRotation; neck=Neck.localRotation; pennant=Pennant.localRotation;
            lens.transform.SetPositionAndRotation(View.position,View.rotation);
            lens.fieldOfView=FieldOfView;
            lens.ResetProjectionMatrix();
            active=true;aspect=0;
            BindTips();
            clock=0;nextBlink=1.78f;blinkAge=1;blink=0;
            gameObject.SetActive(true);
            Afternoon();
            Frame();
        }
        void Frame()
        {
            if(!lens || Mathf.Approximately(aspect,lens.aspect))return;
            aspect=lens.aspect;
            // Preserve the authored horizontal anchors across aspect ratios.
            float extra=(aspect-16f/9)*Mathf.Tan(FieldOfView*Mathf.Deg2Rad*.5f);
            var right=View.right;
            Scholar.position=scholar+right*(extra*.648f*Vector3.Dot(scholar-View.position,View.forward));
            Arcade.position=arcade-right*(extra*.538f*Vector3.Dot(arcade-View.position,View.forward));
        }
        void LateUpdate()
        {
            if(!active)return;
            Frame();
            if(!ui || ui.Applied?.ReducedMotion==true)
            {
                // Keep the exact pose and phase. Complete an eyelid closure
                // already in progress so the eyes never stay shut on pause.
                if(blinkAge<.224f)
                {
                    blinkAge=Mathf.Max(blinkAge,.088f)+Mathf.Min(Time.unscaledDeltaTime,.1f);
                    Face.Blink=Mathf.Min(Face.Blink,Gesture*Mathf.SmoothStep(0,1,(.224f-blinkAge)/.136f));
                }
                return;
            }
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            clock+=dt;blinkAge+=dt;
            if(clock>=nextBlink)
            {
                blinkAge=0;
                nextBlink=clock+3.75f+1.34f*Mathf.Sin(2.4f*++blink);
            }
            float t=clock;
            float breath=Mathf.Sin(1.46f*t+.23f*Mathf.Sin(.8f*t));
            float look=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.10f,.85f,Mathf.Sin(.53f*t-1.5f)+.21f*Mathf.Sin(.85f*t)));
            // A glance across the courtyard and a slower return to the archive.
            Chest.localRotation=chest*Quaternion.Euler(Gesture*(-.88f*breath+.45f*look),0,0);
            Neck.localRotation=neck*Quaternion.Euler(Gesture*(.62f*breath+3.6f*look),
                Gesture*(1.65f*Mathf.Sin(t*.68f)-9.7f*look),Gesture*(.45f*Mathf.Sin(t*.95f)-1.32f*look));
            float gust=2.86f*Mathf.Sin(1.27f*t)+1.28f*Mathf.Sin(2.41f*t+.25f)+.55f*Mathf.Sin(4.79f*t);
            Pennant.localRotation=pennant*Quaternion.Euler(gust,0,.23f*gust);
            // The ends trail the pennant by a fraction of a second. Only
            // the loose lower locks are weighted in the two authored shapes.
            float drift=.49f*Mathf.Sin(1.27f*t-.18f)+.22f*Mathf.Sin(2.41f*t+.02f);
            float pulse=.16f+.10f*Mathf.Sin(.73f*t);
            SetTips(drift+pulse*Mathf.Sin(3.68f*t+.55f),
                    .81f*drift+pulse*Mathf.Sin(3.21f*t-.86f));
            Face.Blink=Gesture*Mathf.SmoothStep(0,1,Mathf.Min(blinkAge/.088f,(.224f-blinkAge)/.136f));
        }
        void Rest()
        {
            Chest.localRotation=chest; Neck.localRotation=neck;
            Pennant.localRotation=pennant; Face.Blink=0;SetTips(0,0);
        }
        public void Dismiss()
        {
            if(!active)return;
            active=false;Rest();RestoreDaylight();
            Scholar.position=scholar; Arcade.position=arcade;
            gameObject.SetActive(false);
            lens=null;ui=null;
        }
    }
}
