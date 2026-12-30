using UnityEngine;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    [DisallowMultipleComponent]
    public sealed class TitleFalloff : BaseMeshEffect
    {
        [Range(0,1)] public float Inner=.42f;
        public override void ModifyMesh(VertexHelper mesh)
        {
            if(!IsActive())return;
            var r=graphic.GetPixelAdjustedRect();
            mesh.Clear();
            for(int row=0;row<=14;row++)
            for(int i=0;i<=32;i++)
            {
                float t=i/32f,x=r.xMin+r.width*t,v=row/14f;
                var tint=graphic.color;
                float edge=Mathf.Abs(v-.5f)*2;
                float falloff=Mathf.SmoothStep(0,1,Mathf.InverseLerp(Mathf.Lerp(.57f,.79f,Inner),1,t));
                tint=new Color(.038f,.029f,.031f,(.882f+.075f*edge*edge)*(1-falloff));
                mesh.AddVert(new Vector3(x,r.yMin+r.height*v,0),tint,Vector2.zero);
                if(i==0||row==0)continue;
                int a=row*33+i;
                mesh.AddTriangle(a-34,a-1,a);mesh.AddTriangle(a-34,a,a-33);
            }
        }
    }
}
