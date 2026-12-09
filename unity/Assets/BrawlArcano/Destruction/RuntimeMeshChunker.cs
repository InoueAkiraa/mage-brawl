using System;
using BrawlArcano.Core;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Builds Block_* children when an authored ashlar hierarchy is missing.
    /// With StructureSpec: same envelope as server destructionChunks.ts so brokenChunkIds line up.
    /// Order: DamageKits → Factory Buildings FBX → KitLayouts → Plans → grid.
    /// Trees keep canopy renderers; only trunk is chunked.
    /// </summary>
    public static class RuntimeMeshChunker {
        [Serializable] sealed class RuntimePlan {
            public string schema,kind,generator;
            public int seed;
            public RuntimePlanChunk[] chunks;
        }
        [Serializable] sealed class RuntimePlanChunk {
            public string id,name,role,material;
            public bool structural=true,anchored;
            public float strength=1f;
            public DestructionJson.Vec3 center;
            public DestructionJson.Vec3 size;
            public float[] CenterArr=>center.ToArray();
            public float[] SizeArr=>size.ToArray();
        }

        public static int EnsureChunks(Transform visualRoot,string kind="stone",float cell=.55f,int maxChunks=-1,StructureSpec spec=null){
            if(!visualRoot)return 0;
            int authored=CountBlocks(visualRoot);
            if(authored>=4)return authored;
            if(maxChunks<4)maxChunks=StructureDestructionPolicy.BudgetForKind(kind);

            var renderers=visualRoot.GetComponentsInChildren<Renderer>(true);
            if(renderers==null||renderers.Length==0)return 0;
            Bounds world=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++){
                if(!renderers[i]||!renderers[i].enabled)continue;
                world.Encapsulate(renderers[i].bounds);
            }
            if(world.size.sqrMagnitude<.01f)return 0;

            // Trees/statues used to keep the hero monolith (holes invisible). Hide once ashlar Block_* exist.
            bool heroKind=kind=="tree"||kind=="bigtree"||kind=="statue"||kind=="obelisk";
            if(!heroKind)HideMonolith(renderers);
            Material mat=PickMaterial(renderers,kind);
            if(IsIceKind(kind))mat=IceAshlarMaterial(mat);

            // Net-sync path: same envelope as server destructionChunks.destructibleEnvelope.
            // PreferFactory kinds (tower/house/ruin) → Factory hero before thin DamageKit drums.
            // Else DamageKits FBX → Factory → KitLayouts → Plans → grid.
            int spawned=0;
            if(spec!=null){
                var env=EnvelopeFromSpec(spec);
                if(env.size.sqrMagnitude>.01f)
                    spawned=TrySpawnAshlarPipeline(visualRoot,kind,env,mat,cell,maxChunks);
            }
            if(spawned<4){
                Bounds layout=DestructibleVisualBounds(world,kind);
                spawned=TrySpawnAshlarPipeline(visualRoot,kind,layout,mat,cell,maxChunks);
            }
            if(spawned>=4&&heroKind)HideMonolith(renderers);
            return spawned;
        }

        /// <summary>Dense factory ashlar before thin damage_* kits.
        /// Arcade stays off: authored damage_arcade art keys need FBX↔predict id parity.</summary>
        public static bool PreferFactoryOverDamageKit(string kind){
            if(string.IsNullOrEmpty(kind))return false;
            kind=kind.Trim().ToLowerInvariant();
            return kind=="tower"||kind=="house"||kind=="ruin"
                ||kind=="curtain"||kind=="bridge"
                ||kind=="column"||kind=="pillar"||kind=="basalt"||kind=="icepillar"
                // Factory-only stems — avoid grid fallback while client binds Factory FBX.
                ||kind=="gate"||kind=="stairs"||kind=="window"||kind=="door"||kind=="foundation"
                // Lab/Factory stems that otherwise fell through to anonymous grid on the server.
                ||kind=="beam"||kind=="floor"||kind=="roof"
                // Hero ashlar Factory stems (from KitLayout export).
                ||kind=="tree"||kind=="bigtree"||kind=="statue"||kind=="obelisk"
                ||kind=="crystal"||kind=="glass"
                ||kind=="astral_buttress"||kind=="glacier_buttress"
                ||kind=="glacier_portal"||kind=="volcano_portal"||kind=="sanctuary_portal"
                ||kind=="sky_winch"||kind=="sanctuary_brazier";
        }

        static int TrySpawnAshlarPipeline(Transform visualRoot,string kind,Bounds world,Material mat,float cell,int maxChunks){
            if(PreferFactoryOverDamageKit(kind)){
                int fromFactoryFirst=TrySpawnFromFactoryBuilding(visualRoot,kind,world,maxChunks);
                if(fromFactoryFirst>=4){if(IsIceKind(kind))TintIceAshlar(visualRoot);return fromFactoryFirst;}
            }
            int fromFbx=TrySpawnFromDamageKit(visualRoot,kind,world,maxChunks);
            if(fromFbx>=4){if(IsIceKind(kind))TintIceAshlar(visualRoot);return fromFbx;}
            if(!PreferFactoryOverDamageKit(kind)){
                int fromFactory=TrySpawnFromFactoryBuilding(visualRoot,kind,world,maxChunks);
                if(fromFactory>=4){if(IsIceKind(kind))TintIceAshlar(visualRoot);return fromFactory;}
            }
            int fromKit=TrySpawnFromKitLayout(visualRoot,kind,world,mat,maxChunks);
            if(fromKit>=4)return fromKit;
            int fromPlan=TrySpawnFromPlan(visualRoot,kind,world,mat,maxChunks);
            if(fromPlan>=4)return fromPlan;
            return SpawnGrid(visualRoot,kind,world,mat,cell,maxChunks);
        }

        public static bool IsIceKind(string kind){
            if(string.IsNullOrEmpty(kind))return false;
            kind=kind.Trim().ToLowerInvariant();
            return kind=="ice"||kind=="icewall"||kind=="icepillar"||kind.Contains("glacier")||kind.Contains("ice");
        }

        static Material IceAshlarMaterial(Material source){
            var ice=source?new Material(source):new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
            var c=new Color(.62f,.82f,.92f,.72f);
            if(ice.HasProperty("_BaseColor"))ice.SetColor("_BaseColor",c);
            if(ice.HasProperty("_Color"))ice.color=c;
            if(ice.HasProperty("_Smoothness"))ice.SetFloat("_Smoothness",.85f);
            return ice;
        }

        static void TintIceAshlar(Transform root){
            if(!root)return;
            var ice=new Color(.62f,.82f,.92f,.72f);
            foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
                if(!r||!(r.name.StartsWith("Block_")||r.name.StartsWith("Chunk_")||(r.transform.parent&&r.transform.parent.name.StartsWith("RuntimeChunks"))))continue;
                if(Application.isPlaying){
                    // Runtime: instance materials so shared FBX assets stay untouched.
                    var mats=r.materials;
                    for(int i=0;i<mats.Length;i++){
                        if(!mats[i])continue;
                        if(mats[i].HasProperty("_BaseColor"))mats[i].SetColor("_BaseColor",ice);
                        else if(mats[i].HasProperty("_Color"))mats[i].color=ice;
                        if(mats[i].HasProperty("_Smoothness"))mats[i].SetFloat("_Smoothness",.85f);
                    }
                    r.materials=mats;
                }else{
                    // EditMode: MPB avoids renderer.materials clones on imported assets.
                    var block=new MaterialPropertyBlock();
                    r.GetPropertyBlock(block);
                    block.SetColor("_BaseColor",ice);
                    block.SetColor("_Color",ice);
                    block.SetFloat("_Smoothness",.85f);
                    r.SetPropertyBlock(block);
                }
            }
        }

        /// <summary>Resources path for authored damage_* ashlar FBX (null if kind unmapped).</summary>
        public static string DamageKitResourcePath(string kind){
            if(string.IsNullOrEmpty(kind))return null;
            kind=kind.Trim().ToLowerInvariant();
            // Dedicated FBX stems that must not collapse to PlanKey aliases (wall/arcade/column).
            if(kind=="wing_wall")return "Destruction/DamageKits/damage_wing_wall";
            if(kind=="observatory_gate")return "Destruction/DamageKits/damage_observatory_gate";
            if(kind=="astral_buttress")return "Destruction/DamageKits/damage_astral_buttress";
            if(kind=="glacier_buttress")return "Destruction/DamageKits/damage_glacier_buttress";
            var key=PlanKeyFor(kind);
            return key==null?null:"Destruction/DamageKits/damage_"+key;
        }

        /// <summary>Hero factory stem under Resources/Destruction/Factory (null if unmapped).</summary>
        public static string FactoryStemFor(string kind){
            if(string.IsNullOrEmpty(kind))return null;
            kind=kind.Trim().ToLowerInvariant();
            return kind switch{
                "wall" or "parapet"=>"wall_stone_42",
                "curtain"=>"curtain_77",
                "wood" or "wall_wood"=>"wall_wood_07",
                "tower"=>"wizard_tower_99",
                "column" or "pillar" or "basalt" or "icepillar"=>"pillar_11",
                "bridge"=>"bridge_21",
                "house"=>"house_55",
                "glass"=>"glass_03",
                "crystal"=>"crystal_301",
                "ruin" or "ruins"=>"ruins_88",
                "gate" or "arcade"=>"gate_33",
                "door"=>"door_05",
                "window"=>"window_08",
                "stairs"=>"stairs_14",
                "foundation" or "beam" or "floor" or "roof"=>kind=="foundation"?"foundation_02":kind=="beam"?"beam_17":kind=="floor"?"floor_27":"roof_19",
                "shrine" or "reliquary"=>"house_55",
                "ice" or "icewall"=>"pillar_11",
                "tree"=>"tree_201",
                "bigtree"=>"bigtree_202",
                "statue"=>"statue_303",
                "obelisk"=>"obelisk_404",
                "astral_buttress"=>"astral_buttress_501",
                "glacier_buttress"=>"glacier_buttress_502",
                "glacier_portal"=>"glacier_portal_511",
                "volcano_portal"=>"volcano_portal_512",
                "sanctuary_portal"=>"sanctuary_portal_513",
                "sky_winch"=>"sky_winch_521",
                "sanctuary_brazier"=>"sanctuary_brazier_531",
                _=>null
            };
        }

        /// <summary>
        /// Instantiate Resources damage_* FBX and fit Block_* ashlar into the envelope.
        /// Names stay Block_DamageLower_* so server KitLayouts ids match without centers.
        /// </summary>
        static int TrySpawnFromDamageKit(Transform visualRoot,string kind,Bounds world,int maxChunks){
            var path=DamageKitResourcePath(kind);
            if(path==null||world.size.sqrMagnitude<.01f)return 0;
            var prefab=Resources.Load<GameObject>(path);
            if(!prefab)return 0;
            var temp=UnityEngine.Object.Instantiate(prefab);
            temp.name="damage_kit_tmp";
            temp.transform.position=Vector3.zero;
            temp.transform.rotation=Quaternion.identity;
            temp.transform.localScale=Vector3.one;
            int n=AdoptDamageKitBlocks(visualRoot,temp.transform,world,maxChunks);
            DestroyTemp(temp);
            return n;
        }

        /// <summary>
        /// Factory Buildings FBX from Resources (true generated ashlar) fitted into the envelope.
        /// Used when DamageKits are missing; KitLayouts remain the next fallback for AABB cubes.
        /// </summary>
        static int TrySpawnFromFactoryBuilding(Transform visualRoot,string kind,Bounds world,int maxChunks){
            var stem=FactoryStemFor(kind);
            if(stem==null||world.size.sqrMagnitude<.01f)return 0;
            var prefab=Resources.Load<GameObject>("Destruction/Factory/"+stem);
            if(!prefab)return 0;
            var temp=UnityEngine.Object.Instantiate(prefab);
            temp.name="factory_building_tmp";
            temp.transform.position=Vector3.zero;
            temp.transform.rotation=Quaternion.identity;
            temp.transform.localScale=Vector3.one;
            // Same structural filter as server layoutFromFactory (skip structural:false shells/infill).
            var structural=LoadFactoryStructuralNames(stem);
            // PreferFactory ashlar must never silent-clip — expand budget to full structural set.
            if(PreferFactoryOverDamageKit(kind)&&structural!=null&&structural.Count>maxChunks)
                maxChunks=structural.Count;
            int n=AdoptDamageKitBlocks(visualRoot,temp.transform,world,maxChunks,structural);
            DestroyTemp(temp);
            return n;
        }

        static void DestroyTemp(UnityEngine.Object obj){
            if(!obj)return;
            if(Application.isPlaying)UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        /// <summary>Structural Block_* names from Resources Factory hier.manifest (null = adopt all Block_*).</summary>
        public static System.Collections.Generic.HashSet<string> LoadFactoryStructuralNames(string stem){
            if(string.IsNullOrEmpty(stem))return null;
            var man=Resources.Load<TextAsset>("Destruction/Factory/"+stem+".hier.manifest")
                     ??Resources.Load<TextAsset>("Destruction/Factory/"+stem+".manifest");
            if(!man||string.IsNullOrEmpty(man.text))return null;
            if(!DestructibleManifest.TryParse(man.text,out var parsed)||parsed?.chunks==null)return null;
            // Mirror server layoutFromSource / HierarchyManifestBinder: drop only structural===false.
            // Structural shells (expanded/shell with structural true) stay in the predict set.
            var names=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<parsed.chunks.Count;i++){
                var c=parsed.chunks[i];
                if(c==null||c.structural==false)continue;
                var n=(c.name??c.id??"").Trim();
                if(!string.IsNullOrEmpty(n))names.Add(n);
            }
            return names.Count>0?names:null;
        }

        /// <summary>
        /// Fit an already-instantiated damage kit under visualRoot into world envelope.
        /// Public for EditMode tests with synthetic Block_* hierarchies.
        /// </summary>
        public static int AdoptDamageKitBlocks(Transform visualRoot,Transform kitRoot,Bounds world,int maxChunks)=>
            AdoptDamageKitBlocks(visualRoot,kitRoot,world,maxChunks,null);

        public static int AdoptDamageKitBlocks(
            Transform visualRoot,Transform kitRoot,Bounds world,int maxChunks,
            System.Collections.Generic.HashSet<string> structuralOnly
        ){
            if(!visualRoot||!kitRoot||world.size.sqrMagnitude<.01f)return 0;
            var blocks=new System.Collections.Generic.List<Transform>(64);
            CollectBlockTransforms(kitRoot,blocks);
            if(structuralOnly!=null&&structuralOnly.Count>0){
                blocks.RemoveAll(t=>!t||!structuralOnly.Contains(t.name));
            }
            if(blocks.Count<4)return 0;

            Bounds kitBounds=default;
            bool any=false;
            for(int i=0;i<blocks.Count;i++){
                var t=blocks[i];
                if(!t)continue;
                var r=t.GetComponent<Renderer>();
                if(r&&r.enabled){
                    if(!any){kitBounds=r.bounds;any=true;}
                    else kitBounds.Encapsulate(r.bounds);
                    continue;
                }
                // Primitive / mesh-less: use transform position as a point sample.
                var p=t.position;
                if(!any){kitBounds=new Bounds(p,Vector3.one*.2f);any=true;}
                else kitBounds.Encapsulate(p);
            }
            if(!any||kitBounds.size.sqrMagnitude<.0001f)return 0;

            var host=new GameObject("RuntimeChunks_KitFbx");
            host.transform.SetParent(visualRoot,false);
            host.transform.position=world.center;
            host.transform.rotation=Quaternion.identity;
            host.transform.localScale=Vector3.one;

            Vector3 scale=new Vector3(
                world.size.x/Mathf.Max(.001f,kitBounds.size.x),
                world.size.y/Mathf.Max(.001f,kitBounds.size.y),
                world.size.z/Mathf.Max(.001f,kitBounds.size.z));

            int adopted=0;
            // Prefer foundations first when truncating under budget — name-sort alone dropped
            // Block_RuinBase_004+ on walls (53>48) and left crowns without anchors.
            blocks.Sort((a,b)=>{
                int pa=AdoptPriority(a?a.name:""),pb=AdoptPriority(b?b.name:"");
                if(pa!=pb)return pa.CompareTo(pb);
                return string.CompareOrdinal(a?a.name:"",b?b.name:"");
            });
            for(int i=0;i<blocks.Count&&adopted<maxChunks;i++){
                var t=blocks[i];
                if(!t)continue;
                // World offset from kit center → scaled → host local.
                Vector3 worldOffset=t.position-kitBounds.center;
                Vector3 local=new Vector3(worldOffset.x*scale.x,worldOffset.y*scale.y,worldOffset.z*scale.z);
                t.SetParent(host.transform,false);
                t.localPosition=local;
                t.localRotation=Quaternion.identity;
                var ls=t.localScale;
                t.localScale=new Vector3(
                    Mathf.Max(.05f,Mathf.Abs(ls.x)*scale.x),
                    Mathf.Max(.05f,Mathf.Abs(ls.y)*scale.y),
                    Mathf.Max(.05f,Mathf.Abs(ls.z)*scale.z));
                EnsureGameplayCollider(t);
                adopted++;
            }
            // Drop unused leftovers still under kitRoot.
            return adopted;
        }

        static void CollectBlockTransforms(Transform root,System.Collections.Generic.List<Transform> into){
            if(!root)return;
            var all=root.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<all.Length;i++){
                var n=all[i].name;
                if(n.StartsWith("Block_")||n.StartsWith("Chunk_"))into.Add(all[i]);
            }
        }

        /// <summary>0=anchors, 1=lower, 2=middle, 3=top/other — lower values adopted first under budget.</summary>
        static int AdoptPriority(string name){
            if(string.IsNullOrEmpty(name))return 5;
            if(name.IndexOf("RuinBase",System.StringComparison.OrdinalIgnoreCase)>=0
               ||name.IndexOf("Foundation",System.StringComparison.OrdinalIgnoreCase)>=0)
                return 0;
            if(name.IndexOf("DamageLower",System.StringComparison.OrdinalIgnoreCase)>=0)return 1;
            if(name.IndexOf("DamageMiddle",System.StringComparison.OrdinalIgnoreCase)>=0)return 2;
            if(name.IndexOf("DamageTop",System.StringComparison.OrdinalIgnoreCase)>=0)return 3;
            return 4;
        }

        static void EnsureGameplayCollider(Transform t){
            if(!t||t.GetComponent<Collider>())return;
            var mf=t.GetComponent<MeshFilter>();
            if(mf&&mf.sharedMesh){
                var mc=t.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh=mf.sharedMesh;mc.convex=true;
            }else t.gameObject.AddComponent<BoxCollider>();
        }

        /// <summary>Mirrors server destructionChunks.destructibleEnvelope (Y-up world).</summary>
        public static Bounds EnvelopeFromSpec(StructureSpec sd){
            if(sd==null)return new Bounds();
            float y0=sd.y;
            string kind=sd.kind??"";
            if(sd.shape=="cyl"){
                float r=Mathf.Max(.2f,sd.r);
                float h=Mathf.Max(.5f,sd.h);
                float cy=y0+h*.5f;
                if(kind=="tree"||kind=="bigtree"){
                    h=Mathf.Max(.8f,sd.h*.42f);
                    r=Mathf.Max(.15f,(sd.r>0?sd.r:.35f)*(kind=="bigtree"?1.1f:.95f));
                    cy=y0+h*.5f;
                }
                return new Bounds(new Vector3(sd.x,cy,sd.z),new Vector3(r*2f,h,r*2f));
            }
            float w=Mathf.Max(.4f,sd.w);
            float d=Mathf.Max(.4f,sd.d);
            float hh=Mathf.Max(.5f,sd.h);
            float cyy=y0+hh*.5f;
            if(kind=="statue"){
                hh=Mathf.Max(.8f,sd.h*.75f);
                w*=.7f;d*=.7f;
                cyy=y0+hh*.5f;
            }
            return new Bounds(new Vector3(sd.x,cyy,sd.z),new Vector3(w,hh,d));
        }

        static Bounds DestructibleVisualBounds(Bounds world,string kind){
            if(kind=="tree"||kind=="bigtree"){
                float trunkH=Mathf.Max(.8f,world.size.y*.42f);
                float r=Mathf.Min(world.size.x,world.size.z)*.22f;
                var c=new Vector3(world.center.x,world.min.y+trunkH*.5f,world.center.z);
                return new Bounds(c,new Vector3(Mathf.Max(.3f,r*2f),trunkH,Mathf.Max(.3f,r*2f)));
            }
            if(kind=="statue"){
                float bodyH=Mathf.Max(.8f,world.size.y*.75f);
                var c=new Vector3(world.center.x,world.min.y+bodyH*.5f,world.center.z);
                return new Bounds(c,new Vector3(world.size.x*.7f,bodyH,world.size.z*.7f));
            }
            return world;
        }

        static int CountBlocks(Transform visualRoot){
            int authored=0;
            var existing=visualRoot.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<existing.Length;i++){
                var n=existing[i].name;
                if(n.StartsWith("Block_")||n.StartsWith("Chunk_"))authored++;
            }
            return authored;
        }

        static void HideMonolith(Renderer[] renderers){
            for(int i=0;i<renderers.Length;i++){
                var r=renderers[i];
                if(!r)continue;
                var n=r.name;
                if(n.StartsWith("Block_")||n.StartsWith("Chunk_")||n.StartsWith("Ruin"))continue;
                r.enabled=false;
            }
        }

        static Material PickMaterial(Renderer[] renderers,string kind){
            for(int i=0;i<renderers.Length;i++){
                if(renderers[i]&&renderers[i].sharedMaterial)return renderers[i].sharedMaterial;
            }
            return FallbackMaterial(kind);
        }

        /// <summary>Map StructureSpec.kind / material kind → Resources plan stem.</summary>
        public static string PlanKeyFor(string kind){
            if(string.IsNullOrEmpty(kind))return null;
            kind=kind.Trim().ToLowerInvariant();
            return kind switch{
                "stone"=>"wall",
                "wood"=>"tree",
                "column" or "basalt" or "icepillar" or "wall" or "parapet" or "arcade"
                    or "curtain" or "bridge" or "footprint" or "house" or "ruin" or "shrine" or "reliquary"
                    or "tower" or "boulder" or "crystal"
                    or "tree" or "bigtree" or "statue" or "obelisk"
                    or "astral_buttress" or "glacier_buttress"
                    or "glacier_portal" or "volcano_portal" or "sanctuary_portal"
                    or "sky_winch" or "sanctuary_brazier"=>kind,
                // Citadel wings/gates: KitLayout bonds from wall/arcade; DamageKits keep dedicated FBX.
                "wing_wall"=>"wall",
                "observatory_gate"=>"arcade",
                "pillar"=>"column",
                "glass"=>"crystal",
                "ice" or "icewall"=>"icepillar",
                _=>null
            };
        }

        static int TrySpawnFromKitLayout(Transform visualRoot,string kind,Bounds world,Material mat,int maxChunks)=>
            TrySpawnFromLayoutAsset(visualRoot,kind,world,mat,maxChunks,"Destruction/KitLayouts/","Kit",true);

        static int TrySpawnFromPlan(Transform visualRoot,string kind,Bounds world,Material mat,int maxChunks)=>
            TrySpawnFromLayoutAsset(visualRoot,kind,world,mat,maxChunks,"Destruction/Plans/","Plan",false);

        static int TrySpawnFromLayoutAsset(
            Transform visualRoot,string kind,Bounds world,Material mat,int maxChunks,
            string resourcesPrefix,string hostTag,bool preserveNames){
            var key=PlanKeyFor(kind);
            if(key==null)return 0;
            var ta=Resources.Load<TextAsset>(resourcesPrefix+key);
            if(!ta||string.IsNullOrEmpty(ta.text))return 0;
            RuntimePlan plan=null;
            try{plan=DestructionJson.FromJson<RuntimePlan>(ta.text);}
            catch{return 0;}
            if(plan?.chunks==null||plan.chunks.Length<4)return 0;

            // Factory center = [x, y, z] with z vertical (Blender); map → Unity Y-up.
            float minX=float.PositiveInfinity,minY=float.PositiveInfinity,minZ=float.PositiveInfinity;
            float maxX=float.NegativeInfinity,maxY=float.NegativeInfinity,maxZ=float.NegativeInfinity;
            int usable=0;
            for(int i=0;i<plan.chunks.Length&&usable<maxChunks;i++){
                var c=plan.chunks[i];
                var center=c?.CenterArr;var size=c?.SizeArr;
                if(center==null||center.Length<3||size==null||size.Length<3)continue;
                if(Mathf.Approximately(center[0],0)&&Mathf.Approximately(center[1],0)&&Mathf.Approximately(center[2],0)
                   &&Mathf.Approximately(size[0],0)&&Mathf.Approximately(size[1],0)&&Mathf.Approximately(size[2],0))
                    continue;
                usable++;
                float cx=center[0],cy=center[2],cz=center[1];
                float sx=size[0],sy=size[2],sz=size[1];
                minX=Mathf.Min(minX,cx-sx*.5f);maxX=Mathf.Max(maxX,cx+sx*.5f);
                minY=Mathf.Min(minY,cy-sy*.5f);maxY=Mathf.Max(maxY,cy+sy*.5f);
                minZ=Mathf.Min(minZ,cz-sz*.5f);maxZ=Mathf.Max(maxZ,cz+sz*.5f);
            }
            if(usable<4||float.IsInfinity(minX))return 0;
            Vector3 planSize=new Vector3(Mathf.Max(.01f,maxX-minX),Mathf.Max(.01f,maxY-minY),Mathf.Max(.01f,maxZ-minZ));
            Vector3 planMin=new Vector3(minX,minY,minZ);
            Vector3 scale=new Vector3(
                world.size.x/planSize.x,
                world.size.y/planSize.y,
                world.size.z/planSize.z);

            var host=new GameObject("RuntimeChunks_"+hostTag+"_"+key);
            host.transform.SetParent(visualRoot,false);
            host.transform.position=world.min;

            const float mortar=.035f;
            int id=0;
            for(int i=0;i<plan.chunks.Length&&id<maxChunks;i++){
                var c=plan.chunks[i];
                var center=c?.CenterArr;var size=c?.SizeArr;
                if(center==null||center.Length<3||size==null||size.Length<3)continue;
                if(Mathf.Approximately(size[0],0)&&Mathf.Approximately(size[1],0)&&Mathf.Approximately(size[2],0))continue;
                float cx=center[0],cy=center[2],cz=center[1];
                float sx=size[0],sy=size[2],sz=size[1];
                Vector3 local=new Vector3(
                    (cx-planMin.x)*scale.x,
                    (cy-planMin.y)*scale.y,
                    (cz-planMin.z)*scale.z);
                Vector3 scaleCell=new Vector3(
                    Mathf.Max(.05f,sx*scale.x*(1f-mortar)),
                    Mathf.Max(.05f,sy*scale.y*(1f-mortar*.6f)),
                    Mathf.Max(.05f,sz*scale.z*(1f-mortar)));
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                string fallback=$"Block_Damage_{id:000}";
                string raw=!string.IsNullOrEmpty(c.name)?c.name:(!string.IsNullOrEmpty(c.id)?c.id:fallback);
                go.name=preserveNames&&raw.StartsWith("Block_")?raw:fallback;
                go.transform.SetParent(host.transform,false);
                go.transform.localPosition=local;
                go.transform.localScale=scaleCell;
                var mr=go.GetComponent<MeshRenderer>();
                if(mr)mr.sharedMaterial=mat;
                id++;
            }
            return id;
        }

        static int SpawnGrid(Transform visualRoot,string kind,Bounds world,Material mat,float cell,int maxChunks){
            cell=Mathf.Clamp(cell,.28f,1.2f);
            if(kind=="wood")cell=Mathf.Clamp(cell*1.15f,.35f,1.3f);
            if(kind=="crystal"||kind=="glass")cell=Mathf.Clamp(cell*.85f,.25f,1f);
            if(kind=="ice")cell=Mathf.Clamp(cell*.9f,.28f,1.1f);

            Vector3 size=world.size;
            bool pillarLike=size.y>size.x*1.6f&&size.y>size.z*1.6f;
            bool wallLike=size.x>size.z*1.8f||size.z>size.x*1.8f;
            int nx,ny,nz;
            if(pillarLike){
                nx=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(size.x,size.z)/Mathf.Max(cell,.4f)),1,3);
                nz=nx;
                ny=Mathf.Clamp(Mathf.CeilToInt(size.y/(cell*.85f)),3,12);
            }else if(wallLike){
                float along=size.x>=size.z?size.x:size.z;
                float thick=size.x>=size.z?size.z:size.x;
                int nAlong=Mathf.Clamp(Mathf.CeilToInt(along/cell),2,10);
                int nThick=Mathf.Clamp(Mathf.CeilToInt(thick/Mathf.Max(cell*.7f,.25f)),1,3);
                ny=Mathf.Clamp(Mathf.CeilToInt(size.y/(cell*.75f)),2,10);
                if(size.x>=size.z){nx=nAlong;nz=nThick;}
                else{nx=nThick;nz=nAlong;}
            }else{
                nx=Mathf.Clamp(Mathf.CeilToInt(size.x/cell),1,8);
                ny=Mathf.Clamp(Mathf.CeilToInt(size.y/cell),1,10);
                nz=Mathf.Clamp(Mathf.CeilToInt(size.z/cell),1,8);
            }
            while(nx*ny*nz>maxChunks){
                if(ny>=nx&&ny>=nz&&ny>1)ny--;
                else if(nx>=nz&&nx>1)nx--;
                else if(nz>1)nz--;
                else break;
            }
            Vector3 step=new Vector3(size.x/nx,size.y/ny,size.z/nz);
            var host=new GameObject("RuntimeChunks_"+kind);
            host.transform.SetParent(visualRoot,false);
            // World-space host at envelope min so Block_Damage_* names/order match server grid.
            host.transform.position=world.min;
            host.transform.rotation=Quaternion.identity;
            host.transform.localScale=Vector3.one;
            int id=0;
            const float mortar=.04f;
            bool runningBond=wallLike&&nx>=3;
            for(int y=0;y<ny;y++){
                float xOff=runningBond&&(y%2==1)?step.x*.5f:0f;
                int xCount=nx;
                if(runningBond&&y%2==1&&nx>1)xCount=nx-1;
                for(int z=0;z<nz;z++)
                for(int x=0;x<xCount;x++){
                    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name=$"Block_Damage_{id:000}";
                    go.transform.SetParent(host.transform,false);
                    go.transform.localPosition=new Vector3((x+.5f)*step.x+xOff,(y+.5f)*step.y,(z+.5f)*step.z);
                    float jx=((id*37)%7)*.004f;
                    float jy=((id*53)%5)*.003f;
                    float jz=((id*19)%7)*.004f;
                    float sx=step.x*(1f-mortar)+jx;
                    if(runningBond&&(x==0||x==xCount-1))sx*=1.04f;
                    go.transform.localScale=new Vector3(sx,step.y*(1f-mortar*.6f)+jy,step.z*(1f-mortar)+jz);
                    var mr=go.GetComponent<MeshRenderer>();
                    if(mr){
                        mr.sharedMaterial=mat;
                        if((x+y+z)%3==0&&mr.sharedMaterial){
                            var inst=new Material(mr.sharedMaterial);
                            if(inst.HasProperty("_BaseColor")){
                                var c=inst.GetColor("_BaseColor");
                                inst.SetColor("_BaseColor",c*new Color(.92f,.9f,.88f,1f));
                            }
                            mr.sharedMaterial=inst;
                        }
                    }
                    id++;
                }
            }
            return id;
        }

        static Material FallbackMaterial(string kind){
            var sh=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
            var m=new Material(sh);
            m.name="RuntimeChunk_"+kind;
            var k=(kind??"").Trim().ToLowerInvariant();
            Color c=k switch{
                "wood"=>new Color(.42f,.3f,.18f),
                "ice" or "icewall" or "icepillar"=>new Color(.62f,.82f,.92f,.72f),
                "crystal"=>new Color(.25f,.55f,.52f),
                "glass"=>new Color(.7f,.82f,.85f),
                _=>new Color(.57f,.52f,.47f)
            };
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
            else m.color=c;
            if(IsIceKind(k)&&m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.85f);
            return m;
        }
    }
}
