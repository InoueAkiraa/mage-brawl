using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>
    /// Concept-led masonry breakaway with per-element motion:
    /// fire/thunder explode, wind skims sideways, gravity crushes inward into finer shards.
    /// Debris is cosmetic and never becomes gameplay collision.
    /// </summary>
    public static class MasonryBreakaway {
        public enum Style { Crumble, Explode, Wind, Gravity, Shatter, Wash, Punch }

        const int MaxActive=96;
        static readonly List<GameObject> live=new List<GameObject>(MaxActive);

        public static Style StyleFor(string element){
            switch(element){
                case "fire": case "thunder": return Style.Explode;
                case "wind": return Style.Wind;
                case "gravity": return Style.Gravity;
                case "ice": return Style.Shatter;
                case "water": return Style.Wash;
                case "rock": return Style.Punch;
                default: return Style.Crumble;
            }
        }

        public static void Purge(){
            live.RemoveAll(g=>!g);
            foreach(var g in live)if(g)Object.Destroy(g);
            live.Clear();
        }

        public static void DetachLayers(Transform root,IEnumerable<Transform> layers,Vector3 impactHint,Color tint,string element=""){
            if(!root)return;
            live.RemoveAll(g=>!g);
            var style=StyleFor(element);
            int budget=style==Style.Gravity?22:style==Style.Explode?16:12;
            Vector3 attractor=root.position+Vector3.up*.55f;
            foreach(var layer in layers){
                if(!layer||!layer.gameObject.activeInHierarchy)continue;
                foreach(var filter in layer.GetComponentsInChildren<MeshFilter>()){
                    if(budget<=0||live.Count>=MaxActive)return;
                    if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount<3)continue;
                    var src=filter.GetComponent<MeshRenderer>();
                    if(!src||!src.enabled||!src.gameObject.activeInHierarchy)continue;
                    int splits=style==Style.Gravity?3:style==Style.Explode?2:1;
                    for(int s=0;s<splits&&budget>0&&live.Count<MaxActive;s++){
                        SpawnPiece(filter,src,root.position,impactHint,tint,style,attractor,s,splits);
                        budget--;
                    }
                }
            }
        }

        static void SpawnPiece(MeshFilter filter,MeshRenderer src,Vector3 structureOrigin,Vector3 impactHint,Color tint,Style style,Vector3 attractor,int shard,int shards){
            var g=new GameObject("Masonry debris");
            Vector3 jitter=style==Style.Gravity||shards>1?Random.insideUnitSphere*.12f:Vector3.zero;
            g.transform.SetPositionAndRotation(filter.transform.position+jitter,filter.transform.rotation*Random.rotation);
            float scaleMul=style==Style.Gravity?Random.Range(.28f,.55f):style==Style.Shatter?Random.Range(.45f,.75f):Random.Range(.78f,1.05f);
            if(shards>1)scaleMul*=Random.Range(.55f,.85f);
            g.transform.localScale=filter.transform.lossyScale*scaleMul;
            var mf=g.AddComponent<MeshFilter>();mf.sharedMesh=filter.sharedMesh;
            var mr=g.AddComponent<MeshRenderer>();
            mr.sharedMaterials=src.sharedMaterials;
            mr.shadowCastingMode=ShadowCastingMode.Off;
            if(tint.a>0){
                var block=new MaterialPropertyBlock();
                for(int i=0;i<mr.sharedMaterials.Length;i++){
                    var mat=mr.sharedMaterials[i];
                    if(!mat||!mat.HasProperty("_BaseColor"))continue;
                    mr.GetPropertyBlock(block,i);
                    block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),tint,.22f));
                    mr.SetPropertyBlock(block,i);
                }
            }
            var body=g.AddComponent<Rigidbody>();
            body.mass=Mathf.Clamp(filter.sharedMesh.bounds.size.magnitude*.18f*scaleMul,.12f,.85f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            ApplyImpulse(body,filter.transform.position,structureOrigin,impactHint,style,attractor);
            live.Add(g);
            Object.Destroy(g,style==Style.Gravity?Random.Range(2.8f,4.0f):Random.Range(2.2f,3.4f));
        }

        static void ApplyImpulse(Rigidbody body,Vector3 piecePos,Vector3 structureOrigin,Vector3 impactHint,Style style,Vector3 attractor){
            Vector3 fromCenter=piecePos-structureOrigin;
            if(fromCenter.sqrMagnitude<.02f)fromCenter=Random.onUnitSphere;
            fromCenter.y*=.35f;fromCenter.Normalize();
            Vector3 fromImpact=piecePos-(structureOrigin-impactHint.normalized);
            if(impactHint.sqrMagnitude>.01f){
                fromImpact=piecePos-(structureOrigin-impactHint);
                if(fromImpact.sqrMagnitude<.02f)fromImpact=impactHint;
            }
            fromImpact.y*=.25f;fromImpact.Normalize();
            Vector3 force;Vector3 torque=Random.onUnitSphere;
            switch(style){
                case Style.Explode:
                    // Radial burst, mostly horizontal — not a fountain.
                    force=Vector3.ProjectOnPlane(fromCenter+fromImpact*.35f,Vector3.up).normalized;
                    if(force.sqrMagnitude<.01f)force=fromCenter;
                    force+=Vector3.up*Random.Range(.12f,.32f);
                    body.AddForce(force.normalized*Random.Range(4.6f,7.2f),ForceMode.Impulse);
                    torque*=Random.Range(2.2f,4.0f);
                    break;
                case Style.Wind:
                    Vector3 wind=Vector3.ProjectOnPlane(impactHint.sqrMagnitude>.01f?impactHint:fromCenter,Vector3.up);
                    if(wind.sqrMagnitude<.01f)wind=fromCenter;
                    wind.Normalize();
                    force=wind*Random.Range(3.4f,5.2f)+Vector3.up*Random.Range(.05f,.22f);
                    body.AddForce(force,ForceMode.Impulse);
                    torque*=Random.Range(1.2f,2.4f);
                    break;
                case Style.Gravity:
                    // Pull toward the structure core, then keep a short attractor so shards crush inward.
                    Vector3 inward=(attractor-piecePos);
                    if(inward.sqrMagnitude<.01f)inward=-fromCenter;
                    inward.Normalize();
                    body.AddForce(inward*Random.Range(2.4f,3.8f)+Vector3.down*Random.Range(.4f,1.1f),ForceMode.Impulse);
                    var pull=body.gameObject.AddComponent<GravityDebrisPull>();
                    pull.attractor=attractor;pull.duration=Random.Range(.35f,.7f);pull.strength=Random.Range(7f,12f);
                    torque*=Random.Range(2.5f,4.5f);
                    break;
                case Style.Shatter:
                    force=Vector3.ProjectOnPlane(fromCenter,Vector3.up)*.85f+Vector3.up*Random.Range(.08f,.28f);
                    body.AddForce(force.normalized*Random.Range(2.8f,4.4f),ForceMode.Impulse);
                    torque*=Random.Range(2.8f,4.2f);
                    break;
                case Style.Wash:
                    Vector3 wash=Vector3.ProjectOnPlane(fromImpact+Vector3.right*Random.Range(-.4f,.4f),Vector3.up);
                    if(wash.sqrMagnitude<.01f)wash=fromCenter;
                    body.AddForce(wash.normalized*Random.Range(2.6f,4.0f)+Vector3.up*Random.Range(0f,.15f),ForceMode.Impulse);
                    torque*=Random.Range(.8f,1.8f);
                    break;
                case Style.Punch:
                    body.AddForce(fromImpact.normalized*Random.Range(2.2f,3.6f)+Vector3.down*Random.Range(1.2f,2.4f),ForceMode.Impulse);
                    torque*=Random.Range(1.0f,2.0f);
                    break;
                default:
                    force=Vector3.ProjectOnPlane(fromCenter,Vector3.up)+Vector3.up*Random.Range(.15f,.4f);
                    body.AddForce(force.normalized*Random.Range(2.4f,3.8f),ForceMode.Impulse);
                    torque*=Random.Range(1.2f,2.6f);
                    break;
            }
            body.AddTorque(torque,ForceMode.Impulse);
        }

        public static IEnumerable<Transform> LostLayers(StructureView st,int previous,int next){
            if(!st||!st.HasStages)yield break;
            if(previous==0&&next>=1&&st.top)yield return st.top;
            if(previous<=1&&next>=2&&st.middle)yield return st.middle;
            if(previous<=2&&next>=3&&st.lower)yield return st.lower;
        }
    }

    /// <summary>Short inward acceleration for gravity-broken shards.</summary>
    public sealed class GravityDebrisPull : MonoBehaviour {
        public Vector3 attractor;
        public float duration=.5f;
        public float strength=9f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            Vector3 to=attractor-body.position;
            float w=1f-age/duration;
            body.AddForce(to.normalized*strength*w,ForceMode.Acceleration);
            body.linearDamping=Mathf.Lerp(.2f,2.4f,1f-w);
        }
    }
}
