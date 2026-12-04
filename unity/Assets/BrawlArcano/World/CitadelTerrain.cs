using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;

namespace BrawlArcano.World {
    /// <summary>Deterministic original stonework, clipped to a polygonal island. Shared
    /// elevation samples keep the physical floor connected across sector boundaries.
    /// Each visual slab has an independent chipped bevel and a continuous mortar bed.</summary>
    public static class CitadelTerrain {
        const int Sides=64;
        const float Sector=6f;
        const float Cell=2f;
        const float Bed=-.13f;
        public static float Height(float x,float z){
            float r=Mathf.Sqrt(x*x+z*z);
            float natural=.31f*Mathf.Sin(x*.18f+z*.12f)+.24f*Mathf.Cos(z*.27f-x*.07f)+
                .19f*Mathf.Sin(x*.43f)*Mathf.Cos(z*.36f)+.75f*Mathf.Exp(-r*r/95f)+Mathf.SmoothStep(0,1,(r-5f)/24f)*(.41f*Mathf.Sin(x*.12f-z*.2f)+.35f*Mathf.Cos(z*.18f+x*.23f));
            // Gentle raised shoulders for the four satellite sanctuary approaches.
            // Smooth Gaussian rises preserve walkable slopes, rather than a flat disc.
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI*.5f+Mathf.PI*.25f;
                float dx=x-Mathf.Cos(a)*22f,dz=z-Mathf.Sin(a)*22f;
                natural+=.73f*Mathf.Exp(-(dx*dx+dz*dz)/30f);
            }
            return Mathf.Lerp(CitadelTerrace.Base,natural,Mathf.SmoothStep(0,1,(r-6.25f)/2.5f));
        }
        static float Hash(int x,int z,int salt){
            unchecked{uint n=(uint)(x*73856093^z*19349663^salt*83492791);n^=n>>16;n*=2246822519u;n^=n>>13;return (n&65535)/65535f;}
        }
        static Vector2 Corner(int u,int v){
            float dx=(Hash(u,v,41)-.5f)*.75f;
            float dz=(Hash(u,v,42)-.5f)*.78f;
            return new Vector2(u*Cell+dx,v*Cell+dz);
        }
        static List<Vector2> ClipPolygon(List<Vector2> p,float radius){
            for(int side=0;side<Sides&&p.Count>0;side++){
                float a=(side+.5f)*Mathf.PI*2/Sides;var normal=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float limit=radius*Mathf.Cos(Mathf.PI/Sides)*(1-.018f*(1+Mathf.Sin(a*5+.2f))-.009f*(1+Mathf.Cos(a*9)));
                var next=new List<Vector2>();var prev=p[p.Count-1];float dp=Vector2.Dot(prev,normal)-limit;
                foreach(var point in p){
                    float d=Vector2.Dot(point,normal)-limit;
                    if((dp<=0)!=(d<=0))next.Add(Vector2.Lerp(prev,point,dp/(dp-d)));
                    if(d<=0)next.Add(point);prev=point;dp=d;
                }
                p=next;
            }
            return p;
        }
        static List<Vector2> HalfPlane(List<Vector2> p,Vector2 normal,float limit){
            var result=new List<Vector2>();if(p.Count==0)return result;
            var last=p[p.Count-1];float old=Vector2.Dot(last,normal)-limit;
            foreach(var v in p){
                float d=Vector2.Dot(v,normal)-limit;
                if((d<=0)!=(old<=0))result.Add(Vector2.Lerp(last,v,old/(old-d)));
                if(d<=0)result.Add(v);last=v;old=d;
            }
            return result;
        }
        // A hand-dressed irregular Voronoi pattern, inspired by the ground production sheet.
        // Sector/collision meshes remain separate so each sector can be removed atomically.
        static List<List<Vector2>> Slabs(List<Vector2> sector,int ix,int iz){
            var seeds=new List<Vector2>();
            for(int j=0;j<3;j++)for(int i=0;i<3;i++){
                int u=ix*3+i,v=iz*3+j;
                seeds.Add(new Vector2((u+.5f)*Cell+(Hash(u,v,61)-.5f)*1.26f,(v+.5f)*Cell+(Hash(u,v,62)-.5f)*1.22f));
            }
            var output=new List<List<Vector2>>();
            for(int i=0;i<seeds.Count;i++){
                var p=new List<Vector2>(sector);
                for(int j=0;j<seeds.Count&&p.Count>=3;j++)if(j!=i){
                    var n=seeds[j]-seeds[i];
                    p=HalfPlane(p,n,Vector2.Dot((seeds[i]+seeds[j])*.5f,n));
                }
                if(p.Count>=3)output.Add(p);
            }
            return output;
        }
        static Vector2 Center(List<Vector2> p){var c=Vector2.zero;foreach(var v in p)c+=v;return c/p.Count;}
        static Vector3 V(Vector2 p,float offset)=>new Vector3(p.x,Height(p.x,p.y)+offset,p.y);
        sealed class Builder{
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int>[] indices={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};
            void Add(Vector3 p,bool wall){vertices.Add(p);uv.Add(wall?new Vector2((p.x+p.z)*.46f,p.y*.54f):new Vector2(p.x*.54f,p.z*.54f));}
            public void Tri(Vector3 a,Vector3 b,Vector3 c,int mat,bool wall=false){
                if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-8f)return;
                int i=vertices.Count;Add(a,wall);Add(b,wall);Add(c,wall);indices[mat].Add(i);indices[mat].Add(i+1);indices[mat].Add(i+2);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat){Tri(a,b,c,mat,true);Tri(a,c,d,mat,true);}
            public void Top(List<Vector2> p,float offset,int mat){
                var center=V(Center(p),offset);
                for(int i=0;i<p.Count;i++)Tri(center,V(p[(i+1)%p.Count],offset),V(p[i],offset),mat);
            }
            static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
            public void PolygonTop(List<Vector2> points,float y,int mat){
                var order=new List<int>();for(int i=0;i<points.Count;i++)order.Add(i);
                for(int guard=0;order.Count>3&&guard<points.Count*points.Count;guard++){
                    bool found=false;
                    for(int index=0;index<order.Count;index++){
                        int a=order[(index+order.Count-1)%order.Count],b=order[index],c=order[(index+1)%order.Count];
                        if(Cross(points[a],points[b],points[c])<=.00001f)continue;
                        bool occupied=false;
                        foreach(int q in order)if(q!=a&&q!=b&&q!=c&&Cross(points[a],points[b],points[q])>=0&&Cross(points[b],points[c],points[q])>=0&&Cross(points[c],points[a],points[q])>=0){occupied=true;break;}
                        if(occupied)continue;
                        Tri(V(points[a],y),V(points[c],y),V(points[b],y),mat);order.RemoveAt(index);found=true;break;
                    }
                    if(!found)break;
                }
                if(order.Count==3)Tri(V(points[order[0]],y),V(points[order[2]],y),V(points[order[1]],y),mat);
                else if(order.Count>3){var rem=new List<Vector2>();foreach(var q in order)rem.Add(points[q]);Top(rem,y,mat);}
            }
            public Mesh Finish(string name){
                var m=new Mesh{name=name};m.SetVertices(vertices);m.SetUVs(0,uv);m.subMeshCount=indices.Length;
                for(int i=0;i<indices.Length;i++)m.SetTriangles(indices[i],i);
                m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        public static TerrainTile[] Create(ArenaSpec spec,ArtCatalog art,Transform parent,Func<string,Mesh,Mesh> save){
            var list=new List<TerrainTile>();var radius=spec.floors[0].r;
            int count=Mathf.CeilToInt(radius/Sector);
            for(int iz=-count;iz<count;iz++)for(int ix=-count;ix<count;ix++){
                var rim=new List<Vector2>();
                for(int q=0;q<3;q++)rim.Add(Corner(ix*3+q,iz*3));
                for(int q=0;q<3;q++)rim.Add(Corner(ix*3+3,iz*3+q));
                for(int q=3;q>0;q--)rim.Add(Corner(ix*3+q,iz*3+3));
                for(int q=3;q>0;q--)rim.Add(Corner(ix*3,iz*3+q));
                var polygon=ClipPolygon(rim,radius);if(polygon.Count<3)continue;
                var name=$"citadel_{ix+count}_{iz+count}";
                var root=new GameObject(name);root.transform.SetParent(parent,false);
                var tile=root.AddComponent<TerrainTile>();tile.boundary=polygon.ToArray();tile.min=polygon[0];tile.max=polygon[0];
                foreach(var point in polygon){tile.min=Vector2.Min(tile.min,point);tile.max=Vector2.Max(tile.max,point);}tile.radius=radius;
                // A permanent central crossing and stable respawn platforms keep the match playable.
                tile.reinforced=tile.Distance(0,0)<CitadelTerrace.Radius+.3f;
                foreach(var spawn in spec.spawns)if(tile.Distance(spawn.x,spawn.z)<2.4f)tile.reinforced=true;
                var shape=new Builder();var stages=new[]{new Builder(),new Builder(),new Builder()};
                for(int j=0;j<3;j++)for(int i=0;i<3;i++){
                    int u=ix*3+i,v=iz*3+j;
                    var p=ClipPolygon(new List<Vector2>{Corner(u,v),Corner(u+1,v),Corner(u+1,v+1),Corner(u,v+1)},radius);if(p.Count<3)continue;
                    shape.Top(p,.025f,0);
                    foreach(var b in stages)b.Top(p,Bed,2);
                }
                int slabIndex=0;
                foreach(var p in Slabs(polygon,ix,iz)){
                    int salt=slabIndex++;
                    var mid=Center(p);float variation=Hash(ix*11+salt,iz*13,2);
                    int material=variation>.70f?1:0;
                    // Slab geometry is slightly irregular, not a texture-only illusion.
                    var inner=new List<Vector2>();var edge=new List<Vector2>();
                    for(int k=0;k<p.Count;k++){
                        float inset=.035f+.032f*Hash(ix*11+salt,iz*13,k+4);
                        var point=Vector2.Lerp(p[k],mid,inset);edge.Add(point);inner.Add(Vector2.Lerp(point,mid,.055f));
                    }
                    float top=Bed+.16f+variation*.095f;float chance=Hash(ix*11+salt,iz*13,11);
                    for(int stage=0;stage<3;stage++){
                        var b=stages[stage];
                        if(stage==1&&chance<.25f||stage==2&&chance<.70f){
                            // Crumbled stones remain in the bed before a whole foundation collapses.
                            if(p.Count>=3)for(int k=0;k<3;k++){
                                var c=Vector2.Lerp(mid,edge[k%edge.Count],.43f);
                                float scale=.13f+.12f*Hash(ix*11+salt,iz*13,k+81);
                                var fragment=new List<Vector2>();for(int q=0;q<5;q++){float a=q*Mathf.PI*2/5;fragment.Add(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*scale);}
                                b.Top(fragment,Bed+.07f,material);
                                for(int q=0;q<5;q++)b.Quad(V(fragment[q],Bed),V(fragment[(q+1)%5],Bed),V(fragment[(q+1)%5],Bed+.07f),V(fragment[q],Bed+.07f),2);
                            }
                            continue;
                        }
                        b.PolygonTop(inner,top,material);
                        if(chance>.46f){
                            // Small patches of moss physically follow the bevel seam, not a flat decal sheet.
                            int k=(int)(variation*edge.Count)%edge.Count;int n=(k+1)%edge.Count;
                            var a=Vector2.Lerp(edge[k],edge[n],.19f);var c=Vector2.Lerp(edge[k],edge[n],.56f);
                            var d=Vector2.Lerp(c,mid,.10f);b.Tri(V(a,top+.007f),V(d,top+.007f),V(c,top+.007f),4);
                            // A few low plant blades, all part of the sector mesh, contribute a natural silhouette.
                            for(int q=0;q<3;q++){
                                var basePoint=Vector2.Lerp(a,c,(q+.5f)/3);
                                var tip=V(Vector2.Lerp(basePoint,mid,.10f),top+.075f+q*.025f);
                                var left=V(basePoint+new Vector2(-.025f,.011f),top);
                                var right=V(basePoint+new Vector2(.025f,-.011f),top);
                                b.Tri(left,tip,right,4);b.Tri(right,tip,left,4);
                            }
                        }
                        for(int k=0;k<edge.Count;k++){
                            int n=(k+1)%edge.Count;
                            b.Quad(V(edge[n],Bed),V(edge[k],Bed),V(edge[k],top-.065f),V(edge[n],top-.065f),2);
                            b.Quad(V(edge[n],top-.065f),V(edge[k],top-.065f),V(inner[k],top),V(inner[n],top),material);
                        }
                    }
                }
                var center=Center(polygon);
                for(int k=0;k<polygon.Count;k++){
                    var a=polygon[k];var b=polygon[(k+1)%polygon.Count];
                    var lowA=Vector2.Lerp(a,center,.12f);var lowB=Vector2.Lerp(b,center,.12f);
                    var endA=Vector2.Lerp(a,center,.48f);var endB=Vector2.Lerp(b,center,.48f);
                    float low=-1.2f,end=-5.4f-Hash(ix,iz,23)*3.2f-5.8f*(1-Mathf.Clamp01(center.magnitude/radius));
                    foreach(var m in stages){
                        m.Quad(V(a,Bed),V(b,Bed),V(lowB,low),V(lowA,low),2);
                        m.Quad(V(lowA,low),V(lowB,low),V(endB,end),V(endA,end),3);
                        m.Tri(V(center,end),V(endA,end),V(endB,end),3);
                    }
                }
                tile.stages=new Mesh[3];
                for(int i=0;i<3;i++)tile.stages[i]=save(name+"_stage"+i,stages[i].Finish(name+"_stage"+i));
                var display=new GameObject("Layered stone and geology");display.transform.SetParent(root.transform,false);
                tile.surface=display.AddComponent<MeshFilter>();tile.surface.sharedMesh=tile.stages[0];
                display.AddComponent<MeshRenderer>().sharedMaterials=new[]{art.Material("CitadelPaving"),art.Material("CitadelPavingWarm"),art.Material("Mortar"),art.Material("LibraryRockSurface"),art.Material("CitadelMoss")};
                tile.collision=root.AddComponent<MeshCollider>();tile.collision.sharedMesh=save(name+"_collision",shape.Finish(name+"_collision"));
                list.Add(tile);
            }
            return list.ToArray();
        }
    }
}
