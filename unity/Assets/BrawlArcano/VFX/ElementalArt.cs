using System;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using UnityEngine;
using UnityEngine.Rendering;
using Random=UnityEngine.Random;

namespace BrawlArcano.VFX {
    /// <summary>Shared, art-directed native mesh and shader library. The caller
    /// supplies confirmed spell data and position; this class never changes gameplay.</summary>
    public sealed class ElementalArt:IDisposable {
        readonly ArtCatalog art;
        readonly Transform parent;
        readonly Material volume,field,rings;
        public FxMeshLibrary Meshes{get;}
        public ElementalArt(ArtCatalog art,Transform parent){
            this.art=art;this.parent=parent;Meshes=new FxMeshLibrary();
            volume=art.Material("FxVolume");field=art.Material("FxField");rings=art.Material("FxUnlit");
            if(!volume||!field||!rings)throw new InvalidOperationException("Regenerate Unity Foundation: missing spell VFX materials");
        }
        public static int Style(string e)=>Mathf.Max(1,Array.IndexOf(GameData.Elements,e)+1);
        // The local actor is not required to look through the interior of a
        // large meteor or wave at its authoritative spawn. The physical
        // radius, position and contacts are completely unchanged.
        public static float ProjectilePresentationScale(float radius,float travelled){
            float distance=2.05f+Mathf.Clamp(radius,.2f,2.2f)*1.35f;
            return Mathf.Lerp(.11f,1,Mathf.SmoothStep(0,1,Mathf.Clamp01(travelled/distance)));
        }

        static Color Pigment(Color c){c.a=1;return c;}
        GameObject Child(Transform root,string name,Vector3 pos,Vector3 scale,Quaternion rotation){
            var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.transform.localRotation=rotation;return g;
        }
        public GameObject Surface(Transform root,string name,Mesh mesh,Vector3 pos,Vector3 scale,Quaternion rotation,int style,Color color,float mode=0,float opacity=1){
            return MeshObject(root,name,mesh,pos,scale,rotation,volume,style,color,mode,opacity);
        }
        public GameObject Field(Transform root,string name,Vector3 localPos,float radius,int style,Color color,float mode=0,float opacity=1){
            return MeshObject(root,name,Meshes.Disk,localPos,new Vector3(radius,1,radius),Quaternion.identity,field,style,color,mode,opacity);
        }
        GameObject MeshObject(Transform root,string name,Mesh mesh,Vector3 pos,Vector3 scale,Quaternion rotation,Material mat,int style,Color color,float mode,float opacity){
            var g=Child(root,name,pos,scale,rotation);g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            if(style>0){var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",Pigment(color));block.SetFloat("_Style",style);block.SetFloat("_Mode",mode);block.SetFloat("_Phase",0);block.SetFloat("_Opacity",opacity);r.SetPropertyBlock(block);}
            return g;
        }
        public GameObject Solid(Transform root,string name,Mesh mesh,Vector3 pos,Vector3 scale,Quaternion rotation,string material){
            return MeshObject(root,name,mesh,pos,scale,rotation,art.Material(material),0,Color.white,0,1);
        }
        public LightningArc Bolt(Transform root,Vector3 a,Vector3 b,Color color,float width,int branches=3,float duration=0,int segments=12){
            var g=Child(root,"Living lightning",Vector3.zero,Vector3.one,Quaternion.identity);
            var light=g.AddComponent<LightningArc>();light.Configure(rings,a,b,color,width,branches,segments,duration);return light;
        }
        void Spin(GameObject g,Vector3 speed){g.AddComponent<FxSpin>().degrees=speed;}
        void Grow(GameObject g,float life,float grow=.20f,float delay=0,bool ground=false){
            var m=g.AddComponent<FxPartMotion>();m.life=life;m.grow=grow;m.delay=delay;m.growFromBase=ground;
        }
        void Throw(GameObject g,float life,Vector3 velocity,float gravity,Vector3 rotation){
            var m=g.AddComponent<FxPartMotion>();m.life=life;m.grow=.07f;m.velocity=velocity;m.gravity=gravity;m.rotationRate=rotation;
        }
        public GameObject CreateProjectile(SpellAsset spell,Material particles){
            string id=spell.spec.id,e=spell.spec.element;int style=Style(e);var color=spell.Color;
            var g=Child(parent,"Spell • "+id,Vector3.zero,Vector3.one,Quaternion.identity);
            float r=Mathf.Clamp(spell.spec.radius,.20f,1.82f);
            if(id=="fire_meteor")r*=1.12f;
            Quaternion forward=Quaternion.Euler(90,0,0);
            switch(e){
                case "fire":{
                    if(id=="fire_meteor"){
                        var chunk=Solid(g.transform,"Meteor mineral nucleus",Meshes.Rock,Vector3.zero,Vector3.one*r*1.35f,Quaternion.Euler(12,25,0),"VolcanicRock");
                        Spin(chunk,new Vector3(115,85,32));
                    }
                    var plasma=Surface(g.transform,"Turbulent plasma envelope",Meshes.Sphere,Vector3.zero,new Vector3(r*.79f,r*.79f,r*(id=="fire_meteor"?1.13f:1.31f)),Quaternion.identity,style,color);
                    Spin(plasma,new Vector3(23,38,118));
                    Surface(g.transform,"Incandescent flame tip",Meshes.Sphere,Vector3.forward*r*.42f,new Vector3(r*.47f,r*.47f,r*.65f),Quaternion.identity,style,color,0,.90f);
                    for(int k=0;k<(id=="fire_meteor"?4:2);k++){
                        var side=Quaternion.Euler(0,0,k*90)*Vector3.up*r*.35f;
                        Surface(g.transform,"Trailing liquid flame",Meshes.Ray,side-Vector3.forward*r*.22f,new Vector3(r*1.45f,r*(id=="fire_meteor"?2.8f:1.7f),r*1.45f),Quaternion.Euler(-90,0,k*90),style,color,0,.75f);
                    }break;
                }
                case "water":{
                    if(id=="water_wave"){
                        var wave=Surface(g.transform,"Rolled wave crest",Meshes.Wave,Vector3.down*r*.40f,new Vector3(r*.92f,r*.91f,r*.83f),Quaternion.identity,style,color,1,.88f);
                        Surface(g.transform,"Foaming second crest",Meshes.Wave,Vector3.down*r*.42f-Vector3.forward*r*.32f,new Vector3(r*.94f,r*.57f,r*.79f),Quaternion.identity,style,color,1,.56f);
                    }else{
                        var water=Surface(g.transform,id=="water_tide"?"Pressurised tide vessel":"Liquid water jet",Meshes.Sphere,Vector3.zero,new Vector3(r*.68f,r*.68f,r*(id=="water_tide"?.83f:1.72f)),Quaternion.identity,style,color);
                        if(id=="water_tide"){var orbit=Surface(g.transform,"Tide seal",Meshes.Torus,Vector3.zero,Vector3.one*r*.84f,Quaternion.Euler(60,0,32),style,color,1,.85f);Spin(orbit,new Vector3(0,120,70));}
                    }break;
                }
                case "thunder":{
                    Surface(g.transform,"Electric leading corona",Meshes.Sphere,Vector3.forward*r*.44f,new Vector3(r*.86f,r*.86f,r*1.25f),Quaternion.identity,style,color,0,.77f);
                    Bolt(g.transform,Vector3.forward*r*1.9f,-Vector3.forward*r*2.35f,color,Mathf.Max(.035f,r*.19f),id=="thunder_chain"?2:4,0,12);break;
                }
                case "rock":{
                    var chunk=Solid(g.transform,"Flying stone",Meshes.Rock,Vector3.zero,Vector3.one*r*(id=="rock_shards"?1.25f:1.6f),Quaternion.Euler(16,20,42),"CitadelAshlar");
                    Spin(chunk,new Vector3(215,145,85));
                    Surface(g.transform,"Mineral grit mantle",Meshes.Sphere,Vector3.zero,Vector3.one*r*.96f,Quaternion.identity,style,color,0,.43f);break;
                }
                case "ice":{
                    Solid(g.transform,"Faceted glacial lance",Meshes.Shard,Vector3.back*r*.83f,new Vector3(r*1.9f,r*3.7f,r*1.9f),forward,"GlacialIce");
                    for(int k=0;k<3;k++){
                        var p=Quaternion.Euler(0,0,k*120)*Vector3.up*r*.24f;
                        Solid(g.transform,"Small ice prismatic splinter",Meshes.Shard,p-Vector3.forward*r*.78f,new Vector3(r*.76f,r*1.93f,r*.76f),forward*Quaternion.Euler(0,k*40,12),"GlacierTrim");
                    }
                    Surface(g.transform,"Frost mantle",Meshes.Sphere,Vector3.zero,new Vector3(r*.73f,r*.73f,r*1.65f),Quaternion.identity,style,color,0,.50f);break;
                }
                case "gravity":{
                    Surface(g.transform,"Dark event horizon",Meshes.Sphere,Vector3.zero,Vector3.one*r*.73f,Quaternion.identity,style,color);
                    for(int k=0;k<3;k++){
                        var band=Surface(g.transform,"Three-dimensional accretion ring",Meshes.Torus,Vector3.zero,new Vector3(r*(1.08f+k*.17f),r*.43f,r*(1.08f+k*.17f)),Quaternion.Euler(18+k*53,k*48,30),style,color,1,.92f);
                        Spin(band,new Vector3(22,110+25*k,25));
                    }
                    if(id=="gravity_mass")for(int i=0;i<4;i++){
                        var d=Quaternion.Euler(0,i*90,0)*Vector3.forward*r*1.03f;Solid(g.transform,"Captured dark stone",Meshes.Rock,d,Vector3.one*r*.31f,Quaternion.Euler(i*28,27,10),"CitadelAshlar");
                    }break;
                }
                case "wind":{
                    bool gust=id=="wind_gust";
                    for(int k=0;k<(gust?2:3);k++){
                        var ribbon=Surface(g.transform,"Pressure ribbon",Meshes.Spiral,Vector3.down*r*.8f,new Vector3(r*.94f,r*(gust?.58f:1.22f),r*.94f),Quaternion.Euler(gust?90:0,k*120,0),style,color,2,.86f);
                        Spin(ribbon,new Vector3(0,185+25*k,0));
                    }
                    if(gust)Surface(g.transform,"Swept compressed wave",Meshes.Wave,Vector3.down*r*.4f,Vector3.one*r*.88f,Quaternion.identity,style,color,2,.58f);
                    break;
                }
                default:{
                    Surface(g.transform,"Golden spear",Meshes.Shard,Vector3.back*r*.55f,new Vector3(r*1.8f,r*4.1f,r*1.8f),forward,style,color,0,.98f);
                    var halo=Surface(g.transform,"Golden lance collar",Meshes.Torus,Vector3.forward*r*.62f,Vector3.one*r*.68f,forward,style,color,1,.95f);
                    Spin(halo,new Vector3(0,0,120));break;
                }
            }
            var trail=g.AddComponent<TrailRenderer>();trail.sharedMaterial=rings;trail.startColor=new Color(color.r*1.65f,color.g*1.65f,color.b*1.65f,.72f);trail.endColor=new Color(color.r,color.g,color.b,0);
            trail.startWidth=r*(e=="water"?.78f:e=="wind"?.62f:.63f);trail.endWidth=0;trail.time=e=="thunder"?.13f:e=="fire"?.40f:.28f;trail.minVertexDistance=.085f;trail.shadowCastingMode=ShadowCastingMode.Off;
            WispEmitter(g.transform,particles,spell,r);
            return g;
        }
        void WispEmitter(Transform root,Material material,SpellAsset spell,float radius){
            var g=Child(root,"Local projectile embers and wisps",-Vector3.forward*radius*.36f,Vector3.one,Quaternion.identity);
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=42;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.19f,.42f);main.startSpeed=new ParticleSystem.MinMaxCurve(.10f,.48f);
            main.startSize=new ParticleSystem.MinMaxCurve(radius*.13f,Mathf.Max(.15f,radius*.49f));main.startColor=spell.Color;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius*.34f;
            var em=p.emission;em.rateOverTime=spell.spec.id=="fire_meteor"?65:spell.spec.multi!=null?20:37;
            var color=p.colorOverLifetime;color.enabled=true;var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.84f,0),new GradientAlphaKey(.6f,.25f),new GradientAlphaKey(0,1)});color.color=new ParticleSystem.MinMaxGradient(gradient);
            var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            p.Play();
        }
        public GameObject BuildImpact(SpellAsset spell,Vector3 point,float radius,Vector3? floor,bool flash){
            string id=spell.spec.id,e=spell.spec.element;int style=Style(e);var color=spell.Color;
            float r=Mathf.Clamp(Mathf.Max(radius,Mathf.Max(.76f,spell.spec.radius*1.07f)),.76f,9f);
            var g=Child(parent,"Impact sigil • "+id,point,Vector3.one,Quaternion.identity);
            var envelope=g.AddComponent<FxEnvelope>();float life=e=="thunder"?.86f:e=="fire"?1.02f:e=="gravity"?1.28f:1.12f;
            if(id=="light_barrier")life=.85f;
            envelope.life=life;envelope.startScale=.69f;envelope.endScale=1.025f;
            // A field is painted only on a real surface near the actual impact.
            var ground=floor.HasValue?floor.Value-point:Vector3.zero;
            if(floor.HasValue)Field(g.transform,"Textured elemental impact field",ground+Vector3.up*.065f,r,style,color,0,.92f);
            float small=spell.spec.multi!=null?.72f:1;
            if(flash&&e!="wind"){
                var light=g.AddComponent<Light>();light.type=LightType.Point;light.shadows=LightShadows.None;light.color=e=="fire"?new Color(1,.46f,.12f):color;
                light.range=Mathf.Clamp(r*2.55f,3.2f,11);light.intensity=Mathf.Clamp(4.6f+r*.78f,5.0f,9.0f)*small;
                envelope.flash=light;envelope.flashIntensity=light.intensity;
            }
            switch(e){
                case "fire":{
                    int count=id=="fire_meteor"?5:spell.spec.multi!=null?2:3;
                    for(int k=0;k<count;k++){
                        float a=k*2.39996f;float extent=r*(k==0?0:.24f);
                        var pos=new Vector3(Mathf.Cos(a)*extent,r*(.25f+.10f*(k%3)),Mathf.Sin(a)*extent);
                        float size=r*(k==0?.36f:.19f+Random.value*.15f);
                        var fire=Surface(g.transform,"Rolling fire billow",Meshes.Sphere,pos,new Vector3(size,size*(1.38f+k%3*.18f),size),Quaternion.Euler(k*31,0,0),style,color,0,.77f);
                        Throw(fire,life,new Vector3(Mathf.Cos(a)*r*.30f,r*.65f,Mathf.Sin(a)*r*.30f),.10f,new Vector3(35,55,28));
                    }
                    int tongues=id=="fire_meteor"?11:spell.spec.multi!=null?4:8;
                    for(int k=0;k<tongues;k++){
                        float a=k*2.39996f;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        float h=r*(.48f+.42f*Random.value),w=r*(.42f+.35f*Random.value);
                        var tongue=Surface(g.transform,"Turbulent upward tongues of flame",Meshes.Ray,ground+dir*r*(.15f+.27f*Random.value)+Vector3.up*.10f,new Vector3(w,h,w),Quaternion.FromToRotation(Vector3.up,(Vector3.up+dir*.52f).normalized),style,color,2,.93f);
                        Throw(tongue,life,dir*r*.34f+Vector3.up*r*.65f,0,new Vector3(15,75,20));
                    }
                    var front=Surface(g.transform,"Heat blast front",Meshes.WaveRing,ground+Vector3.up*.08f,new Vector3(r,r*.56f,r),Quaternion.identity,style,color,0,.64f);
                    Grow(front,life,.22f);
                    if(id=="fire_meteor")EjectMinerals(g.transform,8,r,life,"VolcanicRock");
                    break;
                }
                case "water":{
                    var wave=Surface(g.transform,"Breaking circular sheet of water",Meshes.WaveRing,ground+Vector3.up*.08f,new Vector3(r,r*1.12f,r),Quaternion.identity,style,color,1,.87f);
                    Grow(wave,life,.22f);
                    if(id=="water_wave"){
                        var breaker=Surface(g.transform,"Tall folded hydraulic breaker",Meshes.Wave,ground+Vector3.up*.08f,new Vector3(r*1.1f,r*.84f,r*.94f),Quaternion.Euler(0,35,0),style,color,1,.92f);
                        Grow(breaker,life,.14f);
                    }
                    int count=id=="water_wave"?6:4;
                    for(int k=0;k<count;k++){
                        float a=k*Mathf.PI*2/count;var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        var splash=Surface(g.transform,"Raised splash crest",Meshes.Wave,ground+direction*r*.32f,new Vector3(r*.46f,r*.53f,r*.52f),Quaternion.LookRotation(direction),style,color,1,.87f);
                        Throw(splash,life,direction*r*.46f+Vector3.up*r*.31f,r*.75f,new Vector3(12,0,0));
                    }break;
                }
                case "thunder":{
                    int branches=id=="thunder_chain"?2:4;
                    float h=id=="thunder_storm"?Mathf.Max(7,r*2.8f):Mathf.Clamp(r*2.5f,2.9f,8);
                    Bolt(g.transform,new Vector3(r*.22f,h,-r*.12f),Vector3.up*.06f,color,Mathf.Clamp(r*.061f,.055f,.18f),branches,.56f,16);
                    for(int k=0;k<4;k++){
                        float a=k*Mathf.PI*.5f+.34f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        Bolt(g.transform,Vector3.up*.20f,ground+d*r*.88f+Vector3.up*.13f,color,Mathf.Clamp(r*.034f,.027f,.11f),1,.43f,8);
                    }
                    var pulse=Surface(g.transform,"Electric shock plasma",Meshes.Sphere,Vector3.up*r*.17f,Vector3.one*r*.46f,Quaternion.identity,style,color,0,.75f);
                    Grow(pulse,life,.10f);
                    break;
                }
                case "rock":{
                    int count=id=="rock_quake"?15:id=="rock_shards"?4:9;
                    for(int k=0;k<count;k++){
                        float a=k*2.39996f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));float distance=r*(.19f+.61f*(k%4)/3f);
                        float h=r*(id=="rock_quake"?.25f+Random.value*.24f:.32f+Random.value*.20f);
                        var rock=Solid(g.transform,"Erupting jagged rock",Meshes.Rock,ground+d*distance+Vector3.up*h*.11f,new Vector3(h*.76f,h,h*.76f),Quaternion.Euler(Random.Range(-37,37),a*Mathf.Rad2Deg,Random.Range(-25,25)),"CitadelAshlar");
                        Throw(rock,life,d*r*.47f+Vector3.up*r*.72f,r*1.10f,Random.onUnitSphere*170);
                    }
                    var dust=Surface(g.transform,"Expanding stone dust",Meshes.WaveRing,ground+Vector3.up*.09f,new Vector3(r,r*.74f,r),Quaternion.identity,style,color,0,.58f);Grow(dust,life,.24f);
                    break;
                }
                case "ice":{
                    int count=id=="ice_nova"?17:id=="ice_freeze"?8:9;
                    for(int k=0;k<count;k++){
                        float a=k*Mathf.PI*2/count+.11f*(k%2);var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        float rr=r*(k%3==0?.42f:.62f+.12f*(k%2)),h=r*(.32f+.28f*Random.value);
                        h=Mathf.Clamp(h,.42f,2.8f);
                        var crystal=Solid(g.transform,"Growing glacial crystal",Meshes.Shard,ground+dir*rr+Vector3.up*.025f,new Vector3(h*.65f,h,h*.65f),Quaternion.FromToRotation(Vector3.up,(Vector3.up+dir*.48f).normalized),"GlacialIce");
                        Grow(crystal,life,.15f+(k%3)*.025f,k%4*.018f,true);
                        var splinter=Solid(g.transform,"Glacial flying splinter",Meshes.Shard,ground+dir*r*.22f+Vector3.up*.1f,new Vector3(h*.25f,h*.47f,h*.25f),Quaternion.FromToRotation(Vector3.up,Vector3.up+dir),"GlacierTrim");
                        Throw(splinter,life,dir*r*.73f+Vector3.up*r*.52f,r*1.10f,new Vector3(95,160,110));
                    }
                    var shock=Surface(g.transform,"Cold expanding dome",Meshes.Dome,ground+Vector3.up*.08f,new Vector3(r,r*.54f,r),Quaternion.identity,style,color,0,.40f);Grow(shock,life,.26f);
                    break;
                }
                case "gravity":{
                    if(id=="gravity_repulse"){
                        var dome=Surface(g.transform,"Outward gravitational pressure shell",Meshes.Dome,ground+Vector3.up*.08f,new Vector3(r,r*.58f,r),Quaternion.identity,style,color,1,.64f);
                        Grow(dome,life,.21f);
                    }else{
                        var core=Surface(g.transform,"Collapsed dark mass",Meshes.Sphere,Vector3.up*r*.27f,Vector3.one*r*.34f,Quaternion.identity,style,color);
                        Grow(core,life,.12f);
                    }
                    for(int k=0;k<3;k++){
                        var orbit=Surface(g.transform,"Twisted astral accretion band",Meshes.Torus,ground+Vector3.up*r*.24f,new Vector3(r*(.48f+k*.19f),r*.44f,r*(.48f+k*.19f)),Quaternion.Euler(24+k*35,k*45,22),style,color,1,.94f);
                        Spin(orbit,new Vector3(35,150+35*k,38));
                    }
                    if(id!="gravity_repulse")EjectMinerals(g.transform,6,r*.7f,life,"CitadelAshlar");
                    break;
                }
                case "wind":{
                    for(int k=0;k<3;k++){
                        float h=id=="wind_leap"?r*1.27f:r*.80f;
                        var strand=Surface(g.transform,"Rising wind pressure ribbons",Meshes.Spiral,ground+Vector3.up*.06f,new Vector3(r*.76f,h,r*.76f),Quaternion.Euler(0,k*120,0),style,color,2,.87f);
                        Spin(strand,new Vector3(0,195+k*45,0));Grow(strand,life,.18f);
                    }
                    var gust=Surface(g.transform,"Moving pressure front",Meshes.WaveRing,ground+Vector3.up*.08f,new Vector3(r,r*.72f,r),Quaternion.identity,style,color,2,.70f);Grow(gust,life,.20f);
                    break;
                }
                default:{
                    if(id=="light_barrier"){
                        var dome=Surface(g.transform,"Runic protective hemisphere",Meshes.Dome,ground+Vector3.up*.03f,new Vector3(r,r*.73f,r),Quaternion.identity,style,color,1,.79f);
                        Grow(dome,life,.16f);
                    }else if(id=="light"){
                        for(int k=0;k<6;k++){
                            float a=k*Mathf.PI/3f;var p=ground+new Vector3(Mathf.Cos(a)*r*.63f,.06f,Mathf.Sin(a)*r*.63f);
                            var ray=Surface(g.transform,"Healing gold pillar",Meshes.Ray,p,new Vector3(r*.35f,r*.67f,r*.35f),Quaternion.identity,style,color,0,.84f);Grow(ray,life,.18f,k*.018f);
                        }
                    }else{
                        for(int k=0;k<8;k++){
                            float a=k*Mathf.PI*.25f;var d=(new Vector3(Mathf.Cos(a),.36f+(k%2)*.45f,Mathf.Sin(a))).normalized;
                            var ray=Surface(g.transform,"Solar starburst ray",Meshes.Ray,Vector3.zero,new Vector3(r*.56f,r*(k%2==0?1.22f:.81f),r*.56f),Quaternion.FromToRotation(Vector3.up,d),style,color,0,.93f);Grow(ray,life,.10f);
                        }
                    }
                    break;
                }
            }
            return g;
        }
        void EjectMinerals(Transform root,int count,float r,float life,string material){
            for(int k=0;k<count;k++){
                float a=k*2.39996f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));float size=r*(.10f+Random.value*.13f);
                var rock=Solid(root,"Thrown mineral fragments",Meshes.Rock,d*r*.20f+Vector3.up*r*.25f,Vector3.one*size,Quaternion.Euler(k*19,k*57,k*21),material);
                Throw(rock,life,d*r*.68f+Vector3.up*r*.67f,r*1.08f,Random.onUnitSphere*220);
            }
        }
        public GameObject BuildZone(Transform root,SpellAsset spell,float radius){
            var g=Child(root,"Elemental zone • "+spell.spec.element,Vector3.zero,Vector3.one,Quaternion.identity);
            int style=Style(spell.spec.element);Color color=spell.Color;
            Field(g.transform,"Persistent textured field",Vector3.up*.055f,radius,style,color,1,.79f);
            if(spell.spec.element=="gravity"){
                Surface(g.transform,"Sustained singularity",Meshes.Sphere,Vector3.up*.43f,Vector3.one*Mathf.Clamp(radius*.125f,.42f,.80f),Quaternion.identity,style,color);
                var accretion=Surface(g.transform,"Sustained accretion torus",Meshes.Torus,Vector3.up*.32f,new Vector3(radius*.72f,.32f,radius*.72f),Quaternion.Euler(11,0,0),style,color,1,.80f);
                Spin(accretion,new Vector3(0,100,0));
                for(int i=0;i<6;i++){
                    float a=i*Mathf.PI/3f;var holder=Child(g.transform,"Captured orbital fragment",Vector3.zero,Vector3.one,Quaternion.Euler(0,a*Mathf.Rad2Deg,0));
                    Solid(holder.transform,"Orbiting debris",Meshes.Rock,new Vector3(radius*(.44f+.10f*(i%2)),.65f+(i%3)*.28f,0),Vector3.one*.24f,Quaternion.Euler(20*i,27,9),"CitadelAshlar");
                    Spin(holder,new Vector3(0,100+25*(i%2),0));
                }
            }else if(spell.spec.element=="water"){
                var crest=Surface(g.transform,"Sustained tide rim",Meshes.WaveRing,Vector3.up*.035f,new Vector3(radius,radius*.46f,radius),Quaternion.identity,style,color,1,.54f);Spin(crest,new Vector3(0,32,0));
            }else if(spell.spec.element=="thunder"){
                Surface(g.transform,"Storm cloud crown",Meshes.Dome,Vector3.up*(radius*.74f),new Vector3(radius*.94f,radius*.23f,radius*.94f),Quaternion.identity,style,color,0,.30f);
            }else if(spell.spec.element=="light"&&spell.spec.id=="light_barrier"){
                Surface(g.transform,"Sustained ward",Meshes.Dome,Vector3.up*.025f,new Vector3(radius,radius*.70f,radius),Quaternion.identity,style,color,1,.70f);
            }
            return g;
        }
        public void Dispose()=>Meshes.Dispose();
    }
}
