using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Three walkable courses within each outer STATIC island.
    /// There is no staircase over a gap or on a moving carrier.</summary>
    public static class SkyGateSteps {
        public const float TopOffset=.50f;
        static List<Vector2> Clip(List<Vector2> source,Vector2 normal,float limit){
            var result=new List<Vector2>();if(source.Count==0)return result;
            var a=source[source.Count-1];float old=Vector2.Dot(a,normal)-limit;
            foreach(var b in source){
                float d=Vector2.Dot(b,normal)-limit;
                if((old<=0)!=(d<=0))result.Add(Vector2.Lerp(a,b,old/(old-d)));
                if(d<=0)result.Add(b);a=b;old=d;
            }
            return result;
        }
        static float Area(List<Vector2> p){float a=0;for(int i=0;i<p.Count;i++){var u=p[i];var v=p[(i+1)%p.Count];a+=u.x*v.y-u.y*v.x;}return Mathf.Abs(a)*.5f;}
        static Mesh Make(string name,List<Vector2> p,float level,float bottom,Func<string,Mesh,Mesh> save){
            var v=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>()};
            Vector3 P(Vector2 x,float h)=>new Vector3(x.x,CitadelTerrain.HeightFor("sky",x.x,x.y)+h,x.y);
            void Tri(Vector3 a,Vector3 b,Vector3 c,int material){
                if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-8f)return;
                int k=v.Count;foreach(var pos in new[]{a,b,c}){v.Add(pos);uv.Add(material==0?new Vector2(pos.x*.63f,pos.z*.63f):new Vector2((pos.x+pos.z)*.62f,pos.y*.66f));}
                ids[material].AddRange(new[]{k,k+1,k+2});
            }
            var center=Vector2.zero;foreach(var x in p)center+=x;center/=p.Count;
            for(int i=0;i<p.Count;i++){
                var a=p[i];var b=p[(i+1)%p.Count];
                Tri(P(center,level),P(b,level),P(a,level),0);
                Tri(P(a,level),P(b,level),P(b,bottom),1);Tri(P(a,level),P(b,bottom),P(a,bottom),1);
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=2;for(int k=0;k<2;k++)mesh.SetTriangles(ids[k],k);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return save(name,mesh);
        }
        public static Collider[] Create(ArenaSpec spec,ArtCatalog art,Transform floorRoot,Func<string,Mesh,Mesh> save){
            var result=new List<Collider>();float[] edges={1.35f,2.22f,3.10f,6.46f},levels={.17f,.335f,TopOffset},widths={4.62f,4.45f,4.34f};
            for(int floor=1;floor<spec.floors.Length;floor++){
                var def=spec.floors[floor];if(def.move!=null&&def.move.period>0)continue;
                var axis=new Vector2(def.x,def.z).normalized;
                var tangent=new Vector2(-axis.y,axis.x);
                var root=floorRoot.Find("Floor "+floor);
                for(int tier=0;tier<3;tier++)foreach(var tile in root.GetComponentsInChildren<TerrainTile>()){
                    var p=new List<Vector2>(tile.boundary);
                    p=Clip(p,tangent,widths[tier]);p=Clip(p,-tangent,widths[tier]);p=Clip(p,axis,edges[tier+1]);p=Clip(p,-axis,-edges[tier]);
                    if(p.Count<3||Area(p)<.003f)continue;
                    var piece=new GameObject("Sky outer stair "+tier+" • "+tile.name);piece.transform.SetParent(tile.surface.transform,false);
                    var mesh=Make("sky_outer_step_"+tier+"_"+tile.name,p,levels[tier],tier==0?-.09f:levels[tier-1]-.035f,save);
                    piece.AddComponent<MeshFilter>().sharedMesh=mesh;piece.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("SkyPavingWarm"),art.Material("SkyCarvedStone")};
                    var c=piece.AddComponent<MeshCollider>();c.sharedMesh=mesh;result.Add(c);
                }
            }
            return result.ToArray();
        }
    }
}
