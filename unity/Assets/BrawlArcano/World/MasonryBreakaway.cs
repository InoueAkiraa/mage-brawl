using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>
    /// Per-element masonry breakaway. Lost FBX bands are not launched as whole
    /// slabs — they seed many small shards with distinct motion:
    /// fire/thunder explode outward, wind skims sideways, gravity crushes
    /// inward into finer pieces. Debris is cosmetic (no gameplay collision).
    /// </summary>
    public static class MasonryBreakaway {
        public enum Style { Crumble, Explode, Wind, Gravity, Shatter, Wash, Punch }

        const int MaxActive=120;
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

        /// <param name="blastDir">Spell travel / outward direction (structure ← caster).</param>
        /// <param name="impactPoint">World hit point; explosion/gravity focus.</param>
        public static void DetachLayers(Transform root,IEnumerable<Transform> layers,Vector3 blastDir,Color tint,string element="",Vector3 impactPoint=default){
            if(!root)return;
            live.RemoveAll(g=>!g);
            var style=StyleFor(element);
            if(impactPoint==default)impactPoint=root.position+Vector3.up*.55f;
            if(blastDir.sqrMagnitude<.01f)blastDir=root.right+root.forward;
            blastDir=Vector3.ProjectOnPlane(blastDir,Vector3.up);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir.Normalize();

            int budget=style==Style.Gravity?28:style==Style.Explode?20:style==Style.Wind?14:12;
            foreach(var layer in layers){
                if(!layer)continue;
                foreach(var filter in layer.GetComponentsInChildren<MeshFilter>(true)){
                    if(budget<=0||live.Count>=MaxActive)return;
                    if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount<3)continue;
                    var src=filter.GetComponent<MeshRenderer>();
                    if(!src)continue;
                    int n=ShardsFor(style,filter.sharedMesh.bounds.size.magnitude);
                    for(int i=0;i<n&&budget>0&&live.Count<MaxActive;i++){
                        SpawnShard(filter,src,impactPoint,blastDir,tint,style);
                        budget--;
                    }
                }
            }
        }

        static int ShardsFor(Style style,float meshSize){
            int baseCount=Mathf.Clamp(Mathf.RoundToInt(meshSize*1.6f),2,6);
            switch(style){
                case Style.Gravity: return baseCount+3;
                case Style.Explode: return baseCount+2;
                case Style.Shatter: return baseCount+1;
                default: return baseCount;
            }
        }

        static void SpawnShard(MeshFilter filter,MeshRenderer src,Vector3 impactPoint,Vector3 blastDir,Color tint,Style style){
            var bounds=filter.sharedMesh.bounds;
            // Local point inside the band, then to world — avoids launching the whole slab.
            Vector3 local=new Vector3(
                Mathf.Lerp(bounds.min.x,bounds.max.x,Random.value),
                Mathf.Lerp(bounds.min.y,bounds.max.y,Random.value),
                Mathf.Lerp(bounds.min.z,bounds.max.z,Random.value));
            Vector3 world=filter.transform.TransformPoint(local);

            var g=new GameObject("Masonry shard");
            g.transform.SetPositionAndRotation(world,filter.transform.rotation*Random.rotation);
            float scaleMul=style==Style.Gravity?Random.Range(.12f,.28f)
                :style==Style.Shatter?Random.Range(.18f,.36f)
                :style==Style.Explode?Random.Range(.22f,.42f)
                :Random.Range(.2f,.4f);
            // Keep shard volume small relative to the source band.
            Vector3 lossy=filter.transform.lossyScale;
            float edge=Mathf.Clamp(bounds.size.magnitude*.22f,.18f,.55f)*scaleMul;
            g.transform.localScale=new Vector3(
                edge*Random.Range(.7f,1.25f)*Mathf.Sign(lossy.x==0?1:lossy.x),
                edge*Random.Range(.55f,1.1f)*Mathf.Sign(lossy.y==0?1:lossy.y),
                edge*Random.Range(.7f,1.25f)*Mathf.Sign(lossy.z==0?1:lossy.z));

            var mf=g.AddComponent<MeshFilter>();mf.sharedMesh=filter.sharedMesh;
            var mr=g.AddComponent<MeshRenderer>();
            mr.sharedMaterials=src.sharedMaterials;
            mr.shadowCastingMode=ShadowCastingMode.Off;
            if(tint.a>0)Tint(mr,tint);

            var body=g.AddComponent<Rigidbody>();
            body.mass=style==Style.Gravity?Random.Range(.08f,.22f):Random.Range(.14f,.4f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.Discrete;
            // No gameplay colliders — cosmetic only.
            Drive(body,world,impactPoint,blastDir,style);
            live.Add(g);
            Object.Destroy(g,style==Style.Gravity?Random.Range(2.6f,3.8f):Random.Range(1.8f,3.0f));
        }

        static void Tint(MeshRenderer mr,Color tint){
            var block=new MaterialPropertyBlock();
            for(int i=0;i<mr.sharedMaterials.Length;i++){
                var mat=mr.sharedMaterials[i];
                if(!mat||!mat.HasProperty("_BaseColor"))continue;
                mr.GetPropertyBlock(block,i);
                block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),tint,.28f));
                mr.SetPropertyBlock(block,i);
            }
        }

        /// <summary>Shared by masonry shards and ArcaneFx.Fracture chunks.</summary>
        public static void Drive(Rigidbody body,Vector3 piecePos,Vector3 focus,Vector3 blastDir,Style style){
            if(!body)return;
            Vector3 flatBlast=Vector3.ProjectOnPlane(blastDir,Vector3.up);
            if(flatBlast.sqrMagnitude<.01f)flatBlast=Vector3.ProjectOnPlane(piecePos-focus,Vector3.up);
            if(flatBlast.sqrMagnitude<.01f)flatBlast=Random.onUnitSphere;flatBlast.y=0;
            flatBlast.Normalize();

            Vector3 radial=Vector3.ProjectOnPlane(piecePos-focus,Vector3.up);
            if(radial.sqrMagnitude<.01f)radial=flatBlast;
            radial.Normalize();

            switch(style){
                case Style.Explode:{
                    // Detonate outward from the hit — readable burst, not a fountain.
                    Vector3 dir=(radial*1.1f+flatBlast*.35f).normalized;
                    dir.y=Random.Range(.05f,.18f);
                    body.linearDamping=.15f;body.angularDamping=.4f;
                    body.AddForce(dir.normalized*Random.Range(5.5f,8.2f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(4f,8f),ForceMode.VelocityChange);
                    var boom=body.gameObject.AddComponent<ExplodeDebrisPush>();
                    boom.outward=dir;boom.duration=.18f;boom.strength=Random.Range(10f,16f);
                    break;
                }
                case Style.Wind:{
                    // Moderate sideways skim — stay near ground height, no loft.
                    Vector3 dir=flatBlast;
                    dir.y=Random.Range(0f,.04f);
                    body.linearDamping=.35f;body.angularDamping=.8f;
                    body.AddForce(dir*Random.Range(3.2f,4.6f),ForceMode.VelocityChange);
                    body.AddTorque(Vector3.up*Random.Range(-2f,2f)+Random.onUnitSphere*.4f,ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=flatBlast;gust.duration=Random.Range(.35f,.55f);gust.strength=Random.Range(7f,11f);
                    break;
                }
                case Style.Gravity:{
                    // Crush inward + down into finer pile — never launch away.
                    Vector3 inward=focus-piecePos;
                    if(inward.sqrMagnitude<.01f)inward=-radial;
                    inward.Normalize();
                    body.linearDamping=.6f;body.angularDamping=1.2f;
                    body.AddForce(inward*Random.Range(1.4f,2.4f)+Vector3.down*Random.Range(1.6f,2.8f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(5f,9f),ForceMode.VelocityChange);
                    var pull=body.gameObject.AddComponent<GravityDebrisPull>();
                    pull.attractor=focus;pull.duration=Random.Range(.45f,.75f);pull.strength=Random.Range(14f,22f);
                    var shrink=body.gameObject.AddComponent<GravityDebrisCrush>();
                    shrink.duration=pull.duration;shrink.endScale=Random.Range(.35f,.55f);
                    break;
                }
                case Style.Shatter:{
                    Vector3 dir=radial;dir.y=Random.Range(.02f,.12f);
                    body.linearDamping=.4f;
                    body.AddForce(dir.normalized*Random.Range(2.0f,3.2f)+Vector3.down*.6f,ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(6f,10f),ForceMode.VelocityChange);
                    break;
                }
                case Style.Wash:{
                    Vector3 dir=(flatBlast+Vector3.Cross(Vector3.up,flatBlast)*Random.Range(-.5f,.5f)).normalized;
                    dir.y=0;
                    body.linearDamping=.55f;
                    body.AddForce(dir*Random.Range(2.2f,3.4f),ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=dir;gust.duration=.3f;gust.strength=5f;
                    break;
                }
                case Style.Punch:{
                    body.linearDamping=.5f;
                    body.AddForce(flatBlast*Random.Range(1.6f,2.6f)+Vector3.down*Random.Range(2.0f,3.2f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(2f,4f),ForceMode.VelocityChange);
                    break;
                }
                default:{
                    // Soft crumble: drop in place with tiny scatter.
                    Vector3 dir=radial*.4f;dir.y=0;
                    body.linearDamping=.8f;
                    body.AddForce(dir*Random.Range(.4f,1.0f)+Vector3.down*Random.Range(1.2f,2.0f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(1f,3f),ForceMode.VelocityChange);
                    break;
                }
            }
        }

        public static IEnumerable<Transform> LostLayers(StructureView st,int previous,int next){
            if(!st||!st.HasStages)yield break;
            if(previous==0&&next>=1&&st.top)yield return st.top;
            if(previous<=1&&next>=2&&st.middle)yield return st.middle;
            if(previous<=2&&next>=3&&st.lower)yield return st.lower;
        }
    }

    /// <summary>Brief outward acceleration for fire/thunder detonations.</summary>
    public sealed class ExplodeDebrisPush : MonoBehaviour {
        public Vector3 outward;public float duration=.18f;public float strength=12f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            float w=1f-age/duration;
            body.AddForce(outward.normalized*strength*w,ForceMode.Acceleration);
        }
    }

    /// <summary>Short lateral gust so wind-broken shards keep skimming, not lofting.</summary>
    public sealed class WindDebrisDrift : MonoBehaviour {
        public Vector3 direction;public float duration=.45f;public float strength=9f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            float w=1f-age/duration;
            Vector3 v=body.linearVelocity;
            v.y*=.72f; // kill loft
            body.linearVelocity=v;
            body.AddForce(direction.normalized*strength*w,ForceMode.Acceleration);
            body.linearDamping=Mathf.Lerp(.35f,1.6f,1f-w);
        }
    }

    /// <summary>Inward acceleration for gravity-broken shards.</summary>
    public sealed class GravityDebrisPull : MonoBehaviour {
        public Vector3 attractor;public float duration=.55f;public float strength=16f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            float w=1f-age/duration;
            Vector3 to=attractor-body.position;
            body.AddForce(to.normalized*strength*w+Vector3.down*6f*w,ForceMode.Acceleration);
            // Kill any outward escape velocity.
            Vector3 v=body.linearVelocity;
            Vector3 away=Vector3.ProjectOnPlane(v,Vector3.up);
            Vector3 desired=Vector3.ProjectOnPlane(to,Vector3.up);
            if(desired.sqrMagnitude>.01f&&Vector3.Dot(away,desired)<0){
                body.linearVelocity=Vector3.Lerp(v,Vector3.Project(v,to.normalized)+Vector3.down*Mathf.Abs(v.y),w);
            }
            body.linearDamping=Mathf.Lerp(.6f,3.2f,1f-w);
        }
    }

    /// <summary>Scale crush so gravity shards read as finer rubble.</summary>
    public sealed class GravityDebrisCrush : MonoBehaviour {
        public float duration=.55f;public float endScale=.45f;
        Vector3 start;float age;
        void Awake()=>start=transform.localScale;
        void Update(){
            age+=Time.deltaTime;
            float t=Mathf.Clamp01(age/duration);
            transform.localScale=Vector3.Lerp(start,start*endScale,t*t);
            if(t>=1f)Destroy(this);
        }
    }
}
