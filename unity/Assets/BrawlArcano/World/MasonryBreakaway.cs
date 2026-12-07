using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>
    /// Elemental demolition debris. Always emits large world-space primitives with a
    /// guaranteed readable material (URP Unlit/Lit fallback) so Fit-scale FBX bugs and
    /// shared masonry materials cannot make demolition vanish into a blink.
    /// Cosmetic only — no gameplay collision.
    /// </summary>
    public static class MasonryBreakaway {
        public enum Style { Crumble, Explode, Wind, Gravity, Shatter, Wash, Punch }

        const int MaxActive=220;
        static readonly List<GameObject> live=new List<GameObject>(MaxActive);
        static Mesh shardMesh;
        static Shader debrisShader;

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

        static Shader DebrisShader(){
            if(debrisShader)return debrisShader;
            debrisShader=Shader.Find("Universal Render Pipeline/Unlit")
                ??Shader.Find("Universal Render Pipeline/Lit")
                ??Shader.Find("Unlit/Color")
                ??Shader.Find("Sprites/Default")
                ??Shader.Find("Standard");
            return debrisShader;
        }

        static Material MakeDebrisMaterial(Color tint,Style style){
            var shader=DebrisShader();
            var mat=shader?new Material(shader):new Material(Shader.Find("Hidden/InternalErrorShader"));
            mat.name="Masonry debris lit";
            mat.hideFlags=HideFlags.HideAndDontSave;
            Color stone=new Color(.55f,.46f,.38f,1f);
            Color c=tint.a>.05f?Color.Lerp(stone,tint,.62f):stone;
            if(style==Style.Explode)c=Color.Lerp(c,new Color(1f,.42f,.12f),.42f);
            else if(style==Style.Shatter)c=Color.Lerp(c,new Color(.72f,.86f,.95f),.35f);
            else if(style==Style.Gravity)c=Color.Lerp(c,new Color(.35f,.22f,.48f),.28f);
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",c);
            if(mat.HasProperty("_Color"))mat.SetColor("_Color",c);
            if(mat.HasProperty("_EmissionColor")){
                mat.EnableKeyword("_EMISSION");
                float glow=style==Style.Explode?2.4f:style==Style.Shatter?1.2f:.7f;
                mat.SetColor("_EmissionColor",c*glow);
                if(mat.HasProperty("_EmissionIntensity"))mat.SetFloat("_EmissionIntensity",glow);
            }
            return mat;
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

            int primary=style==Style.Explode?26:style==Style.Gravity?22:style==Style.Wind?16:14;
            Bounds band=new Bounds(impactPoint,Vector3.one*1.1f);
            foreach(var layer in layers){
                if(!layer)continue;
                foreach(var r in layer.GetComponentsInChildren<Renderer>(true)){
                    if(!r)continue;
                    band.Encapsulate(r.bounds);
                }
            }
            if(band.size.sqrMagnitude<.01f)band=new Bounds(impactPoint,new Vector3(1.6f,2.2f,1.6f));

            // Core burst: a few oversized pieces right on the impact so the hit reads at any FOV.
            int core=style==Style.Explode?8:5;
            for(int i=0;i<core&&live.Count<MaxActive;i++)
                SpawnPrimitive(band,impactPoint,blastDir,tint,style,i,core,corePiece:true);

            for(int i=0;i<primary&&live.Count<MaxActive;i++)
                SpawnPrimitive(band,impactPoint,blastDir,tint,style,i,primary,corePiece:false);

            // Mesh clones for silhouette variety only — never the sole readable debris.
            int meshBudget=style==Style.Explode?6:4;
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
            count=Mathf.Clamp(count,6,22);
            Bounds band=new Bounds(point,new Vector3(1.15f,1.35f,1.15f));
            foreach(var f in samples){
                if(!f)continue;
                var r=f.GetComponent<MeshRenderer>();
                if(r)band.Encapsulate(r.bounds);
            }
            for(int i=0;i<count&&live.Count<MaxActive;i++)
                SpawnPrimitive(band,point,blastDir,tint,style,i,count,corePiece:i<3);
        }

        /// <summary>World-space rubble used by ArcaneFx.Fracture so stone/basalt never depend on tiny FBX chunks.</summary>
        public static void FractureBurst(Vector3 point,Vector3 blastDir,Color tint,string element,int count){
            ChipBurst(point,blastDir,tint,element,System.Array.Empty<MeshFilter>(),count);
        }

        static void SpawnPrimitive(Bounds band,Vector3 focus,Vector3 blastDir,Color tint,Style style,int index,int total,bool corePiece){
            var g=new GameObject(corePiece?"Masonry debris core":"Masonry debris");
            Vector3 pos=band.center+new Vector3(
                (Random.value-.5f)*band.size.x*(corePiece?.35f:.9f),
                (Random.value-.1f)*band.size.y*(corePiece?.4f:.75f),
                (Random.value-.5f)*band.size.z*(corePiece?.35f:.9f));
            if(corePiece)pos=Vector3.Lerp(pos,focus,.55f);
            g.transform.SetPositionAndRotation(pos,Random.rotation);
            float edge;
            if(corePiece)edge=style==Style.Gravity?Random.Range(.32f,.55f):Random.Range(.55f,1.05f);
            else if(style==Style.Gravity)edge=Random.Range(.16f,.34f);
            else if(style==Style.Explode)edge=Random.Range(.38f,.82f);
            else edge=Random.Range(.30f,.62f);
            if(!corePiece&&total>8&&index>total/2)edge*=.72f;
            g.transform.localScale=new Vector3(edge*Random.Range(.75f,1.4f),edge*Random.Range(.55f,1.2f),edge*Random.Range(.75f,1.4f));

            var mf=g.AddComponent<MeshFilter>();mf.sharedMesh=ShardMesh();
            var mr=g.AddComponent<MeshRenderer>();
            mr.sharedMaterial=MakeDebrisMaterial(tint,style);
            mr.shadowCastingMode=ShadowCastingMode.Off;
            mr.receiveShadows=false;

            var body=g.AddComponent<Rigidbody>();
            body.mass=Mathf.Clamp(edge*1.6f,.2f,1.6f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            Drive(body,pos,focus,blastDir,style);
            live.Add(g);
            Object.Destroy(g,style==Style.Gravity?Random.Range(3.2f,4.8f):Random.Range(3.0f,4.6f));
        }

        static void SpawnMeshClone(MeshFilter filter,MeshRenderer src,Vector3 focus,Vector3 blastDir,Color tint,Style style){
            var g=Object.Instantiate(filter.gameObject);
            g.name="Masonry debris mesh";
            g.SetActive(true);
            g.transform.SetParent(null,true);
            // Guarantee world-readable size even if the source band was centimetre-scaled under Fit.
            float worldEdge=Mathf.Max(g.transform.lossyScale.x,g.transform.lossyScale.y,g.transform.lossyScale.z);
            if(worldEdge<.2f){
                float boost=.42f/Mathf.Max(worldEdge,.01f);
                g.transform.localScale*=boost;
            }else{
                float shrink=style==Style.Explode?Random.Range(.4f,.7f):Random.Range(.32f,.55f);
                g.transform.localScale=Vector3.Scale(g.transform.localScale,Vector3.one*shrink);
            }
            foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var rb in g.GetComponentsInChildren<Rigidbody>(true))Object.Destroy(rb);
            g.transform.position+=Random.insideUnitSphere*.14f;
            g.transform.rotation*=Random.rotation;
            var mr=g.GetComponent<MeshRenderer>();
            if(mr){
                mr.enabled=true;mr.shadowCastingMode=ShadowCastingMode.Off;
                // Overlay a readable emissive tint; keep original albedo underneath when possible.
                if(tint.a>0)Tint(mr,tint);
            }
            var body=g.AddComponent<Rigidbody>();
            body.mass=.4f;body.interpolation=RigidbodyInterpolation.Interpolate;
            Drive(body,g.transform.position,focus,blastDir,style);
            live.Add(g);
            Object.Destroy(g,Random.Range(2.8f,4.2f));
        }

        static void Tint(MeshRenderer mr,Color tint){
            var block=new MaterialPropertyBlock();
            for(int i=0;i<mr.sharedMaterials.Length;i++){
                var mat=mr.sharedMaterials[i];
                if(!mat)continue;
                mr.GetPropertyBlock(block,i);
                if(mat.HasProperty("_BaseColor"))
                    block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),tint,.45f));
                if(mat.HasProperty("_EmissionColor"))
                    block.SetColor("_EmissionColor",tint*.85f);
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
                    Vector3 dir=(radial*1.15f+flatBlast*.65f).normalized;
                    dir.y=Random.Range(.18f,.48f);
                    body.linearDamping=.08f;body.angularDamping=.25f;
                    body.AddForce(dir.normalized*Random.Range(10f,15.5f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(8f,14f),ForceMode.VelocityChange);
                    var boom=body.gameObject.AddComponent<ExplodeDebrisPush>();
                    boom.outward=dir;boom.duration=.34f;boom.strength=Random.Range(24f,36f);
                    break;
                }
                case Style.Wind:{
                    Vector3 dir=flatBlast;dir.y=Random.Range(0f,.08f);
                    body.linearDamping=.24f;body.angularDamping=.6f;
                    body.AddForce(dir*Random.Range(5.2f,7.4f),ForceMode.VelocityChange);
                    body.AddTorque(Vector3.up*Random.Range(-3.5f,3.5f)+Random.onUnitSphere*.7f,ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=flatBlast;gust.duration=.55f;gust.strength=Random.Range(11f,16f);
                    break;
                }
                case Style.Gravity:{
                    Vector3 inward=focus-piecePos;if(inward.sqrMagnitude<.01f)inward=-radial;inward.Normalize();
                    body.linearDamping=.45f;body.angularDamping=1f;
                    body.AddForce(inward*Random.Range(2.4f,3.8f)+Vector3.down*Random.Range(2.2f,3.6f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(7f,12f),ForceMode.VelocityChange);
                    var pull=body.gameObject.AddComponent<GravityDebrisPull>();
                    pull.attractor=focus;pull.duration=.7f;pull.strength=Random.Range(20f,32f);
                    var crush=body.gameObject.AddComponent<GravityDebrisCrush>();
                    crush.duration=pull.duration;crush.endScale=Random.Range(.22f,.4f);
                    break;
                }
                case Style.Shatter:{
                    Vector3 dir=radial;dir.y=Random.Range(.06f,.2f);
                    body.linearDamping=.28f;
                    body.AddForce(dir.normalized*Random.Range(3.6f,5.4f)+Vector3.down*.35f,ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(8f,14f),ForceMode.VelocityChange);
                    break;
                }
                case Style.Wash:{
                    Vector3 dir=(flatBlast+Vector3.Cross(Vector3.up,flatBlast)*Random.Range(-.65f,.65f)).normalized;dir.y=0;
                    body.linearDamping=.42f;
                    body.AddForce(dir*Random.Range(3.2f,4.8f),ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=dir;gust.duration=.4f;gust.strength=8.5f;
                    break;
                }
                case Style.Punch:{
                    body.linearDamping=.38f;
                    body.AddForce(flatBlast*Random.Range(2.6f,4.2f)+Vector3.down*Random.Range(3.0f,4.6f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(3f,6.5f),ForceMode.VelocityChange);
                    break;
                }
                default:{
                    Vector3 dir=radial*.55f;dir.y=0;
                    body.linearDamping=.62f;
                    body.AddForce(dir*Random.Range(.8f,1.8f)+Vector3.down*Random.Range(1.8f,2.8f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(2.5f,5f),ForceMode.VelocityChange);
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

        /// <summary>Keep a lost band visible briefly so peel reads before PresentStage hides it.</summary>
        public static void HoldThenHide(Transform layer,float delay=.16f){
            if(!layer)return;
            var hold=layer.gameObject.GetComponent<MasonryStageHold>()??layer.gameObject.AddComponent<MasonryStageHold>();
            hold.Arm(delay);
        }
    }

    /// <summary>Prevents immediate deactivate of a lost Damage* band for a few frames.</summary>
    public sealed class MasonryStageHold : MonoBehaviour {
        float until;
        StructureView owner;
        public bool Holding=>enabled&&Time.unscaledTime<until;
        public void Arm(float delay){
            until=Time.unscaledTime+Mathf.Max(.05f,delay);
            owner=GetComponentInParent<StructureView>();
            enabled=true;gameObject.SetActive(true);
        }
        void Update(){
            if(Time.unscaledTime>=until){
                enabled=false;
                gameObject.SetActive(false);
                if(owner)owner.RefreshPresentation();
                Destroy(this);
            }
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
