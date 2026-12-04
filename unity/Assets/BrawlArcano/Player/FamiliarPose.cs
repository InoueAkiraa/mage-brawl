using System.Collections.Generic;
using UnityEngine;
namespace BrawlArcano.Player {
    /// <summary>Procedural animation on the original imported 17-bone non-humanoid rig.</summary>
    public sealed class FamiliarPose : MonoBehaviour {
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> rest=new Dictionary<string,Quaternion>();
        readonly Dictionary<string,Vector3> restScale=new Dictionary<string,Vector3>();
        ArcaneActor actor;float clock,cast,bob;
        public void Initialize(ArcaneActor a){
            actor=a;
            foreach(var t in a.visual.GetComponentsInChildren<Transform>(true)){
                if(bones.ContainsKey(t.name))continue;
                bones[t.name]=t;rest[t.name]=t.localRotation;restScale[t.name]=t.localScale;
            }
        }
        public void Cast(){cast=1;}
        void Rotate(string key,Vector3 degrees,float ease){
            if(bones.TryGetValue(key,out var t))t.localRotation=Quaternion.Slerp(t.localRotation,rest[key]*Quaternion.Euler(degrees),ease);
        }
        void LateUpdate(){
            if(actor==null||!actor.State.Alive)return;
            var dt=Time.deltaTime;var vel=actor.Velocity;
            float gait=Mathf.Clamp01(new Vector2(vel.x,vel.z).magnitude/7f);
            var localVelocity=actor.transform.InverseTransformDirection(vel);
            bool grounded=actor.Controller.isGrounded;float move=grounded?gait:0;
            clock+=dt*(2.8f+move*7.7f);float forward=Mathf.Clamp(localVelocity.z/4,-1,1);
            float sideways=Mathf.Clamp(localVelocity.x/5,-1,1);
            bob=Mathf.Lerp(bob,grounded?Mathf.Abs(Mathf.Sin(clock))*move*.065f:0,1-Mathf.Exp(-14*dt));
            actor.visual.localPosition=Vector3.up*bob;
            cast=Mathf.MoveTowards(cast,0,dt*3.5f);float ease=1-Mathf.Exp(-17*dt);
            float swing=Mathf.Sin(clock)*move*(forward<-.25f?-36:40),air=grounded?0:Mathf.Clamp(13+vel.y*.6f,5,23);
            Rotate("HipL",new Vector3(swing-air,sideways*6,-3-sideways*12),ease);Rotate("HipR",new Vector3(-swing-air,sideways*6,3-sideways*12),ease);
            Rotate("KneeL",new Vector3(Mathf.Max(0,-swing)*.66f+air,0,0),ease);Rotate("KneeR",new Vector3(Mathf.Max(0,swing)*.66f+air,0,0),ease);
            Rotate("ShoulderL",new Vector3(-10-swing*.5f-cast*52,0,-8),ease);
            Rotate("ShoulderR",new Vector3(-10+swing*.3f-cast*25,0,8),ease);
            Rotate("ElbowL",new Vector3(-cast*35,0,0),ease);Rotate("ElbowR",new Vector3(-cast*25,0,0),ease);
            Rotate("Torso",new Vector3(-cast*4+forward*move*8+Mathf.Sin(Time.time*2)*1.2f,sideways*4,-swing*.065f-sideways*7),ease);
            Rotate("Head",new Vector3(Mathf.Sin(clock*.7f)*2-forward*move*2,sideways*5,swing*.065f),ease);
            Rotate("HoodFold",new Vector3(gait*9+Mathf.Sin(clock)*4,0,Mathf.Sin(clock*.8f)*5),ease);
            Rotate("Mantle",new Vector3(gait*13+cast*10,0,Mathf.Sin(clock)*6),ease);
            float phase=Mathf.Repeat(Time.time+actor.Slot*.77f,4.35f);
            float open=phase<.15f?1-Mathf.Sin(phase/.15f*Mathf.PI)*.9f:1;
            foreach(var key in new[]{"EyeL","EyeR"})if(bones.TryGetValue(key,out var t))t.localScale=Vector3.Scale(restScale[key],new Vector3(1,open,1));
        }
    }
}
