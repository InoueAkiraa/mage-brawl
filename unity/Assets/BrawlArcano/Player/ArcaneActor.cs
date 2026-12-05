using BrawlArcano.Core;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.Player {
    [RequireComponent(typeof(CharacterController))]
    public sealed class ArcaneActor : MonoBehaviour {
        public Transform visual;
        public FamiliarPose pose;
        public StaffRelic staffRelic;
        public CombatState State {get;private set;}
        public string[] Loadout {get;private set;}
        public string RitualId {get;private set;}
        public string DisplayName {get;private set;}
        public int Slot {get;set;}
        public bool Local {get;private set;}
        public float RespawnAt {get;set;}
        public bool DeathPresented {get;set;}
        public CharacterController Controller {get;private set;}
        public Vector3 Velocity {get;private set;}
        public bool Dashing=>dashLeft>0;
        public Vector3 DeathImpulse {get;private set;}
        public void RememberFatalImpulse(Vector3 force){if(!State.Alive)DeathImpulse=force;}
        public Vector3 Center=>transform.position+Vector3.up*1f;
        public float DashRemaining(float time)=>Mathf.Max(0,dashReady-time);
        PlayerSpec tuning;
        float dashReady,dashLeft,knockLeft;
        Vector3 dashDir;
        public void Initialize(string id,string displayName,int team,PlayerSpec player,CombatSpec rules,string[] loadout,string ritual,bool local)
        {
            Controller=GetComponent<CharacterController>();tuning=player;Local=local;DisplayName=displayName;
            Loadout=loadout;RitualId=ritual;State=new CombatState(id,team,player,rules,loadout);
            if(Local)foreach(var r in visual.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
            else foreach(var r in visual.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.On;
            if(pose)pose.Initialize(this);
        }
        public void Respawn(Vector3 position)
        {
            Controller.enabled=false;transform.position=position;
            var inward=-new Vector3(position.x,0,position.z);if(inward.sqrMagnitude>0)transform.rotation=Quaternion.LookRotation(inward);
            State.Respawn();Velocity=Vector3.zero;DeathImpulse=Vector3.zero;dashLeft=dashReady=knockLeft=0;DeathPresented=false;
            visual.gameObject.SetActive(true);pose?.ResetPose();Controller.enabled=true;
        }
        public void PresentDeath(){
            Controller.enabled=false;visual.gameObject.SetActive(false);DeathPresented=true;
        }
        public void CastPose(Color color){pose?.Cast();staffRelic?.Cast(color);}
        public void Impulse(Vector3 force,float clock,bool hostile=true)
        {
            if(!State.Alive)return;
            if(hostile){force*=State.KnockScale(clock);pose?.Impact(force,force.magnitude*.16f);}
            Velocity=new Vector3(Velocity.x+force.x,Mathf.Max(Velocity.y,0)+force.y,Velocity.z+force.z);
            knockLeft=.40f;dashLeft=0;
        }
        public void Pull(Vector3 force)=>Velocity+=force;
        public void Step(Vector3 wish,bool jump,bool dash,float dt,float clock,float gravity,float friction,ArenaRuntime arena)
        {
            if(!State.Alive||!Controller.enabled)return;
            if(State.Stun>0){wish=Vector3.zero;jump=dash=false;}
            wish=Vector3.ClampMagnitude(new Vector3(wish.x,0,wish.z),1);
            var grounded=Controller.isGrounded;
            if(grounded)Controller.Move(arena.GroundDelta(transform.position));
            if(dash&&clock>=dashReady){dashLeft=tuning.dashTime;dashReady=clock+tuning.dashCooldown;dashDir=wish.sqrMagnitude>.01f?wish.normalized:transform.forward;}
            var v=Velocity;
            if(dashLeft>0){dashLeft-=dt;v.x=dashDir.x*tuning.dashSpeed;v.z=dashDir.z*tuning.dashSpeed;v.y=Mathf.Max(v.y,0);}
            else{
                var speed=tuning.moveSpeed*State.SlowMultiplier;
                float accel=knockLeft>0?4:(grounded?60*friction:14);knockLeft=Mathf.Max(0,knockLeft-dt);
                var horizontal=Vector3.MoveTowards(new Vector3(v.x,0,v.z),wish*speed,accel*dt);v.x=horizontal.x;v.z=horizontal.z;
                if(grounded&&v.y<=0)v.y=jump?tuning.jumpVelocity:-1.5f;else v.y-=25*gravity*dt;
            }
            var flags=Controller.Move(v*dt);
            if((flags&CollisionFlags.Above)!=0&&v.y>0)v.y=0;
            if((flags&CollisionFlags.Below)!=0&&v.y<0)v.y=-1.5f;
            Velocity=v;
        }
    }
}
