using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.VFX {
    /// <summary>Sustained, purely visual elemental field. Particles are bounded and
    /// move from the valid zone boundary toward its gravity centre, or away for other elements.</summary>
    public sealed class ZoneVisual:MonoBehaviour {
        public float radius;
        public string element;
        public Material material;
        public Color tint;
        ParticleSystem ps;
        float timer;
        void Start(){
            ps=gameObject.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.loop=true;m.playOnAwake=false;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=48;
            m.startLifetime=new ParticleSystem.MinMaxCurve(.45f,.85f);m.startSize=new ParticleSystem.MinMaxCurve(.18f,.45f);m.startColor=tint;
            var e=ps.emission;e.enabled=false;var shape=ps.shape;shape.enabled=false;
            var r=ps.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            ps.Play();
        }
        void Update(){
            transform.Rotate(Vector3.up,(element=="gravity"?95:30)*Time.deltaTime);
            timer+=Time.deltaTime;
            if(timer<.07f)return;timer=0;
            for(int i=0;i<2;i++){
                float a=Random.value*Mathf.PI*2;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                bool pull=element=="gravity";var p=transform.position+d*radius*(pull?Random.Range(.65f,.95f):Random.Range(.15f,.65f))+Vector3.up*.10f;
                var velocity=d*radius*(pull?-1.6f:.4f)+Vector3.up*(pull?.35f:Random.Range(.35f,1.6f));
                ps.Emit(new ParticleSystem.EmitParams{position=p,velocity=velocity,startColor=tint},1);
            }
        }
    }
}
