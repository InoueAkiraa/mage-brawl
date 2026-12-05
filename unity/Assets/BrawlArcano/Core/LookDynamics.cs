using System;
namespace BrawlArcano.Core {
    /// <summary>Short, bounded, frame-rate independent mouse filtering.
    /// Input is integrated exactly into the target; only presentation eases.
    /// Locomotion and the visible ray share the presented yaw. No Unity dependency.</summary>
    public sealed class LookDynamics {
        public const float Sensitivity=.12f,PitchLimit=86,HalfLife=.012f,MaxYawLag=4.0f,MaxPitchLag=3.0f;
        public float Yaw {get;private set;}
        public float Pitch {get;private set;}
        public float TargetYaw {get;private set;}
        public float TargetPitch {get;private set;}
        static float Wrap(float x){x%=360;return x<0?x+360:x;}
        static float Clamp(float x,float lo,float hi)=>Math.Max(lo,Math.Min(hi,x));
        public static float Delta(float from,float to)=>Wrap(to-from+180)-180;
        public void Reset(float yaw,float pitch=0){
            Yaw=TargetYaw=Wrap(yaw);Pitch=TargetPitch=Clamp(pitch,-PitchLimit,PitchLimit);
        }
        public void Add(float dx,float dy){
            if(float.IsNaN(dx)||float.IsInfinity(dx)||float.IsNaN(dy)||float.IsInfinity(dy))return;
            TargetYaw=Wrap(TargetYaw+dx*Sensitivity);TargetPitch=Clamp(TargetPitch-dy*Sensitivity,-PitchLimit,PitchLimit);
        }
        public void Step(float dt){
            if(!(dt>0)||float.IsInfinity(dt))return;
            float retain=(float)Math.Exp(-Math.Log(2)*dt/HalfLife);
            float lag=Clamp(Delta(Yaw,TargetYaw)*retain,-MaxYawLag,MaxYawLag);
            Yaw=Wrap(TargetYaw-lag);
            Pitch=TargetPitch-Clamp((TargetPitch-Pitch)*retain,-MaxPitchLag,MaxPitchLag);
        }
    }
}
