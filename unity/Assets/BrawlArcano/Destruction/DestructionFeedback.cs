using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Lightweight rupture feedback that does not hide bad destruction behind FX.
    /// Uses pooled chips/dust + procedural material audio. SpellCombat still owns elemental Impact/Fracture.
    /// </summary>
    public static class DestructionFeedback {
        static Material dustMat;
        static DestructionQualityProfile quality;

        public static void SetQuality(DestructionQualityProfile profile)=>quality=profile;

        public static void Burst(Vector3 point,Vector3 normal,string materialOrElement,int shards,float scale=1f){
            float qScale=quality?quality.particleScale:1f;
            int maxLive=quality?quality.maxCosmeticDebris:64;
            scale*=qScale;
            shards=Mathf.Clamp(Mathf.RoundToInt(shards*scale),2,18);
            EnsureMat();
            Color c=ColorFor(materialOrElement);
            Vector3 n=normal.sqrMagnitude>.0001f?normal.normalized:Vector3.up;
            DestructionAudio.PlayRupture(point,materialOrElement,shards);
            for(int i=0;i<shards;i++){
                if(DestructionDebrisPool.LiveCount>maxLive)break;
                var go=DestructionDebrisPool.RentChip();
                go.transform.position=point+n*.05f+Random.insideUnitSphere*.08f;
                float s=Random.Range(.04f,.12f)*scale;
                go.transform.localScale=new Vector3(s,s*Random.Range(.4f,1.2f),s);
                var mr=go.GetComponent<MeshRenderer>();
                if(mr&&dustMat)TintShared(mr,c);
                var rb=go.GetComponent<Rigidbody>();
                if(rb){
                    rb.isKinematic=false;
                    rb.useGravity=true;
                    rb.AddForce(n*Random.Range(1.2f,3.5f)+Random.insideUnitSphere*1.5f,ForceMode.Impulse);
                    rb.AddTorque(Random.insideUnitSphere*4f,ForceMode.Impulse);
                }
                DestructionDebrisPool.ScheduleReturn(go,false,Random.Range(.6f,1.6f));
            }
            int dust=Mathf.Clamp(shards/2,2,8);
            for(int i=0;i<dust;i++){
                if(DestructionDebrisPool.LiveCount>maxLive+16)break;
                var go=DestructionDebrisPool.RentDust();
                go.transform.position=point+Random.insideUnitSphere*.15f;
                go.transform.localScale=Vector3.one*Random.Range(.15f,.4f)*scale;
                go.transform.rotation=Quaternion.LookRotation(Camera.main?Camera.main.transform.forward:Vector3.forward);
                var mr=go.GetComponent<MeshRenderer>();
                if(mr&&dustMat){
                    var col=c;col.a=.35f;
                    TintShared(mr,col);
                }
                var rb=go.GetComponent<Rigidbody>();
                if(rb){rb.isKinematic=true;rb.useGravity=false;}
                DestructionDebrisPool.ScheduleReturn(go,true,Random.Range(.35f,.9f));
            }
        }

        static Color ColorFor(string element){
            switch((element??"stone").ToLowerInvariant()){
                case "fire":return new Color(.55f,.28f,.18f);
                case "ice":return new Color(.65f,.78f,.9f);
                case "wood":return new Color(.42f,.3f,.18f);
                case "glass":return new Color(.75f,.85f,.9f);
                case "wind":return new Color(.7f,.75f,.68f);
                case "metal":return new Color(.55f,.55f,.58f);
                case "ceramic":return new Color(.62f,.48f,.4f);
                default:return new Color(.45f,.4f,.36f); // Citadel ashlar dust
            }
        }

        static void EnsureMat(){
            if(dustMat)return;
            var sh=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color")??Shader.Find("Sprites/Default");
            dustMat=new Material(sh);
            dustMat.color=new Color(.45f,.4f,.36f,.8f);
        }

        /// <summary>sharedMaterial + MPB — avoids renderer.material clones that fail/leak in EditMode.</summary>
        static void TintShared(Renderer mr,Color c){
            mr.sharedMaterial=dustMat;
            var block=new MaterialPropertyBlock();
            mr.GetPropertyBlock(block);
            if(dustMat.HasProperty("_BaseColor"))block.SetColor("_BaseColor",c);
            else block.SetColor("_Color",c);
            mr.SetPropertyBlock(block);
        }
    }
}
