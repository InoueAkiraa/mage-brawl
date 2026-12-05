using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace BrawlArcano.Player {
    public sealed class ArcaneCamera:MonoBehaviour {
        public const int ViewmodelLayer=10;
        public Camera view;
        Camera weaponView;Transform staff;StaffRelic relic;StaffFocusFx focus;ArcaneActor actor;
        readonly LookDynamics look=new LookDynamics();
        readonly ViewmodelMotion motion=new ViewmodelMotion();
        float phase,trauma,kick,gait,eyeY,lastGround,groundBlend,airLanding,inspectAge=3,inspectSpan=1.45f;
        ArtifactPresentation inspectStyle;
        Vector3 staffRest,lastFeet,eyeXZ;
        bool eyeInitialized;
        public StaffRelic Relic=>relic;
        public StaffFocusFx Focus=>focus;
        public Camera WeaponCamera=>weaponView;
        public LookDynamics LookState=>look;
        public ViewmodelFrame Pose=>motion.Current;
        public StaffGesture Gesture=>motion.Gesture;
        public Transform StaffMount=>staff;
        public bool Inspecting=>inspectAge<inspectSpan;
        // A theatrical inspection of the impossible utensil, not a copied
        // weapon animation. No movement, aiming or cast command is blocked.
        public bool TryInspectArtifact(){
            if(!actor||!actor.State.Alive||actor.Dashing||!relic||string.IsNullOrEmpty(relic.FestivalArtifact))return false;
            inspectStyle=relic.Presentation;
            inspectSpan=inspectStyle==ArtifactPresentation.Blade?2.25f:inspectStyle==ArtifactPresentation.Classic?1.45f:2.05f;
            inspectAge=0;return true;
        }
        public void CancelInspect()=>inspectAge=3;
        public void Initialize(ArcaneActor a,ArtCatalog art){
            ClearActor();
            actor=a;view=GetComponent<Camera>();view.fieldOfView=78;view.nearClipPlane=.07f;view.farClipPlane=400;
            var overlay=new GameObject("First person optical layer",typeof(Camera));
            overlay.transform.SetParent(transform,false);
            weaponView=overlay.GetComponent<Camera>();weaponView.clearFlags=CameraClearFlags.Depth;weaponView.cullingMask=1<<ViewmodelLayer;
            weaponView.nearClipPlane=.025f;weaponView.farClipPlane=5;weaponView.fieldOfView=73;weaponView.allowHDR=true;weaponView.allowMSAA=true;
            var data=weaponView.GetUniversalAdditionalCameraData();data.renderType=CameraRenderType.Overlay;
            data.SetRenderer(1);data.renderShadows=false;data.renderPostProcessing=true;data.antialiasing=BrawlArcano.Gameplay.GraphicsQuality.CameraAA;data.requiresColorOption=CameraOverrideOption.Off;data.requiresDepthOption=CameraOverrideOption.Off;
            view.cullingMask&=~(1<<ViewmodelLayer);
            var baseData=view.GetUniversalAdditionalCameraData();baseData.cameraStack.Add(weaponView);baseData.renderPostProcessing=false;
            var g=new GameObject("First person staff mount");g.transform.SetParent(overlay.transform,false);
            var model=art.InstantiateModel("hero_staff_fp",g.transform);
            foreach(var t in g.GetComponentsInChildren<Transform>(true))t.gameObject.layer=ViewmodelLayer;
            foreach(var r in model.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=ShadowCastingMode.Off;
            StaffRelic.UseElementalMaterial(model,art.Material("StaffCrystal"));staff=g.transform;relic=g.AddComponent<StaffRelic>();relic.SetViewModel(ViewmodelLayer);
            staffRest=new Vector3(.51f,-.51f,.92f);
            staff.localPosition=staffRest;staff.localRotation=Quaternion.Euler(12,-10,-19);staff.localScale=Vector3.one*.68f;
            focus=new GameObject("Crystal • confirmed local conjuration").AddComponent<StaffFocusFx>();
            focus.Initialize(art,weaponView,staff);
            ResetLook();
        }
        public void ClearActor(){
            actor=null;relic=null;focus=null;CancelInspect();
            if(weaponView){
                if(view){
                    var data=view.GetUniversalAdditionalCameraData();data.cameraStack.Remove(weaponView);data.renderPostProcessing=true;
                }
                weaponView.enabled=false;Destroy(weaponView.gameObject);
            }else if(staff)Destroy(staff.gameObject);
            weaponView=null;staff=null;
        }
        public void ResetLook(){
            if(!actor)return;look.Reset(actor.transform.eulerAngles.y);lastGround=actor.transform.position.y;
            lastFeet=eyeXZ=actor.transform.position;eyeY=lastFeet.y;eyeInitialized=false;phase=trauma=kick=gait=groundBlend=airLanding=0;
            motion.Reset();CancelInspect();if(staff){staff.localPosition=staffRest;staff.localRotation=Quaternion.Euler(12,-10,-19);}
            if(relic)relic.ResetGrip();if(focus)focus.ResetFocus();
            if(view)view.fieldOfView=78;if(weaponView){weaponView.enabled=true;view.GetUniversalAdditionalCameraData().renderPostProcessing=false;}
        }
        /// <summary>Preserve look pitch/yaw, current pose and input/attack
        /// timing during a legitimate fictional world-rule relocation. The
        /// next same-tick aim query must not originate at the old position.</summary>
        public void NotifyRelocation(Vector3 previousFeet){
            if(!actor)return;
            var feet=actor.transform.position;var delta=feet-previousFeet;
            if(!GameData.Finite(delta.x)||!GameData.Finite(delta.y)||!GameData.Finite(delta.z))return;
            eyeY+=delta.y;eyeXZ+=delta;lastGround+=delta.y;lastFeet=feet;transform.position+=delta;
        }
        public void LookAt(Vector3 target){
            if(!actor)return;
            var direction=target-(actor.transform.position+Vector3.up*1.62f);
            if(direction.sqrMagnitude<.0001f)return;
            var angles=Quaternion.LookRotation(direction).eulerAngles;look.Reset(angles.y,angles.x>180?angles.x-360:angles.x);
        }
        public void Look(Vector2 delta){look.Add(delta.x,delta.y);motion.Input(delta);}
        public Vector3 FlatForward=>Quaternion.Euler(0,look.Yaw,0)*Vector3.forward;
        public Vector3 FlatRight=>Quaternion.Euler(0,look.Yaw,0)*Vector3.right;
        public void SelectStaff(Color color)=>relic?.Select(color);
        public void ConfirmChaosSwitch(){CancelInspect();motion.EquipmentSwitch();}
        public void ConfirmChaosAttack(bool blade){
            CancelInspect();motion.EquipmentAttack(blade);
            // Graphic energy response only: no simulation of a real weapon
            // or copied attack/inspection choreography.
            kick=blade?.18f:.48f;trauma=Mathf.Clamp01(trauma+(blade?.11f:.14f));
            relic?.Cast(blade?new Color(.71f,.84f,.95f):new Color(1,.71f,.32f));
        }
        public void ConfirmCast(SpellAsset spell){
            if(!spell)return;
            CancelInspect();motion.Cast(spell.spec);kick=Mathf.Clamp(.58f+spell.spec.cost*.013f,.65f,1);
            trauma=Mathf.Clamp01(trauma+.10f+Mathf.Min(.12f,spell.spec.cost*.003f));relic?.Cast(spell.Color);focus?.Confirm(spell);
        }
        public void Shake(float amount)=>trauma=Mathf.Clamp01(trauma+amount);
        public void Present(float dt){
            if(!actor||dt<=0)return;
            look.Step(dt);float yaw=look.Yaw,pitch=look.Pitch;
            var pos=actor.transform.position;var speed=new Vector2(actor.Velocity.x,actor.Velocity.z).magnitude;
            bool grounded=actor.Controller.enabled&&actor.Controller.isGrounded;
            if(grounded){phase=Mathf.Repeat(phase+speed*dt*Mathf.PI*2/2.12f,Mathf.PI*2);lastGround=pos.y;}
            gait=Mathf.Lerp(gait,grounded?Mathf.Clamp01(speed/7):0,1-Mathf.Exp(-12*dt));
            groundBlend=Mathf.Lerp(groundBlend,grounded?1:0,1-Mathf.Exp(-16*dt));
            // The camera stays strictly inside the actor envelope. A tiny
            // positional filter removes FixedUpdate stair-step jitter from
            // presentation; teleport and respawn snap immediately.
            if(!eyeInitialized||(pos-lastFeet).sqrMagnitude>4){eyeY=pos.y;eyeXZ=pos;eyeInitialized=true;}
            else {
                eyeY=Mathf.Lerp(eyeY,pos.y,1-Mathf.Exp(-(grounded?22:40)*dt));
                eyeXZ=Vector3.Lerp(eyeXZ,pos,1-Mathf.Exp(-48*dt));
            }
            eyeY=Mathf.Clamp(eyeY,pos.y-.16f,pos.y+.16f);
            var planar=eyeXZ-pos;planar.y=0;planar=Vector3.ClampMagnitude(planar,.105f);eyeXZ=pos+planar;lastFeet=pos;
            trauma=Mathf.Max(0,trauma-dt*1.65f);kick*=Mathf.Exp(-8.5f*dt);
            var relative=Quaternion.Inverse(Quaternion.Euler(0,yaw,0))*actor.Velocity;
            var frame=motion.Step(dt,relative,grounded,actor.Dashing);
            if(!relic||string.IsNullOrEmpty(relic.FestivalArtifact)||!actor.State.Alive||actor.Dashing)CancelInspect();
            inspectAge=Mathf.Min(3,inspectAge+dt);
            float inspect=Inspecting?Mathf.Sin(Mathf.PI*Mathf.Clamp01(inspectAge/inspectSpan)):0;
            inspect=inspect*inspect*(3-2*inspect); // bounded presentation ease

            airLanding=Mathf.Lerp(airLanding,frame.Land,1-Mathf.Exp(-19*dt));
            if(actor.State.Alive){
                float bob=(Mathf.Sin(phase*2)*.018f*gait*groundBlend)-airLanding*.035f;
                transform.position=new Vector3(eyeXZ.x,eyeY+1.62f+bob,eyeXZ.z)+FlatRight*Mathf.Cos(phase)*.012f*gait;
                float shake=trauma*trauma*1.20f,sample=Time.time*29;
                float sx=(Mathf.PerlinNoise(sample,.31f)-.5f)*2*shake;
                float sy=(Mathf.PerlinNoise(.56f,sample)-.5f)*2*shake;
                float roll=(Mathf.PerlinNoise(sample,1.43f)-.5f)*shake+Mathf.Sin(phase)*.20f*gait-Mathf.Clamp(relative.x/7,-1,1)*.65f;
                transform.rotation=Quaternion.Euler(pitch+sx-kick*.31f,yaw+sy,roll);
                view.fieldOfView=Mathf.Lerp(view.fieldOfView,actor.Dashing?81:78,1-Mathf.Exp(-9*dt));
                if(weaponView&&!weaponView.enabled){weaponView.enabled=true;view.GetUniversalAdditionalCameraData().renderPostProcessing=false;}
                if(staff){
                    staff.gameObject.SetActive(true);
                    // The modern artifact is brought inward and turned to
                    // reveal optical/mechanical details. Original, distinct
                    // two-second inspect; hand and crystal share the mount.
                    var inspectOffset=inspectStyle switch {
                        ArtifactPresentation.Blade=>new Vector3(-.24f,.015f,.13f),
                        ArtifactPresentation.Emitter=>new Vector3(-.20f,.075f,.015f),
                        ArtifactPresentation.Modern=>new Vector3(-.225f,.105f,-.025f),
                        _=>new Vector3(-.095f,.045f,-.035f)};
                    var inspectAngles=inspectStyle switch {
                        ArtifactPresentation.Blade=>new Vector3(24,-82,53),
                        ArtifactPresentation.Emitter=>new Vector3(-9,89,-39),
                        ArtifactPresentation.Modern=>new Vector3(-18,104,-27),
                        _=>new Vector3(-12,31,-12)};
                    if(inspectStyle==ArtifactPresentation.Blade)inspectAngles+=new Vector3(0,16,-13)*Mathf.Sin(Mathf.PI*2*inspectAge/inspectSpan)*inspect;
                    // The longer fictional blade tilts away from the center
                    // of the view even at rest. The hand, grip and mesh share
                    // a single mount; no broken fingers or detached equipment.
                    var chaosRest=relic?.Presentation==ArtifactPresentation.Blade?new Vector3(.055f,-.105f,.075f):Vector3.zero;
                    staff.localPosition=Vector3.Lerp(staff.localPosition,staffRest+chaosRest+frame.Offset+inspectOffset*inspect,1-Mathf.Exp(-24*dt));
                    staff.localRotation=Quaternion.Slerp(staff.localRotation,Quaternion.Euler(new Vector3(12,-10,-19)+(relic?.Presentation==ArtifactPresentation.Blade?new Vector3(14,0,-12):Vector3.zero)+frame.Euler+inspectAngles*inspect),1-Mathf.Exp(-25*dt));
                    relic?.PresentGrip(frame.Grip,frame.Pendant,dt);focus?.Present(dt);
                }
            }else{
                if(weaponView&&weaponView.enabled){weaponView.enabled=false;view.GetUniversalAdditionalCameraData().renderPostProcessing=true;}
                if(staff)staff.gameObject.SetActive(false);
                var target=new Vector3(pos.x,Mathf.Max(-.3f,lastGround),pos.z)+Vector3.up*.6f;
                transform.position=Vector3.Lerp(transform.position,target-FlatForward*6+Vector3.up*3.75f,1-Mathf.Exp(-3.5f*dt));
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(target-transform.position),1-Mathf.Exp(-5*dt));
                view.fieldOfView=Mathf.Lerp(view.fieldOfView,78,1-Mathf.Exp(-8*dt));
            }
        }
    }
}
