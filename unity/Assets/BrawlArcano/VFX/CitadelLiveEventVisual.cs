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
    public sealed class CitadelLiveEventVisual:ILiveEventVisual {
        public const string DistrictPrefix="Distant monumental island • no gameplay collision";
        sealed class District {
            public Transform Transform;
            public Vector3 LocalPosition,LocalScale,WorldPosition;
            public Quaternion LocalRotation,WorldRotation;
            public Renderer Wake;
        }
        sealed class RelicSwap:IDisposable {
            readonly StaffRelic owner;readonly GameObject root;
            readonly List<(Renderer renderer,bool wasOff)> original=new List<(Renderer,bool)>();
            public StaffRelic Owner=>owner;
            public bool Visible=>root&&root.activeInHierarchy;
            public RelicSwap(StaffRelic owner,Mesh mesh,Material[] materials,string name,ArtifactPresentation presentation){
                this.owner=owner;
                if(!owner.CrystalPivot)throw new InvalidOperationException("Festival requires a real staff crystal");
                // Preserve the actual grip/sleeve/digits and animated jewel.
                // The four replaced groups have stable names in our own FBX.
                var groups=new HashSet<string>{"KeeperSceptre","StaffOrbitA","StaffOrbitB","StaffPendant"};
                var source=owner.GetComponentsInChildren<Renderer>(true);
                foreach(var r in source)if(groups.Contains(r.name))original.Add((r,r.forceRenderingOff));
                if(!original.Any(x=>x.renderer.name=="KeeperSceptre"))throw new InvalidOperationException("Missing original sceptre visual");
                var housing=original.First(x=>x.renderer.name=="KeeperSceptre").renderer;
                root=new GameObject((presentation==ArtifactPresentation.Emitter||presentation==ArtifactPresentation.Blade?"Anomalia • ":"Feira • ")+name);
                root.layer=owner.gameObject.layer;root.transform.SetParent(owner.transform,false);
                var core=owner.transform.InverseTransformPoint(owner.CrystalPivot.position);
                root.transform.localRotation=Quaternion.FromToRotation(Vector3.up,core.normalized);
                root.transform.localScale=Vector3.one*(core.magnitude/.747f);
                var filter=root.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterials=materials;
                renderer.shadowCastingMode=housing.shadowCastingMode;renderer.receiveShadows=housing.receiveShadows;
                foreach(var x in original)x.renderer.forceRenderingOff=true;
                Transform outlet=null;
                if(presentation==ArtifactPresentation.Emitter){
                    // Child of the same transformed mesh root, so the
                    // first-person and actor outlet follow grip, scale, pose
                    // and swaps exactly. No collider, renderer or light.
                    var marker=new GameObject("Chaos optical outlet");marker.layer=root.layer;
                    outlet=marker.transform;outlet.SetParent(root.transform,false);
                    outlet.localPosition=FestivalRelicMesh.ChaosOpticalOutlet;
                }
                owner.SetFestivalArtifact(name,presentation,outlet);
            }
            public void Dispose(){
                foreach(var x in original)if(x.renderer)x.renderer.forceRenderingOff=x.wasOff;
                if(owner)owner.SetFestivalArtifact("");
                if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            }
        }

        readonly string id;readonly GameObject root;readonly ArenaRuntime arena;readonly ArcaneCamera camera;
        readonly IReadOnlyList<ArcaneActor> actors;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Renderer> traces=new List<Renderer>();
        readonly List<District> districts=new List<District>();
        readonly List<RelicSwap> swaps=new List<RelicSwap>();
        readonly CrownAmbience[] crowns;
        readonly IdleOrbit[] instruments;
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly AudioClip cue;readonly AudioSource source;
        readonly Material[] relicMaterials;readonly uint seed;
        bool climaxPlayed,festivalActive;int triangles;
        static readonly int Strength=Shader.PropertyToID("_EventIntensity"),Clock=Shader.PropertyToID("_EventClock"),Tint=Shader.PropertyToID("_BaseColor");
        public int VisibleObjects=>traces.Count(r=>r&&r.enabled&&r.gameObject.activeInHierarchy)+swaps.Count(x=>x.Visible);
        public int MeshTriangles=>triangles;
        public CitadelLiveEventVisual(LiveEventFrame frame,ArenaRuntime arena,ArtCatalog art,IReadOnlyList<ArcaneActor> actors,ArcaneCamera camera){
            id=frame.Spec.Id;seed=frame.Seed;this.arena=arena;this.actors=actors;this.camera=camera;
            root=new GameObject("Live event presentation • "+id);root.transform.SetParent(arena.transform,false);
            crowns=arena.GetComponentsInChildren<CrownAmbience>(true);
            instruments=crowns.Select(c=>c.GetComponent<IdleOrbit>()).Where(i=>i).ToArray();
            if(id=="citadel_alignment"){
                var arm=CelestialEventMesh.Armillary();var seal=CelestialEventMesh.Constellation();Keep(arm);Keep(seal);
                for(int i=0;i<3;i++)Add("Celestial armillary "+i,arm,art.Material("LiveCelestialTrace"));
                for(int i=0;i<4;i++)Add("Constellation archive "+i,seal,art.Material("LiveCelestialTrace"));
            }else if(id=="citadel_parade"){
                var wake=CelestialEventMesh.IslandWake();Keep(wake);
                foreach(var t in arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith(DistrictPrefix,StringComparison.Ordinal)).OrderBy(t=>t.name,StringComparer.Ordinal)){
                    // Never move a physical object, even if a future artist
                    // accidentally reuses the scenic naming convention.
                    if(t.GetComponentsInChildren<Collider>(true).Length!=0)continue;
                    districts.Add(new District{Transform=t,LocalPosition=t.localPosition,LocalScale=t.localScale,LocalRotation=t.localRotation,
                        WorldPosition=t.position,WorldRotation=t.rotation,Wake=Add("Scenic island wake",wake,art.Material("LiveCelestialTrace"))});
                }
                if(districts.Count!=10)throw new InvalidOperationException("Expected ten nonphysical Citadel districts");
            }else if(id=="citadel_festival"||id=="chaos_relics"){
                if(camera==null||actors==null)throw new InvalidOperationException("Festival requires match actors and optical layer");
                relicMaterials=FestivalRelicMesh.Materials(art);
                if(id=="chaos_relics"){Keep(FestivalRelicMesh.BuildChaos(FestivalRelicMesh.ChaosProjectorId));Keep(FestivalRelicMesh.BuildChaos(FestivalRelicMesh.ChaosLightBladeId));}
                else for(int i=0;i<4;i++)Keep(FestivalRelicMesh.Build(FestivalRelicMesh.GroupBase(seed)+i));
            }
            cue=LiveEventAudio.Create(id,seed);
            source=root.AddComponent<AudioSource>();source.clip=cue;source.playOnAwake=false;source.spatialBlend=0;source.volume=.35f;source.Play();
            ApplyBudget();
        }
        void Keep(Mesh m){meshes.Add(m);triangles+=FestivalRelicMesh.Triangles(m);}
        Renderer Add(string name,Mesh mesh,Material material){
            if(!material)throw new InvalidOperationException("Missing celestial presentation material");
            var g=new GameObject(name);g.transform.SetParent(root.transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            traces.Add(r);return r;
        }
        public void ApplyBudget(){
            int cap=GraphicsQuality.CosmeticCount(traces.Count,id=="citadel_alignment"?4:5);
            for(int i=0;i<traces.Count;i++)if(traces[i])traces[i].enabled=i<cap;
        }
        void Style(Renderer r,float strength,float time,Color color){
            block.Clear();block.SetFloat(Strength,strength);block.SetFloat(Clock,time);block.SetColor(Tint,color);r.SetPropertyBlock(block);
        }
        void SetFestival(bool active){
            if(active==festivalActive)return;
            if(!active){
                foreach(var swap in swaps)swap.Dispose();swaps.Clear();if(camera)camera.CancelInspect();festivalActive=false;return;
            }
            festivalActive=true;
            // Rotate assignment by the authoritative seed; all four shapes
            // appear in a four-mage match. Local artifact is identical in
            // world shadow and first-person optical layer.
            foreach(var a in actors)if(a&&a.staffRelic){
                bool chaos=id=="chaos_relics";bool blade=((seed+(uint)a.Slot)&1u)!=0;
                int variant=chaos?(blade?FestivalRelicMesh.ChaosLightBladeId:FestivalRelicMesh.ChaosProjectorId):FestivalRelicMesh.BuildVariant(seed,a.Slot);
                var name=chaos?FestivalRelicMesh.ChaosName(variant):FestivalRelicMesh.Names[variant];
                var presentation=chaos?(blade?ArtifactPresentation.Blade:ArtifactPresentation.Emitter):variant>=4?ArtifactPresentation.Modern:ArtifactPresentation.Classic;
                var mesh=meshes[chaos?(blade?1:0):variant%4];
                swaps.Add(new RelicSwap(a.staffRelic,mesh,relicMaterials,name,presentation));
                if(a.Local&&camera.Relic)swaps.Add(new RelicSwap(camera.Relic,mesh,relicMaterials,name,presentation));
            }
        }
        // The two meshes are shared, not rebuilt when the event authority
        // selects the alternate fictional instrument.
        public void SetChaosEquipment(ArcaneActor actor,bool blade){
            if(id!="chaos_relics"||!festivalActive||!actor)return;
            int variant=blade?FestivalRelicMesh.ChaosLightBladeId:FestivalRelicMesh.ChaosProjectorId;
            var name=FestivalRelicMesh.ChaosName(variant);
            var presentation=blade?ArtifactPresentation.Blade:ArtifactPresentation.Emitter;
            void Replace(StaffRelic owner){
                if(!owner||owner.FestivalArtifact==name)return;
                int i=swaps.FindIndex(x=>x.Owner==owner);
                if(i<0)return;
                swaps[i].Dispose();swaps[i]=new RelicSwap(owner,meshes[blade?1:0],relicMaterials,name,presentation);
            }
            Replace(actor.staffRelic);
            if(actor.Local&&camera&&camera.Relic)Replace(camera.Relic);
        }
        public LiveAtmosphereFrame Apply(LiveEventFrame f){
            float s=f.Intensity,t=f.Elapsed;
            if(f.Phase==LiveEventPhase.Active&&!climaxPlayed){climaxPlayed=true;source.Stop();source.pitch=id=="citadel_festival"?1.15f:.86f;source.volume=.30f;source.Play();}
            if(id=="citadel_alignment"){
                foreach(var c in crowns)if(c)c.EventAlignment=s;
                foreach(var o in instruments)if(o)o.EventMultiplier=1+1.45f*s;
                float spin=t*7;
                for(int i=0;i<3;i++){
                    var r=traces[i];r.transform.localPosition=new Vector3(0,26+8*i,0);
                    r.transform.localScale=Vector3.one*(52+5*i);
                    r.transform.localRotation=Quaternion.Euler(i==0?14:i==1?27:-32,spin*(i%2==0?1:-.72f)+i*57,4+i*9);
                    Style(r,s,t+i*.6f,i==1?new Color(.64f,.89f,1,.90f):new Color(1,.85f,.57f,.94f));
                }
                for(int i=0;i<4;i++){
                    var r=traces[i+3];float a=Mathf.PI*2*i/4+.55f+t*.018f;
                    var p=new Vector3(Mathf.Cos(a)*98,31+4*(i%2),Mathf.Sin(a)*98);
                    r.transform.localPosition=p;r.transform.localRotation=Quaternion.LookRotation(-p,Vector3.up);
                    r.transform.localScale=Vector3.one*24;Style(r,s*.87f,t+i,new Color(.93f,.85f,.65f,.92f));
                }
                return new LiveAtmosphereFrame(new Color(.47f,.60f,1),s*.69f,1-s*.32f,sky:new Vector4(1,s,t,0));
            }
            if(id=="citadel_parade"){
                float elapsed=Mathf.Clamp01((f.Elapsed-f.Spec.Warning)/f.Spec.Duration);
                float turn=(.28f+.83f*Mathf.SmoothStep(0,1,elapsed))*s;
                var center=arena.transform.position;
                for(int i=0;i<districts.Count;i++){
                    var d=districts[i];if(!d.Transform)continue;
                    var orbit=Quaternion.AngleAxis(turn*Mathf.Rad2Deg,Vector3.up);
                    var p=center+orbit*(d.WorldPosition-center)+Vector3.up*(s*(2.5f+2.7f*Mathf.Sin(t*.54f+i*.8f)));
                    d.Transform.SetPositionAndRotation(p,orbit*d.WorldRotation*Quaternion.Euler(0,0,s*2.2f*Mathf.Sin(t*.51f+i)));
                    var planar=p-center;planar.y=0;float radius=planar.magnitude;
                    d.Wake.transform.localPosition=new Vector3(0,p.y-center.y-2.4f,0);
                    d.Wake.transform.localRotation=Quaternion.FromToRotation(Vector3.right,planar.normalized);
                    d.Wake.transform.localScale=Vector3.one*radius;
                    Style(d.Wake,s*.83f,t+i*.35f,new Color(.92f,.82f,.66f,.88f));
                }
                return new LiveAtmosphereFrame(new Color(.78f,.83f,1),s*.20f,1-s*.10f);
            }
            if(id=="chaos_relics"){
                // During warning and recovery the ordinary identities and
                // controls remain valid; equipment is live only in Active.
                SetFestival(f.Phase==LiveEventPhase.Active);
                return new LiveAtmosphereFrame(new Color(.52f,.84f,.92f),s*.19f,1+s*.035f);
            }
            if(id=="citadel_festival"){
                SetFestival(f.Phase==LiveEventPhase.Active||(f.Phase==LiveEventPhase.Recovery&&s>.35f));
                return new LiveAtmosphereFrame(new Color(1,.90f,.68f),s*.09f,1+s*.025f);
            }
            return new LiveAtmosphereFrame(Color.white,0,1);
        }
        public void Dispose(){
            SetFestival(false);
            foreach(var c in crowns)if(c)c.EventAlignment=0;
            foreach(var o in instruments)if(o)o.EventMultiplier=1;
            foreach(var d in districts)if(d.Transform){
                d.Transform.localPosition=d.LocalPosition;d.Transform.localRotation=d.LocalRotation;d.Transform.localScale=d.LocalScale;
            }
            if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            foreach(var mesh in meshes)if(mesh)UnityEngine.Object.Destroy(mesh);
            meshes.Clear();traces.Clear();districts.Clear();triangles=0;
            if(cue)UnityEngine.Object.Destroy(cue);
        }
    }
}
