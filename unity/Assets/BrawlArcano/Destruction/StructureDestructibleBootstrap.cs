using UnityEngine;
using BrawlArcano.World;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Makes every non-fixed StructureView participate in the Destruction Engine.
    /// Prefers authored Block_* ashlar; otherwise builds RuntimeMeshChunker cells.
    /// Does not replace StructureView HP authority or arena collision envelopes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StructureDestructibleBootstrap : MonoBehaviour {
        [SerializeField] bool autoBind=true;
        [SerializeField] StructureDestructionPolicy policy;

        void Start(){
            if(!autoBind)return;
            foreach(var st in FindObjectsByType<StructureView>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                TryBind(st,policy);
        }

        public static DestructibleBuilding TryBind(StructureView st,StructureDestructionPolicy policy=null){
            policy ??= DefaultPolicy;
            if(!policy.ShouldBind(st))return null;

            var existing=st.GetComponent<DestructibleBuilding>()??st.GetComponentInChildren<DestructibleBuilding>(true);
            if(existing)return existing;

            Transform root=st.visual?st.visual:st.transform;
            if(CountAuthored(root)<4){
                string kind=MaterialKind(st);
                float cell=policy.CellFor(st);
                int budget=policy.BudgetFor(st);
                RuntimeMeshChunker.EnsureChunks(root,kind,cell,budget);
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
            if(k=="icepillar"||k.Contains("ice")||k.Contains("glacier"))return "ice";
            if(k=="crystal")return "crystal";
            if(k=="basalt")return "stone";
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
