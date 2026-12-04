using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>Three reference-led biome kits. Decorative geology is below the actual
    /// play surfaces; structural art is attached to physical cover or its terrain sector.</summary>
    public sealed class ExtremeDressing {
        readonly ArenaSpec spec;readonly ArtCatalog art;readonly ArenaRuntime arena;readonly Func<string,Mesh,Mesh> save;
        readonly System.Random rng;
        string Masonry=>spec.id=="glacier"?"GlacierMasonry":spec.id=="volcano"?"VolcanicMasonry":"SanctuaryMasonry";
        string Trim=>spec.id=="glacier"?"GlacierTrim":spec.id=="volcano"?"VolcanicTrim":"SanctuaryTrim";
        string Rock=>spec.id=="glacier"?"GlacialIce":spec.id=="volcano"?"VolcanicRock":"SanctuaryRecess";
        public ExtremeDressing(ArenaSpec spec,ArtCatalog art,ArenaRuntime arena,Func<string,Mesh,Mesh> save){
            this.spec=spec;this.art=art;this.arena=arena;this.save=save;rng=new System.Random(spec.id=="glacier"?5123:spec.id=="volcano"?2197:8152);
        }
        float Rand(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
        GameObject Group(string name,Transform parent,Vector3 pos,float yaw=0){
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.position=pos;g.transform.rotation=Quaternion.Euler(0,yaw,0);
            var s=parent.lossyScale;g.transform.localScale=new Vector3(1/Mathf.Max(.001f,Mathf.Abs(s.x)),1/Mathf.Max(.001f,Mathf.Abs(s.y)),1/Mathf.Max(.001f,Mathf.Abs(s.z)));return g;
        }
        GameObject Place(string key,Transform owner,Vector3 pos,Vector3 size,float yaw=0,string replacement=null,bool shadows=false){
            var g=Group("Biome · "+key,owner,pos,yaw);var model=ArenaFactory.Fit(art,key,g.transform,size);
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                if(!shadows)r.shadowCastingMode=ShadowCastingMode.Off;
                if(replacement!=null){var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name.StartsWith("Library")||mats[i].name.StartsWith("Extreme")||mats[i].name.StartsWith("Stone")||mats[i].name=="Sandstone"||mats[i].name=="Slate"||mats[i].name=="Ice"||mats[i].name=="IceLight"))mats[i]=art.Material(replacement);
                    r.sharedMaterials=mats;}
            }
            if(key.StartsWith("lib_"))arena.libraryPlacements++;return g;
        }
        TerrainTile Owner(float x,float z,IEnumerable<TerrainTile> tiles=null)=>(tiles??arena.terrain).OrderBy(t=>t.Distance(x,z)).First();
        float Height(float x,float z)=>CitadelTerrain.SurfaceHeight(spec,x,z);
        Vector3 Ground(float x,float z,float offset=0)=>new Vector3(x,Height(x,z)+offset,z);
        StructureView Cover(string id)=>arena.structures.First(s=>s.spec.id==id);
        bool NearSpawn(Vector3 pos,float r)=>spec.spawns.Any(p=>Vector2.Distance(new Vector2(pos.x,pos.z),new Vector2(p.x,p.z))<r);
        bool NearCover(Vector3 p,float extra)=>arena.structures.Any(s=>ArenaMath.SurfaceDistance(s.spec,p.x,p.z)<extra);
        bool Lava(Vector3 p,float margin=0)=>spec.hazards!=null&&spec.hazards.Any(h=>Vector2.Distance(new Vector2(p.x,p.z),new Vector2(h.x,h.z))<h.r+margin);
        GameObject MeshObject(string name,Transform owner,Vector3 pos,Mesh mesh,string[] keys,float yaw=0,bool shadows=true){
            var g=Group(name,owner,pos,yaw);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterials=keys.Select(art.Material).ToArray();if(!shadows)r.shadowCastingMode=ShadowCastingMode.Off;return g;
        }
        void Light(Transform parent,Vector3 p,Color color,float radius,float intensity){
            var g=Group("Local magical light",parent,p);var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.range=radius;l.intensity=intensity;l.shadows=LightShadows.None;
        }
        void Flame(Transform parent,Vector3 pos,float size,bool icy=false){
            var g=Group(icy?"Frozen lantern shimmer":"Brazier flame and sparks",parent,pos);var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=icy?21:36;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.48f,.9f);main.startSpeed=new ParticleSystem.MinMaxCurve(.32f*size,.98f*size);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.21f,size*.55f);main.startColor=icy?new Color(.3f,.85f,1,.9f):new Color(1f,.47f,.12f,.94f);
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=16;shape.radius=size*.13f;shape.rotation=new Vector3(-90,0,0);
            var em=p.emission;em.rateOverTime=icy?16:30;var color=p.colorOverLifetime;color.enabled=true;var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(icy?new Color(.28f,.75f,1):new Color(1,.27f,.035f),1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(1,.20f),new GradientAlphaKey(0,1)});
            color.color=new ParticleSystem.MinMaxGradient(gradient);var ren=p.GetComponent<ParticleSystemRenderer>();ren.sharedMaterial=art.Material(icy?"FxParticle":"BiomeFlame");ren.shadowCastingMode=ShadowCastingMode.Off;
        }
        void Brazier(Transform owner,Vector3 pos,float scale,bool icy=false){
            var g=Group("Forged brazier",owner,pos);
            var model=MeshObject("Carved bowl",g.transform,pos,BrazierMesh(save),new[]{Masonry,"Bronze",icy?"TempleRuneIce":"TempleRuneFire"});
            model.transform.localScale=Vector3.one*scale;
            Flame(g.transform,pos+Vector3.up*(scale*1.12f),scale*.92f,icy);
            Light(g.transform,pos+Vector3.up*scale*1.52f,icy?new Color(.30f,.80f,1):new Color(1,.39f,.12f),scale*4.5f,icy?1.2f:2.1f);
        }
        void Glacier(Transform backdrop){
            var floors=arena.transform.Find("Walkable floor");
            for(int i=0;i<spec.floors.Length;i++){
                var f=spec.floors[i];var root=floors.Find("Floor "+i);var sectors=root.GetComponentsInChildren<TerrainTile>();
                bool bridge=f.shape=="box"&&Mathf.Min(f.w,f.d)<4;int n=bridge?4:f.shape=="cyl"?9:6;
                for(int j=0;j<n;j++){
                    float a=(j+.18f)*Mathf.PI*2/n;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var rim=f.shape=="cyl"?dir*(f.r-.35f):new Vector3(dir.x*f.w*.46f,0,dir.z*f.d*.46f);
                    var p=root.TransformPoint(rim);p.y=Height(p.x,p.z);
                    var tile=Owner(p.x,p.z,sectors);float depth=bridge?2.3f:Rand(3.9f,7.5f);
                    var cliff=p+Vector3.down*depth;float width=bridge?2.4f:Rand(3.3f,5.9f);
                    Place(j%2==0?"lib_extreme_namaqualand_cliff_01":"lib_extreme_rock_face_01",tile.surface.transform,cliff,new Vector3(width,depth-.28f,bridge?.9f:1.95f),90-a*Mathf.Rad2Deg,Rock);
                    if(!bridge&&j%2==0){
                        var shard=p+Vector3.down*.65f+dir*.22f;
                        Place("lib_extreme_moon_rock_01",tile.surface.transform,shard,new Vector3(1.28f,.68f,.96f),Rand(0,360), "GlacierSnow");
                    }
                }
            }
            foreach(var st in arena.structures){
                var p=st.transform.position;var tile=Owner(p.x,p.z);
                // The original cover coordinates remain on their physical floes or
                // their original overhanging rock ledges; collapse removes their support.
                st.transform.SetParent(tile.surface.transform,true);
                if(!tile.Contains(p.x,p.z))Place("lib_extreme_rock_09",tile.surface.transform,p-Vector3.up*1.75f,new Vector3(st.spec.r*2+1.2f,1.72f,st.spec.r*2+1.2f),Rand(0,360),Rock);
                if(st.spec.kind=="icepillar"){
                    var baseRoot=st.ruin?st.ruin:st.visual;
                    for(int k=0;k<3;k++){
                        float a=k*Mathf.PI*2/3;var q=p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*st.spec.r*.83f;
                        Place("lib_extreme_moon_rock_01",baseRoot,q-Vector3.up*.10f,new Vector3(1.03f,.48f,.95f),Rand(0,360),"GlacierSnow");
                    }
                }
            }
            // Two independent broken vaults reach towards each other. Their piers
            // have real colliders; each arm is owned by the top destruction group.
            var left=Cover("s10");var right=Cover("s11");
            var center=(left.transform.position+right.transform.position)*.5f;center.y=(left.transform.position.y+right.transform.position.y)*.5f+4.8f;
            MeshObject("Frozen fragmented vault • north",left.top,center,FrozenVault(save,0),new[]{Masonry,Trim,Rock},-90);
            MeshObject("Frozen fragmented vault • south",right.top,center,FrozenVault(save,1),new[]{Masonry,Trim,Rock},-90);
            var gate=Cover("glacier_sanctuary");
            for(int sign=-1;sign<=1;sign+=2){
                var p=gate.transform.position+new Vector3(1.45f,0,sign*3.25f);p.y=Height(p.x,p.z);
                if(Owner(p.x,p.z).Distance(p.x,p.z)<.2f)Brazier(Owner(p.x,p.z).surface.transform,p,.72f,true);
            }
            // Ice below the arena is a distant rift floor, never invisible playable cover.
            MeshObject("Glacial gorge floor",backdrop,new Vector3(0,spec.theme.belowY-1.2f,0),Disk(save,"glacier_gorge",110),new[]{"GlacialIce"},0,false);
            var mountain=Mountain(save,"glacier_mountain",false);
            for(int i=0;i<13;i++){
                float a=i*Mathf.PI*2/13+Rand(-.14f,.14f);float r=Rand(54,88);var p=new Vector3(Mathf.Cos(a)*r,-17+Rand(-2,4),Mathf.Sin(a)*r);
                var m=MeshObject("Snow-capped jagged mountain",backdrop,p,mountain,new[]{"GlacierMasonry","GlacierSnow","GlacierRecess"},Rand(0,360),false);
                m.transform.localScale=new Vector3(Rand(14,26),Rand(25,45),Rand(15,28));
            }
            for(int i=0;i<7;i++){
                float a=i*Mathf.PI*2/7+.21f;float r=Rand(62,91);var p=new Vector3(Mathf.Cos(a)*r,-18,Mathf.Sin(a)*r);
                var m=MeshObject("Shoulder of the snowy mountain ridge",backdrop,p,mountain,new[]{"GlacierMasonry","GlacierSnow","GlacierRecess"},a*Mathf.Rad2Deg,false);
                m.transform.localScale=new Vector3(Rand(25,39),Rand(16,29),Rand(12,20));
            }
            // Several large nearby glacier walls give visible depth from player eye height.
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI*2/8+.17f;var p=new Vector3(Mathf.Cos(a)*41,-13,Mathf.Sin(a)*41);
                Place("lib_extreme_namaqualand_cliff_01",backdrop,p,new Vector3(15,17,9),90-a*Mathf.Rad2Deg,"GlacierRecess");
                Place("lib_extreme_rock_09",backdrop,p+Vector3.up*15,new Vector3(9.0f,3.8f,7.5f),Rand(0,360),"GlacierSnow");
            }
        }
        void RimRuins(Transform backdrop,bool volcanic){
            Mesh arch=CitadelArch.Crown(save);
            float radius=spec.radius;
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI*2/12+.10f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var t=new Vector3(-d.z,0,d.x);
                var edge=Ground(d.x*(radius-1.1f),d.z*(radius-1.1f));var owner=Owner(edge.x,edge.z).surface.transform;
                var center=Ground(d.x*(radius+.65f),d.z*(radius+.65f));center.y-=.55f;
                // Actual geological backing below the non-walkable perimeter ruins.
                Place("lib_extreme_namaqualand_cliff_01",owner,center-Vector3.up*6,new Vector3(7.1f,6.2f,4.4f),90-a*Mathf.Rad2Deg,Rock);
                Place("lib_kay_floor_foundation_front",owner,center-Vector3.up*.75f,new Vector3(7.2f,.85f,3.2f),90-a*Mathf.Rad2Deg,Masonry);
                if(i%3==0){
                    var p=Place("lib_kay_wall_broken",owner,center,new Vector3(7.0f,Rand(4.5f,6.9f),1.3f),90-a*Mathf.Rad2Deg,Masonry);
                    Place("lib_kay_wall_cracked",owner,center+t*2.2f+Vector3.up*.18f,new Vector3(2.6f,3.4f,1.15f),90-a*Mathf.Rad2Deg,Masonry);
                }else{
                    float height=Rand(4.9f,6.6f),span=Rand(.86f,1.08f);
                    for(int side=-1;side<=1;side+=2){
                        var p=center+t*(side*2.77f*span);
                        Place("lib_kay_pillar_decorated",owner,p,new Vector3(1.35f,height,1.32f),90-a*Mathf.Rad2Deg,Masonry);
                        if(i%4==1)Place("lib_kay_banner_thin_blue",owner,p+Vector3.up*height*.49f-d*.72f,new Vector3(.83f,2.45f,.17f),90-a*Mathf.Rad2Deg);
                    }
                    var vault=MeshObject("Ancient outer vault",owner,center+Vector3.up*height,arch,new[]{Masonry,Trim},90-a*Mathf.Rad2Deg,false);
                    vault.transform.localScale=new Vector3(span,span,1.14f);
                }
                if(i%3==1){var p=Ground(d.x*(radius-2.2f),d.z*(radius-2.2f));if(!NearSpawn(p,2.4f)&&!NearCover(p,.7f))Brazier(owner,p,.72f);}
            }
        }
        void Volcano(Transform backdrop){
            // The lava pool geometry lives in the same terrain submesh as the actual
            // sectors, aligned to the canonical hazard radius rather than a fake decal.
            foreach(var h in spec.hazards){
                var p=Ground(h.x,h.z);var owner=Owner(h.x,h.z).surface.transform;
                Light(owner,p+Vector3.up*.65f,new Color(1,.32f,.07f),h.r*2.7f,2.3f);
                for(int i=0;i<4;i++){
                    float a=i*Mathf.PI*.5f+Rand(-.14f,.14f);var q=Ground(h.x+Mathf.Cos(a)*(h.r+.24f),h.z+Mathf.Sin(a)*(h.r+.24f),-.10f);
                    if(!NearSpawn(q,1.5f)&&!NearCover(q,.22f))Place("lib_extreme_moon_rock_01",Owner(q.x,q.z).surface.transform,q,new Vector3(.86f,.32f,.78f),Rand(0,360),Rock);
                }
            }
            GateAccents("volcano_sanctuary","volcano_wing_l","volcano_wing_r",true);
            RimRuins(backdrop,true);
            MeshObject("Molten caldera under the arena",backdrop,new Vector3(0,spec.theme.belowY,0),Disk(save,"volcano_basin",98),new[]{"MoltenLava"},0,false);
            var mountain=Mountain(save,"volcanic_mountain",true);
            for(int i=0;i<11;i++){
                float a=i*Mathf.PI*2/11+Rand(-.08f,.08f);float r=Rand(52,86);
                var p=new Vector3(Mathf.Cos(a)*r,spec.theme.belowY-2,Mathf.Sin(a)*r);
                var m=MeshObject("Volcanic mountain silhouette",backdrop,p,mountain,new[]{"VolcanicRock","VolcanicMasonry","MoltenLava"},Rand(0,360),false);
                m.transform.localScale=new Vector3(Rand(13,25),Rand(20,34),Rand(15,27));
            }
            var summit=new Vector3(-8,spec.theme.belowY-4,-65);
            var hero=MeshObject("The active volcanic mountain",backdrop,summit,mountain,new[]{"VolcanicRock","VolcanicMasonry","MoltenLava"},32,false);
            hero.transform.localScale=new Vector3(29,49,31);
            var crater=summit+Vector3.up*49;
            Flame(backdrop,crater+Vector3.up*.6f,7.4f);Light(backdrop,crater+Vector3.up*2,new Color(1,.25f,.07f),15,3.0f);
            Plume(backdrop,crater+Vector3.up*1.4f);
        }
        void Plume(Transform parent,Vector3 pos){
            var g=Group("Eruption ash plume",parent,pos);var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=112;
            main.startLifetime=new ParticleSystem.MinMaxCurve(3.5f,6.0f);main.startSpeed=new ParticleSystem.MinMaxCurve(2.2f,4.7f);
            main.startSize=new ParticleSystem.MinMaxCurve(3.8f,6.8f);main.startColor=new ParticleSystem.MinMaxGradient(new Color(.20f,.15f,.19f,.81f),new Color(.37f,.26f,.27f,.73f));
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=20;shape.radius=2.0f;shape.rotation=new Vector3(-90,0,0);
            var em=p.emission;em.rateOverTime=20;
            var noise=p.noise;noise.enabled=true;noise.strength=1.9f;noise.frequency=.18f;
            var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.Linear(0,.50f,1,1.7f));
            var col=p.colorOverLifetime;col.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.68f,.64f,.72f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.15f),new GradientAlphaKey(.56f,.65f),new GradientAlphaKey(0,1)});col.color=new ParticleSystem.MinMaxGradient(gradient);
            var ren=p.GetComponent<ParticleSystemRenderer>();ren.sharedMaterial=art.Material("VolcanicSmoke");ren.shadowCastingMode=ShadowCastingMode.Off;
        }
        void GateAccents(string gateId,string leftId,string rightId,bool volcanic){
            var gate=Cover(gateId);
            foreach(var side in new[]{Cover(leftId),Cover(rightId)}){
                var p=side.transform.position;
                var owner=Owner(p.x,p.z).surface.transform;
                var b=Ground(p.x,p.z+1.65f);
                if(!Lava(b,.25f)&&!NearSpawn(b,1.2f))Brazier(owner,b,.90f);
                var post=side.visual;
                Place("lib_kay_banner_patternA_blue",side.middle?side.middle:post,p+new Vector3(0,side.spec.h*.44f,1.04f),new Vector3(.82f,2.0f,.15f),0);
            }
            for(int sign=-1;sign<=1;sign+=2){
                var p=gate.transform.position+new Vector3(sign*3.02f,2.05f,1.47f);
                Light(gate.middle,p,volcanic?new Color(1,.33f,.08f):new Color(.72f,.32f,1),5.5f,2.1f);
                var q=Ground(gate.spec.x+sign*3.35f,gate.spec.z+1.8f,-.08f);
                if(!Lava(q,.18f)&&!NearSpawn(q,1.1f))Place("lib_kay_rubble_half",gate.ruin,q,new Vector3(1.3f,.30f,.90f),Rand(0,360),Masonry);
            }
        }
        void Sanctuary(Transform backdrop){
            GateAccents("traps_sanctuary","traps_wing_l","traps_wing_r",false);RimRuins(backdrop,false);
            var colors=new[]{new Color(1,.37f,.085f),new Color(.28f,.73f,1),new Color(.94f,.73f,.20f),new Color(.86f,.49f,.18f),
                new Color(.35f,.85f,1),new Color(.68f,.27f,1),new Color(.55f,1,.75f),new Color(1,.90f,.50f)};
            for(int i=0;i<spec.traps.Length;i++){
                var trap=spec.traps[i];var st=Cover(trap.id);var pos=st.transform.position;var owner=Owner(pos.x,pos.z).surface.transform;
                var pad=Group("Obelisk runic floor circuit",owner,Ground(pos.x,pos.z,.105f));var mesh=MeshObject("Inlaid brass circuit",pad.transform,pad.transform.position,TrapPad(save),new[]{"Bronze","TempleRuneVoid"});
                mesh.transform.localScale=Vector3.one*1.16f;
                var view=st.gameObject.AddComponent<TrapObeliskView>();view.support=st;view.idleColor=colors[i%colors.Length];
                var seal=Group("Arming seal",st.transform,Ground(pos.x,pos.z,.14f)).AddComponent<LineRenderer>();seal.sharedMaterial=art.Material("FxUnlit");seal.useWorldSpace=true;seal.loop=true;
                seal.positionCount=64;seal.widthMultiplier=.065f;seal.shadowCastingMode=ShadowCastingMode.Off;
                float radius=trap.mode=="nova"?4.0f:1.85f;
                for(int j=0;j<64;j++){float a=j*Mathf.PI*2/64;seal.SetPosition(j,Ground(pos.x+Mathf.Cos(a)*radius,pos.z+Mathf.Sin(a)*radius,.155f));}
                seal.enabled=false;view.seal=seal;
                var aim=Group("Obelisk aim warning",st.transform,pos).AddComponent<LineRenderer>();aim.sharedMaterial=art.Material("FxUnlit");aim.useWorldSpace=true;aim.positionCount=2;aim.widthMultiplier=.034f;aim.shadowCastingMode=ShadowCastingMode.Off;aim.enabled=false;view.aim=aim;
                Light(st.visual,pos+Vector3.up*2.35f,view.idleColor,3.4f,.65f);
            }
            // A textured moon sits behind the sanctuary skyline. It is scenery,
            // with no collider, and the actual material retains subtle lunar relief.
            var moon=GameObject.CreatePrimitive(PrimitiveType.Sphere);moon.name="Textured moon above sanctuary";
            moon.transform.SetParent(backdrop,false);moon.transform.position=new Vector3(-34,36,-108);moon.transform.localScale=Vector3.one*12.8f;
            var mc=moon.GetComponent<Collider>();mc.enabled=false;UnityEngine.Object.DestroyImmediate(mc);
            var mr=moon.GetComponent<Renderer>();mr.sharedMaterial=art.Material("SanctuaryMoon");mr.shadowCastingMode=ShadowCastingMode.Off;
            // A distant fractured cloister, layered below an inaccessible ruin skyline.
            var mountain=Mountain(save,"sanctuary_mountain",false);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI*2/12+.27f;float r=Rand(48,62);var p=new Vector3(Mathf.Cos(a)*r,-11,Mathf.Sin(a)*r);
                var hill=MeshObject("Dark mountain behind the cloister",backdrop,p,mountain,new[]{"SanctuaryRecess","SanctuaryMasonry","SanctuaryRecess"},Rand(0,360),false);
                hill.transform.localScale=new Vector3(Rand(12,21),Rand(16,26),Rand(13,21));
                var q=p+Vector3.up*5;
                Place("lib_kay_wall_arched",backdrop,q,new Vector3(Rand(7,10),Rand(7,13),2.0f),90-a*Mathf.Rad2Deg,Masonry);
                Place("lib_kay_pillar_decorated",backdrop,q+new Vector3(4,0,1),new Vector3(1.9f,10.5f,1.8f),Rand(0,360),Masonry);
            }
        }
        public void Build(Transform backdrop){if(spec.id=="glacier")Glacier(backdrop);else if(spec.id=="volcano")Volcano(backdrop);else Sanctuary(backdrop);}
        // Shared native mesh helpers. They produce real geometry and UVs; no image planes.
        sealed class MeshBuilder{
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int>[] ids;
            public MeshBuilder(int mats){ids=new List<int>[mats];for(int i=0;i<mats;i++)ids[i]=new List<int>();}
            public void Tri(Vector3 a,Vector3 b,Vector3 c,int mat){if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-8f)return;int n=v.Count;
                foreach(var p in new[]{a,b,c}){v.Add(p);uv.Add(new Vector2(p.x*.7f+p.z*.4f,p.y*.65f+p.z*.31f));}ids[mat].AddRange(new[]{n,n+1,n+2});}
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat){Tri(a,b,c,mat);Tri(a,c,d,mat);}
            public void Band(float y0,float r0,float y1,float r1,int mat,int sides=12){
                for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;
                    Vector3 P(float angle,float y,float r)=>new Vector3(Mathf.Cos(angle)*r,y,Mathf.Sin(angle)*r);
                    Quad(P(a,y0,r0),P(a,y1,r1),P(b,y1,r1),P(b,y0,r0),mat);}
            }
            public Mesh Finish(string name){var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=ids.Length;for(int i=0;i<ids.Length;i++)m.SetTriangles(ids[i],i);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;}
        }
        static Mesh FrozenVault(Func<string,Mesh,Mesh> save,int side){
            var m=new MeshBuilder(3);int count=7;float start=side==0?.0f:Mathf.PI*.62f,end=side==0?Mathf.PI*.38f:Mathf.PI;
            Vector3 P(float r,float a,float z)=>new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
            for(int j=0;j<count;j++){float a=Mathf.Lerp(start,end,(j+.025f)/count),b=Mathf.Lerp(start,end,(j+.975f)/count);float outR=5.86f+.09f*Mathf.Sin(j*4.8f),inn=4.60f;float z=.6f;
                var ia=P(inn,a,-z);var ib=P(inn,b,-z);var oa=P(outR,a,-z);var ob=P(outR,b,-z);
                var ja=P(inn,a,z);var jb=P(inn,b,z);var pa=P(outR,a,z);var pb=P(outR,b,z);
                m.Quad(ia,ib,ob,oa,j%3==0?1:0);m.Quad(ja,pa,pb,jb,j%3==0?1:0);m.Quad(oa,ob,pb,pa,0);m.Quad(ib,ia,ja,jb,2);m.Quad(ia,oa,pa,ja,0);m.Quad(ib,jb,pb,ob,0);
                foreach(float sign in new[]{-1f,1f})m.Quad(P(4.72f,a,sign*.64f),P(4.98f,a,sign*.64f),P(4.98f,b,sign*.64f),P(4.72f,b,sign*.64f),2);
                if(j%2==1){var p=P(4.70f,(a+b)*.5f,-.48f);var tip=p-Vector3.up*(.42f+j*.105f);for(int k=0;k<5;k++){float x=k*Mathf.PI*2/5,z2=(k+1)*Mathf.PI*2/5;m.Tri(p+new Vector3(Mathf.Cos(x)*.14f,0,Mathf.Sin(x)*.13f),tip,p+new Vector3(Mathf.Cos(z2)*.14f,0,Mathf.Sin(z2)*.13f),2);}}
            }
            return save("glacier_broken_vault_"+side,m.Finish("Ice fractured voussoirs"));
        }
        static Mesh BrazierMesh(Func<string,Mesh,Mesh> save){
            var m=new MeshBuilder(3);m.Band(0,.52f,.12f,.57f,0);m.Band(.12f,.57f,.24f,.42f,0);m.Band(.24f,.42f,.69f,.26f,0);
            m.Band(.69f,.26f,.84f,.46f,1);m.Band(.84f,.46f,.99f,.66f,1);m.Band(.99f,.66f,1.08f,.68f,1);m.Band(1.08f,.68f,1.11f,.53f,1);m.Band(1.11f,.53f,.97f,.28f,1);
            for(int i=0;i<16;i++){float a=i*Mathf.PI*2/16,b=(i+1)*Mathf.PI*2/16;m.Tri(new Vector3(0,.99f,0),new Vector3(Mathf.Cos(b)*.29f,.99f,Mathf.Sin(b)*.29f),new Vector3(Mathf.Cos(a)*.29f,.99f,Mathf.Sin(a)*.29f),2);}
            return save("extreme_brazier",m.Finish("Carved ritual brazier"));
        }
        static Mesh TrapPad(Func<string,Mesh,Mesh> save){
            var m=new MeshBuilder(2);
            void Line(Vector2 a,Vector2 b,float w,int mat){var dir=(b-a).normalized;var n=new Vector2(-dir.y,dir.x)*w*.5f;Vector3 P(Vector2 p)=>new Vector3(p.x,0,p.y);m.Quad(P(a-n),P(a+n),P(b+n),P(b-n),mat);}
            for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48,b=(i+1)*Mathf.PI*2/48;Vector2 P(float r,float ang)=>new Vector2(Mathf.Cos(ang),Mathf.Sin(ang))*r;
                Line(P(1.38f,a),P(1.38f,b),.055f,0);Line(P(1.10f,a),P(1.10f,b),.030f,1);if(i%6==0)Line(P(1.1f,a),P(1.38f,a),.050f,0);}
            for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var t=new Vector2(-d.y,d.x);Line(d*1.42f,d*1.70f,.06f,0);Line(d*1.70f,d*1.46f+t*.14f,.038f,1);Line(d*1.70f,d*1.46f-t*.14f,.038f,1);}
            return save("sanctuary_obelisk_floor_circuit",m.Finish("Brass trap circuit"));
        }
        static Mesh Disk(Func<string,Mesh,Mesh> save,string key,float radius){
            var m=new MeshBuilder(1);for(int i=0;i<80;i++){float a=i*Mathf.PI*2/80,b=(i+1)*Mathf.PI*2/80;m.Tri(Vector3.zero,new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius),new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius),0);}return save(key,m.Finish(key));
        }
        static Mesh Mountain(Func<string,Mesh,Mesh> save,string key,bool volcano){
            var m=new MeshBuilder(3);const int n=40;float[] ys={0,.13f,.26f,.39f,.54f,.68f,.81f,.94f,1f};float[] radii={1,.90f,.77f,.65f,.54f,.39f,.27f,.17f,volcano?.14f:.045f};
            Vector3 P(int ring,int i){
                float a=(i%n)*Mathf.PI*2/n;float noise=1+.22f*Mathf.Sin(a*7+ring*.36f)+.13f*Mathf.Cos(a*11-ring*.31f)+.08f*Mathf.Sin(a*3);
                float y=ys[ring]+(ring==0?0:.055f*Mathf.Sin(a*6+ring*.65f)+.026f*Mathf.Cos(a*11));
                float shift=volcano?.02f:.13f;return new Vector3(Mathf.Cos(a)*radii[ring]*noise+ys[ring]*shift,y,Mathf.Sin(a)*radii[ring]*noise-ys[ring]*shift*.72f);
            }
            for(int ring=0;ring<ys.Length-1;ring++)for(int i=0;i<n;i++){
                var a=P(ring,i);var b=P(ring,i+1);var c=P(ring+1,i);var d=P(ring+1,i+1);
                int mat=volcano?((i+ring)%9==0?1:0):(ring>=3.7f+Mathf.Sin(i*.57f)*1.25f?1:(i%5==1?2:0));
                m.Quad(a,c,d,b,mat);
                if(volcano&&ring>0&&(i==4||i==16||i==25)){
                    float f=.12f+.09f*Mathf.Sin(ring*3.1f);
                    var pa=Vector3.Lerp(a,b,f)*1.008f;var pb=Vector3.Lerp(a,b,f+.16f)*1.008f;
                    var pc=Vector3.Lerp(c,d,f)*1.008f;var pd=Vector3.Lerp(c,d,f+.20f)*1.008f;m.Quad(pa,pc,pd,pb,2);
                }
            }
            for(int i=0;i<n;i++){
                var a=P(ys.Length-1,i);var b=P(ys.Length-1,i+1);
                if(volcano){var c=new Vector3(a.x*.62f,.92f,a.z*.62f);var d=new Vector3(b.x*.62f,.92f,b.z*.62f);m.Quad(a,c,d,b,0);m.Tri(new Vector3(0,.92f,0),d,c,2);}
                else m.Tri(new Vector3(.13f,1.035f,-.094f),b,a,1);
            }
            return save(key,m.Finish(key));
        }
    }
}
