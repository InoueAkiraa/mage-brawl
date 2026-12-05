using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Gameplay;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.VFX {
    /// <summary>Map-scale ceremonial presentation, deliberately separate from
    /// ritual marks and damage. Every visible object is owned by this weather
    /// instance. Positions and optical animation derive from elapsed simulation
    /// time; not one of these meshes contributes a collider, force, or HP.</summary>
    public sealed class RitualWeatherVisual:IDisposable {
        sealed class Piece {
            public Transform transform; public MeshRenderer renderer;
            public int variant,minimumTier; public float seed;
            public Vector3 anchor; public TerrainTile owner;
        }
        sealed class Coat {
            public TerrainTile tile;public MeshFilter surface,overlay;public MeshRenderer source,renderer;
            public Mesh currentMesh;public int slots;
        }
        readonly Transform root;readonly Material material,hidden;
        readonly ArenaRuntime arena;readonly float radius;readonly string id;
        readonly List<Piece> pieces=new List<Piece>();
        readonly List<Coat> coats=new List<Coat>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        float strength,elapsed;bool active,disposed;
        public int VisibleObjects {
            get {
                int n=0;foreach(var p in pieces)if(p.renderer&&p.renderer.enabled&&p.renderer.gameObject.activeInHierarchy)n++;
                foreach(var c in coats)if(c.renderer&&c.renderer.enabled&&c.renderer.gameObject.activeInHierarchy)n++;
                return n;
            }
        }
        public int MeshTriangles {
            get {
                int count=0;foreach(var m in meshes)for(int i=0;m&&i<m.subMeshCount;i++)count+=(int)m.GetIndexCount(i)/3;return count;
            }
        }
        // This is the count of actual eligible surface submeshes being coated,
        // not a count of saved/temporarily overwritten shared material blocks.
        public int FrostedMaterialSlots {
            get {
                int n=0;foreach(var c in coats)if(c.tile&&c.tile.Alive&&c.renderer&&c.renderer.enabled&&c.renderer.gameObject.activeInHierarchy)n+=c.slots;return n;
            }
        }
        public RitualWeatherVisual(ArtCatalog art,Transform root,ArenaRuntime arena,string id,Color tint){
            this.root=root;this.arena=arena;this.id=id;radius=arena?arena.Spec.radius:35;
            material=art.Material("FxRitualWorld");
            if(!material)throw new InvalidOperationException("Missing FxRitualWorld material");
            if(id=="meteorfall") {
                var trail=Own(Trail());
                for(int i=0;i<9;i++)Add("Distant comet • no impact "+i,trail,0,new Color(1.5f,.59f,.24f),i,i<4?0:i<7?1:2,.9f);
                WeatherField(5,new Color(.90f,.42f,.14f),24,108,76,76);
            } else if(id=="astral_shift") {
                var ring=Own(Ring());
                for(int i=0;i<4;i++)Add("Gravity torn sky hoop "+i,ring,1,new Color(1.05f,.43f,1.65f),i,i<2?0:i==2?1:2,.83f);
                var stone=Own(Fragment());int n=0;
                if(arena){
                    var rng=new System.Random(1373);
                    // Attach each floating stone to a real extant floor. When
                    // a sector breaks, its presentation goes away; nothing
                    // remains to suggest an invisible platform.
                    for(int tries=0;tries<88&&n<27;tries++){
                        float a=tries*2.3999632f,rad=radius*(.15f+.75f*(float)rng.NextDouble());
                        var p=new Vector3(Mathf.Cos(a)*rad,0,Mathf.Sin(a)*rad);
                        if(!arena.TryFloor(p.x,p.z,0,out var y))continue;
                        TerrainTile tile=null;foreach(var candidate in arena.terrain)
                            if(candidate&&candidate.Alive&&candidate.Contains(p.x,p.z)){tile=candidate;break;}
                        if(!tile)continue;
                        var item=Add("Astral suspended shard "+n,stone,2,new Color(.86f,.40f,1.37f),n,n<12?0:n<20?1:2,.92f);
                        item.owner=tile;item.anchor=tile.transform.InverseTransformPoint(new Vector3(p.x,y+.14f,p.z));n++;
                    }
                }
                WeatherField(7,new Color(.7f,.26f,1.05f),12,88,56,56);
            } else {
                // Three luminous curtains plus a frieze of stylized crystal
                // ice outside the walking ring. None is an invisible wall.
                var curtain=Own(Curtain());
                for(int i=0;i<3;i++)Add("Auroral frost front "+i,curtain,3,
                    i==1?new Color(.39f,.63f,1.27f):new Color(.20f,1.06f,.92f),i,i<2?0:2,.76f);
                var shard=Own(Crystal());
                for(int i=0;i<18;i++)Add("Winter crown ice shard "+i,shard,8,new Color(.42f,.87f,1.25f),i,i<8?0:i<13?1:2,.91f);
                WeatherField(6,new Color(.73f,.96f,1.15f),19,144,92,92);
                hidden=new Material(material){name="Weather • excluded frost slots",hideFlags=HideFlags.DontSave};
                hidden.SetFloat("_RitualMode",-1);
                if(arena)CreateCoats();
            }
            ApplyBudget();
        }
        Mesh Own(Mesh m){meshes.Add(m);return m;}
        Piece Add(string name,Mesh mesh,int mode,Color color,int variant,int minimumTier,float opacity,float height=20){
            var g=new GameObject(name);g.transform.SetParent(root,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;Configure(r);
            var p=new Piece{transform=g.transform,renderer=r,variant=variant,minimumTier=minimumTier,
                seed=Repeat(variant*.6180339f+.223f)};
            block.Clear();block.SetFloat("_RitualMode",mode);block.SetColor("_RitualTint",color);
            block.SetVector("_RitualParams",new Vector4(radius,height,p.seed*6.283f,opacity));r.SetPropertyBlock(block);
            pieces.Add(p);return p;
        }
        static void Configure(MeshRenderer r){
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.allowOcclusionWhenDynamic=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;r.enabled=false;
        }
        void WeatherField(int mode,Color color,float height,int low,int medium,int high){
            int i=0;foreach(var count in new[]{low,medium,high}){
                var field=Own(Particles(radius*.94f,height,count,177+mode*191+i*71));
                var piece=Add("Deterministic atmospheric grains • tier "+i,field,mode,color,i,i,.76f,height);
                // Field pieces have their identity transform and are never
                // included in the moving world object switch below.
                piece.variant=-1;i++;
            }
        }
        void CreateCoats(){
            foreach(var tile in arena.terrain){
                if(!tile||!tile.surface)continue;
                var source=tile.surface.GetComponent<MeshRenderer>();
                if(!source||!tile.surface.sharedMesh)continue;
                var g=new GameObject("Frost • live surface overlay "+tile.name);g.transform.SetParent(root,false);
                var filter=g.AddComponent<MeshFilter>();var renderer=g.AddComponent<MeshRenderer>();Configure(renderer);
                var c=new Coat{tile=tile,surface=tile.surface,overlay=filter,source=source,renderer=renderer};
                Bind(c);coats.Add(c);
            }
        }
        void Bind(Coat c){
            var mesh=c.surface.sharedMesh;c.currentMesh=mesh;c.overlay.sharedMesh=mesh;c.slots=0;
            if(!mesh)return;
            var current=c.source.sharedMaterials;
            var mats=new Material[mesh.subMeshCount];
            for(int i=0;i<mats.Length;i++){
                var m=current.Length==0?null:current[Mathf.Min(i,current.Length-1)];
                bool frost=m&&m.name.IndexOf("Lava",StringComparison.OrdinalIgnoreCase)<0&&
                    m.name.IndexOf("Rune",StringComparison.OrdinalIgnoreCase)<0&&
                    m.name.IndexOf("Bronze",StringComparison.OrdinalIgnoreCase)<0;
                mats[i]=frost?material:hidden;if(frost)c.slots++;
            }
            c.renderer.sharedMaterials=mats;
            // Per-slot MPBs only on the overlay's eligible slots. Existing
            // damage stages and combat-owned surface materials are never read
            // back into a shared MPB, nor overwritten by a later Dispose.
            block.Clear();block.SetFloat("_RitualMode",4);
            block.SetVector("_RitualParams",new Vector4(radius,20,0,1));
            block.SetColor("_RitualTint",Color.white);
            for(int i=0;i<mats.Length;i++)c.renderer.SetPropertyBlock(mats[i]==material?block:null,i);
        }
        public void ApplyBudget(){
            if(disposed)return;
            int tier=(int)GraphicsQuality.Active;
            foreach(var p in pieces)if(p.renderer)
                p.renderer.enabled=strength>.003f&&p.minimumTier<=tier&&(!p.owner||p.owner.Alive);
            foreach(var c in coats)if(c.renderer)c.renderer.enabled=strength>.003f&&c.slots>0&&c.tile&&c.tile.Alive&&c.source.gameObject.activeInHierarchy;
        }
        static float Repeat(float x)=>x-Mathf.Floor(x);
        public void Apply(float strength,float elapsed,bool active){
            if(disposed)return;
            this.strength=Mathf.Clamp01(strength);this.elapsed=Mathf.Max(0,elapsed);this.active=active;
            float t=this.elapsed,w=this.strength;
            foreach(var p in pieces){
                if(p.variant<0)continue; // analytical billboards in shader
                int i=p.variant;var tr=p.transform;float seed=p.seed;
                if(id=="meteorfall"){
                    // 4-9 exterior decorative bodies fall entirely outside
                    // the arena. The actual marked meteors are separate.
                    float a=i*2.39996f+.5f;
                    var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var side=new Vector3(-outward.z,0,outward.x);
                    float travel=Repeat(t*.24f+seed);
                    Vector3 from=outward*(radius*1.67f+25)+side*(radius*.40f)+Vector3.up*(radius*.88f+34);
                    Vector3 end=outward*(radius*1.32f+17)-side*(radius*.29f)+Vector3.up*(radius*.17f+5);
                    tr.localPosition=Vector3.Lerp(from,end,travel);
                    tr.localRotation=Quaternion.LookRotation((end-from).normalized,Vector3.up);
                    float envelope=Mathf.SmoothStep(0,1,travel*6)*(1-Mathf.SmoothStep(.78f,1,travel));
                    float size=(20+i%3*5)*Mathf.Max(.025f,envelope*Mathf.SmoothStep(.18f,1,w));
                    tr.localScale=new Vector3(size,size,size);
                }else if(id=="astral_shift"){
                    if(p.owner){
                        var floor=p.owner.transform.TransformPoint(p.anchor);
                        float lift=(1.5f+(i%5)*.76f)*w;
                        tr.position=floor+Vector3.up*lift+new Vector3(Mathf.Cos(t*.72f+seed*9),0,Mathf.Sin(t*.72f+seed*9))*w*.44f;
                        tr.rotation=Quaternion.Euler(31+t*23+seed*90,seed*340+t*37,seed*15+t*13);
                        tr.localScale=Vector3.one*(.24f+(i%4)*.14f)*Mathf.Max(.025f,w);
                    }else {
                        float r=radius*(1.18f+i*.25f)+11;
                        tr.localPosition=new Vector3(0,radius*(.42f+i*.14f)+9,0);
                        tr.localRotation=Quaternion.Euler(13+i*11+Mathf.Sin(t*.27f+i)*7,t*(i%2==0?5:-5)+i*79,-7-i*6);
                        tr.localScale=Vector3.one*(r*(.90f+.10f*w));
                    }
                }else if(p.renderer.gameObject.name.StartsWith("Auroral",StringComparison.Ordinal)){
                    float r=radius*(1.22f+i*.14f)+12;
                    tr.localPosition=Vector3.up*(radius*.21f+i*4.5f+3);
                    tr.localRotation=Quaternion.Euler(0,29+i*119+t*(i==1?-1.2f:1.4f),0);
                    tr.localScale=new Vector3(r,r*(.72f+.28f*w),r);
                }else{
                    float a=i*2.399963f+.23f;
                    float r=radius*(1.18f+.14f*(i%4))+11;
                    var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    float phase=Mathf.Clamp01((t-.4f-Repeat(seed*3)*1.7f)/1.35f);
                    float settle=Mathf.SmoothStep(0,1,phase)*w;
                    tr.localPosition=outward*r+Vector3.up*(-1.6f+settle*2.15f);
                    tr.localRotation=Quaternion.Euler(13*Mathf.Sin(i*2.7f),i*71,12*Mathf.Cos(i*1.9f));
                    float h=(4.2f+(i%5)*.8f)*Mathf.Max(.025f,settle);
                    tr.localScale=new Vector3(1.1f+(i%3)*.5f,h,.87f+(i%4)*.32f);
                }
            }
            foreach(var c in coats){
                if(!c.surface||!c.overlay||!c.tile)continue;
                if(c.currentMesh!=c.surface.sharedMesh)Bind(c);
                // Follow moving floors and damage-stage mesh changes without
                // copying mesh data out of the optimized GPU-only visual.
                var source=c.surface.transform;
                c.overlay.transform.SetPositionAndRotation(source.position,source.rotation);
                Vector3 world=source.lossyScale,parentScale=root.lossyScale;
                c.overlay.transform.localScale=new Vector3(world.x/Mathf.Max(.001f,parentScale.x),world.y/Mathf.Max(.001f,parentScale.y),world.z/Mathf.Max(.001f,parentScale.z));
            }
            ApplyBudget();
        }
        public void Dispose(){
            if(disposed)return;disposed=true;
            foreach(var p in pieces)if(p.renderer){p.renderer.enabled=false;UnityEngine.Object.Destroy(p.renderer.gameObject);}
            foreach(var c in coats)if(c.renderer){c.renderer.enabled=false;UnityEngine.Object.Destroy(c.renderer.gameObject);}
            foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);
            if(hidden)UnityEngine.Object.Destroy(hidden);
            pieces.Clear();coats.Clear();meshes.Clear();
        }

        // Runtime authored meshes are only a few hundred triangles each and
        // use no external source model or texture.
        sealed class Geometry {
            public readonly List<Vector3> v=new List<Vector3>();
            public readonly List<Vector2> uv=new List<Vector2>(),data=new List<Vector2>();
            public readonly List<int> ix=new List<int>();
            public int Vertex(Vector3 p,Vector2 coord,Vector2 payload=default){int i=v.Count;v.Add(p);uv.Add(coord);data.Add(payload);return i;}
            public void Quad(int a,int b,int c,int d){ix.Add(a);ix.Add(b);ix.Add(c);ix.Add(a);ix.Add(c);ix.Add(d);}
            public void Triangle(Vector3 a,Vector3 b,Vector3 c){int i=Vertex(a,new Vector2(0,0));Vertex(b,new Vector2(.5f,1));Vertex(c,new Vector2(1,0));ix.Add(i);ix.Add(i+1);ix.Add(i+2);}
            public Mesh Mesh(string name){
                var m=new Mesh{name=name,hideFlags=HideFlags.DontSave};m.SetVertices(v);m.SetUVs(0,uv);m.SetUVs(1,data);m.SetTriangles(ix,0);
                m.RecalculateNormals();m.RecalculateBounds();return m;
            }
        }
        static Mesh Trail(){
            var g=new Geometry();const int steps=32;
            // Three crossed swept surfaces. A viewer on any side sees the
            // curved hot core/tail without a camera-local billboard.
            for(int blade=0;blade<3;blade++){
                var axis=new Vector3(Mathf.Cos(blade*Mathf.PI/3),Mathf.Sin(blade*Mathf.PI/3),0);
                int first=g.v.Count;
                for(int k=0;k<=steps;k++){
                    float u=k/(float)steps,width=(.052f+.054f*Mathf.Sin(u*Mathf.PI))*(1-u*.91f);
                    var center=new Vector3(Mathf.Sin(u*2.9f)*u*.13f,Mathf.Sin(u*5.3f)*.03f,-u);
                    g.Vertex(center-axis*width,new Vector2(u,0));g.Vertex(center+axis*width,new Vector2(u,1));
                    if(k<steps){int a=first+k*2;g.Quad(a,a+2,a+3,a+1);}
                }
            }
            return g.Mesh("Ritual • sculpted comet streak");
        }
        static Mesh Ring(){
            var g=new Geometry();const int steps=108;
            for(int k=0;k<=steps;k++){
                float u=k/(float)steps,a=u*Mathf.PI*2;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                float wave=Mathf.Sin(a*3)*.042f+Mathf.Sin(a*7)*.012f;
                g.Vertex(radial*.962f+Vector3.up*wave,new Vector2(u,0));
                g.Vertex(radial*1.039f+Vector3.up*(wave+.013f*Mathf.Sin(a*5)),new Vector2(u,1));
                if(k<steps){int i=k*2;g.Quad(i,i+2,i+3,i+1);}
            }
            return g.Mesh("Ritual • warped monumental band");
        }
        static Mesh Curtain(){
            var g=new Geometry();const int spans=104,rows=8;
            for(int x=0;x<=spans;x++){
                float u=x/(float)spans,a=(-.92f+u*1.84f)*Mathf.PI;
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                for(int y=0;y<=rows;y++){
                    float v=y/(float)rows;
                    float r=1+.035f*Mathf.Sin(a*11+v*3)+.026f*Mathf.Sin(a*4);
                    float h=.06f+.063f*Mathf.Sin(a*3)+.048f*Mathf.Sin(a*7)+v*(.31f+.067f*Mathf.Sin(a*9));
                    g.Vertex(radial*r+Vector3.up*h,new Vector2(u,v));
                }
            }
            for(int x=0;x<spans;x++)for(int y=0;y<rows;y++){int a=x*(rows+1)+y,b=a+rows+1;g.Quad(a,b,b+1,a+1);}
            return g.Mesh("Ritual • folded aurora curtain");
        }
        static Mesh Fragment(){
            var g=new Geometry();const int n=7;
            var lower=new Vector3[n];var upper=new Vector3[n];
            for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n,r=.66f+.12f*Mathf.Sin(i*2.3f);
                lower[i]=new Vector3(Mathf.Cos(a)*r,-.31f+.12f*Mathf.Sin(i*1.9f),Mathf.Sin(a)*r);
                upper[i]=new Vector3(Mathf.Cos(a+.28f)*r*.85f,.35f+.15f*Mathf.Sin(i*.9f),Mathf.Sin(a+.28f)*r*.85f);
            }
            for(int i=0;i<n;i++){
                int j=(i+1)%n;g.Triangle(lower[i],upper[i],lower[j]);g.Triangle(lower[j],upper[i],upper[j]);
                g.Triangle(upper[i],new Vector3(.18f,.76f,-.1f),upper[j]);
                g.Triangle(lower[j],new Vector3(-.12f,-.68f,.12f),lower[i]);
            }
            return g.Mesh("Ritual • rough levitating rock");
        }
        static Mesh Crystal(){
            var g=new Geometry();const int n=6;var bottom=new Vector3[n];var top=new Vector3[n];
            for(int i=0;i<n;i++){
                float a=i*2*Mathf.PI/n;bottom[i]=new Vector3(Mathf.Cos(a)*.54f,-.25f,Mathf.Sin(a)*.54f);
                top[i]=new Vector3(Mathf.Cos(a)*.43f,.67f+.035f*Mathf.Sin(i*2),Mathf.Sin(a)*.43f);
            }
            for(int i=0;i<n;i++){int j=(i+1)%n;g.Triangle(bottom[i],top[i],bottom[j]);g.Triangle(bottom[j],top[i],top[j]);g.Triangle(top[i],new Vector3(.04f,1.04f,.09f),top[j]);g.Triangle(bottom[j],new Vector3(0,-.25f,0),bottom[i]);}
            return g.Mesh("Ritual • faceted frost monolith");
        }
        static Mesh Particles(float radius,float height,int count,int seed){
            var rng=new System.Random(seed);var g=new Geometry();
            for(int k=0;k<count;k++){
                float a=(float)rng.NextDouble()*Mathf.PI*2,r=Mathf.Sqrt((float)rng.NextDouble())*radius;
                var p=new Vector3(Mathf.Cos(a)*r,(float)rng.NextDouble()*height,Mathf.Sin(a)*r);
                var payload=new Vector2(.046f+(float)rng.NextDouble()*.115f,(float)rng.NextDouble());
                int i=g.Vertex(p,new Vector2(-1,-1),payload);g.Vertex(p,new Vector2(-1,1),payload);
                g.Vertex(p,new Vector2(1,1),payload);g.Vertex(p,new Vector2(1,-1),payload);g.Quad(i,i+1,i+2,i+3);
            }
            var m=g.Mesh("Ritual • analytical airborne grains");
            // The vertices all store quad centres. Expand bounds for the
            // shader's deterministic drift and billboard offset.
            m.bounds=new Bounds(Vector3.up*height*.5f,new Vector3(radius*2+6,height+4,radius*2+6));
            return m;
        }
    }
}
