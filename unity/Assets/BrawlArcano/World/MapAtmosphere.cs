using BrawlArcano.Art;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.World {
    public sealed class MapAtmosphere : MonoBehaviour {
        public Light sun,fill;
        Material sky;Material eclipseMaterial;GameObject weatherRoot,ambientRoot;ArtCatalog art;float arenaRadius;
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
            Texture2D panorama=island?art.skyPanorama:forest?art.skyForest:day||glacier?art.skyDay:traps?art.skySanctuary:volcano?art.skyVolcano:null;
            if(forest){fog=new Color(.21f,.34f,.265f);ambient=new Color(.50f,.56f,.43f);sunColor=new Color(1f,.93f,.73f);sunIntensity=2.35f;density=.0125f;}
            if(day){fog=new Color(.57f,.69f,.86f);ambient=new Color(.63f,.72f,.84f);sunColor=new Color(1f,.98f,.91f);sunIntensity=2.3f;density=.0036f;}
            if(glacier){ambient=new Color(.48f,.65f,.80f);sunColor=new Color(.92f,.96f,1f);sunIntensity=2.05f;density=.007f;}
            if(volcano){fog=new Color(.39f,.25f,.26f);ambient=new Color(.59f,.43f,.40f);sunColor=new Color(1f,.80f,.60f);sunIntensity=2.15f;density=.0095f;}
            if(traps){fog=new Color(.30f,.23f,.43f);ambient=new Color(.48f,.41f,.56f);sunColor=new Color(.91f,.84f,1f);sunIntensity=1.85f;density=.009f;}
            if(panorama){
                sky=new Material(Shader.Find("Skybox/Panoramic"));sky.SetTexture("_MainTex",panorama);
                sky.SetFloat("_Exposure",island?.66f:forest?.69f:day?.60f:glacier?.74f:traps?.76f:.77f);
                sky.SetFloat("_Rotation",island?18:forest?132:day?35:glacier?51:traps?105:173);
                skyTint=island?new Color(.98f,.91f,1f):Color.white;sky.SetColor("_Tint",skyTint);
            }else{
                sky=new Material(Shader.Find("Skybox/Procedural"));skyTint=ArenaFactory.Parse(theme.skyTop,new Color(.3f,.4f,.5f));
                sky.SetColor("_SkyTint",skyTint);sky.SetColor("_GroundColor",ArenaFactory.Parse(theme.groundHorizon,fog));sky.SetFloat("_AtmosphereThickness",1.1f);
            }
            RenderSettings.skybox=sky;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;
            Restore();
            if(sun)sun.transform.rotation=Quaternion.Euler(island?31:forest?37:day?48:glacier?35:27,forest||volcano||traps?145:-29,0);
            if(!fill){
                var go=new GameObject("Atmospheric bounce");go.transform.SetParent(transform,false);
                fill=go.AddComponent<Light>();fill.type=LightType.Directional;fill.shadows=LightShadows.None;
            }
            fill.transform.rotation=Quaternion.Euler(56,forest||volcano||traps?-45:146,0);
            fill.color=island?new Color(.72f,.79f,1f):forest?new Color(.67f,.90f,.74f):volcano?new Color(.72f,.66f,.82f):traps?new Color(.89f,.71f,.60f):Color.Lerp(fog,Color.white,.6f);
            fill.intensity=island?.64f:forest?.75f:day?.78f:volcano?.90f:traps?.80f:.56f;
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
        void OnDestroy(){EndWeather();if(ambientRoot)Destroy(ambientRoot);if(sky)Destroy(sky);}
    }
}
