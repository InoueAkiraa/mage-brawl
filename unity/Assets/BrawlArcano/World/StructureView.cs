using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Presentation + collision envelope, HP set only by the active authority.</summary>
    public sealed class StructureView : MonoBehaviour {
        public StructureSpec spec;
        public Transform visual;
        public Collider collision;
        public bool temporary;
        public float Hp {get;private set;}
        public float DownAt {get;private set;}
        public bool IsAlive => Hp>0;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        float flashUntil;
        public void Initialize(){Hp=spec.hp;renderers=visual.GetComponentsInChildren<Renderer>(true);block=new MaterialPropertyBlock();}
        public bool ApplyHp(float value,float now,Color hitColor)
        {
            bool wasAlive=IsAlive;Hp=Mathf.Clamp(value,0,spec.hp);
            if(wasAlive&&!IsAlive){DownAt=now;collision.enabled=false;visual.gameObject.SetActive(false);return true;}
            if(!wasAlive&&IsAlive){collision.enabled=true;visual.gameObject.SetActive(true);}
            if(IsAlive&&renderers!=null){
                flashUntil=Time.time+.15f;
                foreach(var r in renderers){
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++){
                        var mat=mats[i];if(!mat||!mat.HasProperty("_BaseColor"))continue;
                        r.GetPropertyBlock(block,i);
                        block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),hitColor,.47f));
                        block.SetColor("_EmissionColor",hitColor*.75f);r.SetPropertyBlock(block,i);
                    }
                }
            }
            return false;
        }
        void Update(){if(flashUntil>0&&Time.time>=flashUntil){flashUntil=0;foreach(var r in renderers){for(int i=0;i<r.sharedMaterials.Length;i++)r.SetPropertyBlock(null,i);}}}
    }
}
