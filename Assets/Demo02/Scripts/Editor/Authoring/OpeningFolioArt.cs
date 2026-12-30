#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Altaius.Demo02.EditorTools
{
    // All construction coordinates are in mm. The camera sees +X on its left.
    public static class OpeningFolioArt
    {
        static readonly Vector3 F = Vector3.forward;
        static readonly Vector3 U = Vector3.up;
        static readonly Vector3 R = Vector3.right;
        static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);
        static float Sin(float t) => Mathf.Sin(t*Mathf.PI);
        static float Cos(float t) => Mathf.Cos(t*Mathf.PI);

        sealed class Surface
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<int> index = new List<int>();
            readonly string label;
            readonly Color tint;
            readonly float metal, smooth;

            public Surface(string name, int rgb, float m, float s)
            {
                label = name;
                tint = new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                metal = m;
                smooth = s;
            }
            public int Vertex(Vector3 a) { v.Add(a); return v.Count-1; }
            public void Triangle(int a,int b,int c,Vector3 facing)
            {
                Vector3 n = Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                if (n.sqrMagnitude < 1e-12f) return;
                index.Add(a);
                bool flip = Vector3.Dot(n,facing)<0;
                index.Add(flip?c:b);
                index.Add(flip?b:c);
            }
            public void Quad(int a,int b,int c,int d,Vector3 outwards)
            {
                Triangle(a,b,c,outwards);
                Triangle(a,c,d,outwards);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 outwards)
            {
                Quad(Vertex(a),Vertex(b),Vertex(c),Vertex(d),outwards);
            }
            public void Bake(Transform root, Shader shader)
            {
                if (index.Count==0) return;
                var mesh = new Mesh { name = "Folio " + label };
                if (v.Count>65534) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                for(int i=0;i<v.Count;i++) v[i] *= .001f;
                mesh.SetVertices(v);
                mesh.SetTriangles(index,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var mat = new Material(shader) { name = mesh.name };
                mat.SetColor("_BaseColor",tint);
                mat.SetFloat("_Metallic",metal);
                mat.SetFloat("_Smoothness",smooth);
                var go = new GameObject(label);
                go.transform.SetParent(root,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
        }

        // Elliptic wire with a continuous sweep. Capped ends also finish the stitch tips.
        static void Wire(Surface s, Func<float,Vector3> curve,int steps,float r,float relief,Vector3 normal, int sides=6)
        {
            int last=0;
            for(int j=0;j<=steps;j++)
            {
                float t=(float)j/steps;
                Vector3 c=curve(t);
                Vector3 axis=(curve(Mathf.Min(1,t+.001f))-curve(Mathf.Max(0,t-.001f))).normalized;
                Vector3 side=Vector3.Cross(normal,axis).normalized;
                Vector3 up=Vector3.Cross(axis,side);
                int first=0;
                for(int k=0;k<sides;k++)
                {
                    float f=2f*k/sides;
                    int i=s.Vertex(c+side*(r*Cos(f))+up*(relief*Sin(f)));
                    if(k==0) first=i;
                }
                if(j>0) for(int k=0;k<sides;k++)
                {
                    int next=(k+1)%sides;
                    float f=(2f*k+1f)/sides;
                    s.Quad(last+k,last+next,first+next,first+k,side*Cos(f)+up*Sin(f));
                }
                if(j==0 || j==steps)
                    for(int k=1;k<sides-1;k++) s.Triangle(first,first+k,first+k+1,j==0?-axis:axis);
                last=first;
            }
        }

        static Vector3 Rounded(int i,float hx,float hy,float radius)
        {
            int quadrant = i/5;
            float a=.5f*(quadrant+(i%5)*.25f);
            return P((quadrant==0 || quadrant==3?1:-1)*(hx-radius)+radius*Cos(a),
                     (quadrant<2?1:-1)*(hy-radius)+radius*Sin(a),0);
        }

        // Rounded stock, exposed sections of the page block and loose inserts.
        static void Paper(Surface s,Vector3 center,float w,float h,float depth,float degrees,float radius)
        {
            var q=Quaternion.AngleAxis(degrees,F);
            var a=new int[20];
            var b=new int[20];
            var p=new Vector3[20];
            for(int k=0;k<20;k++)
            {
                p[k]=q*Rounded(k,w*.5f,h*.5f,radius);
                a[k]=s.Vertex(center+p[k]+F*(depth*.5f));
                b[k]=s.Vertex(center+p[k]-F*(depth*.5f));
            }
            int top=s.Vertex(center+F*(depth*.5f)),bottom=s.Vertex(center-F*(depth*.5f));
            for(int k=0;k<20;k++)
            {
                int l=(k+1)%20;
                s.Triangle(top,a[k],a[l],F);
                s.Triangle(bottom,b[k],b[l],-F);
                s.Quad(center+p[k]-F*(depth*.5f),center+p[l]-F*(depth*.5f),
                       center+p[l]+F*(depth*.5f),center+p[k]+F*(depth*.5f),Vector3.Cross(p[l]-p[k],F));
            }
        }

        static void Board(Surface leather,int face)
        {
            // Subtle physical tooth is restricted to the exterior and tapers out at the rolled rim.
            const int nx=42,ny=52;
            var random=new System.Random(388+face);
            var edge=new List<Vector3>();
            var rim=new List<int>();
            var grid=new int[nx+1,ny+1];
            var points=new Vector3[nx+1,ny+1];
            float Jitter() => (float)random.NextDouble()-.5f;
            for(int j=0;j<=ny;j++)
            for(int i=0;i<=nx;i++)
            {
                bool outer=i==0 || i==nx || j==0 || j==ny;
                float x=122f*(2f*i/nx-1f),y=167f*(2f*j/ny-1f);
                if(!outer){x+=Jitter()*2.2f;y+=Jitter()*2.2f;}
                if(outer)
                {
                    Vector3 corner=P(x-Mathf.Clamp(x,-116,116),y-Mathf.Clamp(y,-161,161),0);
                    Vector3 shift=corner.normalized*6-corner;
                    x+=shift.x; y+=shift.y;
                }
                Vector3 p=P(x-9.5f,y,face*(18.15f+(outer?0:Jitter()*.32f)));
                points[i,j]=p;
                grid[i,j]=leather.Vertex(p);
                if(i>0 && j>0)
                    leather.Quad(grid[i-1,j-1],grid[i,j-1],grid[i,j],grid[i-1,j],F*face);
            }
            void Edge(int x,int y) { edge.Add(points[x,y]); rim.Add(grid[x,y]); }
            for(int i=0;i<nx;i++) Edge(i,0);
            for(int j=0;j<ny;j++) Edge(nx,j);
            for(int i=nx;i>0;i--) Edge(i,ny);
            for(int j=ny;j>0;j--) Edge(0,j);
            int count=rim.Count;
            var prev=rim.ToArray();
            for(int ring=0;ring<5;ring++)
            {
                float offset=ring==0?1.42f:ring==1?2f:ring==2?2f:ring==3?1.35f:0;
                float z=ring==0?17.56f:ring==1?16.15f:ring==2?15.1f:ring==3?14.25f:13.92f;
                var next=new int[count];
                for(int i=0;i<count;i++)
                {
                    Vector3 e=edge[i];
                    Vector3 d=P(e.x+9.5f-Mathf.Clamp(e.x+9.5f,-116,116),e.y-Mathf.Clamp(e.y,-161,161),0);
                    next[i]=leather.Vertex(P(e.x,e.y,z*face)-d+d.normalized*(6+offset));
                }
                for(int i=0;i<count;i++)
                {
                    int l=(i+1)%count;
                    Vector3 normal=Vector3.Cross(edge[l]-edge[i],F).normalized;
                    leather.Quad(prev[i],prev[l],next[l],next[i],normal+face*F*(ring<2?1:ring==2?0:-1));
                }
                prev=next;
            }
            int mid=leather.Vertex(P(-9.5f,0,face*13.92f));
            for(int i=0;i<count;i++) leather.Triangle(mid,prev[i],prev[(i+1)%count],-face*F);
        }

        static void Spine(Surface leather)
        {
            const int n=32;
            int prev=0;
            float[] heights={-169,-168.5f,-167,-165,-110,-56,0,56,110,165,167,168.5f,169};
            foreach(float y in heights)
            {
                float radius=Mathf.Abs(y)>168.6f?16.2f:Mathf.Abs(y)>168?17.5f:18;
                int first=0;
                for(int k=0;k<n;k++)
                {
                    float f=2f*k/n;
                    int id=leather.Vertex(P(115.5f+radius*Cos(f),y,(radius+.48f)*Sin(f)));
                    if(k==0) first=id;
                }
                if(y>-169) for(int k=0;k<n;k++)
                {
                    int l=(k+1)%n;
                    float f=(2*k+1f)/n;
                    leather.Quad(prev+k,prev+l,first+l,first+k,P(Cos(f),0,Sin(f)));
                }
                if(Mathf.Abs(y)==169)
                {
                    int center=leather.Vertex(P(115.5f,y,0));
                    for(int i=0;i<n;i++) leather.Triangle(center,first+i,first+(i+1)%n,U*y);
                }
                prev=first;
            }
        }

        static void Tooling(Surface gold,Surface shadow,Surface gleam,int face)
        {
            Vector3 n=face*F;
            Vector3 At(float x,float y,float h=0) => P(x-12,y,face*(18.34f+h));
            for(int pass=0;pass<2;pass++)
            {
                float inset=pass*2.1f;
                Wire(pass==0?gold:shadow,t=>{
                    int k=Mathf.Min(19,(int)(20*t));
                    return At(0,0)+Vector3.Lerp(Rounded(k,114-inset,162-inset,5),Rounded((k+1)%20,114-inset,162-inset,5),t*20-k);
                },20,pass==0 ? .63f:.31f,.33f,n);
            }
            foreach(int sy in new[]{-1,1})
            {
                Vector3 Corner(float x,float y) => At(-114+x,sy*(162-y),.23f);
                Vector3 pivot=Corner(2,2);
                Vector3 old=Corner(2,23);
                for(int i=1;i<=12;i++)
                {
                    float t=i/12f;
                    Vector3 next=Corner(2+21*t*t,2+21*(1-t)*(1-t));
                    gold.Triangle(gold.Vertex(pivot),gold.Vertex(old),gold.Vertex(next),n);
                    old=next;
                }
                Wire(gleam,t=>Corner(2+21*t*t,2+21*(1-t)*(1-t)),12,.76f,.41f,n);
                Wire(shadow,t=>Corner(5.3f+1.35f*Cos(2*t),5.3f+1.35f*Sin(2*t))+.3f*n,10,.49f,.31f,n);
            }
        }

        static void Crest(Surface gold,Surface gleam,Surface shade)
        {
            Vector3 A(float x,float y,float height) => P(x-16,89+y,18.35f+height);
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 Stem(float t) => A(side*(-2+38*Sin(.63f*t)), -33+55*t*t+6*t,.31f);
                Wire(gold,Stem,22,.58f,.44f,F);
                for(int i=0;i<7;i++)
                {
                    float t=.147f+i*.119f;
                    Vector3 root=Stem(t);
                    Vector3 dir=(Stem(t+.02f)-Stem(t-.02f)).normalized;
                    Vector3 across=side*Vector3.Cross(dir,F);
                    for(int leaf=-1;leaf<=1;leaf+=2)
                    {
                        float len=(i==6?8:11)+(leaf==1?1:0);
                        Vector3 tip=root+dir*len*.88f+across*leaf*len*.55f;
                        Vector3 offset=Vector3.Cross((tip-root).normalized,F);
                        Vector3 a=root,b=root,c=root;
                        Vector3 Seat(Vector3 pt) => P(pt.x,pt.y,17.94f);
                        for(int k=1;k<=5;k++)
                        {
                            float f=k*.2f;
                            Vector3 mid=Vector3.Lerp(root,tip,f)+across*leaf*.85f*Sin(f);
                            Vector3 width=offset*1.96f*Sin(f);
                            Vector3 ridge=mid+F*.99f*Sin(f);
                            gold.Quad(a,b,ridge,mid-width,F);
                            gleam.Quad(b,c,mid+width,ridge,F);
                            shade.Quad(a,mid-width,Seat(mid-width),Seat(a),-offset);
                            shade.Quad(c,mid+width,Seat(mid+width),Seat(c),offset);
                            a=mid-width; b=ridge; c=mid+width;
                        }
                    }
                }
                // A curved stack, gilt fore-edge, curved type rules and raised central gutter.
                Vector3 Page(float u,float v,float height=0) =>
                    A(side*u*(19.5f-2.8f*v),-11+24*v+2.8f*Sin(.84f*u)+.7f*u,
                       .44f+height+1.32f*Sin(u));
                Vector3 Foot(Vector3 pt) => P(pt.x,pt.y,17.95f);
                for(int k=0;k<10;k++)
                {
                    float x=k*.1f,y=(k+1)*.1f;
                    gold.Quad(Page(x,0),Page(y,0),Page(y,1),Page(x,1),F);
                    shade.Quad(Page(x,1),Page(y,1),Foot(Page(y,1)),Foot(Page(x,1)),U);
                    shade.Quad(Page(x,-.13f,-.33f),Page(y,-.13f,-.33f),
                               Foot(Page(y,-.13f,-.33f)),Foot(Page(x,-.13f,-.33f)),-U);
                    shade.Quad(Page(x,0),Page(y,0),Page(y,-.13f,-.33f),Page(x,-.13f,-.33f),F);
                }
                shade.Quad(Page(1,0),Page(1,1),Foot(Page(1,1)),Foot(Page(1,0)),R*side);
                Wire(gleam,t=>Page(t,1),10,.65f,.39f,F);
                Wire(gleam,t=>Page(t,-.105f),10,.67f,.43f,F);
                Wire(gold,t=>Page(1.07f,t*1.13f-.13f),2,.74f,.48f,F);
                for(int i=0;i<5;i++)
                {
                    float v=.19f+i*.148f;
                    Wire(shade,t=>Page(.145f+t*(i==0 ? .50f:.72f),v,.07f),8,.46f,.24f,F);
                }
            }
            Wire(shade,t=>A(0,-13+27*t,.59f),2,.65f,.41f,F);
        }

        static void Bookmark(Surface cloth,Surface seam)
        {
            // A woven strip folded out of the page block and down the front, with a fishtail cut.
            Vector3 Point(float u,float t)
            {
                float x=76+u*14-5*t;
                if(t<0)
                {
                    float a=1+t;
                    return P(x,166.5f+6.2f*Sin(a),14.14f-6.7f*Cos(a));
                }
                return P(x,166.5f-t*(81-15*(1-Mathf.Abs(u))),
                         20.84f-1.15f*t+.51f*Sin(2.5f*t)+.28f*Cos(u)*Sin(t*.5f));
            }
            Vector3 Normal(float t) => t<0?P(0,Sin(1+t),-Cos(1+t)):F;
            Vector3 Skin(float u,float t,int f) => Point(u,t)+Normal(t)*(.37f*f);
            for(int k=-12;k<12;k++)
            {
                float a=k/12f,b=(k+1)/12f;
                Vector3 n=Normal((a+b)*.5f);
                for(int j=-4;j<4;j++)
                {
                    float u=j/4f,v=(j+1)/4f;
                    for(int f=-1;f<=1;f+=2)
                        cloth.Quad(Skin(u,a,f),Skin(v,a,f),Skin(v,b,f),Skin(u,b,f),n*f);
                    if(k==11) cloth.Quad(Skin(u,b,-1),Skin(v,b,-1),Skin(v,b,1),Skin(u,b,1),-U);
                }
                for(int s=-1;s<=1;s+=2)
                    cloth.Quad(Skin(s,a,-1),Skin(s,b,-1),Skin(s,b,1),Skin(s,a,1),s*R);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Wire(seam,t=>Skin(s,t,1),12,.49f,.39f,F);
                for(int i=0;i<17;i++)
                    Wire(seam,t=>Skin(.87f*s,(i+t*.56f)/17f,1),1,.27f,.23f,F,4);
            }
        }

        public static GameObject Create(Transform parent)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");
            if(!shader) throw new InvalidOperationException("Folio requires URP Lit");
            var hide=new Surface("Midnight morocco",0x1c2032,.045f,.39f);
            var binding=new Surface("Burnished binding",0x29283a,.035f,.45f);
            var gold=new Surface("Antique gilt",0xe6a340,.59f,.49f);
            var gleam=new Surface("Bright leaf",0xffd478,.46f,.50f);
            var shade=new Surface("Recessed bronze",0x794421,.34f,.39f);
            var stock=new Surface("Ivory signatures",0xf0d4a3,0,.24f);
            var edges=new Surface("Deckled edges",0xcaa579,0,.22f);
            var cloth=new Surface("Claret silk",0x842036,0,.34f);
            var seam=new Surface("Woven selvedge",0xb9474c,0,.31f);
            for(int f=-1;f<=1;f+=2)
            {
                Board(hide,f);
                Tooling(gold,shade,gleam,f);
                Wire(binding,t=>P(106,331*t-165.5f,f*18.13f),2,1.25f,.76f,F*f);
                Wire(binding,t=>P(111,331*t-165.5f,f*18.13f),2,.67f,.54f,F*f);
                // Small rubbed runs on the turn-in at the fore edge.
                for(int i=0;i<6;i++)
                {
                    float run=-151+i*57+6*Sin(i*.38f);
                    Wire(binding,t=>P(-132.45f+.11f*Sin(t),run+t*(4+i%3*4),f*17.83f),3,.40f,.23f,F*f,5);
                }
                Wire(binding,t=>P(-131.3f,307*t-153.5f,f*18.04f),6,.55f,.42f,F*f);
            }
            Spine(binding);
            for(int i=0;i<19;i++)
                Paper(i%4==0?edges:stock,P(-9,0,(i-9)*1.478f),239+.54f*Sin(i*.6f),
                      328+.57f*Cos(i*.86f),1.48f,0,3.6f);
            // The far sheet rises on viewer left to offset the carried book's cant.
            Paper(stock,P(-12,152,-9),157,52,.71f,11,2.5f);
            Paper(edges,P(5,154,-2),171,46,.74f,6,2.3f);
            Paper(stock,P(21,150,5),151,44,.86f,2,2.4f);
            Crest(gold,gleam,shade);
            Bookmark(cloth,seam);
            var root=new GameObject("Archive manuscript folio");
            root.transform.SetParent(parent,false);
            foreach(var s in new[]{hide,binding,gold,gleam,shade,stock,edges,cloth,seam})
                s.Bake(root.transform,shader);
            return root;
        }
    }
}
#endif
