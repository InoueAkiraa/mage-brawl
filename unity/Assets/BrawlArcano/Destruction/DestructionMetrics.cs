using System.IO;
using System.Text;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Lightweight runtime sampler for Test M style budgets (attach in lab / stress scenes).</summary>
    public sealed class DestructionMetrics : MonoBehaviour {
        [SerializeField] float sampleSeconds=1f;
        float acc,peakMs,lastAvg,lastPeak,lastFps;
        int frames,impacts,activeBodies,lastChunks;
        readonly StringBuilder report=new StringBuilder(256);

        public string LastReport{get;private set;}="—";
        public float LastAvgMs=>lastAvg;
        public float LastPeakMs=>lastPeak;
        public int LastActiveBodies=>activeBodies;
        public int ImpactCount=>impacts;

        void LateUpdate(){
            float ms=Time.unscaledDeltaTime*1000f;
            acc+=ms;peakMs=Mathf.Max(peakMs,ms);frames++;
            if(acc<sampleSeconds*1000f&&frames<120)return;
            SampleNow();
        }

        public void SampleNow(){
            activeBodies=0;
            var bodies=FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
            for(int i=0;i<bodies.Length;i++)if(bodies[i]&&!bodies[i].isKinematic)activeBodies++;
            lastChunks=0;
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))lastChunks+=b.AliveChunkCount;
            lastAvg=frames>0?acc/frames:Time.unscaledDeltaTime*1000f;
            lastPeak=peakMs;
            lastFps=lastAvg>0?1000f/lastAvg:0f;
            report.Clear();
            report.Append("DestructionMetrics avgMs=").Append(lastAvg.ToString("0.00"))
                .Append(" peakMs=").Append(lastPeak.ToString("0.00"))
                .Append(" fps~=").Append(lastFps.ToString("0.0"))
                .Append(" activeRB=").Append(activeBodies)
                .Append(" aliveChunks=").Append(lastChunks)
                .Append(" impacts=").Append(impacts);
            LastReport=report.ToString();
            Debug.Log(LastReport);
            acc=0;peakMs=0;frames=0;
        }

        public void NoteImpact()=>impacts++;

        /// <summary>JSON sample for docs/unity/destruction_test_m_physx_metrics.json after licensed PlayMode.</summary>
        public const string MetricsArtifactRelative="docs/unity/destruction_test_m_physx_metrics.json";

        public string ExportJson(){
            if(frames>0||lastAvg<=0f)SampleNow();
            return "{\n"+
                "  \"schema\": \"destruction.test_m.physx.v1\",\n"+
                "  \"avgMs\": "+lastAvg.ToString("0.###")+",\n"+
                "  \"peakMs\": "+lastPeak.ToString("0.###")+",\n"+
                "  \"fpsApprox\": "+lastFps.ToString("0.###")+",\n"+
                "  \"activeRB\": "+activeBodies+",\n"+
                "  \"aliveChunks\": "+lastChunks+",\n"+
                "  \"impacts\": "+impacts+"\n"+
                "}\n";
        }

        public void WriteJson(string path){
            if(string.IsNullOrEmpty(path))return;
            File.WriteAllText(path,ExportJson());
        }

        void OnGUI(){
            if(!string.IsNullOrEmpty(LastReport))
                GUI.Label(new Rect(12,Screen.height-36,Screen.width-24,28),LastReport);
        }
    }
}
