using BrawlArcano.Art;
using UnityEngine;
namespace BrawlArcano.Player {
    public sealed class ArcaneCamera : MonoBehaviour {
        public Camera view;
        Transform staff;ArcaneActor actor;float yaw,pitch,bob,trauma,kick;float lastGround;
        Vector3 staffRest;
        public void Initialize(ArcaneActor a,ArtCatalog art){
            if(staff)Destroy(staff.gameObject);
            actor=a;view=GetComponent<Camera>();view.fieldOfView=78;view.nearClipPlane=.07f;view.farClipPlane=400;
            var g=new GameObject("First person staff mount");g.transform.SetParent(transform,false);
            art.InstantiateModel("familiar_staff_fp",g.transform);staff=g.transform;
            staffRest=new Vector3(.40f,-.47f,.75f);staff.localPosition=staffRest;staff.localRotation=Quaternion.Euler(12,-10,-16);
            staff.localScale=Vector3.one*.65f;ResetLook();
        }
        public void ClearActor(){actor=null;if(staff){Destroy(staff.gameObject);staff=null;}}
        public void ResetLook(){yaw=actor.transform.eulerAngles.y;pitch=0;lastGround=actor.transform.position.y;}
        public void LookAt(Vector3 target){
            var direction=target-(actor.transform.position+Vector3.up*1.62f);
            var angles=Quaternion.LookRotation(direction).eulerAngles;
            yaw=angles.y;pitch=angles.x>180?angles.x-360:angles.x;
        }
        public void Look(Vector2 delta){yaw+=delta.x*.12f;pitch=Mathf.Clamp(pitch-delta.y*.12f,-86,86);}
        public Vector3 FlatForward=>Quaternion.Euler(0,yaw,0)*Vector3.forward;
        public Vector3 FlatRight=>Quaternion.Euler(0,yaw,0)*Vector3.right;
        public void Kick(float amount=.15f){kick=1;trauma=Mathf.Clamp01(trauma+amount);}
        public void Shake(float amount)=>trauma=Mathf.Clamp01(trauma+amount);
        public void Present(float dt){
            if(actor==null)return;
            var pos=actor.transform.position;var speed=new Vector2(actor.Velocity.x,actor.Velocity.z).magnitude;
            float gait=Mathf.Clamp01(speed/7);bob+=dt*(8+gait*4);
            float y=1.62f+(actor.Controller.enabled&&actor.Controller.isGrounded?Mathf.Sin(bob)*.035f*gait:0);
            trauma=Mathf.Max(0,trauma-dt*1.7f);kick=Mathf.MoveTowards(kick,0,dt*5);
            if(actor.State.Alive){
                transform.position=pos+Vector3.up*y+FlatRight*Mathf.Cos(bob*.5f)*.018f*gait;
                float shake=trauma*trauma*1.6f;
                transform.rotation=Quaternion.Euler(pitch+Mathf.PerlinNoise(Time.time*31,0)*shake-kick*.7f,yaw,Mathf.Sin(bob*.5f)*.35f*gait);
                staff.gameObject.SetActive(true);
                staff.localPosition=Vector3.Lerp(staff.localPosition,staffRest+new Vector3(Mathf.Cos(bob*.5f)*gait*.018f,Mathf.Sin(bob)*gait*.021f,-kick*.19f),1-Mathf.Exp(-15*dt));
                staff.localRotation=Quaternion.Euler(12-kick*19,-10,-16+gait*Mathf.Cos(bob)*1.8f);
                lastGround=pos.y;
            }else{
                staff.gameObject.SetActive(false);
                var target=new Vector3(pos.x,Mathf.Max(-.3f,lastGround),pos.z);
                transform.position=Vector3.Lerp(transform.position,target-FlatForward*7+Vector3.up*5,1-Mathf.Exp(-3*dt));
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(target-transform.position),1-Mathf.Exp(-4*dt));
            }
        }
    }
}
