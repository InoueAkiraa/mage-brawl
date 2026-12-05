using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Art-only light rig. All six profiles share the pigment finish,
    /// but keep their own key, skylight, ground bounce and aerial perspective.
    /// Coordinates, collisions, hazards and elemental colors are not authored here.</summary>
    public readonly struct BiomeLook {
        public readonly string Id;
        public readonly Color Key,Fill,Sky,Equator,Ground,Fog,Veil,Scattering,SkyTint;
        public readonly Vector3 KeyAngles,FillAngles;
        // An authored opening in the equirectangular panorama (bottom-left UV),
        // or a scene-space celestial landmark. A fill is NOT a second sun.
        public readonly Vector2 PanoramaEmitter;
        public readonly string LightOrigin;
        public Vector3 KeySource=>-(Quaternion.Euler(KeyAngles)*Vector3.forward);
        public static readonly Vector3 VolcanoCrater=new Vector3(-16,35.6f,-68);
        public static readonly Vector3 SanctuaryMoonPosition=new Vector3(-30,44,-95);
        static readonly Vector2 CitadelOpening=new Vector2(.096f,.588f),ForestOpening=new Vector2(.590f,.711f),
            SkyOpening=new Vector2(.602f,.750f),GlacierOpening=new Vector2(.598f,.715f),
            VolcanoOpening=new Vector2(.262f,.565f);
        public static Vector3 PanoramaDirection(Vector2 uv,float rotation){
            float longitude=(.5f+rotation/360f-uv.x)*Mathf.PI*2;
            float elevation=(uv.y-.5f)*Mathf.PI;
            return new Vector3(Mathf.Cos(longitude)*Mathf.Cos(elevation),Mathf.Sin(elevation),Mathf.Sin(longitude)*Mathf.Cos(elevation));
        }
        static float AlignedRotation(Vector2 uv,float yaw)=>Mathf.Repeat((uv.x-.5f)*360f+270f-yaw,360f);
        static Vector3 SkyKey(Vector2 uv,float yaw)=>A((uv.y-.5f)*180f,yaw);
        static Vector3 LandmarkKey(Vector3 position){
            var dir=position.normalized;
            return A(Mathf.Asin(dir.y)*Mathf.Rad2Deg,Mathf.Atan2(-dir.x,-dir.z)*Mathf.Rad2Deg);
        }
        public readonly float KeyEnergy,FillEnergy,FogDensity,PanoramaExposure,PanoramaRotation,Reflection,Contrast,Exposure,Saturation;
        // optical density, height attenuation, base altitude and opacity limit
        public readonly Vector4 Mist;
        BiomeLook(string id,Color key,float k,Vector3 ka,Color fill,float f,Vector3 fa,
                  Color sky,Color eq,Color ground,Color fog,float fogDensity,
                  Color veil,Color scattering,Vector4 mist,float panoramaExposure,float panoramaRotation,
                  Color skyTint,float reflection,float contrast,float exposure,float saturation,Vector2 emitter,string origin){
            Id=id;PanoramaEmitter=emitter;LightOrigin=origin;Key=key;KeyEnergy=k;KeyAngles=ka;Fill=fill;FillEnergy=f;FillAngles=fa;
            Sky=sky;Equator=eq;Ground=ground;Fog=fog;FogDensity=fogDensity;Veil=veil;Scattering=scattering;Mist=mist;
            PanoramaExposure=panoramaExposure;PanoramaRotation=panoramaRotation;SkyTint=skyTint;
            Reflection=reflection;Contrast=contrast;Exposure=exposure;Saturation=saturation;
        }
        static Color C(float r,float g,float b)=>new Color(r,g,b,1);
        static Vector3 A(float elevation,float azimuth)=>new Vector3(elevation,azimuth,0);
        public static BiomeLook For(string id){
            switch(id){
            case "forest":
                // Warm shafts across cool canopy shadow; soil stays olive/brown.
                return new BiomeLook(id,C(1,.91f,.65f),2.84f,SkyKey(ForestOpening,145),C(.58f,.81f,.94f),.58f,A(40,225),
                    C(.55f,.65f,.53f),C(.43f,.49f,.41f),C(.34f,.32f,.24f),C(.34f,.49f,.53f),.0075f,
                    C(.39f,.54f,.51f),C(.98f,.85f,.52f),new Vector4(.018f,.20f,.2f,.34f),.59f,AlignedRotation(ForestOpening,145),Color.white,.44f,7,.20f,2,ForestOpening,"panorama");
            case "sky":
                // Sun-washed limestone above blue shadow and a humid cloud sea.
                return new BiomeLook(id,C(1,.94f,.80f),2.65f,SkyKey(SkyOpening,218),C(.69f,.82f,1),.66f,A(35,135),
                    C(.68f,.78f,.88f),C(.55f,.64f,.77f),C(.47f,.55f,.67f),C(.66f,.77f,.93f),.0042f,
                    C(.73f,.84f,.97f),C(1,.95f,.78f),new Vector4(.021f,.17f,-4f,.40f),.66f,AlignedRotation(SkyOpening,218),Color.white,.66f,7,.07f,0,SkyOpening,"panorama");
            case "glacier":
                // Cold blue rock and snow, neutral bright sun with crisp recesses.
                return new BiomeLook(id,C(1,.96f,.90f),2.65f,SkyKey(GlacierOpening,-29),C(.63f,.81f,1),.55f,A(36,255),
                    C(.65f,.76f,.89f),C(.46f,.61f,.76f),C(.36f,.48f,.64f),C(.47f,.62f,.82f),.0046f,
                    C(.63f,.79f,.93f),C(.91f,.96f,1),new Vector4(.012f,.15f,-.1f,.25f),.72f,AlignedRotation(GlacierOpening,-29),Color.white,.74f,8,.10f,1,GlacierOpening,"panorama");
            case "volcano":
                // Ember bounce is local. Distant ash and dark basalt stay cool.
                return new BiomeLook(id,C(1,.83f,.67f),2.45f,LandmarkKey(VolcanoCrater),C(.68f,.75f,.99f),.92f,A(26,251),
                    C(.55f,.54f,.64f),C(.42f,.39f,.47f),C(.33f,.25f,.25f),C(.42f,.34f,.41f),.0068f,
                    C(.43f,.32f,.34f),C(.96f,.54f,.28f),new Vector4(.020f,.19f,.1f,.39f),.46f,AlignedRotation(VolcanoOpening,LandmarkKey(VolcanoCrater).y),C(.92f,.93f,1),.46f,8,.12f,1,VolcanoOpening,"volcanic-plume");
            case "traps":
                // Violet moonlight on the front ribs; amber is reserved for
                // ritual torches. Lift stone detail without turning night into day.
                return new BiomeLook(id,C(.80f,.83f,1),2.03f,LandmarkKey(SanctuaryMoonPosition),C(.67f,.76f,1),.84f,A(30,242),
                    C(.58f,.59f,.70f),C(.46f,.43f,.57f),C(.35f,.30f,.41f),C(.39f,.35f,.51f),.0073f,
                    C(.44f,.38f,.52f),C(.76f,.79f,1),new Vector4(.021f,.24f,.15f,.38f),.55f,105,C(.95f,.90f,1),.42f,6,.24f,.2f,Vector2.zero,"moon");
            default:
                // Ancient observatory: sunset key, blue-violet ambient fill.
                return new BiomeLook("island",C(1,.77f,.49f),2.65f,SkyKey(CitadelOpening,-29),C(.72f,.81f,1),.91f,A(30,219),
                    C(.58f,.58f,.70f),C(.46f,.43f,.54f),C(.34f,.30f,.39f),C(.55f,.43f,.58f),.0067f,
                    C(.58f,.45f,.58f),C(1,.76f,.52f),new Vector4(.013f,.18f,-.3f,.30f),.65f,AlignedRotation(CitadelOpening,-29),C(.98f,.91f,1),.61f,7,.12f,2,CitadelOpening,"panorama");
            }
        }
    }
}
