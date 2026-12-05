using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.World {
    /// <summary>Three real low limestone risers in the reinforced central island.
    /// Collider uses the exact rendered stone surface, not a fake bridge.</summary>
    public static class SkyTerrace {
        public const float Radius=2.30f,Top=.59f;
        static Mesh Course(int tier,float outer,float inner,float y,float lower,Func<string,Mesh,Mesh> save){
            const int sides=48;var v=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>(),new List<int>()};
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat){
                int i=v.Count;foreach(var p in new[]{a,b,c,d}){v.Add(p);uv.Add(new Vector2(p.x*.65f+p.y*.25f,p.z*.65f+p.y*.18f));}
                ids[mat].AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            void Tri(Vector3 a,Vector3 b,Vector3 c,int mat){
                int i=v.Count;foreach(var p in new[]{a,b,c}){v.Add(p);uv.Add(new Vector2(p.x*.65f+p.y*.25f,p.z*.65f+p.y*.18f));}
                ids[mat].AddRange(new[]{i,i+1,i+2});
            }
            Vector3 P(float r,float q,float h)=>new Vector3(Mathf.Cos(q)*r,h,Mathf.Sin(q)*r);
            for(int i=0;i<sides;i++){
                float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;
                if(inner<.001f)Tri(Vector3.up*y,P(outer-.06f,b,y),P(outer-.06f,a,y),0);
                else Quad(P(inner,a,y),P(inner,b,y),P(outer-.06f,b,y),P(outer-.06f,a,y),0);
                Quad(P(outer-.06f,a,y),P(outer-.06f,b,y),P(outer,b,y-.035f),P(outer,a,y-.035f),1);
                Quad(P(outer,a,y-.035f),P(outer,b,y-.035f),P(outer,b,lower),P(outer,a,lower),0);
                // Brass band forms part of the carved course, above but
                // flush enough to be traversable. No collision gap in tread.
                if(i%4!=3)Quad(P(outer-.10f,a,y+.005f),P(outer-.10f,b,y+.005f),P(outer-.072f,b,y+.005f),P(outer-.072f,a,y+.005f),2);
            }
            var m=new Mesh{name="Sky relic limestone course "+tier};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=ids.Length;for(int i=0;i<ids.Length;i++)m.SetTriangles(ids[i],i);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            return save("sky_relic_terrace_"+tier,m);
        }
        public static Collider[] Create(ArtCatalog art,Transform parent,Func<string,Mesh,Mesh> save){
            var root=new GameObject("Three walkable relic steps • protected core");root.transform.SetParent(parent,false);
            var cols=new List<Collider>();for(int i=0;i<3;i++){
                float radius=Radius-i*.45f,y=.25f+i*.17f,inner=i==2?0:radius-.45f,lower=i==0?-.09f:y-.17f;
                var piece=new GameObject("Limestone step "+(i+1));piece.transform.SetParent(root.transform,false);
                var mesh=Course(i,radius,inner,y,lower,save);piece.AddComponent<MeshFilter>().sharedMesh=mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("SkyPaving"),art.Material("SkyCarvedStone"),art.Material("SkyBronze")};
                var c=piece.AddComponent<MeshCollider>();c.sharedMesh=mesh;cols.Add(c);
            }
            return cols.ToArray();
        }
    }
}
