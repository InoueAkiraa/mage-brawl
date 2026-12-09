using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Runtime verifier for "all eligible constructions are destructible".
    /// Useful in lab and arena maps: prints a binding coverage report on demand.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StructureDestructionAudit : MonoBehaviour {
        [SerializeField] KeyCode auditKey=KeyCode.Y;
        [SerializeField] bool runOnStart=true;
        [SerializeField] StructureDestructionPolicy policy;

        void Start(){
            if(runOnStart)RunAudit();
        }

        void Update(){
            if(Input.GetKeyDown(auditKey))RunAudit();
        }

        [ContextMenu("Run Structure Destruction Audit")]
        public void RunAudit(){
            var report=StructureDestructibleBootstrap.BindAll(policy);
            Debug.Log($"[DestructionAudit] total={report.total} eligible={report.eligible} boundNow={report.bound} already={report.alreadyBound} skipped={report.skippedByPolicy} failed={report.failed}");
        }
    }
}
