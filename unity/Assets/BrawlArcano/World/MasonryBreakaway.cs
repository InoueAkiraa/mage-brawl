using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>
    /// When a Damage* band is lost, every triangle of that band becomes a flying mesh
    /// shard (same materials). The intact band renderers are disabled only after the
    /// shards exist, so the player sees the part break apart — not vanish as a slab.
    /// Cosmetic only — no gameplay collision.
    /// </summary>
    public static class MasonryBreakaway {
        public enum Style { Crumble, Explode, Wind, Gravity, Shatter, Wash, Punch }

        const int MaxActive=280;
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
            debrisShader=Shader.Find("Universal Render Pipeline/Lit")
                ??Shader.Find("Universal Render Pipeline/Unlit")
                ??Shader.Find("Standard");
            return debrisShader;
        }

        static Material MakeFallbackMaterial(Color tint,Style style){
            var shader=DebrisShader();
            var mat=shader?new Material(shader):new Material(Shader.Find("Hidden/InternalErrorShader"));
            mat.name="Masonry fallback shard";
            mat.hideFlags=HideFlags.HideAndDontSave;
            Color stone=new Color(.52f,.44f,.36f,1f);
            Color c=tint.a>.05f?Color.Lerp(stone,tint,.35f):stone;
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",c);
            if(mat.HasProperty("_Color"))mat.SetColor("_Color",c);
            return mat;
        }

        /// <summary>
        /// Detach a lost Damage* band. Prefers Blender-authored Block_* ashlar children
        /// (citadel construction sheet). Falls back to triangle shatter for older FBX.
        /// </summary>
        public static void DetachLayers(Transform root,IEnumerable<Transform> layers,Vector3 blastDir,Color tint,string element="",Vector3 impactPoint=default){
            if(!root)return;
            live.RemoveAll(g=>!g);
            var style=StyleFor(element);
            if(impactPoint==default)impactPoint=root.position+Vector3.up*.55f;
            if(blastDir.sqrMagnitude<.01f)blastDir=root.right+root.forward;
            blastDir=Vector3.ProjectOnPlane(blastDir,Vector3.up);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir.Normalize();

            int before=live.Count;
            foreach(var layer in layers){
                if(!layer)continue;
                var blocks=AuthoredBlocks(layer);
                if(blocks.Count>=3){
                    // Construction-sheet path: each ashlar flies as itself.
                    foreach(var filter in blocks){
                        if(live.Count>=MaxActive)CullOldest(8);
                        var src=filter.GetComponent<MeshRenderer>();
                        if(!src||!filter.sharedMesh)continue;
                        if(style==Style.Gravity||style==Style.Shatter){
                            // Finer rubble: subdivide the authored stone, then hide it.
                            ShatterMesh(filter,src,impactPoint,blastDir,tint,style,3,3,3,
                                nearOnly:false,nearPoint:impactPoint,nearRadius:999f,
                                maxPieces:12,softLaunch:true,disableSource:true);
                        }else{
                            LaunchAuthoredBlock(filter,src,impactPoint,blastDir,tint,style);
                        }
                    }
                }else{
                    int div=style==Style.Gravity?5:style==Style.Explode||style==Style.Shatter?4:3;
                    foreach(var filter in layer.GetComponentsInChildren<MeshFilter>(true)){
                        if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount<3)continue;
                        var src=filter.GetComponent<MeshRenderer>();
                        if(!src)continue;
                        ShatterMesh(filter,src,impactPoint,blastDir,tint,style,div,div,div,
                            nearOnly:false,nearPoint:impactPoint,nearRadius:999f,
                            maxPieces:96,softLaunch:true,disableSource:true);
                    }
                }
                foreach(var r in layer.GetComponentsInChildren<Renderer>(true))
                    if(r)r.enabled=false;
            }

            if(live.Count<=before){
                Bounds band=new Bounds(impactPoint,new Vector3(1.2f,1.8f,1.2f));
                foreach(var layer in layers){
                    if(!layer)continue;
                    foreach(var r in layer.GetComponentsInChildren<Renderer>(true))
                        if(r)band.Encapsulate(r.bounds);
                }
                int fill=style==Style.Gravity?16:12;
                for(int i=0;i<fill&&live.Count<MaxActive;i++)
                    SpawnPrimitive(band,impactPoint,blastDir,tint,style,i,fill,softLaunch:true);
            }
        }

        static List<MeshFilter> AuthoredBlocks(Transform layer){
            var list=new List<MeshFilter>();
            foreach(var filter in layer.GetComponentsInChildren<MeshFilter>(true)){
                if(!filter||!filter.sharedMesh)continue;
                // Skip the stage mesh itself when it is a legacy joined FBX.
                if(filter.transform==layer)continue;
                if(filter.name.StartsWith("Block_",System.StringComparison.Ordinal)||filter.transform.parent==layer)
                    list.Add(filter);
            }
            return list;
        }

        static void LaunchAuthoredBlock(MeshFilter filter,MeshRenderer src,Vector3 focus,Vector3 blastDir,Color tint,Style style){
            var g=Object.Instantiate(filter.gameObject);
            g.name="Masonry ashlar";
            g.SetActive(true);
            g.transform.SetParent(null,true);
            foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;
            foreach(var rb in g.GetComponentsInChildren<Rigidbody>(true))Object.Destroy(rb);
            var mr=g.GetComponent<MeshRenderer>();
            if(mr){mr.enabled=true;mr.shadowCastingMode=ShadowCastingMode.Off;if(tint.a>.05f)Tint(mr,tint,.16f);}
            float extent=0f;
            if(mr){var b=mr.bounds;extent=Mathf.Max(b.extents.x,b.extents.y,b.extents.z);}
            var body=g.AddComponent<Rigidbody>();
            body.mass=Mathf.Clamp(extent*2.4f,.18f,2.8f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            body.isKinematic=true;
            var launch=g.AddComponent<MasonryShardLaunch>();
            launch.focus=focus;launch.blastDir=blastDir;launch.style=style;
            launch.delay=Random.Range(.07f,.14f);
            src.enabled=false;
            live.Add(g);
            Object.Destroy(g,style==Style.Explode?Random.Range(3.2f,4.6f):Random.Range(3.0f,4.4f));
        }

        /// <summary>Break small shards off the still-standing masonry near the hit.</summary>
        public static void ChipBurst(Vector3 point,Vector3 blastDir,Color tint,string element,IEnumerable<MeshFilter> samples,int count){
            live.RemoveAll(g=>!g);
            var style=StyleFor(element);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir=Vector3.ProjectOnPlane(blastDir,Vector3.up);
            if(blastDir.sqrMagnitude<.01f)blastDir=Vector3.forward;
            blastDir.Normalize();
            count=Mathf.Clamp(count,3,12);

            var list=new List<MeshFilter>();
            if(samples!=null)foreach(var f in samples)if(f&&f.sharedMesh&&f.GetComponent<MeshRenderer>()&&f.GetComponent<MeshRenderer>().enabled)list.Add(f);
            int before=live.Count;
            // Prefer knocking a few nearby authored ashlar blocks so chips look like masonry.
            var authored=list.FindAll(f=>f.name.StartsWith("Block_",System.StringComparison.Ordinal));
            if(authored.Count>0){
                authored.Sort((a,b)=>(a.transform.position-point).sqrMagnitude.CompareTo((b.transform.position-point).sqrMagnitude));
                float radius=style==Style.Explode?1.7f:1.2f;float r2=radius*radius;
                int budget=Mathf.Min(count,style==Style.Gravity?6:4);
                for(int i=0;i<authored.Count&&budget>0&&live.Count<MaxActive;i++){
                    var filter=authored[i];
                    if((filter.transform.position-point).sqrMagnitude>r2)continue;
                    var src=filter.GetComponent<MeshRenderer>();
                    if(style==Style.Gravity||style==Style.Shatter){
                        budget-=ShatterMesh(filter,src,point,blastDir,tint,style,2,2,2,
                            nearOnly:false,nearPoint:point,nearRadius:999f,
                            maxPieces:6,softLaunch:false,disableSource:true);
                    }else{
                        LaunchAuthoredBlock(filter,src,point,blastDir,tint,style);
                        budget--;
                    }
                }
            }else if(list.Count>0){
                int div=style==Style.Gravity?4:3;
                float radius=style==Style.Explode?1.5f:1.1f;
                int budget=count;
                for(int i=0;i<list.Count&&budget>0&&live.Count<MaxActive;i++){
                    var filter=list[i%list.Count];
                    var src=filter.GetComponent<MeshRenderer>();
                    int spawned=ShatterMesh(filter,src,point,blastDir,tint,style,div,div,div,
                        nearOnly:true,nearPoint:point,nearRadius:radius,
                        maxPieces:Mathf.Min(budget,8),softLaunch:false,disableSource:false);
                    budget-=spawned;
                }
            }
            if(live.Count<=before){
                Bounds band=new Bounds(point,new Vector3(.9f,1.1f,.9f));
                for(int i=0;i<count&&live.Count<MaxActive;i++)
                    SpawnPrimitive(band,point,blastDir,tint,style,i,count,softLaunch:false);
            }
        }

        public static void FractureBurst(Vector3 point,Vector3 blastDir,Color tint,string element,int count){
            ChipBurst(point,blastDir,tint,element,System.Array.Empty<MeshFilter>(),Mathf.Min(count,6));
        }

        /// <summary>
        /// Split a mesh into spatial triangle shards.
        /// For full-band breaks, every non-empty cell is emitted (overflow cells merge into
        /// existing pieces) so geometry never silently disappears with PresentStage.
        /// </summary>
        static int ShatterMesh(MeshFilter filter,MeshRenderer src,Vector3 focus,Vector3 blastDir,Color tint,Style style,
            int divX,int divY,int divZ,bool nearOnly,Vector3 nearPoint,float nearRadius,
            int maxPieces,bool softLaunch,bool disableSource){
            var mesh=filter.sharedMesh;
            if(!mesh||mesh.vertexCount<3)return 0;
            divX=Mathf.Clamp(divX,2,6);divY=Mathf.Clamp(divY,2,6);divZ=Mathf.Clamp(divZ,2,6);

            var localVerts=mesh.vertices;
            var tris=mesh.triangles;
            var norms=mesh.normals;
            var uvs=mesh.uv;
            bool hasNorms=norms!=null&&norms.Length==localVerts.Length;
            bool hasUv=uvs!=null&&uvs.Length==localVerts.Length;
            var matrix=filter.transform.localToWorldMatrix;
            Bounds local=mesh.bounds;
            Vector3 size=local.size;
            if(size.x<.001f)size.x=.001f;if(size.y<.001f)size.y=.001f;if(size.z<.001f)size.z=.001f;

            int cells=divX*divY*divZ;
            var buckets=new List<int>[cells];
            for(int i=0;i<cells;i++)buckets[i]=new List<int>(8);

            float nearSq=nearRadius*nearRadius;
            for(int t=0;t+2<tris.Length;t+=3){
                int i0=tris[t],i1=tris[t+1],i2=tris[t+2];
                if(i0>=localVerts.Length||i1>=localVerts.Length||i2>=localVerts.Length)continue;
                Vector3 c=(localVerts[i0]+localVerts[i1]+localVerts[i2])*(1f/3f);
                Vector3 world=matrix.MultiplyPoint3x4(c);
                if(nearOnly&&(world-nearPoint).sqrMagnitude>nearSq)continue;
                Vector3 n=c-local.min;
                int ix=Mathf.Clamp(Mathf.FloorToInt(n.x/size.x*divX),0,divX-1);
                int iy=Mathf.Clamp(Mathf.FloorToInt(n.y/size.y*divY),0,divY-1);
                int iz=Mathf.Clamp(Mathf.FloorToInt(n.z/size.z*divZ),0,divZ-1);
                buckets[ix+iy*divX+iz*divX*divY].Add(t);
            }

            var order=new List<int>(cells);
            for(int i=0;i<cells;i++)if(buckets[i].Count>0)order.Add(i);
            if(order.Count==0)return 0;

            // Prefer impact-side cells first for readability, but never drop the rest.
            order.Sort((a,b)=>{
                Vector3 ca=CellWorldCenter(a,divX,divY,divZ,local,matrix);
                Vector3 cb=CellWorldCenter(b,divX,divY,divZ,local,matrix);
                return (ca-focus).sqrMagnitude.CompareTo((cb-focus).sqrMagnitude);
            });

            // Cap piece count by merging farthest cells into their nearest kept neighbour.
            if(order.Count>maxPieces){
                for(int i=maxPieces;i<order.Count;i++){
                    int from=order[i];
                    int into=order[i%maxPieces];
                    buckets[into].AddRange(buckets[from]);
                    buckets[from].Clear();
                }
                order.RemoveRange(maxPieces,order.Count-maxPieces);
            }

            int spawned=0;
            var mats=src.sharedMaterials;
            foreach(int cell in order){
                if(live.Count>=MaxActive){
                    // Absolute ceiling: fold remaining triangles into the last spawned piece is too late;
                    // keep going by replacing oldest cosmetic debris instead.
                    CullOldest(8);
                }
                var triStarts=buckets[cell];
                if(triStarts.Count==0)continue;

                var vlist=new List<Vector3>(triStarts.Count*3);
                var nlist=hasNorms?new List<Vector3>(triStarts.Count*3):null;
                var ulist=hasUv?new List<Vector2>(triStarts.Count*3):null;
                var ilist=new List<int>(triStarts.Count*3);
                Vector3 centroid=Vector3.zero;
                for(int s=0;s<triStarts.Count;s++){
                    int t=triStarts[s];
                    for(int k=0;k<3;k++){
                        int idx=tris[t+k];
                        Vector3 world=matrix.MultiplyPoint3x4(localVerts[idx]);
                        ilist.Add(vlist.Count);
                        vlist.Add(world);
                        centroid+=world;
                        if(hasNorms)nlist.Add(matrix.MultiplyVector(norms[idx]).normalized);
                        if(hasUv)ulist.Add(uvs[idx]);
                    }
                }
                if(vlist.Count<3)continue;
                centroid/=vlist.Count;
                for(int i=0;i<vlist.Count;i++)vlist[i]-=centroid;

                var piece=new Mesh{name="Masonry shard"};
                piece.SetVertices(vlist);
                if(hasNorms)piece.SetNormals(nlist);else piece.RecalculateNormals();
                if(hasUv)piece.SetUVs(0,ulist);
                piece.SetTriangles(ilist,0,true);
                piece.RecalculateBounds();

                var g=new GameObject("Masonry shard");
                g.transform.SetPositionAndRotation(centroid,Quaternion.identity);
                var mf=g.AddComponent<MeshFilter>();mf.sharedMesh=piece;
                var mr=g.AddComponent<MeshRenderer>();
                if(mats!=null&&mats.Length>0&&mats[0])mr.sharedMaterials=mats;
                else mr.sharedMaterial=MakeFallbackMaterial(tint,style);
                mr.shadowCastingMode=ShadowCastingMode.Off;
                mr.receiveShadows=false;
                if(tint.a>.05f)Tint(mr,tint,.18f);

                if(style==Style.Gravity)g.transform.localScale=Vector3.one*Random.Range(.78f,.95f);

                float extent=Mathf.Max(piece.bounds.extents.x,piece.bounds.extents.y,piece.bounds.extents.z);
                var body=g.AddComponent<Rigidbody>();
                body.mass=Mathf.Clamp(extent*2.2f,.12f,2.2f);
                body.interpolation=RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
                if(softLaunch){
                    body.isKinematic=true;
                    var launch=g.AddComponent<MasonryShardLaunch>();
                    launch.focus=focus;launch.blastDir=blastDir;launch.style=style;
                    launch.delay=Random.Range(.08f,.16f);
                }else Drive(body,centroid,focus,blastDir,style);

                live.Add(g);
                Object.Destroy(g,style==Style.Gravity?Random.Range(3.2f,4.6f):Random.Range(3.0f,4.4f));
                Object.Destroy(piece,5.5f);
                spawned++;
            }

            // Only hide the intact mesh after its shards exist — otherwise the band pops away as a slab.
            if(disableSource&&spawned>0&&src)src.enabled=false;
            return spawned;
        }

        static void CullOldest(int count){
            live.RemoveAll(g=>!g);
            int n=Mathf.Min(count,live.Count);
            for(int i=0;i<n;i++){
                if(live[i])Object.Destroy(live[i]);
            }
            live.RemoveRange(0,n);
        }

        static Vector3 CellWorldCenter(int cell,int divX,int divY,int divZ,Bounds local,Matrix4x4 matrix){
            int iz=cell/(divX*divY);int rem=cell%(divX*divY);int iy=rem/divX;int ix=rem%divX;
            Vector3 localC=local.min+new Vector3(
                (ix+.5f)/divX*local.size.x,
                (iy+.5f)/divY*local.size.y,
                (iz+.5f)/divZ*local.size.z);
            return matrix.MultiplyPoint3x4(localC);
        }

        static void SpawnPrimitive(Bounds band,Vector3 focus,Vector3 blastDir,Color tint,Style style,int index,int total,bool softLaunch){
            var g=new GameObject("Masonry debris fill");
            Vector3 pos=band.center+new Vector3(
                (Random.value-.5f)*band.size.x*.85f,
                (Random.value-.15f)*band.size.y*.7f,
                (Random.value-.5f)*band.size.z*.85f);
            g.transform.SetPositionAndRotation(pos,Random.rotation);
            float edge=style==Style.Gravity?Random.Range(.12f,.26f):Random.Range(.18f,.36f);
            if(total>8&&index>total/2)edge*=.7f;
            g.transform.localScale=new Vector3(edge*Random.Range(.7f,1.3f),edge*Random.Range(.55f,1.15f),edge*Random.Range(.7f,1.3f));
            var mf=g.AddComponent<MeshFilter>();mf.sharedMesh=ShardMesh();
            var mr=g.AddComponent<MeshRenderer>();
            mr.sharedMaterial=MakeFallbackMaterial(tint,style);
            mr.shadowCastingMode=ShadowCastingMode.Off;
            var body=g.AddComponent<Rigidbody>();
            body.mass=Mathf.Clamp(edge*1.4f,.12f,1.2f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            if(softLaunch){
                body.isKinematic=true;
                var launch=g.AddComponent<MasonryShardLaunch>();
                launch.focus=focus;launch.blastDir=blastDir;launch.style=style;launch.delay=.1f;
            }else Drive(body,pos,focus,blastDir,style);
            live.Add(g);
            Object.Destroy(g,Random.Range(2.6f,3.8f));
        }

        static void Tint(MeshRenderer mr,Color tint,float amount){
            var block=new MaterialPropertyBlock();
            for(int i=0;i<mr.sharedMaterials.Length;i++){
                var mat=mr.sharedMaterials[i];
                if(!mat)continue;
                mr.GetPropertyBlock(block,i);
                if(mat.HasProperty("_BaseColor"))
                    block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),tint,amount));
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
                    Vector3 dir=(radial*1.15f+flatBlast*.55f).normalized;
                    dir.y=Random.Range(.12f,.36f);
                    body.linearDamping=.12f;body.angularDamping=.35f;
                    body.AddForce(dir.normalized*Random.Range(6.5f,10.5f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(5f,11f),ForceMode.VelocityChange);
                    var boom=body.gameObject.AddComponent<ExplodeDebrisPush>();
                    boom.outward=dir;boom.duration=.28f;boom.strength=Random.Range(16f,24f);
                    break;
                }
                case Style.Wind:{
                    Vector3 dir=flatBlast;dir.y=Random.Range(0f,.07f);
                    body.linearDamping=.26f;body.angularDamping=.6f;
                    body.AddForce(dir*Random.Range(4.2f,6.2f),ForceMode.VelocityChange);
                    body.AddTorque(Vector3.up*Random.Range(-3f,3f)+Random.onUnitSphere*.6f,ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=flatBlast;gust.duration=.5f;gust.strength=Random.Range(9f,13f);
                    break;
                }
                case Style.Gravity:{
                    Vector3 inward=focus-piecePos;if(inward.sqrMagnitude<.01f)inward=-radial;inward.Normalize();
                    body.linearDamping=.48f;body.angularDamping=1f;
                    body.AddForce(inward*Random.Range(2f,3.2f)+Vector3.down*Random.Range(2f,3.2f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(6f,11f),ForceMode.VelocityChange);
                    var pull=body.gameObject.AddComponent<GravityDebrisPull>();
                    pull.attractor=focus;pull.duration=.65f;pull.strength=Random.Range(18f,28f);
                    var crush=body.gameObject.AddComponent<GravityDebrisCrush>();
                    crush.duration=pull.duration;crush.endScale=Random.Range(.28f,.48f);
                    break;
                }
                case Style.Shatter:{
                    Vector3 dir=radial;dir.y=Random.Range(.05f,.16f);
                    body.linearDamping=.3f;
                    body.AddForce(dir.normalized*Random.Range(3f,4.5f)+Vector3.down*.3f,ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(7f,12f),ForceMode.VelocityChange);
                    break;
                }
                case Style.Wash:{
                    Vector3 dir=(flatBlast+Vector3.Cross(Vector3.up,flatBlast)*Random.Range(-.6f,.6f)).normalized;dir.y=0;
                    body.linearDamping=.45f;
                    body.AddForce(dir*Random.Range(2.6f,4f),ForceMode.VelocityChange);
                    var gust=body.gameObject.AddComponent<WindDebrisDrift>();
                    gust.direction=dir;gust.duration=.35f;gust.strength=7f;
                    break;
                }
                case Style.Punch:{
                    body.linearDamping=.4f;
                    body.AddForce(flatBlast*Random.Range(2.2f,3.6f)+Vector3.down*Random.Range(2.6f,4f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(2.5f,5.5f),ForceMode.VelocityChange);
                    break;
                }
                default:{
                    Vector3 dir=radial*.5f;dir.y=0;
                    body.linearDamping=.65f;
                    body.AddForce(dir*Random.Range(.7f,1.5f)+Vector3.down*Random.Range(1.6f,2.6f),ForceMode.VelocityChange);
                    body.AddTorque(Random.onUnitSphere*Random.Range(2f,4.5f),ForceMode.VelocityChange);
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

    /// <summary>Hold shards kinematic briefly so the broken band is readable before flight.</summary>
    public sealed class MasonryShardLaunch : MonoBehaviour {
        public Vector3 focus,blastDir;
        public MasonryBreakaway.Style style;
        public float delay=.12f;
        Rigidbody body;float age;
        void Awake()=>body=GetComponent<Rigidbody>();
        void FixedUpdate(){
            if(!body){Destroy(this);return;}
            age+=Time.fixedDeltaTime;
            if(age<delay)return;
            body.isKinematic=false;
            MasonryBreakaway.Drive(body,transform.position,focus,blastDir,style);
            Destroy(this);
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
