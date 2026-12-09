using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using BrawlArcano.Destruction;

namespace BrawlArcano.EditorTools {
    /// <summary>Editor + CLI-friendly factory driver. Menu operations mirror generate_asset.py args.</summary>
    public static class DestructibleBuildingStudio {
        const string Menu="Brawl Arcano/Destruction/";
        static string RepoRoot{
            get{
                var data=Application.dataPath; // .../unity/Assets
                return Path.GetFullPath(Path.Combine(data,"..",".."));
            }
        }

        [MenuItem(Menu+"Generate/Stone Wall (seed 42)")]
        public static void GenerateStoneWall()=>RunFactory("stone_wall",42,"Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42");

        [MenuItem(Menu+"Generate/Wood Wall (seed 7)")]
        public static void GenerateWoodWall()=>RunFactory("wood_wall",7,"Assets/BrawlArcano/Art/Generated/Buildings/wall_wood_07");

        [MenuItem(Menu+"Generate/Pillar (seed 11)")]
        public static void GeneratePillar()=>RunFactory("pillar",11,"Assets/BrawlArcano/Art/Generated/Buildings/pillar_11");

        [MenuItem(Menu+"Generate/Wizard Tower (seed 99)")]
        public static void GenerateWizardTower()=>RunFactory("wizard_tower",99,"Assets/BrawlArcano/Art/Generated/Buildings/wizard_tower_99",4f,8f,4);

        [MenuItem(Menu+"Generate/Bridge (seed 21)")]
        public static void GenerateBridge()=>RunFactory("bridge",21,"Assets/BrawlArcano/Art/Generated/Buildings/bridge_21",8f,2.2f,1);

        [MenuItem(Menu+"Generate/Glass Panel (seed 3)")]
        public static void GenerateGlass()=>RunFactory("glass_panel",3,"Assets/BrawlArcano/Art/Generated/Buildings/glass_03");

        [MenuItem(Menu+"Generate/Medieval House (seed 55)")]
        public static void GenerateHouse()=>RunFactory("medieval_house",55,"Assets/BrawlArcano/Art/Generated/Buildings/house_55",5f,3.2f,2);

        [MenuItem(Menu+"Generate/Curtain Wall (seed 77)")]
        public static void GenerateCurtain()=>RunFactory("curtain_wall",77,"Assets/BrawlArcano/Art/Generated/Buildings/curtain_77");

        [MenuItem(Menu+"Generate/Ruins (seed 88)")]
        public static void GenerateRuins()=>RunFactory("ruins",88,"Assets/BrawlArcano/Art/Generated/Buildings/ruins_88");

        [MenuItem(Menu+"Generate/Gate (seed 33)")]
        public static void GenerateGate()=>RunFactory("gate",33,"Assets/BrawlArcano/Art/Generated/Buildings/gate_33");

        [MenuItem(Menu+"Generate/Stairs (seed 14)")]
        public static void GenerateStairs()=>RunFactory("stairs",14,"Assets/BrawlArcano/Art/Generated/Buildings/stairs_14");

        [MenuItem(Menu+"Generate/Door (seed 5)")]
        public static void GenerateDoor()=>RunFactory("door",5,"Assets/BrawlArcano/Art/Generated/Buildings/door_05");

        [MenuItem(Menu+"Generate/Window (seed 8)")]
        public static void GenerateWindow()=>RunFactory("window",8,"Assets/BrawlArcano/Art/Generated/Buildings/window_08");

        [MenuItem(Menu+"Generate/Foundation (seed 2)")]
        public static void GenerateFoundation()=>RunFactory("foundation",2,"Assets/BrawlArcano/Art/Generated/Buildings/foundation_02");

        [MenuItem(Menu+"Generate/Beam (seed 17)")]
        public static void GenerateBeam()=>RunFactory("beam",17,"Assets/BrawlArcano/Art/Generated/Buildings/beam_17");

        [MenuItem(Menu+"Generate/Roof (seed 19)")]
        public static void GenerateRoof()=>RunFactory("roof",19,"Assets/BrawlArcano/Art/Generated/Buildings/roof_19");

        [MenuItem(Menu+"Generate/Floor (seed 27)")]
        public static void GenerateFloor()=>RunFactory("floor",27,"Assets/BrawlArcano/Art/Generated/Buildings/floor_27");

        [MenuItem(Menu+"Generate From Natural Language (default prompt)")]
        public static void MenuGenerateFromNl(){
            // Custom prompts: Building Studio window or RunFromNaturalLanguage(request,true) for agents.
            const string request="torre de mago antiga, três andares, pedra irregular";
            int code=RunFromNaturalLanguage(request,true);
            EditorUtility.DisplayDialog("Asset Factory NL",
                code==0?"OK — ver Console / Generated/Buildings.\n(Prompt custom: Building Studio ou RunFromNaturalLanguage.)":$"Falhou exit={code}",
                "OK");
        }

        [MenuItem(Menu+"Bake Hierarchy L→L+1…")]
        public static void MenuBakeHierarchy(){
            var path=EditorUtility.OpenFilePanel("Factory manifest",Path.Combine(RepoRoot,"unity/Assets/BrawlArcano/Art/Generated/Buildings"),"json");
            if(string.IsNullOrEmpty(path))return;
            var root=RepoRoot.Replace('\\','/');
            var full=path.Replace('\\','/');
            string rel;
            if(full.StartsWith(root+"/unity/"))rel=full.Substring((root+"/unity/").Length);
            else if(full.StartsWith(root+"/"))rel=full.Substring(root.Length+1);
            else rel=full;
            int code=RunHierarchyBake(rel);
            EditorUtility.DisplayDialog("Bake hierarchy",code==0?"OK":$"Falhou exit={code}","OK");
        }

        [MenuItem(Menu+"Bind Selected To DestructibleBuilding")]
        public static void BindSelected(){
            foreach(var go in Selection.gameObjects){
                var adapter=go.GetComponent<ExistingAssetAdapter>()??go.AddComponent<ExistingAssetAdapter>();
                adapter.Bind();
                if(!go.GetComponent<DestructionDebugDraw>())go.AddComponent<DestructionDebugDraw>();
                EditorUtility.SetDirty(go);
            }
        }

        [MenuItem(Menu+"Batch Plan Only (cache)")]
        public static void MenuBatchPlan()=>RunBatchPlanOnly();

        /// <summary>Programmatic batch plan (incremental cache) for AI/agents.</summary>
        public static int RunBatchPlanOnly(){
            var root=RepoRoot;
            var py=Path.Combine(root,"tools","asset_factory","batch_generate.py");
            var outDir=Path.Combine(root,"unity","Assets","BrawlArcano","Art","Generated","Buildings");
            return RunPython(py,$"--plan-only --with-hierarchy --out-dir \"{outDir}\"");
        }

        /// <summary>Expand L2 modules into L3 shards beside a factory manifest.</summary>
        public static int RunHierarchyBake(string unityRelativeManifest,int maxChunks=16){
            var root=RepoRoot;
            var man=Path.Combine(root,"unity",unityRelativeManifest.Replace('\\','/'));
            var py=Path.Combine(root,"tools","asset_factory","bake_hierarchy.py");
            return RunPython(py,$"--manifest \"{man}\" --max-chunks {maxChunks}");
        }

        /// <summary>AI/agent NL entry — maps Portuguese/English request via nl_request.py then Blender generate.</summary>
        public static int RunFromNaturalLanguage(string request,bool blender=true){
            var root=RepoRoot;
            var py=Path.Combine(root,"tools","asset_factory","nl_request.py");
            var flag=blender?"--run-blender":"--run-plan";
            var escaped=request.Replace("\"","\\\"");
            int code=RunPython(py,$"\"{escaped}\" {flag}");
            if(code==0&&blender)SyncRuntimeResources();
            return code;
        }

        /// <summary>Lab-aligned stem: stone_wall→wall_stone_42, medieval_house→house_55, etc.</summary>
        public static string StemFor(string type,int seed){
            switch(type){
                case "stone_wall":return $"wall_stone_{seed:D2}";
                case "wood_wall":return $"wall_wood_{seed:D2}";
                case "glass_panel":return $"glass_{seed:D2}";
                case "medieval_house":return $"house_{seed:D2}";
                case "curtain_wall":return $"curtain_{seed:D2}";
                default:return $"{type}_{seed:D2}";
            }
        }

        static int RunPython(string script,string args){
            var root=RepoRoot;
            var psi=new ProcessStartInfo("python3",$"\"{script}\" {args}"){
                WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false
            };
            using var p=Process.Start(psi);
            var stdout=p.StandardOutput.ReadToEnd();
            var stderr=p.StandardError.ReadToEnd();
            p.WaitForExit();
            UnityEngine.Debug.Log($"[AssetFactory] python exit={p.ExitCode}\n{stdout}\n{stderr}");
            AssetDatabase.Refresh();
            return p.ExitCode;
        }

        /// <summary>Programmatic entry for AI/agents — same as menu.</summary>
        public static int RunFactory(string type,int seed,string unityRelativeStem,float width=4f,float height=2.8f,int floors=3,float thickness=.55f){
            var root=RepoRoot;
            var outStem=Path.Combine(root,"unity",unityRelativeStem.Replace('\\','/'));
            Directory.CreateDirectory(Path.GetDirectoryName(outStem)!);
            var py=Path.Combine(root,"tools","asset_factory","generate_asset.py");
            var blender=FindBlender();
            if(string.IsNullOrEmpty(blender)){
                UnityEngine.Debug.LogError("Blender not found. Install Blender 4.x or set BRAWL_BLENDER.");
                return 1;
            }
            var floorsArg=(type=="wizard_tower"||type=="medieval_house")?$" --floors {Mathf.Max(1,floors)}":"";
            var thickArg=$" --thickness {Mathf.Max(.05f,thickness)}";
            var args=$"--background --factory-startup --python \"{py}\" -- --type {type} --seed {seed} --width {width} --height {height}{thickArg}{floorsArg} --out \"{outStem}\"";
            var psi=new ProcessStartInfo(blender,args){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false};
            using var p=Process.Start(psi);
            var stdout=p.StandardOutput.ReadToEnd();
            var stderr=p.StandardError.ReadToEnd();
            p.WaitForExit();
            UnityEngine.Debug.Log($"[AssetFactory] exit={p.ExitCode}\n{stdout}\n{stderr}");
            if(p.ExitCode==0)SyncRuntimeResources();
            AssetDatabase.Refresh();
            return p.ExitCode;
        }

        /// <summary>Mirror Generated Buildings/DamageKits + KitLayouts into Resources so Lab/runtime work without ProjectBuilder.</summary>
        public static void SyncRuntimeResources(){
            var root=RepoRoot;
            RunPython(Path.Combine(root,"tools","unity_pipeline","sync_factory_buildings_to_resources.py"),"--all-fbx");
            RunPython(Path.Combine(root,"tools","unity_pipeline","sync_damage_kits_to_resources.py"),"");
            RunPython(Path.Combine(root,"tools","asset_factory","kit_layout.py"),"");
        }

        [MenuItem(Menu+"Run Coverage Report (headless)")]
        public static void MenuCoverageReport(){
            RunPython(Path.Combine(RepoRoot,"tools","asset_factory","structure_coverage_report.py"),"");
            UnityEngine.Debug.Log("[AssetFactory] coverage report refreshed.");
        }

        [MenuItem(Menu+"Run Goal Audit (headless)")]
        public static void MenuGoalAudit(){
            RunPython(Path.Combine(RepoRoot,"tools","asset_factory","goal_audit_report.py"),"");
            UnityEngine.Debug.Log("[AssetFactory] goal audit refreshed.");
        }

        [MenuItem(Menu+"Run Headless Suite T (proxy)")]
        public static void MenuHeadlessSuiteT(){
            // proxy:true — does not satisfy PhysX gate; refreshes docs/unity/destruction_lab_suite_t.json
            RunPython(Path.Combine(RepoRoot,"tools","asset_factory","write_lab_suite_t_proxy.py"),"");
            UnityEngine.Debug.Log("[AssetFactory] headless Suite T proxy refreshed (physx:false).");
        }

        [MenuItem(Menu+"Validate Factory Structural Parity")]
        public static void MenuFactoryStructuralParity(){
            RunPython(Path.Combine(RepoRoot,"tools","asset_factory","tests","test_factory_structural_parity.py"),"");
            UnityEngine.Debug.Log("[AssetFactory] PreferFactory structural id parity checked.");
        }

        [MenuItem(Menu+"Run Acceptance A–M (headless)")]
        public static void MenuAcceptanceAM(){
            RunPython(Path.Combine(RepoRoot,"tools","asset_factory","tests","test_acceptance_am.py"),"");
            UnityEngine.Debug.Log("[AssetFactory] headless acceptance A–M finished.");
        }

        [MenuItem(Menu+"Export PreferFactory Factory Stems From KitLayouts (Blender)")]
        public static void MenuExportPreferFactoryFactoryStems(){
            var blender=FindBlender();
            if(string.IsNullOrEmpty(blender)){
                UnityEngine.Debug.LogError("[AssetFactory] Blender not found (set BRAWL_BLENDER).");
                return;
            }
            RunPython(Path.Combine(RepoRoot,"tools","asset_factory","kit_layout.py"),"");
            var script=Path.Combine(RepoRoot,"tools","asset_factory","export_factory_from_kit_layouts.py");
            var psi=new ProcessStartInfo(blender,
                $"--background --factory-startup --python \"{script}\""){
                WorkingDirectory=RepoRoot,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false
            };
            using var p=Process.Start(psi);
            p.WaitForExit(600000);
            SyncRuntimeResources();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log($"[AssetFactory] PreferFactory Factory stems from KitLayouts exit={p.ExitCode}");
        }

        [MenuItem(Menu+"Export PreferFactory DamageKits From Layouts (Blender)")]
        public static void MenuExportPreferFactoryDamageKits(){
            var blender=FindBlender();
            if(string.IsNullOrEmpty(blender)){
                UnityEngine.Debug.LogError("[AssetFactory] Blender not found (set BRAWL_BLENDER).");
                return;
            }
            // Refresh KitLayouts first (incl. obelisk/bigtree/gate/…) then rebuild FBX Block_* parity.
            RunPython(Path.Combine(RepoRoot,"tools","asset_factory","kit_layout.py"),"");
            var script=Path.Combine(RepoRoot,"tools","asset_factory","export_damage_kits_from_layouts.py");
            var outDir=Path.Combine(RepoRoot,"unity","Assets","BrawlArcano","Art","Generated","DamageKits");
            var report=Path.Combine(RepoRoot,"docs","unity","destruction_prefer_factory_damage_kits.json");
            var psi=new ProcessStartInfo(blender,
                $"--background --factory-startup --python \"{script}\" -- \"{outDir}\" \"{report}\""){
                WorkingDirectory=RepoRoot,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false
            };
            using var p=Process.Start(psi);
            p.WaitForExit(600000);
            SyncRuntimeResources();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log($"[AssetFactory] PreferFactory DamageKits from layouts exit={p.ExitCode}");
        }

        [MenuItem(Menu+"Run PhysX Gate (licensed Editor)")]
        public static void MenuPhysxGate(){
            // Requires Personal Hub entitlement on this machine (UNITY_EMAIL/PASSWORD or local Hub login).
            int code=RunPython(Path.Combine(RepoRoot,"tools","unity_pipeline","destruction_physx_gate.py"),"");
            EditorUtility.DisplayDialog("PhysX gate",
                code==0
                    ?"OK — suite T physx:true + metrics written under docs/unity/."
                    :"Falhou / bloqueado. Ative Personal no Hub ou defina UNITY_EMAIL+UNITY_PASSWORD; ver Console.",
                "OK");
        }

        [MenuItem(Menu+"Sync Factory/DamageKits → Resources")]
        public static void MenuSyncResources(){
            SyncRuntimeResources();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log("[AssetFactory] Resources sync done.");
        }

        [MenuItem(Menu+"Export Arena Damage Kits (Blender)")]
        public static void MenuExportDamageKits(){
            var blender=FindBlender();
            if(string.IsNullOrEmpty(blender)){
                UnityEngine.Debug.LogError("[AssetFactory] Blender not found (set BRAWL_BLENDER).");
                return;
            }
            var script=Path.Combine(RepoRoot,"tools","asset_factory","export_arena_damage_kits.py");
            var psi=new ProcessStartInfo(blender,$"--background --factory-startup --python \"{script}\""){
                WorkingDirectory=RepoRoot,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false
            };
            using var p=Process.Start(psi);
            p.WaitForExit(600000);
            SyncRuntimeResources();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log($"[AssetFactory] DamageKits export exit={p.ExitCode}; Resources synced.");
        }

        [MenuItem(Menu+"Export Biome Damage Kits (Blender)")]
        public static void MenuExportBiomeDamageKits(){
            var blender=FindBlender();
            if(string.IsNullOrEmpty(blender)){
                UnityEngine.Debug.LogError("[AssetFactory] Blender not found (set BRAWL_BLENDER).");
                return;
            }
            var script=Path.Combine(RepoRoot,"tools","asset_factory","export_biome_damage_kits.py");
            if(!File.Exists(script)){
                UnityEngine.Debug.LogError("[AssetFactory] export_biome_damage_kits.py missing.");
                return;
            }
            var psi=new ProcessStartInfo(blender,$"--background --factory-startup --python \"{script}\""){
                WorkingDirectory=RepoRoot,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false
            };
            using var p=Process.Start(psi);
            p.WaitForExit(600000);
            SyncRuntimeResources();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log($"[AssetFactory] Biome DamageKits export exit={p.ExitCode}; Resources synced.");
        }

        static string FindBlender(){
            var env=System.Environment.GetEnvironmentVariable("BRAWL_BLENDER");
            if(!string.IsNullOrEmpty(env)&&File.Exists(env))return env;
            foreach(var c in new[]{"blender","/home/ubuntu/.local/bin/blender","/usr/bin/blender"}){
                try{
                    var psi=new ProcessStartInfo(c,"--version"){RedirectStandardOutput=true,UseShellExecute=false};
                    using var p=Process.Start(psi);p.WaitForExit(5000);
                    if(p.ExitCode==0)return c;
                }catch{}
            }
            return null;
        }
    }
}
