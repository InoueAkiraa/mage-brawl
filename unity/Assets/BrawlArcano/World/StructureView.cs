using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Staged masonry presentation and collision; HP is owned by the active authority.
    /// Crystals retain their special shatter mechanic. The ruin is cosmetic, not invisible cover.</summary>
    public sealed class StructureView : MonoBehaviour {
        public StructureSpec spec;
        public Transform visual,top,middle,lower,ruin,instrument;
        public Collider collision;
        public bool temporary;
        public float Hp {get;private set;}
        public float DownAt {get;private set;}
        public int DamageStage{get;private set;}
        public int SurfaceRevision{get;private set;}
        public bool IsAlive => Hp>0;
        public bool HasStages=>top||middle||lower;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        float flashUntil;
        Vector3 collisionScale,collisionPosition,boxCenter,boxSize;
        public void Initialize(){
            SurfaceRevision++;Hp=spec.hp;DamageStage=0;renderers=visual.GetComponentsInChildren<Renderer>(true);block=new MaterialPropertyBlock();
            collisionScale=collision.transform.localScale;collisionPosition=collision.transform.localPosition;
            if(collision is BoxCollider box){boxCenter=box.center;boxSize=box.size;}
        }
        void Set(Transform t,bool active){if(t)t.gameObject.SetActive(active);}
        void PresentStage(){
            if(!HasStages){visual.gameObject.SetActive(IsAlive);collision.enabled=IsAlive;return;}
            visual.gameObject.SetActive(true);Set(top,DamageStage==0);Set(instrument,DamageStage==0);
            Set(middle,DamageStage<=1);Set(lower,DamageStage<=2);Set(ruin,true);
            collision.enabled=IsAlive;
            if(!IsAlive)return;
            // Keep the collision envelope aligned to the remaining geometry; never leave invisible roof cover.
            float h=spec.h;
            if(DamageStage>0){
                h=.15f;
                foreach(var r in renderers)if(r&&r.gameObject.activeInHierarchy)h=Mathf.Max(h,r.bounds.max.y-transform.position.y);
                h=Mathf.Min(h,spec.h);
            }
            float factor=Mathf.Clamp(h/spec.h,.12f,1);
            if(collision is BoxCollider box){box.size=new Vector3(boxSize.x,boxSize.y*factor,boxSize.z);box.center=new Vector3(boxCenter.x,boxCenter.y*factor,boxCenter.z);}
            else {collision.transform.localScale=new Vector3(collisionScale.x,collisionScale.y*factor,collisionScale.z);collision.transform.localPosition=new Vector3(collisionPosition.x,collisionPosition.y*factor,collisionPosition.z);}
        }
        public bool ApplyHp(float value,float now,Color hitColor)
        {
            bool wasAlive=IsAlive;int previous=DamageStage;
            Hp=Mathf.Clamp(value,0,spec.hp);
            DamageStage=Hp<=0?3:Hp<spec.hp*.38f?2:Hp<spec.hp*.74f?1:0;
            if(wasAlive&&!IsAlive)DownAt=now;
            if(previous!=DamageStage||wasAlive!=IsAlive){SurfaceRevision++;PresentStage();}
            if(IsAlive&&renderers!=null&&hitColor.a>0){
                flashUntil=Time.time+.15f;
                foreach(var r in renderers){
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++){
                        var mat=mats[i];if(!mat||!mat.HasProperty("_BaseColor"))continue;
                        r.GetPropertyBlock(block,i);
                        block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),hitColor,.4f));
                        block.SetColor("_EmissionColor",hitColor*.5f);if(mat.HasProperty("_Integrity"))block.SetFloat("_Integrity",Hp/spec.hp);r.SetPropertyBlock(block,i);
                    }
                }
            }
            return wasAlive&&!IsAlive;
        }
        void Update(){if(flashUntil>0&&Time.time>=flashUntil){flashUntil=0;foreach(var r in renderers){
            if(!r)continue;var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                if(temporary&&mats[i]&&mats[i].HasProperty("_Integrity")){
                    block.Clear();block.SetFloat("_Integrity",Hp/spec.hp);r.SetPropertyBlock(block,i);
                }else r.SetPropertyBlock(null,i);
            }
        }}}
    }
}
