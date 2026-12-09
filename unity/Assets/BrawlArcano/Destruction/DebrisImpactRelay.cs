using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Secondary destruction: heavy debris striking another DestructibleBuilding.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DebrisImpactRelay : MonoBehaviour {
        [SerializeField] float minRelativeSpeed=3.5f;
        [SerializeField] float energyScale=.55f;
        [SerializeField] float cooldown=.2f;
        float next;
        Rigidbody body;

        void Awake()=>body=GetComponent<Rigidbody>();

        void OnCollisionEnter(Collision collision){
            if(Time.time<next||!body)return;
            float speed=collision.relativeVelocity.magnitude;
            if(speed<minRelativeSpeed)return;
            var other=ResolveTarget(collision.collider);
            if(!other||other.gameObject==gameObject)return;
            // Ignore self-cluster children hitting their own parent cluster root.
            if(transform.IsChildOf(other.transform)||other.transform.IsChildOf(transform))return;
            var contact=collision.GetContact(0);
            if(TryApplyTo(other,contact.point,contact.normal,speed,body.mass))
                next=Time.time+cooldown;
        }

        /// <summary>Headless/EditMode path: apply debris energy to another building without PhysX collision.</summary>
        public bool TryApplyTo(DestructibleBuilding other,Vector3 point,Vector3 normal,float relativeSpeed,float mass){
            if(!other||other.gameObject==gameObject)return false;
            if(relativeSpeed<minRelativeSpeed)return false;
            mass=Mathf.Max(.2f,mass);
            float energy=mass*relativeSpeed*energyScale;
            if(energy<4f)return false;
            var n=normal.sqrMagnitude>.0001f?normal.normalized:Vector3.up;
            var impact=new DestructionImpact{
                origin=transform.position,
                point=point,
                normal=n,
                direction=-n,
                intensity=energy,
                radius=Mathf.Clamp(.25f+relativeSpeed*.04f,.3f,1.6f),
                impulse=Mathf.Clamp(relativeSpeed*.4f,1f,14f),
                element="rock",
                damageKind="debris",
                source=gameObject
            };
            return other.ApplyImpact(impact);
        }

        static DestructibleBuilding ResolveTarget(Collider col){
            if(!col)return null;
            var building=col.GetComponentInParent<DestructibleBuilding>();
            if(building)return building;
            var st=col.GetComponentInParent<BrawlArcano.World.StructureView>();
            if(!st||st.spec==null||st.spec.@fixed)return null;
            return StructureDestructibleBootstrap.TryBind(st);
        }
    }
}
