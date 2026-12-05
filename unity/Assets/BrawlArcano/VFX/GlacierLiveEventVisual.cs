using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>Glacier's three independent scenic performances. Terrain
    /// traces follow alive collision-owned sectors; never damage or replace
    /// their meshes. A region-wide friction change belongs to the schedule.</summary>
    public sealed class GlacierLiveEventVisual:ILiveEventVisual {
        sealed class Trace {
            public Renderer Renderer;
            public TerrainTile Tile;
        }
        readonly string id;readonly GameObject root;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Renderer> curtains=new List<Renderer>(),wind=new List<Renderer>();
        readonly List<Trace> traces=new List<Trace>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly Material radiance,titanMaterial;
        readonly AudioClip cue;readonly AudioSource source;
        readonly float seedAngle;
        Renderer titan;int triangles;bool climaxPlayed;
        static readonly int Strength=Shader.PropertyToID("_EventIntensity"),Clock=Shader.PropertyToID("_EventClock"),
            Mode=Shader.PropertyToID("_EventMode"),Reveal=Shader.PropertyToID("_EventReveal"),Tint=Shader.PropertyToID("_BaseColor");
        public int VisibleObjects=>curtains.Count(Visible)+wind.Count(Visible)+traces.Count(t=>Visible(t.Renderer))+(Visible(titan)?1:0);
        public int MeshTriangles=>triangles;
        static bool Visible(Renderer r)=>r&&r.enabled&&r.gameObject.activeInHierarchy;
        public GlacierLiveEventVisual(LiveEventFrame frame,ArenaRuntime arena,ArtCatalog art){
            id=frame.Spec.Id;
            radiance=art.Material("LiveGlacierRadiance");titanMaterial=art.Material("LiveGlacierTitan");
            if(!radiance||!titanMaterial)throw new InvalidOperationException("Glacier event materials must be baked");
            seedAngle=((frame.Seed%1009)/1009f-.5f)*.18f;
            root=new GameObject("Live event presentation • "+id);root.transform.SetParent(arena.transform,false);
            try{
                if(id=="glacier_aurora"){
                    var sheet=Own(GlacierEventMesh.Curtain());
                    for(int i=0;i<6;i++)curtains.Add(Add("Glacial auroral drapery "+i,sheet,radiance));
                }else if(id=="glacier_fracture")BuildCracks(arena,frame.Seed);
                else if(id=="glacier_giant"){
                    titan=Add("Glacial titan • no collision",Own(GlacierEventMesh.Titan(frame.Seed)),titanMaterial);
                    var veil=Own(GlacierEventMesh.Drift());
                    for(int i=0;i<10;i++)wind.Add(Add("Ice powder high drift "+i,veil,radiance));
                }else throw new InvalidOperationException("Unknown glacier world event "+id);
                cue=MakeCue(id,frame.Seed);
                source=root.AddComponent<AudioSource>();source.playOnAwake=false;source.clip=cue;
                source.spatialBlend=0;source.volume=.32f;source.Play();
                ApplyBudget();
            }catch{Dispose();throw;}
        }
        Mesh Own(Mesh mesh){meshes.Add(mesh);triangles+=(int)mesh.GetIndexCount(0)/3;return mesh;}
        Renderer Add(string name,Mesh mesh,Material mat){
            var o=new GameObject(name);o.transform.SetParent(root.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;var r=o.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return r;
        }
        static void Subdivide(List<(Vector2 a,Vector2 b,float width)> paths,Vector2 a,Vector2 b,float width){
            int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.34f));
            for(int j=0;j<n;j++)paths.Add((Vector2.Lerp(a,b,j/(float)n),Vector2.Lerp(a,b,(j+1)/(float)n),width));
        }
        static void AddShard(List<Vector3> p,List<Vector2> uv,List<int> tri,Vector3 pos,float radius,float h,float turn,float radial){
            // Detached, visibly spectral ice facets drift above the actual
            // vein. They are joined to that sector's renderer and die with
            // it, with no extra draw call, collision or permanent geometry.
            var low=pos+Vector3.up*.26f;var tip=pos+Vector3.up*h+new Vector3(Mathf.Cos(turn)*radius*.48f,0,Mathf.Sin(turn)*radius*.48f);
            for(int j=0;j<5;j++){
                float a=turn+j*Mathf.PI*2/5,b=turn+(j+1)*Mathf.PI*2/5;
                var q=pos+new Vector3(Mathf.Cos(a)*radius,h*.48f,Mathf.Sin(a)*radius);
                var r=pos+new Vector3(Mathf.Cos(b)*radius,h*.48f,Mathf.Sin(b)*radius);
                int k=p.Count;p.AddRange(new[]{low,q,r,tip,q,r});
                float facet=2.10f+.16f*j;
                for(int i=0;i<6;i++)uv.Add(new Vector2(facet+(i>=3?.08f:0),radial));
                tri.AddRange(new[]{k,k+1,k+2,k+3,k+4,k+5});
            }
        }
        void BuildCracks(ArenaRuntime arena,uint seed){
            var rng=new System.Random(unchecked((int)seed)^99831);
            float Jitter(float width)=>((float)rng.NextDouble()-.5f)*width;
            var paths=new List<(Vector2 a,Vector2 b,float width)>();
            // Six deep radial mineral veins follow the canonical separated
            // floes. Broken, forked geometry is clipped to each actual
            // owner, never painted across the black gaps or over a dais.
            for(int ray=0;ray<6;ray++){
                float a=(ray+.50f)*Mathf.PI/3+Jitter(.055f);
                var dir=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var side=new Vector2(-dir.y,dir.x);
                var p=dir*4.85f;
                for(int i=0;i<12;i++){
                    float d=6.4f+i*2.02f;
                    var q=dir*d+side*(.48f*Mathf.Sin(i*2.2f)+Jitter(.59f));
                    Subdivide(paths,p,q,.50f-i*.010f);p=q;
                    if(i==1||i==5||i==8){
                        float sign=i%2==0?-1:1;
                        for(int b=0;b<2;b++){
                            var e=q+dir*(1.8f+b*.35f)+side*(sign*(2.0f+b*.8f));
                            var m=Vector2.Lerp(q,e,.53f)+dir*Jitter(.68f);
                            Subdivide(paths,q,m,.30f);Subdivide(paths,m,e,.22f);sign=-sign;
                        }
                    }
                }
            }
            // An old concentric fault encircles the raised sanctuary but
            // does not redraw its stairs. Broken polygonal courses radiate
            // into all six approach veins; this creates a silhouette readable
            // from the outer platforms as well as at close range.
            var ring=new Vector2[20];
            for(int i=0;i<ring.Length;i++){
                float a=i*Mathf.PI*2/ring.Length+.14f,d=7.35f+Jitter(1.4f);
                ring[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*d;
            }
            for(int i=0;i<ring.Length;i++){
                Subdivide(paths,ring[i],ring[(i+1)%ring.Length],.37f);
                if(i%2==0)Subdivide(paths,ring[i],ring[i].normalized*(9.55f+Jitter(.8f)),.25f);
            }
            foreach(var tile in arena.terrain.Where(t=>t&&t.Alive&&t.surface&&t.collision&&t.collision.enabled)
                .OrderBy(t=>t.WorldCenter.sqrMagnitude).ThenBy(t=>t.name,StringComparer.Ordinal)){
                if(traces.Count>=30)break;
                var p=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
                var fragmentSites=new List<(Vector3 point,float radial)>();
                foreach(var segment in paths){
                    var mid=(segment.a+segment.b)*.5f;
                    if(!tile.Contains(mid.x,mid.y))continue;
                    var along=(segment.b-segment.a).normalized;
                    var sample=new Vector3[4];var points=new Vector2[4];bool valid=false;
                    // Wider seams taper near a true boundary. Never extend
                    // across an absent collider merely to connect artwork.
                    for(int attempt=0;attempt<3&&!valid;attempt++){
                        float width=segment.width*(attempt==0?1:attempt==1?.67f:.38f);
                        var side=new Vector2(-along.y,along.x)*width;
                        points[0]=segment.a-side;points[1]=segment.a+side;
                        points[2]=segment.b-side;points[3]=segment.b+side;valid=true;
                        for(int i=0;i<4;i++){
                            var point=points[i];
                            if(!tile.TryHeight(point.x,point.y,out var y)){valid=false;break;}
                            // Slightly above the real compacted snow relief.
                            sample[i]=tile.transform.InverseTransformPoint(new Vector3(point.x,y+.155f,point.y));
                        }
                    }
                    if(!valid)continue;
                    int start=p.Count;
                    p.AddRange(sample);
                    for(int i=0;i<4;i++)uv.Add(new Vector2(i%2,Mathf.Clamp01(points[i].magnitude/30.5f)));
                    tri.AddRange(new[]{start,start+1,start+2,start+1,start+3,start+2});
                    if(mid.magnitude>6.5f&&(fragmentSites.Count==0||
                        Vector3.Distance(fragmentSites[fragmentSites.Count-1].point,(sample[0]+sample[3])*.5f)>1.35f))
                        fragmentSites.Add(((sample[0]+sample[3])*.5f,Mathf.Clamp01(mid.magnitude/30.5f)));
                }
                if(tri.Count==0)continue;
                // Two small levitating fractured ice shards, on the traced
                // sector itself; translucent/no fake walls. Sparse accents
                // rather than a particle storm in the combat space.
                if(fragmentSites.Count>1&&tri.Count>=18){
                    var site=fragmentSites[fragmentSites.Count/2];float spin=Jitter(6.28318f);
                    AddShard(p,uv,tri,site.point,.30f+Jitter(.09f),1.40f+Jitter(.42f),spin,site.radial);
                    var site2=fragmentSites[fragmentSites.Count-1];
                    AddShard(p,uv,tri,site2.point,.21f+Jitter(.06f),.72f+Jitter(.24f),spin+1.4f,site2.radial);
                }
                var mesh=new Mesh{name="Mineral vein surface • "+tile.name};mesh.SetVertices(p);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateBounds();
                var bounds=mesh.bounds;bounds.Expand(new Vector3(.30f,.5f,.30f));mesh.bounds=bounds;
                var trace=new Trace{Renderer=Add("Luminous fissure • "+tile.name,Own(mesh),radiance),Tile=tile};
                traces.Add(trace);Follow(trace);
            }
        }
        void Follow(Trace t){
            if(!t.Tile||!t.Renderer)return;
            var parent=root.transform;var owner=t.Tile.transform;var tr=t.Renderer.transform;
            tr.localPosition=parent.InverseTransformPoint(owner.position);
            tr.localRotation=Quaternion.Inverse(parent.rotation)*owner.rotation;
            var a=parent.lossyScale;var b=owner.lossyScale;tr.localScale=new Vector3(b.x/a.x,b.y/a.y,b.z/a.z);
        }
        static bool Alive(Trace t)=>t.Tile&&t.Tile.Alive&&t.Tile.collision&&t.Tile.collision.enabled&&t.Tile.surface&&t.Tile.surface.gameObject.activeInHierarchy;
        public void ApplyBudget(){
            int cap=GraphicsQuality.CosmeticCount(curtains.Count,3);
            for(int i=0;i<curtains.Count;i++)if(curtains[i])curtains[i].enabled=i<cap;
            cap=GraphicsQuality.CosmeticCount(wind.Count,5);
            for(int i=0;i<wind.Count;i++)if(wind[i])wind[i].enabled=i<cap;
            cap=GraphicsQuality.CosmeticCount(traces.Count,Mathf.Min(12,traces.Count));
            for(int i=0;i<traces.Count;i++)if(traces[i].Renderer)traces[i].Renderer.enabled=i<cap&&Alive(traces[i]);
        }
        void Style(Renderer r,float s,float t,float mode,Color color,float reveal=1){
            if(!r)return;block.Clear();block.SetFloat(Strength,s);block.SetFloat(Clock,t);block.SetFloat(Mode,mode);
            block.SetFloat(Reveal,reveal);block.SetColor(Tint,color);r.SetPropertyBlock(block);
        }
        public LiveAtmosphereFrame Apply(LiveEventFrame frame){
            float s=frame.Intensity,t=frame.Elapsed;
            if(frame.Phase==LiveEventPhase.Active&&!climaxPlayed){
                climaxPlayed=true;source.Stop();source.pitch=id=="glacier_giant"?.70f:id=="glacier_fracture"?.92f:1.13f;
                source.volume=.28f;source.Play();
            }
            ApplyBudget(); // a destroyed or restored owner on this tick is reflected before draw
            if(id=="glacier_aurora"){
                // Three compass directions survive the potato budget, plus
                // higher, less opaque layers between them on high/medium.
                for(int i=0;i<curtains.Count;i++){
                    var r=curtains[i];float a=Mathf.PI+.32f+seedAngle+(i%3)*2*Mathf.PI/3+(i>=3?.74f:0)+.07f*Mathf.Sin(t*.28f+i);
                    float radius=i<3?77:91;
                    r.transform.localPosition=new Vector3(Mathf.Cos(a)*radius,35+(i%3)*3+(i>=3?12:0)+1.5f*Mathf.Sin(t*.39f+i),Mathf.Sin(a)*radius);
                    r.transform.localRotation=Quaternion.LookRotation(new Vector3(-Mathf.Cos(a),0,-Mathf.Sin(a)));
                    r.transform.localScale=Vector3.one*(i<3?1.12f:1.05f);
                    Style(r,s*(i<3?1:.73f),t+i*1.9f,0,new Color(.21f,.96f,.70f,.97f));
                }
                return new LiveAtmosphereFrame(new Color(.15f,.68f,.76f),s*.67f,1-s*.34f,sky:new Vector4(31,s,t,0));
            }
            if(id=="glacier_fracture"){
                // First a pulse under the central arch, then a visible wave
                // outward. The network stays surface-owned even if players
                // damage a sector during the performance. No damage is
                // restored or synthesized by this class.
                float reveal=frame.Phase==LiveEventPhase.Warning?.22f+.17f*frame.Progress:
                    Mathf.Lerp(.39f,1.10f,Mathf.SmoothStep(0,1,Mathf.Clamp01((t-frame.Spec.Warning)/2.7f)));
                foreach(var trace in traces){
                    Follow(trace);
                    if(Alive(trace)){
                        float damaged=1-.18f*trace.Tile.DamageStage;
                        Style(trace.Renderer,s*damaged,t,1,new Color(.36f,.91f,1,.94f),reveal);
                    }
                }
                return new LiveAtmosphereFrame(new Color(.30f,.60f,1),s*.56f,1-s*.23f);
            }
            // The titan rises from the outer crevasse, visible well beyond
            // the ice floes. It never inserts collision, targets or cover.
            float angle=Mathf.PI-.22f+seedAngle+.07f*Mathf.Sin(t*.26f),distance=60;
            titan.transform.localPosition=new Vector3(Mathf.Cos(angle)*distance,-68+69*s+1.25f*s*Mathf.Sin(t*.52f),Mathf.Sin(angle)*distance);
            var toward=new Vector3(-Mathf.Cos(angle),0,-Mathf.Sin(angle));
            titan.transform.localRotation=Quaternion.LookRotation(toward)*Quaternion.Euler(-6+7*s,Mathf.Sin(t*.39f)*4*s,Mathf.Sin(t*.32f)*1.5f*s);
            block.Clear();block.SetFloat(Strength,s);block.SetFloat(Clock,t);titan.SetPropertyBlock(block);
            for(int i=0;i<wind.Count;i++){
                var w=wind[i];float a=angle+(i%5-2)*.31f+.32f*Mathf.Sin(t*.26f+i*.8f);
                float r=37+(i%3)*10;
                w.transform.localPosition=new Vector3(Mathf.Cos(a)*r,8+i%4*4+6*s+1.7f*Mathf.Sin(t*.63f+i),Mathf.Sin(a)*r);
                w.transform.localRotation=Quaternion.LookRotation(new Vector3(-Mathf.Cos(a),0,-Mathf.Sin(a)))*Quaternion.Euler(0,19*Mathf.Sin(i),-14+i%4*7);
                w.transform.localScale=Vector3.one*(.88f+i%3*.15f);
                Style(w,s*.90f,t+i*.55f,2,new Color(.59f,.82f,.97f,.72f));
            }
            return new LiveAtmosphereFrame(new Color(.44f,.76f,.92f),s*.48f,1-s*.25f);
        }
        static AudioClip MakeCue(string id,uint seed){
            // Original synthesized polar cue. A deterministic three-second
            // phrase, one sound at announcement and one at climax, no per-tick
            // allocations/playbacks. Moderate headroom retains combat foley.
            const int rate=22050;const float length=2.8f;var samples=new float[Mathf.RoundToInt(rate*length)];
            uint rng=seed==0?1:seed;float low=0,air=0,phase=0,peak=.001f;
            for(int i=0;i<samples.Length;i++){
                float t=i/(float)rate,x=t/length;
                unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;}
                float noise=(rng&65535)/32767.5f-1;low=Mathf.Lerp(low,noise,.026f);air=Mathf.Lerp(air,noise,.24f);
                float f=id=="glacier_giant"?Mathf.Lerp(47,30,x):Mathf.Lerp(110,76,x);
                phase+=f*Mathf.PI*2/rate;
                float tone;
                if(id=="glacier_aurora"){
                    tone=.18f*Mathf.Sin(phase)+.15f*Mathf.Sin(2*Mathf.PI*311.1f*t)+.12f*Mathf.Sin(2*Mathf.PI*466.2f*t);
                    tone+=(.24f*Mathf.Sin(2*Mathf.PI*622.2f*t)+.1f*(air-low))*Mathf.Exp(-6*Mathf.Abs(x-.42f));
                }else if(id=="glacier_fracture"){
                    float snap=Mathf.Exp(-Mathf.Abs(x-.28f)*95)+.65f*Mathf.Exp(-Mathf.Abs(x-.58f)*72);
                    tone=.46f*(air-low)*snap+.24f*low+.13f*Mathf.Sin(phase)+.11f*Mathf.Sin(2*Mathf.PI*831*t)*snap;
                }else{
                    tone=.39f*Mathf.Sin(phase)+.19f*Mathf.Sin(phase*2.02f+.45f*Mathf.Sin(t*7))+.35f*low+.24f*(air-low);
                }
                samples[i]=tone*Mathf.Pow(Mathf.Sin(Mathf.PI*x),1.2f);
                peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            }
            for(int i=0;i<samples.Length;i++)samples[i]*=.62f/peak;
            var clip=AudioClip.Create("Original glacier cue • "+id,samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        public void Dispose(){
            if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            foreach(var mesh in meshes)if(mesh)UnityEngine.Object.Destroy(mesh);
            meshes.Clear();curtains.Clear();wind.Clear();traces.Clear();triangles=0;titan=null;
            if(cue)UnityEngine.Object.Destroy(cue);
        }
    }
}
