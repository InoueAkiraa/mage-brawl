using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Converts authored Block_* / Chunk_* children (Citadel staged FBX) into a DestructibleBuilding
    /// without regenerating geometry. Call once after the visual hierarchy is ready.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ExistingAssetAdapter : MonoBehaviour {
        [SerializeField] string assetId="existing";
        [SerializeField] int seed;
        [SerializeField] bool bindOnAwake=true;
        [SerializeField] DestructibleMaterialProfile materialProfile;

        void Awake(){if(bindOnAwake)Bind();}

        public DestructibleBuilding Bind(){
            var building=GetComponent<DestructibleBuilding>();
            if(!building)building=gameObject.AddComponent<DestructibleBuilding>();
            if(materialProfile)building.MaterialProfile=materialProfile;
            building.BindFromChildren(assetId,seed);
            return building;
        }
    }
}