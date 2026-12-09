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

        [MenuItem(Menu+"Generate Stone Wall (seed 42)")]
        public static void GenerateStoneWall()=>RunFactory("stone_wall",42,"Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42");

        [MenuItem(Menu+"Generate Wood Wall (seed 7)")]
        public static void GenerateWoodWall()=>RunFactory("wood_wall",7,"Assets/BrawlArcano/Art/Generated/Buildings/wall_wood_07");

        [MenuItem(Menu+"Generate Pillar (seed 11)")]
        public static void GeneratePillar()=>RunFactory("pillar",11,"Assets/BrawlArcano/Art/Generated/Buildings/pillar_11");

        [MenuItem(Menu+"Generate Beam (seed 17)")]
        public static void GenerateBeam()=>RunFactory("beam",17,"Assets/BrawlArcano/Art/Generated/Buildings/beam_17");

        [MenuItem(Menu+"Generate Roof (seed 19)")]
        public static void GenerateRoof()=>RunFactory("roof",19,"Assets/BrawlArcano/Art/Generated/Buildings/roof_19");

        [MenuItem(Menu+"Generate Floor (seed 27)")]
        public static void GenerateFloor()=>RunFactory("floor",27,"Assets/BrawlArcano/Art/Generated/Buildings/floor_27");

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
        public static int RunFactory(string type,int seed,string unityRelativeStem,float width=4f,float height=2.8f,int floors=3){
            var root=RepoRoot;
            var outStem=Path.Combine(root,"unity",unityRelativeStem.Replace('\\','/'));
            Directory.CreateDirectory(Path.GetDirectoryName(outStem)!);
            var py=Path.Combine(root,"tools","asset_factory","generate_asset.py");
            var blender=FindBlender();
            if(string.IsNullOrEmpty(blender)){
                UnityEngine.Debug.LogError("Blender not found. Install Blender 4.x or set BRAWL_BLENDER.");
                return 1;
            }
            var floorsArg=type=="wizard_tower"?$" --floors {Mathf.Max(1,floors)}":"";
            var args=$"--background --factory-startup --python \"{py}\" -- --type {type} --seed {seed} --width {width} --height {height}{floorsArg} --out \"{outStem}\"";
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

        [MenuItem(Menu+"Sync Factory/DamageKits → Resources")]
        public static void MenuSyncResources(){
            SyncRuntimeResources();
            AssetDatabase.Refresh();
            UnityEngine.Debug.Log("[AssetFactory] Resources sync done.");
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
