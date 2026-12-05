using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Real three-course ritual dais, each course clipped to its
    /// owning central floe sector. The rune is pigmented on the actual top.</summary>
    public static class GlacierDais {
        public const float TopOffset=.51f,Radius=3.65f;
        static List<Vector2> Clip(List<Vector2> src,Vector2 n,float limit){
            var result=new List<Vector2>();if(src.Count==0)return result;
            var a=src[src.Count-1];float old=Vector2.Dot(a,n)-limit;
            foreach(var b in src){float d=Vector2.Dot(b,n)-limit;
                if((old<=0)!=(d<=0))result.Add(Vector2.Lerp(a,b,old/(old-d)));
                if(d<=0)result.Add(b);a=b;old=d;
            }
            return result;
        }
        static float Area(List<Vector2> p){float a=0;for(int i=0;i<p.Count;i++){var u=p[i];var v=p[(i+1)%p.Count];a+=u.x*v.y-u.y*v.x;}return Mathf.Abs(a)*.5f;}
        static Mesh Make(ArenaSpec spec,string name,List<Vector2> p,float level,float bottom,int tier,Func<string,Mesh,Mesh> save){
            var v=new List<Vector3>();var uv=new List<Vector2>();var colors=new List<Color>();var ids=new[]{new List<int>(),new List<int>()};
            Vector3 P(Vector2 x,float h)=>new Vector3(x.x,CitadelTerrain.SurfaceHeight(spec,x.x,x.y)+h,x.y);
            void Tri(Vector3 a,Vector3 b,Vector3 c,int mat){
                if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-8f)return;
                int k=v.Count;foreach(var pos in new[]{a,b,c}){
                    v.Add(pos);uv.Add(mat==0?new Vector2(pos.x*.68f,pos.z*.68f):new Vector2((pos.x+pos.z)*.64f,pos.y*.65f));
                    float n=Mathf.PerlinNoise(pos.x*.8f+32,pos.z*.8f+29);
                    colors.Add(new Color(tier==2?0:.26f+.24f*n,.09f,0,1));
                }
                ids[mat].AddRange(new[]{k,k+1,k+2});
            }
            var center=Vector2.zero;foreach(var q in p)center+=q;center/=p.Count;
            for(int i=0;i<p.Count;i++){
                var a=p[i];var b=p[(i+1)%p.Count];
                Tri(P(center,level),P(b,level),P(a,level),0);
                Tri(P(a,level),P(b,level),P(b,bottom),1);Tri(P(a,level),P(b,bottom),P(a,bottom),1);
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(colors);
            mesh.subMeshCount=2;for(int i=0;i<2;i++)mesh.SetTriangles(ids[i],i);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return save(name,mesh);
        }
        public static Collider[] Create(ArenaSpec spec,ArtCatalog art,Transform floorRoot,Func<string,Mesh,Mesh> save){
            var result=new List<Collider>();float[] radii={Radius,2.94f,2.25f};float[] levels={.17f,.34f,TopOffset};
            var floor=floorRoot.Find("Floor 0");
            for(int tier=0;tier<3;tier++)foreach(var tile in floor.GetComponentsInChildren<TerrainTile>()){
                var p=new List<Vector2>(tile.boundary);const int sides=56;
                for(int k=0;k<sides&&p.Count>=3;k++){
                    float a=(k+.5f)*Mathf.PI*2/sides;
                    p=Clip(p,new Vector2(Mathf.Cos(a),Mathf.Sin(a)),radii[tier]*Mathf.Cos(Mathf.PI/sides));
                }
                if(p.Count<3||Area(p)<.004f)continue;
                var name="glacier_dais_"+tier+"_"+tile.name;
                var mesh=Make(spec,name,p,levels[tier],tier==0?-.065f:levels[tier-1]-.035f,tier,save);
                var root=new GameObject("Glacier ritual course "+tier+" • "+tile.name);root.transform.SetParent(tile.surface.transform,false);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material(tier==2?"GlacierRitualStone":"GlacierGroundBlend"),art.Material("GlacierTrim")};
                var c=root.AddComponent<MeshCollider>();c.sharedMesh=mesh;result.Add(c);
            }
            return result.ToArray();
        }
    }
}
