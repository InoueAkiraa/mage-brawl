using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.Player {
    public enum StaffGesture {Thrust,Heave,Sweep,Brace,Invocation,Leap,EnergyPulse,BladeArc}
    public readonly struct ViewmodelFrame {
        public readonly Vector3 Offset,Euler;
        public readonly Vector2 Pendant;
        public readonly float Grip,CastPulse,Gait,Land,Dash;
        public ViewmodelFrame(Vector3 offset,Vector3 euler,Vector2 pendant,float grip,float cast,float gait,float land,float dash){
            Offset=offset;Euler=euler;Pendant=pendant;Grip=grip;CastPulse=cast;Gait=gait;Land=land;Dash=dash;
        }
    }
    /// <summary>Visual-only animation mixer. Position/angle bounds keep every
    /// gesture out of the sightline. A cast starts on the accepted gameplay
    /// event, never on speculative input or by delaying a projectile.</summary>
    public sealed class ViewmodelMotion {
        float phase,clock,gait,landing,dash,air,castAge=1,castStrength=1,lastVertical,switchAge=1;
        bool groundedBefore,initialized;
        Vector2 lookImpulse,travel;
        StaffGesture gesture;
        public StaffGesture Gesture=>gesture;
        public ViewmodelFrame Current{get;private set;}
        static float Ease(float rate,float dt)=>1-Mathf.Exp(-rate*dt);
        static float S(float from,float to,float x)=>Mathf.SmoothStep(0,1,Mathf.Clamp01((x-from)/(to-from)));
        public void Reset(){
            phase=clock=gait=landing=dash=air=lastVertical=0;castAge=1;castStrength=1;switchAge=1;
            gesture=StaffGesture.Thrust;groundedBefore=initialized=false;lookImpulse=travel=Vector2.zero;Current=default;
        }
        public void Input(Vector2 pixels){
            // Integrated pointer movement is independent of frame count; the
            // weapon lags gently while the actual view filter remains short.
            lookImpulse+=pixels*.12f*.64f;
            lookImpulse.x=Mathf.Clamp(lookImpulse.x,-7,7);lookImpulse.y=Mathf.Clamp(lookImpulse.y,-5.5f,5.5f);
        }
        public void Cast(SpellSpec spell){
            castAge=0;
            castStrength=spell==null?1:Mathf.Clamp(.66f+spell.cost*.014f+spell.damage*.004f,.70f,1.18f);
            gesture=spell?.type switch {
                "lob"=>StaffGesture.Heave,"nova"=>StaffGesture.Sweep,"wall"=>StaffGesture.Brace,
                "self"=>StaffGesture.Invocation,"leap"=>StaffGesture.Leap,_=>StaffGesture.Thrust
            };
        }
        public void EquipmentSwitch(){switchAge=0;castAge=2;}
        public void EquipmentAttack(bool blade){
            castAge=0;castStrength=1;
            gesture=blade?StaffGesture.BladeArc:StaffGesture.EnergyPulse;
        }
        public ViewmodelFrame Step(float dt,Vector3 localVelocity,bool grounded,bool dashing){
            if(!(dt>0))return Current;
            clock+=dt;castAge=Mathf.Min(2,castAge+dt);switchAge=Mathf.Min(1,switchAge+dt);
            float speed=new Vector2(localVelocity.x,localVelocity.z).magnitude;
            if(grounded)phase=Mathf.Repeat(phase+speed*dt*2*Mathf.PI/2.12f,Mathf.PI*2);
            gait=Mathf.Lerp(gait,grounded?Mathf.Clamp01(speed/7):0,Ease(13,dt));
            dash=Mathf.Lerp(dash,dashing?1:0,Ease(dashing?15:9,dt));
            air=Mathf.Lerp(air,grounded?0:Mathf.Clamp(localVelocity.y/8,-1,1),Ease(14,dt));
            if(initialized&&grounded&&!groundedBefore)landing=Mathf.Clamp01(.32f+Mathf.Abs(Mathf.Min(0,lastVertical))*.062f);
            initialized=true;groundedBefore=grounded;lastVertical=localVelocity.y;
            landing*=Mathf.Exp(-8.5f*dt);
            travel=Vector2.Lerp(travel,Vector2.ClampMagnitude(new Vector2(localVelocity.x,localVelocity.z)/7,1),Ease(12,dt));
            lookImpulse*=Mathf.Exp(-13*dt);
            float stride=Mathf.Sin(phase),step=Mathf.Cos(phase*2),breathe=Mathf.Sin(clock*1.65f);
            var p=new Vector3(stride*.024f*gait-travel.x*.018f+lookImpulse.x*.0052f,
                -step*.019f*gait+breathe*.006f*(1-gait)-landing*.057f-air*.035f-dash*.045f-lookImpulse.y*.005f,
                Mathf.Cos(phase)*gait*.019f-travel.y*.023f-dash*.082f);
            var r=new Vector3(-air*4.7f+landing*5.5f+step*gait*1.6f-lookImpulse.y*.65f+dash*9,
                -lookImpulse.x*.82f+travel.x*3.8f,
                stride*gait*2.9f-travel.x*3.1f-lookImpulse.x*.36f-dash*8);
            // A short driven strike, a counter-motion and a softer recovery.
            float drive=S(0,.050f,castAge)*(1-S(.064f,.19f,castAge));
            float recoil=S(.045f,.105f,castAge)*(1-S(.11f,.33f,castAge));
            float settle=S(.17f,.24f,castAge)*(1-S(.245f,.46f,castAge));
            float w=castStrength,grip=Mathf.Clamp01(.14f+drive*.65f+recoil*.45f+dash*.20f);
            switch(gesture){
                case StaffGesture.BladeArc: p+=new Vector3(-.052f*drive+.06f*recoil,.028f*drive-.025f*settle,.06f*drive-.055f*recoil)*w;r+=new Vector3(12*drive-8*recoil,-20*drive+15*recoil,-23*drive+11*settle)*w;break;
                case StaffGesture.EnergyPulse: p+=new Vector3(-.012f*drive,.012f*drive,-.10f*recoil+.025f*drive)*w;r+=new Vector3(-5*drive+9*recoil,1.5f*drive,-3*recoil)*w;break;
                case StaffGesture.Heave: p+=new Vector3(.020f*drive,.068f*drive-.018f*recoil,.025f*drive-.115f*recoil)*w;r+=new Vector3(-18*drive+10*recoil,3*drive,-9*drive+4*settle)*w;break;
                case StaffGesture.Sweep: p+=new Vector3(.056f*drive-.018f*settle,.025f*drive,-.10f*recoil)*w;r+=new Vector3(-8*drive,-13*drive+5*recoil,-13*drive+5*settle)*w;break;
                case StaffGesture.Brace: p+=new Vector3(.023f*drive,.038f*drive,-.12f*recoil)*w;r+=new Vector3(-8*drive+8*recoil,3*drive,-6*drive)*w;break;
                case StaffGesture.Invocation: p+=new Vector3(-.039f*drive,.043f*drive,-.077f*drive-.058f*recoil)*w;r+=new Vector3(-9*drive,9*drive,10*drive-3*settle)*w;break;
                case StaffGesture.Leap: p+=new Vector3(.040f*drive,-.042f*drive-.037f*recoil,.044f*drive-.092f*recoil)*w;r+=new Vector3(10*drive-6*recoil,-5*drive,-15*drive)*w;break;
                default: p+=new Vector3(.010f*drive,.024f*drive,.056f*drive-.123f*recoil)*w;r+=new Vector3(-12*drive+7*recoil,-2*drive,-5*drive+3*settle)*w;break;
            }
            // Original short dip and recovery when an alternate virtual
            // instrument appears. Presentation only; no equipment procedure.
            float exchange=S(0,.055f,switchAge)*(1-S(.105f,.31f,switchAge));
            p+=new Vector3(.023f,-.115f,-.049f)*exchange;
            r+=new Vector3(16,5,-9)*exchange;
            p.x=Mathf.Clamp(p.x,-.073f,.11f);p.y=Mathf.Clamp(p.y,-.14f,.12f);p.z=Mathf.Clamp(p.z,-.21f,.09f);
            r.x=Mathf.Clamp(r.x,-24,23);r.y=Mathf.Clamp(r.y,-21,21);r.z=Mathf.Clamp(r.z,-25,18);
            var pend=new Vector2(Mathf.Clamp(lookImpulse.y*2+stride*gait*7+drive*16,-24,24),
                Mathf.Clamp(-lookImpulse.x*2+travel.x*10+Mathf.Sin(clock*6)*recoil*12,-26,26));
            Current=new ViewmodelFrame(p,r,pend,grip,Mathf.Max(drive,recoil),gait,landing,dash);
            return Current;
        }
    }
}
