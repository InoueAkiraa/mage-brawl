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
        string Rock=>spec.id=="glacier"?"GlacierStratifiedIce":spec.id=="volcano"?"VolcanicRock":"SanctuaryRecess";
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
                    for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name.StartsWith("Library")||mats[i].name.StartsWith("Extreme")||mats[i].name.StartsWith("Stone")||mats[i].name=="Sandstone"||mats[i].name=="Slate"||mats[i].name=="Ice"||mats[i].name=="IceLight"||mats[i].name=="VolcanicCliffScan"))mats[i]=art.Material(replacement);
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
                bool bridge=f.shape=="box"&&Mathf.Min(f.w,f.d)<4;int n=bridge?4:f.shape=="cyl"?10:7;
                for(int j=0;j<n;j++){
                    float a=(j+.18f)*Mathf.PI*2/n;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var rim=f.shape=="cyl"?dir*(f.r-.32f):new Vector3(dir.x*f.w*.46f,0,dir.z*f.d*.46f);
                    var p=root.TransformPoint(rim);p.y=Height(p.x,p.z);
                    var tile=Owner(p.x,p.z,sectors);float depth=bridge?2.2f:Rand(4.7f,8.0f);
                    var cliff=p+Vector3.down*depth;float width=bridge?2.2f:Rand(3.6f,5.9f);
                    var normal=root.TransformDirection(dir);
                    float yaw=Quaternion.LookRotation(-normal).eulerAngles.y;
                    Place("glacier_ice_cliff_"+(1+j%2),tile.surface.transform,cliff,
                        new Vector3(width,depth-.14f,bridge?.90f:2.28f),yaw);
                    // Hanging curtain follows the real rim and its sector.
                    // No surface above the floor / no collision over a gap.
                    if(!bridge||j%2==0){
                        float h=bridge?Rand(.85f,1.50f):Rand(1.4f,2.85f);
                        var ice=p+normal*.16f-Vector3.up*(h+.27f);
                        Place("glacier_icicle_curtain_"+(1+j%2),tile.surface.transform,ice,
                            new Vector3(bridge?1.55f:Rand(2.5f,3.9f),h,bridge?.42f:.74f),yaw);
                    }
                }
            }
            foreach(var st in arena.structures){
                var p=st.transform.position;var tile=Owner(p.x,p.z);
                // A structure and its sculpted foundation follow the real floe.
                st.transform.SetParent(tile.surface.transform,true);
                if(!tile.Contains(p.x,p.z))Place("glacier_ice_cliff_1",tile.surface.transform,p-Vector3.up*2.15f,new Vector3(st.spec.r*2+1.0f,2.1f,st.spec.r*2+.8f),Rand(0,360));
                if(st.spec.kind=="icepillar"||st.spec.kind=="glacier_buttress"){
                    var baseRoot=st.ruin?st.ruin:st.visual;
                    float width=st.spec.shape=="cyl"?st.spec.r:st.spec.w*.50f;
                    for(int k=0;k<3;k++){
                        float a=k*Mathf.PI*2/3;var q=p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*width*.91f;
                        Place("lib_extreme_moon_rock_01",baseRoot,q-Vector3.up*.10f,new Vector3(1.12f,.43f,1.01f),Rand(0,360),"GlacierSnow");
                    }
                }
            }
            // The two vault arms remain attached to the top damage stage of
            // their existing physical piers. Their shape is frozen masonry,
            // ice bands, compacted snow and separate hanging icicles.
            var left=Cover("s10");var right=Cover("s11");
            var center=(left.transform.position+right.transform.position)*.5f;center.y=(left.transform.position.y+right.transform.position.y)*.5f+4.8f;
            string[] vaultMats={Masonry,Trim,"GlacierStratifiedIce","GlacierSnow","GlacierFrostEdge","TempleRuneIce"};
            MeshObject("Frozen fragmented vault • north",left.top,center,FrozenVault(save,0),vaultMats,-90);
            MeshObject("Frozen fragmented vault • south",right.top,center,FrozenVault(save,1),vaultMats,-90);
            var gate=Cover("glacier_sanctuary");
            for(int sign=-1;sign<=1;sign+=2){
                var p=gate.transform.position+new Vector3(1.45f,0,sign*3.25f);p.y=Height(p.x,p.z);
                if(Owner(p.x,p.z).Distance(p.x,p.z)<.2f)Brazier(Owner(p.x,p.z).surface.transform,p,.72f,true);
            }
            // Bright blue ice walls below the floes, not new collision.
            MeshObject("Deep frozen gorge",backdrop,new Vector3(0,spec.theme.belowY-5.2f,0),Disk(save,"glacier_gorge",145),new[]{"GlacierGorge"},0,false);
            MeshObject("Fractured basin below the gorge",backdrop,new Vector3(0,spec.theme.belowY-3.1f,0),GlacialBasin(save),new[]{"GlacierDeepIce"},0,false);
            // Five detailed foreground mountain walls, five broader distant
            // snow-capped ranges. Intentional separate contours and valleys
            // replace the regular sawtooth ring without adding assets or
            // triangles. Each tapered DEM cut sinks into the low gorge.
            // The west/northwest valley (~2.92rad) remains clear in front of
            // the distant range for the rising titan live event.
            var ridgeAngles=new[]{.05f,.70f,1.45f,1.94f,2.28f,2.95f,3.68f,4.40f,5.08f,5.75f};
            var ridgeRadius=new[]{72f,115f,73f,129f,82f,135f,80f,119f,70f,132f};
            var ridgeWidth=new[]{87f,130f,77f,146f,90f,149f,78f,132f,88f,144f};
            var ridgeHeight=new[]{56f,96f,72f,108f,48f,106f,46f,91f,63f,105f};
            var ridgeDepth=new[]{42f,66f,46f,70f,49f,77f,42f,71f,47f,75f};
            for(int i=0;i<10;i++){
                bool near=i%2==0;
                // Preserve seven random draws per placement, hence the
                // exact procedural positions of the independent serac/ice
                // dressing later in this method.
                float a=ridgeAngles[i]+Rand(-.026f,.026f),r=ridgeRadius[i]+Rand(-2f,2f);
                var p=new Vector3(Mathf.Cos(a)*r,(near?-28f:-31f)+Rand(-2,2),Mathf.Sin(a)*r);
                float width=ridgeWidth[i]+Rand(-3f,3f);
                Place((near?"glacier_massif_":"glacier_massif_low_")+(1+i%3),backdrop,p,
                    new Vector3(width,ridgeHeight[i]+Rand(-3f,3f),ridgeDepth[i]+Rand(-2f,2f)),90-a*Mathf.Rad2Deg+Rand(-5,5));
            }
            // Irregular blue glacial headwalls below and behind the outer
            // floes, with tall serrated silhouettes and real snow mantles.
            // Their minimum radius remains outside ALL canonical floor bounds.
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI*2/12+.15f+Rand(-.055f,.055f),r=Rand(38.5f,44);
                var p=new Vector3(Mathf.Cos(a)*r,-16.8f+Rand(-1.0f,.8f),Mathf.Sin(a)*r);
                float h=i%3==0?Rand(23,28):Rand(18,24);
                Place("glacier_serac_"+(1+i%3),backdrop,p,new Vector3(Rand(17,23),h,Rand(8.0f,11.5f)),90-a*Mathf.Rad2Deg+Rand(-8,8));
            }
            // Soft moving vapor far below the real floor. It never provides
            // a walkable surface and does not hide the immediate rim.
            MeshObject("Low crevasse powder mist",backdrop,new Vector3(0,-10.8f,0),
                Disk(save,"glacier_low_mist",48),new[]{"GlacierGorgeMist"},0,false);
        }
        void RimRuins(Transform backdrop,bool volcanic){
            Mesh arch=CitadelArch.Crown(save);
            float radius=spec.radius;
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI*2/12+.10f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var t=new Vector3(-d.z,0,d.x);
                var edge=Ground(d.x*(radius-1.1f),d.z*(radius-1.1f));var owner=Owner(edge.x,edge.z).surface.transform;
                var center=Ground(d.x*(radius+.65f),d.z*(radius+.65f));center.y-=volcanic?1.60f:.55f;
                // Actual geological backing below the non-walkable perimeter ruins.
                Place(volcanic?"volcano_basalt_cliff_"+(i%2+1):"lib_extreme_namaqualand_cliff_01",owner,center-Vector3.up*6,new Vector3(7.1f,6.2f,4.4f),(volcanic?270:90)-a*Mathf.Rad2Deg,volcanic?null:Rock);
                if(!volcanic)Place("lib_kay_floor_foundation_front",owner,center-Vector3.up*.75f,new Vector3(7.2f,.85f,3.2f),90-a*Mathf.Rad2Deg,Masonry);
                if(i%3==0){
                    var p=Place("lib_kay_wall_broken",owner,center,new Vector3(7.0f,Rand(4.5f,6.9f),1.3f),90-a*Mathf.Rad2Deg,Masonry);
                    Place("lib_kay_wall_cracked",owner,center+t*2.2f+Vector3.up*.18f,new Vector3(2.6f,3.4f,1.15f),90-a*Mathf.Rad2Deg,Masonry);
                }else{
                    float height=Rand(4.9f,6.6f),span=Rand(.86f,1.08f);
                    for(int side=-1;side<=1;side+=2){
                        var p=center+t*(side*2.77f*span);
                        Place("lib_kay_pillar_decorated",owner,p,new Vector3(1.35f,height,1.32f),90-a*Mathf.Rad2Deg,Masonry);
                        if(!volcanic&&i%4==1)Place("lib_kay_banner_thin_blue",owner,p+Vector3.up*height*.49f-d*.72f,new Vector3(.83f,2.45f,.17f),90-a*Mathf.Rad2Deg);
                    }
                    var vault=MeshObject("Ancient outer vault",owner,center+Vector3.up*height,arch,new[]{Masonry,Trim,volcanic?"VolcanicBronze":"SanctuaryBronze",volcanic?"VolcanicMortar":"SanctuaryRecess"},90-a*Mathf.Rad2Deg,false);
                    vault.transform.localScale=new Vector3(span,span,1.14f);
                }
                if(i%3==1){var p=Ground(d.x*(radius-2.2f),d.z*(radius-2.2f));if(!NearSpawn(p,2.4f)&&!NearCover(p,.7f))Brazier(owner,p,.72f);}
            }
        }
        void VolcanicArch(StructureView a,StructureView b,Transform backdrop){
            var p=a.transform.position;var q=b.transform.position;var direction=q-p;direction.y=0;float span=direction.magnitude;
            var center=(p+q)*.5f;center.y=Mathf.Min(p.y+a.spec.h,q.y+b.spec.h)-.12f;
            float angle=-Mathf.Atan2(direction.z,direction.x)*Mathf.Rad2Deg;
            var holder=Group("Temple colonnade • "+a.spec.id,backdrop,center,angle);
            var crown=MeshObject("Open bronze-capped volcanic vault",holder.transform,center,CitadelArch.Crown(save),new[]{"VolcanicMasonry","VolcanicTrim","VolcanicBronze","VolcanicMortar"},angle);
            crown.transform.localScale=new Vector3(span/5.54f,span/6.5f,1.35f);
            var link=holder.AddComponent<LinkedArch>();link.first=a;link.second=b;link.crown=crown;
        }
        void Volcano(Transform backdrop){
            // Nine inscribed hazard meshes in stage geometry. Stone is clipped
            // away exactly instead of visually concealing the dangerous edge.
            foreach(var h in spec.hazards){
                var p=Ground(h.x,h.z);var owner=Owner(h.x,h.z).surface.transform;
                Light(owner,p+Vector3.up*.62f,new Color(1,.35f,.095f),h.r*2.65f,3.25f);
                // Quiet ash-grey shoulders and cooled clinker; the lava rim itself
                // belongs to the same mesh as the physical terrain sector.
                for(int i=0;i<7;i++){
                    float a=i*Mathf.PI*2/7+Rand(-.18f,.18f);var q=Ground(h.x+Mathf.Cos(a)*(h.r+Rand(.22f,.55f)),h.z+Mathf.Sin(a)*(h.r+Rand(.22f,.55f)),-.095f);
                    if(!NearSpawn(q,1.5f)&&!NearCover(q,.24f)&&!Lava(q,.13f))Place("lib_extreme_moon_rock_01",Owner(q.x,q.z).surface.transform,q,new Vector3(Rand(.34f,.65f),Rand(.12f,.21f),Rand(.28f,.52f)),Rand(0,360),"VolcanicAsh");
                }
            }
            // Small vents belong to the actual clipped molten part of each
            // destructible sector. Do not emit a large disc from the pool centre
            // into a neighboring sector that may already have collapsed.
            foreach(var tile in arena.terrain){
                var mesh=tile.stages[0];var tri=mesh.GetTriangles(7);
                if(tri.Length<3)continue;
                var v=mesh.vertices;float area=0;Vector3 best=Vector3.zero;
                for(int i=0;i<tri.Length;i+=3){
                    var a=v[tri[i]];var b=v[tri[i+1]];var c=v[tri[i+2]];
                    float candidate=Vector3.Cross(b-a,c-a).magnitude*.5f;
                    if(candidate>area){area=candidate;best=(a+b+c)/3;}
                }
                if(area>.13f)MagmaVent(tile.surface.transform,tile.surface.transform.TransformPoint(best)+Vector3.up*.065f,Mathf.Min(.17f,Mathf.Sqrt(area)*.09f));
            }
            // Real playable cover follows its physical land; both vaults require
            // two intact piers, no raycast/physics surface in the doorway itself.
            foreach(var st in arena.structures){
                var p=st.transform.position;var tile=Owner(p.x,p.z);
                st.transform.SetParent(tile.surface.transform,true);
            }
            VolcanicArch(Cover("volcano_arch_l"),Cover("volcano_wing_l"),backdrop);
            VolcanicArch(Cover("volcano_wing_r"),Cover("volcano_arch_r"),backdrop);
            GateAccents("volcano_sanctuary","volcano_wing_l","volcano_wing_r",true);
            foreach(var id in new[]{"volcano_arch_l","volcano_arch_r"}){
                var st=Cover(id);var p=st.transform.position;
                var q=Ground(p.x,p.z+1.7f);
                if(!Lava(q,.22f)&&!NearSpawn(q,1.4f)&&!NearCover(q,.23f))Brazier(st.ruin,q,1.05f);
            }
            RimRuins(backdrop,true);
            // Twenty sculpted basalt sectors. Short mineral columns, ember
            // rifts and layers are visible UNDER the physical walking lip.
            for(int i=0;i<20;i++){
                float a=(i+.18f)*Mathf.PI*2/20;var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=Ground(direction.x*22.5f,direction.z*22.5f);
                var tile=Owner(p.x,p.z);float depth=Rand(7.6f,10.5f);
                Place("volcano_basalt_cliff_"+(i%2+1),tile.surface.transform,p+direction*1.15f+Vector3.down*depth,
                    new Vector3(Rand(6.2f,7.3f),depth-.14f,3.8f),270-a*Mathf.Rad2Deg);
            }
            // Source cliff cuts are relief on the closed strata, not walkable
            // open photogrammetry shells. Tops remain below the playable lip.
            for(int i=0;i<18;i++){
                float a=(i+.36f)*Mathf.PI*2/18;var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=Ground(direction.x*22.4f,direction.z*22.4f);
                var owner=Owner(p.x,p.z).surface.transform;float depth=Rand(6.7f,9.3f);
                Place("lib_volcanic_cliff_cut_"+(i%3+1),owner,p+direction*2.85f-Vector3.up*depth,
                    new Vector3(Rand(7.4f,9.6f),depth-.85f,3.6f),270-a*Mathf.Rad2Deg,null,true);
            }
            MeshObject("Caldera drainage • cooled basalt massif with living channels",backdrop,new Vector3(0,spec.theme.belowY,0),
                MoltenBasin(save),new[]{"MoltenCaldera"},0,false);
            // Broken lava domes join the bed to the large outlying mountains.
            // These are scenery well outside the ring, never additional covers.
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI*2/16+.22f;float r=Rand(38,54);var p=new Vector3(Mathf.Cos(a)*r,spec.theme.belowY+.35f,Mathf.Sin(a)*r);
                Place("lib_extreme_rock_09",backdrop,p,new Vector3(Rand(8.5f,14f),Rand(3.4f,8.2f),Rand(7.1f,13f)),Rand(0,360),"VolcanicRock");
            }
            // Eroded multi-ridge silhouettes with atmospheric separation;
            // scenic geometry has no collision or authority.
            for(int i=0;i<10;i++){
                float a=(i+.18f)*Mathf.PI*2/10+Rand(-.12f,.12f);float r=i%2==0?Rand(55,67):Rand(79,95);
                var p=new Vector3(Mathf.Cos(a)*r,-14f,Mathf.Sin(a)*r);
                Place("volcano_massif_"+(i%2+1),backdrop,p,new Vector3(Rand(33,46),Rand(24,38),Rand(33,49)),Rand(0,360));
            }
            // Secondary peaks behind the active caldera make a layered
            // mountain ridge rather than isolated conical hills.
            Place("volcano_massif_1",backdrop,new Vector3(-50,-12,-81),new Vector3(53,48,47),24);
            Place("volcano_massif_2",backdrop,new Vector3(39,-14,-88),new Vector3(59,56,48),-33);
            var summit=BiomeLook.VolcanoCrater-Vector3.up*51.6f;
            Place("volcano_active_caldera",backdrop,summit,new Vector3(69,55,61),140);
            var crater=BiomeLook.VolcanoCrater;
            Flame(backdrop,crater+Vector3.up*.55f,6.4f);
            Light(backdrop,crater+Vector3.up*1.8f,new Color(1,.28f,.07f),17,3.1f);
            Plume(backdrop,crater+Vector3.up*1.35f);
            EruptiveGlow(backdrop,crater+Vector3.up*1.8f);
            // Wider lava falls below the actual combat floor. Each is attached
            // to a real sector, never a surface extending the walkable edge.
            var cascade=MoltenCascade(save);
            for(int i=0;i<6;i++){
                float a=(i+.51f)*Mathf.PI*2/6;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var anchor=Ground(d.x*22.3f,d.z*22.3f);
                var owner=Owner(anchor.x,anchor.z).surface.transform;
                var stream=MeshObject("Incandescent cascade • sector-owned",owner,
                    new Vector3(d.x*26.85f,anchor.y-1.05f,d.z*26.85f),cascade,new[]{"MoltenFissure"},90-a*Mathf.Rad2Deg,false);
                stream.transform.localScale=new Vector3(Rand(.80f,1.38f),Rand(8.9f,10.2f),1);
                Light(owner,new Vector3(d.x*28.0f,anchor.y-3.7f,d.z*28.0f),
                    new Color(1,.31f,.075f),8.4f,3.15f);
            }
        }
        static Mesh MoltenCascade(Func<string,Mesh,Mesh> save){
            var m=new MeshBuilder(1);
            const int rows=24,columns=6;
            Vector3 P(int y,int x){
                float t=y/(float)rows,u=x/(float)columns*2-1;
                float center=.13f*Mathf.Sin(t*7.4f)+.08f*Mathf.Sin(t*14f);
                float width=(.48f+.15f*Mathf.Sin(t*12.3f)+.04f*Mathf.Cos(t*29))*(1-.25f*t);
                float z=.16f+.37f*t+.09f*Mathf.Cos(u*3.4f+t*17)+.05f*Mathf.Sin(t*32+u*6);
                return new Vector3(center+u*width,-t,z);
            }
            for(int j=0;j<rows;j++)for(int k=0;k<columns;k++)
                m.Quad(P(j,k),P(j+1,k),P(j+1,k+1),P(j,k+1),0);
            return save("volcano_molten_cascade",m.Finish("Folded cooling lava sheet"));
        }
        void EruptiveGlow(Transform parent,Vector3 pos){
            var g=Group("Hot eruptive ash below the plume",parent,pos);
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.prewarm=true;main.playOnAwake=true;main.maxParticles=44;
            main.simulationSpace=ParticleSystemSimulationSpace.Local;
            main.startLifetime=new ParticleSystem.MinMaxCurve(2.1f,4.2f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(1.8f,4.2f);
            main.startSize=new ParticleSystem.MinMaxCurve(4.0f,8.1f);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(.92f,.21f,.037f,.57f),new Color(1,.52f,.11f,.80f));
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=36;shape.radius=3.7f;shape.rotation=new Vector3(-90,0,0);
            var em=p.emission;em.rateOverTime=11;
            var noise=p.noise;noise.enabled=true;noise.frequency=.38f;noise.strength=1.8f;
            var col=p.colorOverLifetime;col.enabled=true;var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.85f,.47f),0),new GradientColorKey(new Color(.54f,.16f,.09f),1)},
                new[]{new GradientAlphaKey(.68f,0),new GradientAlphaKey(.52f,.36f),new GradientAlphaKey(0,1)});
            col.color=new ParticleSystem.MinMaxGradient(gradient);
            var ren=p.GetComponent<ParticleSystemRenderer>();ren.sharedMaterial=art.Material("VolcanicEmberCloud");ren.shadowCastingMode=ShadowCastingMode.Off;
        }
        void MagmaVent(Transform owner,Vector3 pos,float radius){
            var g=Group("Magma vent • sector-owned cinders",owner,pos);
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.prewarm=true;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=9;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.42f,.91f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.38f,1.12f);
            main.startSize=new ParticleSystem.MinMaxCurve(.045f,.105f);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(1,.25f,.035f,.9f),new Color(1,.72f,.21f,.95f));
            main.gravityModifier=.22f;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=8;shape.radius=radius;
            shape.rotation=new Vector3(-90,0,0);
            var em=p.emission;em.rateOverTime=4;
            var fade=p.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.5f,.12f,.01f),1)},
                new[]{new GradientAlphaKey(.9f,0),new GradientAlphaKey(.8f,.38f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(grad);
            var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=art.Material("FxParticle");renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        static float Drainage(float r,float a)=>1-Mathf.SmoothStep(0,1,(Mathf.Abs(Mathf.Sin(a*3+r*.056f+.58f*Mathf.Sin(a*2+r*.09f)))-.09f)/.26f);
        static Mesh MoltenBasin(Func<string,Mesh,Mesh> save){
            const int sides=160,rings=40;const float radius=98;
            var vertices=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{Vector2.zero};var indices=new List<int>();
            for(int j=1;j<=rings;j++)for(int k=0;k<sides;k++){
                float a=k*Mathf.PI*2/sides,r=radius*j/rings;float x=Mathf.Cos(a)*r,z=Mathf.Sin(a)*r;
                float valley=Drainage(r,a);
                float rough=1.62f*Mathf.PerlinNoise(x*.10f+9,z*.10f+58)+.47f*Mathf.PerlinNoise(x*.26f+39,z*.26f+11);
                float elevation=(1-valley)*(.72f+rough)*Mathf.SmoothStep(0,1,(r-21)/12f);
                vertices.Add(new Vector3(x,elevation,z));uv.Add(new Vector2(x*.12f,z*.12f));
            }
            int Id(int ring,int k)=>1+(ring-1)*sides+k%sides;
            for(int k=0;k<sides;k++){
                indices.AddRange(new[]{0,Id(1,k+1),Id(1,k)});
                for(int j=1;j<rings;j++){
                    int a=Id(j,k),b=Id(j,k+1),c=Id(j+1,k+1),d=Id(j+1,k);indices.AddRange(new[]{a,b,c,a,c,d});
                }
            }
            var mesh=new Mesh{name="Basalt drainage with incised thermal channels"};
            mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return save("volcano_basin",mesh);
        }
        void Plume(Transform parent,Vector3 pos){
            var g=Group("Eruption ash plume",parent,pos);var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.prewarm=true;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=96;
            main.startLifetime=new ParticleSystem.MinMaxCurve(6.5f,10.5f);main.startSpeed=new ParticleSystem.MinMaxCurve(2.3f,4.8f);
            main.startSize=new ParticleSystem.MinMaxCurve(10.0f,16.0f);main.startColor=new ParticleSystem.MinMaxGradient(new Color(.15f,.13f,.20f,.93f),new Color(.37f,.24f,.25f,.87f));
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=28;shape.radius=3.6f;shape.rotation=new Vector3(-90,0,0);
            var em=p.emission;em.rateOverTime=14;
            var wind=p.velocityOverLifetime;wind.enabled=true;wind.space=ParticleSystemSimulationSpace.World;
            wind.x=new ParticleSystem.MinMaxCurve(-1.70f,-.45f);wind.y=new ParticleSystem.MinMaxCurve(.40f,1.65f);wind.z=new ParticleSystem.MinMaxCurve(-.15f,.40f);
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
                if(!Lava(b,.25f)&&!NearSpawn(b,1.2f))Brazier(volcanic&&side.ruin?side.ruin:owner,b,volcanic?1.15f:.90f);
                var post=side.visual;
                if(!volcanic)Place("lib_kay_banner_patternA_blue",side.middle?side.middle:post,p+new Vector3(0,side.spec.h*.44f,1.04f),new Vector3(.82f,2.0f,.15f),0);
            }
            for(int sign=-1;sign<=1;sign+=2){
                var p=gate.transform.position+new Vector3(sign*3.02f,2.05f,1.47f);
                Light(gate.middle,p,volcanic?new Color(1,.43f,.12f):new Color(.72f,.32f,1),6.8f,3.4f);
                var q=Ground(gate.spec.x+sign*3.35f,gate.spec.z+1.8f,-.08f);
                if(!Lava(q,.18f)&&!NearSpawn(q,1.1f))Place("lib_kay_rubble_half",gate.ruin,q,new Vector3(1.3f,.30f,.90f),Rand(0,360),Masonry);
            }
        }
        void SanctuaryArch(StructureView a,StructureView b,Transform backdrop){
            var p=a.transform.position;var q=b.transform.position;var d=q-p;d.y=0;
            float span=d.magnitude,yaw=-Mathf.Atan2(d.z,d.x)*Mathf.Rad2Deg;
            var center=(p+q)*.5f;center.y=Mathf.Min(p.y+a.spec.h,q.y+b.spec.h)-.07f;
            var group=Group("Gothic cloister link • "+a.spec.id,backdrop,center,yaw);
            var crown=Place("sanctuary_gothic_vault",group.transform,center,new Vector3(span+.94f,span*.56f,1.58f),yaw,shadows:true);
            var link=group.AddComponent<LinkedArch>();link.first=a;link.second=b;link.crown=crown;
        }
        void SanctuaryMist(Transform owner,Vector3 pos,float length){
            var g=Group("Low drifting sanctuary mist",owner,pos);
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.prewarm=true;main.playOnAwake=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=28;
            main.startLifetime=new ParticleSystem.MinMaxCurve(4.8f,7.5f);main.startSpeed=0;
            main.startSize=new ParticleSystem.MinMaxCurve(2.0f,3.1f);
            main.startColor=new ParticleSystem.MinMaxGradient(new Color(.46f,.38f,.62f,.28f),new Color(.63f,.50f,.71f,.20f));
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(length,.38f,1.8f);
            var vel=p.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.Local;vel.x=new ParticleSystem.MinMaxCurve(.22f,.56f);vel.y=new ParticleSystem.MinMaxCurve(.02f,.09f);vel.z=new ParticleSystem.MinMaxCurve(-.08f,.14f);
            var em=p.emission;em.rateOverTime=4;var col=p.colorOverLifetime;col.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.82f,.22f),new GradientAlphaKey(.65f,.68f),new GradientAlphaKey(0,1)});
            col.color=new ParticleSystem.MinMaxGradient(gradient);
            var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=art.Material("SanctuaryMist");r.shadowCastingMode=ShadowCastingMode.Off;
        }
        void SanctuaryWarnings(StructureView st,TrapSpec trap,Color color){
            var pos=st.transform.position;
            var view=st.gameObject.AddComponent<TrapObeliskView>();view.support=st;view.idleColor=color;view.isNova=trap.mode=="nova";
            LineRenderer Line(string name,bool loop,int count,float width){
                var l=Group(name,st.transform,pos).AddComponent<LineRenderer>();l.sharedMaterial=art.Material("FxUnlit");
                l.useWorldSpace=true;l.loop=loop;l.positionCount=count;l.widthMultiplier=width;l.shadowCastingMode=ShadowCastingMode.Off;l.enabled=false;return l;
            }
            var seal=Line("Arming seal • true nova radius or charging base",true,64,.065f);
            float radius=view.isNova?4.0f:1.85f;
            for(int j=0;j<64;j++){float a=j*Mathf.PI*2/64;seal.SetPosition(j,Ground(pos.x+Mathf.Cos(a)*radius,pos.z+Mathf.Sin(a)*radius,.155f));}
            view.seal=seal;view.chargeArc=Line("Advancing charge arc",false,2,.11f);
            view.aim=Line("Obelisk aim warning",false,2,.04f);
            view.targetReticle=Line("Target marker (not blast radius)",true,32,.065f);
            var light=Group("Elemental obelisk glow",st.visual,pos+Vector3.up*1.94f).AddComponent<Light>();
            light.type=LightType.Point;light.color=color;light.range=4.6f;light.intensity=.46f;light.shadows=LightShadows.None;view.glyphLight=light;
            var particles=Group("Gathering elemental charge",st.transform,pos+Vector3.up*1.38f).AddComponent<ParticleSystem>();
            particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=particles.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.maxParticles=32;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.28f,.62f);main.startSpeed=new ParticleSystem.MinMaxCurve(.12f,.45f);main.startSize=new ParticleSystem.MinMaxCurve(.065f,.145f);main.startColor=color;
            var shape=particles.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.70f;shape.radiusThickness=.20f;
            var noise=particles.noise;noise.enabled=true;noise.strength=.31f;noise.frequency=.52f;
            var em=particles.emission;em.rateOverTime=12;var fade=particles.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.23f),new GradientAlphaKey(.7f,.62f),new GradientAlphaKey(0,1)});fade.color=new ParticleSystem.MinMaxGradient(grad);
            var pr=particles.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=art.Material("FxParticle");pr.shadowCastingMode=ShadowCastingMode.Off;
            view.chargeParticles=particles;
        }
        void Sanctuary(Transform backdrop){
            // Every playable structure follows its actual foundation sector.
            foreach(var st in arena.structures){
                var p=st.transform.position;var tile=Owner(p.x,p.z);st.transform.SetParent(tile.surface.transform,true);
                if(st.spec.kind=="sanctuary_brazier"){
                    // The functional cover itself owns the flame/lighting. The
                    // heat is decorative, never a new damage source.
                    var top=st.top?st.top:st.visual;var q=p+Vector3.up*(st.spec.h-.12f);
                    Flame(top,q,1.00f);Light(top,q+Vector3.up*.34f,new Color(1,.49f,.15f),7.6f,4.0f);
                }
            }
            // Small exposed brick fragments sit against physical foundations,
            // not in the middle of a movement lane. Structure ruin and terrain
            // both own them, so the masonry goes away with its platform.
            foreach(var st in arena.structures.Where(x=>!x.spec.@fixed&&x.spec.kind!="sanctuary_portal"&&x.spec.kind!="sanctuary_brazier")){
                var p=st.transform.position;
                for(int i=0;i<2;i++){
                    float angle=(i*2.7f+st.spec.x*.31f+st.spec.z*.19f);
                    var d=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    float reach=st.spec.shape=="cyl"?st.spec.r:Mathf.Sqrt(st.spec.w*st.spec.w+st.spec.d*st.spec.d)*.5f;
                    var q=Ground(p.x+d.x*(reach+.15f),p.z+d.z*(reach+.15f),-.065f);
                    if(NearSpawn(q,1.8f)||Owner(q.x,q.z).Distance(q.x,q.z)>.05f||NearCover(q,.035f))continue;
                    var owner=Owner(q.x,q.z).surface.transform;
                    Place(i==0?"lib_kay_floor_tile_small_broken_A":"lib_kay_rubble_half",owner,q,
                        new Vector3(Rand(.36f,.61f),Rand(.075f,.12f),Rand(.28f,.48f)),Rand(0,360),"SanctuaryMasonry");
                }
            }
            SanctuaryArch(Cover("traps_outer_l"),Cover("traps_wing_l"),backdrop);
            SanctuaryArch(Cover("traps_wing_r"),Cover("traps_outer_r"),backdrop);
            var gate=Cover("traps_sanctuary");
            for(int sign=-1;sign<=1;sign+=2){
                var p=gate.transform.position+new Vector3(sign*3.70f,1.80f,1.31f);
                var bowl=MeshObject("Ritual wall brazier",gate.middle,p+Vector3.down*.35f,BrazierMesh(save),
                    new[]{"SanctuaryMasonry","SanctuaryBronze","SanctuaryEmber"});
                bowl.transform.localScale*=.48f; // keep parent FBX unit compensation
                Light(gate.middle,p+Vector3.up*.42f,new Color(1,.50f,.17f),7.2f,3.8f);
                Flame(gate.middle,p+Vector3.up*.25f,.79f);
                var q=Ground(gate.spec.x+sign*5.82f,gate.spec.z+2.20f,-.06f);
                Place("lib_kay_rubble_half",gate.ruin,q,new Vector3(1.50f,.32f,1.1f),Rand(0,360),Masonry);
            }
            foreach(var id in new[]{"traps_wing_l","traps_wing_r","traps_outer_l","traps_outer_r"}){
                var pier=Cover(id);var p=pier.transform.position+new Vector3(0,2.45f,pier.spec.r*.85f);
                var bowl=MeshObject("Pier wall lantern",pier.middle,p-Vector3.up*.46f,BrazierMesh(save),
                    new[]{"SanctuaryMasonry","SanctuaryBronze","SanctuaryEmber"});
                bowl.transform.localScale*=.37f; // keep parent FBX unit compensation
                Flame(pier.middle,p+.12f*Vector3.up,.60f);Light(pier.middle,p+Vector3.up*.36f,new Color(1,.52f,.19f),5.7f,2.7f);
            }
            for(int sign=-1;sign<=1;sign+=2){
                var mist=Ground(sign*8.25f,-20.1f,.15f);
                SanctuaryMist(Owner(mist.x,mist.z).surface.transform,mist,3.7f);
            }
            var colors=new[]{new Color(1,.37f,.085f),new Color(.28f,.73f,1),new Color(.94f,.73f,.20f),new Color(.86f,.49f,.18f),
                new Color(.35f,.85f,1),new Color(.68f,.27f,1),new Color(.55f,1,.75f),new Color(1,.90f,.50f)};
            for(int i=0;i<spec.traps.Length;i++)SanctuaryWarnings(Cover(spec.traps[i].id),spec.traps[i],colors[i%colors.Length]);
            // Layered ruin walls outside the actual collision boundary. Their
            // footings descend into slate, and the nearest physical sector owns
            // each decoration rather than providing an invisible walkable ledge.
            for(int i=0;i<16;i++){
                float a=(i+.20f)*Mathf.PI*2/16;var rad=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var tangent=new Vector3(-rad.z,0,rad.x);
                var basePt=Ground(rad.x*26.5f,rad.z*26.5f);var owner=Owner(basePt.x,basePt.z).surface.transform;
                float depth=Rand(7.9f,10.3f);var p=basePt+rad*.8f-Vector3.up*depth;
                Place("sanctuary_escarpment_"+(i%2+1),owner,p,new Vector3(Rand(7.2f,9.2f),depth-.10f,4.1f),270-a*Mathf.Rad2Deg);
                var edge=Ground(rad.x*30.1f,rad.z*30.1f,-2.35f);
                // The outer masonry now rests on a connected thick buttress,
                // not a plate floating below an isolated tower. This volume
                // is entirely below/outside the original ring-out boundary.
                float supportDepth=depth-.75f;
                Place("sanctuary_escarpment_"+(1+i%2),owner,edge+rad*.06f-Vector3.up*supportDepth,
                    new Vector3(9.6f,supportDepth-.08f,7.25f),270-a*Mathf.Rad2Deg,null,true);
                if(i%4!=1){
                    // Reuse the already audited open CC0 cliff cuts on the
                    // visible outer face of that SOLID scenic footing.
                    Place("lib_volcanic_cliff_cut_"+(i%3+1),owner,edge+rad*2.0f-Vector3.up*supportDepth,
                        new Vector3(Rand(7.3f,9.6f),supportDepth-.85f,3.3f),270-a*Mathf.Rad2Deg,"SanctuaryBedrockScan",true);
                }
                Place("lib_kay_floor_foundation_front",owner,edge-Vector3.up*.72f,new Vector3(8.1f,.82f,2.6f),90-a*Mathf.Rad2Deg,Masonry);
                float yaw=90-a*Mathf.Rad2Deg;
                if(i%3==0){
                    float h=Rand(6.3f,8.0f);
                    for(int sign=-1;sign<=1;sign+=2)Place("hero_sanctuary_pier",owner,edge+tangent*sign*3.05f,new Vector3(1.45f,h,1.44f),yaw);
                    Place("sanctuary_gothic_vault",owner,edge+Vector3.up*h,new Vector3(7.0f,4.1f,1.6f),yaw);
                }else Place("sanctuary_cloister_"+(i%2+1),owner,edge,new Vector3(Rand(8.5f,10.3f),Rand(9.8f,13.0f),3.0f),yaw);
                if(i%2==0)SanctuaryMist(owner,basePt+Vector3.up*.26f,5.0f);
            }
            // Procedural crater texture on a real moon sphere, no overexposed
            // plain white disc. Distant backdrop is intentionally nonphysical.
            var moon=GameObject.CreatePrimitive(PrimitiveType.Sphere);moon.name="Crater-textured moon above sanctuary";
            moon.transform.SetParent(backdrop,false);moon.transform.position=BiomeLook.SanctuaryMoonPosition;moon.transform.localScale=Vector3.one*16.3f;
            var mc=moon.GetComponent<Collider>();mc.enabled=false;UnityEngine.Object.DestroyImmediate(mc);
            var mr=moon.GetComponent<Renderer>();mr.sharedMaterial=art.Material("SanctuaryMoon");mr.shadowCastingMode=ShadowCastingMode.Off;
            var mountain=Mountain(save,"sanctuary_mountain",false);
            // Four authored districts replace the uniform ring of fourteen
            // isolated towers. Keep the existing hill placement/seed sequence
            // unchanged (the old tower loop consumed five samples per tower).
            SanctuaryDistricts(backdrop);
            for(int i=0;i<14*5;i++)rng.NextDouble();
            for(int i=0;i<9;i++){
                float a=i*Mathf.PI*2/9+.13f;float r=Rand(76,102);var p=new Vector3(Mathf.Cos(a)*r,-14,Mathf.Sin(a)*r);
                var hill=MeshObject("Remote slate escarpment",backdrop,p,mountain,new[]{"SanctuaryRock","SanctuaryMasonry","SanctuaryRecess"},Rand(0,360),false);
                hill.transform.localScale=new Vector3(Rand(30,44),Rand(21,31),Rand(26,39));
            }
        }
        void SanctuaryDistricts(Transform backdrop){
            // The precinct is a distant ruined city, not walkable cover.
            // Each skyline group has a solid slate mass from below killY,
            // two near silhouettes of different widths, and a taller rear keep.
            // The north pair deliberately leaves an open optical corridor for
            // both the actual moon and the reflected event's secondary phase.
            for(int q=0;q<4;q++){
                int side=q%2==0?-1:1;
                bool north=q<2;
                float azimuth=north?(side<0?225:315):(side<0?135:45);
                float yaw=90-azimuth;
                int variant=1+(q%2);
                float foundationX=north?56:42,foundationZ=north?-54:49;
                var group=Group("Distant Sanctuary district • no gameplay collision",backdrop,new Vector3(side*foundationX,0,foundationZ));
                Place("sanctuary_escarpment_"+variant,group.transform,new Vector3(side*foundationX,-36,foundationZ),
                    north?new Vector3(46,25,65):new Vector3(45,25,55),0);
                // The plinth top is at -11m. Bury every block base slightly
                // in it; no new platform/collider or unsupported facade.
                var front=north?new Vector3(side*55,-11.5f,-49):new Vector3(side*31,-11.5f,46);
                var shoulder=north?new Vector3(side*65,-11.5f,-37):new Vector3(side*45,-11.5f,35);
                var rear=north?new Vector3(side*56,-11.5f,-70):new Vector3(side*49,-11.5f,65);
                Place("sanctuary_cloister_"+variant,group.transform,front,
                    new Vector3(14.2f,north?(side<0?35:32):27,8.2f),yaw+side*6);
                Place("sanctuary_cloister_"+(3-variant),group.transform,shoulder,
                    new Vector3(17.2f,north?25:23,9.2f),yaw-side*7);
                Place("sanctuary_cloister_"+variant,group.transform,rear,
                    new Vector3(12.6f,north?(side<0?40:43):35,8.5f),yaw+side*3);

                // Only the open northern shoulders have a high arcade.
                // Its two dedicated, plinth-rooted piers actually intersect
                // the springings; never fake an unsupported floating bridge.
                if(north){
                    var center=new Vector3(side*59,-11.5f,-55);
                    var tangent=new Vector3(side*.7071068f,0,.7071068f);
                    float archYaw=-Mathf.Atan2(tangent.z,tangent.x)*Mathf.Rad2Deg;
                    const float pierHeight=21;
                    for(int sign=-1;sign<=1;sign+=2)
                        Place("hero_sanctuary_pier",group.transform,center+tangent*(sign*6.1f),
                            new Vector3(2.65f,pierHeight,2.65f),archYaw);
                    Place("sanctuary_gothic_vault",group.transform,center+Vector3.up*(pierHeight-.15f),
                        new Vector3(13.9f,8,3.1f),archYaw);
                }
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
        static Mesh GlacialBasin(Func<string,Mesh,Mesh> save){
            // Non-walkable geological bed well below the fall threshold:
            // flow ridges and hollows join the scenic cliffs, not the floes.
            const int sides=96,rings=32;const float radius=120f;
            var vertices=new List<Vector3>{Vector3.zero};var uv=new List<Vector2>{Vector2.zero};var indices=new List<int>();
            for(int ring=1;ring<=rings;ring++)for(int k=0;k<sides;k++){
                float a=k*Mathf.PI*2/sides,r=radius*ring/rings;
                float x=r*Mathf.Cos(a),z=r*Mathf.Sin(a);
                float edge=Mathf.SmoothStep(0,1,(r-29)/18f);
                float h=1.5f*Mathf.PerlinNoise(x*.06f+11,z*.055f+37)+.7f*Mathf.PerlinNoise(x*.19f+27,z*.17f+5);
                h+=edge*(3.4f+2.1f*Mathf.Pow(Mathf.Abs(Mathf.Sin(a*9+r*.088f)),3));
                h*=Mathf.SmoothStep(0,1,r/5);
                vertices.Add(new Vector3(x,h,z));uv.Add(new Vector2(x*.12f,z*.12f));
            }
            int Id(int r,int k)=>1+(r-1)*sides+k%sides;
            for(int k=0;k<sides;k++){
                indices.AddRange(new[]{0,Id(1,k+1),Id(1,k)});
                for(int j=1;j<rings;j++){
                    int a=Id(j,k),b=Id(j,k+1),c=Id(j+1,k+1),d=Id(j+1,k);
                    indices.AddRange(new[]{a,b,c,a,c,d});
                }
            }
            var mesh=new Mesh{name="Glacial basin under the real floes"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return save("glacier_basin",mesh);
        }
        static Mesh FrozenVault(Func<string,Mesh,Mesh> save,int side){
            var m=new MeshBuilder(6);int count=9;float start=side==0?.0f:Mathf.PI*.62f,end=side==0?Mathf.PI*.38f:Mathf.PI;
            Vector3 P(float r,float a,float z)=>new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
            for(int j=0;j<count;j++){float a=Mathf.Lerp(start,end,(j+.025f)/count),b=Mathf.Lerp(start,end,(j+.975f)/count);float outR=5.86f+.09f*Mathf.Sin(j*4.8f),inn=4.60f;float z=.6f;
                var ia=P(inn,a,-z);var ib=P(inn,b,-z);var oa=P(outR,a,-z);var ob=P(outR,b,-z);
                var ja=P(inn,a,z);var jb=P(inn,b,z);var pa=P(outR,a,z);var pb=P(outR,b,z);
                m.Quad(ia,ib,ob,oa,j%3==0?1:0);m.Quad(ja,pa,pb,jb,j%3==0?1:0);m.Quad(oa,ob,pb,pa,0);m.Quad(ib,ia,ja,jb,2);
                // The snow is a coherent raised cap on the exposed arch top.
                float cap=outR+.13f+.085f*Mathf.Sin(j*2.4f);
                m.Quad(P(cap,a,-z*.93f),P(cap,b,-z*.93f),P(cap,b,z*.93f),P(cap,a,z*.93f),3);
                m.Quad(P(outR,a,-z*.93f),P(outR,b,-z*.93f),P(cap,b,-z*.93f),P(cap,a,-z*.93f),3);
                m.Quad(P(outR,b,z*.93f),P(outR,a,z*.93f),P(cap,a,z*.93f),P(cap,b,z*.93f),3);m.Quad(ia,oa,pa,ja,0);m.Quad(ib,jb,pb,ob,0);
                foreach(float sign in new[]{-1f,1f}){
                    float r=5.10f+.16f*Mathf.Sin(j*2.9f);
                    if(sign>0)m.Quad(P(4.61f,a,sign*.655f),P(r,a,sign*.665f),P(r,b,sign*.665f),P(4.61f,b,sign*.655f),4);
                    else m.Quad(P(4.61f,b,sign*.655f),P(r,b,sign*.665f),P(r,a,sign*.665f),P(4.61f,a,sign*.655f),4);
                    m.Quad(P(r-.05f,a,sign*.685f),P(r+.09f,a,sign*.65f),P(r+.13f,b,sign*.66f),P(r-.05f,b,sign*.685f),2);
                    var va=P(4.73f,a+.012f,sign*.692f);var vb=P(r-.06f,b-.016f,sign*.692f);
                    var offset=(vb-va).normalized;offset=new Vector3(-offset.y,offset.x,0)*.019f;
                    if(sign>0)m.Quad(va-offset,vb-offset,vb+offset,va+offset,5);
                    else m.Quad(va+offset,vb+offset,vb-offset,va-offset,5);
                }
                if(j%2==1)for(int ic=0;ic<3;ic++){
                    var p=P(4.69f,Mathf.Lerp(a,b,.25f+ic*.24f),-.48f+ic*.43f);
                    var tip=p-Vector3.up*(.35f+j*.098f+ic*.15f);
                    for(int k=0;k<6;k++){float x=k*Mathf.PI*2/6,z2=(k+1)*Mathf.PI*2/6;
                        m.Tri(p+new Vector3(Mathf.Cos(x)*.13f,0,Mathf.Sin(x)*.125f),tip,p+new Vector3(Mathf.Cos(z2)*.13f,0,Mathf.Sin(z2)*.125f),4);
                    }
                }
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
