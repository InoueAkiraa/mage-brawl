using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Original, deterministic synthesized world cues. Short,
    /// soft envelopes and generous headroom leave gameplay audio readable.</summary>
    public static class LiveEventAudio {
        public static AudioClip Create(string id,uint seed){
            const int rate=22050;const float seconds=2.6f;
            int count=Mathf.RoundToInt(rate*seconds);var data=new float[count];
            uint rng=seed==0?1:seed;float low=0,air=0,phase=0;
            float peak=.001f;
            for(int i=0;i<count;i++){
                float t=i/(float)rate,u=t/seconds;
                unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;}
                float noise=(rng&65535)/32767.5f-1;
                low=Mathf.Lerp(low,noise,.032f);air=Mathf.Lerp(air,noise,.22f);
                float env=Mathf.Pow(Mathf.Sin(Mathf.PI*u),1.35f);
                float freq=id=="sky_leviathans"?Mathf.Lerp(98,56,u)+15*Mathf.Sin(u*Mathf.PI):
                    id=="sky_windturn"?Mathf.Lerp(320,145,u):Mathf.Lerp(93,147,u);
                phase+=2*Mathf.PI*freq/rate;
                float sound;
                if(id=="citadel_alignment"){
                    float chord=Mathf.Sin(2*Mathf.PI*174.6f*t)+.56f*Mathf.Sin(2*Mathf.PI*261.6f*t)+.36f*Mathf.Sin(2*Mathf.PI*349.2f*t);
                    sound=.23f*chord+.12f*air+.15f*Mathf.Sin(phase*2)*Mathf.Exp(-5*Mathf.Abs(u-.57f));
                }else if(id=="citadel_parade"){
                    sound=.38f*Mathf.Sin(phase*.72f)+.24f*Mathf.Sin(phase*1.08f)+.12f*Mathf.Sin(phase*1.44f)+.32f*low;
                }else if(id=="citadel_festival"){
                    float notes=0;for(int n=0;n<3;n++){
                        float age=t-n*.34f;if(age>=0)notes+=Mathf.Sin(2*Mathf.PI*(n==0?523.25f:n==1?392:659.25f)*age)*Mathf.Exp(-8*age)*Mathf.Clamp01(age*100);
                    }
                    sound=.45f*notes+.10f*Mathf.Sin(phase*2)+.08f*air;
                }else if(id=="sky_leviathans"){
                    float throat=Mathf.Sin(phase)+.38f*Mathf.Sin(phase*2+.62f*Mathf.Sin(t*9))+.19f*Mathf.Sin(phase*3);
                    sound=.43f*throat+.32f*low+.14f*air; // distant harmonic call
                }else if(id=="sky_windturn"){
                    sound=.88f*(air-low)+.25f*low+.13f*Mathf.Sin(phase)*(1-u)
                        +.09f*Mathf.Sin(2*Mathf.PI*625*t)*Mathf.Exp(-7*Mathf.Abs(u-.30f));
                }else{
                    sound=.65f*low+.52f*air+.13f*Mathf.Sin(phase)+.11f*Mathf.Sin(2*Mathf.PI*220*t)
                        +.12f*Mathf.Sin(2*Mathf.PI*330*t)*Mathf.Exp(-9*Mathf.Abs(u-.46f));
                }
                data[i]=sound*env;peak=Mathf.Max(peak,Mathf.Abs(data[i]));
            }
            for(int i=0;i<count;i++)data[i]*=.68f/peak;
            var clip=AudioClip.Create("Original world cue • "+id,count,1,rate,false);clip.SetData(data,0);return clip;
        }
    }
}
