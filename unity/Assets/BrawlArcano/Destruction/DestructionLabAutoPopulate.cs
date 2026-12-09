using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// When the laboratory scene has no pre-placed DestructibleBuilding children,
    /// spawn a minimal A–M harness from primitives (no Editor menu / FBX import required).
    /// DestructionLabBuilder still creates the rich FBX scene when a licensed Editor is available.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DestructionLabAutoPopulate : MonoBehaviour {
        [SerializeField] bool populateIfEmpty=true;

        void Awake(){
            if(!populateIfEmpty)return;
            if(FindObjectsByType<DestructibleBuilding>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Length>0)return;
            BuildMinimalHarness();
            var lab=GetComponent<DestructionLaboratory>()??gameObject.AddComponent<DestructionLaboratory>();
            _=lab;
        }

        /// <summary>LabGround Plane with MeshCollider — required for PhysX tip/debris (D/E/F).</summary>
        public static bool EnsureLabGround(){
            var existing=GameObject.Find("LabGround");
            if(existing){
                var col=existing.GetComponent<Collider>();
                if(col&&col.enabled)return true;
                if(Application.isPlaying)Object.Destroy(existing);
                else Object.DestroyImmediate(existing);
            }
            var ground=GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name="LabGround";
            ground.transform.position=Vector3.zero;
            ground.transform.localScale=new Vector3(8,1,8);
            ground.isStatic=true;
            return ground.GetComponent<Collider>()!=null;
        }

        /// <summary>2×2 footprint beside LabHouse for suite D tip + F tower→house.</summary>
        public static bool EnsureTipTower(){
            if(GameObject.Find("LabTipTower"))return true;
            var houseGo=GameObject.Find("LabHouse")??GameObject.Find("house_55");
            Vector3 tipPos=houseGo
                ?houseGo.transform.position+new Vector3(3.6f,0f,.2f)
                :new Vector3(16f,0f,4f);
            if(KitLayoutHarness.TrySpawn("footprint",tipPos,out _,out _,"LabTipTower","stone"))return true;
            PlaceTower("LabTipTower",tipPos,4);
            return GameObject.Find("LabTipTower")!=null;
        }

        /// <summary>Fresh height-6 pillar for suite E (LabPillar may already be damaged by letter C).</summary>
        public static void EnsureFreshCollapsePillar(){
            var stale=GameObject.Find("LabPillarE");
            if(stale){
                if(Application.isPlaying)Object.Destroy(stale);
                else Object.DestroyImmediate(stale);
            }
            PlacePillar("LabPillarE",new Vector3(-6f,0,8f),6);
        }

        public static void BuildMinimalHarness(){
            // Keep MeshCollider — PhysX tip/debris (suite D/E/F) need a floor; probes sit above y≈1.
            EnsureLabGround();

            // Prefer factory Resources heroes (true ashlar/FBX) when synced; else primitive grid.
            int factory=FactoryRuntimeSpawn.SpawnLabHeroes(new Vector3(-12f,0,-4f),7f);
            if(factory<=0){
                PlaceWall("LabWall",new Vector3(-4,0,0),5,3);
                PlacePillar("LabPillar",new Vector3(2,0,0),6);
                PlaceTower("LabTower",new Vector3(6,0,3),4);
                PlaceWall("LabBridgeDeck",new Vector3(-2,0,6),6,2);
                PlaceWall("LabIceWall",new Vector3(10,0,0),5,3,"ice");
                // Suite G/H/I props when Factory FBX import is unavailable (first licensed Library boot).
                PlaceWall("LabWallWood",new Vector3(-8,0,2),4,3,"wood");
                PlaceWall("LabGlass",new Vector3(8,0,2),4,2,"glass");
                PlaceHouseWithDoor("LabHouse",new Vector3(0,0,-8));
                PlaceWall("LabBeam",new Vector3(-10,1.2f,0),3,1,"wood");
                PlaceWall("LabRoof",new Vector3(6,2f,-6),4,1,"wood");
                PlaceWall("LabFloor",new Vector3(0,0,-10),4,1,"wood");
            }else{
                // Stable named aliases for Laboratory acceptance suite T key.
                AliasIfPresent("wall_stone_42","LabWall");
                AliasIfPresent("pillar_11","LabPillar");
                AliasIfPresent("wizard_tower_99","LabTower");
                AliasIfPresent("bridge_21","LabBridgeDeck");
                AliasIfPresent("wall_wood_07","LabWallWood");
                AliasIfPresent("glass_03","LabGlass");
                AliasIfPresent("house_55","LabHouse");
                AliasIfPresent("gate_33","LabGate");
                AliasIfPresent("ruins_88","LabRuins");
                AliasIfPresent("curtain_77","LabCurtain");
                AliasIfPresent("door_05","LabDoor");
                AliasIfPresent("window_08","LabWindow");
                AliasIfPresent("stairs_14","LabStairs");
                AliasIfPresent("foundation_02","LabFoundation");
                AliasIfPresent("beam_17","LabBeam");
                AliasIfPresent("roof_19","LabRoof");
                AliasIfPresent("floor_27","LabFloor");
                AliasIfPresent("tree_201","LabTree");
                AliasIfPresent("bigtree_202","LabBigTree");
                AliasIfPresent("statue_303","LabStatue");
                AliasIfPresent("obelisk_404","LabObelisk");
                AliasIfPresent("crystal_301","LabCrystal");
                AliasIfPresent("astral_buttress_501","LabAstralButtress");
                AliasIfPresent("glacier_buttress_502","LabGlacierButtress");
                AliasIfPresent("glacier_portal_511","LabGlacierPortal");
                AliasIfPresent("volcano_portal_512","LabVolcanoPortal");
                AliasIfPresent("sanctuary_portal_513","LabSanctuaryPortal");
                AliasIfPresent("sky_winch_521","LabSkyWinch");
                AliasIfPresent("sanctuary_brazier_531","LabSanctuaryBrazier");
                // No icepillar_01 in Factory heroes — always place a tinted ice ashlar wall for suite T.
                if(!GameObject.Find("LabIceWall"))PlaceWall("LabIceWall",new Vector3(14,0,-4f),5,3,"ice");
            }

            // Dedicated 2×2 footprint for Lab/PhysX suite D tip + suite F tower→house chain.
            EnsureTipTower();

            // Magic×material probes for Lab suite G + PreferFactory biome ashlar (KitLayout fallback).
            if(!GameObject.Find("LabTree")&&!GameObject.Find("Tree")&&!GameObject.Find("tree_201"))
                KitLayoutHarness.TrySpawn("tree",new Vector3(-14f,0,6f),out _,out _,"LabTree","wood");
            if(!GameObject.Find("LabBigTree")&&!GameObject.Find("BigTree")&&!GameObject.Find("bigtree_202"))
                KitLayoutHarness.TrySpawn("bigtree",new Vector3(-16f,0,10f),out _,out _,"LabBigTree","wood");
            if(!GameObject.Find("LabCrystal")&&!GameObject.Find("Crystal")&&!GameObject.Find("crystal_301"))
                KitLayoutHarness.TrySpawn("crystal",new Vector3(12f,0,6f),out _,out _,"LabCrystal","crystal");
            if(!GameObject.Find("LabStatue")&&!GameObject.Find("Statue")&&!GameObject.Find("statue_303"))
                KitLayoutHarness.TrySpawn("statue",new Vector3(2f,0,12f),out _,out _,"LabStatue","stone");
            if(!GameObject.Find("LabObelisk")&&!GameObject.Find("Obelisk")&&!GameObject.Find("obelisk_404"))
                KitLayoutHarness.TrySpawn("obelisk",new Vector3(14f,0,10f),out _,out _,"LabObelisk","stone");
            if(!GameObject.Find("LabAstralButtress")&&!GameObject.Find("astral_buttress_501"))
                KitLayoutHarness.TrySpawn("astral_buttress",new Vector3(-18f,0,2f),out _,out _,"LabAstralButtress","stone");
            if(!GameObject.Find("LabGlacierButtress")&&!GameObject.Find("glacier_buttress_502"))
                KitLayoutHarness.TrySpawn("glacier_buttress",new Vector3(-18f,0,6f),out _,out _,"LabGlacierButtress","ice");
            if(!GameObject.Find("LabGlacierPortal")&&!GameObject.Find("glacier_portal_511"))
                KitLayoutHarness.TrySpawn("glacier_portal",new Vector3(18f,0,0f),out _,out _,"LabGlacierPortal","ice");
            if(!GameObject.Find("LabVolcanoPortal")&&!GameObject.Find("volcano_portal_512"))
                KitLayoutHarness.TrySpawn("volcano_portal",new Vector3(18f,0,6f),out _,out _,"LabVolcanoPortal","stone");
            if(!GameObject.Find("LabSanctuaryPortal")&&!GameObject.Find("sanctuary_portal_513"))
                KitLayoutHarness.TrySpawn("sanctuary_portal",new Vector3(18f,0,12f),out _,out _,"LabSanctuaryPortal","stone");
            if(!GameObject.Find("LabSkyWinch")&&!GameObject.Find("sky_winch_521"))
                KitLayoutHarness.TrySpawn("sky_winch",new Vector3(-2f,0,16f),out _,out _,"LabSkyWinch","metal");
            if(!GameObject.Find("LabSanctuaryBrazier")&&!GameObject.Find("sanctuary_brazier_531"))
                KitLayoutHarness.TrySpawn("sanctuary_brazier",new Vector3(2f,0,16f),out _,out _,"LabSanctuaryBrazier","stone");

            if(!Camera.main){
                var camGo=new GameObject("LabCamera");
                var cam=camGo.AddComponent<Camera>();
                cam.tag="MainCamera";
                camGo.transform.position=new Vector3(0,10,-16);
                camGo.transform.rotation=Quaternion.Euler(28,0,0);
            }
            if(!Object.FindFirstObjectByType<Light>()){
                var lightGo=new GameObject("LabLight");
                var light=lightGo.AddComponent<Light>();
                light.type=LightType.Directional;
                light.color=new Color(1f,.95f,.88f);
                light.intensity=1.1f;
                lightGo.transform.rotation=Quaternion.Euler(50,-30,0);
            }
            if(!Object.FindFirstObjectByType<DestructionMetrics>()){
                var metrics=new GameObject("LabMetrics");
                metrics.AddComponent<DestructionMetrics>();
            }
            if(!Object.FindFirstObjectByType<DestructionLodController>()){
                var lod=new GameObject("LabLod");
                lod.AddComponent<DestructionLodController>();
            }
        }

        static void AliasIfPresent(string stem,string alias){
            var go=GameObject.Find(stem);
            if(go&&go.name!=alias)go.name=alias;
        }

        static void PlaceWall(string name,Vector3 pos,int cols,int rows,string material="stone"){
            // Prefer KitLayout ashlar+bonds (same topology as arena DamageKits) for PhysX suite A/B/F/G.
            string kitKind=material=="ice"?"icepillar":material=="wood"?"tree":material=="glass"?"crystal":"wall";
            if(KitLayoutHarness.TrySpawn(kitKind,pos,out _,out var kitRoot,name,material))return;

            var root=new GameObject(name);
            root.transform.position=pos;
            var building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get(material);
            var chunks=new Transform[cols*rows];
            int n=0;
            var ice=material=="ice";
            var iceTint=new Color(.62f,.82f,.92f,.72f);
            for(int row=0;row<rows;row++)
            for(int col=0;col<cols;col++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{n:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(col-(cols-1)*.5f,row+.5f,0);
                g.transform.localScale=new Vector3(.9f,.9f,.5f);
                if(ice){
                    var r=g.GetComponent<Renderer>();
                    if(r&&r.sharedMaterial){
                        var m=new Material(r.sharedMaterial);
                        if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",iceTint);
                        else m.color=iceTint;
                        r.sharedMaterial=m;
                    }
                }
                chunks[n++]=g.transform;
            }
            building.BindChunks(chunks);
            root.AddComponent<DestructionDebugDraw>();
        }

        static void PlacePillar(string name,Vector3 pos,int height){
            if(KitLayoutHarness.TrySpawn("column",pos,out _,out _,name,"stone"))return;
            var root=new GameObject(name);
            root.transform.position=pos;
            var building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
            var chunks=new Transform[height];
            for(int i=0;i<height;i++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{i:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(0,i+.5f,0);
                chunks[i]=g.transform;
            }
            building.BindChunks(chunks);
            root.AddComponent<DestructionDebugDraw>();
        }

        static void PlaceTower(string name,Vector3 pos,int floors){
            // PreferFactory tower ashlar first; footprint kit for asymmetric tip when tower kit missing.
            if(KitLayoutHarness.TrySpawn("tower",pos,out _,out _,name,"stone"))return;
            if(KitLayoutHarness.TrySpawn("footprint",pos,out _,out _,name,"stone"))return;
            var root=new GameObject(name);
            root.transform.position=pos;
            var building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
            var list=new System.Collections.Generic.List<Transform>();
            int id=0;
            for(int y=0;y<floors;y++)
            for(int x=0;x<2;x++)
            for(int z=0;z<2;z++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{id:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(x-.5f,y+.5f,z-.5f);
                g.transform.localScale=new Vector3(.9f,.9f,.9f);
                list.Add(g.transform);
                id++;
            }
            building.BindChunks(list.ToArray());
            root.AddComponent<DestructionDebugDraw>();
        }

        /// <summary>5×4 shell with center column door cavity (≥1.1×2.05 clear) for suite H.</summary>
        static void PlaceHouseWithDoor(string name,Vector3 pos){
            // Prefer KitLayout house (authored bonds + same door cavity) for PhysX suite H.
            if(KitLayoutHarness.TrySpawn("house",pos,out _,out _,name,"stone"))return;

            var root=new GameObject(name);
            root.transform.position=pos;
            var building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
            var list=new System.Collections.Generic.List<Transform>();
            int id=0;
            for(int y=0;y<4;y++)
            for(int x=0;x<5;x++){
                if(x==2&&y<3)continue; // door column
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{id:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(x-2f,y+.5f,0);
                g.transform.localScale=new Vector3(.95f,.95f,.4f);
                list.Add(g.transform);
                id++;
            }
            building.BindChunks(list.ToArray());
            root.AddComponent<DestructionDebugDraw>();
        }
    }
}
