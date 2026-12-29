using UnityEngine;

namespace Altaius.Demo02.UI
{
    // The two authored table views look at the same paperwork from opposite ends.
    // Keep the printed side legible without moving the papers or their contact anchors.
    [DisallowMultipleComponent, DefaultExecutionOrder(105)]
    public sealed class TableReadingDirection : MonoBehaviour
    {
        public Camera View;
        public TextMesh[] Print;
        public bool CentreOnSheet;
        Quaternion[] authored;
        Vector3[] offsets;
        bool reverse;
        void Awake()
        {
            authored=new Quaternion[Print.Length];
            offsets=new Vector3[Print.Length];
            for(int i=0;i<Print.Length;i++)if(Print[i])
            {
                authored[i]=Print[i].transform.localRotation;
                offsets[i]=Print[i].transform.localPosition;
            }
        }
        void LateUpdate()
        {
            if(!View||!View.isActiveAndEnabled)return;
            float side=Vector3.Dot(View.transform.up,transform.forward);
            if(Mathf.Abs(side)>.16f && reverse!=(side<0))Face(side<0);
        }
        void OnDisable(){if(reverse)Face(false);}
        void Face(bool flip)
        {
            reverse=flip;
            for(int i=0;i<Print.Length;i++)if(Print[i])
            {
                var t=Print[i].transform;
                t.localRotation=flip?authored[i]*Quaternion.Euler(0,0,180):authored[i];
                if(CentreOnSheet)
                {
                    var p=offsets[i];
                    t.localPosition=flip?new Vector3(-p.x,p.y,-p.z):p;
                }
            }
        }
    }
}
