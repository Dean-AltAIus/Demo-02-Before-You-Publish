using UnityEngine;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    // Text keeps its own font atlas, layout and accessible string. Work from
    // that exact glyph mesh to form the lip of the lettering and its shadow.
    [RequireComponent(typeof(Text)),DisallowMultipleComponent]
    public sealed class TitleLettering : BaseMeshEffect
    {
        public bool Gilt;
        public NativeTitleOrnament TitleRelief;
        [Range(0,3)] public float Depth=1;
        readonly System.Collections.Generic.List<UIVertex> glyphs=new System.Collections.Generic.List<UIVertex>();
        public override void ModifyMesh(VertexHelper helper)
        {
            if(!IsActive()||helper.currentVertCount==0)return;
            if (TitleRelief && TitleRelief.ShowsInscription) { helper.Clear(); return; }
            glyphs.Clear();
            helper.GetUIVertexStream(glyphs);
            int n=glyphs.Count;
            float min=float.MaxValue,max=float.MinValue;
            for(int i=0;i<n;i++)
            {
                float y=glyphs[i].position.y;
                min=Mathf.Min(min,y); max=Mathf.Max(max,y);
            }
            int layers=Gilt?3:1;
            for(int k=0;k<layers;k++)
            for(int i=0;i<n;i++)glyphs.Add(glyphs[i]);
            for(int k=0;k<=layers;k++)
            for(int i=0;i<n;i++)
            {
                var v=glyphs[n*k+i];
                float t=Mathf.InverseLerp(min,max,v.position.y);
                float alpha=v.color.a/255f;
                if(k==0)
                {
                    v.position+=Depth*new Vector3(1.2f,-3.7f,1);
                    v.color=new Color(.058f,.026f,.013f,alpha*.87f);
                }
                else if(Gilt)
                {
                    if(k==1){v.position.y-=2.6f*Depth;v.color=new Color(.47f,.237f,.07f,alpha);}
                    if(k==2){v.position.y+=1.15f*Depth;v.color=new Color(1,.982f,.817f,alpha);}
                    if(k==3)v.color=Color.Lerp(new Color(1,.696f,.309f,alpha),new Color(1,.944f,.728f,alpha),t);
                    v.position.z-=.35f*k*Depth;
                }
                glyphs[n*k+i]=v;
            }
            helper.Clear();helper.AddUIVertexTriangleStream(glyphs);
        }
    }
}
