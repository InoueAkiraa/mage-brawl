using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Original ritual apparitions: hollow bells, woven arches and a
    /// hanging abbey. Geometry is entirely presentation; no colliders.</summary>
    public static class SanctuarySpectralMesh {
        static readonly Color Body=new Color(.36f,.52f,.72f,.54f);
        static readonly Color Rail=new Color(.85f,.94f,1,.94f);
        static readonly Color Ink=new Color(.49f,.65f,.86f,.82f);

        sealed class Forge {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<Color> c=new List<Color>();
            readonly List<int> ix=new List<int>();
            int Add(Vector3 p,Vector2 tex,Color color){int i=v.Count;v.Add(p);uv.Add(tex);c.Add(color);return i;}
            void Quad(int a,int b,int d,int e){ix.Add(a);ix.Add(b);ix.Add(d);ix.Add(a);ix.Add(d);ix.Add(e);}
            public void Profile(Vector2[] profile,Color[] colors,int facets=40,bool closed=false){
                // Profile points are radius/height. A closed section gives a
                // real inner mouth and rim as well as the curved exterior.
                int st=v.Count,n=profile.Length;
                for(int i=0;i<n;i++)for(int j=0;j<=facets;j++){
                    float a=j*Mathf.PI*2/facets;
                    Add(new Vector3(profile[i].x*Mathf.Cos(a),profile[i].y,profile[i].x*Mathf.Sin(a)),
                        new Vector2(j/(float)facets,i/(float)(n-1)),colors[i]);
                }
                int step=facets+1;
                for(int i=0;i<(closed?n:n-1);i++)for(int j=0;j<facets;j++){
                    int a=st+i*step+j,b=st+((i+1)%n)*step+j;Quad(a,b,b+1,a+1);
                }
            }
            public void Tube(Vector3[] p,float radius,Color color,bool closed=false,int sides=6){
                int st=v.Count,n=p.Length;
                for(int i=0;i<n;i++){
                    Vector3 t=(p[closed?(i+1)%n:Mathf.Min(i+1,n-1)]-p[closed?(i+n-1)%n:Mathf.Max(0,i-1)]).normalized;
                    if(t.sqrMagnitude<.001f)t=Vector3.up;
                    Vector3 u=Vector3.Cross(t,Mathf.Abs(t.y)>.92f?Vector3.forward:Vector3.up).normalized;
                    Vector3 b=Vector3.Cross(t,u);
                    for(int j=0;j<sides;j++){
                        float a=j*Mathf.PI*2/sides;
                        Add(p[i]+radius*(Mathf.Cos(a)*u+Mathf.Sin(a)*b),new Vector2(i/(float)Mathf.Max(1,n-1),j/(float)sides),color);
                    }
                }
                for(int i=0;i<(closed?n:n-1);i++)for(int j=0;j<sides;j++){
                    int a=st+i*sides+j,b=st+i*sides+(j+1)%sides,d=st+((i+1)%n)*sides+(j+1)%sides,e=st+((i+1)%n)*sides+j;
                    Quad(a,b,d,e);
                }
            }
            public void Ring(float rad,float y,float width,Color color,int points=72){
                var p=new Vector3[points];
                for(int i=0;i<points;i++){
                    float a=i*Mathf.PI*2/points;p[i]=new Vector3(rad*Mathf.Cos(a),y,rad*Mathf.Sin(a));
                }
                Tube(p,width,color,true);
            }
            public void Gem(Vector3 p,float r,float height,Color color){
                // Sharp octahedron; face normals independent.
                Vector3 top=p+Vector3.up*height,bottom=p-Vector3.up*height;
                for(int j=0;j<4;j++){
                    float a=j*Mathf.PI*.5f,b=(j+1)*Mathf.PI*.5f;
                    Vector3 l=p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r;
                    Vector3 q=p+new Vector3(Mathf.Cos(b),0,Mathf.Sin(b))*r;
                    int k=Add(top,new Vector2(.5f,1),color);
                    Add(q,new Vector2(1,.5f),color);Add(l,new Vector2(0,.5f),color);
                    ix.Add(k);ix.Add(k+1);ix.Add(k+2);
                    k=Add(bottom,new Vector2(.5f,0),color);Add(l,new Vector2(0,.5f),color);Add(q,new Vector2(1,.5f),color);
                    ix.Add(k);ix.Add(k+1);ix.Add(k+2);
                }
            }
            public void DiamondRail(Vector3 p,Vector3 right,float r,float thickness,Color color){
                Tube(new[]{p+Vector3.up*r,p+right*r*.55f,p-Vector3.up*r,p-right*r*.55f},thickness,color,true,5);
            }
            public void PrismArch(float width,float height,float z,float thickness,Color color){
                // Two opposed sections of an ogive meet at a high point.
                var path=Ogive(width,height,z,27);
                Tube(path,thickness,color,false,8);
            }
            public Mesh Finish(string name){
                var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.SetColors(c);m.SetTriangles(ix,0);m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
        static Vector3[] Ogive(float width,float height,float z,int count){
            var p=new Vector3[count];
            for(int i=0;i<count;i++){
                float t=i/(float)(count-1),x=2*t-1;
                // A broken-Gothic form: nearly vertical shoulders, cusped peak.
                float y=height*Mathf.Pow(1-Mathf.Abs(x),.47f);
                p[i]=new Vector3(x*width,y,z);
            }
            return p;
        }
        public static Mesh Bell(){
            var f=new Forge();
            Vector2[] profile={new Vector2(1.14f,-2.05f),new Vector2(1.18f,-1.97f),new Vector2(1.12f,-1.86f),
                new Vector2(.96f,-1.76f),new Vector2(.83f,-1.55f),new Vector2(.71f,-1.26f),
                new Vector2(.62f,-.93f),new Vector2(.54f,-.53f),new Vector2(.45f,-.26f),new Vector2(.28f,-.13f),
                new Vector2(.24f,.02f),new Vector2(.12f,.11f),new Vector2(.105f,-.15f),
                new Vector2(.34f,-.35f),new Vector2(.42f,-.67f),new Vector2(.47f,-1.04f),new Vector2(.61f,-1.45f),
                new Vector2(.84f,-1.81f),new Vector2(1.03f,-1.96f),new Vector2(1.03f,-2.05f)};
            var tone=new Color[profile.Length];
            for(int i=0;i<tone.Length;i++)tone[i]=i<=2||i==9||i==10||i>=18?Rail:i>=12?new Color(.25f,.39f,.68f,.42f):Body;
            f.Profile(profile,tone,40,true);
            f.Ring(1.11f,-1.9f,.026f,Rail);f.Ring(.80f,-1.50f,.021f,Ink);f.Ring(.59f,-.86f,.022f,Ink);
            f.Ring(.26f,-.11f,.025f,Rail,36);
            f.Tube(new[]{new Vector3(0,-.17f,0),new Vector3(0,-2.15f,0)},.073f,Ink,false,12);
            f.Gem(new Vector3(0,-2.14f,0),.26f,.38f,Rail);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI*2/12;var n=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var right=Vector3.Cross(Vector3.up,n);
                f.DiamondRail(n*.72f+Vector3.up*-1.21f,right,.18f,.012f,Rail);
                f.Tube(new[]{n*.63f+Vector3.up*-.96f,n*.58f+Vector3.up*-.68f,n*.46f+Vector3.up*-.29f},.013f,Ink,false,5);
            }
            // Hanging loop on the crown: a literal suspended bell silhouette.
            var loop=new Vector3[24];for(int i=0;i<loop.Length;i++){
                float a=i*2*Mathf.PI/loop.Length;loop[i]=new Vector3(Mathf.Cos(a)*.16f,.18f+Mathf.Sin(a)*.19f,0);
            }
            f.Tube(loop,.047f,Rail,true);
            return f.Finish("Spectral bells • inscribed hollow bronze echo");
        }
        public static Mesh Echo(){
            var f=new Forge();f.Ring(1,0,.012f,Rail,96);f.Ring(.92f,.014f,.006f,Ink,96);
            for(int i=0;i<24;i++){
                float a=i*2*Mathf.PI/24;Vector3 n=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                f.Tube(new[]{n*.90f,n*.87f},.009f,Ink,false,5);
            }
            return f.Finish("Bell chime • paired airborne wave");
        }
        public static Mesh ResonanceArch(){
            var f=new Forge();f.PrismArch(1,1.56f,.0f,.025f,Rail);f.PrismArch(.89f,1.40f,-.035f,.014f,Ink);
            // Fine flying buttresses, diamond windows and suspended prisms.
            foreach(int sign in new[]{-1,1}){
                var p=new[]{
                    new Vector3(sign*.97f,.04f,0),new Vector3(sign*.80f,.57f,.06f),new Vector3(sign*.61f,.95f,.06f),
                    new Vector3(sign*.41f,1.15f,0)};
                f.Tube(p,.014f,Ink,false);
                f.Gem(new Vector3(sign*.65f,.72f,0),.045f,.105f,Rail);
            }
            f.Gem(new Vector3(0,1.59f,0),.068f,.14f,Rail);
            return f.Finish("Resonance • pointed conduits of eight elements");
        }
        public static Mesh ResonanceOrgan(){
            var f=new Forge();f.PrismArch(.48f,.75f,0,.016f,Ink);
            for(int i=0;i<5;i++){
                float x=(i-2)*.18f,h=.48f+.15f*(2-Mathf.Abs(i-2));
                f.Tube(new[]{new Vector3(x,.03f,0),new Vector3(x,h,0)},.019f,Rail,false,6);
                f.Gem(new Vector3(x,h,0),.032f,.065f,Rail);
            }
            f.Tube(new[]{new Vector3(-.50f,0,0),new Vector3(.50f,0,0)},.023f,Ink,false);
            return f.Finish("Resonance • organ-pipe crowns");
        }
        public static Mesh ReflectedAbbey(){
            var f=new Forge();
            // Faceted stone-and-light in an airborne inverted arcade. Two
            // solid spectral piers; no substituted playable geometry.
            foreach(int sign in new[]{-1,1}){
                Vector3 pos=new Vector3(sign*1.0f,0,0);
                for(int i=0;i<6;i++){
                    float a=i*2*Mathf.PI/6;var n=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    f.Tube(new[]{pos+n*.14f,pos+n*.14f+Vector3.up*.92f,pos+n*.10f+Vector3.up*1.10f},.026f,Rail,false,5);
                }
                f.Tube(new[]{pos,pos+Vector3.up*.95f},.14f,Body,false,6);
                f.Tube(new[]{pos+Vector3.up*.92f,pos+Vector3.up*1.08f},.18f,Ink,false,8);
                f.Gem(pos+Vector3.up*1.24f,.2f,.31f,Rail);
                f.DiamondRail(pos+Vector3.up*.5f+Vector3.forward*.15f,Vector3.right,.18f,.018f,Ink);
            }
            f.PrismArch(1,1.15f,0,.095f,Body);f.PrismArch(1.09f,1.27f,.055f,.027f,Rail);
            f.PrismArch(.91f,1.04f,-.025f,.032f,Ink);
            f.PrismArch(.55f,.63f,.075f,.017f,Ink);
            f.Tube(new[]{new Vector3(-1.24f,-.05f,0),new Vector3(1.24f,-.05f,0)},.046f,Rail,false,8);
            f.Gem(new Vector3(0,1.48f,0),.16f,.2f,Rail);
            return f.Finish("Mirrored cloister • reversed hanging gothic silhouettes");
        }
        public static Mesh MirrorMoon(){
            const int lon=48,lat=24;
            var vertices=new List<Vector3>();var colors=new List<Color>();var uv=new List<Vector2>();var indices=new List<int>();
            for(int y=0;y<=lat;y++){
                float theta=Mathf.PI*y/lat;
                for(int x=0;x<=lon;x++){
                    float a=2*Mathf.PI*x/lon;
                    vertices.Add(new Vector3(Mathf.Sin(theta)*Mathf.Cos(a),Mathf.Cos(theta),Mathf.Sin(theta)*Mathf.Sin(a)));
                    uv.Add(new Vector2(x/(float)lon,1-y/(float)lat));colors.Add(Color.white);
                }
            }
            for(int y=0;y<lat;y++)for(int x=0;x<lon;x++){
                int a=y*(lon+1)+x,b=a+lon+1;
                if(y>0){indices.Add(a);indices.Add(a+1);indices.Add(b);}
                if(y<lat-1){indices.Add(a+1);indices.Add(b+1);indices.Add(b);}
            }
            var m=new Mesh{name="Mirror moon • crater atlas sphere"};m.SetVertices(vertices);m.SetUVs(0,uv);m.SetColors(colors);
            m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        public static Mesh MirrorFrame(){
            var f=new Forge();f.Ring(1,0,.015f,Rail,80);f.Ring(1.11f,.01f,.007f,Ink,80);
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI*2/8;Vector3 n=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                f.Tube(new[]{n*1.03f,n*1.18f},.015f,Rail);
                f.Tube(new[]{n*1.16f+Vector3.up*.047f,n*1.23f,n*1.16f-Vector3.up*.047f,n*1.09f},.012f,Rail,true,5);
            }
            return f.Finish("Mirror moon • engraved silver fracture iris");
        }
    }
}
