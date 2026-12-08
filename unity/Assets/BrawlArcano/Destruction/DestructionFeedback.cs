using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Lightweight rupture feedback that does not hide bad destruction behind FX.
    /// Works in lab without ArcaneFx; SpellCombat still owns elemental Impact/Fracture.
    /// </summary>
    public static class DestructionFeedback {
        static Material dustMat;
        static int active;

        public static void Burst(Vector3 point,Vector3 normal,string element,int shards,float scale=1f){
            shards=Mathf.Clamp(Mathf.RoundToInt(shards*scale),2,18);
            EnsureMat();
            Color c=ColorFor(element);
            Vector3 n=normal.sqrMagnitude>.0001f?normal.normalized:Vector3.up;
            for(int i=0;i<shards;i++){
                if(active>64)break;
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(go.GetComponent<Collider>());
                go.name="DebrisChip_FX";
                go.transform.position=point+n*.05f+Random.insideUnitSphere*.08f;
                float s=Random.Range(.04f,.12f)*scale;
                go.transform.localScale=new Vector3(s,s*Random.Range(.4f,1.2f),s);
                var mr=go.GetComponent<MeshRenderer>();
                if(mr&&dustMat){mr.sharedMaterial=dustMat;mr.material.color=c;}
                var rb=go.AddComponent<Rigidbody>();
                rb.mass=.02f;
                rb.linearDamping=1.2f;
                rb.AddForce(n*Random.Range(1.2f,3.5f)+Random.insideUnitSphere*1.5f,ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere*4f,ForceMode.Impulse);
                active++;
                Object.Destroy(go,Random.Range(.6f,1.6f));
            }
            // One soft dust puff (billboard-ish flat cubes)
            int dust=Mathf.Clamp(shards/2,2,8);
            for(int i=0;i<dust;i++){
                if(active>80)break;
                var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(go.GetComponent<Collider>());
                go.name="DustPuff_FX";
                go.transform.position=point+Random.insideUnitSphere*.15f;
                go.transform.localScale=Vector3.one*Random.Range(.15f,.4f)*scale;
                go.transform.rotation=Quaternion.LookRotation(Camera.main?Camera.main.transform.forward:Vector3.forward);
                var mr=go.GetComponent<MeshRenderer>();
                if(mr&&dustMat){
                    mr.sharedMaterial=dustMat;
                    var col=c;col.a=.35f;mr.material.color=col;
                }
                active++;
                Object.Destroy(go,Random.Range(.35f,.9f));
            }
        }

        static Color ColorFor(string element){
            switch((element??"stone").ToLowerInvariant()){
                case "fire":return new Color(.55f,.28f,.18f);
                case "ice":return new Color(.65f,.78f,.9f);
                case "wood":return new Color(.42f,.3f,.18f);
                case "glass":return new Color(.75f,.85f,.9f);
                case "wind":return new Color(.7f,.75f,.68f);
                default:return new Color(.45f,.4f,.36f); // Citadel ashlar dust
            }
        }

        static void EnsureMat(){
            if(dustMat)return;
            var sh=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color")??Shader.Find("Sprites/Default");
            dustMat=new Material(sh);
            dustMat.color=new Color(.45f,.4f,.36f,.8f);
        }
    }
}
