using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using GraphicsTier=BrawlArcano.Gameplay.GraphicsTier;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>
    /// Three world-scale apparitions of the Sanctuary. They never use the
    /// trap charge/material blocks, floor danger glyphs, damage or colliders.
    /// Every renderer belongs to this disposable match-local presentation.
    /// </summary>
    public sealed class SanctuaryLiveEventVisual:ILiveEventVisual {
        static readonly int Strength=Shader.PropertyToID("_EventIntensity"),Clock=Shader.PropertyToID("_EventClock"),
            Tint=Shader.PropertyToID("_BaseColor"),Style=Shader.PropertyToID("_EventStyle"),Map=Shader.PropertyToID("_BaseMap");
        static readonly Vector3[] BellPivots={
            new Vector3(-12.4f,20,-36),new Vector3(13.2f,22.2f,-39),
            new Vector3(-36,17.5f,6),new Vector3(36,15.8f,6)
        };
        static readonly float[] AbbeyColumns={0,-14.5f,14.5f,-29f,29f};
        static readonly Color[] Elements={new Color(1,.34f,.14f),new Color(.27f,.72f,1),
            new Color(1,.78f,.22f),new Color(.85f,.50f,.26f),new Color(.42f,.93f,1),
            new Color(.77f,.40f,1),new Color(.62f,1,.81f),new Color(1,.95f,.60f)};
        readonly GameObject root;
        readonly string id;
        readonly float seedPhase;
        readonly Material spectral;
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly List<Renderer> main=new List<Renderer>();
        readonly List<Renderer> ornaments=new List<Renderer>();
        readonly StructureView[] altars=new StructureView[8];
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        AudioClip cue;
        AudioSource source;
        Texture moonMap;
        bool climaxPlayed,disposed;
        int triangles,primaryCap,ornamentCap;

        public int VisibleObjects=>main.Count(Visible)+ornaments.Count(Visible);
        public int MeshTriangles=>triangles;
        static bool Visible(Renderer r)=>r&&r.enabled&&r.gameObject.activeInHierarchy;

        public SanctuaryLiveEventVisual(LiveEventFrame frame,ArenaRuntime arena,ArtCatalog art){
            id=frame.Spec.Id;seedPhase=frame.Seed%1201/1201f*2*Mathf.PI;
            root=new GameObject("Live event presentation • "+id);root.transform.SetParent(arena.transform,false);
            try{
                spectral=art.Material("LiveSanctuarySpectral");
                if(!spectral)throw new InvalidOperationException("Missing baked Sanctuary event material");
                switch(id){
                    case "sanctuary_ghostbells":{
                        var bell=Keep(SanctuarySpectralMesh.Bell());var echo=Keep(SanctuarySpectralMesh.Echo());
                        for(int i=0;i<4;i++)main.Add(Add("Phantom bell • "+i,bell));
                        for(int i=0;i<8;i++)ornaments.Add(Add("Airborne chime overtone • "+i,echo));
                        break;
                    }
                    case "sanctuary_resonance":{
                        var arch=Keep(SanctuarySpectralMesh.ResonanceArch());var organ=Keep(SanctuarySpectralMesh.ResonanceOrgan());
                        for(int i=0;i<8;i++){
                            string altarId="s"+i;
                            altars[i]=arena.structures.FirstOrDefault(v=>v&&v.spec.id==altarId);
                            if(!altars[i])throw new InvalidOperationException("Missing canonical altar "+altarId);
                            main.Add(Add("Resonance • arch of "+altarId,arch));ornaments.Add(Add("Resonance • floating organ crown "+i,organ));
                        }
                        break;
                    }
                    case "sanctuary_mirror_moon":{
                        var originalMoon=art.Material("SanctuaryMoon");
                        moonMap=originalMoon?originalMoon.GetTexture("_BaseMap"):null;
                        if(!moonMap)throw new InvalidOperationException("Missing Sanctuary crater atlas");
                        var moon=Keep(SanctuarySpectralMesh.MirrorMoon());
                        var arch=Keep(SanctuarySpectralMesh.ReflectedAbbey());var frameMesh=Keep(SanctuarySpectralMesh.MirrorFrame());
                        main.Add(Add("Mirage phase • reflected lunar surface",moon));
                        for(int i=0;i<5;i++)main.Add(Add("Inverted reflected cloister • "+i,arch));
                        for(int i=0;i<2;i++)ornaments.Add(Add("Lunar silver fracture iris • "+i,frameMesh));
                        break;
                    }
                    default:throw new InvalidOperationException("Unknown Sanctuary presentation "+id);
                }
                cue=MakeCue(id,frame.Seed);source=root.AddComponent<AudioSource>();source.clip=cue;
                source.playOnAwake=false;source.spatialBlend=0;source.volume=.29f;source.Play();
                ApplyBudget();Apply(frame);
            }catch{Dispose();throw;}
        }

        Mesh Keep(Mesh m){meshes.Add(m);triangles+=(int)m.GetIndexCount(0)/3;return m;}
        Renderer Add(string name,Mesh mesh){
            var o=new GameObject(name);o.transform.SetParent(root.transform,false);
            o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=spectral;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return r;
        }
        public void ApplyBudget(){
            var tier=GraphicsQuality.Active;
            if(id=="sanctuary_ghostbells"){
                primaryCap=tier==GraphicsTier.High?4:tier==GraphicsTier.Medium?3:2;
                ornamentCap=primaryCap*2;
            }else if(id=="sanctuary_resonance"){
                primaryCap=8;ornamentCap=tier==GraphicsTier.High?8:tier==GraphicsTier.Medium?4:0;
            }else {
                primaryCap=tier==GraphicsTier.High?6:tier==GraphicsTier.Medium?5:4;
                ornamentCap=tier==GraphicsTier.High?2:1;
            }
            for(int i=0;i<main.Count;i++)if(main[i])main[i].enabled=i<primaryCap;
            for(int i=0;i<ornaments.Count;i++)if(ornaments[i])ornaments[i].enabled=i<ornamentCap;
        }
        void Paint(Renderer r,float s,float t,Color tint,float mode,Texture texture=null){
            block.Clear();block.SetFloat(Strength,s);block.SetFloat(Clock,t);block.SetColor(Tint,tint);block.SetFloat(Style,mode);
            if(texture)block.SetTexture(Map,texture);r.SetPropertyBlock(block);
        }
        public LiveAtmosphereFrame Apply(LiveEventFrame frame){
            if(disposed)return new LiveAtmosphereFrame(Color.white,0,1);
            float s=frame.Intensity,t=frame.Elapsed;
            if(frame.Phase==LiveEventPhase.Active&&!climaxPlayed){
                climaxPlayed=true;source.Stop();source.pitch=id=="sanctuary_ghostbells"?.84f:id=="sanctuary_resonance"?1.16f:.90f;
                source.volume=.27f;source.Play();
            }
            switch(id){
                case "sanctuary_ghostbells":{
                    for(int i=0;i<4;i++){
                        var p=BellPivots[i];p.y+=(1-s)*6+s*Mathf.Sin(t*.45f+i)*.62f;
                        float beat=t*1.64f+i*1.42f+seedPhase*.15f;
                        var r=main[i];r.transform.localPosition=p;
                        r.transform.localRotation=Quaternion.Euler(Mathf.Sin(beat)*21*s,i*33,Mathf.Sin(beat+.8f)*9*s);
                        float bellSize=i<2?1.15f:1;
                        r.transform.localScale=Vector3.one*(i<2?4.7f*bellSize:4.2f);
                        Paint(r,s,t+i*.82f,new Color(.66f,.85f,1,.85f),0);
                        for(int k=0;k<2;k++){
                            float q=Mathf.Repeat(t*.43f+i*.207f+k*.50f+seedPhase*.03f,1);
                            var wave=ornaments[i*2+k];wave.transform.localPosition=p+Vector3.down*((5.1f+q*5.2f)*bellSize);
                            wave.transform.localScale=Vector3.one*((4.5f+q*8.4f)*bellSize);
                            wave.transform.localRotation=Quaternion.Euler(Mathf.Sin(beat)*6,0,Mathf.Sin(beat+.7f)*4);
                            Paint(wave,s*Mathf.Sin(Mathf.PI*q)*.76f,t+i,new Color(.70f,.90f,1,.79f),1);
                        }
                    }
                    return new LiveAtmosphereFrame(new Color(.56f,.69f,.94f),s*.29f,1-s*.19f);
                }
                case "sanctuary_resonance":{
                    for(int i=0;i<8;i++){
                        var a=altars[i];var b=altars[(i+1)%8];
                        bool intact=a&&b&&a.IsAlive&&b.IsAlive&&a.gameObject.activeInHierarchy&&b.gameObject.activeInHierarchy;
                        var r=main[i];var o=ornaments[i];r.enabled=intact&&i<primaryCap;o.enabled=intact&&i<ornamentCap;
                        if(!intact)continue;
                        var pa=a.transform.position;var pb=b.transform.position;var mid=(pa+pb)*.5f;
                        var across=pb-pa;across.y=0;float half=across.magnitude*.5f;
                        var rotation=Quaternion.LookRotation(Vector3.Cross(across,Vector3.up),Vector3.up);
                        // Elevated far above the playable warning marks: no
                        // new trigger radius, no cast charge, no fake floor.
                        float bottom=Mathf.Max(pa.y,pb.y)+5.4f;
                        r.transform.SetPositionAndRotation(new Vector3(mid.x,bottom+(1-s)*1.6f,mid.z),rotation);
                        r.transform.localScale=new Vector3(half,4.65f+s*.48f,4.65f);
                        float phase=2*Mathf.PI*(t*.37f-i/8f)+seedPhase*.21f;
                        float wave=.50f+.50f*Mathf.Cos(phase);
                        var color=Elements[i];
                        Paint(r,s*(.52f+.48f*wave),t-i*.19f,new Color(color.r,color.g,color.b,.94f),1);
                        o.transform.SetPositionAndRotation(new Vector3(pa.x,pa.y+8.1f+Mathf.Sin(phase)*.52f,pa.z),rotation);
                        o.transform.localScale=Vector3.one*(2.0f+wave*.64f);
                        Paint(o,s*(.45f+.55f*wave),t+i*.20f,color,1);
                    }
                    // Quietly warm the real surroundings, without changing
                    // colors/charge/range on the actual altar visuals.
                    return new LiveAtmosphereFrame(new Color(.85f,.72f,.96f),s*.21f,1+s*.06f);
                }
                case "sanctuary_mirror_moon":{
                    // The real moon and its single directional source stay
                    // where the Lighting audit authored them. This secondary
                    // phase is a smaller transparent moving optical echo.
                    var original=BiomeLook.SanctuaryMoonPosition;
                    var mirror=new Vector3(-original.x,original.y-9.2f,original.z+6.1f);
                    mirror.x+=3.5f*Mathf.Sin(t*.23f+seedPhase*.17f)*s;mirror.y+=(1-s)*11;
                    var moon=main[0];moon.transform.position=mirror;
                    moon.transform.localScale=Vector3.one*(8.7f+2*s);
                    moon.transform.rotation=Quaternion.Euler(0,t*.72f,9);
                    Paint(moon,s,t,new Color(.60f,.83f,1,.77f),2,moonMap);
                    for(int i=0;i<5;i++){
                        var arch=main[i+1];float x=AbbeyColumns[i];
                        arch.transform.localPosition=new Vector3(x,29.5f+Mathf.Abs(x)*.075f+(1-s)*16+Mathf.Sin(t*.48f+i)*.62f*s,-62-Mathf.Abs(x)*.13f);
                        arch.transform.localScale=new Vector3(5.9f,8.15f,5.4f);
                        arch.transform.localRotation=Quaternion.Euler(3.5f*Mathf.Sin(t*.3f+i)*s,-x*.22f,180+Mathf.Sin(t*.39f+i)*1.4f*s);
                        Paint(arch,s,t-i*.36f,new Color(.73f,.76f,1,.92f),3);
                    }
                    var toward=(root.transform.position-mirror).normalized;
                    for(int i=0;i<2;i++){
                        var iris=ornaments[i];iris.transform.position=mirror-toward*.27f*i;
                        iris.transform.rotation=Quaternion.FromToRotation(Vector3.up,toward)*Quaternion.Euler(i*17,t*3.2f*(i==0?1:-1),i*19);
                        iris.transform.localScale=Vector3.one*((i==0?12.4f:15.8f)+s*Mathf.Sin(t*.6f+i)*.57f);
                        Paint(iris,s*(i==0?.87f:.48f),t*.4f+i,new Color(.63f,.91f,1,.84f),1);
                    }
                    // Dim the main moon's shadow rig; the echo only carries
                    // pale diffuse scattering, never a second cast shadow.
                    return new LiveAtmosphereFrame(new Color(.57f,.63f,.93f),s*.36f,1-s*.21f);
                }
            }
            return new LiveAtmosphereFrame(Color.white,0,1);
        }

        static AudioClip MakeCue(string id,uint seed){
            const int rate=22050;const float length=3.4f;
            int count=(int)(rate*length);float phase=seed%131/131f*Mathf.PI,peak=.001f;
            var samples=new float[count];
            for(int i=0;i<count;i++){
                float t=i/(float)rate,u=t/length,v=0;
                if(id=="sanctuary_ghostbells"){
                    // Four original inharmonic bell partials, paired decay.
                    for(int k=0;k<2;k++){
                        float age=t-k*.78f;if(age<0)continue;
                        float f=k==0?116.54f:155.56f;
                        float tone=Mathf.Sin(2*Mathf.PI*f*age+phase)*.60f
                            +Mathf.Sin(2*Mathf.PI*f*2.76f*age)*.29f*Mathf.Exp(-1.4f*age)
                            +Mathf.Sin(2*Mathf.PI*f*4.14f*age)*.15f*Mathf.Exp(-3.8f*age);
                        v+=tone*Mathf.Exp(-1.65f*age)*Mathf.Clamp01(age*105);
                    }
                }else if(id=="sanctuary_resonance"){
                    for(int k=0;k<8;k++){
                        float age=t-k*.24f;if(age<0)continue;
                        float f=174.61f*Mathf.Pow(2,(k==7?12:k*5%12)/12f);
                        v+=(Mathf.Sin(2*Mathf.PI*f*age)+.24f*Mathf.Sin(4*Mathf.PI*f*age))*Mathf.Exp(-4.7f*age)*Mathf.Clamp01(age*90)*.25f;
                    }
                }else {
                    float a=2*Mathf.PI*(96*t+13*t*t);
                    float b=2*Mathf.PI*(191*t-12*t*t)+phase;
                    v=.42f*Mathf.Sin(a)+.29f*Mathf.Sin(b)+.13f*Mathf.Sin(a+b);
                }
                v*=Mathf.Pow(Mathf.Sin(Mathf.PI*u),.88f);samples[i]=v;peak=Mathf.Max(peak,Mathf.Abs(v));
            }
            for(int i=0;i<count;i++)samples[i]*=.63f/peak;
            var clip=AudioClip.Create("Original spectral world cue • "+id,count,1,rate,false);clip.SetData(samples,0);return clip;
        }
        public void Dispose(){
            if(disposed)return;disposed=true;
            if(source)source.Stop();
            if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            foreach(var m in meshes)if(m)UnityEngine.Object.Destroy(m);
            if(cue)UnityEngine.Object.Destroy(cue);
            meshes.Clear();main.Clear();ornaments.Clear();triangles=0;
        }
    }
}
