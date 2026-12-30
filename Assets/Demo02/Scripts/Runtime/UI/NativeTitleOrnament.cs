using UnityEngine;
using UnityEngine.UI;

namespace Altaius.Demo02.UI
{
    public enum TitleOrnamentKind { ViewBorder, Cartouche, BookLaurel }

    /// <summary>Camera-facing relief. All dimensions are in reference canvas units.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NativeTitleOrnament : MaskableGraphic
    {
        public TitleOrnamentKind Kind;
        static readonly Color Umber = new Color32(67, 36, 20, 255);
        static readonly Color Bronze = new Color32(149, 86, 34, 255);
        static readonly Color Gold = new Color32(229, 172, 84, 255);
        static readonly Color Satin = new Color32(255, 222, 145, 255);
        static readonly Color Light = new Color32(255, 248, 207, 255);
        static readonly Color Fringe = new Color32(39, 19, 10, 0);

        VertexHelper mesh;
        Vector2 origin, axisX, axisY;
        float unit;
        static Vector2 P(float x, float y) => new Vector2(x, y);
        Vector2 At(Vector2 p) => origin + axisX * p.x + axisY * p.y;

        // Gilded title. The book, rule and inscription are separate editable
        // reliefs in canvas units. Keep the text as the source of the heading.
        public Mesh Relief;
        public Mesh Inscription;
        public Text Heading;
        public string InscribedText;
        [Range(.75f,1.2f)] public float ReliefScale=1;
        public bool ShowsInscription => Inscription && Heading && Heading.text==InscribedText && isActiveAndEnabled;

        protected override void OnEnable()
        {
            base.OnEnable();
            if(Heading) Heading.RegisterDirtyVerticesCallback(SetVerticesDirty);
        }

        protected override void OnDisable()
        {
            if(Heading) Heading.UnregisterDirtyVerticesCallback(SetVerticesDirty);
            base.OnDisable();
        }

        void Stamp(VertexHelper vh, Mesh art, Vector2 center, float scale)
        {
            var positions=art.vertices;
            var shades=art.colors32;
            var indices=art.triangles;
            int start=vh.currentVertCount;
            Color tint=color;
            for(int i=0;i<positions.Length;i++)
            {
                var p=positions[i]*scale;
                vh.AddVert(new Vector3(center.x+p.x,center.y+p.y,p.z),
                    (Color)shades[i]*tint,Vector2.zero);
            }
            for(int i=0;i<indices.Length;i+=3)
                vh.AddTriangle(start+indices[i],start+indices[i+1],start+indices[i+2]);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width <= 0 || r.height <= 0) return;
            if(Relief && Kind==TitleOrnamentKind.BookLaurel)
            {
                Stamp(vh,Relief,r.center,ReliefScale*r.height/64);
                return;
            }
            if(Relief && Kind==TitleOrnamentKind.Cartouche)
            {
                float scale=Mathf.Min(r.width/462,r.height/142);
                Stamp(vh,Relief,new Vector2(r.center.x,r.yMin+15*scale),scale*ReliefScale);
                if(ShowsInscription)
                    Stamp(vh,Inscription,new Vector2(r.center.x,r.yMax-85*scale),scale*ReliefScale);
                return;
            }
            mesh = vh;
            if (Kind == TitleOrnamentKind.ViewBorder)
            {
                // The authored rect already carries the ten point safe inset.
                unit = Mathf.Min(1f, Mathf.Min(r.width, r.height) / 270f);
                for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                {
                    origin = P(i > 0 ? r.xMin : r.xMax, j > 0 ? r.yMin : r.yMax);
                    axisX = P(i * unit, 0);
                    axisY = P(0, j * unit);
                    Corner();
                    Edge(r.width * .5f / unit);
                    Vector2 temp = axisX;
                    axisX = axisY;
                    axisY = temp;
                    Edge(r.height * .5f / unit);
                }
            }
            else
            {
                bool book = Kind == TitleOrnamentKind.BookLaurel;
                unit = book ? Mathf.Min(r.width / 110, r.height / 54)
                            : Mathf.Min(r.width / 462, r.height / 142);
                origin = r.center + Vector2.up * ((book ? 27 : 71) * unit);
                axisY = Vector2.down * unit;
                for (int side = -1; side <= 1; side += 2)
                {
                    axisX = Vector2.right * (side * unit);
                    if (book) { axisX *= 1.43f; Wreath(); }
                    else Scrollwork();
                }
                if (book)
                {
                    Stroke(P(0,16), P(0,35), .94f);
                    Spark(P(-9,12), 3.1f);
                    Spark(P(6,6), 1.6f);
                    Spark(P(-3,8), 1.05f);
                }
                else
                {
                    Jewel(P(0,128), 4.2f, 7.3f);
                    Spark(P(-1,124), 2.4f);
                }
            }
            mesh = null;
        }

        void V(Vector2 p, float relief, Color tint)
        {
            mesh.AddVert(new Vector3(p.x, p.y, -relief * unit), tint * color, Vector2.zero);
        }

        // Keep the front face clockwise across every reflected or transposed section.
        void Face(int a, int b, int c, Vector2 ab, Vector2 ac)
        {
            float cross = ab.x * ac.y - ab.y * ac.x;
            if (cross < 0) mesh.AddTriangle(a, b, c);
            else if (cross > 0) mesh.AddTriangle(a, c, b);
        }

        void Join(int n, int stride, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Face(n, n+1, n+stride, b-a, c-a);
            Face(n+1, n+stride+1, n+stride, d-b, c-b);
        }

        readonly Vector2[] rows = new Vector2[14];

        void Stroke(Vector2 a, Vector2 b, float width)
        {
            Vector2 d = (b-a) / 3;
            Curve(a, a+d, b-d, b, width, width, 0, 4);
        }

        // Sweep an asymmetric polished ridge with a dark foot and feathered contact edge.
        // Belly widens a stroke into a recurved acanthus or laurel leaf.
        void Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d,
                   float root, float tip, float belly = 0, int steps = 12)
        {
            a = At(a); b = At(b); c = At(c); d = At(d);
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps, u = 1-t;
                Vector2 p = u*u*u*a + 3*t*u*u*b + 3*t*t*u*c + t*t*t*d;
                Vector2 f = (u*u*(b-a) + 2*u*t*(c-b) + t*t*(d-c)).normalized;
                Vector2 normal = P(-f.y, f.x);
                if (i == 0 && normal.sqrMagnitude < .5f) normal = Vector2.up;
                float w = root*u + tip*t + belly * (4*u*t) * (1.22f-.44f*t);
                float radius = w * .5f * unit;
                float bevel = Mathf.Min(.9f, .16f + .19f*w);
                float key = .5f + .5f * Vector2.Dot(normal, P(-.6f,.8f));
                float shine = Mathf.Pow(Mathf.Abs(2*key-1), 5);
                float edge = radius + unit * .53f;
                int k = (i & 1) * 7;
                int prev = 7-k;
                int n = mesh.currentVertCount;
                V(rows[k] = p-normal*edge, 0, Fringe);
                V(rows[k+1] = p-normal*radius, .045f, Color.Lerp(Bronze,Umber,key));
                V(rows[k+2] = p-normal*(.64f*radius), bevel*.67f, Color.Lerp(Satin,Bronze,key));
                V(rows[k+3] = p, bevel, Color.Lerp(Satin,Light,shine));
                V(rows[k+4] = p+normal*(.64f*radius), bevel*.67f, Color.Lerp(Bronze,Satin,key));
                V(rows[k+5] = p+normal*radius, .045f, Color.Lerp(Umber,Bronze,key));
                V(rows[k+6] = p+normal*edge, 0, Fringe);
                if (i > 0)
                    for (int j = 0; j < 6; j++)
                        Join(n-7+j, 7, rows[prev+j], rows[prev+j+1], rows[k+j], rows[k+j+1]);
            }
        }

        void Leaf(Vector2 a, Vector2 d, float width, float bow)
        {
            Vector2 v = d-a;
            Vector2 bent = P(-v.y,v.x).normalized * bow;
            Curve(a, a+v*.24f+bent, a+v*.7f+bent, d, .52f, .06f, width, 10);
        }

        void Spark(Vector2 p, float s)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                Leaf(p,p+P(i*s,0),.24f,0);
                Leaf(p,p+P(0,i*s*1.32f),.38f,0);
            }
        }

        void Corner()
        {
            Leaf(P(13,13),P(1,1),5.7f,.25f);
            Leaf(P(14,13),P(12,2),3.1f,-2);
            Leaf(P(13,14),P(2,12),3.1f,2);
            Leaf(P(21,21),P(31,31),5.1f,.4f);
            Leaf(P(21,21),P(23,33),2.3f,2);
            Leaf(P(21,21),P(33,23),2.3f,-2);
            Stroke(P(10,10),P(23,23),1.5f);
            Spark(P(7,6),1.8f);
        }

        // One half edge, traced inwards from a corner. Open spaces separate each scroll.
        void Edge(float half)
        {
            Curve(P(28,14),P(27,10),P(22,13),P(24,17),1.3f,1.8f);
            Curve(P(24,17),P(27,23),P(36,19),P(32,11),1.8f,2.2f);
            Curve(P(32,11),P(29,5),P(17,6),P(17,15),2.2f,2.5f);
            Curve(P(17,15),P(17,26),P(30,26),P(36,22),2.5f,.25f);
            Curve(P(17,15),P(16,-4),P(38,1),P(52,3),2.1f,1.35f);
            Curve(P(30,2),P(42,3),P(49,12),P(42,15),1.35f,1.7f);
            Curve(P(42,15),P(38,17),P(36,9),P(41,12),1.7f,.92f);
            Curve(P(43,2),P(52,3),P(54,10),P(52,13),1.2f,1.25f,2.3f);
            Leaf(P(47,2.6f),P(63,14),3.7f,-3.6f);
            Leaf(P(51,3),P(72,11),2.15f,2.7f);
            Curve(P(52,3),P(64,4),P(74,9),P(72,1),1.35f,.7f,1.4f);
            Curve(P(62,4),P(75,8),P(85,17),P(88,9),1.2f,1.7f);
            Curve(P(88,9),P(91,1),P(80,1),P(83,7),1.7f,1.2f);
            Leaf(P(69,6),P(80,2),1.7f,1);
            Stroke(P(91,1.8f),P(half-22,1.8f),1.42f);
            Stroke(P(91,6.2f),P(half-26,6.2f),.87f);
            float x = half;
            Curve(P(x-22,1.8f),P(x-30,2),P(x-24,13),P(x-20,8),1.42f,1.38f);
            Curve(P(x-20,8),P(x-19,6),P(x-22,5),P(x-22,7),1.38f,.64f,0,7);
            Curve(P(x-22,1.8f),P(x-10,1),P(x-4,6),P(x,14),1.4f,1.1f);
            Leaf(P(x,13),P(x-7,1),3.2f,1.1f);
            Leaf(P(x-6,8),P(x-15,7),1.8f,2);
            Curve(P(x,12),P(x-1,9),P(x-4,5),P(x,.4f),.4f,.2f,2.5f);
        }

        void Scrollwork()
        {
            // A hairline travelling outwards from the garnet.
            Curve(P(9,128),P(24,128),P(104,128),P(157,128),1.36f,.15f);
            Leaf(P(10,128),P(17,128),1.56f,0);
            Spark(P(12,128),1.65f);
        }

        void Jewel(Vector2 p, float rx, float ry)
        {
            Vector2 a = At(p-P(rx,0)), b = At(p-P(0,ry));
            Vector2 c = At(p+P(rx,0)), d = At(p+P(0,ry));
            Vector2 m = At(p+P(-.22f*rx,-.23f*ry));
            int n = mesh.currentVertCount;
            V(m,1.4f,new Color32(255,159,101,255));
            V(a,.25f,new Color32(165,42,31,255));
            V(b,.25f,new Color32(223,76,52,255));
            V(c,.25f,new Color32(99,22,27,255));
            V(d,.25f,new Color32(163,43,34,255));
            Face(n,n+1,n+2,a-m,b-m);
            Face(n,n+2,n+3,b-m,c-m);
            Face(n,n+3,n+4,c-m,d-m);
            Face(n,n+4,n+1,d-m,a-m);
            for (int s = -1; s <= 1; s += 2)
            {
                Stroke(p-P(0,ry),p+P(s*rx,0),1.25f);
                Stroke(p+P(s*rx,0),p+P(0,ry),1.25f);
            }
        }

        void Wreath()
        {
            Curve(P(-6,53),P(1,48),P(17,49),P(25,37),1.52f,1.25f);
            Curve(P(25,37),P(33,26),P(30,11),P(18,2),1.25f,.45f,0,22);
            for (int i = 0; i < 9; i++)
            {
                float angle = .265f + .232f*i;
                float x = Mathf.Sin(angle), y = Mathf.Cos(angle);
                Vector2 p = P(29.6f*x,22+26*y);
                Vector2 tangent = P(29.6f*y,-26*x).normalized;
                Vector2 radial = P(-tangent.y,tangent.x);
                float size = 1-.023f*i;
                Leaf(p,p+(tangent*9.2f+radial*5.6f)*size,3.83f*size,1.14f);
                Leaf(p+tangent*.72f,p+(tangent*8.4f-radial*5.1f)*size,3.65f*size,-1.16f);
            }
            Leaf(P(21,5),P(14,.5f),2.8f,.63f);

            // Stacked signatures, rolled upper leaf, and polished binding.
            Curve(P(0,37),P(6,33),P(13,33),P(17.8f,34),2.3f,1.75f);
            Stroke(P(17.8f,34),P(17.8f,15),1.76f);
            Curve(P(0,35.4f),P(5,31),P(11,31),P(16.1f,32),.95f,1.2f);
            Stroke(P(16.1f,32),P(16.1f,13),1.1f);
            const int count = 18;
            for (int i = 0; i <= count; i++)
            {
                float t = (float)i/count;
                float arc = 4*t*(1-t);
                float h = 16 - t*3.4f - arc*1.65f;
                float x = .38f + t*14.38f;
                float z = .28f + arc*.96f;
                Color face = Color.Lerp(Gold,Light,Mathf.Clamp01(.23f + arc*.88f));
                int k = (i&1)*5;
                int prev = 5-k;
                int n = mesh.currentVertCount;
                V(rows[k]   = At(P(x,h)),z*.6f,Gold);
                V(rows[k+1] = At(P(x,h+.72f)),z,Light);
                V(rows[k+2] = At(P(x,h+7)),z,face);
                V(rows[k+3] = At(P(x,h+16.7f)),z,Color.Lerp(Gold,Satin,arc));
                V(rows[k+4] = At(P(x,h+17.7f)),z*.65f,Bronze);
                if (i > 0)
                    for (int j = 0; j < 4; j++)
                        Join(n-5+j,5,rows[prev+j],rows[prev+j+1],rows[k+j],rows[k+j+1]);
            }
            Stroke(P(14.76f,12.6f),P(14.76f,30.3f),.8f);
        }
    }
}
