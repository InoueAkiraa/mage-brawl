using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.VFX {
    /// <summary>Sustained presentation attached to the authoritative zone lifetime.
    /// All particles and periodic electrical branches are cosmetic.</summary>
    public sealed class ZoneVisual:MonoBehaviour {
        public float radius;
        public string element;
        public Material material;
        public Color tint;
        public ElementalArt visuals;
        ParticleSystem ps;
        float timer,stormTimer;Renderer stormCloud;MaterialPropertyBlock stormBlock;float stormFlash;
        void Start(){
            if(element=="thunder"){
                var cloud=transform.Find("Charged storm cloud");
                if(cloud){stormCloud=cloud.GetComponent<Renderer>();stormBlock=new MaterialPropertyBlock();}
            }
            ps=gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.loop=true;m.playOnAwake=false;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=74;
            m.startLifetime=new ParticleSystem.MinMaxCurve(.60f,1.18f);m.startSize=new ParticleSystem.MinMaxCurve(.24f,.58f);m.startColor=tint;
            var e=ps.emission;e.enabled=false;var shape=ps.shape;shape.enabled=false;
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            var fade=ps.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.20f,0),new GradientAlphaKey(.84f,.20f),new GradientAlphaKey(0,1)});fade.color=new ParticleSystem.MinMaxGradient(grad);
            ps.Play();
        }
        void Update(){
            timer+=Time.deltaTime;stormTimer+=Time.deltaTime;
            if(stormCloud){
                stormFlash=Mathf.Max(0,stormFlash-Time.deltaTime*5.4f);
                stormBlock.SetColor("_BaseColor",Color.Lerp(Color.white,new Color(2.8f,2.48f,1.72f,1),stormFlash));
                stormCloud.SetPropertyBlock(stormBlock);
            }
            if(element=="thunder"&&stormTimer>.57f&&visuals!=null){
                stormTimer=0;stormFlash=1;float a=Random.value*Mathf.PI*2;var q=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius*Random.Range(.10f,.85f);
                visuals.Bolt(transform,q+Vector3.up*(radius*1.13f),q+Vector3.up*.14f,tint,.075f,3,.28f,14);
            }
            if(timer<.052f)return;timer=0;
            for(int i=0;i<2;i++){
                float a=Random.value*Mathf.PI*2;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                bool pull=element=="gravity";var p=transform.position+d*radius*(pull?Random.Range(.65f,.94f):Random.Range(.15f,.85f))+Vector3.up*.09f;
                Vector3 v=pull?(-d+Vector3.Cross(Vector3.up,d)*.85f)*radius*1.3f+Vector3.up*.28f:
                    d*radius*.19f+Vector3.up*Random.Range(.35f,1.45f);
                ps.Emit(new ParticleSystem.EmitParams{position=p,velocity=v,startColor=tint},1);
            }
        }
    }
}
