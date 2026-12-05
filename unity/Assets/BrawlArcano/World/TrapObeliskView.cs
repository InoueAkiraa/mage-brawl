using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Presentation only. The authority supplies charge, exact nova
    /// radius and target. No visual effect owns a hit or changes a cooldown.</summary>
    public sealed class TrapObeliskView:MonoBehaviour {
        public StructureView support;
        public LineRenderer seal,aim,chargeArc,targetReticle;
        public ParticleSystem chargeParticles;
        public Light glyphLight;
        public bool isNova;
        public Color idleColor=Color.magenta;
        Renderer[] renderers;MaterialPropertyBlock block;
        ArenaRuntime arena;
        public bool Armed{get;private set;}
        public float Charge{get;private set;}
        void Awake(){renderers=support.visual.GetComponentsInChildren<Renderer>(true);block=new MaterialPropertyBlock();SetWarning(idleColor,false,0,Vector3.zero);}
        public void SetWarningRadius(float radius,ArenaRuntime owner){
            arena=owner;if(!seal)return;
            var p=transform.position;int count=seal.positionCount;
            for(int i=0;i<count;i++){
                float angle=i*Mathf.PI*2/count;float x=p.x+Mathf.Cos(angle)*radius,z=p.z+Mathf.Sin(angle)*radius;
                float y=arena.TryFloor(x,z,0,out var ground)?ground:p.y;
                seal.SetPosition(i,new Vector3(x,y+.15f,z));
            }
        }
        public void SetWarning(Color color,bool armed,float charge,Vector3 target){
            bool wasArmed=Armed;Armed=armed;Charge=Mathf.Clamp01(charge);
            if(renderers==null){renderers=support.visual.GetComponentsInChildren<Renderer>(true);block=new MaterialPropertyBlock();}
            float pulse=armed?1.10f+Charge*2.65f:.70f;
            foreach(var r in renderers){
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name=="TrapRune"||mats[i].name=="TrapCore")){
                    r.GetPropertyBlock(block,i);block.SetColor("_BaseColor",Color.Lerp(color,Color.white,.12f+Charge*.16f));
                    block.SetColor("_EmissionColor",color*pulse);r.SetPropertyBlock(block,i);
                }
            }
            if(seal){
                seal.enabled=armed;seal.startColor=seal.endColor=color*(1.42f+Charge*1.12f);
                seal.widthMultiplier=(isNova?.069f:.043f)+Charge*.066f;
            }
            if(chargeArc&&seal){
                chargeArc.enabled=armed;
                if(armed){
                    int count=seal.positionCount;int steps=Mathf.Clamp(2+Mathf.FloorToInt(Charge*(count-1)),2,count+1);
                    chargeArc.positionCount=steps;
                    for(int i=0;i<steps;i++)chargeArc.SetPosition(i,seal.GetPosition(i%count)+Vector3.up*.024f);
                    chargeArc.widthMultiplier=.105f+Charge*.08f;
                    chargeArc.startColor=chargeArc.endColor=Color.Lerp(color,Color.white,.23f)*1.8f;
                }
            }
            bool aiming=armed&&!isNova&&(target-transform.position).sqrMagnitude>.05f;
            if(aim){
                aim.enabled=aiming;aim.SetPosition(0,transform.position+Vector3.up*2.07f);aim.SetPosition(1,target);
                aim.widthMultiplier=.042f+Charge*.05f;
                aim.startColor=new Color(color.r,color.g,color.b,.48f+Charge*.38f);
                aim.endColor=new Color(color.r,color.g,color.b,.13f+Charge*.32f);
            }
            if(targetReticle){
                float ground=0;bool onFloor=aiming&&arena&&arena.TryFloor(target.x,target.z,0,out ground);
                targetReticle.enabled=onFloor;
                // Small target marker, explicitly not a damage/area radius.
                if(onFloor){
                    for(int i=0;i<targetReticle.positionCount;i++){
                        float a=i*Mathf.PI*2/targetReticle.positionCount;
                        targetReticle.SetPosition(i,new Vector3(target.x+Mathf.Cos(a)*.48f,ground+.17f,target.z+Mathf.Sin(a)*.48f));
                    }
                    targetReticle.startColor=targetReticle.endColor=color*1.45f;
                    targetReticle.widthMultiplier=.05f+Charge*.04f;
                }
            }
            if(glyphLight){glyphLight.color=color;glyphLight.intensity=armed?.80f+Charge*2.1f:.46f;}
            if(chargeParticles){
                if(armed){
                    if(!wasArmed||!chargeParticles.isPlaying){
                        var main=chargeParticles.main;main.startColor=color;chargeParticles.Play(true);
                    }
                    var emission=chargeParticles.emission;emission.rateOverTime=12f+Charge*26f;
                }else if(chargeParticles.isPlaying)chargeParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }
}
