using System.Collections.Generic;
using UnityEngine;
namespace BrawlArcano.Player {
    /// <summary>Procedural animation on the original imported 17-bone non-humanoid rig.</summary>
    public sealed class FamiliarPose : MonoBehaviour {
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> rest=new Dictionary<string,Quaternion>();
        readonly Dictionary<string,Vector3> restScale=new Dictionary<string,Vector3>();
        ArcaneActor actor;float clock,cast;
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
            float gait=Mathf.Clamp01(new Vector2(vel.x,vel.z).magnitude/7f);clock+=dt*(3+gait*8);
            cast=Mathf.MoveTowards(cast,0,dt*3.5f);float ease=1-Mathf.Exp(-17*dt);
            float swing=Mathf.Sin(clock)*gait*40,air=actor.Controller.isGrounded?0:12;
            Rotate("HipL",new Vector3(swing-air,0,-3),ease);Rotate("HipR",new Vector3(-swing-air,0,3),ease);
            Rotate("KneeL",new Vector3(Mathf.Max(0,-swing)*.66f+air,0,0),ease);Rotate("KneeR",new Vector3(Mathf.Max(0,swing)*.66f+air,0,0),ease);
            Rotate("ShoulderL",new Vector3(-10-swing*.5f-cast*52,0,-8),ease);
            Rotate("ShoulderR",new Vector3(-10+swing*.3f-cast*25,0,8),ease);
            Rotate("ElbowL",new Vector3(-cast*35,0,0),ease);Rotate("ElbowR",new Vector3(-cast*25,0,0),ease);
            Rotate("Torso",new Vector3(-cast*4,0,-swing*.045f),ease);
            Rotate("Head",new Vector3(Mathf.Sin(clock*.7f)*2,0,swing*.05f),ease);
            Rotate("HoodFold",new Vector3(gait*9+Mathf.Sin(clock)*4,0,Mathf.Sin(clock*.8f)*5),ease);
            Rotate("Mantle",new Vector3(gait*13+cast*10,0,Mathf.Sin(clock)*6),ease);
            float phase=Mathf.Repeat(Time.time+actor.Slot*.77f,4.35f);
            float open=phase<.15f?1-Mathf.Sin(phase/.15f*Mathf.PI)*.9f:1;
            foreach(var key in new[]{"EyeL","EyeR"})if(bones.TryGetValue(key,out var t))t.localScale=Vector3.Scale(restScale[key],new Vector3(1,open,1));
        }
    }
}
