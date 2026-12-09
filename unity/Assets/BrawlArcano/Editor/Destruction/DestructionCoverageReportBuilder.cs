using System;
using System.Collections.Generic;
using System.IO;
using BrawlArcano.Data;
using BrawlArcano.Destruction;
using BrawlArcano.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BrawlArcano.EditorTools {
    /// <summary>
    /// Generates a JSON audit proving "all eligible structures are destructible" per arena prefab.
    /// Runs in EditMode and does not require PlayMode/PhysX.
    /// </summary>
    public static class DestructionCoverageReportBuilder {
        [Serializable] class ArenaRow {
            public string arenaId;
            public int total;
            public int eligible;
            public int alreadyBound;
            public int newlyBound;
            public int failed;
            public string[] failedStructureIds;
            public bool ok;
        }
        [Serializable] class CoverageReport {
            public string schema;
            public string generatedAtUtc;
            public string catalogAssetPath;
            public string note;
            public ArenaRow[] arenas;
            public bool ok;
        }

        // Prefab bind audit — do NOT overwrite headless fidelity report
        // (docs/unity/destruction_structure_coverage.json from structure_coverage_report.py).
        const string Menu = "Brawl Arcano/Destruction/Generate Structure Bind Audit (Editor)";
        const string CatalogPath = "Assets/BrawlArcano/Baked/Data/GameCatalog.asset";

        [MenuItem(Menu)]
        public static void Generate(){
            var report = Build();
            var root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            var outPath = Path.Combine(root, "docs", "unity", "destruction_structure_bind_audit.json");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
            File.WriteAllText(outPath, JsonUtility.ToJson(report, true) + "\n");
            AssetDatabase.Refresh();
            Debug.Log($"[DestructionBindAudit] ok={report.ok} arenas={report.arenas.Length} -> {outPath}");
        }

        /// <summary>Programmatic entry for agents/tools.</summary>
        public static string GenerateToPath(string absoluteJsonPath){
            var report = Build();
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteJsonPath)!);
            File.WriteAllText(absoluteJsonPath, JsonUtility.ToJson(report, true) + "\n");
            return absoluteJsonPath;
        }

        static CoverageReport Build(){
            var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(CatalogPath);
            if(!catalog) throw new InvalidOperationException($"Missing catalog at {CatalogPath}. Run ProjectBuilder first.");

            var rows = new List<ArenaRow>(catalog.arenas?.Length ?? 0);
            var current = EditorSceneManager.GetActiveScene();
            foreach(var arena in catalog.arenas){
                if(!arena || !arena.prefab || arena.spec == null) continue;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var instance = PrefabUtility.InstantiatePrefab(arena.prefab) as GameObject;
                if(!instance){
                    rows.Add(new ArenaRow{arenaId=arena.spec.id,ok=false,failed=1,failedStructureIds=new[]{"<prefab instantiate failed>"}});
                    continue;
                }

                var policy = ScriptableObject.CreateInstance<StructureDestructionPolicy>(); // default permissive
                var failed = new List<string>();
                int total = 0, eligible = 0, already = 0, bound = 0;
                var structures = instance.GetComponentsInChildren<StructureView>(true);
                for(int i=0;i<structures.Length;i++){
                    var st = structures[i];
                    total++;
                    if(!policy.ShouldBind(st)) continue;
                    eligible++;
                    var before = st.GetComponent<DestructibleBuilding>() ?? st.GetComponentInChildren<DestructibleBuilding>(true);
                    if(before){ already++; continue; }
                    var created = StructureDestructibleBootstrap.TryBind(st, policy);
                    if(created) bound++;
                    else failed.Add(st.spec != null ? st.spec.id : st.name);
                }
                rows.Add(new ArenaRow{
                    arenaId = arena.spec.id,
                    total = total,
                    eligible = eligible,
                    alreadyBound = already,
                    newlyBound = bound,
                    failed = failed.Count,
                    failedStructureIds = failed.ToArray(),
                    ok = failed.Count == 0 && (already + bound) == eligible
                });

                UnityEngine.Object.DestroyImmediate(policy);
                UnityEngine.Object.DestroyImmediate(instance);
                EditorSceneManager.CloseScene(scene, true);
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if(current.IsValid() && !string.IsNullOrEmpty(current.path))
                EditorSceneManager.OpenScene(current.path, OpenSceneMode.Single);

            var report = new CoverageReport{
                schema = "destruction.structure_bind_audit.v1",
                generatedAtUtc = DateTime.UtcNow.ToString("o"),
                catalogAssetPath = CatalogPath,
                note = "Editor prefab bind audit. Fidelity/coverage stays in destruction_structure_coverage.json (headless).",
                arenas = rows.ToArray(),
            };
            bool ok = true;
            for(int i=0;i<rows.Count;i++) ok &= rows[i].ok;
            report.ok = ok;
            return report;
        }
    }
}
