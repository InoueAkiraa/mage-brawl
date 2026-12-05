using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.Player {
    /// <summary>Short-lived, connected cosmetic ragdoll. Parts collide with
    /// physical scenery, never living players, damage raycasts or one another.</summary>
    public static class FamiliarRagdoll {
        static readonly List<GameObject> live=new List<GameObject>();
        public static int ActiveCount {get{live.RemoveAll(x=>!x);return live.Count;}}
        public static GameObject Spawn(ArcaneActor actor,IReadOnlyList<ArcaneActor> actors){
            live.RemoveAll(x=>!x);if(live.Count>=8){Object.Destroy(live[0]);live.RemoveAt(0);}
            var clone=Object.Instantiate(actor.visual.gameObject,actor.visual.position,actor.visual.rotation);
            clone.name="Familiar • ragdoll";clone.transform.localScale=actor.visual.lossyScale;live.Add(clone);
            // Temporary artifact meshes belong to the event, not to a
            // corpse that can outlive its event lease. Clone only permanent
            // visual presentation, without touching the living actor.
            if(actor.staffRelic&&!string.IsNullOrEmpty(actor.staffRelic.FestivalArtifact)){
                foreach(var t in clone.GetComponentsInChildren<Transform>(true))
                    if(t.name.StartsWith("Anomalia • ",System.StringComparison.Ordinal)||t.name.StartsWith("Feira • ",System.StringComparison.Ordinal)){
                        t.gameObject.SetActive(false);t.SetParent(null,false);Object.Destroy(t.gameObject);
                    }
                foreach(var r in clone.GetComponentsInChildren<Renderer>(true))
                    if(r.name=="KeeperSceptre"||r.name=="StaffOrbitA"||r.name=="StaffOrbitB"||r.name=="StaffPendant")r.forceRenderingOff=false;
                var relic=clone.GetComponentInChildren<StaffRelic>(true);
                if(relic)relic.SetFestivalArtifact("");
            }
            var bones=new Dictionary<string,Transform>();
            foreach(var t in clone.GetComponentsInChildren<Transform>(true)){t.gameObject.layer=2;if(!bones.ContainsKey(t.name))bones[t.name]=t;}
            foreach(var r in clone.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.On;
            var bodies=new Dictionary<string,Rigidbody>();var colliders=new List<Collider>();
            string[] parts={"Torso","Head","ShoulderL","ElbowL","ShoulderR","ElbowR","HipL","KneeL","HipR","KneeR"};
            var child=new Dictionary<string,string>{{"Torso","Head"},{"ShoulderL","ElbowL"},{"ElbowL","HandL"},{"ShoulderR","ElbowR"},
                {"ElbowR","HandR"},{"HipL","KneeL"},{"HipR","KneeR"},{"KneeL","FootL"},{"KneeR","FootR"}};
            var parent=new Dictionary<string,string>{{"Head","Torso"},{"ShoulderL","Torso"},{"ElbowL","ShoulderL"},{"ShoulderR","Torso"},
                {"ElbowR","ShoulderR"},{"HipL","Torso"},{"KneeL","HipL"},{"HipR","Torso"},{"KneeR","HipR"}};
            Vector3 momentum=actor.Velocity+Vector3.ClampMagnitude(actor.DeathImpulse,13)*.7f;
            Vector3 tumble=(momentum.sqrMagnitude>.3f?momentum.normalized:-actor.transform.forward);
            foreach(var name in parts){
                if(!bones.TryGetValue(name,out var t))continue;
                var b=t.gameObject.AddComponent<Rigidbody>();b.mass=name=="Torso"?1.75f:name=="Head"?.58f:.30f;
                b.linearDamping=.24f;b.angularDamping=.48f;b.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                b.maxAngularVelocity=10;
                float scale=Mathf.Max(.001f,Mathf.Max(Mathf.Abs(t.lossyScale.x),Mathf.Abs(t.lossyScale.y),Mathf.Abs(t.lossyScale.z)));
                Collider col;
                if(name=="Head"){
                    var sphere=t.gameObject.AddComponent<SphereCollider>();sphere.radius=.235f/scale;sphere.center=t.InverseTransformPoint(t.position+Vector3.up*.21f);col=sphere;
                }else if(child.TryGetValue(name,out var childName)&&bones.TryGetValue(childName,out var end)){
                    var delta=t.InverseTransformVector(end.position-t.position);
                    int axis=Mathf.Abs(delta.x)>Mathf.Abs(delta.y)?0:1;if(Mathf.Abs(delta.z)>Mathf.Abs(delta[axis]))axis=2;
                    var cap=t.gameObject.AddComponent<CapsuleCollider>();cap.direction=axis;cap.center=delta*.5f;
                    cap.radius=(name=="Torso"?.22f:.082f)/scale;cap.height=Mathf.Max(cap.radius*2,delta.magnitude+cap.radius*1.25f);col=cap;
                }else{
                    var sphere=t.gameObject.AddComponent<SphereCollider>();sphere.radius=.10f/scale;col=sphere;
                }
                foreach(var a in actors)if(a.Controller)Physics.IgnoreCollision(col,a.Controller,true);
                foreach(var other in colliders)Physics.IgnoreCollision(col,other,true);
                colliders.Add(col);bodies[name]=b;
                b.linearVelocity=Vector3.ClampMagnitude(momentum,14)+Vector3.up*1.8f+Random.insideUnitSphere*.55f;
                b.angularVelocity=Vector3.Cross(Vector3.up,tumble)*3.25f+Random.insideUnitSphere*2.2f;
            }
            // Hip bones have Root (not Torso) as their hierarchy parent,
            // but their physics pelvis must remain jointed to the body.
            foreach(var (name,parentName) in parent){
                if(!bodies.TryGetValue(name,out var b)||!bodies.TryGetValue(parentName,out var connected))continue;
                var j=b.gameObject.AddComponent<CharacterJoint>();j.connectedBody=connected;j.enableCollision=false;j.enablePreprocessing=false;
                j.anchor=Vector3.zero;j.autoConfigureConnectedAnchor=true;
                bool head=name=="Head",arm=name.StartsWith("Shoulder")||name.StartsWith("Elbow");
                float twist=head?21:arm?62:36,swing=head?27:arm?70:48;
                j.lowTwistLimit=new SoftJointLimit{limit=-twist};j.highTwistLimit=new SoftJointLimit{limit=twist};
                j.swing1Limit=new SoftJointLimit{limit=swing};j.swing2Limit=new SoftJointLimit{limit=swing*.84f};
            }
            Object.Destroy(clone,5.5f);return clone;
        }
        public static void Clear(){foreach(var r in live)if(r)Object.Destroy(r);live.Clear();}
    }
}
