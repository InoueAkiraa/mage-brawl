using System.Collections.Generic;
using BrawlArcano.Art;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.World {
    /// <summary>Small ambient presentation for the live observatory crystal.
    /// It shares the instrument's damage-stage root; no gameplay colliders or light shadows.</summary>
    public sealed class CrownAmbience:MonoBehaviour {
        sealed class Slot {public Renderer renderer;public int index;public bool astral;}
        readonly List<Slot> emissive=new List<Slot>();
        MaterialPropertyBlock block;
        public float EventAlignment{get;set;}
        public static void Configure(Transform instrument,ArtCatalog art){
            instrument.gameObject.AddComponent<CrownAmbience>();
            // A single, non-shadow casting local light belongs to the mineral
            // and disappears with its actual damage-stage instrument.
            var refracted=new GameObject("Crystal refracted light");
            refracted.transform.SetParent(instrument,false);refracted.transform.localPosition=Vector3.up*2.05f;
            var light=refracted.AddComponent<Light>();light.type=LightType.Point;
            light.color=new Color(.31f,.89f,.79f);light.range=5.4f;light.intensity=1.85f;light.shadows=LightShadows.None;
            // Tiny amber lamps on the sculpted plinth motivate a warm
            // secondary reflection in the alloy, without changing the map.
            var amber=new GameObject("Plinth amber bounce");
            amber.transform.SetParent(instrument,false);amber.transform.localPosition=new Vector3(0,.95f,1.0f);
            var bounce=amber.AddComponent<Light>();bounce.type=LightType.Point;bounce.color=new Color(1,.64f,.27f);
            bounce.range=4.8f;bounce.intensity=1.35f;bounce.shadows=LightShadows.None;
            var root=new GameObject("Astral motes");root.transform.SetParent(instrument,false);root.transform.localPosition=Vector3.up*2.0f;
            var p=root.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=true;main.startLifetime=new ParticleSystem.MinMaxCurve(2.2f,3.8f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.12f,.42f);main.startSize=new ParticleSystem.MinMaxCurve(.034f,.085f);
            main.startColor=new Color(.31f,.85f,.92f,.65f);main.maxParticles=40;main.simulationSpace=ParticleSystemSimulationSpace.Local;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=1.9f;
            var emission=p.emission;emission.rateOverTime=9;
            var velocity=p.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.Local;
            velocity.x=new ParticleSystem.MinMaxCurve(-.06f,.06f);velocity.y=new ParticleSystem.MinMaxCurve(.18f,.36f);velocity.z=new ParticleSystem.MinMaxCurve(-.06f,.06f);
            var fade=p.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.8f,.18f),new GradientAlphaKey(0,1)});
            fade.color=new ParticleSystem.MinMaxGradient(grad);
            var renderer=root.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=art.Material("FxParticle");renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        void OnEnable(){
            block??=new MaterialPropertyBlock();emissive.Clear();
            foreach(var r in GetComponentsInChildren<Renderer>(true)){
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name=="Crystal"||mats[i].name=="Rune"||mats[i].name=="AstralCrystal"))emissive.Add(new Slot{renderer=r,index=i,astral=mats[i].shader.name=="BrawlArcano/AstralGem"});
            }
        }
        void Update(){
            float glow=(1.55f+.72f*(.5f+.5f*Mathf.Sin(Time.time*1.65f)))*(1+EventAlignment*.65f);
            foreach(var slot in emissive){
                if(!slot.renderer)continue;
                slot.renderer.GetPropertyBlock(block,slot.index);
                if(slot.astral){
                    block.SetColor("_BaseColor",new Color(.24f,.91f,.83f,1));
                    block.SetFloat("_InnerGlow",.96f);
                    block.SetFloat("_ArcaneRadiance",.53f+EventAlignment*.37f);
                }
                block.SetColor("_EmissionColor",new Color(.13f,.72f,.92f,1)*glow*(slot.astral?.13f:1f));slot.renderer.SetPropertyBlock(block,slot.index);
            }
        }
        void OnDisable(){foreach(var slot in emissive)if(slot.renderer)slot.renderer.SetPropertyBlock(null,slot.index);}
    }
}
