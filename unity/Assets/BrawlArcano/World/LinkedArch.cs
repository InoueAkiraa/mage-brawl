using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>The overhead crown (above player height) has two independent breakable piers.
    /// Its visibility follows both physical supports, not the fate of unrelated props.</summary>
    public sealed class LinkedArch : MonoBehaviour {
        public StructureView first,second;
        public GameObject crown;
        void LateUpdate(){
            bool supported=first&&second&&first.gameObject.activeInHierarchy&&second.gameObject.activeInHierarchy&&first.IsAlive&&second.IsAlive&&first.DamageStage==0&&second.DamageStage==0;
            if(crown&&crown.activeSelf!=supported)crown.SetActive(supported);
        }
    }
}
