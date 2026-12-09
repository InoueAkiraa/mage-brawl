using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using BrawlArcano.Destruction;

namespace BrawlArcano.EditorTools {
    /// <summary>Creates Sandbox/DestructionLaboratory scene populated with generated prefabs/FBX.</summary>
    public static class DestructionLabBuilder {
        const string ScenePath="Assets/BrawlArcano/Sandbox/DestructionLaboratory.unity";
        const string Gen="Assets/BrawlArcano/Art/Generated/Buildings";

        [MenuItem("Brawl Arcano/Destruction/Create / Refresh Laboratory Scene")]
        public static void Build(){
            Directory.CreateDirectory(Path.Combine(Application.dataPath,"BrawlArcano/Sandbox"));
            var scene=EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects,NewSceneMode.Single);
            var labGo=new GameObject("DestructionLaboratory");
            var lab=labGo.AddComponent<DestructionLaboratory>();
            labGo.AddComponent<StructureDestructibleBootstrap>();
            labGo.AddComponent<StructureDestructionAudit>();
            // Disable auto-populate when FBX props are placed below.
            var auto=labGo.AddComponent<DestructionLabAutoPopulate>();
            var so=new SerializedObject(auto);
            so.FindProperty("populateIfEmpty").boolValue=false;
            so.ApplyModifiedPropertiesWithoutUndo();

            Place("WallStone",$"{Gen}/wall_stone_42.fbx",new Vector3(-6,0,0));
            Place("WallWood",$"{Gen}/wall_wood_07.fbx",new Vector3(-1,0,0));
            Place("Pillar",$"{Gen}/pillar_11.fbx",new Vector3(3,0,0));
            Place("Tower",$"{Gen}/wizard_tower_99.fbx",new Vector3(8,0,4));
            Place("Bridge",$"{Gen}/bridge_21.fbx",new Vector3(-4,0,8));
            Place("House",$"{Gen}/house_55.fbx",new Vector3(10,0,-6));
            Place("Glass",$"{Gen}/glass_03.fbx",new Vector3(0,0,-4));
            Place("Gate",$"{Gen}/gate_33.fbx",new Vector3(-10,0,4));
            Place("Ruins",$"{Gen}/ruins_88.fbx",new Vector3(4,0,-10));
            Place("Curtain",$"{Gen}/curtain_77.fbx",new Vector3(0,0,14));
            Place("Door",$"{Gen}/door_05.fbx",new Vector3(-8,0,-2));
            Place("Window",$"{Gen}/window_08.fbx",new Vector3(-6,0,-2));
            Place("Foundation",$"{Gen}/foundation_02.fbx",new Vector3(8,0,-4));
            Place("Beam",$"{Gen}/beam_17.fbx",new Vector3(-10,1.2f,0));
            Place("Floor",$"{Gen}/floor_27.fbx",new Vector3(0,0,-10));
            Place("Roof",$"{Gen}/roof_19.fbx",new Vector3(6,2.5f,-8));
            Place("Stairs",$"{Gen}/stairs_14.fbx",new Vector3(-12,0,-6));
            // PreferFactory Factory stems (same bind order as arenas / AutoPopulate Lab*).
            Place("LabTree",$"{Gen}/tree_201.fbx",new Vector3(-14,0,6));
            Place("LabBigTree",$"{Gen}/bigtree_202.fbx",new Vector3(-16,0,10));
            Place("LabCrystal",$"{Gen}/crystal_301.fbx",new Vector3(12,0,6));
            Place("LabStatue",$"{Gen}/statue_303.fbx",new Vector3(2,0,12));
            Place("LabObelisk",$"{Gen}/obelisk_404.fbx",new Vector3(14,0,10));
            Place("LabAstralButtress",$"{Gen}/astral_buttress_501.fbx",new Vector3(-18,0,2));
            Place("LabGlacierButtress",$"{Gen}/glacier_buttress_502.fbx",new Vector3(-18,0,6));
            Place("LabGlacierPortal",$"{Gen}/glacier_portal_511.fbx",new Vector3(18,0,0));
            Place("LabVolcanoPortal",$"{Gen}/volcano_portal_512.fbx",new Vector3(18,0,6));
            Place("LabSanctuaryPortal",$"{Gen}/sanctuary_portal_513.fbx",new Vector3(18,0,12));
            Place("LabSkyWinch",$"{Gen}/sky_winch_521.fbx",new Vector3(-2,0,16));
            Place("LabSanctuaryBrazier",$"{Gen}/sanctuary_brazier_531.fbx",new Vector3(2,0,16));

            var cam=Camera.main;
            if(cam){cam.transform.position=new Vector3(0,8,-14);cam.transform.rotation=Quaternion.Euler(25,0,0);}
            var light=Object.FindFirstObjectByType<Light>();
            if(light){light.color=new Color(1f,.95f,.88f);light.intensity=1.1f;}

            EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"Laboratory saved → {ScenePath}. Click chunks and press Fire/click to ApplyImpact.");
        }

        static void Place(string name,string fbxPath,Vector3 pos){
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject go;
            if(model)go=PrefabUtility.InstantiatePrefab(model) as GameObject;
            else{
                go=new GameObject(name+" (missing FBX)");
                Debug.LogWarning("Missing "+fbxPath);
            }
            go.name=name;
            go.transform.position=pos;
            var building=go.GetComponent<DestructibleBuilding>()??go.AddComponent<DestructibleBuilding>();
            var stem=System.IO.Path.GetFileNameWithoutExtension(fbxPath);
            if(stem.StartsWith("damage_"))stem=stem.Substring("damage_".Length);
            building.MaterialProfile=DestructibleMaterialCatalog.Get(FactoryRuntimeSpawn.MaterialForStem(stem));
            if(!go.GetComponent<DestructionDebugDraw>())go.AddComponent<DestructionDebugDraw>();
            var manPath=HierarchyManifestBinder.ResolveManifestAssetPath(fbxPath)??fbxPath.Replace(".fbx",".manifest.json");
            var abs=Path.Combine(Directory.GetParent(Application.dataPath)!.FullName,manPath);
            if(File.Exists(abs)&&HierarchyManifestBinder.TryBind(go,File.ReadAllText(abs),building,out _)){
                // hierarchy-aware bind
            }else{
                var chunks=new System.Collections.Generic.List<Transform>();
                foreach(var t in go.GetComponentsInChildren<Transform>(true))
                    if(t.name.StartsWith("Block_")||t.name.StartsWith("Chunk_"))chunks.Add(t);
                if(File.Exists(abs)&&DestructibleManifest.TryParse(File.ReadAllText(abs),out var man)&&chunks.Count>0)
                    building.BindFromManifest(man,chunks.ToArray());
                else if(chunks.Count>0)building.BindChunks(chunks.ToArray());
                else building.BindFromChildren(name,0);
            }
        }
    }
}
