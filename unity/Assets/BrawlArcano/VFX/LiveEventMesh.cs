using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Small original procedural meshes, shared by every instance
    /// of a live-event motif. No Collider, physics mesh, or third party art.</summary>
    public static class LiveEventMesh {
        sealed class Sculpt {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<int> tris=new List<int>();
            readonly List<Color32> colors=new List<Color32>();
            readonly List<Vector2> uv=new List<Vector2>();
            const float Tau=2*Mathf.PI;
            int Vertex(Vector3 p,Color32 c,Vector2 tex){
                int i=v.Count;v.Add(p);colors.Add(c);uv.Add(tex);return i;
            }
            public void Loft(Vector3[] points,Vector2[] radii,int sides,float scallop=0,Color32 color=default){
                int offset=v.Count;
                for(int i=0;i<points.Length;i++){
                    var tangent=(points[Mathf.Min(i+1,points.Length-1)]-points[Mathf.Max(0,i-1)]).normalized;
                    var reference=Mathf.Abs(Vector3.Dot(tangent,Vector3.up))>.92f?Vector3.forward:Vector3.up;
                    var u=(reference-tangent*Vector3.Dot(reference,tangent)).normalized;
                    var w=Vector3.Cross(tangent,u);
                    for(int j=0;j<sides;j++){
                        float a=j*Tau/sides;
                        float r=1+scallop*(.64f*Mathf.Sin(a*5+i*.67f)+.36f*Mathf.Cos(a*3-i*.92f));
                        var p=points[i]+r*(u*Mathf.Cos(a)*radii[i].x+w*Mathf.Sin(a)*radii[i].y);
                        Vertex(p,color,new Vector2(j/(float)sides,i/(float)(points.Length-1)));
                    }
                    if(i>0)for(int j=0;j<sides;j++){
                        int a=offset+(i-1)*sides+j,b=offset+(i-1)*sides+(j+1)%sides;
                        int c=b+sides,d=a+sides;tris.AddRange(new[]{a,b,c,a,c,d});
                    }
                }
                int first=Vertex(points[0],color,Vector2.zero),last=Vertex(points[points.Length-1],color,Vector2.one);
                int ending=offset+(points.Length-1)*sides;
                for(int j=0;j<sides;j++){
                    int k=(j+1)%sides;
                    tris.AddRange(new[]{first,offset+k,offset+j,last,ending+j,ending+k});
                }
            }
            public void Puff(Vector3 center,Vector3 radii,bool eye=false){
                const int rings=10;var points=new Vector3[rings+1];var widths=new Vector2[rings+1];
                for(int i=0;i<=rings;i++){
                    float a=Mathf.PI*i/rings;
                    points[i]=center+Vector3.right*(-Mathf.Cos(a)*radii.x);
                    float f=Mathf.Max(.015f,Mathf.Sin(a));
                    widths[i]=new Vector2(radii.y*f,radii.z*f);
                }
                Loft(points,widths,eye?12:16,eye?0:.035f,eye?new Color32(255,0,0,255):new Color32(0,0,0,255));
            }
            public Mesh Finish(string name){
                var m=new Mesh{name=name};m.SetVertices(v);m.SetTriangles(tris,0);m.SetUVs(0,uv);m.SetColors(colors);
                m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
        public static Mesh Leviathan(){
            var s=new Sculpt();
            // Original elongated cloud-cetacean silhouette, round prow,
            // tapering underbody, swept pectorals and split fluke.
            var centers=new[]{
                new Vector3(-25,-.25f,0),new Vector3(-22,-.35f,0),new Vector3(-18,-.55f,0),new Vector3(-13,-.4f,0),
                new Vector3(-7,0,0),new Vector3(0,.15f,0),new Vector3(6,.55f,0),new Vector3(12,.85f,0),
                new Vector3(17,.7f,0),new Vector3(21,.55f,0),new Vector3(23,.3f,0),new Vector3(24,.1f,0)};
            var profiles=new[]{new Vector2(.47f,.70f),new Vector2(1.05f,1.32f),new Vector2(2.35f,2.3f),new Vector2(4.2f,3.75f),
                new Vector2(6.25f,5.0f),new Vector2(7.3f,6.35f),new Vector2(7.7f,6.9f),new Vector2(7.25f,7.1f),
                new Vector2(5.75f,6.1f),new Vector2(4.0f,4.8f),new Vector2(2.15f,2.7f),new Vector2(.1f,.15f)};
            // Interpolate section centers/radii to remove hard body rings.
            var body=new List<Vector3>();var shape=new List<Vector2>();
            for(int i=0;i<centers.Length-1;i++)for(int j=0;j<3;j++){
                float t=j/3f;float f=t*t*(3-2*t);
                body.Add(Vector3.Lerp(centers[i],centers[i+1],t));shape.Add(Vector2.Lerp(profiles[i],profiles[i+1],f));
            }
            body.Add(centers[centers.Length-1]);shape.Add(profiles[profiles.Length-1]);s.Loft(body.ToArray(),shape.ToArray(),28,.035f);
            // Billows emerge from one side of the large body, not a flock
            // of disconnected spheres. Pectoral and tail shapes are closed.
            for(int sign=-1;sign<=1;sign+=2){
                s.Loft(new[]{new Vector3(8,-1.5f,sign*4.9f),new Vector3(4,-2.65f,sign*9.1f),new Vector3(-1,-3.5f,sign*13.3f),
                    new Vector3(-7,-4.3f,sign*17.5f),new Vector3(-11,-4.7f,sign*18.8f)},
                    new[]{new Vector2(2.1f,4),new Vector2(1.45f,4.1f),new Vector2(.85f,2.95f),new Vector2(.53f,1.9f),new Vector2(.08f,.12f)},20,.035f);
                s.Loft(new[]{new Vector3(-22,.2f,sign*.3f),new Vector3(-25,.5f,sign*4.5f),new Vector3(-28,1.3f,sign*8.8f),
                    new Vector3(-31,2.8f,sign*13.0f),new Vector3(-33,3.4f,sign*14.3f)},
                    new[]{new Vector2(1.2f,2.4f),new Vector2(.95f,4.1f),new Vector2(.75f,3.35f),new Vector2(.39f,1.6f),new Vector2(.08f,.1f)},20,.025f);
                // Cloud fins arched above the forehead give a mythological
                // rather than zoological profile.
                s.Loft(new[]{new Vector3(12,6.1f,sign*2.9f),new Vector3(10.4f,8.3f,sign*3.0f),
                    new Vector3(6.25f,11.1f,sign*3.6f),new Vector3(2.8f,11.9f,sign*4.5f)},
                    new[]{new Vector2(2.1f,1.38f),new Vector2(1.35f,.95f),new Vector2(.71f,.55f),new Vector2(.09f,.11f)},16,.05f);
                s.Puff(new Vector3(15,.0f,sign*5.6f),new Vector3(4.7f,2.8f,2.0f));
                s.Puff(new Vector3(10,3.3f,sign*5.1f),new Vector3(5.8f,3.25f,2.7f));
                s.Puff(new Vector3(1,2.7f,sign*4.65f),new Vector3(6.8f,3.3f,3.0f));
                s.Puff(new Vector3(16,1.6f,sign*6.95f),new Vector3(.95f,.65f,.42f),eye:true);
            }
            s.Puff(new Vector3(10.0f,6.0f,.0f),new Vector3(6.0f,3.75f,3.8f));
            s.Puff(new Vector3(0.7f,5.8f,-.7f),new Vector3(6.9f,3.65f,4.1f));
            s.Puff(new Vector3(-9,4.15f,.7f),new Vector3(5.6f,2.9f,3.65f));
            var mesh=s.Finish("Original sculpted cloud leviathan");
            var bounds=mesh.bounds;bounds.Expand(new Vector3(0,6,3));mesh.bounds=bounds;
            return mesh;
        }
        public static Mesh WindRibbon(){
            var vertices=new List<Vector3>();var triangles=new List<int>();var uv=new List<Vector2>();
            const int segments=32;
            for(int face=0;face<2;face++){
                int start=vertices.Count;
                for(int i=0;i<=segments;i++){
                    float t=i/(float)segments;
                    var c=new Vector3(-24+48*t,-5+12*t+15f*Mathf.Sin(t*Mathf.PI),8.4f*Mathf.Sin(t*4.5f));
                    var width=(face==0?Vector3.forward:Vector3.up)*(.40f+1.38f*Mathf.Sin(t*Mathf.PI));
                    vertices.Add(c-width);vertices.Add(c+width);uv.Add(new Vector2(0,t));uv.Add(new Vector2(1,t));
                    if(i>0){int n=start+2*i;triangles.AddRange(new[]{n-2,n-1,n,n-1,n+1,n});}
                }
            }
            var m=new Mesh{name="Ascending curved wind silk"};m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(triangles,0);m.RecalculateBounds();return m;
        }
    }
}
