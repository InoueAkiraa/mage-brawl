using UnityEngine;
using BrawlArcano.World;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Makes every non-fixed StructureView participate in the Destruction Engine.
    /// Prefers authored Block_* ashlar; otherwise builds RuntimeMeshChunker cells.
    /// HP stays on StructureView; after bind, chunk colliders own local gameplay holes
    /// (monolithic envelope disabled via DestructibleBuilding.TryAdoptStructureEnvelope).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StructureDestructibleBootstrap : MonoBehaviour {
        public struct BindReport {
            public int total;
            public int eligible;
            public int bound;
            public int alreadyBound;
            public int skippedByPolicy;
            public int failed;
        }

        [SerializeField] bool autoBind=true;
        [SerializeField] StructureDestructionPolicy policy;

        void Start(){
            if(!autoBind)return;
            var report=BindAll(policy);
            Debug.Log($"[DestructionBootstrap] total={report.total} eligible={report.eligible} bound={report.bound} already={report.alreadyBound} skipped={report.skippedByPolicy} failed={report.failed}");
        }

        public static BindReport BindAll(StructureDestructionPolicy policy=null){
            var report=new BindReport();
            foreach(var st in FindObjectsByType<StructureView>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
                report.total++;
                if(!st||st.spec==null||st.spec.@fixed){
                    report.skippedByPolicy++;
                    continue;
                }
                policy ??= DefaultPolicy;
                if(!policy.ShouldBind(st)){
                    report.skippedByPolicy++;
                    continue;
                }
                report.eligible++;
                var existing=st.GetComponent<DestructibleBuilding>()??st.GetComponentInChildren<DestructibleBuilding>(true);
                if(existing){
                    report.alreadyBound++;
                    continue;
                }
                var created=TryBind(st,policy);
                if(created)report.bound++;
                else report.failed++;
            }
            return report;
        }

        public static DestructibleBuilding TryBind(StructureView st,StructureDestructionPolicy policy=null){
            policy ??= DefaultPolicy;
            if(!policy.ShouldBind(st))return null;

            var existing=st.GetComponent<DestructibleBuilding>()??st.GetComponentInChildren<DestructibleBuilding>(true);
            if(existing)return existing;

            Transform root=st.visual?st.visual:st.transform;
            // Prefer StructureSpec.kind so Resources/Destruction/Plans/{kind} can match
            // (column→drums, wall→ashlar). Material kind remains for PhysX profiles.
            string planKind=!string.IsNullOrEmpty(st.spec.kind)?st.spec.kind:MaterialKind(st);
            if(CountAuthored(root)<4){
                float cell=policy.CellFor(st);
                int budget=policy.BudgetFor(st);
                RuntimeMeshChunker.EnsureChunks(root,planKind,cell,budget,st.spec);
            }

            var building=st.gameObject.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get(MaterialKind(st));
            // Factory → DamageKit companion → KitLayout; else proximity BindFromChildren.
            if(TryBindFromFactoryManifest(building,root,planKind)
               ||TryBindFromDamageKitManifest(building,root,planKind)
               ||TryBindFromKitLayout(building,root,planKind))
                building.SetIdentity(st.spec.id,Hash(st.spec.id));
            else
                building.BindFromChildren(st.spec.id,Hash(st.spec.id));
            return building;
        }

        /// <summary>
        /// Bind authored factory FBX chunks with Resources/Destruction/Factory/{stem}*.manifest bonds.
        /// Arena factory fallback previously skipped hier.manifest (Lab FactoryRuntimeSpawn did not).
        /// </summary>
        public static bool TryBindFromFactoryManifest(DestructibleBuilding building,Transform root,string kind){
            if(!building||!root)return false;
            var stem=RuntimeMeshChunker.FactoryStemFor(kind);
            if(string.IsNullOrEmpty(stem))return false;
            var man=FactoryRuntimeSpawn.TryLoadManifest(stem);
            if(!man||string.IsNullOrEmpty(man.text))return false;
            if(!HierarchyManifestBinder.TryBind(root.gameObject,man.text,building,out _))
                return false;
            return building.AliveChunkCount>=4;
        }

        /// <summary>
        /// Bind Resources/Destruction/DamageKits/damage_{kind}.json when Block_* names overlap.
        /// Citadel wing/gate FBX outnumber arcade/wall KitLayouts — companion manifests fix that.
        /// </summary>
        public static bool TryBindFromDamageKitManifest(DestructibleBuilding building,Transform root,string kind){
            if(!building||!root||string.IsNullOrEmpty(kind))return false;
            var path=RuntimeMeshChunker.DamageKitResourcePath(kind);
            if(string.IsNullOrEmpty(path))return false;
            var ta=Resources.Load<TextAsset>(path);
            if(!ta||string.IsNullOrEmpty(ta.text)){
                // Fall back to PlanKey stem (damage_wall for curtain, etc.).
                var key=RuntimeMeshChunker.PlanKeyFor(kind);
                if(string.IsNullOrEmpty(key))return false;
                ta=Resources.Load<TextAsset>("Destruction/DamageKits/damage_"+key);
            }
            if(!ta||string.IsNullOrEmpty(ta.text))return false;
            return TryBindFromManifestText(building,root,ta.text);
        }

        /// <summary>
        /// Rebind graph from Resources/Destruction/KitLayouts/{kind}.json when enough
        /// Block_* names overlap — authored ashlar gets contact bonds instead of proximity-only.
        /// </summary>
        public static bool TryBindFromKitLayout(DestructibleBuilding building,Transform root,string kind){
            if(!building||!root)return false;
            var key=RuntimeMeshChunker.PlanKeyFor(kind);
            if(string.IsNullOrEmpty(key))return false;
            var ta=Resources.Load<TextAsset>("Destruction/KitLayouts/"+key);
            if(!ta||string.IsNullOrEmpty(ta.text))return false;
            return TryBindFromManifestText(building,root,ta.text);
        }

        static bool TryBindFromManifestText(DestructibleBuilding building,Transform root,string json){
            if(!DestructibleManifest.TryParse(json,out var man)||man.bonds==null||man.bonds.Count==0)
                return false;

            var chunks=new System.Collections.Generic.List<Transform>(32);
            var all=root.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<all.Length;i++){
                var t=all[i];
                if(t==root)continue;
                if(t.name.StartsWith("Block_")||t.name.StartsWith("Chunk_"))chunks.Add(t);
            }
            if(chunks.Count<4)return false;

            int named=0;
            for(int i=0;i<man.chunks.Count;i++){
                var mc=man.chunks[i];
                if(mc==null)continue;
                for(int c=0;c<chunks.Count;c++){
                    if(chunks[c].name==mc.name||chunks[c].name==mc.id){named++;break;}
                }
            }
            // Need majority name overlap so bonds wire to real ashlar (not Plan Block_Damage_###).
            if(named*2<chunks.Count)return false;

            building.BindFromManifest(man,chunks.ToArray());
            return building.AliveChunkCount>=4;
        }

        static int CountAuthored(Transform root){
            int n=0;
            var all=root.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<all.Length;i++){
                var name=all[i].name;
                if(name.StartsWith("Block_")||name.StartsWith("Chunk_"))n++;
            }
            return n;
        }

        static string MaterialKind(StructureView st){
            var k=st.spec.kind??"";
            if(k=="tree"||k=="bigtree")return "wood";
            if(k=="icewall"||k=="icepillar"||k.Contains("ice")||k.Contains("glacier"))return "ice";
            if(k=="crystal")return "crystal";
            if(k=="basalt")return "stone";
            if(st.temporary)return "ice";
            return "stone";
        }

        static int Hash(string id){
            unchecked{
                int h=17;
                if(id==null)return h;
                for(int i=0;i<id.Length;i++)h=h*31+id[i];
                return h;
            }
        }

        static StructureDestructionPolicy runtimePolicy;
        static StructureDestructionPolicy DefaultPolicy{
            get{
                if(runtimePolicy)return runtimePolicy;
                runtimePolicy=ScriptableObject.CreateInstance<StructureDestructionPolicy>();
                runtimePolicy.name="Runtime_DefaultStructureDestructionPolicy";
                return runtimePolicy;
            }
        }
    }
}
