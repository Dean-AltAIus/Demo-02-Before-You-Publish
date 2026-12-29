using UnityEngine;

namespace Altaius.Demo02.UI
{
    // Material inputs only. Never write to the source mesh, rig or animation.
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(98)]
    public sealed class FacultyLightStudy : MonoBehaviour
    {
        public Transform Head, LeftWrist, RightWrist, LeftFinger, RightFinger, Folio;
        public Renderer Actor, Desktop;
        [Range(0,1)] public float Contact = .86f;
        [Range(0,1)] public float Portrait = 1;
        [Range(0,1)] public float Blink;
        MaterialPropertyBlock block;
        Transform pinBone;
        static readonly int Clasp=Shader.PropertyToID("_FacultyClasp");
        static readonly int Frame = Shader.PropertyToID("_BustFrame");
        static readonly int Detail = Shader.PropertyToID("_BustDetail");
        static readonly int Left = Shader.PropertyToID("_PalmL");
        static readonly int Right = Shader.PropertyToID("_PalmR");
        static readonly int Folder = Shader.PropertyToID("_FolioContact");
        static readonly int Influence = Shader.PropertyToID("_SurfaceContact");

        void OnEnable() => Apply(true);
        void LateUpdate() => Apply(true);
        void OnDisable() => Apply(false);

        Vector4 Hand(Transform wrist, Transform finger, out float strength)
        {
            strength=0;
            if(!wrist || !finger) return Vector4.zero;
            var a=Desktop.transform.InverseTransformPoint(wrist.position);
            var b=Desktop.transform.InverseTransformPoint(finger.position);
            strength=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.043f,.144f,Mathf.Min(a.z,b.z)));
            return new Vector4(a.x,a.y,b.x,b.y);
        }

        void Apply(bool visible)
        {
            block ??= new MaterialPropertyBlock();
            if(Actor && Head)
            {
                Actor.GetPropertyBlock(block);
                block.SetMatrix(Frame,Matrix4x4.TRS(Head.position,Head.rotation,Vector3.one).inverse);
                block.SetVector(Detail,new Vector4(visible?Portrait:0,Blink,0,0));
                if(LeftWrist && RightWrist)
                {
                    if(!pinBone)
                        for(var bone=Head.parent;bone;bone=bone.parent)
                            if(bone.name=="Spine02"){pinBone=bone;break;}
                    if(pinBone)block.SetMatrix(Clasp,pinBone.worldToLocalMatrix);
                }
                Actor.SetPropertyBlock(block);
            }
            if(!Desktop || !Folio) return;
            Desktop.GetPropertyBlock(block);
            block.SetVector(Left,Hand(LeftWrist,LeftFinger,out var a));
            block.SetVector(Right,Hand(RightWrist,RightFinger,out var b));
            var p=Desktop.transform.InverseTransformPoint(Folio.position);
            block.SetVector(Folder,new Vector4(p.x,p.y,.105f,.134f));
            float shadow=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.13f,p.z));
            block.SetVector(Influence,new Vector4(a,b,shadow,visible ? Contact : 0));
            Desktop.SetPropertyBlock(block);
        }
    }
}
