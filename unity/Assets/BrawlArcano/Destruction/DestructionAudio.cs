using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Procedural rupture / debris impact cues differentiated by material.
    /// No paid audio assets; short synthesized one-shots matching Citadel weight.
    /// </summary>
    public static class DestructionAudio {
        static readonly Dictionary<string,AudioClip> cache=new Dictionary<string,AudioClip>();
        static AudioSource voice;

        public static void PlayRupture(Vector3 point,string materialId,float intensity=1f){
            EnsureVoice();
            var clip=ClipFor(materialId??"stone");
            if(!clip||!voice)return;
            voice.transform.position=point;
            voice.pitch=Random.Range(.92f,1.08f);
            voice.volume=Mathf.Clamp(.18f+intensity*.01f,.15f,.55f);
            voice.PlayOneShot(clip,voice.volume);
        }

        static void EnsureVoice(){
            if(voice)return;
            var go=new GameObject("DestructionAudioVoice");
            if(Application.isPlaying)Object.DontDestroyOnLoad(go);
            voice=go.AddComponent<AudioSource>();
            voice.spatialBlend=.85f;
            voice.playOnAwake=false;
            voice.rolloffMode=AudioRolloffMode.Linear;
            voice.minDistance=2f;
            voice.maxDistance=28f;
        }

        static AudioClip ClipFor(string id){
            id=(id??"stone").ToLowerInvariant();
            if(cache.TryGetValue(id,out var cached)&&cached)return cached;
            var clip=Synthesize(id);
            cache[id]=clip;
            return clip;
        }

        static AudioClip Synthesize(string id){
            const int rate=22050;
            float duration=id=="glass"||id=="ceramic"?.18f:id=="wood"?.28f:.34f;
            int count=Mathf.RoundToInt(duration*rate);
            var samples=new float[count];
            float f0=id switch{
                "wood"=>180f,
                "glass"=>920f,
                "ice"=>740f,
                "metal"=>420f,
                "ceramic"=>680f,
                "crystal"=>560f,
                _=>120f // stone / default — low thud
            };
            float noise=id=="glass"||id=="ceramic"?.7f:id=="wood"?.35f:.55f;
            float peak=0f;
            for(int i=0;i<count;i++){
                float t=i/(float)rate;
                float env=Mathf.Exp(-t*(id=="glass"?28f:14f));
                float tone=Mathf.Sin(2f*Mathf.PI*f0*t)*.45f
                    +Mathf.Sin(2f*Mathf.PI*f0*1.7f*t)*.2f;
                float n=(Random.value*2f-1f)*noise*.35f;
                samples[i]=(tone+n)*env;
                peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            }
            if(peak>.0001f)for(int i=0;i<count;i++)samples[i]*=.7f/peak;
            var clip=AudioClip.Create("DestructionRupture_"+id,count,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
