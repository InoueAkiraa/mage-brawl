using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Event-owned prop following an actual animated actor or FP
    /// pivot. Not parented to the rig, so the cosmetic ragdoll clone cannot
    /// duplicate an event material or hold a leaked mesh after cancellation.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class ForestAdornFollower:MonoBehaviour {
        public Transform Target{get;private set;}
        public Renderer PropRenderer{get;private set;}
        Vector3 localPosition,localScale;
        Quaternion restRotation;
        public float Phase{get;private set;}
        float growth,energy,clock;
        public void Initialize(Transform target,Renderer renderer,Vector3 position,Quaternion rotation,Vector3 size,float phase){
            Target=target;PropRenderer=renderer;Phase=phase;localPosition=position;localScale=size;restRotation=rotation;
            Set(0,0,0);
        }
        public void Set(float scale,float strength,float seconds){
            growth=scale;energy=strength;clock=seconds;Follow();
        }
        void LateUpdate()=>Follow();
        void Follow(){
            if(!Target||!PropRenderer){if(PropRenderer)PropRenderer.enabled=false;return;}
            PropRenderer.enabled=Target.gameObject.activeInHierarchy&&energy>.08f;
            if(!PropRenderer.enabled)return;
            var rot=restRotation*Quaternion.Euler(4.0f*Mathf.Sin(clock*3.3f+Phase)*energy,0,5.2f*Mathf.Sin(clock*2.7f+Phase)*energy);
            transform.SetPositionAndRotation(Target.TransformPoint(localPosition),Target.rotation*rot);
            // Transform scale is derived from the target's authored basis;
            // the event root remains unscaled and its renderer layer does
            // not become part of the original head mesh or weapon stack.
            var world=Vector3.Scale(Target.lossyScale,localScale);
            var parent=transform.parent.lossyScale;
            float f=growth*(1+.042f*Mathf.Sin(clock*5.2f+Phase)*energy);
            transform.localScale=new Vector3(world.x/Mathf.Max(.001f,Mathf.Abs(parent.x)),world.y/Mathf.Max(.001f,Mathf.Abs(parent.y)),world.z/Mathf.Max(.001f,Mathf.Abs(parent.z)))*f;
        }
    }
}
