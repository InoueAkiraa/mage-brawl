using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.World {
    public sealed class MapAtmosphere : MonoBehaviour {
        public Light sun,fill;
        Material sky;Material eclipseMaterial;GameObject weatherRoot;ArtCatalog art;float arenaRadius;
        Color fog,ambient,sunColor,skyTint;
        float sunIntensity,density;
        public void Apply(ArenaSpec arena,ArtCatalog art){
            if(sky)Destroy(sky);this.art=art;arenaRadius=arena.radius;
            var theme=arena.theme??new ThemeSpec();
            bool island=arena.id=="island";
            fog=ArenaFactory.Parse(theme.fog,new Color(.44f,.36f,.57f));ambient=ArenaFactory.Parse(theme.skyHorizon,new Color(.53f,.48f,.61f));
            sunColor=ArenaFactory.Parse(theme.sun,new Color(1,.79f,.52f));sunIntensity=theme.sunEnergy>0?theme.sunEnergy:2.15f;
            density=theme.fogDensity>0?theme.fogDensity:(island?.008f:.0055f);
            if(island&&art.skyPanorama){
                sky=new Material(Shader.Find("Skybox/Panoramic"));sky.SetTexture("_MainTex",art.skyPanorama);sky.SetFloat("_Exposure",.66f);sky.SetFloat("_Rotation",18);
                skyTint=new Color(.98f,.91f,1f);sky.SetColor("_Tint",skyTint);
            }else{
                sky=new Material(Shader.Find("Skybox/Procedural"));skyTint=ArenaFactory.Parse(theme.skyTop,new Color(.3f,.4f,.5f));
                sky.SetColor("_SkyTint",skyTint);sky.SetColor("_GroundColor",ArenaFactory.Parse(theme.groundHorizon,fog));sky.SetFloat("_AtmosphereThickness",1.1f);
            }
            RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            Restore();
            if(sun)sun.transform.rotation=Quaternion.Euler(island?31:42,-29,0);
            if(!fill){
                var go=new GameObject("Atmospheric bounce");go.transform.SetParent(transform,false);
                fill=go.AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;
            }
            fill.transform.rotation=Quaternion.Euler(56,146,0);
            fill.color=island?new Color(.72f,.79f,1f):Color.Lerp(fog,Color.white,.6f);fill.intensity=island?.64f:.43f;
        }
        public void Tint(Color value,float amount){
            amount=Mathf.Clamp01(amount);
            RenderSettings.fogColor=Color.Lerp(fog,value,amount*.58f);
            RenderSettings.ambientLight=Color.Lerp(ambient,value,amount*.38f);
            RenderSettings.fogDensity=density*(1+amount*.55f);
            if(sun){sun.color=Color.Lerp(sunColor,value,amount*.7f);sun.intensity=sunIntensity*(1-amount*.31f);}
            if(sky){string prop=sky.HasProperty("_Tint")?"_Tint":"_SkyTint";sky.SetColor(prop,Color.Lerp(skyTint,value,amount*.57f));}
        }
        public void BeginWeather(string id,Color color){
            EndWeather();weatherRoot=new GameObject("Ritual weather • "+id);
            var weather=new GameObject(id=="frost_age"?"Snow":"Astral dust");weather.transform.SetParent(weatherRoot.transform,false);
            weather.transform.position=Vector3.up*(id=="astral_shift"?.3f:14);
            var p=weather.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=new ParticleSystem.MinMaxCurve(2.2f,4.8f);main.startSize=new ParticleSystem.MinMaxCurve(.05f,.17f);
            main.startColor=new Color(color.r,color.g,color.b,.48f);main.startSpeed=0;main.maxParticles=300;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(arenaRadius*1.8f,.4f,arenaRadius*1.8f);
            var velocity=p.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=new ParticleSystem.MinMaxCurve(-1.2f,1.2f);velocity.y=new ParticleSystem.MinMaxCurve(id=="astral_shift"?1.7f:-4.0f,id=="astral_shift"?4.0f:-2.4f);
            velocity.z=new ParticleSystem.MinMaxCurve(-1.1f,1.1f);
            var em=p.emission;em.rateOverTime=id=="frost_age"?65:37;
            var r=weather.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=art.Material("FxParticle");r.shadowCastingMode=ShadowCastingMode.Off;
            p.Play();
            if(id=="astral_shift"){
                var eclipse=GameObject.CreatePrimitive(PrimitiveType.Sphere);eclipse.name="Astral eclipse";eclipse.transform.SetParent(weatherRoot.transform,false);
                eclipse.transform.position=new Vector3(-54,65,-100);eclipse.transform.localScale=Vector3.one*28;
                var c=eclipse.GetComponent<Collider>();c.enabled=false;Destroy(c);
                eclipseMaterial=new Material(art.Material("FxSolid"));eclipseMaterial.SetColor("_BaseColor",new Color(.11f,.025f,.16f));
                eclipse.GetComponent<Renderer>().sharedMaterial=eclipseMaterial;eclipse.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        void EndWeather(){
            if(weatherRoot){Destroy(weatherRoot);weatherRoot=null;}
            if(eclipseMaterial){Destroy(eclipseMaterial);eclipseMaterial=null;}
        }
        public void Restore(){
            EndWeather();
            RenderSettings.fogColor=fog;RenderSettings.fogDensity=density;RenderSettings.ambientLight=ambient;
            if(sun){sun.color=sunColor;sun.intensity=sunIntensity;}
            if(sky)sky.SetColor(sky.HasProperty("_Tint")?"_Tint":"_SkyTint",skyTint);
        }
        void OnDestroy(){EndWeather();if(sky)Destroy(sky);}
    }
}
