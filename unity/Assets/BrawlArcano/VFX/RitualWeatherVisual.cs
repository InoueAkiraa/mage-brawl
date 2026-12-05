using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.VFX{
    /// <summary>Map-wide but presentation-only particles, floating debris and
    /// frost coat. Every modified material block is restored byte-for-property.</summary>
    public sealed class RitualWeatherVisual:IDisposable{
        sealed class Saved{public Renderer renderer;public int slot;public MaterialPropertyBlock original;}
        readonly List<Saved> saved=new List<Saved>();
        readonly ArtCatalog art;
        public RitualWeatherVisual(ArtCatalog art,Transform root,ArenaRuntime arena,string id,Color tint){
            this.art=art;float radius=arena?arena.Spec.radius:35;
            if(id=="frost_age"){
                Layer(root,"Driving storm snow",radius,17,new Color(.83f,.95f,1,.88f),125,360,2.1f,4.2f,.07f,.24f,new Vector3(-3.2f,-4.6f,.8f),art.Material("FxParticle"));
                Layer(root,"Near drifting frost",radius*.92f,5.6f,new Color(.73f,.91f,1,.55f),63,180,1.9f,3.5f,.08f,.21f,new Vector3(-2.1f,-1.55f,.8f),art.Material("FxParticle"));
                if(arena)Coat(arena);
            }else if(id=="astral_shift"){
                Layer(root,"Rising astral dust",radius*.93f,.35f,new Color(.75f,.36f,1,.78f),72,230,2.6f,4.4f,.085f,.30f,new Vector3(.30f,2.6f,-.24f),art.Material("FxParticle"));
                if(arena){
                    var rng=new System.Random(183);
                    for(int i=0;i<25;i++){
                        float a=i*2.399963f,rad=radius*(.21f+.72f*(float)rng.NextDouble());
                        var point=new Vector3(Mathf.Cos(a)*rad,0,Mathf.Sin(a)*rad);
                        if(!arena.TryFloor(point.x,point.z,0,out var floor))continue;
                        var g=art.InstantiateModel("fracture_chunk",root);g.name="Ritual levitating stone • cosmetic";g.transform.position=new Vector3(point.x,floor+.18f,point.z);
                        g.transform.localScale=Vector3.one*(.21f+(float)rng.NextDouble()*.31f);
                        foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;
                        foreach(var c in g.GetComponentsInChildren<Collider>())c.enabled=false;
                        var motion=g.AddComponent<RitualFloatingFragment>();motion.phase=(float)rng.NextDouble()*6.28f;motion.height=1.15f+(float)rng.NextDouble()*3.1f;motion.drift=.55f;
                    }
                }
            }else{
                Layer(root,"Meteor shower ash and sparks",radius*.98f,17,new Color(1,.40f,.08f,.79f),94,260,2.6f,4.9f,.065f,.25f,new Vector3(-2.3f,-3.9f,1.1f),art.Material("FxParticle"));
                Layer(root,"Warm smoke across the arena",radius,7.5f,new Color(.34f,.19f,.20f,.32f),20,94,3.6f,5.2f,.9f,2.6f,new Vector3(-1.3f,.25f,.5f),art.Material("VolcanicSmoke"));
            }
        }
        void Layer(Transform root,string name,float radius,float y,Color color,float rate,int max,float minLife,float maxLife,float minSize,float maxSize,Vector3 v,Material material){
            var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.position=Vector3.up*y;
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=new ParticleSystem.MinMaxCurve(minLife,maxLife);main.startSize=new ParticleSystem.MinMaxCurve(minSize,maxSize);main.startColor=color;main.startSpeed=0;main.maxParticles=max;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(radius*1.8f,.55f,radius*1.8f);
            var velocity=p.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;
            velocity.x=new ParticleSystem.MinMaxCurve(v.x-.62f,v.x+.62f);velocity.y=new ParticleSystem.MinMaxCurve(v.y-.65f,v.y+.65f);velocity.z=new ParticleSystem.MinMaxCurve(v.z-.57f,v.z+.57f);
            var em=p.emission;em.rateOverTime=rate;
            var fade=p.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.94f,.14f),new GradientAlphaKey(.68f,.72f),new GradientAlphaKey(0,1)});fade.color=new ParticleSystem.MinMaxGradient(grad);
            var r=g.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            p.Play();p.Simulate(2.6f,true,false,true);p.Play();
        }
        void Coat(ArenaRuntime arena){
            foreach(var tile in arena.terrain){
                if(!tile||!tile.surface)continue;var renderer=tile.surface.GetComponent<MeshRenderer>();if(!renderer)continue;
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++){
                    var m=mats[i];if(!m||!m.HasProperty("_BaseColor")||m.name=="MoltenLava"||m.name.Contains("Rune")||m.name=="Bronze")continue;
                    var old=new MaterialPropertyBlock();renderer.GetPropertyBlock(old,i);
                    var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block,i);
                    var c=old.HasColor("_BaseColor")?old.GetColor("_BaseColor"):m.GetColor("_BaseColor");
                    block.SetColor("_BaseColor",Color.Lerp(c,new Color(.77f,.91f,1),.63f));
                    if(m.HasProperty("_Smoothness"))block.SetFloat("_Smoothness",.76f);
                    renderer.SetPropertyBlock(block,i);saved.Add(new Saved{renderer=renderer,slot=i,original=old});
                }
            }
        }
        public int FrostedMaterialSlots=>saved.Count;
        public void Dispose(){foreach(var state in saved)if(state.renderer)state.renderer.SetPropertyBlock(state.original,state.slot);saved.Clear();}
    }
}
