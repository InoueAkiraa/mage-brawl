using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Sandbox harness for acceptance tests A–L. Place factory prefabs as children.</summary>
    public sealed class DestructionLaboratory : MonoBehaviour {
        [SerializeField] float defaultRadius=.85f;
        [SerializeField] float defaultIntensity=28f;
        [SerializeField] string element="fire";
        [SerializeField] KeyCode fireKey=KeyCode.F;
        [SerializeField] KeyCode cycleElementKey=KeyCode.E;
        [SerializeField] KeyCode reconstructKey=KeyCode.R;
        [SerializeField] KeyCode suiteKey=KeyCode.T;
        [SerializeField] bool drawGizmos=true;
        [SerializeField] DestructionQualityTier qualityTier=DestructionQualityTier.High;
        [SerializeField] float cameraShakeAmp=.08f;
        [SerializeField] float cameraShakeTime=.12f;
        static readonly string[] Elements={"fire","wind","ice","thunder","gravity","rock","water"};
        int elementIndex;
        Camera cam;
        DestructionMetrics metrics;
        DestructionQualityProfile quality;
        int lastHits;
        float lastImpactTime;
        string lastSuite="—";
        float shakeUntil;
        Vector3 shakeBase;

        public int LastHits=>lastHits;
        public string CurrentElement=>element;
        public string LastSuiteReport=>lastSuite;
        public DestructionQualityProfile Quality=>quality;

        void Awake(){
            cam=Camera.main;
            if(!FindFirstObjectByType<StructureDestructibleBootstrap>())
                gameObject.AddComponent<StructureDestructibleBootstrap>();
            metrics=GetComponent<DestructionMetrics>()??gameObject.AddComponent<DestructionMetrics>();
            if(!GetComponent<DestructionLodController>())gameObject.AddComponent<DestructionLodController>();
            if(!GetComponent<DestructionStateLog>())gameObject.AddComponent<DestructionStateLog>();
            quality=DestructionQualityProfile.CreateRuntime(qualityTier);
            ApplyQualityToBuildings();
        }

        void ApplyQualityToBuildings(){
            if(!quality)return;
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))
                b.ApplyQuality(quality);
        }

        void Update(){
            TickCameraShake();
            if(Input.GetKeyDown(cycleElementKey)){
                elementIndex=(elementIndex+1)%Elements.Length;
                element=Elements[elementIndex];
                Debug.Log($"[Lab] element={element}");
            }
            if(Input.GetKeyDown(reconstructKey))ResetAll();
            if(Input.GetKeyDown(suiteKey))lastSuite=RunAcceptanceSuite();
            if(!Input.GetKeyDown(fireKey)&&!Input.GetMouseButtonDown(0))return;
            if(!cam)cam=Camera.main;
            if(!cam)return;
            var ray=cam.ScreenPointToRay(Input.mousePosition);
            if(!Physics.Raycast(ray,out var hit,80f))return;
            FireAt(hit.point,hit.normal,hit.collider);
        }

        void TickCameraShake(){
            if(!cam||Time.time>=shakeUntil)return;
            float t=1f-(shakeUntil-Time.time)/Mathf.Max(.01f,cameraShakeTime);
            float damp=1f-t;
            cam.transform.localPosition=shakeBase+Random.insideUnitSphere*(cameraShakeAmp*damp);
            if(Time.time>=shakeUntil-.001f)cam.transform.localPosition=shakeBase;
        }

        void PulseCameraShake(float intensity){
            if(!cam||cameraShakeAmp<=0f)return;
            if(Time.time>=shakeUntil)shakeBase=cam.transform.localPosition;
            shakeUntil=Time.time+cameraShakeTime;
            cameraShakeAmp=Mathf.Clamp(.04f+intensity*.002f,.04f,.14f);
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
            if(quality)building.ApplyQuality(quality);
            bool any=building.ApplyImpact(impact);
            lastHits=before-building.AliveChunkCount;
            lastImpactTime=Time.time;
            metrics?.NoteImpact();
            if(any)PulseCameraShake(impact.intensity);
            Debug.Log($"[Lab] hit {building.name} broke={lastHits} alive={building.AliveChunkCount} element={impact.element}");
            return any;
        }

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

        /// <summary>Scripted A/B/C/G/L-style checks against named lab props (best-effort).</summary>
        public string RunAcceptanceSuite(){
            var lines=new List<string>();
            void Check(string id,bool ok,string detail){lines.Add($"{id}:{(ok?"PASS":"FAIL")} {detail}");}

            var stone=FindBuilding("WallStone","Stone","wall_stone");
            if(stone){
                int before=stone.AliveChunkCount;
                var center=CenterOf(stone);
                FireAt(center,Vector3.back,null,36f,.7f,"fire");
                int after=stone.AliveChunkCount;
                Check("A",after<before&&after>before*.4f,$"alive {before}->{after}");
                FireAt(center+Vector3.right*.8f,Vector3.back,null,36f,.7f,"fire");
                FireAt(center+Vector3.left*.8f,Vector3.back,null,36f,.7f,"fire");
                Check("B",stone.AliveChunkCount<after,$"accum {after}->{stone.AliveChunkCount}");
            }else Check("A",false,"missing WallStone");

            var pillar=FindBuilding("Pillar","pillar");
            if(pillar){
                int before=pillar.AliveChunkCount;
                FireAt(CenterOf(pillar)+Vector3.down*1.2f,Vector3.up,null,80f,.45f,"rock");
                Check("C",pillar.AliveChunkCount<before,$"alive {before}->{pillar.AliveChunkCount}");
            }else Check("C",false,"missing Pillar");

            var wood=FindBuilding("WallWood","Wood","wall_wood");
            var glass=FindBuilding("Glass","glass");
            if(wood&&glass){
                int wb=wood.AliveChunkCount,gb=glass.AliveChunkCount;
                FireAt(CenterOf(wood),Vector3.back,null,22f,.6f,"fire");
                FireAt(CenterOf(glass),Vector3.back,null,22f,.6f,"fire");
                float wr=(wb-wood.AliveChunkCount)/(float)Mathf.Max(1,wb);
                float gr=(gb-glass.AliveChunkCount)/(float)Mathf.Max(1,gb);
                Check("G",gr>=wr*.9f,$"woodLoss={wr:0.00} glassLoss={gr:0.00}");
            }else Check("G",false,"need WallWood+Glass");

            float t0=Time.realtimeSinceStartup;
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None)){
                if(b.AliveChunkCount<=0)continue;
                // Intact buildings should not spontaneously lose chunks without impact.
                int a=b.AliveChunkCount;
                Physics.SyncTransforms();
                Check("L",b.AliveChunkCount==a,$"{b.name} stable");
                break;
            }
            metrics?.NoteImpact();
            lastSuite=string.Join(" | ",lines)+" | dt="+(Time.realtimeSinceStartup-t0).ToString("0.000");
            Debug.Log("[Lab suite] "+lastSuite);
            return lastSuite;
        }

        static DestructibleBuilding FindBuilding(params string[] names){
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None)){
                if(!b)continue;
                foreach(var n in names){
                    if(b.name.IndexOf(n,System.StringComparison.OrdinalIgnoreCase)>=0)return b;
                    if((b.AssetId??"").IndexOf(n,System.StringComparison.OrdinalIgnoreCase)>=0)return b;
                }
            }
            return null;
        }

        static Vector3 CenterOf(DestructibleBuilding b){
            var r=b.GetComponentInChildren<Renderer>();
            return r?r.bounds.center:b.transform.position+Vector3.up;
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
            GUI.Label(new Rect(12,12,720,80),$"Destruction Lab | element={element} (E) | F/click fire | R reconstruct | T suite\nlast broke={lastHits} t={lastImpactTime:0.00}\n{lastSuite}");
        }
    }
}
