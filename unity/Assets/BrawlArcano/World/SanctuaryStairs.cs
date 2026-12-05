using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Three low limestone courses clipped to each actual floor
    /// sector. A sector collapse disables its stair fragment and collider.</summary>
    public static class SanctuaryStairs {
        public const float Top=.60f;
        static List<Vector2> Clip(List<Vector2> points,Vector2 normal,float limit){
            var next=new List<Vector2>();if(points.Count==0)return next;
            var prev=points[points.Count-1];float old=Vector2.Dot(prev,normal)-limit;
            foreach(var point in points){
                float d=Vector2.Dot(point,normal)-limit;
                if((d<=0)!=(old<=0))next.Add(Vector2.Lerp(prev,point,old/(old-d)));
                if(d<=0)next.Add(point);prev=point;old=d;
            }
            return next;
        }
        static float Area(List<Vector2> p){float q=0;for(int i=0;i<p.Count;i++){var a=p[i];var b=p[(i+1)%p.Count];q+=a.x*b.y-a.y*b.x;}return Mathf.Abs(q)*.5f;}
        static Mesh Make(string name,List<Vector2> p,float y,float lower,Func<string,Mesh,Mesh> save){
            var v=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>()};
            Vector3 P(Vector2 a,float h)=>new Vector3(a.x,h,a.y);
            void Tri(Vector3 a,Vector3 b,Vector3 c,int mat,bool wall=false){
                if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-8f)return;
                int i=v.Count;foreach(var x in new[]{a,b,c}){v.Add(x);uv.Add(wall?new Vector2((x.x+x.z)*.59f,x.y*.69f):new Vector2(x.x*.59f,x.z*.59f));}
                ids[mat].AddRange(new[]{i,i+1,i+2});
            }
            var center=Vector2.zero;foreach(var a in p)center+=a;center/=p.Count;
            for(int i=0;i<p.Count;i++){
                var a=p[i];var b=p[(i+1)%p.Count];
                // The physical top exactly matches the rendered mesh.
                Tri(P(center,y),P(b,y),P(a,y),0);
                Tri(P(a,y),P(b,y),P(b,lower),1,true);Tri(P(a,y),P(b,lower),P(a,lower),1,true);
            }
            var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=2;for(int i=0;i<2;i++)m.SetTriangles(ids[i],i);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return save(name,m);
        }
        public static Collider[] Create(ArtCatalog art,TerrainTile[] tiles,Func<string,Mesh,Mesh> save){
            var result=new List<Collider>();
            // Front tread at z=-21.5, next at -22.34 and raised dais under sealed gate.
            float[] edges={-21.50f,-22.34f,-23.18f,-26.42f};float[] levels={.26f,.43f,Top};
            for(int tier=0;tier<3;tier++){
                foreach(var tile in tiles){
                    var p=new List<Vector2>(tile.boundary);
                    // Flared approach: the central spawn sectors stay protected, while
                    // the outer lower courses extend across destructible side sectors.
                    float w=tier==0?7.8f:tier==1?6.6f:5.35f;
                    p=Clip(p,Vector2.right,w);p=Clip(p,Vector2.left,w);
                    p=Clip(p,Vector2.up,edges[tier]);p=Clip(p,Vector2.down,-edges[tier+1]);
                    if(p.Count<3||Area(p)<.003f)continue;
                    var name="Sanctuary stair "+tier+" • "+tile.name;
                    var piece=new GameObject(name);piece.transform.SetParent(tile.surface.transform,false);
                    var mesh=Make("sanctuary_stair_"+tier+"_"+tile.name,p,levels[tier],tier==0?-.24f:levels[tier-1]-.035f,save);
                    piece.AddComponent<MeshFilter>().sharedMesh=mesh;
                    piece.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("SanctuaryPavingWarm"),art.Material("SanctuaryTrim")};
                    var c=piece.AddComponent<MeshCollider>();c.sharedMesh=mesh;result.Add(c);
                }
            }
            return result.ToArray();
        }
    }
}
