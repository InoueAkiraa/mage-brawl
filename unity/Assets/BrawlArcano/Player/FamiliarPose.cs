using System.Collections.Generic;
using UnityEngine;
namespace BrawlArcano.Player {
    /// <summary>Speed-driven additive gait on the retargeted source skeleton.
    /// CharacterController and combat state remain authoritative.</summary>
    public sealed class FamiliarPose:MonoBehaviour {
        readonly Dictionary<string,Transform> bones=new Dictionary<string,Transform>();
        readonly Dictionary<string,Quaternion> rest=new Dictionary<string,Quaternion>(),basis=new Dictionary<string,Quaternion>();
        readonly Dictionary<string,Vector3> restScale=new Dictionary<string,Vector3>();
        ArcaneActor actor;float phase,clock,cast,bob,gait,landing,hit;bool wasGrounded;
        Vector3 hitDirection;
        public float Gait=>gait;
        public float CastWeight=>cast;
        public void Initialize(ArcaneActor a){
            actor=a;bones.Clear();rest.Clear();basis.Clear();restScale.Clear();
            foreach(var t in a.visual.GetComponentsInChildren<Transform>(true)){
                if(bones.ContainsKey(t.name))continue;
                bones[t.name]=t;rest[t.name]=t.localRotation;restScale[t.name]=t.localScale;
                basis[t.name]=Quaternion.Inverse(a.transform.rotation)*t.rotation;
            }
            ResetPose();
        }
        public void ResetPose(){
            phase=cast=bob=gait=landing=hit=0;wasGrounded=false;
            foreach(var pair in bones){pair.Value.localRotation=rest[pair.Key];pair.Value.localScale=restScale[pair.Key];}
            if(actor)actor.visual.localPosition=Vector3.zero;
        }
        public void Cast(){cast=1;}
        public void Impact(Vector3 world,float strength){
            if(!actor)return;hit=Mathf.Max(hit,Mathf.Clamp01(strength));
            hitDirection=actor.transform.InverseTransformDirection(world.sqrMagnitude>.001f?world.normalized:-actor.transform.forward);
        }
        void Rotate(string key,Vector3 degrees,float ease){
            if(!bones.TryGetValue(key,out var t))return;
            // Source FBX rigs may have different roll axes. Apply the desired
            // actor-space rotation in the rest bone basis, not assumed Euler axes.
            var delta=Quaternion.Inverse(basis[key])*Quaternion.Euler(degrees)*basis[key];
            t.localRotation=Quaternion.Slerp(t.localRotation,rest[key]*delta,ease);
        }
        public void Sample(float dt){
            if(!actor||actor.State==null||!actor.State.Alive)return;
            var velocity=actor.Velocity;var local=actor.transform.InverseTransformDirection(velocity);
            float speed=new Vector2(velocity.x,velocity.z).magnitude;
            bool grounded=actor.Controller.enabled&&actor.Controller.isGrounded;
            float target=grounded?Mathf.Clamp01(speed/6.7f):0;
            gait=Mathf.Lerp(gait,target,1-Mathf.Exp(-10*dt));
            if(grounded)phase=Mathf.Repeat(phase+speed*dt*Mathf.PI*2/2.12f,Mathf.PI*2);
            if(grounded&&!wasGrounded&&clock>.12f)landing=1;
            wasGrounded=grounded;clock+=dt;
            landing=Mathf.MoveTowards(landing,0,dt*6.5f);cast=Mathf.MoveTowards(cast,0,dt*3.2f);hit=Mathf.MoveTowards(hit,0,dt*3.3f);
            float fwd=Mathf.Clamp(local.z/Mathf.Max(1,speed),-1,1),side=Mathf.Clamp(local.x/Mathf.Max(1,speed),-1,1);
            float sin=Mathf.Sin(phase),cos=Mathf.Cos(phase),ease=1-Mathf.Exp(-18*dt);
            float stride=sin*gait*(22+14*Mathf.Abs(fwd));
            float air=grounded?0:Mathf.Clamp(15+velocity.y*.7f,7,32);
            float dash=actor.Dashing?1:0;
            float recoil=cast*cast,knock=hit*hit;
            float vertical=grounded?(.015f+.045f*Mathf.Abs(sin))*gait-.055f*landing:0;
            bob=Mathf.Lerp(bob,vertical,1-Mathf.Exp(-17*dt));actor.visual.localPosition=Vector3.up*bob;
            for(int j=0;j<2;j++){
                string leg=j==0?"L":"R";float sign=j==0?-1:1;
                float swing=stride*sign*fwd;
                float lift=Mathf.Max(0,cos*sign)*gait;
                Rotate("Hip"+leg,new Vector3(swing-air+dash*17,0,-side*(11+13*lift)+sign*2),ease);
                Rotate("Knee"+leg,new Vector3(lift*39+air*.66f+landing*9,0,0),ease);
                Rotate("Foot"+leg,new Vector3(-lift*24-swing*.21f+air*.23f,0,side*6),ease);
            }
            Rotate("ShoulderL",new Vector3(-9-stride*.54f*fwd-recoil*32+knock*18,side*9,-9-knock*21),ease);
            Rotate("ShoulderR",new Vector3(-8+stride*.25f*fwd-recoil*39+knock*15,side*4,6+knock*20),ease);
            Rotate("ElbowL",new Vector3(-8-recoil*30-gait*5,0,-3),ease);
            Rotate("ElbowR",new Vector3(-7-recoil*23-gait*6,0,4),ease);
            Rotate("HandR",new Vector3(recoil*17,0,-recoil*8),ease);
            Rotate("Torso",new Vector3(fwd*gait*7+dash*12-recoil*9+knock*hitDirection.z*15+landing*7,side*3,-side*gait*9-sin*2.3f*gait-knock*hitDirection.x*14),ease);
            Rotate("Head",new Vector3(-fwd*gait*3+Mathf.Sin(clock*1.7f)*1.7f+knock*13,side*7,sin*2*gait+knock*hitDirection.x*9),ease);
            Rotate("HoodFold",new Vector3(gait*7+dash*19-recoil*8+knock*14,side*7,sin*8*gait+Mathf.Sin(clock*3)*2),ease*.72f);
            Rotate("Mantle",new Vector3(-gait*11-dash*21+recoil*4,side*9,sin*7*gait),ease*.65f);
            Rotate("CapeTip",new Vector3(-gait*17-dash*24+Mathf.Sin(phase+.65f)*gait*10,side*10,-cos*gait*8),ease*.56f);
            Rotate("BrowL",new Vector3(-recoil*5+knock*8,0,3+knock*8),ease);
            Rotate("BrowR",new Vector3(-recoil*5+knock*8,0,-3-knock*8),ease);
            float blink=Mathf.Repeat(clock+actor.Slot*.91f,3.65f+actor.Slot*.14f);
            float open=blink<.16f?1-Mathf.Sin(blink/.16f*Mathf.PI)*.91f:1;
            open=Mathf.Min(open,1-knock*.48f);
            foreach(var key in new[]{"EyeL","EyeR"})if(bones.TryGetValue(key,out var eye)){
                // Eye scale in the bone's actor-oriented vertical axis.
                var localUp=Quaternion.Inverse(basis[key])*Vector3.up;
                eye.localScale=Vector3.Scale(restScale[key],Vector3.one-new Vector3(Mathf.Abs(localUp.x),Mathf.Abs(localUp.y),Mathf.Abs(localUp.z))*(1-open));
            }
        }
        void LateUpdate(){Sample(Time.deltaTime);}
    }
}
