using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    // Used by the Editor to bake native prefabs, and by the local session for ice cover.
    // Art is fitted to the existing envelope; decorative objects never create collision.
    public static class ArenaFactory {
        public static Color Parse(string html,Color fallback) {
            if(string.IsNullOrEmpty(html))return fallback;
            return ColorUtility.TryParseHtmlString(html[0]=='#'?html:"#"+html,out var c)?c:fallback;
        }
        static GameObject Child(string name,Transform parent){var g=new GameObject(name);g.transform.SetParent(parent,false);return g;}
        static GameObject Primitive(PrimitiveType type,Transform parent,string name,Vector3 pos,Vector3 size,Material mat)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=size;
            // Visual only. In editor remove immediately; at runtime disable before deferred destruction.
            var c=g.GetComponent<Collider>();if(c){c.enabled=false;if(Application.isPlaying)UnityEngine.Object.Destroy(c);else UnityEngine.Object.DestroyImmediate(c);}
            if(mat)g.GetComponent<Renderer>().sharedMaterial=mat;
            return g;
        }
        static Bounds BoundsInRoot(GameObject model,Transform root) {
            var rs=model.GetComponentsInChildren<Renderer>();bool first=true;Bounds bounds=new Bounds();
            foreach(var r in rs) {
                var b=r.localBounds;
                for(int i=0;i<8;i++){
                    var p=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z);
                    var v=root.InverseTransformPoint(r.transform.TransformPoint(p));
                    if(first){bounds=new Bounds(v,Vector3.zero);first=false;}else bounds.Encapsulate(v);
                }
            }
            if(first)throw new InvalidOperationException("Model has no renderer: "+model.name);
            return bounds;
        }
        public static GameObject Fit(ArtCatalog art,string modelKey,Transform parent,Vector3 size,bool fitY=true,bool preserveOrigin=false){
            var model=Child(modelKey+" fitted",parent);
            art.InstantiateModel(modelKey,model.transform);
            var bounds=BoundsInRoot(model,parent);
            var baseSize=bounds.size;
            model.transform.localScale=new Vector3(size.x/Mathf.Max(.001f,baseSize.x),fitY?size.y/Mathf.Max(.001f,baseSize.y):1,size.z/Mathf.Max(.001f,baseSize.z));
            var after=BoundsInRoot(model,parent);// The authored oak pivot represents soil level; buried roots may extend below it.
            if(!preserveOrigin)model.transform.localPosition-=new Vector3(after.center.x,after.min.y,after.center.z);
            return model;
        }
        /// <summary>
        /// Prefer damage_* ashlar kits (Block_* stages) when present so arenas get true localized holes.
        /// Keeps unique hero sculptures/portals/trees that define biome identity.
        /// </summary>
        static string ResolveStructureArtKey(ArtCatalog art,StructureSpec spec,bool citadel,string biome,bool forestTree,bool ancientForestTree){
            string kind=spec.kind??"";
            if(ancientForestTree)return "hero_forest_oak";
            if(forestTree)
                // Keep canopy/trunk hero mesh; StructureDestructibleBootstrap + Resources plan
                // (tree/bigtree) supplies Block_* for localized trunk holes.
                return "forest_tree_medium_"+((spec.id[spec.id.Length-1]%2)+1);
            bool keepHeroVisual=
                kind=="statue"||kind=="tree"||kind=="bigtree"
                ||kind=="sky_winch"||kind=="sanctuary_brazier"||kind=="astral_buttress"
                ||kind=="glacier_portal"||kind=="glacier_buttress"||kind=="volcano_portal"||kind=="sanctuary_portal"
                ||kind.StartsWith("obelisk",System.StringComparison.Ordinal);
            if(!keepHeroVisual&&art.Model("damage_"+kind))return "damage_"+kind;
            if(kind=="wall"&&!string.IsNullOrEmpty(biome)&&biome!="island"&&art.Model("damage_wing_wall"))
                return "damage_wing_wall";
            if(biome=="forest"&&kind=="column")return art.Model("hero_forest_pier")?"hero_forest_pier":kind;
            if(biome=="forest"&&kind=="crystal")return art.Model("hero_forest_crystal")?"hero_forest_crystal":kind;
            if(biome=="sky"&&kind=="column")return art.Model("hero_sky_pier")?"hero_sky_pier":kind;
            if(biome=="sky"&&kind=="crystal")return art.Model("hero_sky_relic")?"hero_sky_relic":kind;
            if(biome=="sky"&&kind=="sky_winch")return "hero_sky_winch";
            if(biome=="glacier"&&kind=="glacier_portal")return "hero_glacier_gateway";
            if(biome=="glacier"&&kind=="glacier_buttress")return "hero_glacier_wing";
            if(biome=="glacier"&&kind=="icepillar")return art.Model("hero_glacier_pier")?"hero_glacier_pier":kind;
            if(biome=="volcano"&&kind=="volcano_portal")return "hero_volcano_gateway";
            if(biome=="volcano"&&kind=="column")return art.Model("hero_volcano_ward")?"hero_volcano_ward":kind;
            if(biome=="volcano"&&kind=="basalt")return art.Model("hero_volcano_column")?"hero_volcano_column":kind;
            if(biome=="traps"&&kind=="sanctuary_portal")return "hero_sanctuary_gateway";
            if(biome=="traps"&&kind=="column")return art.Model("hero_sanctuary_pier")?"hero_sanctuary_pier":kind;
            if(biome=="traps"&&kind=="sanctuary_brazier")return "hero_sanctuary_brazier";
            if(biome=="traps"&&kind=="obelisk")return "hero_sanctuary_obelisk_"+spec.id.Substring(1);
            if(citadel&&kind=="tower")return art.Model("hero_observatory")?"hero_observatory":kind;
            if(citadel&&kind=="column")return art.Model("hero_column")?"hero_column":kind;
            if(citadel&&kind=="astral_buttress")return "hero_buttress";
            if(citadel&&kind=="statue")return Mathf.Abs(spec.x)>1?"hero_guardian_astrolabe":"hero_guardian_crystal";
            if(art.Model("damage_"+kind))return "damage_"+kind;
            if(!string.IsNullOrEmpty(biome)&&biome!="island"&&kind=="wall"&&art.Model("damage_wing_wall"))return "damage_wing_wall";
            return kind;
        }
        static void ObservatoryAlloys(ArtCatalog art,Transform root){
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
                var materials=renderer.sharedMaterials;bool changed=false;
                for(int i=0;i<materials.Length;i++)if(materials[i]){
                    string key=materials[i].name=="Bronze"?"ObservatoryGold":materials[i].name=="Patina"?"ObservatoryPatina":
                        materials[i].name=="ObservatoryPanel"?"ObservatoryDoor":materials[i].name=="DarkTeal"?"ObservatoryTeal":
                        materials[i].name=="CitadelAshlar"?"ObservatoryStone":null;
                    if(key!=null){var replacement=art.Material(key);if(replacement){materials[i]=replacement;changed=true;}}
                }
                if(changed)renderer.sharedMaterials=materials;
            }
        }
        public static StructureView CreateStructure(StructureSpec spec,ArtCatalog art,Transform parent,bool temporary=false,bool citadel=false,string biome="")
        {
            var root=Child(spec.id+" · "+spec.kind,parent);root.transform.localPosition=new Vector3(spec.x,spec.y,spec.z);
            root.transform.localRotation=Quaternion.Euler(0,spec.ry*Mathf.Rad2Deg,0);
            bool cylinder=spec.shape=="cyl";var size=cylinder?new Vector3(spec.r*2,spec.h,spec.r*2):new Vector3(spec.w,spec.h,spec.d);
            var visual=Child("Visual",root.transform);
            if(temporary){
                // The canonical wall collider stays a solid box. Art is a bevelled,
                // crystalline masonry slab fitted to that exact envelope.
                Fit(art,"fx_ice_wall",visual.transform,size);
            }else{
                bool forestTree=biome=="forest"&&(spec.kind=="tree"||spec.kind=="bigtree");
                bool ancientForestTree=forestTree&&spec.id.StartsWith("forest_ancient_tree");
                string key=ResolveStructureArtKey(art,spec,citadel,biome,forestTree,ancientForestTree);
                if(forestTree){
                    // Root pivot is at the base of the actual trunk; retain the broader overhead crown.
                    float width=spec.kind=="bigtree"?spec.h*.88f:spec.h*.64f;
                    var model=Fit(art,key,visual.transform,ancientForestTree?new Vector3(26f*size.y/21.5f,size.y,22f*size.y/21.5f):new Vector3(width,size.y,width),preserveOrigin:ancientForestTree);
                    model.transform.localPosition=new Vector3(0,model.transform.localPosition.y,0);
                    if(!ancientForestTree){
                        var stump=Child("RuinBase",visual.transform);
                        Fit(art,"lib_tree_stump_02",stump.transform,new Vector3(size.x*.94f,.37f+spec.r*.18f,size.z*.94f));
                    }
                    // Hidden during the intact stage by the overlaid base; keep the natural cut after collapse.
                }else{
                    var modelRoot=visual.transform;
                    if(citadel&&spec.kind=="statue"){
                        // The imported FBX front faces local -Z.
                        // Two complementary figures turn across the diagonal
                        // approach; the cylindrical collision remains unchanged.
                        var facing=Child("Sculpture facing the causeway",visual.transform);
                        Vector3 dir=Mathf.Abs(spec.x)>1?new Vector3(spec.x*.25f,0,spec.x):new Vector3(spec.z,0,spec.z*.25f);
                        facing.transform.localRotation=Quaternion.LookRotation(-dir);modelRoot=facing.transform;
                    }
                    var model=Fit(art,key,modelRoot,size);
                    if(citadel&&spec.kind=="tower")ObservatoryAlloys(art,model.transform);
                    if((citadel||biome=="glacier")&&spec.kind=="crystal"){
                        foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                            var mats=r.sharedMaterials;
                            for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i].name=="Crystal")mats[i]=art.Material(citadel?"AstralCrystal":"GlacierFrostEdge");
                            r.sharedMaterials=mats;
                        }
                    }
                    if(biome=="glacier"){
                        foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                            var mats=r.sharedMaterials;
                            for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i].name=="TempleRuneIce")mats[i]=art.Material("GlacierInlay");
                            r.sharedMaterials=mats;
                        }
                    }
                    if(biome!=""&&biome!="island"&&spec.kind!="crystal"){
                        foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                            var mats=r.sharedMaterials;
                            for(int i=0;i<mats.Length;i++)if(mats[i]&&
                                (mats[i].name.StartsWith("Stone")||mats[i].name.Contains("Sandstone")||mats[i].name=="Slate"))
                                mats[i]=art.Material(biome=="forest"?"ForestMasonry":biome=="sky"?"SkyMasonry":biome=="glacier"?"GlacierMasonry":biome=="volcano"?"VolcanicMasonry":"SanctuaryMasonry");
                            r.sharedMaterials=mats;
                        }
                    }
                }
                if(spec.kind=="tower"){
                    var instrument=Child("Celestial instrument",visual.transform);instrument.transform.localPosition=Vector3.up*spec.h;
                    Fit(art,citadel?"hero_orrery":"tower_orrery",instrument.transform,citadel?new Vector3(6.15f,4.65f,6.15f):new Vector3(6.0f,3.05f,6.0f));
                    instrument.AddComponent<IdleOrbit>().degreesPerSecond=citadel?4:7;
                    if(citadel){ObservatoryAlloys(art,instrument.transform);CrownAmbience.Configure(instrument.transform,art);}
                }
            }
            Collider collider;
            if(cylinder){
                var holder=Child("Collision",root.transform);holder.transform.localPosition=Vector3.up*spec.h;
                holder.transform.localScale=new Vector3(spec.r,spec.h,spec.r);
                var mesh=holder.AddComponent<MeshCollider>();mesh.sharedMesh=art.diskMesh;mesh.convex=true;collider=mesh;
            }else{
                var box=root.AddComponent<BoxCollider>();box.center=Vector3.up*spec.h*.5f;box.size=size;collider=box;
            }
            var st=root.AddComponent<StructureView>();st.spec=spec;st.visual=visual.transform;st.collision=collider;st.temporary=temporary;
            foreach(var t in visual.GetComponentsInChildren<Transform>(true)){
                if(t.name=="DamageTop")st.top=t;
                if(t.name=="DamageMiddle")st.middle=t;
                if(t.name=="DamageLower")st.lower=t;
                if(t.name=="RuinBase")st.ruin=t;
                if(t.name=="Celestial instrument")st.instrument=t;
            }
            // All non-fixed constructions (incl. temporary ice walls) join Destruction Engine at spawn.
            // Envelope collider on StructureView stays authoritative for cover HP.
            if(!spec.@fixed)
                BrawlArcano.Destruction.StructureDestructibleBootstrap.TryBind(st);
            return st;
        }
        public static ArenaRuntime Create(ArenaSpec spec,ArtCatalog art,Func<string,Mesh,Mesh> saveTerrain)
        {
            var root=new GameObject("Arena · "+spec.name);var arena=root.AddComponent<ArenaRuntime>();
            var floorRoot=Child("Walkable floor",root.transform);var structuresRoot=Child("Destructible cover",root.transform);var deco=Child("Scenery (no colliders)",root.transform);
            var movers=new List<FloorMover>();var covers=new List<StructureView>();
            CitadelDressing dressing=null;
            bool forest=spec.id=="forest",sky=spec.id=="sky",glacier=spec.id=="glacier",volcano=spec.id=="volcano",traps=spec.id=="traps";
            var platformTiles=new List<TerrainTile>();
            if(spec.id=="island"){
                arena.terrain=CitadelTerrain.Create(spec,art,floorRoot.transform,saveTerrain);
                arena.terraces=CitadelTerrace.Create(art,floorRoot.transform,saveTerrain);
                dressing=new CitadelDressing(art,arena,saveTerrain);
            }else if(forest||volcano||traps){
                arena.terrain=CitadelTerrain.Create(spec,art,floorRoot.transform,saveTerrain);
            }
            else for(int i=0;i<spec.floors.Length;i++){
                var f=spec.floors[i];var floor=Child("Floor "+i,floorRoot.transform);floor.transform.localPosition=new Vector3(f.x,f.y,f.z);floor.transform.localRotation=Quaternion.Euler(0,f.ry*Mathf.Rad2Deg,0);
                Material mat=art.Material(spec.id=="island"?"Flagstone":spec.id=="glacier"?"Ice":spec.id=="volcano"?"Basalt":spec.id=="forest"?"Moss":"Slate");
                if(sky||glacier){
                    platformTiles.AddRange(CitadelTerrain.Create(spec,art,floor.transform,saveTerrain,f,i));
                }else if(f.shape=="cyl"){
                    var mesh=Child("Surface",floor.transform);mesh.transform.localScale=new Vector3(f.r,1,f.r);
                    mesh.AddComponent<MeshFilter>().sharedMesh=art.diskMesh;mesh.AddComponent<MeshRenderer>().sharedMaterial=mat;
                    var c=mesh.AddComponent<MeshCollider>();c.sharedMesh=art.diskMesh;c.convex=f.move!=null&&f.move.period>0;
                }else{
                    Primitive(PrimitiveType.Cube,floor.transform,"Surface",Vector3.down*.5f,new Vector3(f.w,1,f.d),mat);
                    var box=floor.AddComponent<BoxCollider>();box.center=Vector3.down*.5f;box.size=new Vector3(f.w,1,f.d);
                }
                if(f.move!=null&&f.move.period>0)movers.Add(floor.AddComponent<FloorMover>());if(movers.Count>0&&movers[movers.Count-1].gameObject==floor)movers[movers.Count-1].floor=f;
            }
            if(sky||glacier)arena.terrain=platformTiles.ToArray();
            if(glacier)arena.terraces=GlacierDais.Create(spec,art,floorRoot.transform,saveTerrain);
            if(sky)arena.terraces=SkyTerrace.Create(art,floorRoot.transform,saveTerrain).Concat(SkyGateSteps.Create(spec,art,floorRoot.transform,saveTerrain)).ToArray();
            if(traps)arena.terraces=SanctuaryStairs.Create(art,arena.terrain,saveTerrain);
            if(forest)arena.terraces=ForestRootLayout.Create(spec,art,arena.terrain,saveTerrain);
            foreach(var s in spec.structures){
                var placed=s;
                if(spec.id=="island"){
                    placed=JsonUtility.FromJson<StructureSpec>(JsonUtility.ToJson(s));
                    placed.y+=(s.kind=="tower"?CitadelTerrace.Top:s.kind=="astral_buttress"?CitadelTerrace.Base+CitadelTerrace.Step*2:CitadelTerrain.Height(s.x,s.z))-.04f;
                }
                if(forest||sky||glacier||volcano||traps){
                    placed=JsonUtility.FromJson<StructureSpec>(JsonUtility.ToJson(s));
                    if(!sky){placed.y+=CitadelTerrain.SurfaceHeight(spec,s.x,s.z)-.04f;if(glacier&&s.id=="s8")placed.y+=GlacierDais.TopOffset;if(traps&&s.id=="traps_sanctuary")placed.y=SanctuaryStairs.Top-.035f;
                        if(forest&&(s.id=="forest_gate_l"||s.id=="forest_gate_r"))placed.y=ForestRootLayout.ApproachTop-.035f;}
                    else{
                        // The canonical sky layout has some cover on overhanging ledges.
                        // Fit its foundation height to the closest static platform, not a moving bridge.
                        FloorSpec nearest=null;float best=float.MaxValue;
                        foreach(var f in spec.floors)if(f.move==null||f.move.period<=0){
                            float d=Vector2.Distance(new Vector2(s.x,s.z),new Vector2(f.x,f.z));
                            if(d<best){best=d;nearest=f;}
                        }
                        if(nearest!=null)placed.y+=CitadelTerrain.HeightFor("sky",s.x-nearest.x,s.z-nearest.z)-.035f;
                        if(s.id=="s16")placed.y=SkyTerrace.Top-.035f;
                        if(s.id.StartsWith("sky_gate_"))placed.y+=SkyGateSteps.TopOffset;
                    }
                }
                var cover=CreateStructure(placed,art,structuresRoot.transform,citadel:spec.id=="island",biome:spec.id);
                if(spec.id=="island"&&s.kind!="crystal"){
                    // Production sheet: masonry sits in mortar/rubble, not on bare flagstone.
                    var foot=Child("Embedded rubble and mortar foundation",cover.visual);
                    var w=s.shape=="cyl"?s.r*2:s.w;var d=s.shape=="cyl"?s.r*2:s.d;
                    foot.transform.localPosition=Vector3.down*.22f;
                    Fit(art,"rubble_cluster",foot.transform,new Vector3(w+.85f,.42f,d+.85f));
                    var sediment=Child("Sediment skirt",foot.transform);
                    sediment.transform.localPosition=new Vector3(0,.08f,0);
                    Fit(art,"rubble_cluster",sediment.transform,new Vector3(w+1.25f,.22f,d+1.25f));
                    if(s.kind!="tower"){
                        var moss=Child("Weathered moss at plinth",foot.transform);
                        moss.transform.localPosition=new Vector3(w*.34f,.1f,d*.36f);
                        Fit(art,"moss_cluster",moss.transform,new Vector3(.95f,.26f,.72f));
                        var moss2=Child("Weathered moss lee side",foot.transform);
                        moss2.transform.localPosition=new Vector3(-w*.38f,.08f,-d*.32f);
                        Fit(art,"moss_cluster",moss2.transform,new Vector3(.7f,.22f,.55f));
                    }
                    if(cover.ruin==null)cover.ruin=foot.transform;
                    else foot.transform.SetParent(cover.ruin,true);
                }
                if(dressing!=null)dressing.Structure(cover);
                covers.Add(cover);
            }
            arena.structures=covers.ToArray();arena.platforms=movers.ToArray();
            if(spec.id=="island"){DressCitadel(spec,art,deco.transform,arena.terrain);dressing.FieldEcology();dressing.Exterior(deco.transform);}
            if(forest||sky)new BiomeDressing(spec,art,arena,saveTerrain).Build(deco.transform);
            if(glacier||volcano||traps)new ExtremeDressing(spec,art,arena,saveTerrain).Build(deco.transform);
            return arena;
        }
        static void DressCitadel(ArenaSpec spec,ArtCatalog art,Transform parent,TerrainTile[] terrain)
        {
            foreach(var spawn in spec.spawns){
                var seal=Child("Arcane spawn seal",parent);seal.transform.localPosition=new Vector3(spawn.x,CitadelTerrain.Height(spawn.x,spawn.z)+.09f,spawn.z);
                art.InstantiateModel("spawn_marker",seal.transform);
            }
            // Irregular rim markers — broken posts and crystals following the
            // lobed shoreline instead of a necklace of evenly spaced posts.
            var rimRng=new System.Random(48217);
            float RimRand(float a,float b)=>a+(b-a)*(float)rimRng.NextDouble();
            float rimAngle=RimRand(0f,.2f);int rimCount=0;
            while(rimAngle<Mathf.PI*2f-.05f&&rimCount<28){
                float step=RimRand(.18f,.42f);
                float a=rimAngle+step*.35f;rimAngle+=step;rimCount++;
                if(rimRng.NextDouble()<.18)continue; // gaps where parapet collapsed
                float rad=30.4f+RimRand(-1.6f,2.2f);
                float x=Mathf.Sin(a)*rad,z=Mathf.Cos(a)*rad;
                var p=Child("Rim marker "+rimCount,parent);
                p.transform.localPosition=new Vector3(x,CitadelTerrain.Height(x,z),z);
                p.transform.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg+RimRand(-12,12),0);
                bool crystal=rimCount%4==0;
                float h=crystal?RimRand(1.05f,1.55f):RimRand(.45f,1.05f);
                Fit(art,crystal?"rim_crystal":"rim_post",p.transform,new Vector3(.55f+RimRand(0f,.15f),h,.55f+RimRand(0f,.12f)));
                foreach(var t in terrain)if(t.Contains(p.transform.position.x,p.transform.position.z)){p.transform.SetParent(t.surface.transform,true);break;}
            }
        }
    }
}
