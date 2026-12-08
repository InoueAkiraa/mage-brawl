using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Sandbox harness for acceptance tests A–L. Place factory prefabs as children named WallStone, WallWood, Pillar, Tower, Bridge.</summary>
    public sealed class DestructionLaboratory : MonoBehaviour {
        [SerializeField] float defaultRadius=.85f;
        [SerializeField] float defaultIntensity=28f;
        [SerializeField] string element="fire";
        [SerializeField] KeyCode fireKey=KeyCode.F;
        [SerializeField] bool drawGizmos=true;
        Camera cam;

        void Awake(){
            cam=Camera.main;
            if(!FindFirstObjectByType<StructureDestructibleBootstrap>())
                gameObject.AddComponent<StructureDestructibleBootstrap>();
        }

        void Update(){
            if(!Input.GetKeyDown(fireKey)&&!Input.GetMouseButtonDown(0))return;
            if(!cam)cam=Camera.main;
            if(!cam)return;
            var ray=cam.ScreenPointToRay(Input.mousePosition);
            if(!Physics.Raycast(ray,out var hit,80f))return;
            FireAt(hit.point,hit.normal,hit.collider);
        }

        public bool FireAt(Vector3 point,Vector3 normal,Collider col,float intensity=-1f,float radius=-1f,string el=null){
            var building=col?col.GetComponentInParent<DestructibleBuilding>():null;
            if(!building){
                foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None)){
                    if((b.transform.position-point).sqrMagnitude<36f){building=b;break;}
                }
            }
            if(!building)return false;
            var impact=DestructionImpact.FromSpell(point,normal,point-normal,intensity>0?intensity:defaultIntensity,radius>0?radius:defaultRadius,el??element);
            return building.ApplyImpact(impact);
        }

        public void ResetAll(){
            // Prefer scene reload from lab tools / Editor menu; avoid Editor refs in runtime asmdef.
            Debug.Log("[DestructionLaboratory] Reset requested — reload the lab scene to restore structures.");
        }

        void OnDrawGizmos(){
            if(!drawGizmos)return;
            Gizmos.color=new Color(1f,.4f,.1f,.35f);
            Gizmos.DrawWireSphere(transform.position,1f);
        }
    }
}
