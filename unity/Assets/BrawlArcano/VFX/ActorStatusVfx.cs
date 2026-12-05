using System;
using BrawlArcano.Player;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.VFX {
    /// <summary>Visualizes the actual replicated/local combat status. Never writes
    /// damage or controls the status duration; small local cues avoid the first-person view.</summary>
    public sealed class ActorStatusVfx:MonoBehaviour {
        ArcaneActor actor;ElementalArt visuals;ParticleSystem burn,wet,stun,smoke;
        GameObject frost,shield;bool configured;
        public void Configure(ArcaneActor actor,ElementalArt visuals,Func<string,Material> material){
            this.actor=actor;this.visuals=visuals;
            burn=MakeParticles("Burning embers",material("fire"),new Color(1,.45f,.09f,.95f),actor.Local?.24f:.78f,.25f,.55f,actor.Local?9:29);
            if(!actor.Local)smoke=MakeParticles("Burn smoke",visuals.SmokeMaterial,new Color(.24f,.17f,.16f,.54f),1.02f,.22f,.38f,14);
            wet=MakeParticles("Visible water droplets",material("water"),new Color(.48f,.84f,1,.75f),actor.Local?.23f:.68f,.09f,.20f,actor.Local?6:22);
            stun=MakeParticles("Electrical status sparks",material("thunder"),new Color(1,.86f,.28f,.82f),actor.Local?.20f:1.35f,.10f,.25f,actor.Local?5:21);
            var g=new GameObject("Frozen familiar presentation");g.transform.SetParent(transform,false);frost=g;
            visuals.Field(g.transform,"Frost around the feet",Vector3.up*.07f,.92f,5,new Color(.54f,.88f,1),1,.65f);
            if(!actor.Local){
                for(int i=0;i<5;i++){
                    float a=i*Mathf.PI*2/5;var v=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    visuals.Solid(g.transform,"Ice at familiar ankles",visuals.Meshes.Shard,v*.49f,new Vector3(.44f,.50f+(i%2)*.27f,.44f),Quaternion.FromToRotation(Vector3.up,Vector3.up+v*.38f),"ConjuredIce");
                }
                visuals.Surface(g.transform,"Thin frozen shell",visuals.Meshes.Dome,Vector3.up*.02f,new Vector3(.76f,1.86f,.76f),Quaternion.identity,5,new Color(.58f,.86f,1),0,.32f);
            }
            var ward=new GameObject("Actor's active ward");ward.transform.SetParent(transform,false);shield=ward;
            if(!actor.Local)visuals.Surface(ward.transform,"Golden ward shell",visuals.Meshes.Dome,Vector3.up*.02f,new Vector3(.84f,1.92f,.84f),Quaternion.identity,8,new Color(1,.76f,.30f),1,.82f);
            else visuals.Field(ward.transform,"Gold at feet",Vector3.up*.06f,.82f,8,new Color(1,.76f,.30f),1,.43f);
            frost.SetActive(false);shield.SetActive(false);configured=true;
        }
        ParticleSystem MakeParticles(string name,Material material,Color tint,float height,float minSize,float maxSize,float rate){
            var g=new GameObject(name);g.transform.SetParent(transform,false);g.transform.localPosition=Vector3.up*height;
            var p=g.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=p.main;main.loop=true;main.playOnAwake=false;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=40;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.27f,.65f);main.startSize=new ParticleSystem.MinMaxCurve(minSize,maxSize);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.29f,.92f);main.startColor=tint;
            main.gravityModifier=name.Contains("water")?.8f:0;
            var shape=p.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=actor.Local?.24f:.48f;shape.scale=new Vector3(1,.92f,1);
            var emission=p.emission;emission.rateOverTime=rate;
            var fade=p.colorOverLifetime;fade.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(.90f,.22f),new GradientAlphaKey(0,1)});fade.color=new ParticleSystem.MinMaxGradient(grad);
            var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
            return p;
        }
        static void Switch(ParticleSystem p,bool enabled){
            if(enabled&&!p.isPlaying)p.Play();
            else if(!enabled&&p.isPlaying)p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        void LateUpdate(){
            if(!configured||!actor||actor.State==null)return;
            var s=actor.State;bool alive=s.Alive;
            Switch(burn,alive&&s.Burn>0);if(smoke)Switch(smoke,alive&&s.Burn>0);Switch(wet,alive&&s.Wet>0);Switch(stun,alive&&s.Stun>0&&s.Frozen<=0);
            bool icy=alive&&(s.Frozen>0||s.SlowKind=="ice"&&s.Slow>0);if(frost.activeSelf!=icy)frost.SetActive(icy);
            bool ward=alive&&s.Shield>0;if(shield.activeSelf!=ward)shield.SetActive(ward);
        }
    }
}
