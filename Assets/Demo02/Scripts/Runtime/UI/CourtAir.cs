using UnityEngine;

namespace Altaius.Demo02.UI
{
    // An unscaled weather clock keeps the live courtyard moving through the
    // title. It never supplies time to simulation, input or assessment.
    [DefaultExecutionOrder(90), DisallowMultipleComponent]
    public sealed class CourtAir : MonoBehaviour
    {
        public PresentationView UI;
        public Transform[] Standards;
        [Range(0,1)] public float Strength=.93f;
        Quaternion[] rest;
        float seconds;
        static readonly int Air=Shader.PropertyToID("_CollegeAir");
        void Awake()
        {
            rest=new Quaternion[Standards.Length];
            for(int i=0;i<rest.Length;i++)rest[i]=Standards[i].localRotation;
        }
        void LateUpdate()
        {
            bool still=!UI || UI.Applied?.ReducedMotion==true;
            // Keep both the flag transforms and the shader phase fixed during
            // reduced motion. Resetting the wind amplitude jerks the canopy.
            if(still || (UI.Lifecycle?.Paused==true && UI.SurfaceId!="title"))return;
            seconds+=Mathf.Min(.1f,Time.unscaledDeltaTime);
            float t=seconds;
            float gust=.68f+.19f*Mathf.Sin(t*.77f)+.13f*Mathf.Sin(t*.411f+1.2f);
            float amplitude=Strength*gust;
            Shader.SetGlobalVector(Air,new Vector4(t,amplitude,0,0));
            for(int i=0;i<rest.Length;i++)
            {
                var flag=Standards[i];
                if(!flag)continue;
                var p=flag.position;
                float wind=t+p.x*.21f-p.z*.29f;
                float sweep=3.8f+5.3f*Mathf.Sin(1.76f*wind)+2.45f*Mathf.Sin(2.83f*wind+.54f*i);
                float ripple=1.35f*Mathf.Sin(4.27f*wind+.7f*i);
                flag.localRotation=rest[i]*Quaternion.Euler((sweep+ripple)*amplitude,0,0);
            }
        }
        void OnDisable()
        {
            Shader.SetGlobalVector(Air,Vector4.zero);
            if(rest!=null)for(int i=0;i<rest.Length;i++)if(Standards[i])Standards[i].localRotation=rest[i];
        }
    }
}
