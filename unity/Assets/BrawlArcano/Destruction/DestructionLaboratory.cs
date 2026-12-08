using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Sandbox harness for acceptance tests A–L. Place factory prefabs as children named WallStone, WallWood, Pillar, Tower, Bridge.</summary>
    public sealed class DestructionLaboratory : MonoBehaviour {
        [SerializeField] float defaultRadius=.85f;
        [SerializeField] float defaultIntensity=28f;
        [SerializeField] string element="fire";
        [SerializeField] KeyCode fireKey=KeyCode.F;
        [SerializeField] KeyCode cycleElementKey=KeyCode.E;
        [SerializeField] KeyCode reconstructKey=KeyCode.R;
        [SerializeField] bool drawGizmos=true;
        static readonly string[] Elements={"fire","wind","ice","thunder","gravity","rock","water"};
        int elementIndex;
        Camera cam;
        DestructionMetrics metrics;
        int lastHits;
        float lastImpactTime;

        public int LastHits=>lastHits;
        public string CurrentElement=>element;

        void Awake(){
            cam=Camera.main;
            if(!FindFirstObjectByType<StructureDestructibleBootstrap>())
                gameObject.AddComponent<StructureDestructibleBootstrap>();
            metrics=GetComponent<DestructionMetrics>()??gameObject.AddComponent<DestructionMetrics>();
            if(!GetComponent<DestructionLodController>())gameObject.AddComponent<DestructionLodController>();
            if(!GetComponent<DestructionStateLog>())gameObject.AddComponent<DestructionStateLog>();
        }

        void Update(){
            if(Input.GetKeyDown(cycleElementKey)){
                elementIndex=(elementIndex+1)%Elements.Length;
                element=Elements[elementIndex];
                Debug.Log($"[Lab] element={element}");
            }
            if(Input.GetKeyDown(reconstructKey)){
                foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))
                    Debug.Log($"[Lab] reconstruct {b.name} restored={b.TryReconstruct()}");
            }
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
            int before=building.AliveChunkCount;
            var impact=DestructionImpact.FromSpell(point,normal,point-normal,intensity>0?intensity:defaultIntensity,radius>0?radius:defaultRadius,el??element);
            bool any=building.ApplyImpact(impact);
            lastHits=before-building.AliveChunkCount;
            lastImpactTime=Time.time;
            metrics?.NoteImpact();
            Debug.Log($"[Lab] hit {building.name} broke={lastHits} alive={building.AliveChunkCount} element={impact.element}");
            return any;
        }

        /// <summary>Scripted acceptance helper: fire N times at a named building's bounds center.</summary>
        public int ScriptedBarrage(string buildingName,int shots,float intensity=32f){
            var t=GameObject.Find(buildingName);
            if(!t)return 0;
            var building=t.GetComponent<DestructibleBuilding>()??t.GetComponentInChildren<DestructibleBuilding>();
            if(!building)return 0;
            var rend=t.GetComponentInChildren<Renderer>();
            Vector3 center=rend?rend.bounds.center:t.transform.position+Vector3.up;
            int broke=0;
            for(int i=0;i<shots;i++){
                Vector3 p=center+Random.insideUnitSphere*.6f;
                int before=building.AliveChunkCount;
                FireAt(p,Vector3.forward,null,intensity,.9f,element);
                broke+=Mathf.Max(0,before-building.AliveChunkCount);
            }
            return broke;
        }

        public void ResetAll(){
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))b.TryReconstruct();
            Debug.Log("[DestructionLaboratory] Reconstruct-all requested.");
        }

        void OnDrawGizmos(){
            if(!drawGizmos)return;
            Gizmos.color=new Color(1f,.4f,.1f,.35f);
            Gizmos.DrawWireSphere(transform.position,1f);
        }

        void OnGUI(){
            GUI.Label(new Rect(12,12,480,60),$"Destruction Lab | element={element} (E cycle) | F/click fire | R reconstruct\nlast broke={lastHits} t={lastImpactTime:0.00}");
        }
    }
}
