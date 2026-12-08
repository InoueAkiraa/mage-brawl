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
            next=Time.time+cooldown;
            var contact=collision.GetContact(0);
            float mass=Mathf.Max(.2f,body.mass);
            float energy=mass*speed*energyScale;
            if(energy<4f)return;
            var impact=new DestructionImpact{
                origin=transform.position,
                point=contact.point,
                normal=contact.normal,
                direction=-contact.normal,
                intensity=energy,
                radius=Mathf.Clamp(.25f+speed*.04f,.3f,1.6f),
                impulse=Mathf.Clamp(speed*.4f,1f,14f),
                element="rock",
                damageKind="debris",
                source=gameObject
            };
            other.ApplyImpact(impact);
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
