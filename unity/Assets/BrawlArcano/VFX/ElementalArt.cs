using System;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.World;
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
        public Material SmokeMaterial=>art.Material("VolcanicSmoke");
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
            if(style>0){
                var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",Pigment(color));block.SetFloat("_Style",style);block.SetFloat("_Mode",mode);block.SetFloat("_Phase",0);block.SetFloat("_Opacity",opacity);
                // Actual authored mesh bounds, including the off-centre long
                // wake. A unit-sphere approximation failed on tapered flames.
                if(mat==volume){block.SetVector("_FxBoundsCenter",mesh.bounds.center);block.SetVector("_FxBoundsExtent",mesh.bounds.extents);}
                r.SetPropertyBlock(block);
            }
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
                    bool meteor=id=="fire_meteor",fan=id=="fire_fan";
                    if(meteor){
                        var chunk=Solid(g.transform,"Meteor mineral nucleus",Meshes.Rock,Vector3.zero,Vector3.one*r*1.72f,Quaternion.Euler(12,25,0),"VolcanicRock");
                        Spin(chunk,new Vector3(115,85,32));
                    }
                    var plasma=Surface(g.transform,"Turbulent plasma leading shell",Meshes.Sphere,Vector3.forward*r*.15f,new Vector3(r*(meteor?.79f:.59f),r*(meteor?.79f:.59f),r*.83f),Quaternion.identity,style,color,0,meteor?.66f:.86f);
                    Spin(plasma,new Vector3(43,68,32));
                    int streams=meteor?3:fan?1:2;
                    for(int k=0;k<streams;k++){
                        float angle=k*360f/streams+22;
                        var side=Quaternion.Euler(0,0,angle)*Vector3.up*r*.18f;
                        var flame=Surface(g.transform,"Turbulent swept fire wake",Meshes.Flow,side,new Vector3(r*(meteor?1.25f:.85f),r*(meteor?1.18f:.85f),r*(meteor?1.4f:fan?.62f:.95f)),Quaternion.Euler(0,0,angle),style,color,3,.88f);
                        Spin(flame,new Vector3(0,0,25+k*14));
                    }
                    if(meteor)SmokeWake(g.transform,r);
                    break;
                }
                case "water":{
                    if(id=="water_wave"){
                        var wave=Surface(g.transform,"Rolled wave crest",Meshes.Wave,Vector3.down*r*.55f,new Vector3(r*.94f,r*.92f,r*.84f),Quaternion.identity,style,color,1,.85f);
                        Surface(g.transform,"Foaming second crest",Meshes.Wave,Vector3.down*r*.52f-Vector3.forward*r*.40f,new Vector3(r*.96f,r*.57f,r*.93f),Quaternion.identity,style,color,1,.54f);
                    }else if(id=="water_tide"){
                        var water=Surface(g.transform,"Pressurised tide vessel",Meshes.Sphere,Vector3.zero,new Vector3(r*.72f,r*.71f,r*.82f),Quaternion.identity,style,color,0,.76f);
                        Spin(water,new Vector3(55,66,110));
                        for(int k=0;k<2;k++){
                            var orbit=Surface(g.transform,"Orbital liquid belt",Meshes.Torus,Vector3.zero,Vector3.one*r*.93f,Quaternion.Euler(38+k*75,0,32+k*43),style,color,1,.75f);Spin(orbit,new Vector3(25,95,70));
                        }
                    }else{
                        Surface(g.transform,"Fast jet core",Meshes.Flow,Vector3.forward*r*.1f,new Vector3(r*.61f,r*.61f,r*1.19f),Quaternion.identity,style,color,3,.95f);
                        var stream=Surface(g.transform,"Threaded water jet",Meshes.Flow,Vector3.back*r*.52f,new Vector3(r*.76f,r*.76f,r*.91f),Quaternion.Euler(0,0,105),style,color,3,.72f);
                        Spin(stream,new Vector3(0,0,96));
                    }
                    break;
                }
                case "thunder":{
                    Surface(g.transform,"Electric leading corona",Meshes.Sphere,Vector3.forward*r*.44f,new Vector3(r*.86f,r*.86f,r*1.25f),Quaternion.identity,style,color,0,.77f);
                    Bolt(g.transform,Vector3.forward*r*1.9f,-Vector3.forward*r*2.35f,color,Mathf.Max(.035f,r*.19f),id=="thunder_chain"?2:4,0,12);break;
                }
                case "rock":{
                    var chunk=Solid(g.transform,"Flying stone",Meshes.Rock,Vector3.zero,Vector3.one*r*(id=="rock_shards"?1.02f:1.28f),Quaternion.Euler(16,20,42),"CitadelAshlar");
                    Spin(chunk,new Vector3(215,145,85));
                    Surface(g.transform,"Mineral grit mantle",Meshes.Sphere,Vector3.zero,Vector3.one*r*.96f,Quaternion.identity,style,color,0,.43f);break;
                }
                case "ice":{
                    Solid(g.transform,"Faceted glacial lance",Meshes.Shard,Vector3.back*r*.83f,new Vector3(r*1.9f,r*3.7f,r*1.9f),forward,"ConjuredIce");
                    for(int k=0;k<3;k++){
                        var p=Quaternion.Euler(0,0,k*120)*Vector3.up*r*.24f;
                        Solid(g.transform,"Small ice prismatic splinter",Meshes.Shard,p-Vector3.forward*r*.78f,new Vector3(r*.76f,r*1.93f,r*.76f),forward*Quaternion.Euler(0,k*40,12),"ConjuredIceFrost");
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
            var trail=g.AddComponent<TrailRenderer>();trail.sharedMaterial=art.Material("FxTrail");
            var trailBlock=new MaterialPropertyBlock();trailBlock.SetFloat("_Style",style);trail.SetPropertyBlock(trailBlock);trail.startColor=new Color(color.r*1.65f,color.g*1.65f,color.b*1.65f,.72f);trail.endColor=new Color(color.r,color.g,color.b,0);
            trail.startWidth=r*(e=="water"?.36f:e=="wind"?.56f:e=="fire"?.65f:e=="thunder"?.28f:.42f);trail.endWidth=0;trail.time=e=="thunder"?.17f:e=="fire"?.46f:e=="water"?.32f:.27f;trail.minVertexDistance=.085f;trail.shadowCastingMode=ShadowCastingMode.Off;
            WispEmitter(g.transform,particles,spell,r);
            return g;
        }
        void SmokeWake(Transform root,float radius){
            var g=Child(root,"Meteor ash wake",Vector3.back*radius*.68f,Vector3.one,Quaternion.identity);
            var ps=g.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=ps.main;m.loop=true;m.playOnAwake=false;m.simulationSpace=ParticleSystemSimulationSpace.World;m.maxParticles=38;
            m.startLifetime=new ParticleSystem.MinMaxCurve(.4f,.79f);m.startSize=new ParticleSystem.MinMaxCurve(radius*.43f,radius*.84f);
            m.startColor=new Color(.19f,.13f,.12f,.63f);m.startRotation=new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
            m.startSpeed=.35f;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius*.29f;
            var em=ps.emission;em.rateOverTime=32;
            var size=ps.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.55f),new Keyframe(1,1.4f)));
            var fade=ps.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.2f,0),new GradientAlphaKey(.63f,.2f),new GradientAlphaKey(0,1)});fade.color=grad;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=art.Material("VolcanicSmoke");renderer.shadowCastingMode=ShadowCastingMode.Off;
            ps.Play();
        }
        void WispEmitter(Transform root,Material material,SpellAsset spell,float radius){
            var g=Child(root,"Local projectile embers and wisps",-Vector3.forward*radius*.36f,Vector3.one,Quaternion.identity);
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=42;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.19f,.42f);main.startSpeed=new ParticleSystem.MinMaxCurve(.10f,.48f);
            main.startSize=spell.spec.element=="water"?new ParticleSystem.MinMaxCurve(radius*.07f,Mathf.Max(.07f,radius*.24f)):new ParticleSystem.MinMaxCurve(radius*.10f,Mathf.Max(.12f,radius*.35f));main.startColor=spell.Color;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=radius*.34f;
            var em=p.emission;em.rateOverTime=spell.spec.id=="fire_meteor"?65:spell.spec.multi!=null?20:37;
            var color=p.colorOverLifetime;color.enabled=true;var gradient=new Gradient();
            gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.84f,0),new GradientAlphaKey(.6f,.25f),new GradientAlphaKey(0,1)});color.color=new ParticleSystem.MinMaxGradient(gradient);
            var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            p.Play();
        }
        public GameObject BuildImpact(SpellAsset spell,Vector3 point,float radius,Vector3? floor,bool flash,ArenaRuntime arena=null,float now=0,Vector3? incoming=null){
            string id=spell.spec.id,e=spell.spec.element;int style=Style(e);var color=spell.Color;
            float r=Mathf.Clamp(Mathf.Max(radius,Mathf.Max(.76f,spell.spec.radius*1.07f)),.76f,9f);
            var g=Child(parent,"Impact sigil • "+id,point,Vector3.one,Quaternion.identity);
            var envelope=g.AddComponent<FxEnvelope>();float life=e=="thunder"?.86f:e=="fire"?1.02f:e=="gravity"?1.28f:1.12f;
            if(id=="light_barrier")life=.85f;
            envelope.life=life;envelope.startScale=id=="rock_quake"||e=="ice"?1:.69f;envelope.endScale=id=="rock_quake"||e=="ice"?1:1.025f;
            // A field is painted only on a real surface near the actual impact.
            var ground=floor.HasValue?floor.Value-point:Vector3.zero;
            Vector3 flat=incoming??Vector3.forward;flat.y=0;if(flat.sqrMagnitude<.001f)flat=Vector3.forward;flat.Normalize();
            bool GroundAt(Vector3 offset,out Vector3 local){
                local=ground+offset;
                if(!arena)return floor.HasValue;
                var world=point+local;
                if(!arena.TryFloor(world.x,world.z,now,out var y)||Mathf.Abs(y-world.y)>2.0f)return false;
                local.y=y-point.y;return true;
            }
            // Persistent marks are projected by SurfaceResidue onto actual geometry, not a floating disk.
            float small=spell.spec.multi!=null?.72f:1;
            if(flash&&e!="wind"){
                var light=g.AddComponent<Light>();light.type=LightType.Point;light.shadows=LightShadows.None;light.color=e=="fire"?new Color(1,.46f,.12f):color;
                light.range=Mathf.Clamp(r*2.55f,3.2f,11);light.intensity=Mathf.Clamp(4.6f+r*.78f,5.0f,9.0f)*small;
                envelope.flash=light;envelope.flashIntensity=light.intensity;
            }
            switch(e){
                case "fire":{
                    bool meteor=id=="fire_meteor",fan=spell.spec.multi!=null;
                    int count=meteor?5:fan?2:3;
                    for(int k=0;k<count;k++){
                        float a=k*2.39996f;float extent=r*(k==0?0:.28f);
                        var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        var pos=(k==0?Vector3.zero:floor.HasValue?ground*.54f:Vector3.zero)+dir*extent+Vector3.up*r*(.18f+.11f*(k%3));
                        float size=r*(k==0?.27f:.13f+Random.value*.10f);
                        var fire=Surface(g.transform,"Irregular rolling combustion billow",Meshes.Billow,pos,new Vector3(size*1.16f,size*(1.18f+k%3*.14f),size),Quaternion.Euler(k*31,k*53,0),style,color,4,.88f);
                        Throw(fire,life,dir*r*.42f+Vector3.up*r*.73f,.13f,new Vector3(35,55,28));
                    }
                    int tongues=meteor?10:fan?3:6;
                    for(int k=0;k<tongues;k++){
                        float a=k*2.39996f;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        float h=r*(.43f+.26f*Random.value),w=r*(.28f+.19f*Random.value);
                        var axis=(Vector3.up+dir*(.34f+.51f*Random.value)).normalized;
                        var pos=ground+dir*r*(.09f+.32f*Random.value)+Vector3.up*r*.13f;
                        // The fluid mesh has a 3.65-unit wake. Here h is a
                        // requested METRIC flame height, not a unit-mesh scale.
                        // Position the nose on the contact and let the plume
                        // flow away from it; do not stretch it through the eye.
                        float longitudinal=h/Mathf.Max(.001f,Meshes.Flow.bounds.size.z);
                        var tongue=Surface(g.transform,"Swept tongues of flame",Meshes.Flow,pos,new Vector3(w,w,longitudinal),Quaternion.FromToRotation(Vector3.back,axis),style,color,3,.82f);
                        Throw(tongue,life,dir*r*.40f+Vector3.up*r*.32f,.04f,new Vector3(6,25,7));
                    }
                    var front=Surface(g.transform,"Shattered heat wavefront",Meshes.WaveRing,ground+Vector3.up*.07f,new Vector3(r,r*.23f,r),Quaternion.identity,style,color,4,.50f);
                    Grow(front,life,.14f);
                    if(meteor)EjectMinerals(g.transform,10,r,life,"VolcanicRock");
                    break;
                }
                case "water":{
                    bool wave=id=="water_wave",tide=id=="water_tide";
                    var ripple=Surface(g.transform,"Low breaking circular sheet",Meshes.WaveRing,ground+Vector3.up*.055f,new Vector3(r,r*.38f,r),Quaternion.identity,style,color,1,.74f);
                    Grow(ripple,life,.19f);
                    int count=wave?4:tide?3:2;
                    for(int k=0;k<count;k++){
                        float a=k*Mathf.PI*2/count+.47f;var direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        float extent=r*(wave?.54f:.35f);
                        var splash=Surface(g.transform,"Thin outward splash crest",Meshes.Wave,(wave?ground:ground*.40f)+direction*extent+Vector3.up*.04f,
                            new Vector3(r*(wave?.71f:.38f),r*(wave?.85f:.53f),r*.38f),Quaternion.LookRotation(direction),style,color,1,.83f);
                        Throw(splash,life,direction*r*.73f+Vector3.up*r*.35f,r*.91f,new Vector3(-24,0,0));
                    }
                    if(wave){
                        // Secondary water ribbon: transparent sheets and wake, not a solid crystal-shaped blob.
                        var breaker=Surface(g.transform,"Forward hydraulic breaker",Meshes.Wave,ground+Vector3.up*.10f,
                            new Vector3(r*1.12f,r*.86f,r*.43f),Quaternion.LookRotation(flat),style,color,1,.78f);
                        Throw(breaker,life,flat*r*.45f+Vector3.up*r*.18f,r*.72f,new Vector3(-8,0,0));
                    }
                    break;
                }
                case "thunder":{
                    bool storm=id=="thunder_storm",chain=id=="thunder_chain";
                    int branches=chain?4:storm?5:3;
                    Vector3 origin=storm?new Vector3(r*.22f,Mathf.Max(7,r*2.8f),-r*.12f):-flat*Mathf.Max(1.55f,r*1.7f)+Vector3.up*(chain?.75f:1.25f);
                    Bolt(g.transform,origin,Vector3.up*.06f,color,Mathf.Clamp(r*.064f,.045f,.17f),branches,storm?.56f:.39f,storm?17:12);
                    for(int k=0;k<(chain?5:4);k++){
                        float a=k*Mathf.PI*.5f+.34f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        if(!GroundAt(d*r*.88f,out var local))local=Vector3.up*.09f+d*r*.73f;
                        Bolt(g.transform,Vector3.up*.20f,local+Vector3.up*.11f,color,Mathf.Clamp(r*.036f,.026f,.11f),1,.38f,8);
                    }
                    var pulse=Surface(g.transform,"Electric shock plasma",Meshes.Billow,Vector3.up*r*.10f,Vector3.one*r*.25f,Quaternion.identity,style,color,0,.59f);
                    Grow(pulse,life,.085f);
                    break;
                }
                case "rock":{
                    bool quake=id=="rock_quake";
                    int count=quake?14:id=="rock_shards"?4:8;
                    for(int k=0;k<count;k++){
                        float a=k*2.39996f;var d=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));float distance=r*(.18f+.66f*(k%5)/4f);
                        float h=r*(quake?.16f+Random.value*.16f:.18f+Random.value*.14f);
                        var pos=ground+d*distance;
                        if(quake&&!GroundAt(d*distance,out pos))continue;
                        var rot=Quaternion.Euler(Random.Range(-42,42),a*Mathf.Rad2Deg,Random.Range(-34,34));
                        if(quake){
                            var wedge=Solid(g.transform,"Fractured ground thrust",Meshes.Rock,pos+Vector3.up*h*.12f,new Vector3(h*.70f,h*1.32f,h*.47f),rot,"CitadelAshlar");
                            Grow(wedge,life,.13f+(k%4)*.045f,(k%5)*.042f,true);
                            var loose=Solid(g.transform,"Dislodged small mineral",Meshes.Rock,pos+Vector3.up*h*.38f,Vector3.one*h*.34f,rot,"CitadelAshlar");
                            Throw(loose,life,d*r*.31f+Vector3.up*r*.54f,r*1.22f,Random.onUnitSphere*165);
                        }else{
                            var rock=Solid(g.transform,"Ejected jagged rock",Meshes.Rock,pos+Vector3.up*h*.11f,new Vector3(h*.73f,h,h*.67f),rot,"CitadelAshlar");
                            Throw(rock,life,d*r*.64f+Vector3.up*r*.50f,r*1.12f,Random.onUnitSphere*170);
                        }
                    }
                    var dust=Surface(g.transform,"Expanding stone dust",Meshes.WaveRing,ground+Vector3.up*.07f,new Vector3(r,r*.43f,r),Quaternion.identity,style,color,0,.48f);Grow(dust,life,.26f);
                    break;
                }
                case "ice":{
                    bool wall=id=="ice_freeze";int count=id=="ice_nova"?17:wall?6:7;
                    for(int k=0;k<count;k++){
                        float a=k*Mathf.PI*2/count+.11f*(k%2);var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                        float rr=r*(k%3==0?.42f:.62f+.12f*(k%2)),h=r*(wall?.15f+.12f*Random.value:.26f+.28f*Random.value);
                        h=Mathf.Clamp(h,.28f,2.5f);
                        if(!GroundAt(dir*rr,out var basePoint))continue;
                        var crystal=Solid(g.transform,"Growing glacial crystal",Meshes.Shard,basePoint+Vector3.up*.025f,new Vector3(h*.65f,h,h*.65f),Quaternion.FromToRotation(Vector3.up,(Vector3.up+dir*.48f).normalized),"ConjuredIce");
                        Grow(crystal,life,.15f+(k%3)*.025f,k%4*.018f,true);
                        var splinter=Solid(g.transform,"Glacial flying splinter",Meshes.Shard,ground+dir*r*.22f+Vector3.up*.1f,new Vector3(h*.25f,h*.47f,h*.25f),Quaternion.FromToRotation(Vector3.up,Vector3.up+dir),"ConjuredIceFrost");
                        Throw(splinter,life,dir*r*.73f+Vector3.up*r*.52f,r*1.10f,new Vector3(95,160,110));
                    }
                    var shock=Surface(g.transform,"Low expanding frost front",Meshes.WaveRing,ground+Vector3.up*.065f,new Vector3(r,r*.24f,r),Quaternion.identity,style,color,0,.38f);Grow(shock,life,.25f);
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
                // An organic charged cloud above the actual storm zone, not
                // a transparent electric umbrella. The existing authority
                // still controls the zone lifetime and where bolts occur.
                ChargedCloud(g.transform,radius);
            }else if(spell.spec.element=="light"&&spell.spec.id=="light_barrier"){
                Surface(g.transform,"Sustained ward",Meshes.Dome,Vector3.up*.025f,new Vector3(radius,radius*.70f,radius),Quaternion.identity,style,color,1,.70f);
            }
            return g;
        }
        void ChargedCloud(Transform root,float radius){
            var g=Child(root,"Charged storm cloud",Vector3.up*(radius*.90f),Vector3.one,Quaternion.identity);
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=p.main;m.loop=true;m.duration=2.0f;m.prewarm=true;m.playOnAwake=false;m.simulationSpace=ParticleSystemSimulationSpace.Local;m.maxParticles=42;
            m.startLifetime=new ParticleSystem.MinMaxCurve(.82f,1.65f);
            m.startSpeed=new ParticleSystem.MinMaxCurve(.04f,.28f);
            m.startSize=new ParticleSystem.MinMaxCurve(radius*.36f,radius*.73f);
            m.startColor=new ParticleSystem.MinMaxGradient(new Color(.115f,.13f,.18f,.78f),new Color(.29f,.27f,.34f,.73f));
            m.startRotation=new ParticleSystem.MinMaxCurve(-Mathf.PI,Mathf.PI);
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(radius*1.45f,radius*.13f,radius*1.45f);
            var emit=p.emission;emit.rateOverTime=34;
            var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.62f),new Keyframe(.37f,1.04f),new Keyframe(1,1.32f)));
            var color=p.colorOverLifetime;color.enabled=true;var grad=new Gradient();grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.86f,.20f),new GradientAlphaKey(.72f,.60f),new GradientAlphaKey(0,1)});color.color=grad;
            var renderer=p.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=art.Material("VolcanicSmoke");renderer.shadowCastingMode=ShadowCastingMode.Off;
            p.Play();
        }
        public void Dispose()=>Meshes.Dispose();
    }
}
