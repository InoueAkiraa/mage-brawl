using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;

namespace BrawlArcano.World {
    /// <summary>Game-ready, low, buried root crowns and stone courses.
    /// Roots are clipped by containment, tapered into soil, and share their
    /// mesh with collision, rather than blocking a route with fake scenery.</summary>
    public static class ForestRootLayout {
        public const float ApproachTop=.89f;
        const int Rings=15,Sides=7;
        struct RootSpec {
            public Vector2 point,axis;public float length,width,height,phase;
        }
        static Vector2 Point(RootSpec r,float t,float cross){
            float taper=Mathf.Pow(Mathf.Max(.015f,Mathf.Sin(t*Mathf.PI)),.59f);
            var side=new Vector2(-r.axis.y,r.axis.x);
            float curl=Mathf.Sin(t*Mathf.PI)*.39f+Mathf.Sin(t*2*Mathf.PI+r.phase)*.14f;
            return r.point+r.axis*((t-.5f)*r.length)+side*(curl+cross*r.width*taper);
        }
        static bool Fits(TerrainTile tile,RootSpec r){
            for(int i=0;i<=Rings;i++)for(int k=0;k<=Sides;k++){
                float t=i/(float)Rings,c=Mathf.Cos(k/(float)Sides*Mathf.PI);
                var p=Point(r,t,c);if(!tile.Contains(p.x,p.y)||!tile.TryHeight(p.x,p.y,out _))return false;
            }
            return true;
        }
        static Mesh Make(RootSpec r,TerrainTile tile,bool broken,string name,Func<string,Mesh,Mesh> save){
            var v=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>(),new List<int>()};
            for(int i=0;i<=Rings;i++){
                float t=i/(float)Rings, taper=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.70f);
                if(broken)taper*=.34f+.66f*Mathf.Clamp01(Mathf.Abs(t-.5f)*5);
                for(int k=0;k<=Sides;k++){
                    float a=k/(float)Sides*Mathf.PI;var p=Point(r,t,Mathf.Cos(a));
                    if(!tile.TryHeight(p.x,p.y,out var y))y=CitadelTerrain.HeightFor("forest",p.x,p.y)+.025f;
                    float ridges=1+.09f*Mathf.Sin(k*2.9f+t*5+r.phase);
                    float rise=r.height*taper*Mathf.Sin(a)*ridges;
                    v.Add(new Vector3(p.x,y+rise-.013f,p.y));uv.Add(new Vector2(k/(float)Sides*r.width*1.8f,t*r.length*.65f));
                }
            }
            void Tri(int a,int b,int c,int material){
                if(Vector3.Cross(v[b]-v[a],v[c]-v[a]).sqrMagnitude<1e-8f)return;
                ids[material].Add(a);ids[material].Add(b);ids[material].Add(c);
            }
            for(int i=0;i<Rings;i++){
                if(broken&&i>=6&&i<=8)continue;
                for(int k=0;k<Sides;k++){
                    int a=i*(Sides+1)+k,b=a+1,c=a+Sides+1,d=c+1;
                    // Cross-section order: +side to -side. Along the root
                    // direction this winding gives an upward-facing collider.
                    int mat=k==2||k==3&&i%5<3?2:k==0||k==Sides-1?1:0;
                    Tri(a,c,b,mat);Tri(b,c,d,mat);
                }
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=3;
            for(int i=0;i<3;i++)mesh.SetTriangles(ids[i],i);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return save(name,mesh);
        }
        public static Collider[] Create(ArenaSpec arena,ArtCatalog art,TerrainTile[] tiles,Func<string,Mesh,Mesh> save){
            var result=new List<Collider>(SanctuaryStairs.Courses(art,tiles,save,"Forest","ForestPavingWarm","ForestMasonryMoss",
                new[]{-10.8f,-11.65f,-12.50f,-15.5f},new[]{.55f,.72f,ApproachTop},new[]{5.5f,5.05f,4.65f},.15f));
            // Curated fragments around the ritual path, between the two
            // monumental trunks and on the banks of the northern approach.
            var spots=new[]{new Vector2(5.9f,7.8f),new Vector2(8.6f,4.1f),new Vector2(3.8f,10.5f),
                new Vector2(-3.9f,8.3f),new Vector2(-7.8f,4.5f),new Vector2(7.5f,-3.8f),
                new Vector2(-6.1f,-4.6f),new Vector2(5.9f,-8.5f),new Vector2(-6.1f,-9.5f),
                new Vector2(2.9f,18.1f),new Vector2(-3.6f,21.1f),new Vector2(13.7f,7.4f),
                new Vector2(14.6f,-5.3f),new Vector2(-14.3f,7.5f),new Vector2(-7f,14.1f)};
            Physics.SyncTransforms();
            for(int i=0;i<spots.Length;i++){
                var p=spots[i];var tile=tiles.FirstOrDefault(t=>t.Contains(p.x,p.y));if(!tile)continue;
                if(arena.spawns.Any(s=>Vector2.Distance(p,new Vector2(s.x,s.z))<3.1f))continue;
                if(arena.structures.Any(s=>ArenaMath.SurfaceDistance(s,p.x,p.y)<.18f))continue;
                float yaw=.48f+i*1.47f;var root=new RootSpec{
                    point=p,axis=new Vector2(Mathf.Cos(yaw),Mathf.Sin(yaw)),length=3.25f+(i%3)*.32f,
                    width=.48f+(i%4)*.055f,height=.24f+(ForestGroundLayout.PathDistance(p)>1.8f?.12f:0)+i%3*.025f,phase=i*.72f
                };
                bool fits=false;
                for(int attempt=0;attempt<7&&!fits;attempt++){
                    fits=Fits(tile,root);
                    if(!fits){root.length*=.81f;root.width*=.88f;root.axis=new Vector2(-root.axis.y,root.axis.x);}
                }
                if(!fits||root.length<.85f)continue;
                var child=new GameObject("Exposed root • "+i);child.transform.SetParent(tile.surface.transform,false);
                var view=child.AddComponent<ForestRootSurface>();view.owner=tile;
                view.intact=Make(root,tile,false,"forest_root_"+i+"_intact",save);
                view.fractured=Make(root,tile,true,"forest_root_"+i+"_fractured",save);
                view.surface=child.AddComponent<MeshFilter>();view.surface.sharedMesh=view.intact;
                var ren=child.AddComponent<MeshRenderer>();ren.sharedMaterials=new[]{art.Material("ForestBark"),art.Material("ForestBarkDark"),art.Material("ForestBarkMoss")};view.appearance=ren;
                view.collision=child.AddComponent<MeshCollider>();view.collision.sharedMesh=view.intact;
                result.Add(view.collision);
            }
            return result.ToArray();
        }
    }
}
