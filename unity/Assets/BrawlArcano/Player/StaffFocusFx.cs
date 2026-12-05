using System;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.Player {
    /// <summary>Sub-frame local conjuration feedback at the real crystal pivot.
    /// It is rendered only by the weapon camera; world projectiles and hit
    /// positions never move. No collider, target, damage or gameplay state.</summary>
    public sealed class StaffFocusFx:MonoBehaviour {
        Transform core;Camera view;Mesh mesh;MeshRenderer flare;ParticleSystem sparks;Material particleMaterial;
        MaterialPropertyBlock block;float age=1,power;Color pigment;int style;
        public string LastSpell{get;private set;}="";
        public bool Active=>age<1;
        public int ParticleCount=>sparks?sparks.particleCount:0;
        public void Initialize(ArtCatalog art,Camera camera,Transform staff){
            view=camera;core=staff.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="StaffCore");
            transform.SetParent(camera.transform,false);gameObject.layer=ArcaneCamera.ViewmodelLayer;
            var g=new GameObject("Crystal • optical concentration");g.layer=gameObject.layer;g.transform.SetParent(transform,false);
            mesh=new Mesh{name="Local focus quad",vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)},
                uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},triangles=new[]{0,2,1,0,3,2}};
            mesh.RecalculateBounds();g.AddComponent<MeshFilter>().sharedMesh=mesh;
            flare=g.AddComponent<MeshRenderer>();flare.sharedMaterial=art.Material("StaffFocus");flare.shadowCastingMode=ShadowCastingMode.Off;flare.receiveShadows=false;flare.enabled=false;
            block=new MaterialPropertyBlock();
            var particles=new GameObject("Crystal • local travelling sparks");particles.layer=gameObject.layer;particles.transform.SetParent(transform,false);
            sparks=particles.AddComponent<ParticleSystem>();sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var m=sparks.main;m.loop=false;m.playOnAwake=false;m.simulationSpace=ParticleSystemSimulationSpace.Local;m.maxParticles=64;
            var em=sparks.emission;em.enabled=false;var shape=sparks.shape;shape.enabled=false;
            var col=sparks.colorOverLifetime;col.enabled=true;var grad=new Gradient();
            grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.13f),new GradientAlphaKey(0,1)});
            col.color=new ParticleSystem.MinMaxGradient(grad);
            var ren=particles.GetComponent<ParticleSystemRenderer>();particleMaterial=new Material(art.Material("FxParticle")){name="Local crystal spark material"};
            particleMaterial.SetFloat("_NearFade",0); // tiny intentional viewmodel sparks, not world impact sheets
            ren.sharedMaterial=particleMaterial;ren.shadowCastingMode=ShadowCastingMode.Off;ren.receiveShadows=false;
            ren.renderMode=ParticleSystemRenderMode.Billboard;
        }
        public void Confirm(SpellAsset spell){
            if(!spell||!core||!sparks)return;
            LastSpell=spell.spec.id;style=Mathf.Max(1,Array.IndexOf(GameData.Elements,spell.spec.element)+1);
            pigment=spell.Color;pigment.a=1;age=0;power=Mathf.Clamp(.68f+spell.spec.cost*.015f,.84f,1.25f);
            particleMaterial.SetFloat("_Style",style);
            sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            sparks.transform.localPosition=view.transform.InverseTransformPoint(core.position);
            var m=sparks.main;m.gravityModifier=style==4||style==5?.22f:0;
            int count=style==1||style==3?22:style==4?15:18;
            // Stable, deliberately shaped directions per family instead of
            // random confetti. The origin remains at the actual jewel.
            for(int i=0;i<count;i++){
                float angle=i*Mathf.PI*2/count+(i%3)*.13f;
                float v=.23f+.32f*Mathf.Repeat(i*.618033f,1);
                var radial=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                var velocity=radial*v+Vector3.forward*(.16f+.36f*Mathf.Repeat(i*.379f,1));
                if(style==1)velocity.y+=.17f;
                if(style==7)velocity=Quaternion.Euler(0,0,32)*velocity;
                var ep=new ParticleSystem.EmitParams{position=radial*.036f,velocity=velocity,startLifetime=.17f+.21f*Mathf.Repeat(i*.414f,1),
                    startSize=(style==3?.037f:style==4?.027f:.024f)*(.64f+.72f*Mathf.Repeat(i*.713f,1)),
                    startColor=pigment,rotation=angle*Mathf.Rad2Deg};
                sparks.Emit(ep,1);
            }
            sparks.Play();flare.enabled=true;Present(0);
        }
        public void Present(float dt){
            if(!core||!view||!flare)return;
            age=Mathf.Min(1,age+Mathf.Max(0,dt)/.44f);
            flare.enabled=age<1;
            var p=view.transform.InverseTransformPoint(core.position);p.z-=.043f;
            flare.transform.localPosition=p;flare.transform.localRotation=Quaternion.identity;
            float radius=(.295f+.14f*age)*power;
            flare.transform.localScale=Vector3.one*radius;
            sparks.transform.localPosition=view.transform.InverseTransformPoint(core.position);
            if(!flare.enabled)return;
            flare.GetPropertyBlock(block);block.SetColor("_BaseColor",pigment);block.SetFloat("_Age",age);
            block.SetFloat("_Style",style);block.SetFloat("_Power",power);flare.SetPropertyBlock(block);
        }
        public void ResetFocus(){
            LastSpell="";age=1;if(flare)flare.enabled=false;
            if(sparks)sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        void OnDestroy(){if(mesh)Destroy(mesh);if(particleMaterial)Destroy(particleMaterial);}
    }
}
