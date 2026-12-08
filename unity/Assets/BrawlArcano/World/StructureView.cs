using System.Collections.Generic;
using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Staged masonry presentation and collision; HP is owned by the active authority.
    /// Crystals retain their special shatter mechanic. The ruin is cosmetic, not invisible cover.
    /// Stage losses shatter the lost FBX band into mesh shards before hiding it.</summary>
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
        public void RefreshPresentation()=>PresentStage();
        void PresentStage(){
            // When Destruction Engine owns Block_* colliders, keep the monolithic envelope off so localized holes stay playable.
            var destructible=GetComponent<BrawlArcano.Destruction.DestructibleBuilding>();
            bool chunkCollision=destructible&&destructible.UsesChunkGameplayCollision;
            if(chunkCollision){
                // Do NOT hide DamageTop/Middle/Lower bands by HP stage — that vaporized whole ashlar courses
                // and fought true localized holes. Engine detaches individual Block_*; keep stage empties on.
                if(visual)visual.gameObject.SetActive(true);
                Set(top,true);Set(middle,true);Set(lower,true);Set(ruin,true);
                Set(instrument,IsAlive&&DamageStage==0);
                if(collision)collision.enabled=false;
                return;
            }
            if(!HasStages){
                visual.gameObject.SetActive(IsAlive);
                if(collision)collision.enabled=IsAlive;
                return;
            }
            visual.gameObject.SetActive(true);Set(top,DamageStage==0);Set(instrument,DamageStage==0);
            Set(middle,DamageStage<=1);Set(lower,DamageStage<=2);Set(ruin,true);
            if(collision)collision.enabled=IsAlive;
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
        /// <summary>Returns true when the structure collapsed this hit. Fires masonry breakaway for lost bands.</summary>
        public bool ApplyHp(float value,float now,Color hitColor,Vector3 blastDir=default,string element="",Vector3 impactPoint=default)
        {
            bool wasAlive=IsAlive;int previous=DamageStage;
            Hp=Mathf.Clamp(value,0,spec.hp);
            DamageStage=Hp<=0?3:Hp<spec.hp*.38f?2:Hp<spec.hp*.74f?1:0;
            if(wasAlive&&!IsAlive)DownAt=now;
            if(previous!=DamageStage||wasAlive!=IsAlive){
                SurfaceRevision++;
                if(HasStages&&previous!=DamageStage){
                    var dir=blastDir.sqrMagnitude>.01f?blastDir:(transform.right+transform.forward)*.5f;
                    var hit=impactPoint.sqrMagnitude>.01f?impactPoint:transform.position+Vector3.up*spec.h*.45f;
                    var lost=new List<Transform>(MasonryBreakaway.LostLayers(this,previous,DamageStage));
                    // Shatter first while the band is still active, then hide — shards replace the intact slab.
                    MasonryBreakaway.DetachLayers(transform,lost,dir,hitColor,element,hit);
                }
                PresentStage();
                renderers=visual?visual.GetComponentsInChildren<Renderer>(true):renderers;
            }
            if(renderers!=null&&hitColor.a>0){
                flashUntil=Time.time+.18f;
                float integrity=Mathf.Clamp01(Hp/Mathf.Max(.01f,spec.hp));
                float wear=1f-integrity;
                foreach(var r in renderers){
                    if(!r||!r.gameObject.activeInHierarchy)continue;
                    var mats=r.sharedMaterials;
                    for(int i=0;i<mats.Length;i++){
                        var mat=mats[i];if(!mat||!mat.HasProperty("_BaseColor"))continue;
                        r.GetPropertyBlock(block,i);
                        var baseCol=mat.GetColor("_BaseColor");
                        var worn=Color.Lerp(baseCol,new Color(baseCol.r*.55f,baseCol.g*.52f,baseCol.b*.48f,baseCol.a),wear*.55f);
                        block.SetColor("_BaseColor",Color.Lerp(worn,hitColor,.28f+wear*.12f));
                        block.SetColor("_EmissionColor",hitColor*(.35f+wear*.25f));
                        if(mat.HasProperty("_Integrity"))block.SetFloat("_Integrity",integrity);
                        r.SetPropertyBlock(block,i);
                    }
                }
            }
            return wasAlive&&!IsAlive;
        }
        void Update(){if(flashUntil>0&&Time.time>=flashUntil){flashUntil=0;float integrity=Mathf.Clamp01(Hp/Mathf.Max(.01f,spec.hp));
            foreach(var r in renderers){
            if(!r||!r.gameObject.activeInHierarchy)continue;var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++){
                var mat=mats[i];
                if(!mat){r.SetPropertyBlock(null,i);continue;}
                if(mat.HasProperty("_Integrity")||(!temporary&&HasStages&&integrity<1f&&mat.HasProperty("_BaseColor"))){
                    block.Clear();
                    if(mat.HasProperty("_Integrity"))block.SetFloat("_Integrity",integrity);
                    if(!temporary&&HasStages&&integrity<1f&&mat.HasProperty("_BaseColor")){
                        var baseCol=mat.GetColor("_BaseColor");
                        float wear=1f-integrity;
                        block.SetColor("_BaseColor",Color.Lerp(baseCol,new Color(baseCol.r*.55f,baseCol.g*.52f,baseCol.b*.48f,baseCol.a),wear*.45f));
                    }
                    r.SetPropertyBlock(block,i);
                }else r.SetPropertyBlock(null,i);
            }
        }}}
    }
}
