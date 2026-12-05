using UnityEngine;

namespace BrawlArcano.UI {
    /// <summary>Original, short tactile book sounds. The book presenter calls
    /// these only after accepting a user action, never from Refresh/Update.
    /// No external samples, mixer dependency, music or ambient loop.</summary>
    [DisallowMultipleComponent]
    public sealed class GrimoireAudio : MonoBehaviour {
        const int Rate=22050;
        GameObject ownedVoices;
        AudioSource turnVoice,confirmVoice;
        AudioClip rightToLeft,leftToRight,confirm;
        float nextTurn,nextConfirm;
        bool disposed;
        public int OwnedClipCount=>(rightToLeft?1:0)+(leftToRight?1:0)+(confirm?1:0);

        public bool PlayTurn(bool fromRight){
            if(disposed||!isActiveAndEnabled||Time.unscaledTime<nextTurn)return false;
            // The real navigation authority rejects reentry; this independent
            // latch also bounds playback if a UI callback is accidentally repeated.
            nextTurn=Time.unscaledTime+.14f;
            EnsureVoices();
            if(fromRight&&!rightToLeft)rightToLeft=Turn(true);
            if(!fromRight&&!leftToRight)leftToRight=Turn(false);
            turnVoice.Stop();turnVoice.clip=fromRight?rightToLeft:leftToRight;
            turnVoice.panStereo=fromRight?-.085f:.085f;turnVoice.Play();return true;
        }

        public bool PlayConfirm(){
            if(disposed||!isActiveAndEnabled||Time.unscaledTime<nextConfirm)return false;
            nextConfirm=Time.unscaledTime+.095f;
            EnsureVoices();
            if(!confirm)confirm=Confirmation();
            confirmVoice.Stop();confirmVoice.clip=confirm;confirmVoice.Play();return true;
        }

        void EnsureVoices(){
            if(ownedVoices)return;
            ownedVoices=new GameObject("Grimoire • tactile audio");ownedVoices.transform.SetParent(transform,false);
            turnVoice=Voice(.35f);confirmVoice=Voice(.27f);
        }
        AudioSource Voice(float volume){
            var source=ownedVoices.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.volume=volume;
            // Preserve the project's listener volume and pause behavior.
            source.priority=96;return source;
        }

        public void Stop(){
            if(turnVoice){turnVoice.Stop();turnVoice.clip=null;}
            if(confirmVoice){confirmVoice.Stop();confirmVoice.clip=null;}
            nextTurn=nextConfirm=0;
        }
        void OnDisable()=>Stop();
        void OnDestroy(){
            disposed=true;Stop();
            if(rightToLeft)Destroy(rightToLeft);
            if(leftToRight)Destroy(leftToRight);
            if(confirm)Destroy(confirm);
            if(ownedVoices)Destroy(ownedVoices);
            rightToLeft=leftToRight=confirm=null;ownedVoices=null;turnVoice=confirmVoice=null;
        }

        // Deterministic filtered noise, local to the synthesizer. No call
        // touches UnityEngine.Random, the game's clock or the match seed.
        static float Noise(ref uint state){
            unchecked{state^=state<<13;state^=state>>17;state^=state<<5;}
            return (state&65535u)/32767.5f-1;
        }
        static float Bell(float t,float center,float width){
            float x=(t-center)/width;return Mathf.Exp(-x*x*.5f);
        }
        static float SoftEdge(float t,float duration){
            return Mathf.Clamp01(t/.012f)*Mathf.Clamp01((duration-t)/.035f);
        }
        static AudioClip Turn(bool fromRight){
            const float duration=.76f;
            int count=Mathf.RoundToInt(Rate*duration);var samples=new float[count];
            uint state=fromRight?0x78f0bc23u:0x136ea971u;
            float slow=0,fast=0,grain=0;
            for(int i=0;i<count;i++){
                float t=i/(float)Rate,n=Noise(ref state);
                slow=Mathf.Lerp(slow,n,.035f);fast=Mathf.Lerp(fast,n,.29f);grain=Mathf.Lerp(grain,n,.11f);
                // Thumb release, broad fibrous flutter, then gentle paper
                // settling. Time toward the end of the .88s page turn is quiet.
                float release=Bell(t,.078f,.040f),sweep=Bell(t,.318f,.135f),settle=Bell(t,.626f,.046f);
                float pulse=.72f+.17f*Mathf.Sin(t*92)+.11f*Mathf.Sin(t*173.2f+(fromRight?.3f:1.1f));
                float fiber=(fast-slow)*.64f+(n-fast)*.095f;
                float body=grain-slow;
                float papery=body*(release*.45f+settle*.49f)+fiber*(sweep*pulse+release*.23f+settle*.30f);
                float wood=.035f*Mathf.Sin(2*Mathf.PI*146*t)*settle;
                samples[i]=(papery+wood)*SoftEdge(t,duration);
            }
            return Clip(fromRight?"Original parchment sweep • left":"Original parchment sweep • right",samples,.48f);
        }
        static AudioClip Confirmation(){
            const float duration=.165f;
            int count=Mathf.RoundToInt(Rate*duration);var samples=new float[count];uint state=0xb071254du;float body=0;
            for(int i=0;i<count;i++){
                float t=i/(float)Rate,n=Noise(ref state);body=Mathf.Lerp(body,n,.16f);
                // Dry contact of pressed paper and a restrained warm ink
                // resonance; intentionally not a bright generic UI beep.
                float touch=(body*.8f+(n-body)*.15f)*Mathf.Exp(-t*56);
                float resonance=(.43f*Mathf.Sin(2*Mathf.PI*314*t)+.13f*Mathf.Sin(2*Mathf.PI*473*t))*
                    Mathf.Exp(-t*24)*Mathf.Clamp01(t/.007f);
                samples[i]=(touch+resonance*.42f)*SoftEdge(t,duration);
            }
            return Clip("Original pressed seal • confirmation",samples,.44f);
        }
        static AudioClip Clip(string name,float[] samples,float ceiling){
            float peak=.001f;foreach(float v in samples)peak=Mathf.Max(peak,Mathf.Abs(v));
            float gain=ceiling/peak;
            for(int i=0;i<samples.Length;i++)samples[i]*=gain;
            // Mono, short, non-streaming: all three cached clips total ~149KiB
            // uncompressed PCM, generated only when a cue is first accepted.
            var clip=AudioClip.Create(name,samples.Length,1,Rate,false);clip.hideFlags=HideFlags.DontSave;
            clip.SetData(samples,0);return clip;
        }
    }
}
