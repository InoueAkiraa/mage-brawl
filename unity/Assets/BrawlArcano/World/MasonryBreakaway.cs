using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>
    /// Elemental demolition debris. Primary pieces are large, readable world-space
    /// rock primitives tinted from the source masonry (so Fit-scale FBX bugs cannot
    /// make them vanish). Optional mesh clones add silhouette variety.
    /// Cosmetic only — no gameplay collision.
    /// </summary>
    public static class MasonryBreakaway {
        public enum Style { Crumble, Explode, Wind, Gravity, Shatter, Wash, Punch }

        const int MaxActive=160;
        static readonly List<GameObject> live=new List<GameObject>(MaxActive);
        static Mesh shardMesh;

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

        public static int LiveCount{get{live.RemoveAll(g=>!g);return live.Count;}}

        static Mesh ShardMesh(){
            if(shardMesh)return shardMesh;
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);
            shardMesh=Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(cube);
            return shardMesh;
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

            // Always emit a dense, readable burst at the impact — this is the demolition
            // the player must see even if FBX stage meshes are awkward to clone.
            int primary=style==Style.Explode?18:style==Style.Gravity?20:style==Style.Wind?12:10;
            Bounds band=new Bounds(impactPoint,Vector3.one*.8f);
            Material[] mats=null;
            foreach(var layer in layers){
                if(!layer)continue;
                foreach(var r in layer.GetComponentsInChildren<Renderer>(true)){
                    if(!r)continue;
                    band.Encapsulate(r.bounds);
                    if(mats==null&&r.sharedMaterials!=null&&r.sharedMaterials.Length>0)mats=r.sharedMaterials;
                }
            }
            if(band.size.sqrMagnitude<.01f)band=new Bounds(impactPoint,new Vector3(1.2f,1.6f,1.2f));
            for(int i=0;i<primary&&live.Count<MaxActive;i++)
                SpawnPrimitive(band,impactPoint,blastDir,tint,style,mats,i,primary);

            // Extra mesh clones when the band has usable MeshFilters (silhouettes).
            int meshBudget=style==Style.Explode?8:6;
            foreach(var layer in layers){
                if(!layer||meshBudget<=0)continue;
                foreach(var filter in layer.GetComponentsInChildren<MeshFilter>(true)){
                    if(meshBudget<=0||live.Count>=MaxActive)break;
                    if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount<3)continue;
                    var src=filter.GetComponent<MeshRenderer>();
                    if(!src)continue;
                    SpawnMeshClone(filter,src,impactPoint,blastDir,tint,style);
                    meshBudget--;
                }
            }
        }

        public static void ChipBurst(Vector3 point,Vector3 blastDir,Color tint,string element,IEnumerable<MeshFilter> samples,int count){
            live.RemoveAll(g=>!g);
            var style=StyleFor(element);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir=Vector3.ProjectOnPlane(blastDir,Vector3.up);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir.Normalize();
            count=Mathf.Clamp(count,4,16);
            Bounds band=new Bounds(point,new Vector3(.9f,1.1f,.9f));
            Material[] mats=null;
            foreach(var f in samples){
                if(!f)continue;
                var r=f.GetComponent<MeshRenderer>();
                if(r){band.Encapsulate(r.bounds);if(mats==null)mats=r.sharedMaterials;}
            }
            for(int i=0;i<count&&live.Count<MaxActive;i++)
                SpawnPrimitive(band,point,blastDir,tint,style,mats,i,count);
        }

        static void SpawnPrimitive(Bounds band,Vector3 focus,Vector3 blastDir,Color tint,Style style,Material[] mats,int index,int total){
            var g=new GameObject("Masonry debris");
            Vector3 pos=band.center+new Vector3(
                (Random.value-.5f)*band.size.x*.85f,
                (Random.value-.15f)*band.size.y*.7f,
                (Random.value-.5f)*band.size.z*.85f);
            g.transform.SetPositionAndRotation(pos,Random.rotation);
            float edge=style==Style.Gravity?Random.Range(.18f,.38f)
                :style==Style.Explode?Random.Range(.28f,.62f)
                :Random.Range(.22f,.48f);
            if(total>8&&index>total/2)edge*=.7f;
            g.transform.localScale=new Vector3(edge*Random.Range(.7f,1.35f),edge*Random.Range(.55f,1.15f),edge*Random.Range(.7f,1.35f));

            var mf=g.AddComponent<MeshFilter>();mf.sharedMesh=ShardMesh();
            var mr=g.AddComponent<MeshRenderer>();
            if(mats!=null&&mats.Length>0&&mats[0])mr.sharedMaterials=mats;
            else{
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor",tint.a>0?Color.Lerp(new Color(.45f,.38f,.32f),tint,.45f):new Color(.45f,.38f,.32f));
                mr.sharedMaterial=mat;
            }
            mr.shadowCastingMode=ShadowCastingMode.Off;
            if(tint.a>0)Tint(mr,tint);

            var body=g.AddComponent<Rigidbody>();
            body.mass=Mathf.Clamp(edge*1.4f,.15f,1.2f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            Drive(body,pos,focus,blastDir,style);
            live.Add(g);
            Object.Destroy(g,style==Style.Gravity?Random.Range(2.8f,4.2f):Random.Range(2.4f,3.8f));
        }

        static void SpawnMeshClone(MeshFilter filter,MeshRenderer src,Vector3 focus,Vector3 blastDir,Color tint,Style style){
            var g=Object.Instantiate(filter.gameObject);
            g.name="Masonry debris mesh";
            g.SetActive(true);
            g.transform.SetParent(null,true);
            foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var rb in g.GetComponentsInChildren<Rigidbody>(true))Object.Destroy(rb);
            float shrink=style==Style.Explode?Random.Range(.35f,.6f):Random.Range(.28f,.5f);
            g.transform.localScale=Vector3.Scale(g.transform.localScale,Vector3.one*shrink);
            g.transform.position+=Random.insideUnitSphere*.12f;
            g.transform.rotation*=Random.rotation;
            var mr=g.GetComponent<MeshRenderer>();
            if(mr){mr.enabled=true;mr.shadowCastingMode=ShadowCastingMode.Off;if(tint.a>0)Tint(mr,tint);}
            var body=g.AddComponent<Rigidbody>();
            body.mass=.35f;body.interpolation=RigidbodyInterpolation.Interpolate;
            Drive(body,g.transform.position,focus,blastDir,style);
            live.Add(g);
            Object.Destroy(g,Random.Range(2.2f,3.6f));
        }

        static void Tint(MeshRenderer mr,Color tint){
            var block=new MaterialPropertyBlock();
            for(int i=0;i<mr.sharedMaterials.Length;i++){
                var mat=mr.sharedMaterials[i];
                if(!mat)continue;
                mr.GetPropertyBlock(block,i);
                if(mat.HasProperty("_BaseColor"))
                    block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),tint,.4f));
                if(mat.HasProperty("_EmissionColor"))
                    block.SetColor("_EmissionColor",tint*.55f);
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
                    Vector3 dir=(radial*1.2f+flatBlast*.5f).normalized;
                    dir.y=Random.Range(.12f,.38f);
                    body.linearDamping=.1f;body.angularDamping=.3f;
                    body.AddForce(dir.normalized*Random.Range(8f,12.5f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(6f,12f),ForceMode.VelocityChange);
                    var boom=body.gameObject.AddComponent<ExplodeDebrisPush>();
                    boom.outward=dir;boom.duration=.28f;boom.strength=Random.Range(18f,28f);
                    break;
                }
                case Style.Wind:{
                    Vector3 dir=flatBlast;dir.y=Random.Range(0f,.06f);
                    body.linearDamping=.28f;body.angularDamping=.65f;
                    body.AddForce(dir*Random.Range(4.2f,6.2f),ForceMode.VelocityChange);
                    body.AddTorque(Vector3.up*Random.Range(-3f,3f)+Random.onUnitSphere*.6f,ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=flatBlast;gust.duration=.5f;gust.strength=Random.Range(9f,14f);
                    break;
                }
                case Style.Gravity:{
                    Vector3 inward=focus-piecePos;if(inward.sqrMagnitude<.01f)inward=-radial;inward.Normalize();
                    body.linearDamping=.5f;body.angularDamping=1f;
                    body.AddForce(inward*Random.Range(2f,3.4f)+Vector3.down*Random.Range(2f,3.4f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(6f,11f),ForceMode.VelocityChange);
                    var pull=body.gameObject.AddComponent<GravityDebrisPull>();
                    pull.attractor=focus;pull.duration=.65f;pull.strength=Random.Range(18f,28f);
                    var crush=body.gameObject.AddComponent<GravityDebrisCrush>();
                    crush.duration=pull.duration;crush.endScale=Random.Range(.28f,.48f);
                    break;
                }
                case Style.Shatter:{
                    Vector3 dir=radial;dir.y=Random.Range(.04f,.16f);
                    body.linearDamping=.32f;
                    body.AddForce(dir.normalized*Random.Range(3f,4.6f)+Vector3.down*.4f,ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(7f,12f),ForceMode.VelocityChange);
                    break;
                }
                case Style.Wash:{
                    Vector3 dir=(flatBlast+Vector3.Cross(Vector3.up,flatBlast)*Random.Range(-.6f,.6f)).normalized;dir.y=0;
                    body.linearDamping=.48f;
                    body.AddForce(dir*Random.Range(2.8f,4.2f),ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=dir;gust.duration=.35f;gust.strength=7f;
                    break;
                }
                case Style.Punch:{
                    body.linearDamping=.42f;
                    body.AddForce(flatBlast*Random.Range(2.2f,3.6f)+Vector3.down*Random.Range(2.6f,4f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(2.5f,5.5f),ForceMode.VelocityChange);
                    break;
                }
                default:{
                    Vector3 dir=radial*.5f;dir.y=0;
                    body.linearDamping=.7f;
                    body.AddForce(dir*Random.Range(.6f,1.4f)+Vector3.down*Random.Range(1.6f,2.6f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(2f,4f),ForceMode.VelocityChange);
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
        public Vector3 outward;public float duration=.28f;public float strength=22f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            body.AddForce(outward.normalized*strength*(1f-age/duration),ForceMode.Acceleration);
        }
    }

    public sealed class WindDebrisDrift : MonoBehaviour {
        public Vector3 direction;public float duration=.5f;public float strength=11f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            float w=1f-age/duration;
            Vector3 v=body.linearVelocity;v.y*=.68f;body.linearVelocity=v;
            body.AddForce(direction.normalized*strength*w,ForceMode.Acceleration);
            body.linearDamping=Mathf.Lerp(.28f,1.8f,1f-w);
        }
    }

    public sealed class GravityDebrisPull : MonoBehaviour {
        public Vector3 attractor;public float duration=.65f;public float strength=22f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age>=duration){Destroy(this);return;}
            float w=1f-age/duration;
            Vector3 to=attractor-body.position;
            body.AddForce(to.normalized*strength*w+Vector3.down*8f*w,ForceMode.Acceleration);
            Vector3 v=body.linearVelocity;
            Vector3 away=Vector3.ProjectOnPlane(v,Vector3.up);
            Vector3 desired=Vector3.ProjectOnPlane(to,Vector3.up);
            if(desired.sqrMagnitude>.01f&&Vector3.Dot(away,desired)<0)
                body.linearVelocity=Vector3.Lerp(v,Vector3.Project(v,to.normalized)+Vector3.down*Mathf.Abs(v.y),w);
            body.linearDamping=Mathf.Lerp(.5f,3.5f,1f-w);
        }
    }

    public sealed class GravityDebrisCrush : MonoBehaviour {
        public float duration=.65f;public float endScale=.35f;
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
