using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Distance-based simulation budget. Far debris sleep; gameplay holes stay (preserveGameplayHoles).</summary>
    public sealed class DestructionLodController : MonoBehaviour {
        [SerializeField] DestructionQualityProfile quality;
        [SerializeField] Transform focus;
        float next;

        void Awake(){
            if(!quality)quality=DestructionQualityProfile.CreateRuntime(DestructionQualityTier.High);
            if(!focus&&Camera.main)focus=Camera.main.transform;
        }

        void LateUpdate(){
            if(Time.time<next)return;
            next=Time.time+.35f;
            if(!focus){if(Camera.main)focus=Camera.main.transform;else return;}
            float maxDist=quality?quality.simulationDistance:48f;
            float maxDistSq=maxDist*maxDist;
            var buildings=FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None);
            for(int i=0;i<buildings.Length;i++){
                var b=buildings[i];
                if(!b)continue;
                b.ApplyQuality(quality);
                float d=(b.transform.position-focus.position).sqrMagnitude;
                // Far intact buildings stay static (no extra work). Dynamic debris beyond range sleep.
                if(d>maxDistSq)SleepFarDebris(b.transform);
            }
        }

        static void SleepFarDebris(Transform root){
            var bodies=root.GetComponentsInChildren<Rigidbody>(true);
            for(int i=0;i<bodies.Length;i++){
                var rb=bodies[i];
                if(!rb||rb.isKinematic)continue;
                if(rb.linearVelocity.sqrMagnitude<.05f){rb.Sleep();continue;}
                // Keep gameplay collision; only sleep when nearly rest.
            }
            // Also scan world-parented debris near this root name prefix
        }
    }
}
