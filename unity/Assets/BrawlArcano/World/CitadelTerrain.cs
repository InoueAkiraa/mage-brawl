using System;
using System.Collections.Generic;
using System.Linq;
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
            float natural=.34f*Mathf.Sin(x*.18f+z*.12f)+.27f*Mathf.Cos(z*.27f-x*.07f)+
                .22f*Mathf.Sin(x*.43f)*Mathf.Cos(z*.36f)+.14f*Mathf.Sin(x*.61f-z*.29f)+
                .75f*Mathf.Exp(-r*r/95f)+Mathf.SmoothStep(0,1,(r-5f)/24f)*(.48f*Mathf.Sin(x*.12f-z*.2f)+.40f*Mathf.Cos(z*.18f+x*.23f));
            // Raised shoulders for satellite approaches — offset so the disc does not read as four-fold symmetry.
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI*.5f+Mathf.PI*.25f+(i%2==0?.11f:-.08f);
                float reach=20.5f+i*.9f;
                float dx=x-Mathf.Cos(a)*reach,dz=z-Mathf.Sin(a)*reach;
                natural+=(.62f+.08f*(i%3))*Mathf.Exp(-(dx*dx+dz*dz)/(26f+i*3f));
            }
            return Mathf.Lerp(CitadelTerrace.Base,natural,Mathf.SmoothStep(0,1,(r-6.25f)/2.5f));
        }
        public static float HeightFor(string arena,float x,float z){
            float r=Mathf.Sqrt(x*x+z*z);
            if(arena=="forest"){
                float waves=.31f*Mathf.Sin(x*.23f+z*.10f)+.26f*Mathf.Cos(z*.19f-x*.13f)+.28f*Mathf.Sin(x*.31f)*Mathf.Cos(z*.28f);
                // A gradual raised temple approach and shallow woodland hummocks,
                // shared by the actual floor collider and visual paving.
                float rise=.49f*Mathf.Exp(-(x*x/55f+(z+13.0f)*(z+13.0f)/19f));
                float hummock=.13f*Mathf.Sin(x*.47f+z*.21f)*Mathf.Cos(z*.34f-x*.16f);
                float natural=.15f+.44f*Mathf.Exp(-r*r/140f)+rise+waves*Mathf.Lerp(.40f,1.2f,Mathf.SmoothStep(0,1,(r-6)/22f))+hummock;
                natural+=ForestGroundLayout.Relief(new Vector2(x,z));
                // Three real stone treads are placed on a controlled bed.
                float ax=1-Mathf.SmoothStep(0,1,(Mathf.Abs(x)-5.7f)/1.6f);
                float az=(1-Mathf.SmoothStep(0,1,(z+10.3f)/1.7f))*(1-Mathf.SmoothStep(0,1,(-z-15.5f)/1.8f));
                return Mathf.Lerp(natural,.36f+.025f*Mathf.Sin(x*.45f+z*.31f),ax*az);
            }
            if(arena=="sky")return .10f*Mathf.Sin(x*.58f+z*.13f)+.09f*Mathf.Cos(z*.56f-x*.12f);
            if(arena=="glacier")return .035f+.17f*Mathf.Sin(x*.27f+z*.22f)+.12f*Mathf.Cos(z*.36f-x*.12f)+.08f*Mathf.Sin(x*.52f)*Mathf.Cos(z*.46f)+GlacierSnowLayout.Relief(new Vector2(x,z));
            if(arena=="volcano")return .12f+.27f*Mathf.Sin(x*.26f+z*.22f)+.21f*Mathf.Cos(z*.34f-x*.15f)+.12f*Mathf.Sin(x*.42f)*Mathf.Cos(z*.39f);
            if(arena=="traps"){
                float h=.10f+.12f*Mathf.Sin(x*.25f+z*.19f)+.10f*Mathf.Cos(z*.28f-x*.17f)+.38f*Mathf.Exp(-r*r/115f);
                // The broad stone approach is levelled underneath the three
                // actual treads; fade into uneven terrain beyond their edges.
                float bx=1-Mathf.SmoothStep(0,1,(Mathf.Abs(x)-8.0f)/1.6f);
                float bz=1-Mathf.SmoothStep(0,1,(z+20.0f)/2.0f);
                return Mathf.Lerp(h,.055f+.015f*Mathf.Sin(x*.44f+z*.2f),bx*bz);
            }
            return Height(x,z);
        }
        public static float SurfaceHeight(ArenaSpec spec,float x,float z){
            float height=HeightFor(spec.id,x,z);
            if(spec.id=="volcano"&&spec.hazards!=null)foreach(var h in spec.hazards){
                float d=Vector2.Distance(new Vector2(x,z),new Vector2(h.x,h.z));
                if(d<h.r+.55f)height=Mathf.Lerp(-.17f,height,Mathf.SmoothStep(0,1,(d-h.r+.08f)/.63f));
            }
            return height;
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
            // Ancient island silhouette: broad lobes and shallow bays instead of a
            // near-perfect disc. Mean radius stays near the canonical value so
            // combat range is preserved while the rim reads as weathered geology.
            for(int side=0;side<Sides&&p.Count>0;side++){
                float a=(side+.5f)*Mathf.PI*2/Sides;var normal=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float lobe=.048f*(1f+Mathf.Sin(a*3f+.55f))+.036f*(1f+Mathf.Cos(a*5f+1.1f))+.022f*(1f+Mathf.Sin(a*9f+.3f));
                float bay=.018f*(1f+Mathf.Cos(a*7f+.8f));
                float limit=radius*Mathf.Cos(Mathf.PI/Sides)*(1f-lobe+bay*.35f);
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
        static List<Vector2> ClipFloor(List<Vector2> p,float radius,FloorSpec floor){
            if(floor==null||floor.shape!="box")return ClipPolygon(p,radius);
            p=HalfPlane(p,Vector2.right,floor.w*.5f);p=HalfPlane(p,Vector2.left,floor.w*.5f);
            p=HalfPlane(p,Vector2.up,floor.d*.5f);return HalfPlane(p,Vector2.down,floor.d*.5f);
        }
        static List<Vector2> ClipLava(List<Vector2> p,HazardSpec hazard){
            var c=new Vector2(hazard.x,hazard.z);
            for(int side=0;side<48&&p.Count>=3;side++){
                float a=(side+.5f)*Mathf.PI*2/48;var n=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                p=HalfPlane(p,n,Vector2.Dot(c,n)+hazard.r*Mathf.Cos(Mathf.PI/48));
            }
            return p;
        }
        // Exact polygon difference against the inscribed 48-edge lava disk.
        // Each outside fragment is emitted once; the remaining inside path is
        // discarded. This stops pavement from covering an actual dangerous pool.
        static IEnumerable<List<Vector2>> OutsideLava(List<Vector2> p,HazardSpec hazard,float inset=0){
            var c=new Vector2(hazard.x,hazard.z);float radius=hazard.r-inset;
            if(p.Count<3)yield break;
            for(int side=0;side<48&&p.Count>=3;side++){
                float a=(side+.5f)*Mathf.PI*2/48;var n=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                float limit=Vector2.Dot(c,n)+radius*Mathf.Cos(Mathf.PI/48);
                var outside=HalfPlane(p,-n,-limit);
                if(outside.Count>=3&&Area(outside)>.001f)yield return outside;
                p=HalfPlane(p,n,limit);
            }
        }
        static IEnumerable<List<Vector2>> VolcanicSlabs(IEnumerable<List<Vector2>> slabs,HazardSpec[] hazards){
            foreach(var slab in slabs){
                IEnumerable<List<Vector2>> pieces=new[]{slab};
                foreach(var h in hazards){
                    if(ClipLava(slab,h).Count<3)continue;
                    pieces=pieces.SelectMany(p=>OutsideLava(p,h)).ToArray();
                }
                foreach(var p in pieces)if(Area(p)>.022f)yield return p;
            }
        }
        static float Area(List<Vector2> p){
            float area=0;for(int i=0;i<p.Count;i++){var a=p[i];var b=p[(i+1)%p.Count];area+=a.x*b.y-a.y*b.x;}return Mathf.Abs(area)*.5f;
        }
        // A hand-dressed irregular Voronoi pattern, inspired by the ground production sheet.
        // Sector/collision meshes remain separate so each sector can be removed atomically.
        static List<List<Vector2>> Slabs(List<Vector2> sector,int ix,int iz,bool citadel,bool forest=false,bool dense=false){
            var seeds=new List<Vector2>();
            int count=(forest||dense)?4:3;float cell=Sector/count;
            for(int j=0;j<count;j++)for(int i=0;i<count;i++){
                int u=ix*count+i,v=iz*count+j;
                // Keep the original deterministic seed layout for other maps.
                // The Citadel alternates seven/eight/nine stones per sector,
                // eliminating the repetitive nine-identical-slabs rhythm.
                if(forest&&Hash(u,v,19)>.91f)continue;
                if(dense&&Hash(u,v,19)>.87f)continue;
                if(!forest&&!dense&&citadel&&((i+j*3==(int)(Hash(ix,iz,19)*9)%9)||(Hash(ix,iz,20)>.43f&&i+j*3==(int)(Hash(ix,iz,21)*9)%9)))continue;
                float jitter=forest||dense?1.15f:citadel?1.60f:1.26f;
                seeds.Add(new Vector2((u+.5f)*cell+(Hash(u,v,61)-.5f)*jitter,(v+.5f)*cell+(Hash(u,v,62)-.5f)*(forest||dense?1.25f:citadel?1.66f:1.22f)));
            }
            if(seeds.Count==0)seeds.Add(Center(sector));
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
        // Global staggered ashlar courses for the ancient sanctuary.
        // Each row and joint uses world coordinates, so courses continue
        // through sector seams; clipping assigns every stone to its owner.
        static List<List<Vector2>> SanctuaryCourses(List<Vector2> sector){
            const float rowHeight=1.27f,stoneWidth=1.48f;
            float minX=sector.Min(v=>v.x),maxX=sector.Max(v=>v.x);
            float minZ=sector.Min(v=>v.y),maxZ=sector.Max(v=>v.y);
            float Row(int j)=>j*rowHeight+(Hash(j,129,612)-.5f)*.16f;
            float Joint(int col,int row)=>((float)col+(row%2==0?0:.52f))*stoneWidth+(Hash(col,row,619)-.5f)*.48f;
            var output=new List<List<Vector2>>();
            for(int j=Mathf.FloorToInt(minZ/rowHeight)-1;j<=Mathf.CeilToInt(maxZ/rowHeight)+1;j++){
                var strip=HalfPlane(HalfPlane(new List<Vector2>(sector),Vector2.down,-Row(j)),Vector2.up,Row(j+1));
                if(strip.Count<3||Area(strip)<.02f)continue;
                for(int i=Mathf.FloorToInt(minX/stoneWidth)-2;i<=Mathf.CeilToInt(maxX/stoneWidth)+2;i++){
                    var slab=HalfPlane(HalfPlane(strip,Vector2.left,-Joint(i,j)),Vector2.right,Joint(i+1,j));
                    if(slab.Count>=3&&Area(slab)>.032f)output.Add(slab);
                }
            }
            return output;
        }
        static Vector2 Center(List<Vector2> p){var c=Vector2.zero;foreach(var v in p)c+=v;return c/p.Count;}
        sealed class Builder{
            readonly Func<float,float,float> height;
            readonly bool woodland,citadel;readonly Func<Vector3,Color> cover;
            public Builder(Func<float,float,float> height,int materials=7,bool woodland=false,Func<Vector3,Color> cover=null,bool citadel=false){this.height=height;this.woodland=woodland;this.cover=cover;this.citadel=citadel;indices=new List<int>[materials];for(int i=0;i<materials;i++)indices[i]=new List<int>();}
            public Vector3 V(Vector2 p,float offset)=>new Vector3(p.x,height(p.x,p.y)+offset,p.y);
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<Color> colors=new List<Color>();
            readonly List<int>[] indices;
            void Add(Vector3 p,bool wall,Color? weather=null){
                vertices.Add(p);uv.Add(wall?new Vector2((p.x+p.z)*.46f,p.y*.54f):new Vector2(p.x*.54f,p.z*.54f));
                if(woodland)colors.Add(ForestGroundLayout.SoilWeights(new Vector2(p.x,p.z)));
                else if(cover!=null)colors.Add(cover(p));
                else if(citadel)colors.Add(weather??new Color(0,0,.5f,1));
            }
            public void Tri(Vector3 a,Vector3 b,Vector3 c,int mat,bool wall=false,Color? ca=null,Color? cb=null,Color? cc=null){
                if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-8f)return;
                int i=vertices.Count;Add(a,wall,ca);Add(b,wall,cb);Add(c,wall,cc);indices[mat].Add(i);indices[mat].Add(i+1);indices[mat].Add(i+2);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat){Tri(a,b,c,mat,true);Tri(a,c,d,mat,true);}
            public void WeatheredQuad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat,Color low,Color high){
                Tri(a,b,c,mat,true,low,low,high);Tri(a,c,d,mat,true,low,high,high);
            }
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
                // All slate/paving colour variants share maps, PBR response
                // and shader. Encode only the per-material tint index in the
                // previously unused alpha stream and coalesce their draws.
                // Slot IDs stay stable for special materials and gameplay.
                if(citadel){
                    int[] paving=indices.Length==11?new[]{0,1,7,8,9}:new[]{0,1};
                    for(int variant=0;variant<paving.Length;variant++){
                        int slot=paving[variant];foreach(int v in indices[slot]){
                            var c=colors[v];c.a=variant*.25f;colors[v]=c;
                        }
                        if(slot!=0){indices[0].AddRange(indices[slot]);indices[slot].Clear();}
                    }
                    if(indices.Length==9){indices[2].AddRange(indices[4]);indices[4].Clear();} // identical SanctuaryRecess material
                }
                var m=new Mesh{name=name};m.SetVertices(vertices);m.SetUVs(0,uv);if(woodland||cover!=null||citadel)m.SetColors(colors);m.subMeshCount=indices.Length;
                for(int i=0;i<indices.Length;i++)m.SetTriangles(indices[i],i);
                m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        // Each slab is a coherent piece of weathered, chisel-shaped stone.
        // The inner ring gives the shader a real seam-distance mask and allows
        // a tiny non-planar surface without changing the walkable collider.
        static void CitadelSlabTop(Builder b,List<Vector2> outline,Vector2 mid,float top,int mat,float growth,float shelter,float variation,int sx,int sz){
            int n=outline.Count;var ring=new Vector2[n];var heights=new float[n];var moss=new float[n];
            for(int k=0;k<n;k++){
                ring[k]=Vector2.Lerp(outline[k],mid,.17f+.09f*Hash(sx,sz,701+k));
                heights[k]=top-.008f+.012f*Hash(sx,sz,731+k);
                float local=Mathf.PerlinNoise(outline[k].x*.54f+22.3f,outline[k].y*.54f+81.7f);
                moss[k]=Mathf.Clamp01((growth*.48f+local*.42f+shelter*.50f-.24f)*1.6f);
            }
            Color W(float e,float m)=>new Color(e,m,variation,1);
            var center=b.V(mid,top+.005f*(variation-.25f));
            for(int k=0;k<n;k++){
                int q=(k+1)%n;
                Vector3 a=b.V(outline[k],top-.007f),c=b.V(outline[q],top-.007f);
                Vector3 aa=b.V(ring[k],heights[k]),cc=b.V(ring[q],heights[q]);
                b.Tri(a,aa,cc,mat,false,W(1,moss[k]),W(.37f,moss[k]*.51f),W(.37f,moss[q]*.51f));
                b.Tri(a,cc,c,mat,false,W(1,moss[k]),W(.37f,moss[q]*.51f),W(1,moss[q]));
                b.Tri(center,cc,aa,mat,false,W(0,0),W(.37f,moss[q]*.51f),W(.37f,moss[k]*.51f));
            }
        }
        static void CitadelSeamLife(Builder b,List<Vector2> edge,Vector2 mid,float bed,float top,float growth,float shelter,int sx,int sz,int stage){
            if(stage==2)return;
            int used=0;float fertile=Mathf.Clamp01(growth*.66f+shelter*.50f);
            for(int k=0;k<edge.Count&&used<(stage==0?3:1);k++){
                int q=(k+1)%edge.Count;float length=Vector2.Distance(edge[k],edge[q]);
                if(length<.32f||Hash(sx,sz,k+801)<.76f-fertile*.51f)continue;
                used++;
                var a=Vector2.Lerp(edge[k],edge[q],.15f+.14f*Hash(sx,sz,k+813));
                var c=Vector2.Lerp(edge[k],edge[q],.64f+.17f*Hash(sx,sz,k+829));
                var outside=(Vector2.Lerp(a,c,.5f)-mid).normalized;
                // Moss clings to the beveled, actual stone lip and spills
                // into the earthy bedding. Keep every vertex close to its sector.
                float fringe=.033f+.033f*fertile;
                var a2=a+outside*fringe;var c2=c+outside*fringe;
                var ridge=Vector2.Lerp(a,c,.47f)+outside*fringe*.58f;
                // Irregular raised clump, slightly below the stone crown.
                // From the actual player eye-height this reads as a mossy
                // joint, not a cavernous black line between floating slabs.
                float mossTop=Mathf.Lerp(bed+.033f,top-.014f,fertile*.87f+.12f);
                b.Tri(b.V(a,top-.019f),b.V(a2,mossTop),b.V(ridge,top-.012f),4);
                b.Tri(b.V(ridge,top-.012f),b.V(a2,mossTop),b.V(c2,mossTop+.004f),4);
                b.Tri(b.V(ridge,top-.012f),b.V(c2,mossTop+.004f),b.V(c,top-.018f),4);
                b.Tri(b.V(a2,mossTop),b.V(a2,bed+.022f),b.V(c2,bed+.026f),4);
                b.Tri(b.V(a2,mossTop),b.V(c2,bed+.026f),b.V(c2,mossTop+.004f),4);
                if(fertile>.42f&&Hash(sx,sz,k+867)>.27f){
                    var root=Vector2.Lerp(a,c,.30f+.39f*Hash(sx,sz,k+873))+outside*.025f;
                    int blades=4+(int)(Hash(sx,sz,k+884)*4);
                    float rootY=mossTop-.013f;
                    for(int j=0;j<blades;j++){
                        float angle=Hash(sx,sz,900+j+k*19)*Mathf.PI*2;
                        var dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                        var side=new Vector2(-dir.y,dir.x)*(.020f+.016f*Hash(sx,sz,950+j+k*19));
                        float h=.115f+.14f*Hash(sx,sz,968+j+k*19)+fertile*.062f;
                        Vector3 l=b.V(root-side,rootY),r=b.V(root+side,rootY);
                        var bend=root+dir*h*.25f;Vector3 p=b.V(bend-side*.54f,rootY+h*.62f),v=b.V(bend+side*.54f,rootY+h*.62f);
                        var tip=b.V(root+dir*h*.56f,rootY+h);
                        b.Tri(l,r,v,10);b.Tri(l,v,p,10);b.Tri(p,v,tip,10);
                    }
                }
                // A few worn mineral chips on the bed, not new collision objects.
                if(Hash(sx,sz,k+991)>.42f){
                    var chip=Vector2.Lerp(a,c,.82f)+outside*.012f;
                    float rr=.025f+.018f*Hash(sx,sz,k+996);
                    var poly=new List<Vector2>();
                    for(int j=0;j<5;j++){float angle=j*Mathf.PI*2/5;poly.Add(chip+new Vector2(Mathf.Cos(angle)*rr,Mathf.Sin(angle)*rr*.7f));}
                    // Bed remains a continuous low surface; tiny chips are decorative.
                    b.Top(poly,bed+.034f,9);
                }
            }
        }
        struct Stroke{public Vector2 a,b;public float width;public int material;}
        sealed class Seal{public Vector2 center;public readonly List<Stroke> strokes=new List<Stroke>();}
        static List<Seal> BuildSeals(string style,ArenaSpec spec){
            var seals=new List<Seal>();
            for(int i=0;i<(style=="island"?4:1);i++){
                float q=i*Mathf.PI*.5f;var c=style=="island"?new Vector2(7.8f*Mathf.Cos(q)-7f*Mathf.Sin(q),7.8f*Mathf.Sin(q)+7f*Mathf.Cos(q)):style=="volcano"?new Vector2(0,6.4f):Vector2.zero;
                float scale=style=="forest"?2.30f:style=="sky"||style=="glacier"?1.05f:style=="traps"?2.15f:style=="volcano"?1.3f:1;
                var seal=new Seal{center=c};
                Vector2 Point(float r,float a)=>c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r*scale;
                void Line(Vector2 a,Vector2 b,float w,int mat)=>seal.strokes.Add(new Stroke{a=a,b=b,width=style=="forest"?w*1.9f:style=="traps"?w*1.5f:w,material=mat});
                for(int k=0;k<64;k++){
                    float a=k*Mathf.PI*2/64,b=(k+1)*Mathf.PI*2/64;
                    Line(Point(2.05f,a),Point(2.05f,b),.065f,5);
                    Line(Point(1.77f,a),Point(1.77f,b),style=="island"||style=="forest"?.055f:.034f,style=="island"||style=="forest"?6:5);
                    if(k%4!=0)Line(Point(1.51f,a),Point(1.51f,b),.022f,6);
                    if(k%4==0)Line(Point(1.78f,a),Point(1.97f,a),.040f,5);
                }
                for(int k=0;k<8;k++){
                    float a=q+k*Mathf.PI*.25f;
                    Line(Point(k%2==0?1.31f:1.10f,a),Point(.34f,a+Mathf.PI/8),.045f,style=="island"||style=="forest"?6:5);
                    Line(Point(.34f,a+Mathf.PI/8),Point(k%2==0?1.10f:1.31f,a+Mathf.PI/4),.045f,style=="island"||style=="forest"?6:5);
                    if(k%2==0)Line(Point(.13f,a),Point(1.31f,a),.022f,6);
                }
                for(int k=0;k<20;k++)Line(Point(.25f,k*Mathf.PI*2/20),Point(.25f,(k+1)*Mathf.PI*2/20),.055f,5);
                seals.Add(seal);
            }
            if(style=="traps"&&spec.traps!=null){
                // Permanent brass circuits are engraved into the stage-owned
                // stones around the real obelisks. They are NOT danger radii.
                foreach(var trap in spec.traps){
                    var st=spec.structures.First(x=>x.id==trap.id);var c=new Vector2(st.x,st.z);
                    var seal=new Seal{center=c};
                    Vector2 P(float r,float a)=>c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    void Line(Vector2 a,Vector2 b,float w,int mat)=>seal.strokes.Add(new Stroke{a=a,b=b,width=w,material=mat});
                    for(int k=0;k<32;k++){
                        float a=k*Mathf.PI*2/32,b=(k+1)*Mathf.PI*2/32;
                        Line(P(1.46f,a),P(1.46f,b),.075f,5);
                        if(k%4!=3)Line(P(1.22f,a),P(1.22f,b),.034f,5);
                    }
                    for(int k=0;k<4;k++){
                        float a=k*Mathf.PI*.5f+.25f;
                        Line(P(1.45f,a),P(1.95f,a),.085f,5);
                        Line(P(1.95f,a),P(2.30f,a-.19f),.044f,5);
                        Line(P(1.95f,a),P(2.30f,a+.19f),.044f,5);
                    }
                    seals.Add(seal);
                }
            }
            return seals;
        }
        static float Cross2(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
        static bool Inside(List<Vector2> poly,Vector2 p){
            bool inside=false;
            for(int i=0,j=poly.Count-1;i<poly.Count;j=i++){
                var a=poly[i];var b=poly[j];
                if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)inside=!inside;
            }
            return inside;
        }
        // Clip engraved strokes against the *stone*, not the sector footprint.
        // Surviving stones retain their portion of the brass/rune inlay; lost
        // slabs and a collapsed sector cannot leave a floating intact circle.
        static void DrawSeal(Builder b,List<Vector2> polygon,Vector2 mid,float top,List<Seal> seals){
            foreach(var seal in seals){
                if(Vector2.Distance(mid,seal.center)>6.2f)continue;
                foreach(var line in seal.strokes){
                    var dir=line.b-line.a;float len=dir.magnitude;if(len<.0001f)continue;
                    if(Vector2.Distance((line.a+line.b)*.5f,mid)>2.7f)continue;
                    var cuts=new List<float>{0,1};
                    for(int i=0;i<polygon.Count;i++){
                        var a=polygon[i];var e=polygon[(i+1)%polygon.Count]-a;float den=Cross2(dir,e);
                        if(Mathf.Abs(den)<.00001f)continue;
                        float t=Cross2(a-line.a,e)/den,u=Cross2(a-line.a,dir)/den;
                        if(t>0&&t<1&&u>=0&&u<=1)cuts.Add(t);
                    }
                    cuts.Sort();
                    for(int i=0;i<cuts.Count-1;i++){
                        float t0=cuts[i],t1=cuts[i+1];
                        if((t1-t0)*len<.027f||!Inside(polygon,line.a+dir*((t0+t1)*.5f)))continue;
                        var p=line.a+dir*(t0+.004f/len);var q=line.a+dir*(t1-.004f/len);
                        var side=new Vector2(-dir.y,dir.x).normalized*(line.width*.5f);
                        // Lift only enough to avoid coplanar flicker with the bevelled slabs.
                        var pa=b.V(p-side,top+.014f);var pb=b.V(p+side,top+.014f);var qa=b.V(q-side,top+.014f);var qb=b.V(q+side,top+.014f);
                        b.Tri(pa,pb,qb,line.material);b.Tri(pa,qb,qa,line.material);
                    }
                }
            }
        }
        static void ForestUnderstory(Builder b,List<Vector2> p,Vector2 mid,int sx,int sz,int stage,float bank,float growth){
            int clusters=stage==0?2:stage==1?1:0;
            for(int k=0;k<clusters;k++){
                int edge=(int)(Hash(sx,sz,321+k)*p.Count)%p.Count;
                var c=Vector2.Lerp(mid,p[edge],.32f+.27f*Hash(sx,sz,432+k));
                int blades=5+Mathf.FloorToInt(growth*4);
                for(int j=0;j<blades;j++){
                    float a=Hash(sx,sz,530+k*11+j)*Mathf.PI*2;
                    var facing=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var side=new Vector2(-facing.y,facing.x);
                    float h=(.10f+.15f*Hash(sx,sz,631+k*11+j))*bank;float w=.021f+.022f*growth;
                    var stem=c+facing*(.04f+.10f*Hash(sx,sz,711+j));
                    var baseA=b.V(stem-side*w,.018f);var baseB=b.V(stem+side*w,.018f);
                    var m=b.V(stem+facing*h*.34f,h*.66f);
                    var tip=b.V(stem+facing*h*.64f,h);
                    b.Tri(baseA,baseB,m,7);b.Tri(baseA,m,tip,7);
                    // Double-sided foliage material; no duplicated backfaces.
                }
                if(stage==0&&Hash(sx,sz,737+k)>.82f){
                    var center=b.V(c,.15f+.10f*growth);float radius=.035f+.022f*growth;
                    var baseA=b.V(c+new Vector2(.013f,0),.012f);var baseB=b.V(c-new Vector2(.013f,0),.012f);
                    b.Tri(baseA,baseB,center,7);
                    for(int j=0;j<5;j++){
                        float a=j*Mathf.PI*2/5;var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var side=new Vector2(-dir.y,dir.x);
                        var tip=center+new Vector3(dir.x*radius,0,dir.y*radius);
                        var v1=center+new Vector3((dir.x*.5f+side.x*.45f)*radius,.012f,(dir.y*.5f+side.y*.45f)*radius);
                        var v2=center+new Vector3((dir.x*.5f-side.x*.45f)*radius,.012f,(dir.y*.5f-side.y*.45f)*radius);
                        b.Tri(center,v1,tip,8);b.Tri(center,tip,v2,8);
                    }
                }
            }
        }
        public static TerrainTile[] Create(ArenaSpec spec,ArtCatalog art,Transform parent,Func<string,Mesh,Mesh> save,FloorSpec floor=null,int floorIndex=0){
            var list=new List<TerrainTile>();var definition=floor??spec.floors[0];
            var radius=definition.shape=="box"?new Vector2(definition.w,definition.d).magnitude*.5f:definition.r;var seals=BuildSeals(spec.id,spec);
            bool citadel=spec.id=="island",forest=spec.id=="forest",sky=spec.id=="sky",glacier=spec.id=="glacier",volcano=spec.id=="volcano",traps=spec.id=="traps";
            bool local=sky||glacier,bridge=glacier&&definition.shape=="box"&&Mathf.Min(definition.w,definition.d)<4f;
            Func<float,float,float> height=(x,z)=>{if(!glacier)return SurfaceHeight(spec,x,z);var p=parent.TransformPoint(new Vector3(x,0,z));return SurfaceHeight(spec,p.x,p.z);};
            int materialCount=citadel?11:forest?9:glacier||volcano||sky||traps?9:7;
            float bed=citadel?-.082f:traps?-.073f:forest||sky?-.045f:glacier?-.065f:volcano?-.075f:Bed;
            int count=Mathf.CeilToInt(radius/Sector);
            for(int iz=-count;iz<count;iz++)for(int ix=-count;ix<count;ix++){
                var rim=new List<Vector2>();
                for(int q=0;q<3;q++)rim.Add(Corner(ix*3+q,iz*3));
                for(int q=0;q<3;q++)rim.Add(Corner(ix*3+3,iz*3+q));
                for(int q=3;q>0;q--)rim.Add(Corner(ix*3+q,iz*3+3));
                for(int q=3;q>0;q--)rim.Add(Corner(ix*3,iz*3+q));
                var polygon=ClipFloor(rim,radius,definition);if(polygon.Count<3||(glacier||volcano||traps)&&Area(polygon)<.008f)continue;
                var name=spec.id=="island"?$"citadel_{ix+count}_{iz+count}":$"{spec.id}_{floorIndex}_{ix+count}_{iz+count}";
                var root=new GameObject(name);root.transform.SetParent(parent,false);
                var tile=root.AddComponent<TerrainTile>();tile.localCoordinates=local;tile.boundary=polygon.ToArray();tile.min=polygon[0];tile.max=polygon[0];
                foreach(var point in polygon){tile.min=Vector2.Min(tile.min,point);tile.max=Vector2.Max(tile.max,point);}tile.radius=radius;
                // A permanent central crossing and stable respawn platforms keep the match playable.
                tile.reinforced=tile.Distance(0,0)<(spec.id=="island"?CitadelTerrace.Radius+.3f:local?2.35f:5.0f);
                foreach(var spawn in spec.spawns)if(tile.Distance(spawn.x,spawn.z)<2.4f)tile.reinforced=true;
                if(forest||traps)foreach(var fixedCover in spec.structures)if(fixedCover.@fixed&&tile.Distance(fixedCover.x,fixedCover.z)<fixedCover.r+.3f)tile.reinforced=true;
                Func<Vector3,Color> snowSampler=glacier?new Func<Vector3,Color>(p=>{
                    var world=parent.TransformPoint(new Vector3(p.x,0,p.z));
                    return GlacierSnowLayout.Weights(new Vector2(p.x,p.z),new Vector2(world.x,world.z),definition,bridge);
                }):null;
                var shape=new Builder(height);var stages=new[]{new Builder(height,materialCount,forest,snowSampler,citadel||traps),new Builder(height,materialCount,forest,snowSampler,citadel||traps),new Builder(height,materialCount,forest,snowSampler,citadel||traps)};
                for(int j=0;j<3;j++)for(int i=0;i<3;i++){
                    int u=ix*3+i,v=iz*3+j;
                    var p=ClipFloor(new List<Vector2>{Corner(u,v),Corner(u+1,v),Corner(u+1,v+1),Corner(u,v+1)},radius,definition);if(p.Count<3||(glacier||volcano||traps)&&Area(p)<.003f)continue;
                    shape.Top(p,.025f,0);
                    foreach(var b in stages)b.Top(p,forest?.009f:bed,2);
                    if(volcano&&spec.hazards!=null)foreach(var hazard in spec.hazards){
                        if(Vector2.Distance(Center(p),new Vector2(hazard.x,hazard.z))>hazard.r+2.1f)continue;
                        var lava=ClipLava(p,hazard);if(lava.Count>=3&&Area(lava)>.002f){
                            var rimFragments=OutsideLava(lava,hazard,.16f).ToArray();
                            foreach(var b in stages){
                                b.Top(lava,.082f,7);
                                foreach(var ring in rimFragments)b.Top(ring,.094f,8);
                            }
                        }
                    }
                }
                int slabIndex=0;
                float distanceFromCourt=Center(polygon).magnitude;
                bool dense=citadel&&distanceFromCourt>6.3f&&distanceFromCourt<29.3f;
                var slabs=traps?SanctuaryCourses(polygon):Slabs(polygon,ix,iz,citadel||forest||sky,forest,dense);
                foreach(var p in volcano&&spec.hazards!=null?VolcanicSlabs(slabs,spec.hazards):slabs){
                    int salt=slabIndex++;
                    var mid=Center(p);float variation=Hash(ix*11+salt,iz*13,2);
                    int material=variation>.70f?1:0;
                    float growth=0,shelter=0;
                    if(citadel){
                        // Correlated mineral colour rather than pure random
                        // checkerboard: beds of cool, warm and weathered slabs.
                        float tone=Mathf.PerlinNoise(mid.x*.105f+18.4f,mid.y*.105f+31.2f)*.66f+variation*.34f;
                        material=tone>.74f?8:tone>.60f?1:tone<.34f?7:tone<.42f?9:0;
                        growth=Mathf.PerlinNoise(mid.x*.19f+113,mid.y*.19f+79);
                        shelter=Mathf.SmoothStep(0,1,(mid.magnitude-18)/11);
                        foreach(var cover in spec.structures){
                            float distance=ArenaMath.SurfaceDistance(cover,mid.x,mid.y);
                            if(distance<2.45f)shelter=Mathf.Max(shelter,1-Mathf.Clamp01(distance/2.45f));
                        }
                    }
                    if(traps){
                        float tone=Mathf.PerlinNoise(mid.x*.17f+36.1f,mid.y*.16f+61.5f)*.76f+variation*.24f;
                        material=tone>.57f?1:0;
                        growth=Mathf.PerlinNoise(mid.x*.31f+19,mid.y*.26f+71)*.45f;
                        shelter=Mathf.SmoothStep(0,1,(mid.magnitude-20)/7f)*.42f;
                        foreach(var cover in spec.structures){
                            float distance=ArenaMath.SurfaceDistance(cover,mid.x,mid.y);
                            if(distance<1.8f)shelter=Mathf.Max(shelter,(1-Mathf.Clamp01(distance/1.8f))*.70f);
                        }
                    }
                    // Forest: central tiled ritual court and broken pilgrim paths gradually blend
                    // into real dirt/moss polygons, not a wall-to-wall paved disc.
                    if(forest){
                        float r=mid.magnitude;
                        growth=Mathf.PerlinNoise(mid.x*.24f+82,mid.y*.24f+109);
                        shelter=Mathf.SmoothStep(0,1,(r-3.5f)/9f);
                        bool paved=ForestGroundLayout.Paved(mid,variation,growth);
                        if(!paved){
                            // Physically connected floor, with dense low clumps
                            // on sheltered banks, thinning toward the paths.
                            float bank=Mathf.SmoothStep(0,1,(ForestGroundLayout.PathDistance(mid)-.70f)/1.85f);
                            if(bank>.25f&&growth>.29f&&r<39){
                                for(int stage=0;stage<3;stage++)
                                    ForestUnderstory(stages[stage],p,mid,ix*11+salt,iz*13,stage,bank,growth);
                            }
                            continue;
                        }
                        material=variation*.38f+growth*.62f>.61f?1:0;
                    }
                    float rimDistance=definition.shape=="box"?Mathf.Min(definition.w*.5f-Mathf.Abs(mid.x),definition.d*.5f-Mathf.Abs(mid.y)):radius-mid.magnitude;
                    float snowRim=glacier?1-Mathf.Clamp01(rimDistance/3.5f):0;
                    float snowMask=glacier?snowSampler(new Vector3(mid.x,0,mid.y)).r:0;
                    if(sky){
                        // Weathering gathers along actual island edges, with pale
                        // and warm correlated courses on the ancient paving.
                        growth=Mathf.PerlinNoise(mid.x*.29f+74,mid.y*.29f+21);
                        shelter=1-Mathf.Clamp01(rimDistance/2.2f);
                        material=growth*.64f+variation*.36f>.60f?1:0;
                    }
                    // Slab geometry is slightly irregular, not a texture-only illusion.
                    var inner=new List<Vector2>();var edge=new List<Vector2>();
                    for(int k=0;k<p.Count;k++){
                        float inset=citadel?.022f+.022f*Hash(ix*11+salt,iz*13,k+4):(volcano||forest||sky||traps?.012f:.027f)+(volcano||forest||sky||traps?.016f:.024f)*Hash(ix*11+salt,iz*13,k+4);
                        if(forest&&mid.magnitude>ForestGroundLayout.CourtRadius)inset+=.07f+.09f*variation;
                        var point=Vector2.Lerp(p[k],mid,inset);edge.Add(point);inner.Add(Vector2.Lerp(point,mid,citadel?.027f:volcano||forest||sky||traps?.018f:.035f));
                        var next=Vector2.Lerp(p[(k+1)%p.Count],mid,inset);
                        // A chipped edge along selected long sides (actual geometry, not a random grid).
                        if(Vector2.Distance(point,next)>1.05f&&Hash(ix*11+salt,iz*13,k+77)>.46f){
                            var chip=Vector2.Lerp(Vector2.Lerp(point,next,.42f),mid,.055f);
                            edge.Add(chip);inner.Add(Vector2.Lerp(chip,mid,citadel?.024f:.038f));
                            var shoulder=Vector2.Lerp(point,next,.59f);
                            edge.Add(shoulder);inner.Add(Vector2.Lerp(shoulder,mid,citadel?.027f:volcano||forest||sky||traps?.018f:.035f));
                        }
                    }
                    float top=forest?.032f+variation*.057f:citadel||sky||traps?.019f+variation*.067f:glacier?.022f+variation*.048f:volcano?.035f+variation*.066f:bed+.16f+variation*.095f;float chance=Hash(ix*11+salt,iz*13,11);
                    for(int stage=0;stage<3;stage++){
                        var b=stages[stage];
                        if(stage==1&&chance<.25f||stage==2&&chance<.70f){
                            // Crumbled stones remain in the bed before a whole foundation collapses.
                            if(p.Count>=3)for(int k=0;k<3;k++){
                                var c=Vector2.Lerp(mid,edge[k%edge.Count],.43f);
                                float scale=.13f+.12f*Hash(ix*11+salt,iz*13,k+81);
                                var fragment=new List<Vector2>();for(int q=0;q<5;q++){float a=q*Mathf.PI*2/5;fragment.Add(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*scale);}
                                b.Top(fragment,bed+.07f,material);
                                for(int q=0;q<5;q++)b.Quad(b.V(fragment[q],bed),b.V(fragment[(q+1)%5],bed),b.V(fragment[(q+1)%5],bed+.07f),b.V(fragment[q],bed+.07f),2);
                            }
                            continue;
                        }
                        if(citadel||traps)CitadelSlabTop(b,inner,mid,top,material,growth,shelter,variation,ix*11+salt,iz*13);else b.PolygonTop(inner,top,material);
                        if(glacier){
                            // Compacted snow grows in irregular shoulders along
                            // slab and floe edges, not all-white random tiles.
                            // Mesh fragments share the actual damage-stage slab.
                            for(int q=0;q<inner.Count;q++){
                                int n=(q+1)%inner.Count;
                                float f=Hash(ix*11+salt,iz*13,q+296);
                                if(f<.81f-snowRim*.38f-snowMask*.31f)continue;
                                var a=inner[q];var c=inner[n];
                                if(Vector2.Distance(a,c)<.18f)continue;
                                float t=.16f+.26f*f+snowRim*.20f+snowMask*.10f;
                                var u=Vector2.Lerp(a,mid,t);var v=Vector2.Lerp(c,mid,t*.74f);
                                var ridge=Vector2.Lerp(Vector2.Lerp(a,c,.48f),mid,t*.47f);
                                float h=top+.026f+.042f*f;
                                b.Tri(b.V(a,top+.017f),b.V(u,top+.012f),b.V(ridge,h),4);
                                b.Tri(b.V(u,top+.012f),b.V(v,top+.008f),b.V(ridge,h),4);
                                b.Tri(b.V(v,top+.008f),b.V(c,top+.012f),b.V(ridge,h),4);
                                b.Tri(b.V(c,top+.012f),b.V(a,top+.017f),b.V(ridge,h),4);
                            }
                            if(variation>.40f&&snowMask>.65f){
                                var patch=new List<Vector2>();
                                for(int q=0;q<inner.Count;q++)patch.Add(Vector2.Lerp(mid,inner[q],.38f+.12f*Hash(ix*11+salt,iz*13,q+381)));
                                b.PolygonTop(patch,top+.041f,4);
                            }
                        }
                        if(sky&&shelter>.35f&&growth>.32f){
                            for(int j=0;j<inner.Count;j++){
                                int next=(j+1)%inner.Count;float f=Hash(ix*11+salt,iz*13,j+501);
                                if(f<.66f-shelter*.34f)continue;
                                var a=inner[j];var c=inner[next];if(Vector2.Distance(a,c)<.22f)continue;
                                var m=Vector2.Lerp(Vector2.Lerp(a,c,.46f),mid,.12f+.12f*growth);
                                var l=Vector2.Lerp(a,mid,.055f);var r=Vector2.Lerp(c,mid,.075f);
                                b.Tri(b.V(a,top+.01f),b.V(l,top+.01f),b.V(m,top+.025f),4);
                                b.Tri(b.V(m,top+.025f),b.V(r,top+.01f),b.V(c,top+.01f),4);
                                b.Tri(b.V(c,top+.01f),b.V(a,top+.01f),b.V(m,top+.025f),4);
                            }
                        }
                        if(forest&&growth>.38f&&mid.magnitude>4.95f){
                            for(int q=0;q<inner.Count;q++){
                                int n=(q+1)%inner.Count;
                                float chanceMoss=Hash(ix*11+salt,iz*13,q+418);
                                if(chanceMoss<.83f-growth*.65f-shelter*.09f)continue;
                                var a=inner[q];var c=inner[n];
                                if(Vector2.Distance(a,c)<.20f)continue;
                                var t=Vector2.Lerp(a,mid,.08f+.12f*growth);
                                var u=Vector2.Lerp(c,mid,.07f+.14f*chanceMoss);
                                var qv=Vector2.Lerp(Vector2.Lerp(a,c,.48f),mid,.15f);
                                b.Tri(b.V(a,top+.009f),b.V(t,top+.01f),b.V(qv,top+.026f),4);
                                b.Tri(b.V(qv,top+.026f),b.V(u,top+.009f),b.V(c,top+.009f),4);
                                b.Tri(b.V(c,top+.009f),b.V(a,top+.009f),b.V(qv,top+.026f),4);
                            }
                        }
                        if(!(glacier&&floorIndex==0))DrawSeal(b,inner,mid,top,seals);
                        if(citadel&&(!dense||chance>.27f))CitadelSeamLife(b,edge,mid,bed,top,growth,shelter,ix*11+salt,iz*13,stage);
                        if(!citadel&&!traps&&(forest||sky?(chance>.36f&&growth*.66f+shelter*.34f>.43f):chance>.46f)){
                            // Small patches of moss physically follow the bevel seam, not a flat decal sheet.
                            int k=(int)(variation*edge.Count)%edge.Count;int n=(k+1)%edge.Count;
                            var a=Vector2.Lerp(edge[k],edge[n],.19f);var c=Vector2.Lerp(edge[k],edge[n],.56f);
                            var d=Vector2.Lerp(c,mid,.10f);b.Tri(b.V(a,top+.007f),b.V(d,top+.007f),b.V(c,top+.007f),4);
                            // A few low plant blades, all part of the sector mesh, contribute a natural silhouette.
                            // Warm, restrained tufts grow out of protected seams.
                            int blades=glacier||volcano||traps?0:citadel?7+Mathf.FloorToInt(chance*8):4+Mathf.FloorToInt(chance*4);
                            if(citadel){
                                // Moss follows the protected edge and fills the
                                // same narrow mortar seam below the stone lip.
                                var a2=Vector2.Lerp(a,mid,-.032f);var c2=Vector2.Lerp(c,mid,-.032f);
                                b.Tri(b.V(a,top+.004f),b.V(c,top+.004f),b.V(c2,bed+.023f),4);
                                b.Tri(b.V(a,top+.004f),b.V(c2,bed+.023f),b.V(a2,bed+.023f),4);
                                b.Tri(b.V(a2,bed+.024f),b.V(c2,bed+.024f),b.V(Vector2.Lerp(c2,a2,.48f),bed+.034f),4);
                            }
                            for(int q=0;q<blades;q++){
                                var basePoint=Vector2.Lerp(a,c,(q+.5f)/blades);
                                float angle=Hash(ix*11+salt,iz*13,q+151)*Mathf.PI*2;
                                var facing=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                                var side=new Vector2(-facing.y,facing.x)*(citadel?.032f:.021f);
                                float h=.10f+.145f*Hash(ix*11+salt,iz*13,q+91);
                                var tip=b.V(basePoint+facing*(citadel?.095f:.07f),top+h);
                                var left=b.V(basePoint-side,top);var right=b.V(basePoint+side,top);
                                if(citadel){
                                    var bend=b.V(basePoint+facing*.035f,top+h*.55f);
                                    var l=b.V(basePoint+facing*.03f-side*.55f,top+h*.53f);
                                    var rr=b.V(basePoint+facing*.03f+side*.55f,top+h*.53f);
                                    b.Tri(left,bend,l,10);b.Tri(right,rr,bend,10);b.Tri(left,right,bend,4);
                                    b.Tri(l,bend,tip,10);b.Tri(rr,tip,bend,10);
                                    b.Tri(l,tip,bend,10);b.Tri(rr,bend,tip,10);
                                }else{b.Tri(left,tip,right,4);b.Tri(right,tip,left,4);}
                            }
                        }
                        for(int k=0;k<edge.Count;k++){
                            int n=(k+1)%edge.Count;
                            float bevel=citadel?.043f+.017f*Hash(ix*11+salt,iz*13,k+1110):traps?.033f+.014f*Hash(ix*11+salt,iz*13,k+1110):.065f;
                            b.Quad(b.V(edge[n],bed),b.V(edge[k],bed),b.V(edge[k],top-bevel),b.V(edge[n],top-bevel),2);
                            if(citadel||traps){
                                float m=Mathf.Clamp01((growth*.55f+shelter*.45f-.18f)*1.45f);
                                b.WeatheredQuad(b.V(edge[n],top-bevel),b.V(edge[k],top-bevel),b.V(inner[k],top-.007f),b.V(inner[n],top-.007f),material,new Color(1,m*.83f,variation,1),new Color(1,m,variation,1));
                            }else b.Quad(b.V(edge[n],top-bevel),b.V(edge[k],top-bevel),b.V(inner[k],top),b.V(inner[n],top),material);
                        }
                    }
                }
                tile.visualSlabCount=slabIndex;
                var center=Center(polygon);
                for(int k=0;k<polygon.Count;k++){
                    var a=polygon[k];var b=polygon[(k+1)%polygon.Count];
                    if(citadel){
                        // The same world-space coordinates produce identical
                        // lower-ring samples on both sides of every sector edge.
                        // The cliff reads as a layered island mass, yet each
                        // damaged sector still removes its own entire volume.
                        // Production sheet: flagstone lip → mortar → fractured stone → bedrock.
                        // Stronger radial waves so the mass reads as eroded geology, not a lathed cylinder.
                        Vector2 Ring(Vector2 v,float scale,float wave){
                            float angle=Mathf.Atan2(v.y,v.x);
                            float jag=wave*(Mathf.Sin(angle*7f+.4f)*.55f+Mathf.Sin(angle*13f+1.2f)*.45f);
                            return v*(scale+jag*Mathf.Clamp01(v.magnitude/radius));
                        }
                        float Depth(Vector2 v)=>-8.4f-7.1f*(1-Mathf.Clamp01(v.magnitude/radius))+.95f*Mathf.Sin(v.x*.22f+v.y*.19f)+.55f*Mathf.Cos(v.x*.11f-v.y*.27f);
                        var a1=Ring(a,.992f,.014f);var b1=Ring(b,.992f,.014f);
                        var a2=Ring(a,.955f,.028f);var b2=Ring(b,.955f,.028f);
                        var a3=Ring(a,.805f,.048f);var b3=Ring(b,.805f,.048f);
                        var a4=Ring(a,.48f,.078f);var b4=Ring(b,.48f,.078f);
                        foreach(var m in stages){
                            m.Quad(m.V(a,bed),m.V(b,bed),m.V(b1,-.55f),m.V(a1,-.55f),2); // mortar / bedding
                            m.Quad(m.V(a1,-.55f),m.V(b1,-.55f),m.V(b2,-1.85f),m.V(a2,-1.85f),3); // fractured stone
                            m.Quad(m.V(a2,-1.85f),m.V(b2,-1.85f),m.V(b3,-4.6f),m.V(a3,-4.6f),3);
                            m.Quad(m.V(a3,-4.6f),m.V(b3,-4.6f),m.V(b4,Depth(b)),m.V(a4,Depth(a)),3); // bedrock
                            m.Tri(m.V(Ring(center,.48f,.078f),Depth(center)),m.V(a4,Depth(a)),m.V(b4,Depth(b)),3);
                        }
                        continue;
                    }
                    if(glacier){
                        // Four connected glacial strata. The same local floor
                        // coordinates match sector boundaries; gaps between
                        // canonical floes are never filled by a collider.
                        float depth=bridge?2.6f:Mathf.Clamp(2.8f+radius*.63f,4.2f,9.8f);
                        float iceTaper=bridge?.70f:.56f;
                        Vector2 Ring(Vector2 v,float f,float wave)=>v*(f+wave*Mathf.Sin(Mathf.Atan2(v.y,v.x)*13+.42f)*Mathf.Clamp01(v.magnitude/radius));
                        var a1=Ring(a,.992f,.008f);var b1=Ring(b,.992f,.008f);var a2=Ring(a,.973f,.016f);var b2=Ring(b,.973f,.016f);
                        var a3=Ring(a,.88f,.035f);var b3=Ring(b,.88f,.035f);var a4=Ring(a,iceTaper,.047f);var b4=Ring(b,iceTaper,.047f);
                        foreach(var m in stages){
                            m.Quad(m.V(a,bed),m.V(b,bed),m.V(b1,-.38f),m.V(a1,-.38f),4);
                            m.Quad(m.V(a1,-.38f),m.V(b1,-.38f),m.V(b2,-depth*.24f),m.V(a2,-depth*.24f),3);
                            m.Quad(m.V(a2,-depth*.24f),m.V(b2,-depth*.24f),m.V(b3,-depth*.54f),m.V(a3,-depth*.54f),3);
                            m.Quad(m.V(a3,-depth*.54f),m.V(b3,-depth*.54f),m.V(b4,-depth),m.V(a4,-depth),7);
                            m.Tri(m.V(center*iceTaper,-depth),m.V(a4,-depth),m.V(b4,-depth),7);
                        }
                        continue;
                    }
                    if(volcano){
                        // Adjacent independent terrain sectors share the same
                        // strata at their boundaries. If one collapses its
                        // local geology disappears, exactly like its collision.
                        Vector2 Ring(Vector2 v,float scale,float uneven){
                            float angle=Mathf.Atan2(v.y,v.x);
                            return v*(scale+uneven*Mathf.Sin(angle*11+.37f)*Mathf.Clamp01(v.magnitude/radius));
                        }
                        float Depth(Vector2 v)=>-9.0f-.94f*Mathf.Sin(v.x*.23f+v.y*.19f);
                        var a1=Ring(a,.993f,.010f);var b1=Ring(b,.993f,.010f);
                        var a2=Ring(a,1.005f,.021f);var b2=Ring(b,1.005f,.021f);
                        var a3=Ring(a,.91f,.025f);var b3=Ring(b,.91f,.025f);
                        var a4=Ring(a,.77f,.030f);var b4=Ring(b,.77f,.030f);
                        foreach(var m in stages){
                            m.Quad(m.V(a,bed),m.V(b,bed),m.V(b1,-.54f),m.V(a1,-.54f),3);
                            m.Quad(m.V(a1,-.54f),m.V(b1,-.54f),m.V(b2,-2.12f),m.V(a2,-2.12f),3);
                            m.Quad(m.V(a2,-2.12f),m.V(b2,-2.12f),m.V(b3,-5.0f),m.V(a3,-5.0f),3);
                            m.Quad(m.V(a3,-5.0f),m.V(b3,-5.0f),m.V(b4,Depth(b)),m.V(a4,Depth(a)),3);
                            m.Tri(m.V(Ring(center,.77f,.030f),Depth(center)),m.V(a4,Depth(a)),m.V(b4,Depth(b)),3);
                        }
                        continue;
                    }
                    if(sky){
                        // Local-coordinate geological strata are continuous across
                        // sector boundaries and travel with the moving platform.
                        bool mobile=definition.move!=null&&definition.move.period>0;
                        float depth=mobile?4.25f:2.1f+radius*.99f;
                        Vector2 Ring(Vector2 v,float scale,float wav){
                            float a0=Mathf.Atan2(v.y,v.x);
                            return v*(scale+wav*Mathf.Sin(a0*9+.43f)*Mathf.Clamp01(v.magnitude/radius));
                        }
                        var a1=Ring(a,.987f,.008f);var b1=Ring(b,.987f,.008f);
                        var a2=Ring(a,.995f,.027f);var b2=Ring(b,.995f,.027f);
                        var a3=Ring(a,.82f,.038f);var b3=Ring(b,.82f,.038f);
                        var a4=Ring(a,.48f,.065f);var b4=Ring(b,.48f,.065f);
                        foreach(var m in stages){
                            m.Quad(m.V(a,bed),m.V(b,bed),m.V(b1,-.31f),m.V(a1,-.31f),8);
                            m.Quad(m.V(a1,-.31f),m.V(b1,-.31f),m.V(b2,-.24f*depth),m.V(a2,-.24f*depth),3);
                            m.Quad(m.V(a2,-.24f*depth),m.V(b2,-.24f*depth),m.V(b3,-.58f*depth),m.V(a3,-.58f*depth),3);
                            m.Quad(m.V(a3,-.58f*depth),m.V(b3,-.58f*depth),m.V(b4,-depth),m.V(a4,-depth),7);
                            m.Tri(m.V(Ring(center,.48f,.065f),-depth),m.V(a4,-depth),m.V(b4,-depth),7);
                        }
                        continue;
                    }
                    if(traps){
                        // A continuous ruined castle foundation, not a forest
                        // of disconnected triangular chunks underneath it.
                        Vector2 Ring(Vector2 v,float scale,float wave){
                            return v*(scale+wave*Mathf.Sin(Mathf.Atan2(v.y,v.x)*11+.52f)*Mathf.Clamp01(v.magnitude/radius));
                        }
                        float Depth(Vector2 v)=>-9.5f-.62f*Mathf.Sin(v.x*.22f+v.y*.18f);
                        var a1=Ring(a,.989f,.008f);var b1=Ring(b,.989f,.008f);
                        var a2=Ring(a,1.005f,.019f);var b2=Ring(b,1.005f,.019f);
                        var a3=Ring(a,.89f,.028f);var b3=Ring(b,.89f,.028f);
                        var a4=Ring(a,.72f,.034f);var b4=Ring(b,.72f,.034f);
                        foreach(var m in stages){
                            m.Quad(m.V(a,bed),m.V(b,bed),m.V(b1,-.42f),m.V(a1,-.42f),8);
                            m.Quad(m.V(a1,-.42f),m.V(b1,-.42f),m.V(b2,-2.05f),m.V(a2,-2.05f),3);
                            m.Quad(m.V(a2,-2.05f),m.V(b2,-2.05f),m.V(b3,-5.05f),m.V(a3,-5.05f),7);
                            m.Quad(m.V(a3,-5.05f),m.V(b3,-5.05f),m.V(b4,Depth(b)),m.V(a4,Depth(a)),7);
                            m.Tri(m.V(Ring(center,.72f,.034f),Depth(center)),m.V(a4,Depth(a)),m.V(b4,Depth(b)),7);
                        }
                        continue;
                    }
                    // Adjacent sky sectors share lower-ring samples, forming a continuous
                    // floating rock mass rather than separate narrow stalactites.
                    var lowA=local?a*.94f:Vector2.Lerp(a,center,.12f);var lowB=local?b*.94f:Vector2.Lerp(b,center,.12f);
                    float taper=glacier?.53f:.23f;var endA=local?a*taper:Vector2.Lerp(a,center,.48f);var endB=local?b*taper:Vector2.Lerp(b,center,.48f);
                    float low=local?-.85f:-1.2f,end=glacier?(bridge?-2.5f:-2.8f-radius*.64f):sky?(-1.8f-radius*.79f):-5.4f-Hash(ix,iz,23)*3.2f-5.8f*(1-Mathf.Clamp01(center.magnitude/radius));
                    foreach(var m in stages){
                        m.Quad(m.V(a,bed),m.V(b,bed),m.V(lowB,low),m.V(lowA,low),2);
                        m.Quad(m.V(lowA,low),m.V(lowB,low),m.V(endB,end),m.V(endA,end),3);
                        m.Tri(m.V(local?center*taper:center,end),m.V(endA,end),m.V(endB,end),3);
                    }
                }
                tile.stages=new Mesh[3];
                for(int i=0;i<3;i++)tile.stages[i]=save(name+"_stage"+i,stages[i].Finish(name+"_stage"+i));
                var display=new GameObject("Layered stone and geology");display.transform.SetParent(root.transform,false);
                tile.surface=display.AddComponent<MeshFilter>();tile.surface.sharedMesh=tile.stages[0];
                var keys=forest?new[]{"ForestPaving","ForestPavingWarm","ForestGroundBlend","ForestEarth","ForestMoss","ForestBronze","ForestRune","ForestGrassTuft","ForestBlossom"}:
                    sky?new[]{"SkyPaving","SkyPavingWarm","SkyMasonry","SkyCliff","SkyMoss","SkyBronze","SkyRune","SkyCliffDeep","SkyCarvedStone"}:
                    glacier?new[]{"GlacierGroundBlend","GlacierGroundBlendLight","GlacierCrust","GlacierStratifiedIce","GlacierSnow","Bronze","GlacierInlay","GlacierDeepIce","GlacierFrostEdge"}:
                    volcano?new[]{"VolcanicPaving","VolcanicPavingWarm","VolcanicMortar","VolcanicRock","VolcanicAsh","VolcanicBronze","TempleRuneFire","MoltenLava","MoltenRim"}:
                    traps?new[]{"SanctuaryPaving","SanctuaryPavingWarm","SanctuaryRecess","SanctuaryMasonry","SanctuaryRecess","SanctuaryBronze","TempleRuneVoid","SanctuaryRock","SanctuaryTrim"}:
                    new[]{"CitadelPaving","CitadelPavingWarm","CitadelMortar","CitadelCliff","CitadelMoss","Bronze","CitadelInlayRune","CitadelPavingCool","CitadelPavingPale","CitadelPavingWeathered","CitadelGrass"};
                var mats=new Material[keys.Length];for(int i=0;i<keys.Length;i++)mats[i]=art.Material(keys[i]);
                display.AddComponent<MeshRenderer>().sharedMaterials=mats;
                tile.collision=root.AddComponent<MeshCollider>();tile.collision.sharedMesh=save(name+"_collision",shape.Finish(name+"_collision"));
                list.Add(tile);
            }
            return list.ToArray();
        }
    }
}
