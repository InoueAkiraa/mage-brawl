using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.Player {
    // Cosmetic short-lived ragdoll using the original skin and bone hierarchy.
    // It is excluded from spell raycasts and explicitly ignores living actors.
    public static class FamiliarRagdoll {
        static readonly List<GameObject> live=new List<GameObject>();
        public static void Spawn(ArcaneActor actor,IReadOnlyList<ArcaneActor> actors){
            live.RemoveAll(x=>!x);if(live.Count>=8){Object.Destroy(live[0]);live.RemoveAt(0);}
            var clone=Object.Instantiate(actor.visual.gameObject,actor.visual.position,actor.visual.rotation);
            clone.name="Familiar • ragdoll";clone.transform.localScale=actor.visual.lossyScale;live.Add(clone);
            foreach(var t in clone.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            foreach(var r in clone.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;
            var bones=new Dictionary<string,Transform>();
            foreach(var t in clone.GetComponentsInChildren<Transform>(true))if(!bones.ContainsKey(t.name))bones[t.name]=t;
            var bodies=new Dictionary<string,Rigidbody>();
            string[] parts={"Torso","Head","ShoulderL","ElbowL","ShoulderR","ElbowR","HipL","KneeL","HipR","KneeR"};
            foreach(var name in parts){
                if(!bones.TryGetValue(name,out var t))continue;
                var b=t.gameObject.AddComponent<Rigidbody>();b.mass=name=="Torso"?1.6f:.28f;b.linearDamping=.25f;b.angularDamping=.5f;
                var sphere=t.gameObject.AddComponent<SphereCollider>();
                float worldRadius=name=="Torso"?.27f:name=="Head"?.23f:.095f;
                sphere.radius=worldRadius/Mathf.Max(.001f,Mathf.Max(Mathf.Abs(t.lossyScale.x),Mathf.Abs(t.lossyScale.y),Mathf.Abs(t.lossyScale.z)));
                foreach(var a in actors)if(a.Controller)Physics.IgnoreCollision(sphere,a.Controller,true);
                foreach(var other in bodies.Values){var col=other.GetComponent<Collider>();if(col)Physics.IgnoreCollision(sphere,col,true);}
                Rigidbody parent=null;for(var p=t.parent;p&&parent==null;p=p.parent)bodies.TryGetValue(p.name,out parent);
                if(parent){
                    var j=t.gameObject.AddComponent<CharacterJoint>();j.connectedBody=parent;j.enableCollision=false;
                    j.lowTwistLimit=new SoftJointLimit{limit=-35};j.highTwistLimit=new SoftJointLimit{limit=35};j.swing1Limit=new SoftJointLimit{limit=50};j.swing2Limit=new SoftJointLimit{limit=45};
                }
                b.linearVelocity=actor.Velocity+Vector3.up*1.5f+Random.insideUnitSphere*.7f;
                b.angularVelocity=Random.insideUnitSphere*3;bodies[name]=b;
            }
            Object.Destroy(clone,5.5f);
        }
        public static void Clear(){foreach(var r in live)if(r)Object.Destroy(r);live.Clear();}
    }
}
