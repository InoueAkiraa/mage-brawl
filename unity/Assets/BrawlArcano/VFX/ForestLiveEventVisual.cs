using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.Player;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>Three events in the woodland. All original geometry is
    /// scene presentation. No authority collider, hit, tile, shader-global
    /// lease or existing actor/bark renderer is mutated.</summary>
    public sealed class ForestLiveEventVisual:ILiveEventVisual {
        public const string BloomPrefix="Miraculous bloom • ";
        public const string GiantPrefix="Ancient walking bough • ";
        public const string HatPrefix="Carnaval • Head • ";
        public const string CharmPrefix="Carnaval • Staff charm • ";
        sealed class Flower {
            public StructureView Owner;
            public TerrainTile Tile;
            public Renderer Renderer;
            public Vector3 Base;
            public Quaternion Rotation;
            public float Scale,Delay;
        }
        sealed class Walker {
            public Transform Root,Trunk,Left,Right;
            public Renderer[] Renderers;
            public float Angle,Radius,Scale,Phase;
        }
        readonly string id;
        readonly GameObject root;
        readonly IReadOnlyList<ArcaneActor> actors;
        readonly ArcaneCamera camera;
        readonly ArenaRuntime arena;
        readonly Material pigment;
        readonly List<Mesh> ownedMeshes=new List<Mesh>();
        readonly List<Flower> blooms=new List<Flower>();
        readonly List<Renderer> spores=new List<Renderer>();
        readonly List<Walker> walkers=new List<Walker>();
        readonly List<ForestAdornFollower> apparel=new List<ForestAdornFollower>();
        readonly List<Renderer> all=new List<Renderer>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly AudioSource audio;readonly AudioClip cue;
        readonly uint seed;
        int triangles,bloomCap,sporeCap,walkerCap;
        bool climaxPlayed,disposed;
        static readonly int Strength=Shader.PropertyToID("_EventIntensity"),Clock=Shader.PropertyToID("_EventClock"),
            DitherScale=Shader.PropertyToID("_DitherScale"),Tint=Shader.PropertyToID("_BaseColor");
        public int VisibleObjects=>all.Count(r=>r&&r.enabled&&r.gameObject.activeInHierarchy);
        public int MeshTriangles=>triangles;
        public ForestLiveEventVisual(LiveEventFrame frame,ArenaRuntime arena,ArtCatalog art,IReadOnlyList<ArcaneActor> actors,ArcaneCamera camera){
            id=frame.Spec.Id;seed=frame.Seed;this.arena=arena;this.actors=actors;this.camera=camera;
            pigment=art.Material("ForestEventPaint");
            if(!pigment)throw new InvalidOperationException("Missing ForestEventPaint material");
            root=new GameObject("Live event presentation • "+id);
            root.transform.SetParent(arena.transform,false);
            if(id=="forest_bloom")PrepareBloom(art);
            else if(id=="forest_walking")PrepareWalkers();
            else if(id=="forest_carnival")PrepareCarnival();
            cue=MakeCue();audio=root.AddComponent<AudioSource>();audio.clip=cue;audio.playOnAwake=false;audio.spatialBlend=0;
            audio.volume=.30f;audio.Play();ApplyBudget();
        }
        Mesh Keep(Mesh m){ownedMeshes.Add(m);triangles+=(int)m.GetIndexCount(0)/3;return m;}
        Renderer Add(string name,Mesh mesh,Material material,Transform parent){
            if(!material)throw new InvalidOperationException("Missing forest event material: "+name);
            var o=new GameObject(name);
            o.layer=parent.gameObject.layer;o.transform.SetParent(parent,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            all.Add(r);return r;
        }
        static float Angle(StructureView s)=>Mathf.Atan2(s.spec.z,s.spec.x);
        static Vector3 Direction(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        void PrepareBloom(ArtCatalog art){
            var variants=new[]{Keep(ForestLiveEventMesh.Bloom(0)),Keep(ForestLiveEventMesh.Bloom(1))};
            var inner=arena.structures.Where(s=>s&&(s.spec.kind=="tree"||s.spec.kind=="bigtree")&&!s.spec.@fixed)
                .OrderBy(s=>s.spec.id,StringComparer.Ordinal).ToList();
            // Two locally-authored hero oaks are the event's central focus.
            // Then choose two concentric courses in eight directional sectors
            // so lower tiers retain a geographically distributed pattern.
            var order=inner.Where(s=>s.spec.id.StartsWith("forest_ancient_tree",StringComparison.Ordinal)).ToList();
            float offset=(seed%1009)*.00092f;
            for(int i=0;i<16;i++){
                float a=offset+(i%8)*Mathf.PI/4+(i>=8?.196f:0);
                var s=inner.Where(x=>!order.Contains(x)).OrderBy(x=>Mathf.Abs(Mathf.DeltaAngle(Angle(x)*Mathf.Rad2Deg,a*Mathf.Rad2Deg))*.12f+
                    Mathf.Abs(new Vector2(x.spec.x,x.spec.z).magnitude-(i<8?12:26))*.33f).FirstOrDefault();
                if(s)order.Add(s);
            }
            if(order.Count!=18)throw new InvalidOperationException("Expected two ancient oaks and sixteen trees");
            for(int i=0;i<order.Count;i++){
                var s=order[i];float angle=Mathf.Atan2(-s.spec.z,-s.spec.x);
                // The second layer wraps toward the approach from each side
                // rather than building a wall of flowers in the combat lane.
                angle+=i<2?-.20f:.38f*Mathf.Sin(i*2.39996f);
                Vector3 inward=Direction(angle);
                bool hero=s.spec.id.StartsWith("forest_ancient_tree",StringComparison.Ordinal);
                // Above roots of the big oaks, ordinary tree florets remain
                // compact. They do not replace the tree or its damage mesh.
                var p=s.transform.position+inward*(hero?s.spec.r*.88f:s.spec.r*.78f)+Vector3.up*(hero?.93f:.19f);
                var owner=s.GetComponentInParent<TerrainTile>();
                var r=Add(BloomPrefix+s.spec.id,variants[(i+(int)(seed%2))%2],pigment,root.transform);
                blooms.Add(new Flower{Owner=s,Tile=owner,Renderer=r,Base=s.transform.InverseTransformPoint(p),
                    Rotation=Quaternion.LookRotation(inward,Vector3.up),Scale=hero?1.38f:.74f+.12f*(i%3),Delay=i<2?0:.55f+.34f*(i/8)});
            }
            var orbit=Keep(ForestLiveEventMesh.SporeOrbit());var glow=art.Material("LiveCelestialTrace");
            for(int i=0;i<3;i++)spores.Add(Add("Pollen wave • "+i,orbit,glow,root.transform));
        }
        // Continuous woodland gorge's authored profile (same radii and hills;
        // walking feet remain beyond the canonical radius, below the kill plane).
        static readonly float[] GorgeRadii={41.6f,44.5f,51,62,76,100,155,220,300},GorgeElevations={-2.8f,-9.4f,-16.5f,-13,-8,0,10,18,12};
        static float GorgeHeight(float radius,float angle){
            int i=0;while(i<GorgeRadii.Length-2&&radius>GorgeRadii[i+1])i++;
            float height=Mathf.Lerp(GorgeElevations[i],GorgeElevations[i+1],Mathf.InverseLerp(GorgeRadii[i],GorgeRadii[i+1],radius));
            float rough=Mathf.Sin(angle*9+radius*.091f)*1.25f+Mathf.Cos(angle*5-radius*.16f)*1.7f+Mathf.Sin(angle*3+radius*.047f)*2.2f;
            return height+rough*Mathf.SmoothStep(.25f,1.25f,(radius-41)/48)*(1+Mathf.Clamp01((radius-65)/90)*1.8f);
        }
        void PrepareWalkers(){
            Mesh trunk=Keep(ForestLiveEventMesh.GiantBody()),left=Keep(ForestLiveEventMesh.GiantLeg(0)),right=Keep(ForestLiveEventMesh.GiantLeg(1));
            // Near cardinal directions, strong silhouettes beyond the
            // existing grove; leave the center entirely as combat space.
            float offset=((seed%1009)/1008f-.5f)*.25f;
            for(int i=0;i<4;i++){
                var o=new GameObject(GiantPrefix+i);o.transform.SetParent(root.transform,false);
                var torso=Add("Ancient crown and trunk",trunk,pigment,o.transform);
                var l=Add("Walking left root",left,pigment,o.transform);
                var r=Add("Walking right root",right,pigment,o.transform);
                l.transform.localPosition=Vector3.left*1.80f;r.transform.localPosition=Vector3.right*1.80f;
                walkers.Add(new Walker{Root=o.transform,Trunk=torso.transform,Left=l.transform,Right=r.transform,Renderers=new[]{torso,l,r},
                    Angle=(i==0?Mathf.PI*.58f:i==1?Mathf.PI*1.58f:i==2?Mathf.PI*.07f:Mathf.PI*1.05f)+offset,
                    Radius=62+3.2f*i,Scale=1.08f+i*.08f,Phase=i*2.31f});
            }
        }
        void PrepareCarnival(){
            if(camera==null||actors==null)throw new InvalidOperationException("Carnival requires actual actor and staff transforms");
            var hats=new Mesh[4];for(int i=0;i<4;i++)hats[i]=Keep(ForestLiveEventMesh.CarnivalHat(i));
            foreach(var a in actors)if(a&&a.visual){
                int variant=(a.Slot+(int)(seed%4))%4;
                var mesh=hats[variant];var label=ForestLiveEventMesh.CarnivalNames[variant];
                var head=a.visual.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Head");
                if(!head)throw new InvalidOperationException("Familiar lacks live Head pivot");
                var hat=Add(HatPrefix+label,mesh,pigment,root.transform);hat.gameObject.layer=head.gameObject.layer;
                // FBX bones are centimetre-scaled. Fit in metres and preserve
                // the original bone and hat (a deliberately silly hat stack).
                float desiredY=a.transform.position.y+1.80f;
                Vector3 center=head.position+Vector3.up*Mathf.Max(.27f,desiredY-head.position.y);
                hat.shadowCastingMode=a.Local?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.On;
                var follower=hat.gameObject.AddComponent<ForestAdornFollower>();
                follower.Initialize(head,hat,head.InverseTransformPoint(center),Quaternion.Inverse(head.rotation)*a.transform.rotation,Unscale(head,.94f),variant*.9f);
                apparel.Add(follower);
                MakeCharm(a.staffRelic,mesh,label,variant);
                if(a.Local)MakeCharm(camera.Relic,mesh,label,variant);
            }
        }
        static Vector3 Unscale(Transform parent,float metres){var v=parent.lossyScale;return new Vector3(
            metres/Mathf.Max(.001f,Mathf.Abs(v.x)),metres/Mathf.Max(.001f,Mathf.Abs(v.y)),metres/Mathf.Max(.001f,Mathf.Abs(v.z)));}
        void MakeCharm(StaffRelic owner,Mesh mesh,string label,int variant){
            if(!owner||!owner.CrystalPivot)throw new InvalidOperationException("Carnival requires original animated staff crystal");
            var r=Add(CharmPrefix+label,mesh,pigment,root.transform);r.gameObject.layer=owner.gameObject.layer;
            var p=owner.transform.InverseTransformPoint(owner.CrystalPivot.position);
            Vector3 shaft=p.normalized,side=Vector3.Cross(shaft,Vector3.forward);
            if(side.sqrMagnitude<.01f)side=Vector3.Cross(shaft,Vector3.right);side.Normalize();
            // Charm deliberately under/aside the actual crystal; keep grip,
            // jade jewel and conjuration halo unobscured.
            bool firstPerson=camera&&owner==camera.Relic;
            // The optical model sits close to the lower-right edge. Give
            // its charm extra clearance from the bronze aperture rather
            // than hiding it behind the original animated jewellery.
            var position=p*(firstPerson?.56f:.63f)+side*p.magnitude*(firstPerson?.25f:.12f);
            var rotation=Quaternion.FromToRotation(Vector3.up,shaft)*Quaternion.Euler(10,variant*25,48);
            var size=Vector3.one*p.magnitude*(firstPerson?.27f:.19f);
            // Use same layer as the real owner, not a second world impostor.
            if(!owner.GetComponentsInChildren<Renderer>(true).Any(x=>x!=r&&x.shadowCastingMode==ShadowCastingMode.On))
                r.shadowCastingMode=owner.GetComponentsInChildren<Renderer>(true).Any(x=>x!=r&&x.shadowCastingMode==ShadowCastingMode.ShadowsOnly)?ShadowCastingMode.ShadowsOnly:ShadowCastingMode.Off;
            else r.shadowCastingMode=ShadowCastingMode.On;
            var follower=r.gameObject.AddComponent<ForestAdornFollower>();
            follower.Initialize(owner.transform,r,position,rotation,size,variant*.9f);
            apparel.Add(follower);
        }
        public void ApplyBudget(){
            bloomCap=GraphicsQuality.CosmeticCount(blooms.Count,9);
            sporeCap=GraphicsQuality.CosmeticCount(spores.Count,1);
            walkerCap=GraphicsQuality.CosmeticCount(walkers.Count,2);
            // Every actor and local first-person charm survives even Batata.
            for(int i=0;i<blooms.Count;i++)if(blooms[i].Renderer)blooms[i].Renderer.enabled=i<bloomCap;
            for(int i=0;i<spores.Count;i++)if(spores[i])spores[i].enabled=i<sporeCap;
            for(int i=0;i<walkers.Count;i++)if(walkers[i].Root)walkers[i].Root.gameObject.SetActive(i<walkerCap);
        }
        void Style(Renderer r,float strength,float time,float dither=8){
            if(!r)return;block.Clear();block.SetFloat(Strength,Mathf.Clamp01(strength));block.SetFloat(Clock,time);block.SetFloat(DitherScale,dither);
            r.SetPropertyBlock(block);
        }
        public LiveAtmosphereFrame Apply(LiveEventFrame f){
            float s=f.Intensity,t=f.Elapsed;
            if(f.Phase==LiveEventPhase.Active&&!climaxPlayed){
                climaxPlayed=true;audio.Stop();audio.pitch=id=="forest_carnival"?1.14f:id=="forest_walking"?.72f:.94f;
                audio.volume=.29f;audio.Play();
            }
            if(id=="forest_bloom"){
                for(int i=0;i<blooms.Count;i++){
                    var b=blooms[i];var r=b.Renderer;
                    if(!r)continue;
                    // Birth and visibility respect actual structural stages,
                    // even when a spell destroys the tree during the event.
                    bool live=b.Owner&&b.Owner.IsAlive&&b.Owner.DamageStage<=1&&(!b.Tile||b.Tile.Alive);
                    float arrival=f.Phase==LiveEventPhase.Warning?Mathf.Clamp01((t-b.Delay*.8f)/f.Spec.Warning):
                        f.Phase==LiveEventPhase.Active?Mathf.SmoothStep(.21f,1,Mathf.Clamp01((t-f.Spec.Warning+.6f-b.Delay)/1.5f)):1;
                    float strength=s*arrival,scale=Mathf.SmoothStep(.16f,1,Mathf.Clamp01(strength*1.12f));
                    r.enabled=i<bloomCap&&live&&strength>.015f;
                    if(!r.enabled)continue;
                    r.transform.SetPositionAndRotation(b.Owner.transform.TransformPoint(b.Base),b.Rotation*Quaternion.Euler(0,0,4.5f*Mathf.Sin(t*.93f+i)*strength));
                    r.transform.localScale=Vector3.one*b.Scale*scale;
                    Style(r,strength,t+i*.65f);
                }
                for(int i=0;i<spores.Count;i++){
                    var r=spores[i];r.enabled=i<sporeCap&&s>.01f;
                    var orbit=r.transform;orbit.localPosition=Vector3.up*(.15f+1.7f*i+Mathf.Sin(t*.46f+i)*.48f);
                    orbit.localRotation=Quaternion.Euler(0,t*(i%2==0?6.1f:-4.7f)+i*83,0);
                    orbit.localScale=new Vector3(1+i*.53f+.12f*Mathf.Sin(t*.75f),1,1+i*.53f+.12f*Mathf.Sin(t*.75f));
                    block.Clear();block.SetFloat(Strength,s*.94f);block.SetFloat(Clock,t+i*.6f);
                    block.SetColor(Tint,new Color(1,.90f,.65f,.96f));r.SetPropertyBlock(block);
                }
                return new LiveAtmosphereFrame(new Color(1f,.79f,.49f),s*.21f,1+s*.045f);
            }
            if(id=="forest_walking"){
                for(int i=0;i<walkers.Count;i++){
                    var w=walkers[i];bool show=i<walkerCap&&s>.01f;w.Root.gameObject.SetActive(show);if(!show)continue;
                    float gait=t*.67f+w.Phase;
                    // March tangentially around the ravine instead of into the
                    // arena. Lift final pose from the actual landscape only.
                    float arc=w.Angle+(i%2==0?1:-1)*(Mathf.Clamp01(f.WholeProgress)*.41f);
                    Vector3 radial=Direction(arc);
                    Vector3 forward=Quaternion.Euler(0,i%2==0?-42:42,0)*-radial;
                    float rise=-15*(1-s)+GorgeHeight(w.Radius,arc)+11.1f*w.Scale+Mathf.Sin(gait*2)*(.30f*s);
                    w.Root.SetPositionAndRotation(arena.transform.position+radial*w.Radius+Vector3.up*rise,Quaternion.LookRotation(forward,Vector3.up));
                    w.Root.localScale=Vector3.one*w.Scale;
                    float angle=Mathf.Sin(gait)*13f*s;
                    w.Trunk.localRotation=Quaternion.Euler(-1.8f*s,9*Mathf.Sin(gait)*s,4.2f*Mathf.Sin(gait)*s);
                    w.Left.localRotation=Quaternion.Euler(angle,0,2.5f*s);
                    w.Right.localRotation=Quaternion.Euler(-angle,0,-2.5f*s);
                    for(int j=0;j<w.Renderers.Length;j++)Style(w.Renderers[j],s,t+w.Phase,1.8f);
                }
                // A passing canopy filters the same daylight source.
                return new LiveAtmosphereFrame(new Color(.55f,.70f,.39f),s*.40f,1-s*.29f);
            }
            if(id=="forest_carnival"){
                float scale=Mathf.SmoothStep(.18f,1,Mathf.Clamp01(s*1.3f));
                foreach(var a in apparel)if(a&&a.Target){
                    a.Set(scale,s,t);
                    Style(a.PropRenderer,Mathf.SmoothStep(.10f,1,s),t+a.Phase,13);
                }
                return new LiveAtmosphereFrame(new Color(1f,.89f,.54f),s*.10f,1+s*.025f);
            }
            return new LiveAtmosphereFrame(Color.white,0,1);
        }
        AudioClip MakeCue(){
            const int rate=22050;const float seconds=2.6f;int n=Mathf.RoundToInt(rate*seconds);var data=new float[n];
            uint rng=seed==0?1:seed;float prev=0,peak=.001f;
            float[] notes={523.25f,392,659.25f,293.66f,523.25f};
            for(int i=0;i<n;i++){
                float t=i/(float)rate,u=t/seconds;unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;}
                var noise=(rng&65535)/32767.5f-1;prev=Mathf.Lerp(prev,noise,.08f);
                float wave=0;
                if(id=="forest_bloom"){
                    wave=.17f*prev+.22f*Mathf.Sin(2*Mathf.PI*220*t)+.16f*Mathf.Sin(2*Mathf.PI*329.63f*t);
                    for(int j=0;j<4;j++){float a=t-j*.26f;if(a>=0)wave+=.16f*Mathf.Sin(2*Mathf.PI*(440+j*73)*a)*Mathf.Exp(-a*4)*Mathf.Clamp01(a*26);}
                }else if(id=="forest_walking"){
                    float phase=t*2*Mathf.PI;
                    wave=.37f*prev+.23f*Mathf.Sin(phase*(46+5*Mathf.Sin(u*4)))+.22f*Mathf.Sin(phase*78)*Mathf.Sin(u*11);
                    wave+=.14f*Mathf.Sin(phase*143+1.4f*Mathf.Sin(t*61))*(1-u);
                }else{

                    for(int j=0;j<5;j++){float age=t-j*.28f;if(age>=0)wave+=.44f*(Mathf.Sin(2*Mathf.PI*notes[j]*age)+.24f*Mathf.Sin(4*Mathf.PI*notes[j]*age))*Mathf.Exp(-age*7)*Mathf.Clamp01(age*80);}
                    wave+=.05f*prev;
                }
                data[i]=wave*Mathf.Pow(Mathf.Sin(Mathf.PI*u),1.1f);
                peak=Mathf.Max(peak,Mathf.Abs(data[i]));
            }
            for(int i=0;i<n;i++)data[i]*=.64f/peak;
            var clip=AudioClip.Create("Original forest cue • "+id,n,1,rate,false);clip.SetData(data,0);return clip;
        }
        public void Dispose(){
            if(disposed)return;disposed=true;
            // Every prop, including the FP charm, belongs to this event
            // root rather than the rig. No ragdoll can clone the material.
            if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            foreach(var m in ownedMeshes)if(m)UnityEngine.Object.Destroy(m);
            if(cue)UnityEngine.Object.Destroy(cue);
            apparel.Clear();blooms.Clear();walkers.Clear();spores.Clear();all.Clear();ownedMeshes.Clear();triangles=0;
        }
    }
}
