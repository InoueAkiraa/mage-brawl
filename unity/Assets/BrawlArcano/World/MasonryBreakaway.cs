using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>
    /// Per-element masonry breakaway. Lost Damage* bands seed world-scaled
    /// debris clones (never absolute centimetre scales that vanish on Fit FBX):
    /// fire/thunder explode, wind skims, gravity crushes into finer shards.
    /// Debris is cosmetic — no gameplay collision.
    /// </summary>
    public static class MasonryBreakaway {
        public enum Style { Crumble, Explode, Wind, Gravity, Shatter, Wash, Punch }

        const int MaxActive=140;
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

        public static void DetachLayers(Transform root,IEnumerable<Transform> layers,Vector3 blastDir,Color tint,string element="",Vector3 impactPoint=default){
            if(!root)return;
            live.RemoveAll(g=>!g);
            var style=StyleFor(element);
            if(impactPoint==default)impactPoint=root.position+Vector3.up*.55f;
            if(blastDir.sqrMagnitude<.01f)blastDir=root.right+root.forward;
            blastDir=Vector3.ProjectOnPlane(blastDir,Vector3.up);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir.Normalize();

            int budget=style==Style.Gravity?32:style==Style.Explode?24:style==Style.Wind?16:14;
            foreach(var layer in layers){
                if(!layer)continue;
                // Prefer leaf mesh pieces under the band; fall back to any MeshFilter.
                var filters=layer.GetComponentsInChildren<MeshFilter>(true);
                if(filters.Length==0)continue;
                foreach(var filter in filters){
                    if(budget<=0||live.Count>=MaxActive)return;
                    if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount<3)continue;
                    var src=filter.GetComponent<MeshRenderer>();
                    if(!src||!src.enabled)continue;
                    int n=ShardsFor(style,filter);
                    for(int i=0;i<n&&budget>0&&live.Count<MaxActive;i++){
                        SpawnShard(filter,src,impactPoint,blastDir,tint,style,i,n);
                        budget--;
                    }
                }
            }
        }

        /// <summary>Surface chips on a hit that did not yet drop a damage band.</summary>
        public static void ChipBurst(Vector3 point,Vector3 blastDir,Color tint,string element,IEnumerable<MeshFilter> samples,int count){
            live.RemoveAll(g=>!g);
            var style=StyleFor(element);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir=Vector3.ProjectOnPlane(blastDir,Vector3.up);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir.Normalize();
            var list=new List<MeshFilter>();
            foreach(var f in samples)if(f&&f.sharedMesh&&f.GetComponent<MeshRenderer>())list.Add(f);
            if(list.Count==0)return;
            count=Mathf.Clamp(count,2,12);
            for(int i=0;i<count&&live.Count<MaxActive;i++){
                var filter=list[i%list.Count];
                var src=filter.GetComponent<MeshRenderer>();
                SpawnShard(filter,src,point,blastDir,tint,style,i,count);
            }
        }

        static int ShardsFor(Style style,MeshFilter filter){
            float worldSize=Vector3.Scale(filter.sharedMesh.bounds.size,Abs(filter.transform.lossyScale)).magnitude;
            int baseCount=Mathf.Clamp(Mathf.RoundToInt(worldSize*.9f),1,5);
            switch(style){
                case Style.Gravity: return baseCount+2;
                case Style.Explode: return Mathf.Max(2,baseCount+1);
                case Style.Shatter: return baseCount+1;
                default: return baseCount;
            }
        }

        static Vector3 Abs(Vector3 v)=>new Vector3(Mathf.Abs(v.x),Mathf.Abs(v.y),Mathf.Abs(v.z));

        static void SpawnShard(MeshFilter filter,MeshRenderer src,Vector3 impactPoint,Vector3 blastDir,Color tint,Style style,int index,int total){
            // Instantiate the real fitted piece so world scale matches the arena
            // masonry — absolute centimetre scales made debris invisible.
            var g=Object.Instantiate(filter.gameObject);
            g.name="Masonry debris";
            g.SetActive(true);
            g.transform.SetParent(null,true);
            foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var rb in g.GetComponentsInChildren<Rigidbody>(true))Object.Destroy(rb);

            float shrink=style==Style.Gravity?Random.Range(.22f,.42f)
                :style==Style.Explode?Random.Range(.45f,.78f)
                :style==Style.Shatter?Random.Range(.35f,.6f)
                :style==Style.Wind?Random.Range(.4f,.7f)
                :Random.Range(.38f,.65f);
            if(total>1)shrink*=Random.Range(.55f,.9f);
            g.transform.localScale=Vector3.Scale(g.transform.localScale,Vector3.one*shrink);
            Vector3 jitter=Random.insideUnitSphere*(style==Style.Gravity?.1f:.18f);
            jitter.y=Mathf.Abs(jitter.y)*.35f;
            g.transform.position+=jitter;
            g.transform.rotation*=Random.rotation;

            var mr=g.GetComponent<MeshRenderer>();
            if(mr){mr.enabled=true;mr.shadowCastingMode=ShadowCastingMode.Off;if(tint.a>0)Tint(mr,tint);}

            var body=g.AddComponent<Rigidbody>();
            float worldMag=Abs(filter.transform.lossyScale).magnitude;
            body.mass=Mathf.Clamp(.2f+worldMag*shrink*.15f,.12f,1.4f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.Discrete;
            Drive(body,g.transform.position,impactPoint,blastDir,style);
            live.Add(g);
            Object.Destroy(g,style==Style.Gravity?Random.Range(2.8f,4.0f):Random.Range(2.2f,3.6f));
        }

        static void Tint(MeshRenderer mr,Color tint){
            var block=new MaterialPropertyBlock();
            for(int i=0;i<mr.sharedMaterials.Length;i++){
                var mat=mr.sharedMaterials[i];
                if(!mat||!mat.HasProperty("_BaseColor"))continue;
                mr.GetPropertyBlock(block,i);
                block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),tint,.32f));
                if(mat.HasProperty("_EmissionColor"))block.SetColor("_EmissionColor",tint*.45f);
                mr.SetPropertyBlock(block,i);
            }
        }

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
                    Vector3 dir=(radial*1.15f+flatBlast*.45f).normalized;
                    dir.y=Random.Range(.08f,.28f);
                    body.linearDamping=.12f;body.angularDamping=.35f;
                    body.AddForce(dir.normalized*Random.Range(6.5f,10f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(5f,10f),ForceMode.VelocityChange);
                    var boom=body.gameObject.AddComponent<ExplodeDebrisPush>();
                    boom.outward=dir;boom.duration=.22f;boom.strength=Random.Range(14f,22f);
                    break;
                }
                case Style.Wind:{
                    Vector3 dir=flatBlast;dir.y=Random.Range(0f,.05f);
                    body.linearDamping=.3f;body.angularDamping=.7f;
                    body.AddForce(dir*Random.Range(3.6f,5.2f),ForceMode.VelocityChange);
                    body.AddTorque(Vector3.up*Random.Range(-2.5f,2.5f)+Random.onUnitSphere*.5f,ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=flatBlast;gust.duration=Random.Range(.4f,.6f);gust.strength=Random.Range(8f,12f);
                    break;
                }
                case Style.Gravity:{
                    Vector3 inward=focus-piecePos;
                    if(inward.sqrMagnitude<.01f)inward=-radial;
                    inward.Normalize();
                    body.linearDamping=.55f;body.angularDamping=1.1f;
                    body.AddForce(inward*Random.Range(1.6f,2.8f)+Vector3.down*Random.Range(1.8f,3.0f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(5f,9f),ForceMode.VelocityChange);
                    var pull=body.gameObject.AddComponent<GravityDebrisPull>();
                    pull.attractor=focus;pull.duration=Random.Range(.5f,.8f);pull.strength=Random.Range(16f,24f);
                    var crush=body.gameObject.AddComponent<GravityDebrisCrush>();
                    crush.duration=pull.duration;crush.endScale=Random.Range(.3f,.5f);
                    break;
                }
                case Style.Shatter:{
                    Vector3 dir=radial;dir.y=Random.Range(.02f,.14f);
                    body.linearDamping=.35f;
                    body.AddForce(dir.normalized*Random.Range(2.4f,3.8f)+Vector3.down*.5f,ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(6f,11f),ForceMode.VelocityChange);
                    break;
                }
                case Style.Wash:{
                    Vector3 dir=(flatBlast+Vector3.Cross(Vector3.up,flatBlast)*Random.Range(-.55f,.55f)).normalized;
                    dir.y=0;
                    body.linearDamping=.5f;
                    body.AddForce(dir*Random.Range(2.4f,3.8f),ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=dir;gust.duration=.32f;gust.strength=6f;
                    break;
                }
                case Style.Punch:{
                    body.linearDamping=.45f;
                    body.AddForce(flatBlast*Random.Range(1.8f,3.0f)+Vector3.down*Random.Range(2.2f,3.6f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(2f,5f),ForceMode.VelocityChange);
                    break;
                }
                default:{
                    Vector3 dir=radial*.45f;dir.y=0;
                    body.linearDamping=.75f;
                    body.AddForce(dir*Random.Range(.5f,1.2f)+Vector3.down*Random.Range(1.4f,2.2f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(1.5f,3.5f),ForceMode.VelocityChange);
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

        public static IEnumerable<MeshFilter> LiveMeshes(StructureView st){
            if(!st||!st.visual)yield break;
            Transform band=st.DamageStage==0&&st.top?st.top:st.DamageStage<=1&&st.middle?st.middle:st.lower?st.lower:st.visual;
            if(!band)band=st.visual;
            foreach(var f in band.GetComponentsInChildren<MeshFilter>(true))
                if(f&&f.gameObject.activeInHierarchy&&f.sharedMesh)yield return f;
        }
    }

    public sealed class ExplodeDebrisPush : MonoBehaviour {
        public Vector3 outward;public float duration=.22f;public float strength=16f;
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

    public sealed class WindDebrisDrift : MonoBehaviour {
        public Vector3 direction;public float duration=.45f;public float strength=9f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            float w=1f-age/duration;
            Vector3 v=body.linearVelocity;v.y*=.7f;body.linearVelocity=v;
            body.AddForce(direction.normalized*strength*w,ForceMode.Acceleration);
            body.linearDamping=Mathf.Lerp(.3f,1.7f,1f-w);
        }
    }

    public sealed class GravityDebrisPull : MonoBehaviour {
        public Vector3 attractor;public float duration=.55f;public float strength=18f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            float w=1f-age/duration;
            Vector3 to=attractor-body.position;
            body.AddForce(to.normalized*strength*w+Vector3.down*7f*w,ForceMode.Acceleration);
            Vector3 v=body.linearVelocity;
            Vector3 away=Vector3.ProjectOnPlane(v,Vector3.up);
            Vector3 desired=Vector3.ProjectOnPlane(to,Vector3.up);
            if(desired.sqrMagnitude>.01f&&Vector3.Dot(away,desired)<0)
                body.linearVelocity=Vector3.Lerp(v,Vector3.Project(v,to.normalized)+Vector3.down*Mathf.Abs(v.y),w);
            body.linearDamping=Mathf.Lerp(.55f,3.4f,1f-w);
        }
    }

    public sealed class GravityDebrisCrush : MonoBehaviour {
        public float duration=.55f;public float endScale=.4f;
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
