using UnityEngine;
using BrawlArcano.World;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Makes staged Citadel structures participate in the Destruction Engine when they expose Block_* meshes.
    /// Does not replace StructureView HP authority — localized holes open on chunks; stage HP still drives cover.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StructureDestructibleBootstrap : MonoBehaviour {
        [SerializeField] bool autoBind=true;

        void Start(){
            if(!autoBind)return;
            foreach(var st in FindObjectsByType<StructureView>(FindObjectsInactive.Exclude,FindObjectsSortMode.None))
                TryBind(st);
        }

        public static DestructibleBuilding TryBind(StructureView st){
            if(!st)return null;
            var existing=st.GetComponent<DestructibleBuilding>()??st.GetComponentInChildren<DestructibleBuilding>(true);
            if(existing)return existing;
            Transform root=st.visual?st.visual:st.transform;
            bool hasBlocks=false;
            var blocks=root.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<blocks.Length;i++){
                var n=blocks[i].name;
                if(n.StartsWith("Block_")||n.StartsWith("Chunk_")){hasBlocks=true;break;}
            }
            if(!hasBlocks)return null;
            var building=st.gameObject.AddComponent<DestructibleBuilding>();
            building.BindFromChildren(st.spec!=null?st.spec.kind:"structure",0);
            return building;
        }
    }
}
