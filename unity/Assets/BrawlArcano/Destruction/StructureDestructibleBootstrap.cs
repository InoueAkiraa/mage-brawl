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
            if(CountAuthored(root)<4){
                // Prefer StructureSpec.kind so Resources/Destruction/Plans/{kind} can match
                // (column→drums, wall→ashlar). Material kind remains for PhysX profiles.
                string planKind=!string.IsNullOrEmpty(st.spec.kind)?st.spec.kind:MaterialKind(st);
                float cell=policy.CellFor(st);
                int budget=policy.BudgetFor(st);
                RuntimeMeshChunker.EnsureChunks(root,planKind,cell,budget,st.spec);
            }

            var building=st.gameObject.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get(MaterialKind(st));
            building.BindFromChildren(st.spec.id,Hash(st.spec.id));
            return building;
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
