using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Data;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>Presentation driven by the confirmed cast/impact event, never owns damage.</summary>
    public sealed class ArcaneFx : MonoBehaviour {
        ArtCatalog art;
        ElementalArt visuals;
        SurfaceResidue residue;
        public SurfaceResidue Residue=>residue;
        public ElementalArt Visuals=>visuals;
        public int ParticlePoolCount=>pool.Count;
        public int ActiveImpactCount=>signatures.FindAll(x=>x).Count;
        readonly Dictionary<string,Material> elementParticles=new Dictionary<string,Material>();
        readonly List<ParticleSystem> pool=new List<ParticleSystem>();
        AudioSource[] voices;AudioSource ambience;int nextVoice;
        Material rings,particles;
        public void Initialize(ArtCatalog a){
            art=a;rings=art.Material("FxUnlit");particles=art.Material("FxParticle");visuals=new ElementalArt(a,transform);residue=new SurfaceResidue(a.Material("FxResidue"));residue.ThermalReaction+=SurfaceSteam;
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
        public void AttachStatus(BrawlArcano.Player.ArcaneActor actor){
            var status=actor.gameObject.AddComponent<ActorStatusVfx>();status.Configure(actor,visuals,ParticleMaterial);
        }
        public GameObject Projectile(SpellAsset spell)=>visuals.CreateProjectile(spell,ParticleMaterial(spell.spec.element));
        /// <summary>Distinct ritual-scale comet. It is still a presentation
        /// of an already scheduled mark, never a physics projectile.</summary>
        public GameObject RitualMeteor(SpellAsset spell){
            var g=Projectile(spell);g.name="Ritual comet • approaching mark";g.transform.localScale=Vector3.one*2.6f;
            var fire=ElementalArt.Style("fire");
            // A real metres-long swept volume behind the mineral core; the
            // view-angle-independent plume connects high sky to the mark.
            visuals.Surface(g.transform,"Incandescent atmospheric spine",visuals.Meshes.Flow,Vector3.back*2.6f,
                new Vector3(.78f,.86f,3.65f),Quaternion.identity,fire,new Color(1,.51f,.13f),3,.85f);
            if(BrawlArcano.Gameplay.GraphicsQuality.Active!=BrawlArcano.Gameplay.GraphicsTier.Potato)
                visuals.Surface(g.transform,"Diffuse sheath of falling fire",visuals.Meshes.Flow,Vector3.back*3.25f,
                    new Vector3(1.53f,1.31f,4.5f),Quaternion.Euler(0,0,22),fire,spell.Color,3,.39f);
            return g;
        }
        public void Cast(SpellAsset spell,Vector3 origin,Vector3 direction,bool local){
            // First-person conjuration now originates at the actual crystal.
            // Keep the remote/trap glyph, avoid a duplicate screen-sized halo.
            if(local)return;
            casts.RemoveAll(x=>!x);if(casts.Count>=18)return;
            var g=new GameObject("Cast glyph • "+spell.spec.id);g.transform.SetParent(transform,false);g.transform.position=origin+direction.normalized*(local?.86f:.70f)+Vector3.up*(local?.11f:.35f);
            g.transform.rotation=Quaternion.LookRotation(direction.sqrMagnitude>.01f?direction:Vector3.forward);
            int style=ElementalArt.Style(spell.spec.element);
            float radius=local?.35f:.50f;
            visuals.Surface(g.transform,"Conjuration halo",visuals.Meshes.Torus,Vector3.zero,Vector3.one*radius,Quaternion.Euler(90,0,0),style,spell.Color,1,.88f);
            visuals.Surface(g.transform,"Brief condensation of magic",visuals.Meshes.Sphere,Vector3.forward*.15f,Vector3.one*radius*.38f,Quaternion.identity,style,spell.Color,0,.72f);
            var env=g.AddComponent<FxEnvelope>();env.life=.32f;env.startScale=.45f;env.endScale=1.25f;casts.Add(g);
        }
        public GameObject WarningAt(Transform root,Vector3 p,float radius,Color color,BrawlArcano.World.ArenaRuntime arena=null,float now=0){
            var g=RingAt(root,p,radius,color,0,.075f);
            var seal=visuals.Field(g.transform,"Precise ritual danger seal",Vector3.zero,radius,1,color,2,.83f);
            if(arena){
                seal.AddComponent<ProjectedSeal>().Build(arena,p,radius,now);
                var line=g.GetComponent<LineRenderer>();
                for(int i=0;i<line.positionCount;i++){
                    var v=line.GetPosition(i);
                    if(arena.TryFloor(p.x+v.x,p.z+v.z,now,out var y)){v.y=y-p.y+.10f;line.SetPosition(i,v);}
                }
            }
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
            var m=ps.main;m.loop=false;m.playOnAwake=false;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=128;
            var em=ps.emission;em.enabled=false;
            var shape=ps.shape;shape.enabled=false;
            var r=g.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=particles;r.shadowCastingMode=ShadowCastingMode.Off;
            pool.Add(ps);return ps;
        }
        public void Impact(SpellAsset spell,Vector3 p,float radius=0,bool sound=true,Vector3? ground=null,ArenaRuntime arena=null,float now=0,Vector3? incoming=null){
            string e=spell.spec.element;var color=spell.Color;
            if(sound)Play("hit_"+e,p,.73f);
            float r=Mathf.Clamp(Mathf.Max(radius,Mathf.Max(.76f,spell.spec.radius)),.76f,9f);
            float scale=Mathf.Clamp(Mathf.Max(spell.spec.radius,r*.37f),.42f,2.65f);
            int count=e=="fire"?70:e=="thunder"?48:e=="gravity"?66:e=="ice"?64:spell.spec.id=="water_wave"?76:e=="water"?58:50;
            if(spell.spec.multi!=null)count=Mathf.Max(19,count/2);
            EmitBurst(ParticleMaterial(e),p,color,e,scale,count,false);
            if(e=="fire"||e=="rock"||e=="ice"||e=="water"||e=="wind"){
                var smoke=e=="fire"?new Color(.23f,.14f,.14f,.82f):e=="rock"?new Color(.47f,.32f,.20f,.84f):
                    e=="ice"?new Color(.59f,.79f,.87f,.78f):e=="water"?new Color(.59f,.82f,.93f,.68f):new Color(.58f,.83f,.70f,.54f);
                EmitBurst(art.Material("VolcanicSmoke"),ground??p,smoke,e,scale,e=="fire"||e=="rock"?25:20,true);
            }
            signatures.RemoveAll(g=>!g);
            if(signatures.Count<22)signatures.Add(visuals.BuildImpact(spell,p,radius,ground,signatures.Count<4,arena,now,incoming));
        }
        void SurfaceSteam(Vector3 point){
            EmitBurst(art.Material("VolcanicSmoke"),point+Vector3.up*.14f,new Color(.75f,.80f,.82f,.68f),"water",.66f,16,true);
        }
        public void ReactionAt(BrawlArcano.Core.Reaction reaction,Vector3 center,Vector3 feet){
            if(reaction==BrawlArcano.Core.Reaction.None)return;
            signatures.RemoveAll(g=>!g);
            switch(reaction){
                case BrawlArcano.Core.Reaction.Steam:
                    EmitBurst(art.Material("VolcanicSmoke"),center,new Color(.64f,.77f,.80f,.78f),"water",.72f,22,true);
                    EmitBurst(ParticleMaterial("water"),center,new Color(.60f,.82f,.90f,.68f),"water",.48f,16,false);
                    break;
                case BrawlArcano.Core.Reaction.Conduct:
                    EmitBurst(ParticleMaterial("thunder"),center,new Color(1,.82f,.30f,.85f),"thunder",.58f,24,false);
                    if(signatures.Count<22){
                        var bolt=visuals.Bolt(transform,center+Vector3.up*.74f,feet+Vector3.right*.62f,new Color(1,.85f,.31f),.055f,4,.32f,12);
                        signatures.Add(bolt.gameObject);
                    }
                    break;
                case BrawlArcano.Core.Reaction.Freeze:
                    EmitBurst(ParticleMaterial("ice"),feet+Vector3.up*.25f,new Color(.52f,.85f,1,.88f),"ice",.62f,27,false);
                    EmitBurst(art.Material("VolcanicSmoke"),feet,new Color(.73f,.88f,.92f,.72f),"ice",.52f,16,true);
                    break;
            }
        }
        void EmitBurst(Material material,Vector3 p,Color color,string element,float scale,int count,bool cloud){
            count=BrawlArcano.Gameplay.GraphicsQuality.CosmeticCount(count,10);
            var ps=Borrow();if(!ps)return;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);ps.transform.position=p;
            var m=ps.main;m.startLifetime=cloud?new ParticleSystem.MinMaxCurve(.48f,1.25f):new ParticleSystem.MinMaxCurve(.33f,1.06f);
            m.gravityModifier=cloud?.08f:element=="rock"||element=="ice"?1.15f:element=="water"?.5f:0;
            m.startSize=cloud?new ParticleSystem.MinMaxCurve(.42f*scale,1.1f*scale):
                new ParticleSystem.MinMaxCurve(.075f*scale,(element=="fire"?.46f:element=="water"?.38f:element=="ice"?.43f:.55f)*scale);
            m.startColor=color;m.startRotation=new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
            var draw=ps.GetComponent<ParticleSystemRenderer>();draw.sharedMaterial=material;
            draw.renderMode=!cloud&&element=="water"?ParticleSystemRenderMode.Stretch:ParticleSystemRenderMode.Billboard;
            draw.lengthScale=1.4f;draw.velocityScale=.04f;
            var size=ps.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1,cloud?new AnimationCurve(new Keyframe(0,.43f),new Keyframe(.42f,1.25f),new Keyframe(1,1.65f)):
                new AnimationCurve(new Keyframe(0,.52f),new Keyframe(.14f,1),new Keyframe(.63f,.78f),new Keyframe(1,0)));
            var fade=ps.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                cloud?new[]{new GradientAlphaKey(.16f,0),new GradientAlphaKey(.86f,.18f),new GradientAlphaKey(.55f,.54f),new GradientAlphaKey(0,1)}:
                new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.93f,.30f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(grad);ps.Play();
            for(int i=0;i<count;i++){
                var dir=Random.onUnitSphere;
                dir.y=cloud?Mathf.Abs(dir.y)*.43f:element=="fire"?Mathf.Abs(dir.y)*.94f+.14f:
                    element=="water"||element=="ice"||element=="rock"?Mathf.Abs(dir.y)*.72f+.16f:element=="wind"?dir.y*.25f:dir.y;
                float speed=(cloud?1.1f+Random.value*1.8f:2.5f+Random.value*4.6f)*scale;
                var start=p+Random.insideUnitSphere*scale*(cloud?.25f:.12f)+Vector3.up*(cloud?.15f:.04f);
                var tint=cloud?color:Color.Lerp(color,Color.white,Random.value*.36f);
                ps.Emit(new ParticleSystem.EmitParams{position=start,velocity=dir*speed,startColor=tint},1);
            }
        }
        /// <summary>Short, abstract holographic lines for the optional
        /// optical minigame. No smoke, bullets, real weapon audio, physics,
        /// recoil simulation, or elemental residue. Geometry is truncated
        /// at the authoritative contact rather than extending through walls.</summary>
        public void ChaosAttack(Vector3 origin,Vector3 direction,Vector3 end,bool blade,bool touched){
            PlayChaosCue(blade,origin);
            chaosAttacks.RemoveAll(g=>!g);if(chaosAttacks.Count>=12)return;
            var g=new GameObject(blade?"Chaos optical crescent":"Chaos prismatic pulse");g.transform.SetParent(transform,false);
            Color light=blade?new Color(1.38f,.62f,1.48f,.92f):new Color(.22f,1.35f,1.56f,.90f);
            Color rim=new Color(light.r,light.g,light.b,.32f);
            Vector3 d=direction.normalized,side=Vector3.Cross(Vector3.up,d).normalized;
            if(side.sqrMagnitude<.001f)side=Vector3.right;
            Vector3 up=Vector3.Cross(d,side).normalized;
            float length=Vector3.Distance(origin,end);
            if(blade){
                float reach=Mathf.Clamp(length,.14f,ChaosCombatReach());
                Vector3[] arc=new Vector3[19],edge=new Vector3[19];
                for(int i=0;i<arc.Length;i++){
                    float a=Mathf.Lerp(-54,54,i/(float)(arc.Length-1))*Mathf.Deg2Rad;
                    Vector3 radial=d*Mathf.Cos(a)+side*Mathf.Sin(a);
                    float lift=.10f*Mathf.Sin(a*1.8f);
                    arc[i]=origin+radial*reach+up*lift;
                    edge[i]=origin+radial*(reach*.83f)+up*(lift-.08f);
                }
                ChaosLine(g.transform,arc,light,.072f,false);
                ChaosLine(g.transform,edge,rim,.22f,false);
            }else{
                Vector3 from=origin+d*Mathf.Min(.68f,length*.17f)+side*.12f;
                ChaosLine(g.transform,new[]{from,end},light,.068f,false);
                ChaosLine(g.transform,new[]{from,end},rim,.14f,false);
                int loops=BrawlArcano.Gameplay.GraphicsQuality.CosmeticCount(3,2);
                for(int n=0;n<loops;n++){
                    Vector3 c=Vector3.Lerp(from,end,(n+1)/(float)(loops+2));
                    Vector3[] ring=new Vector3[6];float r=.105f+.037f*n;
                    for(int i=0;i<ring.Length;i++){
                        float a=i*2*Mathf.PI/ring.Length+n*.23f;
                        ring[i]=c+side*(r*Mathf.Cos(a))+up*(r*Mathf.Sin(a));
                    }
                    ChaosLine(g.transform,ring,light,.024f,true);
                }
            }
            if(touched){
                // A simple six-sided contact annunciator, distinct from the
                // arena's elemental impact glyphs and damage-bearing zones.
                Vector3[] ring=new Vector3[6];float radius=blade?.36f:.24f;
                for(int i=0;i<ring.Length;i++){
                    float a=i*2*Mathf.PI/ring.Length;
                    ring[i]=end-d*.015f+side*(radius*Mathf.Cos(a))+up*(radius*Mathf.Sin(a));
                }
                ChaosLine(g.transform,ring,new Color(1.2f,1.3f,1.4f,.82f),.042f,true);
            }
            var fade=g.AddComponent<FxEnvelope>();fade.life=blade?.36f:.28f;fade.startScale=fade.endScale=1;chaosAttacks.Add(g);
        }
        static float ChaosCombatReach()=>BrawlArcano.Magic.ChaosCombat.BladeReach;
        void ChaosLine(Transform parent,Vector3[] points,Color color,float width,bool loop){
            var node=new GameObject("Holographic contour");node.transform.SetParent(parent,false);
            var l=node.AddComponent<LineRenderer>();l.sharedMaterial=rings;l.useWorldSpace=true;l.loop=loop;
            l.positionCount=points.Length;l.SetPositions(points);l.startColor=l.endColor=color;l.widthMultiplier=width;
            l.numCapVertices=2;l.shadowCastingMode=ShadowCastingMode.Off;
        }
        readonly List<GameObject> chaosAttacks=new List<GameObject>();
        AudioClip chaosPulseCue,chaosCrescentCue;
        // Two short original electronic motifs, not weapon recordings.
        // Allocate once on active-event entry, reuse the existing spatial
        // voice pool, stop/destroy only these owned clips on interruption.
        public void BeginChaosAttacks(){
            if(!chaosPulseCue)chaosPulseCue=SynthChaosCue(false);
            if(!chaosCrescentCue)chaosCrescentCue=SynthChaosCue(true);
        }
        static AudioClip SynthChaosCue(bool blade){
            const int rate=22050;float duration=blade?.34f:.27f;
            int count=Mathf.RoundToInt(duration*rate);float[] samples=new float[count];
            float phase=0,smoothed=0,peak=.001f;uint rng=blade?0x72db3823u:0x7162dd41u;
            for(int i=0;i<count;i++){
                float t=i/(float)rate,u=t/duration;
                unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;}
                float noise=(rng&65535)/32767.5f-1;
                smoothed=Mathf.Lerp(smoothed,noise,.19f);
                float frequency=blade?Mathf.Lerp(220,690,Mathf.Sin(Mathf.PI*u)):
                    Mathf.Lerp(890,330,u)+42*Mathf.Sin(u*12);
                phase+=2*Mathf.PI*frequency/rate;
                // Pulse: tiny descending synthesized two-note confirmation.
                // Crescent: air-light bell glissando with a soft noise ribbon.
                float tone=blade?(.52f*Mathf.Sin(phase)+.23f*Mathf.Sin(phase*1.512f)+.22f*(noise-smoothed)*Mathf.Sin(Mathf.PI*u)):
                    (.63f*Mathf.Sin(phase)+.21f*Mathf.Sin(phase*2.01f)+.12f*Mathf.Sin(phase*1.335f)*Mathf.Exp(-t*7));
                float env=Mathf.Min(1,t*(blade?36:85))*Mathf.Pow(Mathf.Clamp01(1-u),1.45f);
                samples[i]=tone*env;peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            }
            for(int i=0;i<count;i++)samples[i]*=.62f/peak;
            var clip=AudioClip.Create(blade?"Original optical crescent cue":"Original prism pulse cue",count,1,rate,false);
            clip.SetData(samples,0);return clip;
        }
        void PlayChaosCue(bool blade,Vector3 origin){
            var clip=blade?chaosCrescentCue:chaosPulseCue;
            if(!clip||voices==null||voices.Length==0)return;
            var voice=voices[nextVoice++%voices.Length];
            voice.Stop();voice.transform.position=origin;voice.clip=clip;voice.volume=blade?.45f:.40f;voice.Play();
        }
        public void ClearChaosAttacks(){
            foreach(var g in chaosAttacks)if(g){g.SetActive(false);Destroy(g);}chaosAttacks.Clear();
            if(voices!=null)foreach(var voice in voices)
                if(voice&&((chaosPulseCue&&voice.clip==chaosPulseCue)||(chaosCrescentCue&&voice.clip==chaosCrescentCue))){
                    voice.Stop();voice.clip=null;
                }
            if(chaosPulseCue)Destroy(chaosPulseCue);
            if(chaosCrescentCue)Destroy(chaosCrescentCue);
            chaosPulseCue=chaosCrescentCue=null;
        }
        public GameObject ZoneAt(SpellAsset spell,Vector3 point,float radius){
            var g=RingAt(transform,point+Vector3.up*.018f,radius,spell.Color,0,.035f);
            var zone=visuals.BuildZone(g.transform,spell,radius);
            var animator=zone.AddComponent<ZoneVisual>();animator.radius=radius;animator.element=spell.spec.element;
            animator.material=ParticleMaterial(spell.spec.element);animator.tint=spell.Color;animator.visuals=visuals;
            return g;
        }
        readonly List<GameObject> signatures=new List<GameObject>(),casts=new List<GameObject>();
        readonly List<GameObject> debris=new List<GameObject>(),retiredShots=new List<GameObject>();
        public void RetireProjectile(GameObject g){
            if(!g)return;
            retiredShots.RemoveAll(x=>!x);
            if(retiredShots.Count>=32){Destroy(g);return;}
            // The authoritative shot is gone. Only its already emitted trail and
            // particles live for a short dissipating tail, with no collider.
            foreach(var r in g.GetComponentsInChildren<Renderer>()){
                if(r is TrailRenderer trail)trail.emitting=false;
                else if(!(r is ParticleSystemRenderer))r.enabled=false;
            }
            foreach(var arc in g.GetComponentsInChildren<LightningArc>())arc.enabled=false;
            foreach(var ps in g.GetComponentsInChildren<ParticleSystem>())ps.Stop(false,ParticleSystemStopBehavior.StopEmitting);
            retiredShots.Add(g);Destroy(g,.85f);
        }
        public void Fracture(Vector3 p,Color color,int count=9,string surface="stone"){
            count=BrawlArcano.Gameplay.GraphicsQuality.CosmeticCount(count,3);
            Play("fracture",p,.75f);
            debris.RemoveAll(x=>!x);
            for(int i=0;i<count&&debris.Count<96;i++){
                GameObject g;
                if(surface=="ice")g=visuals.Solid(transform,"Fractured conjured ice",visuals.Meshes.Shard,Vector3.zero,Vector3.one,Quaternion.identity,"ConjuredIce");
                else if(surface=="wood")g=visuals.Solid(transform,"Broken bark splinter",visuals.Meshes.Rock,Vector3.zero,Vector3.one,Quaternion.identity,"Bark");
                else if(surface=="basalt")g=visuals.Solid(transform,"Basalt fragments",visuals.Meshes.Rock,Vector3.zero,Vector3.one,Quaternion.identity,"VolcanicRock");
                else g=art.InstantiateModel("fracture_chunk",transform);
                g.transform.position=p+Random.insideUnitSphere*.38f;g.transform.localScale=Vector3.one*Random.Range(.12f,.28f);
                if(surface=="wood")g.transform.localScale=Vector3.Scale(g.transform.localScale,new Vector3(.44f,1.7f,.55f));
                foreach(var mr in g.GetComponentsInChildren<Renderer>())mr.shadowCastingMode=ShadowCastingMode.Off;
                var body=g.AddComponent<Rigidbody>();body.mass=.35f;body.AddForce((Random.onUnitSphere+Vector3.up*.65f)*4,ForceMode.Impulse);
                body.AddTorque(Random.onUnitSphere*2,ForceMode.Impulse);
                // Debris is cosmetic (no gameplay collision). Avoid becoming a spell obstacle.
                foreach(var c in g.GetComponentsInChildren<Collider>())c.enabled=false;
                debris.Add(g);Destroy(g,2.6f);
            }
            var dust=surface=="ice"?new Color(.57f,.75f,.84f,.68f):surface=="wood"?new Color(.35f,.28f,.16f,.75f):new Color(.46f,.35f,.27f,.73f);
            EmitBurst(art.Material("VolcanicSmoke"),p,dust,surface=="ice"?"ice":"rock",.58f,Mathf.Min(16,count+4),true);
        }
        void Update()=>residue?.Tick(Time.deltaTime);
        public void ResetEffects(){
            ClearChaosAttacks();residue?.Clear();
            foreach(var g in retiredShots)if(g)Destroy(g);retiredShots.Clear();
            foreach(var p in pool)p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach(var d in debris)if(d)Destroy(d);debris.Clear();
            foreach(var g in signatures)if(g)Destroy(g);signatures.Clear();foreach(var g in casts)if(g)Destroy(g);casts.Clear();
            if(voices!=null)foreach(var v in voices)v.Stop();
        }
        void OnDestroy(){ClearChaosAttacks();residue?.Clear();visuals?.Dispose();foreach(var m in elementParticles.Values)Destroy(m);}
    }
}
