using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Authored parametric sculpture and ribbons; no collision, asset dependencies
    /// or runtime random state. Coordinates are in metres.</summary>
    public static class GlacierEventMesh {
        public static Mesh Curtain(){
            var p=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            const int segments=80,rows=7;
            for(int i=0;i<=segments;i++){
                float u=i/(float)segments,x=(u-.5f)*84;
                float bottom=4.1f*Mathf.Sin(u*8.7f)+3.4f*Mathf.Sin(u*3.4f+1.5f)+1.5f*Mathf.Sin(u*24.8f);
                float high=15.5f+10.3f*Mathf.Sin(u*Mathf.PI)+4.7f*Mathf.Sin(u*12.7f+.5f);
                for(int j=0;j<=rows;j++){
                    float v=j/(float)rows;
                    float z=-.0044f*x*x+5.7f*Mathf.Sin(u*9f+v*.8f)+1.2f*Mathf.Sin(u*37+v*2.6f);
                    p.Add(new Vector3(x+v*2.2f*Mathf.Sin(u*8.1f),bottom+v*high,z+v*2.7f));
                    uv.Add(new Vector2(u,v));
                    if(i>0&&j>0){
                        int n=i*(rows+1)+j;
                        tri.AddRange(new[]{n-rows-2,n-rows-1,n-1,n-1,n-rows-1,n});
                    }
                }
            }
            var m=new Mesh{name="Folded polar aurora curtain"};m.SetVertices(p);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateBounds();
            // Include the deterministic vertex animation's displacement.
            var bounds=m.bounds;bounds.Expand(new Vector3(0,2.4f,5.8f));m.bounds=bounds;return m;
        }
        public static Mesh Drift(){
            var p=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            const int n=36;
            for(int i=0;i<=n;i++){
                float t=i/(float)n;var c=new Vector3(-19+38*t,2.5f*Mathf.Sin(t*Mathf.PI)+5.5f*t,3.6f*Mathf.Sin(t*6.2f));
                var width=new Vector3(0,1,.2f)*(.38f+2.05f*Mathf.Sin(t*Mathf.PI));
                p.Add(c-width);p.Add(c+width);uv.Add(new Vector2(0,t));uv.Add(new Vector2(1,t));
                if(i>0){int k=i*2;tri.AddRange(new[]{k-2,k-1,k,k-1,k+1,k});}
            }
            var m=new Mesh{name="Blown ice powder veil"};m.SetVertices(p);m.SetUVs(0,uv);m.SetTriangles(tri,0);m.RecalculateBounds();return m;
        }
        sealed class Sculptor {
            readonly List<Vector3> vertices=new List<Vector3>(),normals=new List<Vector3>();
            readonly List<Color> colors=new List<Color>();
            readonly List<int> indices=new List<int>();
            readonly System.Random rng;
            public Sculptor(uint seed){rng=new System.Random(unchecked((int)seed)^638717);}
            float Next()=> (float)rng.NextDouble();
            void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,float grade,bool radiant=false){
                var dir=Vector3.Cross(b-a,c-a);
                if(dir.sqrMagnitude<.00001f)return;
                if(Vector3.Dot(dir,outward)<0){var v=b;b=c;c=v;dir=-dir;}
                var n=dir.normalized;
                var tint=new Color(Mathf.Clamp01(grade+(Next()-.5f)*.24f),
                    Mathf.Clamp01((n.y-.2f)*.66f+(Next()-.5f)*.09f),
                    .3f+Next()*.55f,radiant?1:0);
                int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
                for(int j=0;j<3;j++){colors.Add(tint);normals.Add(n);indices.Add(i+j);}
            }
            // Broken, chiseled polygon rings with upper-facing frost pigment.
            public void Stone(Vector3 start,Vector3 end,Vector2 width,float grade,int sides=8,bool glow=false){
                Profile(new[]{start,Vector3.Lerp(start,end,.24f),Vector3.Lerp(start,end,.70f),end},
                    new[]{width*.68f,width,width*.9f,width*.35f},grade,sides,glow);
            }
            public void Profile(Vector3[] center,Vector2[] width,float grade,int sides=10,bool radiant=false){
                Vector3 axis=(center[^1]-center[0]).normalized;
                var reference=Mathf.Abs(Vector3.Dot(axis,Vector3.forward))>.9f?Vector3.right:Vector3.forward;
                var right=Vector3.Cross(axis,reference).normalized;
                var front=Vector3.Cross(right,axis).normalized;
                var rings=new Vector3[center.Length,sides];
                for(int i=0;i<center.Length;i++)for(int j=0;j<sides;j++){
                    float a=(j+.5f)*Mathf.PI*2/sides;
                    float r=.87f+.19f*Next(),slant=(Next()-.5f)*Mathf.Min(width[i].x,width[i].y)*.12f;
                    rings[i,j]=center[i]+right*(Mathf.Cos(a)*width[i].x*r)+front*(Mathf.Sin(a)*width[i].y*r)+axis*slant;
                }
                for(int i=0;i<center.Length-1;i++)for(int j=0;j<sides;j++){
                    int k=(j+1)%sides;var a=rings[i,j];var b=rings[i,k];var c=rings[i+1,k];var d=rings[i+1,j];
                    var outward=(a+b+c+d)*.25f-(center[i]+center[i+1])*.5f;
                    Triangle(a,b,d,outward,grade,radiant);Triangle(b,c,d,outward,grade,radiant);
                }
                for(int j=0;j<sides;j++){
                    int k=(j+1)%sides;
                    Triangle(center[0],rings[0,j],rings[0,k],-axis,grade,radiant);
                    int last=center.Length-1;Triangle(center[last],rings[last,k],rings[last,j],axis,grade,radiant);
                }
            }
            public void Emblem(Vector3 a,Vector3 b,float width){
                var side=Vector3.Cross(Vector3.forward,(b-a).normalized)*width;
                Triangle(a-side,a+side,b+side,Vector3.forward,.9f,true);
                Triangle(a-side,b+side,b-side,Vector3.forward,.9f,true);
            }
            public void Eye(Vector3 c,float sign){
                // Narrow, angular, luminous ice behind a projecting brow.
                var a=c+new Vector3(-1.45f,-.20f,0);var b=c+new Vector3(1.45f,.3f*sign,0);
                var d=c+new Vector3(.93f*sign,-.66f,.1f);
                Triangle(a,b,d,Vector3.forward,.9f,true);
            }
            public Mesh Finish(){
                var m=new Mesh{name="Glacial titan • mineral effigy"};
                m.SetVertices(vertices);m.SetNormals(normals);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateBounds();return m;
            }
        }
        public static Mesh Titan(uint seed){
            var a=new Sculptor(seed);
            // Lower torso and rib armour: broad angular silhouette, long
            // shoulders and irregular rock courses, not a rounded robot.
            a.Profile(new[]{new Vector3(0,-6,0),new Vector3(0,2,0),new Vector3(0,10,-.2f),new Vector3(0,22,0),
                new Vector3(0,29,0),new Vector3(0,34,0)},
                new[]{new Vector2(8,5),new Vector2(10,6),new Vector2(11,6.4f),new Vector2(14,8.4f),new Vector2(12,6.5f),new Vector2(4.4f,3.6f)},.43f,12);
            a.Stone(new Vector3(0,29,-1),new Vector3(0,36,-.15f),new Vector2(4.1f,4.2f),.34f,9);
            // Chiseled jaw, sloped cheek planes, elongated forehead crown.
            a.Profile(new[]{new Vector3(0,33,1.25f),new Vector3(0,36,.80f),new Vector3(0,40,0),
                new Vector3(0,45,-.5f),new Vector3(0,48,-1)},
                new[]{new Vector2(2.9f,2.4f),new Vector2(4.6f,3.6f),new Vector2(5.2f,4.6f),
                    new Vector2(4.7f,4.0f),new Vector2(2.45f,2.65f)},.53f,10);
            foreach(float side in new[]{-1f,1f}){
                a.Stone(new Vector3(side*3.7f,36.3f,1.4f),new Vector3(side*4.3f,42,1.0f),new Vector2(1.8f,2.7f),.64f,7);
                a.Stone(new Vector3(side*.65f,42.20f,4.20f),new Vector3(side*4.1f,43.15f,3.20f),new Vector2(.8f,1.1f),.28f,7);
                a.Eye(new Vector3(side*2.45f,40.8f,4.72f),side);
                // Crystal crown like ice spires formed on the massif.
                a.Stone(new Vector3(side*3.5f,44,-2),new Vector3(side*6.3f,51.5f,-3.7f),new Vector2(2.0f,1.8f),.82f,7);
                for(int i=0;i<3;i++){
                    float x=side*(9.4f+i*2.5f);
                    a.Stone(new Vector3(x,25-i*.7f,-2.5f),new Vector3(x+side*2,34.8f+i*.9f,-4.0f),new Vector2(2.3f,2.4f),.82f,7);
                }
            }
            a.Stone(new Vector3(0,45,-1),new Vector3(-.5f,54,-3.1f),new Vector2(2.0f,1.85f),.79f,8);
            a.Stone(new Vector3(0,39.3f,4.25f),new Vector3(0,42.6f,4.1f),new Vector2(.8f,1.05f),.57f,6);
            a.Stone(new Vector3(0,30.6f,4.1f),new Vector3(0,36.4f,4),new Vector2(2.2f,1.8f),.72f,7);
            // A massive bent pair of arms brace the emerging giant against
            // two ancient rock courses. They remain wholly beyond any floor.
            for(int j=0;j<2;j++){
                float side=j==0?-1:1;
                var shoulder=new Vector3(side*13,26,0);
                var elbow=new Vector3(side*20,15.5f,j==0?-.7f:2);
                var wrist=new Vector3(side*24,j==0?5.3f:10.7f,3.0f);
                a.Stone(shoulder,elbow,new Vector2(5.8f,4.7f),.43f,9);
                a.Stone(elbow,wrist,new Vector2(4.6f,3.85f),.48f,8);
                a.Stone(wrist,wrist+new Vector3(side*2.1f,-2.0f,1),new Vector2(3.3f,2.7f),.64f,8);
                for(int i=0;i<4;i++){
                    var p=wrist+new Vector3(side*(.8f+i*.77f),-1.0f,2.1f-i*.75f);
                    a.Stone(p,p+new Vector3(side*.8f,-3.8f+i*.36f,.8f),new Vector2(.7f,.75f),.73f,6);
                }
                a.Stone(elbow+new Vector3(0,0,-1),elbow+new Vector3(side*3.5f,4.7f,-4.4f),new Vector2(2,2.1f),.72f,7);
                // Split plates reveal luminous seams in dark glacial rock.
                a.Stone(new Vector3(side*3.5f,20,7),new Vector3(side*11,25,4),new Vector2(1.1f,1.1f),.82f,6);
                a.Emblem(new Vector3(side*2.8f,22.0f,8.55f),new Vector3(side*6.3f,25.5f,7),.16f);
                a.Emblem(new Vector3(side*2.8f,22.0f,8.55f),new Vector3(side*4.9f,18.5f,7.85f),.16f);
            }
            var chest=new[]{new Vector3(0,17.5f,8.65f),new Vector3(2.8f,21,8.5f),new Vector3(0,25.0f,8.2f),new Vector3(-2.8f,21,8.5f)};
            for(int i=0;i<4;i++)a.Emblem(chest[i],chest[(i+1)%4],.23f);
            a.Emblem(new Vector3(0,18.1f,8.8f),new Vector3(0,24.4f,8.4f),.19f);
            return a.Finish();
        }
    }
}
