using BrawlArcano.Art;
using UnityEngine;
namespace BrawlArcano.Player {
    public sealed class ArcaneCamera:MonoBehaviour {
        public Camera view;
        Transform staff;StaffRelic relic;ArcaneActor actor;
        float yaw,pitch,phase,trauma,kick,gait,eyeY,lastGround,groundBlend;
        Vector3 staffRest,lastFeet,lookSway;
        bool eyeInitialized;
        public StaffRelic Relic=>relic;
        public void Initialize(ArcaneActor a,ArtCatalog art){
            if(staff)Destroy(staff.gameObject);
            actor=a;view=GetComponent<Camera>();view.fieldOfView=78;view.nearClipPlane=.07f;view.farClipPlane=400;
            var g=new GameObject("First person staff mount");g.transform.SetParent(transform,false);
            var model=art.InstantiateModel("hero_staff_fp",g.transform);
            StaffRelic.UseElementalMaterial(model,art.Material("StaffCrystal"));staff=g.transform;relic=g.AddComponent<StaffRelic>();
            staffRest=new Vector3(.49f,-.53f,.84f);
            staff.localPosition=staffRest;staff.localRotation=Quaternion.Euler(12,-10,-19);
            staff.localScale=Vector3.one*.68f;ResetLook();
        }
        public void ClearActor(){actor=null;relic=null;if(staff){Destroy(staff.gameObject);staff=null;}}
        public void ResetLook(){
            if(!actor)return;yaw=actor.transform.eulerAngles.y;pitch=0;lastGround=actor.transform.position.y;
            lastFeet=actor.transform.position;eyeY=lastFeet.y;eyeInitialized=false;phase=trauma=kick=gait=groundBlend=0;lookSway=Vector3.zero;
            if(view)view.fieldOfView=78;
        }
        public void LookAt(Vector3 target){
            if(!actor)return;
            var direction=target-(actor.transform.position+Vector3.up*1.62f);
            var angles=Quaternion.LookRotation(direction).eulerAngles;yaw=angles.y;pitch=angles.x>180?angles.x-360:angles.x;
        }
        public void Look(Vector2 delta){
            yaw+=delta.x*.12f;pitch=Mathf.Clamp(pitch-delta.y*.12f,-86,86);
            lookSway.x=Mathf.Clamp(lookSway.x+delta.x*.0008f,-.035f,.035f);
            lookSway.y=Mathf.Clamp(lookSway.y-delta.y*.00065f,-.025f,.025f);
        }
        public Vector3 FlatForward=>Quaternion.Euler(0,yaw,0)*Vector3.forward;
        public Vector3 FlatRight=>Quaternion.Euler(0,yaw,0)*Vector3.right;
        public void SelectStaff(Color color)=>relic?.Select(color);
        public void Kick(Color color,float amount=.13f){kick=1;trauma=Mathf.Clamp01(trauma+amount);relic?.Cast(color);}
        public void Shake(float amount)=>trauma=Mathf.Clamp01(trauma+amount);
        public void Present(float dt){
            if(!actor||dt<=0)return;
            var pos=actor.transform.position;var speed=new Vector2(actor.Velocity.x,actor.Velocity.z).magnitude;
            bool grounded=actor.Controller.enabled&&actor.Controller.isGrounded;
            if(grounded){phase=Mathf.Repeat(phase+speed*dt*Mathf.PI*2/2.12f,Mathf.PI*2);lastGround=pos.y;}
            gait=Mathf.Lerp(gait,grounded?Mathf.Clamp01(speed/7):0,1-Mathf.Exp(-11*dt));
            groundBlend=Mathf.Lerp(groundBlend,grounded?1:0,1-Mathf.Exp(-14*dt));
            // Only the vertical floor offset is smoothed, with a tight bound.
            // Mouse yaw/pitch and planar location are immediate, not an inertial camera.
            if(!eyeInitialized||(pos-lastFeet).sqrMagnitude>4){eyeY=pos.y;eyeInitialized=true;}
            else eyeY=Mathf.Lerp(eyeY,pos.y,1-Mathf.Exp(-(grounded?18:36)*dt));
            eyeY=Mathf.Clamp(eyeY,pos.y-.18f,pos.y+.18f);lastFeet=pos;
            trauma=Mathf.Max(0,trauma-dt*1.65f);kick=Mathf.MoveTowards(kick,0,dt*4.8f);
            lookSway=Vector3.Lerp(lookSway,Vector3.zero,1-Mathf.Exp(-11*dt));
            if(actor.State.Alive){
                float bob=Mathf.Sin(phase*2)*.022f*gait*groundBlend;
                transform.position=new Vector3(pos.x,eyeY+1.62f+bob,pos.z)+FlatRight*Mathf.Cos(phase)*.015f*gait;
                float shake=trauma*trauma*1.20f;
                float sample=Time.time*29;
                // Zero-centred noise, no positive angular bias after impacts.
                float sx=(Mathf.PerlinNoise(sample,.31f)-.5f)*2*shake;
                float sy=(Mathf.PerlinNoise(.56f,sample)-.5f)*2*shake;
                float roll=(Mathf.PerlinNoise(sample,1.43f)-.5f)*shake+Mathf.Sin(phase)*.24f*gait;
                transform.rotation=Quaternion.Euler(pitch+sx-kick*.48f,yaw+sy,roll);
                view.fieldOfView=Mathf.Lerp(view.fieldOfView,actor.Dashing?81:78,1-Mathf.Exp(-9*dt));
                if(staff){
                    staff.gameObject.SetActive(true);
                    var offset=new Vector3(Mathf.Cos(phase)*gait*.017f,-Mathf.Sin(phase*2)*gait*.018f,-kick*.13f)+lookSway;
                    staff.localPosition=Vector3.Lerp(staff.localPosition,staffRest+offset,1-Mathf.Exp(-17*dt));
                    staff.localRotation=Quaternion.Slerp(staff.localRotation,Quaternion.Euler(12-kick*15,-10-lookSway.x*95,-19+gait*Mathf.Cos(phase)*1.6f),1-Mathf.Exp(-18*dt));
                }
            }else{
                if(staff)staff.gameObject.SetActive(false);
                var target=new Vector3(pos.x,Mathf.Max(-.3f,lastGround),pos.z)+Vector3.up*.6f;
                transform.position=Vector3.Lerp(transform.position,target-FlatForward*6+Vector3.up*3.75f,1-Mathf.Exp(-3.5f*dt));
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(target-transform.position),1-Mathf.Exp(-5*dt));
                view.fieldOfView=Mathf.Lerp(view.fieldOfView,78,1-Mathf.Exp(-8*dt));
            }
        }
    }
}
