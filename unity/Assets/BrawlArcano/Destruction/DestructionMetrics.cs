using System.Text;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Lightweight runtime sampler for Test M style budgets (attach in lab / stress scenes).</summary>
    public sealed class DestructionMetrics : MonoBehaviour {
        [SerializeField] float sampleSeconds=1f;
        float acc,peakMs;
        int frames,impacts,activeBodies;
        readonly StringBuilder report=new StringBuilder(256);

        public string LastReport{get;private set;}="—";

        void LateUpdate(){
            float ms=Time.unscaledDeltaTime*1000f;
            acc+=ms;peakMs=Mathf.Max(peakMs,ms);frames++;
            if(acc<sampleSeconds*1000f&&frames<120)return;
            activeBodies=0;
            var bodies=FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            for(int i=0;i<bodies.Length;i++)if(bodies[i]&&!bodies[i].isKinematic)activeBodies++;
            int chunks=0;
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))chunks+=b.AliveChunkCount;
            float avg=frames>0?acc/frames:0f;
            report.Clear();
            report.Append("DestructionMetrics avgMs=").Append(avg.ToString("0.00"))
                .Append(" peakMs=").Append(peakMs.ToString("0.00"))
                .Append(" fps~=").Append((avg>0?1000f/avg:0f).ToString("0.0"))
                .Append(" activeRB=").Append(activeBodies)
                .Append(" aliveChunks=").Append(chunks)
                .Append(" impacts=").Append(impacts);
            LastReport=report.ToString();
            Debug.Log(LastReport);
            acc=0;peakMs=0;frames=0;
        }

        public void NoteImpact()=>impacts++;

        void OnGUI(){
            if(!string.IsNullOrEmpty(LastReport))
                GUI.Label(new Rect(12,Screen.height-36,Screen.width-24,28),LastReport);
        }
    }
}
