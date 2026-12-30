using UnityEngine;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    public enum NativeFrameKind { Navy, Paper, Button, QuietButton, Input, Tab, Card }
    /// <summary>Editable vector geometry. No reference screenshot, baked lettering or generated screen texture.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NativeFrame : MaskableGraphic
    {
        public NativeFrameKind Kind;
        public bool GoldCorners=true;
        public float Radius=6;
        public Color Navy=new Color(.025f,.11f,.23f);
        public Color Paper=new Color(1f,.963f,.86f);
        public Color Gold=new Color(.88f,.59f,.16f);
        Selectable control;
        bool focused,compact;
        [System.NonSerialized] public bool SelectedTab;
        protected override void OnEnable()
        {
            base.OnEnable();
            if(!transform.parent)return;
            control=transform.parent.GetComponent<Selectable>();
            compact=control && transform.parent.parent &&
                (transform.parent.parent.name=="Campus header" || transform.parent.parent.GetComponent<HorizontalLayoutGroup>());
        }
        void LateUpdate()
        {
            if(lastTitleAction!=TitleAction || lastSelectedTab!=SelectedTab)SetVerticesDirty();
            if(!control)return;
            var events=UnityEngine.EventSystems.EventSystem.current;
            bool selected=events && events.currentSelectedGameObject==control.gameObject && control.IsInteractable();
            if(selected!=focused){focused=selected;SetVerticesDirty();}
        }
        [System.NonSerialized] public int TitleAction=-1;
        int lastTitleAction=-1;
        bool lastSelectedTab;

        static Color C(int rgb,float alpha=1f) =>
            new Color((rgb>>16&255)/255f,(rgb>>8&255)/255f,(rgb&255)/255f,alpha);
        static Rect Inset(Rect r,float p) => new Rect(r.x+p,r.y+p,
            Mathf.Max(0,r.width-2*p),Mathf.Max(0,r.height-2*p));

        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            var r=GetPixelAdjustedRect();
            if(r.width<2||r.height<2)return;
            lastTitleAction=TitleAction;
            lastSelectedTab=SelectedTab;
            bool title=TitleAction>=0 && TitleAction<4;
            bool page=Kind==NativeFrameKind.Paper;
            bool card=Kind==NativeFrameKind.Card;
            bool input=Kind==NativeFrameKind.Input;
            bool night=Kind==NativeFrameKind.Navy;
            bool action=title?TitleAction==0:Kind==NativeFrameKind.Button||SelectedTab;
            bool teal=title?TitleAction==1:Kind==NativeFrameKind.Tab&&!SelectedTab;
            bool ink=title?TitleAction<2:action||teal||night;
            float unit=Mathf.Min(1,r.height/30,r.width/42);
            float k=Mathf.Clamp(Radius+(page||night?3:title?1:0),2,12)*unit;
            var honey=Color.Lerp(Gold,C(0xCEA568),.82f);
            var sun=C(0xFFF1BB);
            var brass=C(0x906436);
            var walnut=C(0x5B4029);
            var paper=Color.Lerp(Paper,C(0xF5E9CF),.84f);
            var foot=r;
            foot.y-=(card||input?1f:2.2f)*unit;
            Plate(m,Inset(foot,-.8f*unit),k+unit,C(0x281B10,.09f),C(0x281B10,.03f),2.5f);
            Plate(m,foot,k,C(0x281B10,.25f),C(0x281B10,.04f),2.3f);
            if(focused)
            {
                Plate(m,Inset(r,-2.35f),k+2.35f,walnut,brass,2.1f);
                Plate(m,Inset(r,-1.75f),k+1.75f,C(0xFFC855),C(0xFFF9CC),1.9f);
            }
            if(card||input)
            {
                Plate(m,r,4*unit,card?C(0xCBB694):C(0x947A59),card?C(0xD9C7AA):C(0xAD9778),1);
                Plate(m,Inset(r,unit),3*unit,input?C(0xFFF9ED):C(0xF6ECD9),
                    input?Color.white:C(0xFFFAEF),0);
                return;
            }

            // Cast rim, rolled gold edge, narrow inner rebate and enamel.
            float rim=unit*(compact&&!title? .82f:1);
            Plate(m,r,k,C(0x513320),C(0x856035),1.5f);
            Plate(m,Inset(r,.85f*rim),k-.6f*rim,brass,sun,1.1f,.2f);
            Plate(m,Inset(r,2*rim),k-1.6f*rim,C(0xBE985B),walnut,.8f);
            Color low,high;
            if(action){low=C(0x0C3829);high=C(0x18714A);}
            else if(teal){low=C(0x0B3334);high=C(0x165456);}
            else if(night){low=Color.Lerp(Navy,C(0x17232C),.83f);high=C(0x253840);}
            else if(page){low=C(0xEFDFBE);high=paper;}
            else if(TitleAction==3){low=C(0xDCCBB3);high=C(0xFFF9F1);}
            else {low=C(0xE5CEA4);high=C(0xFFF8E6);}
            Plate(m,Inset(r,2.7f*rim),k-2*rim,low,high,.48f,ink?.1f:.035f);
            if(title||page||action||teal||GoldCorners)
            {
                float pin=page?5.3f*rim:4.05f*rim;
                Color key=ink?Color.Lerp(honey,low,night?.5f:.26f):Color.Lerp(brass,low,.53f);
                Plate(m,Inset(r,pin),k*.65f,key,Color.Lerp(key,ink?sun:brass,.35f),.26f,.1f);
                Plate(m,Inset(r,pin+.72f*rim),k*.59f,low,high,0,
                    title&&ink?.18f:page?.034f:ink?.063f:.046f);
            }
            if(r.width<26||r.height<15)return;
            if(SelectedTab&&!title)
                Plate(m,new Rect(r.center.x-12*unit,r.yMin+unit,24*unit,2.35f*unit),unit,honey,sun,-.2f);
            bool large=title||page||(!compact&&r.width>=124&&r.height>=30);
            if(title||GoldCorners||action||page)
            {
                float scale=unit*(title?Mathf.Min(r.height/42,1.12f):large?.78f:.49f);
                Color metal=ink?Color.Lerp(honey,sun,.32f):Color.Lerp(brass,honey,.32f);
                for(int i=0;i<4;i++)
                {
                    float dx=(i&1)==0?1:-1,dy=i<2?1:-1;
                    var corner=new Vector2(dx==1?r.xMin:r.xMax,dy==1?r.yMin:r.yMax);
                    Scroll(m,corner,new Vector2(dx,dy)*scale,metal,large);
                }
                if(title||action&&large)
                {
                    for(int i=0;i<2;i++)
                    {
                        var p=new Vector2(i==0?r.xMin+6.8f*scale:r.xMax-6.8f*scale,r.center.y);
                        Gem(m,p,3.15f*scale,3.4f*scale,brass,metal);
                        Gem(m,p,1.65f*scale,1.8f*scale,ink?C(0x174339):walnut,sun);
                    }
                }
            }
            if(night && (name=="Title Leena help" || (transform.parent && transform.parent.name=="Leena persistent offline dock")))
            {
                bool cover=name=="Title Leena help";
                bool fullSize=r.height>80;
                float radius=cover?57:fullSize?49:36;
                var p=new Vector2(r.xMin,r.center.y-(cover&&!fullSize?27:6));
                // Turned brass bezel and inlaid blue enamel sit behind the body,
                // well below the eyes. No mask surrounds the portrait.
                Disc(m,p,radius+3,C(0x36281C),C(0x946439),-.38f);
                Disc(m,p,radius+2,C(0xA07239),C(0xFFE7A1),-.43f);
                Disc(m,p,radius,C(0x0D243A),C(0x113044),-.54f);
                Disc(m,p,radius-3,C(0xA4743D),C(0xFFF0B1),-.58f);
                Disc(m,p,radius-4,C(0x17324A),C(0x257490),-.64f);
                Disc(m,p,radius-7,C(0x0D2335),C(0x123D50),-.69f);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int j=0;j<6;j++)
                    {
                        float a=.53f+j*.176f;
                        var normal=new Vector2(side*Mathf.Sin(a),-Mathf.Cos(a));
                        var leaf=p+normal*(radius+1);
                        var step=new Vector2(side*Mathf.Cos(a),Mathf.Sin(a))*radius*.18f;
                        Vine(m,leaf,leaf+step*.55f,leaf+normal*3+step,leaf+normal*5+step,2.6f,.15f,honey);
                    }
                }
                if(cover&&!fullSize)
                {
                    // The college's open book in miniature.
                    var q=new Vector2(r.xMin+83,r.center.y);
                    for(int side=-1;side<=1;side+=2)
                    {
                        Vector2 P(float x,float y)=>q+new Vector2(x*side,y);
                        for(int kPage=0;kPage<3;kPage++)
                        {
                            float y=kPage*2.9f-5;
                            Vine(m,P(0,y),P(4,y+4),P(9,y+4),P(14,y+3),1.25f,1.1f,kPage==2?sun:honey);
                        }
                        Stroke(m,P(14,-2),P(14,4),1.15f,honey);
                    }
                    Gem(m,q+Vector2.up*10,2.4f,3.6f,C(0x4EB4BF),C(0xBDFFFF));
                    Signet(m,new Vector2(r.xMax-30,r.center.y),.83f,0);
                }
            }
            if(title&&r.width>95&&r.height>24)
                Signet(m,new Vector2(r.xMin+Mathf.Min(41,r.width*.122f),r.center.y),
                    Mathf.Min(1.18f,r.height/39,r.width/240),TitleAction);
        }

        void V(VertexHelper m,Vector2 p,Color c,float z)
            =>m.AddVert(new Vector3(p.x,p.y,z),c*color,Vector2.zero);

        void Quad(VertexHelper m,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color lo,Color hi,float z)
        {
            int n=m.currentVertCount;
            V(m,a,lo,z);V(m,b,hi,z);V(m,c,hi,z);V(m,d,lo,z);
            m.AddTriangle(n,n+1,n+2);m.AddTriangle(n,n+2,n+3);
        }

        // Parallel sections retain the rolled shoulders at every aspect ratio.
        // Each ledge rises towards its centre, keeping the joints continuous.
        void Plate(VertexHelper m,Rect r,float radius,Color bottom,Color top,float depth,float sheen=0)
        {
            if(r.width<=0||r.height<=0)return;
            float k=Mathf.Clamp(radius,0,Mathf.Min(r.width,r.height)*.44f);
            int arcs=k<.01f?0:k<3?3:6;
            int body=sheen>0?6:1;
            int columns=sheen>0?6:1;
            for(int row=0;row<=arcs*2+body;row++)
            {
                float y,side=0;
                if(row<arcs||row>arcs+body)
                {
                    int j=row<arcs?row:2*arcs+body-row;
                    float angle=j*Mathf.PI*.5f/arcs;
                    y=k*(1-Mathf.Cos(angle));
                    side=k*(1-Mathf.Sin(angle));
                    if(row>arcs)y=r.height-y;
                }
                else y=k+(r.height-2*k)*(row-arcs)/body;
                float t=y/r.height;
                Color baseTone=Color.Lerp(bottom,top,t);
                for(int col=0;col<=columns;col++)
                {
                    float u=(float)col/columns;
                    float arch=4*u*(1-u);
                    float shine=arch*Mathf.Pow(t,5)*sheen;
                    var tone=Color.Lerp(baseTone,C(0xFFF0BC),shine);
                    if(sheen>0)tone=Color.Lerp(tone,C(0x392417),(1-arch)*sheen*.61f);
                    int n=m.currentVertCount;
                    V(m,new Vector2(r.x+side+(r.width-2*side)*u,r.y+y),tone,depth-.12f*arch*t*(1-t));
                    if(row>0&&col>0)
                    {
                        int a=n-columns-2;
                        m.AddTriangle(a,n-1,n);m.AddTriangle(a,n,a+1);
                    }
                }
            }
        }

        void Gem(VertexHelper m,Vector2 p,float x,float y,Color low,Color high)
        {
            int n=m.currentVertCount;
            V(m,p-Vector2.right*x,low,-.51f);V(m,p+Vector2.up*y,high,-.51f);
            V(m,p+Vector2.right*x,low,-.51f);V(m,p-Vector2.up*y,low,-.51f);
            V(m,p,high,-1);
            for(int j=0;j<4;j++)m.AddTriangle(n+j,n+(j+1)%4,n+4);
        }
        void Stroke(VertexHelper m,Vector2 a,Vector2 b,float width,Color tone,float z=-.64f)
        {
            Vector2 v=(b-a).normalized;
            Vector2 edge=new Vector2(-v.y,v.x)*(.5f*width);
            Quad(m,a-edge,a+edge,b+edge,b-edge,tone,tone,z);
        }

        void Vine(VertexHelper m,Vector2 a,Vector2 b,Vector2 c,Vector2 d,float start,float end,Color tone)
        {
            for(int i=0;i<=12;i++)
            {
                float t=i/12f,u=1-t;
                Vector2 p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
                Vector2 f=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized;
                Vector2 w=new Vector2(-f.y,f.x)*(.5f*Mathf.Lerp(start,end,t));
                int n=m.currentVertCount;
                V(m,p-w,tone,-.62f);V(m,p+w,Color.Lerp(tone,C(0xFFF4C6),.35f),-.83f);
                if(i>0){m.AddTriangle(n-2,n-1,n+1);m.AddTriangle(n-2,n+1,n);}
            }
        }

        void Scroll(VertexHelper m,Vector2 root,Vector2 span,Color metal,bool large)
        {
            Vector2 P(float x,float y)=>root+Vector2.Scale(span,new Vector2(x,y));
            float s=Mathf.Abs(span.x);
            Vine(m,P(4.2f,16),P(8,14),P(11,8),P(17,4.4f),1.35f*s,.85f*s,metal);
            Vine(m,P(7.1f,12.9f),P(1,7),P(10,3),P(10.2f,7.3f),1.12f*s,1.35f*s,metal);
            Vine(m,P(10.2f,7.3f),P(10.4f,10),P(6.1f,9),P(8,7),1.35f*s,.35f*s,metal);
            if(!large)return;
            Vine(m,P(15,5.6f),P(19,1.4f),P(25.4f,9.5f),P(29,4.3f),1.2f*s,.45f*s,metal);
            Vine(m,P(14.2f,6),P(11.9f,8.6f),P(16.8f,10.7f),P(16.6f,7.3f),1.12f*s,.45f*s,metal);
            Gem(m,P(20,5),1.6f*s,1.1f*s,metal,C(0xFFEDBE));
        }

        void Disc(VertexHelper m,Vector2 p,float radius,Color low,Color high,float z,int teeth=0)
        {
            int steps=teeth==0?(radius>22?72:24):teeth*6;
            int n=m.currentVertCount;
            V(m,p,Color.Lerp(low,high,.52f),z-.18f);
            for(int i=0;i<steps;i++)
            {
                float angle=i*2*Mathf.PI/steps;
                Vector2 normal=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                float r=teeth!=0&&(i%6==2||i%6==3||i%6==4)?1.23f*radius:radius;
                V(m,p+normal*r,Color.Lerp(low,high,.5f+normal.y*.5f),z);
                if(i>0)m.AddTriangle(n,n+i,n+i+1);
            }
            m.AddTriangle(n,n+steps,n+1);
        }

        void Signet(VertexHelper m,Vector2 centre,float s,int action)
        {
            Vector2 P(float x,float y)=>centre+new Vector2(x*s,y*s);
            Rect R(float x,float y,float w,float h)=>new Rect(centre.x+x*s,centre.y+y*s,w*s,h*s);
            Color rich=C(0x704D2D),dark=C(0x4E3422),bronze=C(0xA9814C);
            Color light=C(0xFFF0B3),gilt=C(0xCEA363),shadow=C(0x102D27,.78f);
            if(action==0)
            {
                // Two curved vanes, split barbs, an engraved rachis and a fine nib.
                Vine(m,P(-9,-10.8f),P(-6,1),P(1,3),P(10.5f,12.3f),2.65f*s,.75f*s,shadow);
                for(int i=0;i<=24;i++)
                {
                    float t=i/24f,u=1-t;
                    Vector2 axis=u*u*P(-6,-5)+2*u*t*P(-.7f,2.9f)+t*t*P(10.6f,12.4f);
                    float fullness=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*t)),.74f);
                    float cutLeft=i==6||i==12?.46f:1;
                    float cutRight=i==4||i==10||i==16?.48f:1;
                    Vector2 a=axis+new Vector2(-3.6f,4.2f)*fullness*cutLeft*s;
                    Vector2 b=axis+new Vector2(4.9f,-2.4f)*fullness*cutRight*s;
                    int n=m.currentVertCount;
                    V(m,a,Color.Lerp(gilt,light,t),-.64f);
                    V(m,axis,light,-1.1f);
                    V(m,b,Color.Lerp(bronze,gilt,t),-.66f);
                    if(i>0)
                    {
                        m.AddTriangle(n-3,n,n+1);m.AddTriangle(n-3,n+1,n-2);
                        m.AddTriangle(n-2,n+1,n+2);m.AddTriangle(n-2,n+2,n-1);
                    }
                }
                Vine(m,P(-10,-11),P(-6,-2.6f),P(-1,2),P(8,10),1.75f*s,.35f*s,light);
                Vine(m,P(-5,-5.6f),P(-1.5f,.1f),P(2,4),P(7.1f,8),.97f*s,.14f*s,rich);
                Gem(m,P(6,-6.5f),2.1f*s,4*s,gilt,light);
                Gem(m,P(6,-6.5f),3.5f*s,1.05f*s,gilt,light);
            }
            else if(action==1)
            {
                Plate(m,R(-12.5f,-10.4f,25,20),2.6f*s,shadow,shadow,-.4f);
                Plate(m,R(-11.9f,-9,23.8f,18),2.2f*s,bronze,light,-.65f);
                Plate(m,R(-10.9f,-8,21.8f,16),1.6f*s,gilt,light,-.9f);
                Color well=C(0x113432);
                for(int j=0;j<4;j++)
                for(int i=0;i<2;i++)
                    Plate(m,R(i==0?-10.3f:7.9f,-7+3.93f*j,2.4f,2.38f),.47f*s,well,well,-1);
                int n=m.currentVertCount;
                V(m,P(-3.3f,-5.7f),well,-1.1f);V(m,P(-3.3f,5.7f),well,-1.1f);
                V(m,P(4.5f,0),well,-1.1f);m.AddTriangle(n,n+1,n+2);
            }
            else if(action==2)
            {
                Disc(m,P(0,-.5f),9.9f*s,dark,rich,-.45f,10);
                Disc(m,centre,9.4f*s,rich,bronze,-.7f,10);
                Disc(m,centre,8.2f*s,light,rich,-1);
                Disc(m,centre,7.1f*s,dark,bronze,-1.2f);
                Disc(m,centre,5.15f*s,bronze,light,-1.5f);
                Disc(m,centre,4.15f*s,rich,dark,-1.7f);
                Disc(m,centre,2.7f*s,gilt,light,-2);
            }
            else
            {
                Plate(m,R(-9.8f,-10,19.6f,20.7f),s,dark,rich,-.5f);
                Plate(m,R(-8.2f,-8.5f,16.4f,17.6f),.45f*s,light,gilt,-.78f);
                Plate(m,R(-7.1f,-8,14.2f,16.3f),.4f*s,bronze,rich,-1);
                Plate(m,R(-4.1f,-8,10.1f,15.1f),.3f*s,C(0xDFCCAD),C(0xFFFAE9),-1.2f);
                Quad(m,P(-9,-9.7f),P(-9,11),P(2.1f,12.8f),P(2.1f,-12.5f),dark,rich,-1.5f);
                Quad(m,P(-7.8f,-8.7f),P(-7.8f,9.9f),P(.9f,11.5f),P(.9f,-11),rich,bronze,-1.7f);
                Stroke(m,P(-6.8f,8.5f),P(-.4f,9.6f),.72f*s,rich,-1.8f);
                Stroke(m,P(-6.8f,8.5f),P(-6.8f,-7.5f),.72f*s,rich,-1.8f);
                Disc(m,P(-1.5f,-.9f),1.65f*s,dark,rich,-2);
                Disc(m,P(-1.5f,-.5f),1.17f*s,gilt,light,-2.3f);
            }
        }
    }
}
