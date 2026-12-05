using System;
using System.Collections.Generic;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Open, bevelled ashlar arch crown. Individual voussoirs,
    /// restrained mouldings and an original keystone relief, never a solid
    /// panel or a hidden collision volume. Reused on the exterior piers.</summary>
    public static class CitadelArch {
        public static Mesh Crown(Func<string,Mesh,Mesh> save){
            const int count=13;
            var verts=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat){
                int n=verts.Count;
                foreach(var p in new[]{a,b,c,d}){verts.Add(p);uv.Add(new Vector2(p.x*.65f+p.z*.30f,p.y*.65f));}
                ids[mat].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            void Tri(Vector3 a,Vector3 b,Vector3 c,int mat){
                int n=verts.Count;foreach(var p in new[]{a,b,c}){verts.Add(p);uv.Add(new Vector2(p.x*.65f+p.z*.30f,p.y*.65f));}
                ids[mat].AddRange(new[]{n,n+1,n+2});
            }
            Vector3 P(float radius,float angle,float z)=>new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,z);
            for(int j=0;j<count;j++){
                // A wider carved keystone and correlated irregular masonry,
                // small real joints rather than dark painted stripes.
                float a=(j+.011f)*Mathf.PI/count,b=(j+.989f)*Mathf.PI/count;
                float inner=2.50f,outer=j==count/2?3.18f:3.035f+.028f*Mathf.Sin(j*2.3f);
                float half=j==count/2?.57f:.47f+.018f*Mathf.Sin(j*.7f);
                float bevel=.036f+.012f*(.5f+.5f*Mathf.Cos(j*1.7f));
                var profile=new[]{
                    new Vector2(inner+bevel,-half),new Vector2(outer-bevel,-half),
                    new Vector2(outer,-half+bevel),new Vector2(outer,half-bevel),
                    new Vector2(outer-bevel,half),new Vector2(inner+bevel,half),
                    new Vector2(inner,half-bevel),new Vector2(inner,-half+bevel)
                };
                for(int k=0;k<profile.Length;k++){
                    int q=(k+1)%profile.Length;
                    int mat=k%2==1?1:j==count/2||j%4==0?1:0;
                    Face(P(profile[k].x,a,profile[k].y),P(profile[k].x,b,profile[k].y),
                         P(profile[q].x,b,profile[q].y),P(profile[q].x,a,profile[q].y),mat);
                }
                for(int k=1;k<profile.Length-1;k++){
                    Tri(P(profile[0].x,a,profile[0].y),P(profile[k+1].x,a,profile[k+1].y),P(profile[k].x,a,profile[k].y),0);
                    Tri(P(profile[0].x,b,profile[0].y),P(profile[k].x,b,profile[k].y),P(profile[k+1].x,b,profile[k+1].y),0);
                }
                // Narrow connected stone mortar ring, recessed behind both
                // fronts, prevents the joints from glowing white against sky.
                float ma=j*Mathf.PI/count,mb=(j+1)*Mathf.PI/count;
                Face(P(2.54f,ma,-.37f),P(2.54f,mb,-.37f),P(3.01f,mb,-.37f),P(3.01f,ma,-.37f),3);
                Face(P(2.54f,ma,.37f),P(3.01f,ma,.37f),P(3.01f,mb,.37f),P(2.54f,mb,.37f),3);
                // Raised narrow carved bands on both faces. Physical thickness
                // is visible from oblique views; the vault opening stays open.
                foreach(int side in new[]{-1,1}){
                    float z=side*(half+.026f),r1=outer-.17f,r2=outer-.075f;
                    var u=P(r1,a,z);var v=P(r1,b,z);var x=P(r2,b,z);var y=P(r2,a,z);
                    if(side<0)Face(u,v,x,y,1);else Face(u,y,x,v,1);
                    if(side<0)Face(P(r2,a,-half),y,x,P(r2,b,-half),1);
                    else Face(P(r2,a,half),P(r2,b,half),x,y,1);
                }
            }
            // Bronze lozenge centered on the keystone, shallow raised
            // quatrefoil language shared with the observatory metal inlays.
            foreach(int side in new[]{-1,1}){
                float z=side*.598f;float y=2.85f;float h=.19f,w=.15f,t=.035f;
                var p=new[]{new Vector3(0,y+h,z),new Vector3(w,y,z),new Vector3(0,y-h,z),new Vector3(-w,y,z)};
                var q=new[]{new Vector3(0,y+h-t,z),new Vector3(w-t,y,z),new Vector3(0,y-h+t,z),new Vector3(-w+t,y,z)};
                for(int k=0;k<4;k++){int n=(k+1)%4;if(side<0)Face(p[k],p[n],q[n],q[k],2);else Face(p[k],q[k],q[n],p[n],2);}
            }
            var mesh=new Mesh{name="Observatory moulded voussoirs"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.subMeshCount=4;
            for(int i=0;i<4;i++)mesh.SetTriangles(ids[i],i);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return save("citadel_kitbash_arch_crown",mesh);
        }
    }
}
