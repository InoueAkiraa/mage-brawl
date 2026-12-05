using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Central observatory foundation. Four physically traversable risers,
    /// each 18 cm, in the reinforced core. No invisible platform over fragile sectors.</summary>
    public static class CitadelTerrace {
        public const float Base=0.82f,Step=.18f,Radius=6.15f,Top=Base+Step*4;
        static Mesh Ring(int tier,float outer,float inner,float y,Func<string,Mesh,Mesh> save){
            int n=40;var v=new List<Vector3>();var uv=new List<Vector2>();var tris=new[]{new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int m){
                int q=v.Count;foreach(var p in new[]{a,b,c,d}){v.Add(p);uv.Add(new Vector2((p.x+p.z)*.53f,p.y*.75f+p.z*.13f));}
                tris[m].AddRange(new[]{q,q+1,q+2,q,q+2,q+3});
            }
            Vector3 P(float r,float a,float h)=>new Vector3(Mathf.Cos(a)*r,h,Mathf.Sin(a)*r);
            for(int i=0;i<n;i++){
                float a=(i+.022f)*Mathf.PI*2/n,b=(i+.978f)*Mathf.PI*2/n;
                int mat=i%7==0?1:0;float bevel=.039f+.009f*Mathf.Sin((i+tier)*2.2f);
                Quad(P(inner,a,y),P(inner,b,y),P(outer-bevel,b,y),P(outer-bevel,a,y),mat);
                Quad(P(outer-bevel,a,y),P(outer-bevel,b,y),P(outer,b,y-bevel),P(outer,a,y-bevel),1);
                Quad(P(outer,a,y-bevel),P(outer,b,y-bevel),P(outer,b,y-Step),P(outer,a,y-Step),2);
                if(tier<3&&(i+tier*13)%6==1){
                    // Damp moss follows the visible stone riser, not an
                    // extra collision plane on the stair approach.
                    float c=Mathf.Lerp(a,b,.18f),d=Mathf.Lerp(a,b,.62f);
                    Quad(P(outer+.006f,c,y-bevel-.036f),P(outer+.006f,d,y-bevel-.045f),
                        P(outer+.006f,d,y-Step+.018f),P(outer+.006f,c,y-Step+.018f),3);
                }
            }
            var mesh=new Mesh{name="Observatory stone course "+tier};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=4;for(int i=0;i<4;i++)mesh.SetTriangles(tris[i],i);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return save("citadel_terrace_course_"+tier,mesh);
        }
        public static Collider[] Create(ArtCatalog art,Transform parent,Func<string,Mesh,Mesh> save){
            var root=new GameObject("Observatory · four stone terraces (walkable)");root.transform.SetParent(parent,false);
            var colliders=new List<Collider>();
            for(int i=0;i<4;i++){
                float outer=Radius-i*.62f,inner=i==3?.05f:outer-.62f,y=Base+Step*(i+1);
                var tier=new GameObject("Carved step "+(i+1));tier.transform.SetParent(root.transform,false);
                tier.AddComponent<MeshFilter>().sharedMesh=Ring(i,outer,inner,y,save);
                tier.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("CitadelAshlar"),art.Material("CitadelTrim"),art.Material("CitadelRecess"),art.Material("CitadelMoss")};
                var holder=new GameObject("Walkable step collider");holder.transform.SetParent(tier.transform,false);
                holder.transform.localPosition=Vector3.up*y;holder.transform.localScale=new Vector3(outer,Step,outer);
                var c=holder.AddComponent<MeshCollider>();c.sharedMesh=art.diskMesh;colliders.Add(c);
            }
            return colliders.ToArray();
        }
    }
}
