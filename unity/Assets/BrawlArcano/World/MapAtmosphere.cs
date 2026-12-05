using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace BrawlArcano.World {
    public sealed class MapAtmosphere : MonoBehaviour {
        public Light sun,fill;
        public Volume grading;
        public BiomeLook Look{get;private set;}
        Material sky,ritualSky;GameObject weatherRoot,ambientRoot;ArtCatalog art;float arenaRadius;
        BrawlArcano.VFX.RitualWeatherVisual ritualWeather;
        string runningWeather="";
        int liveLease,nextLease;string liveEvent="";
        public string ActiveLiveEvent=>liveEvent;
        static readonly int LiveCloud=Shader.PropertyToID("_ArcaneLiveCloud"),SkyGust=Shader.PropertyToID("_ArcaneSkyGust"),
            EventSky=Shader.PropertyToID("_ArcaneEventSky"),EventSourceDir=Shader.PropertyToID("_ArcaneEventSourceDir"),
            RitualSky=Shader.PropertyToID("_ArcaneRitualSky"),RitualSourceDir=Shader.PropertyToID("_ArcaneRitualSourceDir");
        public bool OwnsLiveEvent(int lease)=>lease!=0&&lease==liveLease&&runningWeather=="";
        public bool TryBeginLiveEvent(string id,out int lease){
            lease=0;if(liveLease!=0||runningWeather!=""||string.IsNullOrEmpty(id))return false;
            liveLease=lease=++nextLease;liveEvent=id;return true;
        }
        void ResetLiveLease(){
            liveLease=0;liveEvent="";
            Shader.SetGlobalVector(LiveCloud,Vector4.zero);Shader.SetGlobalVector(SkyGust,Vector4.zero);Shader.SetGlobalVector(EventSky,Vector4.zero);Shader.SetGlobalVector(EventSourceDir,Vector4.zero);
        }
        public void ReleaseLiveEvent(int lease){
            if(!OwnsLiveEvent(lease))return;
            ResetLiveLease();RestoreBase();
        }
        // Presentation lease: an interrupted director can never restore over
        // a newer ritual or arena. No HP, colliders or shared assets are edited.
        public bool ApplyLiveEvent(int lease,Color tint,float tintAmount,float lightMultiplier,Vector4 cloud,Vector4 gust,Vector4 eventSky=default){
            if(!OwnsLiveEvent(lease))return false;
            tintAmount=Mathf.Clamp01(tintAmount);
            RenderSettings.fogColor=Color.Lerp(fog,tint,tintAmount*.35f);
            RenderSettings.fogDensity=density;
            ApplySkylight(tint,tintAmount);
            if(sun){sun.color=Color.Lerp(sunColor,tint,tintAmount*.16f);sun.intensity=sunIntensity*Mathf.Clamp(lightMultiplier,.58f,1.2f);}
            // Keep the source direction and reflection consistent with the
            // authored panorama; a passing cloud attenuates, never moves it.
            var skyColor=Color.Lerp(skyTint,tint,tintAmount*.22f);
            if(sky)sky.SetColor(sky.HasProperty("_Tint")?"_Tint":"_SkyTint",skyColor);
            CompositeSky(true,skyColor);
            Shader.SetGlobalVector(LiveCloud,cloud);Shader.SetGlobalVector(SkyGust,gust);Shader.SetGlobalVector(EventSky,eventSky);
            var source=sun?-sun.transform.forward:Vector3.up;Shader.SetGlobalVector(EventSourceDir,new Vector4(source.x,source.y,source.z,0));
            return true;
        }
        public string ActiveWeather=>runningWeather;
        public int FrostedSlots=>ritualWeather?.FrostedMaterialSlots??0;
        public int WeatherObjects=>ritualWeather?.VisibleObjects??0;
        public int WeatherTriangles=>ritualWeather?.MeshTriangles??0;
        Color fog,sunColor,skyTint;
        float sunIntensity,density;
        ColorAdjustments grade;
        static readonly int VeilParams=Shader.PropertyToID("_ArcaneVeilParams"),VeilColor=Shader.PropertyToID("_ArcaneVeilColor"),
            VeilScattering=Shader.PropertyToID("_ArcaneVeilScattering"),VeilLightDir=Shader.PropertyToID("_ArcaneVeilLightDir"),
            SkyTexture=Shader.PropertyToID("_ArcaneSkyPanorama"),SkyLook=Shader.PropertyToID("_ArcaneSkyLook"),SkyTint=Shader.PropertyToID("_ArcaneSkyTint"),
            CloudVolume=Shader.PropertyToID("_ArcaneCloudVolume"),CloudParams=Shader.PropertyToID("_ArcaneCloudParams"),CloudTint=Shader.PropertyToID("_ArcaneCloudTint");
        public void Apply(ArenaSpec arena,ArtCatalog art){
            ResetLiveLease();EndWeather();if(sky)Destroy(sky);this.art=art;arenaRadius=arena.radius;
            Look=BiomeLook.For(arena.id);fog=Look.Fog;sunColor=Look.Key;sunIntensity=Look.KeyEnergy;density=Look.FogDensity;skyTint=Look.SkyTint;
            var panorama=art.Panorama(arena.id);
            if(panorama){
                sky=new Material(Shader.Find("BrawlArcano/SeamlessPanorama"));sky.SetTexture("_MainTex",panorama);
                sky.SetFloat("_Exposure",Look.PanoramaExposure);sky.SetFloat("_Rotation",Look.PanoramaRotation);
                sky.SetColor("_Tint",skyTint);
            }else{
                sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",skyTint);
                sky.SetColor("_GroundColor",fog);sky.SetFloat("_AtmosphereThickness",1.1f);
            }
            RenderSettings.skybox=sky;
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientIntensity=1;
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            var reflection=art.Reflection(arena.id);
            RenderSettings.defaultReflectionMode=reflection?DefaultReflectionMode.Custom:DefaultReflectionMode.Skybox;
            RenderSettings.customReflectionTexture=reflection;
            RenderSettings.reflectionIntensity=Look.Reflection;
            if(sun){sun.transform.rotation=Quaternion.Euler(Look.KeyAngles);RenderSettings.sun=sun;}
            if(!fill){
                var go=new GameObject("Atmospheric bounce");go.transform.SetParent(transform,false);
                fill=go.AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;
            }
            fill.transform.rotation=Quaternion.Euler(Look.FillAngles);fill.color=Look.Fill;fill.intensity=Look.FillEnergy;
            if(grading&&grading.profile.TryGet<ColorAdjustments>(out grade)){
                grade.contrast.Override(Look.Contrast);grade.postExposure.Override(Look.Exposure);grade.saturation.Override(Look.Saturation);
            }
            Restore();SetAmbient(arena.id);
        }
        void CompositeSky(bool enabled,Color tint){
            var panorama=art?art.Panorama(Look.Id):null;
            if(panorama)Shader.SetGlobalTexture(SkyTexture,panorama);
            Shader.SetGlobalVector(SkyLook,new Vector4(Look.PanoramaExposure,Look.PanoramaRotation/360f,enabled&&panorama?1:0,0));
            Shader.SetGlobalColor(SkyTint,tint.linear);
        }
        void CloudSea(Color tint,float amount){
            bool active=Look.Id=="sky"&&art&&art.skyCloudVolume&&SystemInfo.supports3DTextures;
            if(active)Shader.SetGlobalTexture(CloudVolume,art.skyCloudVolume);
            Shader.SetGlobalVector(CloudParams,new Vector4(active?1:0,SkyCloudSea.MaxDistance,
                1+amount*(runningWeather=="frost_age"?.48f:.13f),.22f));
            Shader.SetGlobalColor(CloudTint,Color.Lerp(Color.white,tint,amount*.60f).linear);
        }
        void ApplySkylight(Color tint,float amount){
            CloudSea(tint,amount);
            RenderSettings.ambientSkyColor=Color.Lerp(Look.Sky,tint,amount*.38f);
            RenderSettings.ambientEquatorColor=Color.Lerp(Look.Equator,tint,amount*.28f);
            RenderSettings.ambientGroundColor=Color.Lerp(Look.Ground,tint,amount*.20f);
            var p=Look.Mist;p.x*=1+amount*(runningWeather=="frost_age"?.95f:.55f);
            Shader.SetGlobalVector(VeilParams,p);
            Shader.SetGlobalColor(VeilColor,Color.Lerp(Look.Veil,tint,amount*.45f).linear);
            Shader.SetGlobalColor(VeilScattering,Color.Lerp(Look.Scattering,tint,amount*.40f).linear);
            var direction=sun?-sun.transform.forward:Vector3.up;
            Shader.SetGlobalVector(VeilLightDir,new Vector4(direction.x,direction.y,direction.z,0));
        }
        void SetAmbient(string id){
            if(ambientRoot){ambientRoot.SetActive(false);Destroy(ambientRoot);ambientRoot=null;}
            if(id=="sky"||id=="island")return;
            bool forest=id=="forest",snow=id=="glacier",embers=id=="volcano";
            ambientRoot=new GameObject("Local biome climate • "+id);ambientRoot.transform.SetParent(transform,false);
            var p=ambientRoot.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=new ParticleSystem.MinMaxCurve(4f,8.5f);
            main.startSize=new ParticleSystem.MinMaxCurve(snow?.045f:.055f,snow?.135f:.17f);
            main.startColor=forest?new Color(.89f,.88f,.25f,.69f):snow?new Color(.82f,.92f,1,.66f):embers?new Color(1f,.40f,.075f,.76f):new Color(.82f,.49f,1,.47f);
            main.startSpeed=0;ambientCap=forest?140:snow?300:160;main.maxParticles=ambientCap;
            p.transform.position=Vector3.up*(snow?12:forest?2.0f:.75f);
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(arenaRadius*1.5f,forest?3.2f:1.8f,arenaRadius*1.5f);
            var vel=p.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
            vel.x=new ParticleSystem.MinMaxCurve(-.34f,.42f);vel.y=new ParticleSystem.MinMaxCurve(snow?-2.3f:embers?.4f:-.1f,snow?-1.2f:embers?1.7f:.28f);vel.z=new ParticleSystem.MinMaxCurve(-.28f,.32f);
            var noise=p.noise;noise.enabled=true;noise.strength=forest?.30f:.18f;noise.frequency=.35f;
            var em=p.emission;ambientRate=forest?19:snow?45:embers?26:17;em.rateOverTime=ambientRate;
            var col=p.colorOverLifetime;col.enabled=true;var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.23f),new GradientAlphaKey(.8f,.67f),new GradientAlphaKey(0,1)});col.color=new ParticleSystem.MinMaxGradient(g);
            var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=art.Material("FxParticle");r.shadowCastingMode=ShadowCastingMode.Off;
            ApplyVisualBudget();p.Play();p.Simulate(5f,true,false,true);p.Play();
        }
        int ambientCap;float ambientRate;
        public void ApplyVisualBudget(){
            ritualWeather?.ApplyBudget();
            if(!ambientRoot)return;
            var p=ambientRoot.GetComponent<ParticleSystem>();if(!p)return;
            float density=BrawlArcano.Gameplay.GraphicsQuality.CosmeticDensity;
            var main=p.main;main.maxParticles=Mathf.Max(1,Mathf.RoundToInt(ambientCap*density));
            var em=p.emission;em.rateOverTime=ambientRate*density;
        }
        // The presentation clock starts on accepted invocation, before any
        // gameplay modifier or impact is enabled. It is sampled by simulation.
        public float WeatherStrength{get;private set;}
        public void Tint(Color value,float amount)=>SampleWeather(value,amount,0,true);
        public void SampleWeather(Color value,float amount,float elapsed,bool active){
            amount=Mathf.Clamp01(amount);WeatherStrength=amount;
            RenderSettings.fogColor=Color.Lerp(fog,value,amount*.48f);
            ApplySkylight(value,amount);
            RenderSettings.fogDensity=density*(1+amount*(runningWeather=="frost_age"?1.10f:runningWeather=="astral_shift"?.75f:.54f));
            if(sun){
                // Never rotate the calibrated source; celestial weather
                // filters it. Distinct chromatic and energy responses.
                float filter=runningWeather=="meteorfall"?.34f:runningWeather=="astral_shift"?.50f:.29f;
                sun.color=Color.Lerp(sunColor,value,amount*.56f);
                sun.intensity=sunIntensity*(1-amount*filter);
            }
            if(ritualSky){
                ritualSky.SetFloat("_Strength",amount);
                // Same source/tint/exposure in skybox and opaque-depth
                // reconstruction. No seam or discontinuous panorama swap.
                var style=runningWeather=="meteorfall"?1:runningWeather=="astral_shift"?2:3;
                Shader.SetGlobalVector(RitualSky,new Vector4(style,amount,elapsed,active?1:0));
                var d=sun?-sun.transform.forward:Vector3.up;
                Shader.SetGlobalVector(RitualSourceDir,new Vector4(d.x,d.y,d.z,0));
            }else if(sky){
                string prop=sky.HasProperty("_Tint")?"_Tint":"_SkyTint";
                var tint=Color.Lerp(skyTint,value,amount*.57f);
                sky.SetColor(prop,tint);CompositeSky(true,tint);
            }
            ritualWeather?.Apply(amount,elapsed,active);
        }
        public void BeginWeather(string id,Color color,ArenaRuntime arena=null){
            if(liveLease!=0){ResetLiveLease();RestoreBase();}
            EndWeather();runningWeather=id;weatherRoot=new GameObject("Ritual weather • "+id);
            weatherRoot.transform.SetParent(transform,false);
            if(ambientRoot)ambientRoot.SetActive(false);
            // Use a distinct temporary sky material. The base panorama object is
            // never destroyed or recolored permanently by the ritual.
            if(sky&&sky.HasProperty("_MainTex")&&art.Material("FxRitualSky")){
                ritualSky=new Material(art.Material("FxRitualSky"));
                ritualSky.SetTexture("_MainTex",sky.GetTexture("_MainTex"));
                ritualSky.SetFloat("_Exposure",sky.HasProperty("_Exposure")?sky.GetFloat("_Exposure"):.75f);
                ritualSky.SetFloat("_Rotation",sky.HasProperty("_Rotation")?sky.GetFloat("_Rotation"):0);
                ritualSky.SetFloat("_RitualStyle",id=="meteorfall"?1:id=="astral_shift"?2:3);
                ritualSky.SetFloat("_Strength",0);ritualSky.SetColor("_Tint",skyTint);
                RenderSettings.skybox=ritualSky;CompositeSky(true,skyTint);
            }
            ritualWeather=new BrawlArcano.VFX.RitualWeatherVisual(art,weatherRoot.transform,arena,id,color);
            SampleWeather(color,0,0,false);
        }
        void EndWeather(){
            WeatherStrength=0;Shader.SetGlobalVector(RitualSky,Vector4.zero);Shader.SetGlobalVector(RitualSourceDir,Vector4.zero);
            ritualWeather?.Dispose();ritualWeather=null;
            if(weatherRoot){weatherRoot.SetActive(false);Destroy(weatherRoot);weatherRoot=null;}
            if(ritualSky){if(RenderSettings.skybox==ritualSky)RenderSettings.skybox=sky;Destroy(ritualSky);ritualSky=null;}
            if(ambientRoot)ambientRoot.SetActive(true);runningWeather="";
        }
        public void Restore(){ResetLiveLease();EndWeather();RestoreBase();}
        void RestoreBase(){
            if(sky)RenderSettings.skybox=sky;
            RenderSettings.fogColor=fog;RenderSettings.fogDensity=density;ApplySkylight(Color.clear,0);
            if(sun){sun.color=sunColor;sun.intensity=sunIntensity;}
            if(sky)sky.SetColor(sky.HasProperty("_Tint")?"_Tint":"_SkyTint",skyTint);CompositeSky(true,skyTint);
        }
        void OnDestroy(){ResetLiveLease();EndWeather();Shader.SetGlobalVector(VeilParams,Vector4.zero);Shader.SetGlobalVector(SkyLook,Vector4.zero);Shader.SetGlobalVector(CloudParams,Vector4.zero);if(ambientRoot)Destroy(ambientRoot);if(sky)Destroy(sky);}
    }
}
