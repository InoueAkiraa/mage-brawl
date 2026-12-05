using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Original, low-poly astronomical engravings in world space:
    /// no sprite billboard standing in for the instrument, no collider.</summary>
    public static class CelestialEventMesh {
        sealed class Engraving {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<int> indices=new List<int>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<Color> colors=new List<Color>();
            public void Tube(Vector3[] path,float radius,Color color,bool closed=false,bool trailing=false,int sides=6){
                int start=vertices.Count,n=path.Length;
                for(int i=0;i<n;i++){
                    var tangent=(path[closed?(i+1)%n:Mathf.Min(i+1,n-1)]-path[closed?(i+n-1)%n:Mathf.Max(i-1,0)]).normalized;
                    var u=Vector3.Cross(tangent,Mathf.Abs(tangent.y)>.92f?Vector3.forward:Vector3.up).normalized;
                    var v=Vector3.Cross(tangent,u);
                    float t=i/(float)Mathf.Max(1,n-1);
                    for(int j=0;j<sides;j++){
                        float a=j*Mathf.PI*2/sides;
                        vertices.Add(path[i]+radius*(u*Mathf.Cos(a)+v*Mathf.Sin(a)));
                        uv.Add(new Vector2(t,j/(float)sides));
                        var c=color;c.a*=trailing?Mathf.Sin(t*Mathf.PI):1;colors.Add(c);
                    }
                }
                int links=closed?n:n-1;
                for(int i=0;i<links;i++)for(int j=0;j<sides;j++){
                    int a=start+i*sides+j,b=start+i*sides+(j+1)%sides,c=start+((i+1)%n)*sides+(j+1)%sides,d=start+((i+1)%n)*sides+j;
                    indices.AddRange(new[]{a,b,c,a,c,d});
                }
            }
            public void Circle(float radius,float width,Color color,int points=144){
                var path=new Vector3[points];
                for(int i=0;i<points;i++){float a=i*2*Mathf.PI/points;path[i]=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);}
                Tube(path,width,color,true);
            }
            public Mesh Finish(string name){
                var m=new Mesh{name=name};m.SetVertices(vertices);m.SetTriangles(indices,0);m.SetUVs(0,uv);m.SetColors(colors);m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
        static Vector3 On(float a,float r)=>new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
        public static Mesh Armillary(){
            var e=new Engraving();var ink=new Color(.68f,.83f,.90f,.78f);var bright=new Color(1,.82f,.43f,1);
            e.Circle(.985f,.0075f,bright);e.Circle(1.025f,.005f,ink);
            e.Circle(.944f,.0028f,new Color(.76f,.91f,1,.62f));
            for(int i=0;i<60;i++){
                float a=i*Mathf.PI*2/60;
                e.Tube(new[]{On(a,.985f),On(a,i%5==0?.934f:.969f)},i%5==0?.0058f:.0032f,bright);
                if(i%5==0){
                    var p=On(a,1.025f);var tangent=On(a+Mathf.PI/2,1);
                    var radial=On(a,1);
                    e.Tube(new[]{p+radial*.012f,p+tangent*.018f+radial*.035f,p+radial*.058f,p-tangent*.018f+radial*.035f},
                        .0037f,bright,true);
                }
            }
            return e.Finish("Archive • forged astral armillary");
        }
        public static Mesh Constellation(){
            var e=new Engraving();var gold=new Color(1,.76f,.35f,.94f);var ice=new Color(.53f,.92f,1,.88f);
            Vector3[] p={new Vector3(-.75f,-.26f,0),new Vector3(-.37f,.18f,0),new Vector3(-.04f,-.08f,0),new Vector3(.22f,.36f,0),
                new Vector3(.64f,.21f,0),new Vector3(.81f,-.14f,0),new Vector3(.15f,-.54f,0)};
            e.Tube(new[]{p[0],p[1],p[2],p[3],p[4],p[5]},.0105f,ice);
            e.Tube(new[]{p[2],p[6],p[5]},.0068f,gold);
            for(int i=0;i<p.Length;i++){
                float r=i==2?.112f:.059f;var v=p[i];
                e.Tube(new[]{v+Vector3.up*r,v+Vector3.right*r*.46f,v-Vector3.up*r,v-Vector3.right*r*.46f},.0095f,gold,true);
                e.Tube(new[]{v+Vector3.left*r*.8f,v+Vector3.right*r*.8f},.0075f,ice);
            }
            // Surround the engraved constellation with broken orbital arcs.
            for(int k=0;k<3;k++){
                var path=new Vector3[43];
                for(int j=0;j<path.Length;j++){float a=k*2*Mathf.PI/3+j/(float)(path.Length-1)*1.67f;path[j]=new Vector3(.91f*Mathf.Cos(a),.72f*Mathf.Sin(a),-.02f);}
                e.Tube(path,.006f,gold,false,true);
            }
            return e.Finish("Archive • constellation tablets");
        }
        public static Mesh IslandWake(){
            var e=new Engraving();
            for(int k=0;k<3;k++){
                var path=new Vector3[45];float radius=1+(k-1)*.026f;
                for(int i=0;i<path.Length;i++){
                    float a=-.74f+i/(float)(path.Length-1)*.78f;
                    path[i]=On(a,radius)+Vector3.up*((k-1)*.012f+Mathf.Sin(a*5)*.012f);
                }
                e.Tube(path,k==1?.008f:.0038f,k==1?new Color(1,.88f,.56f,1):new Color(.46f,.92f,1,.65f),false,true);
            }
            return e.Finish("Procession • three woven orbit wakes");
        }
    }
}
