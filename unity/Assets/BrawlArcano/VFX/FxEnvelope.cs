using UnityEngine;
namespace BrawlArcano.VFX {
    /// <summary>Bounded impact envelope; phase drives textured shader motion,
    /// opacity drives dissipating mesh surfaces, and the physical simulation is untouched.</summary>
    public sealed class FxEnvelope:MonoBehaviour {
        public float life=.6f,startScale=.3f,endScale=1.6f,spin;
        public Light flash;public float flashIntensity;
        float age;
        LineRenderer[] lines;Color[] colors;
        Renderer[] surfaces;float[] opacity;MaterialPropertyBlock block;
        void Start(){
            lines=GetComponentsInChildren<LineRenderer>();
            colors=new Color[lines.Length];for(int i=0;i<lines.Length;i++)colors[i]=lines[i].startColor;
            var found=new System.Collections.Generic.List<Renderer>();
            foreach(var r in GetComponentsInChildren<Renderer>())if(r.sharedMaterial&&r.sharedMaterial.HasProperty("_Opacity"))found.Add(r);
            surfaces=found.ToArray();opacity=new float[surfaces.Length];block=new MaterialPropertyBlock();
            for(int i=0;i<surfaces.Length;i++){surfaces[i].GetPropertyBlock(block);opacity[i]=block.GetFloat("_Opacity");if(opacity[i]<=0)opacity[i]=1;}
            transform.localScale=Vector3.one*startScale;
        }
        void Update(){
            age+=Time.deltaTime;float t=Mathf.Clamp01(age/Mathf.Max(.05f,life));
            if(flash)flash.intensity=flashIntensity*Mathf.Pow(1-t,2.6f);
            transform.localScale=Vector3.one*Mathf.Lerp(startScale,endScale,1-(1-t)*(1-t)*(1-t));
            transform.Rotate(Vector3.up,spin*Time.deltaTime,Space.Self);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,1,t));
            for(int i=0;i<lines.Length;i++)if(lines[i]){var c=colors[i];c.a*=fade;lines[i].startColor=c;lines[i].endColor=c;}
            for(int i=0;i<surfaces.Length;i++)if(surfaces[i]){
                surfaces[i].GetPropertyBlock(block);block.SetFloat("_Phase",t);block.SetFloat("_Opacity",opacity[i]*fade);surfaces[i].SetPropertyBlock(block);
            }
            if(t>=1)Destroy(gameObject);
        }
    }
}
