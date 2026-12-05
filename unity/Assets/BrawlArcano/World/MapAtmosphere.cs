using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.World {
    public sealed class MapAtmosphere : MonoBehaviour {
        public Light sun,fill;
        Material sky,ritualSky;GameObject weatherRoot,ambientRoot;ArtCatalog art;float arenaRadius;
        BrawlArcano.VFX.RitualWeatherVisual ritualWeather;
        string runningWeather="";
        public string ActiveWeather=>runningWeather;
        public int FrostedSlots=>ritualWeather?.FrostedMaterialSlots??0;
        Color fog,ambient,sunColor,skyTint;
        float sunIntensity,density;
        public void Apply(ArenaSpec arena,ArtCatalog art){
            if(sky)Destroy(sky);this.art=art;arenaRadius=arena.radius;
            var theme=arena.theme??new ThemeSpec();
            bool island=arena.id=="island";
            fog=ArenaFactory.Parse(theme.fog,new Color(.44f,.36f,.57f));ambient=ArenaFactory.Parse(theme.skyHorizon,new Color(.53f,.48f,.61f));
            sunColor=ArenaFactory.Parse(theme.sun,new Color(1,.79f,.52f));sunIntensity=theme.sunEnergy>0?theme.sunEnergy:2.15f;
            density=theme.fogDensity>0?theme.fogDensity:(island?.008f:.0055f);
            bool forest=arena.id=="forest",day=arena.id=="sky",glacier=arena.id=="glacier",traps=arena.id=="traps",volcano=arena.id=="volcano";
            Texture2D panorama=island?art.skyPanorama:forest?art.skyForest:day?art.skyRuins:glacier?art.skyDay:traps?art.skySanctuary:volcano?art.skyVolcano:null;
            if(island){fog=new Color(.52f,.43f,.59f);ambient=new Color(.61f,.52f,.64f);sunIntensity=2.05f;density=.0067f;}
            if(forest){fog=new Color(.30f,.46f,.45f);ambient=new Color(.58f,.64f,.52f);sunColor=new Color(1f,.91f,.67f);sunIntensity=2.72f;density=.0104f;}
            if(day){fog=new Color(.61f,.73f,.91f);ambient=new Color(.67f,.74f,.84f);sunColor=new Color(1f,.93f,.80f);sunIntensity=2.62f;density=.0045f;}
            if(glacier){fog=new Color(.56f,.71f,.86f);ambient=new Color(.61f,.74f,.87f);sunColor=new Color(1f,.98f,.93f);sunIntensity=2.20f;density=.0085f;}
            if(volcano){fog=new Color(.43f,.31f,.38f);ambient=new Color(.66f,.58f,.61f);sunColor=new Color(1f,.83f,.66f);sunIntensity=2.65f;density=.0105f;}
            if(traps){fog=new Color(.33f,.29f,.43f);ambient=new Color(.57f,.54f,.65f);sunColor=new Color(.77f,.84f,1f);sunIntensity=2.05f;density=.0105f;}
            if(panorama){
                sky=new Material(Shader.Find("BrawlArcano/SeamlessPanorama"));sky.SetTexture("_MainTex",panorama);
                sky.SetFloat("_Exposure",island?.66f:forest?.61f:day?.64f:glacier?.74f:traps?.78f:.85f);
                sky.SetFloat("_Rotation",island?18:forest?132:day?28:glacier?51:traps?105:173);
                skyTint=island?new Color(.98f,.91f,1f):Color.white;sky.SetColor("_Tint",skyTint);
            }else{
                sky=new Material(Shader.Find("Skybox/Procedural"));skyTint=ArenaFactory.Parse(theme.skyTop,new Color(.3f,.4f,.5f));
                sky.SetColor("_SkyTint",skyTint);sky.SetColor("_GroundColor",ArenaFactory.Parse(theme.groundHorizon,fog));sky.SetFloat("_AtmosphereThickness",1.1f);
            }
            RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            Restore();
            if(sun)sun.transform.rotation=Quaternion.Euler(island?31:forest?38:day?48:glacier?35:volcano?31:27,volcano?26:forest?145:day?148:traps?18:-29,0);
            if(!fill){
                var go=new GameObject("Atmospheric bounce");go.transform.SetParent(transform,false);
                fill=go.AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;
            }
            fill.transform.rotation=island?Quaternion.Euler(30,219,0):glacier?Quaternion.Euler(34,255,0):volcano?Quaternion.Euler(31,218,0):forest?Quaternion.Euler(40,225,0):day?Quaternion.Euler(35,230,0):traps?Quaternion.Euler(34,210,0):Quaternion.Euler(56,forest||volcano||traps?-45:146,0);
            fill.color=island?new Color(.98f,.83f,.72f):forest?new Color(.69f,.88f,.88f):volcano?new Color(.76f,.74f,.98f):traps?new Color(1f,.80f,.58f):Color.Lerp(fog,Color.white,.6f);
            fill.intensity=island?1.28f:forest?1.21f:day?1.22f:volcano?1.43f:traps?1.28f:glacier?1.04f:.56f;
            SetAmbient(arena.id);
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
            main.startSpeed=0;main.maxParticles=forest?140:snow?300:160;
            p.transform.position=Vector3.up*(snow?12:forest?2.0f:.75f);
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(arenaRadius*1.5f,forest?3.2f:1.8f,arenaRadius*1.5f);
            var vel=p.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;
            vel.x=new ParticleSystem.MinMaxCurve(-.34f,.42f);vel.y=new ParticleSystem.MinMaxCurve(snow?-2.3f:embers?.4f:-.1f,snow?-1.2f:embers?1.7f:.28f);vel.z=new ParticleSystem.MinMaxCurve(-.28f,.32f);
            var noise=p.noise;noise.enabled=true;noise.strength=forest?.30f:.18f;noise.frequency=.35f;
            var em=p.emission;em.rateOverTime=forest?19:snow?45:embers?26:17;
            var col=p.colorOverLifetime;col.enabled=true;var g=new Gradient();
            g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.23f),new GradientAlphaKey(.8f,.67f),new GradientAlphaKey(0,1)});col.color=new ParticleSystem.MinMaxGradient(g);
            var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=art.Material("FxParticle");r.shadowCastingMode=ShadowCastingMode.Off;
            p.Play();p.Simulate(5f,true,false,true);p.Play();
        }
        public void Tint(Color value,float amount){
            amount=Mathf.Clamp01(amount);
            RenderSettings.fogColor=Color.Lerp(fog,value,amount*.58f);
            RenderSettings.ambientLight=Color.Lerp(ambient,value,amount*.38f);
            RenderSettings.fogDensity=density*(1+amount*(runningWeather=="frost_age"?1.65f:runningWeather=="astral_shift"?.95f:.60f));
            if(sun){sun.color=Color.Lerp(sunColor,value,amount*.7f);sun.intensity=sunIntensity*(1-amount*.31f);}
            if(ritualSky)ritualSky.SetFloat("_Strength",amount);else if(sky){string prop=sky.HasProperty("_Tint")?"_Tint":"_SkyTint";sky.SetColor(prop,Color.Lerp(skyTint,value,amount*.57f));}
        }
        public void BeginWeather(string id,Color color,ArenaRuntime arena=null){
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
                ritualSky.SetFloat("_Strength",1);
                RenderSettings.skybox=ritualSky;
            }
            ritualWeather=new BrawlArcano.VFX.RitualWeatherVisual(art,weatherRoot.transform,arena,id,color);
        }
        void EndWeather(){
            ritualWeather?.Dispose();ritualWeather=null;
            if(weatherRoot){weatherRoot.SetActive(false);Destroy(weatherRoot);weatherRoot=null;}
            if(ritualSky){if(RenderSettings.skybox==ritualSky)RenderSettings.skybox=sky;Destroy(ritualSky);ritualSky=null;}
            if(ambientRoot)ambientRoot.SetActive(true);runningWeather="";
        }
        public void Restore(){
            EndWeather();if(sky)RenderSettings.skybox=sky;
            RenderSettings.fogColor=fog;RenderSettings.fogDensity=density;RenderSettings.ambientLight=ambient;
            if(sun){sun.color=sunColor;sun.intensity=sunIntensity;}
            if(sky)sky.SetColor(sky.HasProperty("_Tint")?"_Tint":"_SkyTint",skyTint);
        }
        void OnDestroy(){EndWeather();if(ambientRoot)Destroy(ambientRoot);if(sky)Destroy(sky);}
    }
}
