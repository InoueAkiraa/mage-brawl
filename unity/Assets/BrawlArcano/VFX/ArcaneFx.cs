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
        readonly Dictionary<string,Material> elementParticles=new Dictionary<string,Material>();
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
            m=new Material(art.Material("FxSolid")){name="Runtime "+spell.spec.element};m.SetColor("_BaseColor",spell.Color*3.2f);if(m.HasProperty("_EmissionColor"))m.SetColor("_EmissionColor",spell.Color*2);
            emissive[spell.spec.element]=m;return m;
        }
        GameObject Shape(Transform root,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material mat,Quaternion rotation){
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(root,false);
            g.transform.localPosition=pos;g.transform.localRotation=rotation;g.transform.localScale=scale;
            var c=g.GetComponent<Collider>();c.enabled=false;Destroy(c);
            var r=g.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;return g;
        }
        LineRenderer Stroke(Transform parent,string name,Vector3[] points,Color color,float width,bool loop=false){
            var g=new GameObject(name);g.transform.SetParent(parent,false);
            var line=g.AddComponent<LineRenderer>();line.sharedMaterial=rings;line.useWorldSpace=false;line.loop=loop;
            line.positionCount=points.Length;line.SetPositions(points);line.startColor=color;line.endColor=color;
            line.widthMultiplier=width;line.numCapVertices=2;line.shadowCastingMode=ShadowCastingMode.Off;
            return line;
        }
        Vector3[] Arc(float r,float start,float sweep,float rise=0,float spiral=0,int count=36){
            var points=new Vector3[count];
            for(int i=0;i<count;i++){float t=i/(float)(count-1),a=start+sweep*t,radius=r*(1-spiral*t);points[i]=new Vector3(Mathf.Cos(a)*radius,rise*t,Mathf.Sin(a)*radius);}
            return points;
        }
        public GameObject Projectile(SpellAsset spell){
            string e=spell.spec.element;
            var g=new GameObject("Spell • "+spell.spec.id);g.transform.SetParent(transform,false);
            float r=Mathf.Clamp(spell.spec.radius*.85f,.20f,1.25f);
            var mat=Emissive(spell);var color=spell.Color*1.55f;color.a=1;
            switch(e){
                case "fire":
                    Shape(g.transform,"White-hot ember",PrimitiveType.Sphere,Vector3.zero,new Vector3(r,r,r*1.9f),mat,Quaternion.identity);
                    for(int k=0;k<3;k++){
                        var streak=Stroke(g.transform,"Flame tongue",Arc(r,.42f+k*2.1f,3.8f,r*.8f,.65f,20),color,r*.12f);
                        streak.transform.localRotation=Quaternion.Euler(90,0,k*120);
                    }break;
                case "ice":
                    for(int k=0;k<4;k++)Shape(g.transform,"Glacial lance",PrimitiveType.Cube,new Vector3((k-1.5f)*r*.22f,0,-k*r*.18f),new Vector3(r*.28f,r*.28f,r*(3.3f-k*.4f)),mat,Quaternion.Euler(0,k*5,45));break;
                case "rock":
                    var b=art.InstantiateModel("fracture_chunk",g.transform);b.transform.localScale=Vector3.one*r*2.1f;
                    for(int k=0;k<2;k++)Stroke(g.transform,"Fracture spark",Arc(r*1.3f,k*3.1f,2.4f,r*.5f,.15f),color,r*.07f);break;
                case "gravity":
                    Shape(g.transform,"Event horizon",PrimitiveType.Sphere,Vector3.zero,Vector3.one*r*1.1f,art.Material("CitadelRock"),Quaternion.identity);
                    for(int k=0;k<3;k++){
                        var orbit=Stroke(g.transform,"Bent orbital light",Arc(r*1.85f,0,Mathf.PI*2,0,0,48),color,r*.09f);
                        orbit.transform.localRotation=Quaternion.Euler(k*55,k*47,25);
                    }break;
                case "wind":
                    for(int k=0;k<3;k++){
                        var vortex=Stroke(g.transform,"Pressure helix",Arc(r*1.5f,k*2.1f,Mathf.PI*3,r*3,.60f,48),color,r*.08f);
                        vortex.transform.localRotation=Quaternion.Euler(90,0,0);
                    }break;
                case "water":
                    Shape(g.transform,"Dense wave front",PrimitiveType.Sphere,Vector3.zero,new Vector3(r*1.9f,r*.75f,r*2),mat,Quaternion.identity);
                    for(int k=0;k<3;k++)Stroke(g.transform,"Crest foam",Arc(r*(1+k*.25f),-.8f,3.1f,.12f,0,24),new Color(.60f,.94f,1,1),r*.07f);break;
                case "thunder":
                    Shape(g.transform,"Electrical needle",PrimitiveType.Cube,Vector3.zero,new Vector3(r*.13f,r*.13f,r*4),mat,Quaternion.identity);
                    for(int k=0;k<5;k++){var v=new Vector3[7];for(int q=0;q<v.Length;q++)v[q]=new Vector3(Random.Range(-r,r),Random.Range(-r,r),r*(q*.6f-2));Stroke(g.transform,"Forked arc",v,color,r*.065f);}break;
                default:
                    Shape(g.transform,"Solar spear",PrimitiveType.Cube,Vector3.zero,new Vector3(r*.26f,r*.26f,r*4.1f),mat,Quaternion.Euler(0,0,45));
                    for(int k=0;k<4;k++){float a=k*Mathf.PI/2;Stroke(g.transform,"Gilded ray",new[]{Vector3.forward*r*2,new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,-r)},color,r*.06f);}break;
            }
            var trail=g.AddComponent<TrailRenderer>();trail.sharedMaterial=rings;
            trail.startColor=color;trail.endColor=new Color(color.r,color.g,color.b,0);
            trail.startWidth=r*.72f;trail.endWidth=0;trail.time=e=="thunder"?.12f:e=="fire"?.42f:.30f;trail.minVertexDistance=.06f;
            trail.shadowCastingMode=ShadowCastingMode.Off;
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
        Material ParticleMaterial(string element){
            if(elementParticles.TryGetValue(element,out var m))return m;
            m=new Material(particles){name="Particle • "+element};int style=System.Array.IndexOf(BrawlArcano.Core.GameData.Elements,element)+1;
            m.SetFloat("_Style",style);elementParticles[element]=m;return m;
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
            int n=e=="thunder"?45:e=="fire"?54:e=="gravity"?56:36;
            float scale=Mathf.Clamp(Mathf.Max(spell.spec.radius,radius*.35f),.3f,2.4f);
            var ps=Borrow();
            if(ps){
                ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);ps.transform.position=p;
                var main=ps.main;main.startLifetime=new ParticleSystem.MinMaxCurve(.24f,.95f);
                main.gravityModifier=e=="rock"||e=="ice"?1.3f:e=="water"?.55f:0;
                main.startSize=new ParticleSystem.MinMaxCurve(.23f*scale,e=="fire"?.95f*scale:.63f*scale);main.startColor=color;
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=ParticleMaterial(e);
                main.startRotation=new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
                var siz=ps.sizeOverLifetime;siz.enabled=true;
                siz.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.38f),new Keyframe(.18f,1),new Keyframe(.65f,.85f),new Keyframe(1,0)));
                var fade=ps.colorOverLifetime;fade.enabled=true;
                var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.9f,.28f),new GradientAlphaKey(0,1)});
                fade.color=new ParticleSystem.MinMaxGradient(grad);
                ps.Play();
                for(int i=0;i<n;i++){
                    Vector3 dir=Random.onUnitSphere;if(e=="fire")dir.y=Mathf.Abs(dir.y)*.85f+.18f;if(e=="water")dir.y=Mathf.Abs(dir.y)*.55f;if(e=="wind")dir.y*=.2f;
                    var emit=new ParticleSystem.EmitParams{position=p,velocity=dir*(1.4f+Random.value*4)*scale,startColor=Color.Lerp(color,Color.white,Random.value*.55f)};
                    ps.Emit(emit,1);
                }
            }
            // Telegraph-sized rings are driven by actual impact data (not fake hitboxes).
            Signature(spell,p,Mathf.Clamp(Mathf.Max(.8f,radius),.8f,9f));
        }
        public GameObject ZoneAt(SpellAsset spell,Vector3 point,float radius){
            var g=RingAt(transform,point,radius,spell.Color,0,.035f);
            var zone=new GameObject("Elemental zone • "+spell.spec.element);zone.transform.SetParent(g.transform,false);
            var animator=zone.AddComponent<ZoneVisual>();animator.radius=radius;animator.element=spell.spec.element;
            animator.material=ParticleMaterial(spell.spec.element);animator.tint=spell.Color;
            if(spell.spec.element=="gravity"){
                var core=Shape(zone.transform,"Dark singularity",PrimitiveType.Sphere,Vector3.up*.32f,Vector3.one*.52f,art.Material("CitadelRock"),Quaternion.identity);
                for(int k=0;k<3;k++){
                    Stroke(zone.transform,"Astral accretion",Arc(radius*.65f,k*2.1f,Mathf.PI*2.4f,.38f,.90f,58),spell.Color*1.3f,.055f);
                }
            }else if(spell.spec.element=="wind"||spell.spec.element=="water"){
                for(int k=0;k<3;k++)Stroke(zone.transform,"Flowing field",Arc(radius*.8f,k*2.1f,3.8f,.18f,.25f,36),spell.Color,.045f);
            }
            return g;
        }
        readonly List<GameObject> signatures=new List<GameObject>();
        void Signature(SpellAsset spell,Vector3 point,float radius){
            signatures.RemoveAll(g=>!g);if(signatures.Count>=24)return;
            var e=spell.spec.element;var color=spell.Color*1.65f;color.a=1;
            var g=new GameObject("Impact sigil • "+spell.spec.id);g.transform.SetParent(transform,false);g.transform.position=point+Vector3.up*.06f;
            signatures.Add(g);
            var fx=g.AddComponent<FxEnvelope>();fx.life=e=="gravity"?.95f:e=="thunder"?.37f:.65f;fx.startScale=.42f;fx.endScale=1.25f;
            float r=radius*.76f;float width=Mathf.Clamp(radius*.014f,.025f,.085f);
            if(signatures.Count<=4&&e!="wind"&&e!="rock"){
                var light=g.AddComponent<Light>();light.type=LightType.Point;light.shadows=LightShadows.None;
                light.color=e=="fire"?new Color(1,.42f,.12f):spell.Color;light.range=Mathf.Clamp(radius*2,2.8f,9);
                light.intensity=4.5f;fx.flash=light;fx.flashIntensity=4.5f;
            }
            switch(e){
                case "fire":
                    for(int k=0;k<4;k++)Stroke(g.transform,"Broken heat front",Arc(r*.76f,k*Mathf.PI*.5f,1.10f,.02f,0,24),new Color(1.4f,.34f,.07f,.72f),width*.7f);
                    break;
                case "water":
                    for(int k=0;k<3;k++)Stroke(g.transform,"Water ripple",Arc(r*(.5f+k*.24f),0,Mathf.PI*2,.08f,0,48),k==0?Color.white:color,width);
                    for(int k=0;k<8;k++){float a=k*Mathf.PI*.25f;var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Stroke(g.transform,"Jet splash",new[]{v*r*.3f,v*r*.65f+Vector3.up*r*.42f,v*r+Vector3.up*r*.13f},color,width);}break;
                case "ice":
                    Stroke(g.transform,"Hexagonal frost seal",Arc(r,0,Mathf.PI*2,0,0,7),color,width);
                    for(int k=0;k<12;k++){float a=k*Mathf.PI/6;var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Stroke(g.transform,"Crystal branches",new[]{v*r*.15f,v*r*.76f+Vector3.up*r*(k%2==0?.55f:.25f),v*r*.95f},color,width*1.5f);}break;
                case "thunder":
                    for(int k=0;k<8;k++){float a=k*Mathf.PI/4;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var v=new Vector3[8];for(int q=0;q<v.Length;q++)v[q]=dir*r*q/(v.Length-1f)+Random.insideUnitSphere*r*.14f+Vector3.up*.12f;Stroke(g.transform,"Ground arc",v,color,width*1.4f);}
                    Stroke(g.transform,"Sky fork",new[]{Vector3.zero,new Vector3(.4f,1.3f,0),new Vector3(-.2f,2.6f,.4f),new Vector3(.6f,4.3f,-.2f)},Color.white,width*.9f);break;
                case "gravity":
                    fx.startScale=1.25f;fx.endScale=.62f;fx.spin=140;
                    for(int k=0;k<3;k++)Stroke(g.transform,"Collapsing spiral",Arc(r,k*Mathf.PI*2/3,Mathf.PI*3,r*.32f,.90f,64),color,width*1.5f);
                    var ring=Stroke(g.transform,"Tilted orbit",Arc(r*.85f,0,Mathf.PI*2,0,0,48),Color.white,width*.55f);ring.transform.localRotation=Quaternion.Euler(36,16,0);break;
                case "wind":
                    fx.spin=160;for(int k=0;k<3;k++)Stroke(g.transform,"Compression vortex",Arc(r,k*2.1f,Mathf.PI*2,r*.8f,.55f,48),color,width);break;
                case "rock":
                    for(int k=0;k<8;k++){float a=k*Mathf.PI/4;var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Stroke(g.transform,"Rupture seam",new[]{Vector3.zero,v*r*.4f+Vector3.Cross(Vector3.up,v)*.24f,v*r*.85f,v*r*1.1f},color,width);}
                    Stroke(g.transform,"Seismic front",Arc(r,0,Mathf.PI*2,0,0,12),color,width);break;
                default:
                    Stroke(g.transform,"Sun disc",Arc(r,0,Mathf.PI*2,0,0,48),color,width);
                    for(int k=0;k<12;k++){float a=k*Mathf.PI/6;var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Stroke(g.transform,"Solar rays",new[]{v*r*.44f,v*r*(k%2==0?1.13f:.86f)+Vector3.up*.1f},color,width*1.3f);}break;
            }
        }
        readonly List<GameObject> debris=new List<GameObject>();
        public void Fracture(Vector3 p,Color color,int count=9){
            Play("fracture",p,.75f);
            debris.RemoveAll(x=>!x);
            for(int i=0;i<count&&debris.Count<96;i++){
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
            foreach(var g in signatures)if(g)Destroy(g);signatures.Clear();
            if(voices!=null)foreach(var v in voices)v.Stop();
        }
        void OnDestroy(){foreach(var m in emissive.Values)Destroy(m);foreach(var m in elementParticles.Values)Destroy(m);}
    }
}
