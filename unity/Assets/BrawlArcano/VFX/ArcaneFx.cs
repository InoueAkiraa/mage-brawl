using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>Presentation driven by the confirmed cast/impact event, never owns damage.</summary>
    public sealed class ArcaneFx : MonoBehaviour {
        ArtCatalog art;
        readonly Dictionary<string,Material> emissive=new Dictionary<string,Material>();
        readonly List<ParticleSystem> pool=new List<ParticleSystem>();
        AudioSource[] voices;AudioSource ambience;int nextVoice;
        Material rings,particles;
        public void Initialize(ArtCatalog a){
            art=a;rings=art.Material("FxUnlit");particles=art.Material("FxParticle");
            var loop=new GameObject("Ancient wind");loop.transform.SetParent(transform,false);ambience=loop.AddComponent<AudioSource>();
            ambience.clip=art.Audio("wind");ambience.loop=true;ambience.playOnAwake=false;ambience.spatialBlend=0;ambience.volume=.13f;
            if(ambience.clip)ambience.Play();
            voices=new AudioSource[12];
            for(int i=0;i<voices.Length;i++){
                var g=new GameObject("Spatial voice "+i);g.transform.SetParent(transform);var s=g.AddComponent<AudioSource>();
                s.spatialBlend=1;s.rolloffMode=AudioRolloffMode.Logarithmic;s.minDistance=2;s.maxDistance=45;s.playOnAwake=false;s.volume=.7f;voices[i]=s;
            }
        }
        public void Play(string key,Vector3 pos,float volume=.7f){
            var clip=art.Audio(key);if(!clip)return;var voice=voices[nextVoice++%voices.Length];
            voice.Stop();voice.transform.position=pos;voice.clip=clip;voice.volume=volume;voice.Play();
        }
        Material Emissive(SpellAsset spell)
        {
            if(emissive.TryGetValue(spell.spec.element,out var m))return m;
            m=new Material(art.Material("FxSolid")){name="Runtime "+spell.spec.element};m.SetColor("_BaseColor",spell.Color*1.45f);if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",spell.Color*2);
            emissive[spell.spec.element]=m;return m;
        }
        public GameObject Projectile(SpellAsset spell){
            string e=spell.spec.element;
            var type=e=="ice"||e=="light"||e=="thunder"?PrimitiveType.Cube:e=="wind"?PrimitiveType.Cylinder:PrimitiveType.Sphere;
            var g=GameObject.CreatePrimitive(type);g.name="Spell • "+spell.spec.id;g.transform.SetParent(transform);
            var col=g.GetComponent<Collider>();col.enabled=false;Destroy(col);
            var renderer=g.GetComponent<Renderer>();renderer.sharedMaterial=Emissive(spell);renderer.shadowCastingMode=ShadowCastingMode.Off;
            float r=Mathf.Clamp(spell.spec.radius*.72f,.16f,1.05f);
            g.transform.localScale=(e=="light"||e=="thunder"||e=="ice")?new Vector3(r*.4f,r*.4f,r*2.8f):new Vector3(r,r,e=="wind"?r*2.3f:r);
            var trail=g.AddComponent<TrailRenderer>();trail.sharedMaterial=rings;
            trail.startColor=spell.Color;trail.endColor=new Color(spell.Color.r,spell.Color.g,spell.Color.b,0);
            trail.startWidth=r*.6f;trail.endWidth=0;trail.time=e=="thunder"?.12f:.28f;trail.minVertexDistance=.07f;
            trail.shadowCastingMode=ShadowCastingMode.Off;
            if(e=="gravity"||e=="wind") RingAt(g.transform,Vector3.zero,r*1.3f,spell.Color,0,.04f);
            return g;
        }
        public GameObject RingAt(Transform parent,Vector3 p,float radius,Color color,float lifetime,float width=.035f){
            var g=new GameObject("Arcane ring");g.transform.SetParent(parent,false);g.transform.position=p;
            var line=g.AddComponent<LineRenderer>();line.sharedMaterial=rings;line.useWorldSpace=false;line.loop=true;line.positionCount=64;
            line.startColor=color;line.endColor=color;line.widthMultiplier=width;line.shadowCastingMode=ShadowCastingMode.Off;
            for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,.025f,Mathf.Sin(a)*radius));}
            if(lifetime>0)Destroy(g,lifetime);
            return g;
        }
        ParticleSystem Borrow(){
            foreach(var p in pool)if(!p.IsAlive(true))return p;
            if(pool.Count>=32)return null;
            var g=new GameObject("Impact particles");g.transform.SetParent(transform);var ps=g.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.loop=false;m.playOnAwake=false;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=96;
            var em=ps.emission;em.enabled=false;
            var shape=ps.shape;shape.enabled=false;
            var r=g.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=particles;r.shadowCastingMode=ShadowCastingMode.Off;
            pool.Add(ps);return ps;
        }
        public void Impact(SpellAsset spell,Vector3 p,float radius=0,bool sound=true){
            var e=spell.spec.element;var color=spell.Color;
            if(sound)Play("hit_"+e,p,.72f);
            int n=e=="thunder"?26:e=="fire"?38:e=="gravity"?44:24;
            float scale=Mathf.Clamp(Mathf.Max(spell.spec.radius,radius*.35f),.3f,2.4f);
            var ps=Borrow();
            if(ps){
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);ps.transform.position=p;
                var main=ps.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.18f,.62f);
                main.gravityModifier=e=="rock"||e=="ice"?1.3f:e=="water"?.55f:0;
                main.startSize=new ParticleSystem.MinMaxCurve(.045f*scale,.22f*scale);main.startColor=color;
                ps.Play();
                for(int i=0;i<n;i++){
                    Vector3 dir=Random.onUnitSphere;if(e=="water")dir.y=Mathf.Abs(dir.y)*.55f;if(e=="wind")dir.y*=.2f;
                    var emit=new ParticleSystem.EmitParams{position=p,velocity=dir*(1.4f+Random.value*4)*scale,startColor=Color.Lerp(color,Color.white,Random.value*.35f)};
                    ps.Emit(emit,1);
                }
            }
            // Telegraph-sized rings are driven by actual impact data (not fake hitboxes).
            if(radius>0||e=="gravity"||e=="ice"||e=="water")RingAt(transform,p,Mathf.Max(.6f,radius),color,.45f,.045f);
        }
        readonly List<GameObject> debris=new List<GameObject>();
        public void Fracture(Vector3 p,Color color){
            Play("fracture",p,.75f);
            debris.RemoveAll(x=>!x);
            for(int i=0;i<9&&debris.Count<96;i++){
                var g=art.InstantiateModel("fracture_chunk",transform);g.transform.position=p+Random.insideUnitSphere*.5f;g.transform.localScale=Vector3.one*Random.Range(.15f,.32f);
                foreach(var mr in g.GetComponentsInChildren<Renderer>())mr.shadowCastingMode=ShadowCastingMode.Off;
                var body=g.AddComponent<Rigidbody>();body.mass=.35f;body.AddForce((Random.onUnitSphere+Vector3.up*.65f)*4,ForceMode.Impulse);
                body.AddTorque(Random.onUnitSphere*2,ForceMode.Impulse);
                // Debris is cosmetic (no gameplay collision). Avoid becoming a spell obstacle.
                foreach(var c in g.GetComponentsInChildren<Collider>())c.enabled=false;
                debris.Add(g);Destroy(g,2.6f);
            }
            RingAt(transform,p,1.1f,color,.4f,.07f);
        }
        public void ResetEffects(){
            foreach(var p in pool)p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var d in debris)if(d)Destroy(d);debris.Clear();
            if(voices!=null)foreach(var v in voices)v.Stop();
        }
        void OnDestroy(){foreach(var m in emissive.Values)Destroy(m);}
    }
}
