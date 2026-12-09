using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Distance-based simulation budget. Far debris sleep; gameplay holes stay (preserveGameplayHoles).</summary>
    public sealed class DestructionLodController : MonoBehaviour {
        [SerializeField] DestructionQualityProfile quality;
        [SerializeField] Transform focus;
        [SerializeField] float farSleepSpeed=.08f;
        float next;

        public DestructionQualityProfile Quality=>quality;

        void Awake(){
            if(!quality)quality=DestructionQualityProfile.CreateRuntime(DestructionQualityTier.High);
            if(!focus&&Camera.main)focus=Camera.main.transform;
        }

        public void SetTier(DestructionQualityTier tier){
            quality=DestructionQualityProfile.CreateRuntime(tier);
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))
                if(b)b.ApplyQuality(quality);
        }

        void LateUpdate(){
            if(Time.time<next)return;
            next=Time.time+.35f;
            if(!focus){if(Camera.main)focus=Camera.main.transform;else return;}
            float maxDist=quality?quality.simulationDistance:48f;
            float maxDistSq=maxDist*maxDist;
            int maxBodies=quality?quality.maxActiveBodies:96;
            int active=0;
            var buildings=FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None);
            for(int i=0;i<buildings.Length;i++){
                var b=buildings[i];
                if(!b)continue;
                b.ApplyQuality(quality);
                float d=(b.transform.position-focus.position).sqrMagnitude;
                if(d>maxDistSq)SleepFarDebris(b.transform);
            }
            // World-parented debris clusters from ReleaseUnsupported
            foreach(var rb in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude,FindObjectsSortMode.None)){
                if(!rb||rb.isKinematic)continue;
                active++;
                float d=(rb.worldCenterOfMass-focus.position).sqrMagnitude;
                if(d>maxDistSq||(active>maxBodies&&rb.linearVelocity.sqrMagnitude<farSleepSpeed)){
                    if(rb.linearVelocity.sqrMagnitude<farSleepSpeed*farSleepSpeed)rb.Sleep();
                }
            }
        }

        static void SleepFarDebris(Transform root){
            var bodies=root.GetComponentsInChildren<Rigidbody>(true);
            for(int i=0;i<bodies.Length;i++){
                var rb=bodies[i];
                if(!rb||rb.isKinematic)continue;
                if(rb.linearVelocity.sqrMagnitude<.05f)rb.Sleep();
            }
        }
    }
}
