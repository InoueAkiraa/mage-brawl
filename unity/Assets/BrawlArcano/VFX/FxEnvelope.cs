using UnityEngine;
namespace BrawlArcano.VFX {
    /// <summary>Small, bounded procedural effect envelope. Scales from a compressed
    /// anticipation/impact shape into a fading shock front; no gameplay collider.</summary>
    public sealed class FxEnvelope:MonoBehaviour {
        public float life=.6f,startScale=.3f,endScale=1.6f,spin;
        public Light flash;public float flashIntensity;
        float age;
        LineRenderer[] lines;
        Color[] colors;
        void Start(){
            lines=GetComponentsInChildren<LineRenderer>();
            colors=new Color[lines.Length];for(int i=0;i<lines.Length;i++)colors[i]=lines[i].startColor;
            transform.localScale=Vector3.one*startScale;
        }
        void Update(){
            age+=Time.deltaTime;float t=Mathf.Clamp01(age/life);
            if(flash)flash.intensity=flashIntensity*Mathf.Pow(1-t,3);
            transform.localScale=Vector3.one*Mathf.Lerp(startScale,endScale,1-(1-t)*(1-t)*(1-t));
            transform.Rotate(Vector3.up,spin*Time.deltaTime,Space.Self);
            for(int i=0;i<lines.Length;i++){
                var c=colors[i];c.a*=1-t*t;lines[i].startColor=c;lines[i].endColor=c;
            }
            if(t>=1)Destroy(gameObject);
        }
    }
}
