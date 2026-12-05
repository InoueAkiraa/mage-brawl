using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.Magic;
using BrawlArcano.Player;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>Optical-only visual language for the two world anomalies.
    /// Shuffle is an airborne, original broken alphabet. Swap shows proposed
    /// pairs while warning and flashes only those the game authority confirms.
    /// Never moves an actor, changes loadouts, edits a source renderer, or
    /// creates a collider/secondary light; every object is event-owned.</summary>
    public sealed class ChaosWorldVisual:ILiveEventVisual {
        enum Role { Glyph, PageMargin, PairMarker, PairFoot, Portal, Echo }
        sealed class Piece {
            public Renderer Renderer;public MeshFilter Filter;
            public Role Role;public int Index,Pair,MinimumTier;
            public ArcaneActor Actor;public Mesh NormalMesh;
            public bool Wanted;
        }
        const string Shuffle="chaos_shuffle",Swap="chaos_swap";
        static readonly int Strength=Shader.PropertyToID("_EventIntensity"),Clock=Shader.PropertyToID("_EventClock"),Tint=Shader.PropertyToID("_BaseColor"),InkContrast=Shader.PropertyToID("_EventInkContrast");
        static readonly Color[] GlyphColors={
            new Color(1,.58f,.32f),new Color(.23f,.83f,1),new Color(1,.79f,.20f),new Color(.71f,.85f,.48f),
            new Color(.43f,1,.96f),new Color(.98f,.66f,1),new Color(.62f,.76f,1),new Color(.99f,.95f,.68f)
        };
        static readonly Color[] PairColors={new Color(1,.77f,.37f),new Color(.35f,.93f,1)};
        readonly List<Piece> pieces=new List<Piece>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Dictionary<int,Vector3> positionsBeforeSwap=new Dictionary<int,Vector3>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly GameObject root;readonly Material material;
        readonly ArenaRuntime arena;readonly IReadOnlyList<ArcaneActor> actors;readonly ArcaneCamera camera;
        readonly string id;readonly uint seed;readonly float radius;
        readonly Mesh[] glyphMesh=new Mesh[8],pairMarkers=new Mesh[2],pairFailures=new Mesh[2],pairPortals=new Mesh[2],pairFoot=new Mesh[2];
        AudioClip warningCue,activeCue;AudioSource source;
        LiveEventFrame last;
        bool disposed,climaxPlayed,swapResolved;
        uint movedMask;float swapElapsed;
        int triangles;
        public int VisibleObjects{
            get {int n=0;foreach(var p in pieces)if(p.Renderer&&p.Renderer.enabled&&p.Renderer.gameObject.activeInHierarchy)n++;return n;}
        }
        public int MeshTriangles=>triangles;
        public ChaosWorldVisual(LiveEventFrame frame,ArenaRuntime arena,ArtCatalog art,IReadOnlyList<ArcaneActor> actors,ArcaneCamera camera){
            this.id=frame.Spec.Id;seed=frame.Seed;this.arena=arena;this.actors=actors;this.camera=camera;
            radius=arena.Spec.radius;material=art.Material("LiveCelestialTrace");
            if(!material)throw new InvalidOperationException("Original world glyph material missing: LiveCelestialTrace");
            root=new GameObject("Live event presentation • "+id);root.transform.SetParent(arena.transform,false);
            try{
                if(id==Shuffle) BuildShuffle();
                else if(id==Swap) BuildSwap();
                else throw new ArgumentException("Unknown world anomaly "+id);
                warningCue=MakeCue(id,seed,false);activeCue=MakeCue(id,seed,true);
                source=root.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;
                source.volume=.26f;source.clip=warningCue;source.Play();
                Apply(frame);
            }catch{Dispose();throw;}
        }
        Mesh Keep(Mesh mesh){meshes.Add(mesh);triangles+=(int)mesh.GetIndexCount(0)/3;return mesh;}
        Piece Add(string name,Mesh mesh,Role role,int index,int pair,int tier,ArcaneActor actor=null){
            var g=new GameObject(name);g.transform.SetParent(root.transform,false);
            var f=g.AddComponent<MeshFilter>();f.sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.enabled=false;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            var p=new Piece{Renderer=r,Filter=f,NormalMesh=mesh,Role=role,Index=index,Pair=pair,MinimumTier=tier,Actor=actor};
            pieces.Add(p);return p;
        }
        void BuildShuffle(){
            for(int i=0;i<8;i++)glyphMesh[i]=Keep(Glyph(i));
            // Three sentences unfold at different heights; the first eight
            // symbols (complete alphabet) always exist on the potato tier.
            for(int i=0;i<24;i++)
                Add("Broken codex letter • "+i,glyphMesh[i%8],Role.Glyph,i,0,i/8);
            var margin=Keep(PageMargin());
            for(int i=0;i<3;i++)Add("Broken codex margin • "+i,margin,Role.PageMargin,i,0,i);
            // Small hovering annotations above the four magi, never in
            // their viewmodel hierarchy and never attached to their grip.
            for(int i=0;i<actors.Count;i++)if(actors[i])
                Add("Walking marginalia • "+actors[i].Slot,glyphMesh[(actors[i].Slot+(int)(seed%8))&7],Role.Glyph,24+i,0,0,actors[i]);
        }
        void BuildSwap(){
            for(int i=0;i<2;i++){
                pairMarkers[i]=Keep(PairMark(i,false));pairFailures[i]=Keep(PairMark(i,true));
                pairPortals[i]=Keep(Portal(i));pairFoot[i]=Keep(Foot(i));
            }
            // EXACT same proposed pairs as the authoritative rules. The
            // plan remains proposed even if one/both actors are unsafe.
            var plan=ChaosWorldRules.PlanPairs(seed,actors);
            int pair=0;
            foreach(var proposed in plan){
                foreach(var actor in new[]{proposed.First,proposed.Second}){
                    if(!actor)continue;
                    string slot=actor.Slot.ToString();
                    Add("Candidate pair sigil • "+pair+" · "+slot,pairMarkers[pair%2],Role.PairMarker,actor.Slot,pair%2,0,actor);
                    Add("Candidate transfer outline • "+pair+" · "+slot,pairPortals[pair%2],Role.Portal,actor.Slot,pair%2,0,actor);
                    Add("Transfer foot note • "+pair+" · "+slot,pairFoot[pair%2],Role.PairFoot,actor.Slot,pair%2,1,actor);
                    Add("Confirmed departure echo • "+pair+" · "+slot,pairPortals[pair%2],Role.Echo,actor.Slot,pair%2,2,actor);
                    positionsBeforeSwap[actor.Slot]=actor.transform.position;
                }
                pair++;
            }
        }
        public void ApplyBudget(){
            if(disposed)return;
            foreach(var p in pieces)if(p.Renderer)p.Renderer.enabled=p.Wanted&&p.MinimumTier<=(int)GraphicsQuality.Active;
        }
        void Paint(Piece p,float opacity,float time,Color color){
            p.Wanted=opacity>.014f;
            block.Clear();block.SetFloat(Strength,Mathf.Clamp01(opacity));block.SetFloat(Clock,time);
            block.SetColor(Tint,color);block.SetFloat(InkContrast,id==Shuffle||p.Role==Role.PairMarker?1f:0f);p.Renderer.SetPropertyBlock(block);
        }
        /// <summary>Called AFTER the real rule's one-shot active swap. Mask
        /// is by ACTOR SLOT, not visual index. Zero means no successful pair.
        /// No optical teleport flash is emitted for a failed candidate.</summary>
        public void SetSwapOutcome(uint actualMovedSlots,float elapsed){
            if(disposed||id!=Swap||swapResolved)return;
            swapResolved=true;movedMask=actualMovedSlots;swapElapsed=Mathf.Max(last.Spec.Warning,elapsed);
            if(movedMask!=0)PlayClimax();
            if(last.Phase==LiveEventPhase.Active)Apply(last);
        }
        public void SetSwapOutcome(int actualMovedSlots,float elapsed)=>SetSwapOutcome(unchecked((uint)actualMovedSlots),elapsed);
        void PlayClimax(){
            if(climaxPlayed||!source)return;
            climaxPlayed=true;source.Stop();source.clip=activeCue;source.volume=.33f;source.Play();
        }
        public LiveAtmosphereFrame Apply(LiveEventFrame frame){
            if(disposed)return new LiveAtmosphereFrame(Color.white,0,1);
            last=frame;float s=frame.Intensity,t=frame.Elapsed;
            if(id==Shuffle){
                if(frame.Phase==LiveEventPhase.Active)PlayClimax();
                SampleShuffle(frame);ApplyBudget();
                return new LiveAtmosphereFrame(new Color(.94f,.77f,1),s*.12f,1+s*.025f);
            }
            SampleSwap(frame);ApplyBudget();
            float flash=swapResolved&&movedMask!=0&&frame.Phase==LiveEventPhase.Active?1-Mathf.SmoothStep(0,1,Mathf.Clamp01((t-swapElapsed)/.8f)):0;
            return new LiveAtmosphereFrame(new Color(.61f,.87f,.98f),s*.07f+flash*.09f,1+flash*.07f);
        }
        static float Ease(float x)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(x));
        void SampleShuffle(LiveEventFrame frame){
            float t=frame.Elapsed,s=frame.Intensity;
            float activeAge=t-frame.Spec.Warning;
            float scramble=frame.Phase==LiveEventPhase.Warning?Ease(frame.Progress)*.18f:
                frame.Phase==LiveEventPhase.Active?Ease(activeAge/.85f):1-Ease(frame.Progress);
            int rotation=(int)(seed%8);
            float loft=Mathf.Clamp(radius*.20f,5.5f,10.5f);
            foreach(var p in pieces){
                var tr=p.Renderer.transform;
                if(p.Role==Role.PageMargin){
                    float marginRadius=radius*(.72f+.19f*p.Index)+6;
                    tr.localPosition=Vector3.up*(loft+p.Index*3.8f);
                    tr.localScale=new Vector3(marginRadius,marginRadius,marginRadius);
                    tr.localRotation=Quaternion.Euler(6+p.Index*7+scramble*12,t*(p.Index%2==0?4:-4)+p.Index*59,6);
                    Paint(p,frame.Phase==LiveEventPhase.Warning?.20f+.46f*Ease(frame.Progress):s*.82f,t,new Color(.89f,.66f,1));continue;
                }
                if(p.Actor){
                    if(!p.Actor.State.Alive){p.Wanted=false;continue;}
                    float bob=.16f*Mathf.Sin(t*2.4f+p.Index*1.7f);
                    tr.position=p.Actor.transform.position+Vector3.up*(2.75f+bob+scramble*.25f);
                    FaceCamera(tr,tr.position,p.Actor.transform.forward);
                    tr.localScale=Vector3.one*(.72f+.12f*scramble);
                    tr.rotation*=Quaternion.Euler(0,0,Mathf.Sin(t*2+p.Index)*scramble*12);
                    Paint(p,frame.Phase==LiveEventPhase.Warning?.20f+.50f*Ease(frame.Progress):s*.90f,t,GlyphColors[(p.Index-24+rotation)&7]);continue;
                }
                int band=p.Index/8,k=p.Index%8;
                float old=k*45f,next=((k*3+rotation+band*3)&7)*45f;
                // A deterministic genuine reorder, not random Transform
                // jitter. Extra gentle wobble makes the broken alphabet
                // feel mischievously alive at the peak of the anomaly.
                float a=(old+Mathf.DeltaAngle(old,next)*scramble+band*17+t*(band%2==0?7:-6))*Mathf.Deg2Rad;
                float r=radius*(.63f+.16f*band)+5;
                float height=loft+band*4.1f+Mathf.Sin(k*1.51f+t*.70f)*scramble*(1.1f+band*.40f);
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                tr.localPosition=radial*r+Vector3.up*height;
                tr.localRotation=Quaternion.LookRotation(-radial,Vector3.up)*Quaternion.Euler(0,0,13*scramble*Mathf.Sin(t*.87f+k*1.8f));
                tr.localScale=Vector3.one*(3.35f+band*.78f)*(1+.12f*scramble*Mathf.Sin(t*1.4f+k));
                Paint(p,frame.Phase==LiveEventPhase.Warning?.18f+.70f*Ease(frame.Progress):s*.96f,t,GlyphColors[k]);
            }
        }
        bool Moved(ArcaneActor actor)=>swapResolved&&actor.Slot>=0&&actor.Slot<32&&(movedMask&(1u<<actor.Slot))!=0;
        void SampleSwap(LiveEventFrame frame){
            float t=frame.Elapsed;
            bool warning=frame.Phase==LiveEventPhase.Warning,active=frame.Phase==LiveEventPhase.Active;
            if(warning)foreach(var actor in actors)if(actor)positionsBeforeSwap[actor.Slot]=actor.transform.position;
            float flash=active&&swapResolved?1-Ease((t-swapElapsed)/1.1f):0;
            foreach(var p in pieces){
                if(!p.Actor||!p.Actor.State.Alive){p.Wanted=false;continue;}
                bool moved=Moved(p.Actor);
                var tr=p.Renderer.transform;
                var at=p.Actor.transform.position;var forward=p.Actor.transform.forward;forward.y=0;
                if(forward.sqrMagnitude<.01f)forward=Vector3.forward;forward.Normalize();
                Color color=PairColors[p.Pair];
                float opacity=0,scale=1;
                switch(p.Role){
                    case Role.PairMarker:
                        bool failed=active&&swapResolved&&!moved;
                        p.Filter.sharedMesh=failed?pairFailures[p.Pair]:p.NormalMesh;
                        bool local=p.Actor.Local&&camera;
                        if(local){
                            // A small real, depth-tested world sigil in the
                            // upper-left periphery, not a full-screen overlay.
                            // The actual local mage's candidate identity is
                            // legible before an unseen counterpart moves.
                            tr.position=at+camera.FlatForward*2.65f-camera.FlatRight*.92f+Vector3.up*2.03f;
                            scale=.43f+(moved?.10f*flash:0);
                        }else{
                            tr.position=at+Vector3.up*(2.75f+.08f*Mathf.Sin(t*2+p.Pair));
                            scale=.78f+(moved?.22f*flash:0);
                        }
                        FaceCamera(tr,tr.position,forward);
                        // Crossed-out glyph on a rejected pair: no false
                        // success flash. A candidate is not a promise.
                        opacity=warning?.52f+.40f*Ease(frame.Progress):
                            active?(failed?.36f:moved?.56f+.39f*flash:.36f):.30f*frame.Intensity;
                        if(failed)color=new Color(.70f,.73f,.77f);
                        break;
                    case Role.Portal:
                        // Behind each mage in their own world coordinates,
                        // not a camera overlay that blocks aiming.
                        tr.position=at+Vector3.up*1.10f-forward*.83f;
                        tr.rotation=Quaternion.LookRotation(forward,Vector3.up);
                        scale=1.05f+1.0f*flash;
                        opacity=warning?(.15f+.45f*Ease(frame.Progress)):(moved?flash*.92f:0);
                        break;
                    case Role.PairFoot:
                        tr.position=at+Vector3.up*.13f;
                        tr.rotation=Quaternion.Euler(90,t*8+p.Pair*31,0);
                        scale=1.07f+flash*.57f;
                        opacity=warning?.48f:(moved?flash*.72f:0);
                        break;
                    case Role.Echo:
                        if(!positionsBeforeSwap.TryGetValue(p.Actor.Slot,out var old))old=at;
                        tr.position=old+Vector3.up*1.1f;
                        FaceCamera(tr,tr.position,forward);
                        scale=1.22f+1.55f*flash;
                        opacity=moved?flash*.53f:0;
                        break;
                }
                tr.localScale=Vector3.one*scale;Paint(p,opacity,t,color);
            }
        }
        void FaceCamera(Transform tr,Vector3 at,Vector3 fallback){
            var d=camera?camera.transform.position-at:-fallback;d.y=0;
            if(d.sqrMagnitude<.01f)d=-fallback;
            if(d.sqrMagnitude<.01f)d=Vector3.forward;
            tr.rotation=Quaternion.LookRotation(d,Vector3.up);
        }
        public void Dispose(){
            if(disposed)return;disposed=true;
            if(source)source.Stop();
            if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);
            if(warningCue)UnityEngine.Object.Destroy(warningCue);
            if(activeCue)UnityEngine.Object.Destroy(activeCue);
            pieces.Clear();meshes.Clear();positionsBeforeSwap.Clear();triangles=0;movedMask=0;
        }

        // The alphabet, punctuation and aperture frames are fully original
        // procedural stroke meshes in XY. No font library, PNG stock symbol,
        // proprietary UI or texture. Existing Celestial shader pulses UV x.
        sealed class Ink {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<Color> colors=new List<Color>();
            readonly List<int> faces=new List<int>();
            Color pigment=Color.white;float thicknessScale=1,depthOffset;
            public void Style(Color tint,float widthScale=1,float layer=0){pigment=tint;thicknessScale=widthScale;depthOffset=layer;}
            int P(Vector2 v,float u,float cross,float z,float alpha){
                int i=vertices.Count;vertices.Add(new Vector3(v.x,v.y,z+depthOffset));uv.Add(new Vector2(u,cross));colors.Add(new Color(pigment.r,pigment.g,pigment.b,alpha));return i;
            }
            void Quad(int a,int b,int c,int d){faces.Add(a);faces.Add(b);faces.Add(c);faces.Add(a);faces.Add(c);faces.Add(d);}
            public void Dot(Vector2 at,float r,float z=0,float alpha=1){
                const int n=10;r*=thicknessScale;int center=P(at,.5f,.5f,z,alpha);
                int first=vertices.Count;for(int i=0;i<n;i++){
                    float a=i*Mathf.PI*2/n;P(at+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,i/(float)n,0,z,alpha);
                }
                for(int i=0;i<n;i++){faces.Add(center);faces.Add(first+i);faces.Add(first+(i+1)%n);}
            }
            public void Stroke(float width,params Vector2[] points)=>Stroke(width,0,1,false,points);
            public void Stroke(float width,float z,float alpha,bool closed,params Vector2[] points){
                int count=points.Length+(closed?1:0);
                for(int i=0;i<count-1;i++){
                    var a=points[i%points.Length];var b=points[(i+1)%points.Length];var d=b-a;if(d.sqrMagnitude<.00001f)continue;
                    d.Normalize();var n=new Vector2(-d.y,d.x)*(width*.5f*thicknessScale);float u=i/(float)Mathf.Max(1,count-1),v=(i+1)/(float)Mathf.Max(1,count-1);
                    int k=P(a-n,u,0,z,alpha);P(a+n,u,1,z,alpha);P(b+n,v,1,z,alpha);P(b-n,v,0,z,alpha);Quad(k,k+1,k+2,k+3);
                }
                // Round cap/joints of each pen stroke.
                foreach(var v in points)Dot(v,width*.50f,z,alpha);
            }
            public void Arc(float radius,float start,float end,float width,int sections,float z=0,float alpha=1){
                var pts=new Vector2[sections+1];for(int i=0;i<=sections;i++){
                    float a=Mathf.Lerp(start,end,i/(float)sections)*Mathf.Deg2Rad;pts[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                }
                Stroke(width,z,alpha,false,pts);
            }
            public Mesh Build(string name){
                var m=new Mesh{name=name,hideFlags=HideFlags.DontSave};
                m.SetVertices(vertices);m.SetUVs(0,uv);m.SetColors(colors);m.SetTriangles(faces,0);m.RecalculateBounds();
                return m;
            }
        }
        static Vector2 V(float x,float y)=>new Vector2(x,y);
        static Mesh Glyph(int i){
            var ink=new Ink();const float w=.095f;
            void Draw(){
            switch(i){
                case 0:
                    ink.Stroke(w,V(-.46f,-.4f),V(.03f,.62f),V(.45f,-.4f));
                    ink.Stroke(.075f,V(-.26f,.03f),V(.25f,.03f),V(.42f,.18f));ink.Dot(V(0,-.56f),.063f);break;
                case 1:
                    ink.Stroke(w,V(-.52f,.2f),V(-.28f,.48f),V(0,.25f),V(.29f,.48f),V(.51f,.2f));
                    ink.Stroke(w,V(-.52f,-.22f),V(-.27f,.02f),V(0,-.24f),V(.28f,.02f),V(.52f,-.22f));
                    ink.Dot(V(0,-.50f),.058f);break;
                case 2:
                    ink.Stroke(w,V(-.35f,.55f),V(.30f,.55f),V(-.18f,.01f),V(.43f,.01f),V(-.38f,-.55f));
                    ink.Dot(V(.45f,.40f),.066f);break;
                case 3:
                    ink.Stroke(w,0,1,true,V(0,.55f),V(.43f,.13f),V(0,-.31f),V(-.43f,.13f));
                    ink.Stroke(w,V(0,.55f),V(0,-.55f));ink.Dot(V(.42f,-.46f),.052f);break;
                case 4:
                    ink.Stroke(w,V(-.36f,.42f),V(-.12f,.58f),V(.30f,.58f),V(.45f,.34f),V(.25f,.06f),V(0,-.08f),V(0,-.28f));
                    ink.Dot(V(0,-.51f),.095f);break; // the confused punctuation of a broken lexicon
                case 5:
                    ink.Stroke(w,V(-.43f,-.49f),V(.43f,.49f));
                    ink.Stroke(w,V(-.43f,.49f),V(.43f,-.49f));
                    ink.Stroke(.065f,0,1,true,V(0,.37f),V(.36f,0),V(0,-.37f),V(-.36f,0));break;
                case 6:{
                    var spiral=new Vector2[20];for(int k=0;k<spiral.Length;k++){
                        float u=k/(float)(spiral.Length-1),a=(-35+u*480)*Mathf.Deg2Rad,r=.50f*(1-.80f*u);
                        spiral[k]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
                    }
                    ink.Stroke(.081f,spiral);ink.Dot(V(.42f,.45f),.065f);break;
                }
                default:
                    ink.Stroke(.13f,V(0,.58f),V(.055f,.30f),V(0,-.15f));
                    ink.Dot(V(0,-.46f),.10f);ink.Stroke(.047f,V(-.44f,-.33f),V(-.44f,.33f),V(-.26f,.52f));
                    ink.Stroke(.047f,V(.44f,-.33f),V(.44f,.33f),V(.26f,.52f));break;
            }
            }
            ink.Style(new Color(.020f,.012f,.026f),2.05f,-.018f);Draw();
            ink.Style(Color.white,1.16f,0);Draw();
            return ink.Build("Original broken codex glyph • "+i);
        }
        static Mesh PageMargin(){
            // In XZ: two dashed margin strokes resembling a page torn
            // into three long strips, not a new impact/danger circle.
            var ink=new Ink();
            void Draw(){for(int i=0;i<3;i++){float a=20+i*120;ink.Arc(1,a,a+74,.021f,18,0,.78f);ink.Arc(.96f,a+10,a+59,.012f,14,0,.52f);}}
            ink.Style(new Color(.027f,.015f,.037f),1.8f,-.0015f);Draw();
            ink.Style(Color.white,1.12f,0);Draw();
            var m=ink.Build("Original broken codex page margin");
            var v=m.vertices;for(int i=0;i<v.Length;i++)v[i]=new Vector3(v[i].x,v[i].z,v[i].y);
            m.vertices=v;m.RecalculateBounds();return m;
        }
        static Vector2[] Shape(int pair,float r){
            int sides=pair==0?3:4;var pts=new Vector2[sides];for(int i=0;i<sides;i++){
                float angle=(90+360f*i/sides)*Mathf.Deg2Rad;pts[i]=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;
            }return pts;
        }
        static Mesh PairMark(int pair,bool failed){
            var ink=new Ink();
            void Draw(){
                ink.Stroke(.11f,0,1,true,Shape(pair,.54f));
                if(pair==0){ink.Dot(V(0,.06f),.080f);ink.Dot(V(0,-.16f),.048f);}
                else{ink.Stroke(.072f,V(-.15f,.15f),V(.15f,.15f),V(.15f,-.15f),V(-.15f,-.15f),V(-.15f,.15f));}
                if(failed)ink.Stroke(.095f,V(-.62f,-.62f),V(.62f,.62f));
            }
            ink.Style(new Color(.018f,.013f,.025f),1.63f,-.018f);Draw();
            ink.Style(Color.white,1f,0);Draw();
            return ink.Build("Original pair sigil • "+(pair==0?"triad":"square")+(failed?" · rejected":""));
        }
        static Mesh Foot(int pair){
            var ink=new Ink();
            ink.Stroke(.065f,0,.85f,true,Shape(pair,.79f));
            for(int i=0;i<4;i++){float a=i*90;ink.Arc(.94f,a+13,a+45,.041f,5,0,.54f);}
            return ink.Build("Portal • candidate foot symbol "+pair);
        }
        static Mesh Portal(int pair){
            var ink=new Ink();
            // Pair A: triadic aperture, three pointed fan-like crowns.
            // Pair B: nested diamond architecture and a quarter-turn spiral.
            // Hollow frames and linework, never solid scenery.
            ink.Stroke(.070f,0,1,true,Shape(pair,1.0f));
            ink.Stroke(.032f,.014f,.73f,true,Shape(pair,.84f));
            int sides=pair==0?3:4;
            for(int i=0;i<sides;i++){
                float a=(90+360f*i/sides)*Mathf.Deg2Rad;
                var radial=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var side=new Vector2(-radial.y,radial.x);
                ink.Stroke(.055f,.015f,.75f,false,radial*.87f-side*.10f,radial*1.13f,radial*.87f+side*.10f);
                ink.Dot(radial*1.15f,.062f,.022f,.88f);
            }
            if(pair==0){
                for(int i=0;i<3;i++)ink.Arc(.68f,20+i*120,80+i*120,.027f,8,.026f,.58f);
            }else{
                for(int i=0;i<4;i++)ink.Arc(.62f,10+i*90,61+i*90,.035f,8,.026f,.63f);
            }
            return ink.Build("Original hollow portal • "+(pair==0?"triadic fan":"quarter aperture"));
        }
        static AudioClip MakeCue(string id,uint seed,bool climax){
            const int rate=22050;float sec=climax?.78f:1.42f;int n=Mathf.RoundToInt(rate*sec);
            var data=new float[n];uint rng=seed==0?1:seed;float peak=.001f;
            float[] notes={469,601,397,731,532};
            for(int i=0;i<n;i++){
                float t=i/(float)rate,u=t/sec,env=Mathf.Pow(Mathf.Sin(Mathf.PI*u),1.4f);
                unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;}
                float noise=((rng&65535)/32767.5f-1)*.035f;
                float sound=0;
                if(id==Shuffle){
                    // Comedic rising/falling stumbles; no recognizable tune.
                    for(int j=0;j<notes.Length;j++){
                        float age=t-(climax?.08f:.18f)*j;if(age<0)continue;
                        sound+=Mathf.Sin(2*Mathf.PI*(notes[j]*age+27*age*age))*Mathf.Exp(-18*age)*Mathf.Clamp01(age*120)*.23f;
                    }
                    sound+=noise*.65f;
                }else{
                    float f=climax?720:380,slide=climax?-240:95;
                    sound=Mathf.Sin(2*Mathf.PI*(f*t+slide*t*t))*.31f+
                        Mathf.Sin(2*Mathf.PI*(f*.618f*t-slide*.5f*t*t))*.24f+noise;
                }
                data[i]=sound*env;peak=Mathf.Max(peak,Mathf.Abs(data[i]));
            }
            for(int i=0;i<n;i++)data[i]*=.59f/peak;
            var clip=AudioClip.Create("Original anomaly "+id+" • "+(climax?"climax":"herald"),n,1,rate,false);
            clip.SetData(data,0);return clip;
        }
    }
}
