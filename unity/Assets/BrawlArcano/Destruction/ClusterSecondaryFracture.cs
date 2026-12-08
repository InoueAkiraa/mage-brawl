using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// When a structural debris cluster hits hard (ground or building), split children into
    /// independent rigidbodies preserving mass/velocity — Test K secondary fragmentation.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ClusterSecondaryFracture : MonoBehaviour {
        [SerializeField] float minRelativeSpeed=6.5f;
        [SerializeField] float minMassToSplit=2.5f;
        [SerializeField] int maxSplitsPerHit=8;
        [SerializeField] float cooldown=.35f;
        float next;
        Rigidbody body;
        bool spent;

        void Awake()=>body=GetComponent<Rigidbody>();

        void OnCollisionEnter(Collision collision){
            if(spent||Time.time<next||!body)return;
            if(body.mass<minMassToSplit)return;
            float speed=collision.relativeVelocity.magnitude;
            if(speed<minRelativeSpeed)return;
            // Avoid infinite ping-pong with other soft debris
            if(collision.collider.GetComponentInParent<DebrisImpactRelay>()&&
               !collision.collider.CompareTag("Untagged")&&
               collision.rigidbody&&collision.rigidbody.mass<body.mass*.35f)
                return;
            next=Time.time+cooldown;
            Split(collision.relativeVelocity,collision.GetContact(0).point);
        }

        /// <summary>EditMode/tests: run the same mass-conserving child split without PhysX collision.</summary>
        public int SplitForTests(Vector3 relativeVelocity,Vector3 contactPoint){
            if(!body)body=GetComponent<Rigidbody>();
            return Split(relativeVelocity,contactPoint);
        }

        int Split(Vector3 relativeVelocity,Vector3 contactPoint){
            int childCount=transform.childCount;
            if(childCount<2||!body)return 0;
            spent=true;
            Vector3 v=body.linearVelocity;
            Vector3 w=body.angularVelocity;
            float totalMass=Mathf.Max(.01f,body.mass);
            // Proportional volumes so split never invents mass.
            float sumVol=0f;
            var vols=new float[childCount];
            for(int i=0;i<childCount;i++){
                vols[i]=VolumeOf(transform.GetChild(i));
                sumVol+=vols[i];
            }
            if(sumVol<.001f)sumVol=childCount;
            int splits=0;
            for(int i=childCount-1;i>=0&&splits<maxSplitsPerHit;i--){
                var child=transform.GetChild(i);
                if(!child)continue;
                float share=vols[i]/sumVol;
                float childMass=Mathf.Max(.08f,totalMass*share);
                child.SetParent(null,true);
                var rb=child.GetComponent<Rigidbody>();
                if(!rb)rb=child.gameObject.AddComponent<Rigidbody>();
                rb.isKinematic=false;
                rb.useGravity=true;
                rb.mass=childMass;
                rb.linearVelocity=v+Vector3.Cross(w,child.position-contactPoint)*.15f;
                rb.angularVelocity=w*.7f+Random.insideUnitSphere*SpeedJitter(relativeVelocity);
                rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                if(!child.GetComponent<DebrisImpactRelay>())child.gameObject.AddComponent<DebrisImpactRelay>();
                splits++;
                totalMass=Mathf.Max(0f,totalMass-childMass);
                sumVol=Mathf.Max(.001f,sumVol-vols[i]);
            }
            if(transform.childCount==0){
                Destroy(gameObject);
            }else{
                body.mass=Mathf.Max(.08f,totalMass);
                body.linearVelocity=v;
                body.angularVelocity=w;
                spent=false;
            }
            return splits;
        }

        static float SpeedJitter(Vector3 rel)=>Mathf.Clamp(rel.magnitude*.05f,.1f,1.2f);

        static float VolumeOf(Transform t){
            var c=t.GetComponent<Collider>();
            if(c){
                var s=c.bounds.size;
                return Mathf.Max(.01f,s.x*s.y*s.z);
            }
            return .25f;
        }
    }
}
