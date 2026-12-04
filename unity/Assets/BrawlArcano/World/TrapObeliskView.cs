using UnityEngine;
using UnityEngine.Rendering;
namespace BrawlArcano.World {
    /// <summary>Presentation only. The arena authority supplies the charge and target.</summary>
    public sealed class TrapObeliskView:MonoBehaviour {
        public StructureView support;
        public LineRenderer seal,aim;
        public Color idleColor=Color.magenta;
        Renderer[] renderers;MaterialPropertyBlock block;
        public bool Armed{get;private set;}
        public float Charge{get;private set;}
        void Awake(){renderers=support.visual.GetComponentsInChildren<Renderer>(true);block=new MaterialPropertyBlock();SetWarning(idleColor,false,0,Vector3.zero);}
        public void SetWarningRadius(float radius,ArenaRuntime arena){
            if(!seal)return;
            var p=transform.position;int count=seal.positionCount;
            for(int i=0;i<count;i++){
                float angle=i*Mathf.PI*2/count;float x=p.x+Mathf.Cos(angle)*radius,z=p.z+Mathf.Sin(angle)*radius;
                float y=arena.TryFloor(x,z,0,out var ground)?ground:p.y;
                seal.SetPosition(i,new Vector3(x,y+.15f,z));
            }
        }
        public void SetWarning(Color color,bool armed,float charge,Vector3 target){
            Armed=armed;Charge=Mathf.Clamp01(charge);
            if(renderers==null){renderers=support.visual.GetComponentsInChildren<Renderer>(true);block=new MaterialPropertyBlock();}
            float pulse=armed?1.25f+Charge*3.2f:.72f;
            foreach(var r in renderers){
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&(mats[i].name=="TrapRune"||mats[i].name=="TrapCore")){
                    r.GetPropertyBlock(block,i);block.SetColor("_BaseColor",Color.Lerp(color,Color.white,.16f+Charge*.32f));
                    block.SetColor("_EmissionColor",color*pulse);r.SetPropertyBlock(block,i);
                }
            }
            if(seal){
                seal.enabled=armed;seal.startColor=seal.endColor=color*(1.4f+Charge*1.1f);seal.widthMultiplier=.04f+Charge*.06f;
            }
            if(aim){aim.enabled=armed&&(target-transform.position).sqrMagnitude>.05f;aim.SetPosition(0,transform.position+Vector3.up*2.03f);aim.SetPosition(1,target);aim.startColor=new Color(color.r,color.g,color.b,.48f+Charge*.36f);aim.endColor=new Color(color.r,color.g,color.b,.06f);}
        }
    }
}
