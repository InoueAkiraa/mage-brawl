using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Runtime Destruction Engine host: precomputed chunks, localized holes, structural graph, dynamic clusters.
    /// Intact static → impact disables/activates only affected chunks → unsupported clusters become Rigidbodies.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DestructibleBuilding : MonoBehaviour {
        [SerializeField] DestructibleMaterialProfile materialProfile;
        [SerializeField] float bondBreakScale=1f;
        [SerializeField] int maxActiveBodies=96;
        [SerializeField] bool drawDebug;

        StructuralGraph graph;
        ChunkSpatialHash hash;
        Transform[] chunkTransforms;
        Collider[] chunkColliders;
        Rigidbody[] chunkBodies;
        MeshRenderer[] chunkRenderers;
        Vector3[] centers;
        bool[] alive;
        bool[] supported;
        bool[] dynamic;
        readonly List<int> query=new List<int>(64);
        readonly List<Rigidbody> activeBodies=new List<Rigidbody>(32);
        readonly FragmentPoseRegistry poses=new FragmentPoseRegistry();
        IFractureBackend fracture=NullFractureBackend.Instance;
        IDestructionNetSink netSink=LocalDestructionNetSink.Instance;
        uint netSequence;
        int aliveStructural;
        string assetId;
        int seed;
        bool[] overloaded;
        readonly List<string> brokenIds=new List<string>(32);
        Collider adoptedEnvelope;
        /// <summary>Depth-1 guard for offline MasonryCascadeSplash (mirrors server suite F).</summary>
        static int offlineCascadeDepth;

        public string AssetId=>assetId;
        public int Seed=>seed;
        public int AliveChunkCount{get{int n=0;for(int i=0;i<(alive?.Length??0);i++)if(alive[i])n++;return n;}}
        public StructuralGraph Graph=>graph;
        /// <summary>Override net identity after BindFromManifest (kit generator ≠ StructureSpec.id).</summary>
        public void SetIdentity(string id,int generationSeed=0){
            if(!string.IsNullOrEmpty(id))assetId=id;
            seed=generationSeed;
        }
        public FragmentPoseRegistry Poses=>poses;
        public DestructibleMaterialProfile MaterialProfile{get=>materialProfile;set=>materialProfile=value;}
        public bool[] AliveFlags=>alive;
        /// <summary>True when the StructureView envelope was disabled so chunk colliders own playable holes.</summary>
        public bool UsesChunkGameplayCollision=>adoptedEnvelope!=null&&!adoptedEnvelope.enabled;

        public void SetFractureBackend(IFractureBackend backend)=>fracture=backend??NullFractureBackend.Instance;
        public void SetNetSink(IDestructionNetSink sink)=>netSink=sink??LocalDestructionNetSink.Instance;
        public void ApplyQuality(DestructionQualityProfile quality){
            if(!quality)return;
            maxActiveBodies=Mathf.Max(8,quality.maxActiveBodies);
            DestructionFeedback.SetQuality(quality);
        }

        /// <summary>Prefer factory bonds when a parsed manifest is available. Matches by chunk name/id, not array index.</summary>
        public void BindFromManifest(DestructibleManifest manifest,Transform[] chunks){
            if(manifest==null){BindChunks(chunks);return;}
            assetId=manifest.generator??"factory";
            seed=manifest.@params!=null?manifest.@params.seed:0;
            int n=chunks.Length;
            chunkTransforms=chunks;
            chunkColliders=new Collider[n];
            chunkBodies=new Rigidbody[n];
            chunkRenderers=new MeshRenderer[n];
            centers=new Vector3[n];
            alive=new bool[n];supported=new bool[n];dynamic=new bool[n];
            graph=new StructuralGraph();
            float dens=materialProfile?materialProfile.density:2200f;
            var byKey=new Dictionary<string,DestructibleManifest.ManifestChunk>(manifest.chunks.Count*2);
            for(int c=0;c<manifest.chunks.Count;c++){
                var mc=manifest.chunks[c];
                if(mc==null)continue;
                if(mc.expanded||mc.shell)continue; // shells not bound as physics nodes
                if(!string.IsNullOrEmpty(mc.id)&&!byKey.ContainsKey(mc.id))byKey[mc.id]=mc;
                if(!string.IsNullOrEmpty(mc.name)&&!byKey.ContainsKey(mc.name))byKey[mc.name]=mc;
            }
            for(int i=0;i<n;i++){
                var t=chunks[i];alive[i]=true;dynamic[i]=false;centers[i]=t.position;
                chunkColliders[i]=EnsureCollider(t);
                chunkRenderers[i]=t.GetComponent<MeshRenderer>();
                chunkBodies[i]=t.GetComponent<Rigidbody>();
                if(chunkBodies[i]){chunkBodies[i].isKinematic=true;chunkBodies[i].useGravity=false;}
                float strength=1f;float mass=1f;bool anchored=false;bool structural=true;
                DestructibleManifest.ManifestChunk mc=null;
                byKey.TryGetValue(t.name,out mc);
                if(mc!=null){
                    strength=mc.strength>0?mc.strength:1f;
                    dens=mc.density>0?mc.density:dens;
                    anchored=mc.anchored;
                    structural=mc.structural;
                    float vol=mc.size!=null&&mc.size.Length>=3?Mathf.Max(.01f,mc.size[0]*mc.size[1]*mc.size[2]):EstimateVolume(t);
                    mass=Mathf.Max(.08f,vol*(dens/2200f)*1.2f);
                    int level=mc.level>0?mc.level:3;
                    graph.AddNode(mc.id??t.name,centers[i],strength,mass,structural,anchored,level);
                }else{
                    mass=Mathf.Max(.08f,EstimateVolume(t)*(dens/2200f)*1.2f);
                    anchored=t.position.y-transform.position.y<.35f
                        ||t.name.IndexOf("RuinBase",System.StringComparison.OrdinalIgnoreCase)>=0
                        ||t.name.IndexOf("Foundation",System.StringComparison.OrdinalIgnoreCase)>=0;
                    graph.AddNode(t.name,centers[i],strength,mass,structural,anchored,3);
                }
            }
            if(manifest.bonds!=null){
                for(int b=0;b<manifest.bonds.Count;b++){
                    var bond=manifest.bonds[b];
                    graph.AddBond(bond.a,bond.b,bond.strength,bond.area);
                }
            }
            // Proximity bonds when manifest has none, or for orphan nodes (degree 0) after sparse bonds.
            // Pad 0.12 matches server aabbTouch in destructionChunks.ts.
            FillProximityBonds(chunks,n,onlyOrphans:manifest.bonds!=null&&manifest.bonds.Count>0);
            hash=new ChunkSpatialHash(.4f);hash.Rebuild(centers,n);aliveStructural=n;
            poses.Capture(transform,chunks);
            RecomputeSupport();
            TryAdoptStructureEnvelope();
        }

        /// <summary>Bind nested chunk transforms named like factory FBX (Block_*/Chunk_*). Builds graph from sibling contact.</summary>
        public void BindFromChildren(string id="runtime",int generationSeed=0){
            assetId=id;seed=generationSeed;
            var kids=new List<Transform>();
            var all=GetComponentsInChildren<Transform>(true);
            for(int i=0;i<all.Length;i++){
                var c=all[i];
                if(c==transform)continue;
                if(c.name.StartsWith("Chunk_")||c.name.StartsWith("Block_"))kids.Add(c);
            }
            if(kids.Count==0){
                for(int i=0;i<transform.childCount;i++)kids.Add(transform.GetChild(i));
            }
            BindChunks(kids.ToArray());
        }

        public void BindChunks(Transform[] chunks){
            int n=chunks.Length;
            chunkTransforms=chunks;
            chunkColliders=new Collider[n];
            chunkBodies=new Rigidbody[n];
            chunkRenderers=new MeshRenderer[n];
            centers=new Vector3[n];
            alive=new bool[n];
            supported=new bool[n];
            dynamic=new bool[n];
            graph=new StructuralGraph();
            float dens=materialProfile?materialProfile.density:2200f;
            float str=materialProfile?materialProfile.structuralStrength:1f;

            for(int i=0;i<n;i++){
                var t=chunks[i];
                alive[i]=true;dynamic[i]=false;
                centers[i]=t.position;
                chunkColliders[i]=EnsureCollider(t);
                chunkRenderers[i]=t.GetComponent<MeshRenderer>();
                chunkBodies[i]=t.GetComponent<Rigidbody>();
                if(chunkBodies[i]){chunkBodies[i].isKinematic=true;chunkBodies[i].useGravity=false;}
                float vol=EstimateVolume(t);
                float mass=Mathf.Max(.08f,vol*(dens/2200f)*1.2f);
                // Kit/FBX ashlar uses Block_RuinBase_*; treat as foundation anchors with low-Y heuristics.
                bool anchor=t.position.y-transform.position.y<.35f
                    ||t.name.IndexOf("anchor",System.StringComparison.OrdinalIgnoreCase)>=0
                    ||t.name.IndexOf("Foundation",System.StringComparison.OrdinalIgnoreCase)>=0
                    ||t.name.IndexOf("RuinBase",System.StringComparison.OrdinalIgnoreCase)>=0;
                graph.AddNode(t.name,centers[i],str,mass,true,anchor);
            }
            // Contact bonds from AABB proximity (pad 0.12 = server cascade aabbTouch).
            FillProximityBonds(chunks,n,onlyOrphans:false,strengthScale:str);
            hash=new ChunkSpatialHash(.4f);
            hash.Rebuild(centers,n);
            aliveStructural=n;
            poses.Capture(transform,chunks);
            RecomputeSupport();
            TryAdoptStructureEnvelope();
        }

        /// <summary>
        /// Disable the monolithic StructureView envelope so Block_* colliders define cover.
        /// Detached chunks leave true playable holes. HP authority and ClosestPoint still use the envelope ref.
        /// Server envelopes remain for Colyseus authority until chunk collision is server-side.
        /// </summary>
        public bool TryAdoptStructureEnvelope(){
            if(chunkTransforms==null||chunkTransforms.Length<4)return false;
            var st=GetComponent<BrawlArcano.World.StructureView>()??GetComponentInParent<BrawlArcano.World.StructureView>();
            if(!st||!st.collision)return false;
            if(adoptedEnvelope==st.collision&&!st.collision.enabled)return true;
            adoptedEnvelope=st.collision;
            st.collision.enabled=false;
            return true;
        }

        /// <summary>Magical reconstruction hook — restores still-existing chunk transforms and rebinds support.</summary>
        public int TryReconstruct(){
            if(chunkTransforms==null)return 0;
            int n=poses.RestoreExisting(transform,chunkTransforms,alive);
            graph.ResetBondDamage();
            for(int i=0;i<chunkTransforms.Length;i++){
                if(!alive[i]||!chunkTransforms[i])continue;
                dynamic[i]=false;
                graph.Revive(i);
                centers[i]=chunkTransforms[i].position;
                var col=chunkColliders!=null&&i<chunkColliders.Length?chunkColliders[i]:chunkTransforms[i].GetComponent<Collider>();
                if(col)col.enabled=true;
                var mr=chunkRenderers!=null&&i<chunkRenderers.Length?chunkRenderers[i]:chunkTransforms[i].GetComponent<MeshRenderer>();
                if(mr)mr.enabled=true;
                var rb=chunkBodies!=null&&i<chunkBodies.Length?chunkBodies[i]:null;
                if(rb){rb.isKinematic=true;rb.useGravity=false;rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
            }
            hash.Rebuild(centers,chunkTransforms.Length);
            aliveStructural=AliveChunkCount;
            RecomputeSupport();
            TryAdoptStructureEnvelope();
            return n;
        }

        /// <summary>Apply localized spell/impact destruction. Returns true if anything broke.</summary>
        public bool ApplyImpact(in DestructionImpact impact){
            if(graph==null||chunkTransforms==null)return false;
            float elem=materialProfile?materialProfile.ElementScale(impact.element):1f;
            float frag=materialProfile?materialProfile.fragility:.35f;
            float radius=impact.radius*(.85f+.3f*frag);
            float energy=impact.intensity*elem;

            hash.QuerySphere(impact.point,radius,query);
            if(query.Count==0){
                // fallback nearest
                float best=radius*radius*4f;int nearest=-1;
                for(int i=0;i<centers.Length;i++){
                    if(!alive[i])continue;
                    float d=(centers[i]-impact.point).sqrMagnitude;
                    if(d<best){best=d;nearest=i;}
                }
                if(nearest>=0)query.Add(nearest);
            }
            bool any=false;
            brokenIds.Clear();
            var toDetach=new List<int>(query.Count);
            for(int q=0;q<query.Count;q++){
                int i=query[q];
                if(!alive[i])continue;
                // Hierarchy: L4 cosmetic / L3 shards break first; L1 modules need more energy; L0 intact shell is never a node.
                int level=graph.Nodes[i].level;
                if(level<=0)continue;
                float dist=Vector3.Distance(centers[i],impact.point);
                float falloff=1f-Mathf.Clamp01(dist/Mathf.Max(.01f,radius));
                float levelBias=level>=4?.55f:level>=3?.75f:level==2?1f:1.45f;
                float need=graph.Nodes[i].strength*(.55f+frag*.2f)*levelBias;
                float hit=energy*falloff;
                if(hit<need*.35f){
                    // weaken nearby bonds only
                    WeakenBondsAt(i,hit*.5f);
                    continue;
                }
                toDetach.Add(i);
            }
            // Prefer detaching finer levels first so a hit opens a hole without liberating whole modules.
            // No artificial maxBreak — radius/intensity already localize; server predictBrokenChunks has no cap.
            toDetach.Sort((a,b)=>graph.Nodes[b].level.CompareTo(graph.Nodes[a].level));
            for(int t=0;t<toDetach.Count;t++){
                int idx=toDetach[t];
                brokenIds.Add(graph.Nodes[idx].id);
                DetachChunk(idx,impact);
                any=true;
            }
            if(any){
                // Tiny residual supports under heavy mass should fail (approximate load).
                graph.ApplyApproximateLoad();
                RecomputeSupport();
                ReleaseUnsupported(impact);
                PublishNet(impact);
                var matId=materialProfile?materialProfile.id:(impact.element??"stone");
                float fxScale=1f; // Quality particleScale applied by lab/callers via DestructionFeedback when needed
                DestructionFeedback.Burst(impact.point,impact.normal,matId,Mathf.Clamp(brokenIds.Count*2,4,14),fxScale);
            }
            return any;
        }

        /// <summary>
        /// Late-join / net snapshot: mark listed chunk ids broken without inventing new geometry.
        /// Default skips local ReleaseUnsupported — server already cascaded unsupported ids into the payload.
        /// Connected multi-chunk runs use SpawnCluster (compound tip) instead of N soft-launches.
        /// </summary>
        public int ApplyBrokenChunkIds(IEnumerable<string> ids,bool releaseLocalUnsupported=false){
            if(graph==null||ids==null||chunkTransforms==null)return 0;
            var set=new HashSet<string>(ids);
            var indices=new List<int>(8);
            for(int i=0;i<graph.Nodes.Count;i++){
                if(!alive[i]||dynamic[i])continue;
                if(!set.Contains(graph.Nodes[i].id)&&!set.Contains(chunkTransforms[i]?chunkTransforms[i].name:""))continue;
                indices.Add(i);
            }
            var dummy=new DestructionImpact{point=transform.position,normal=Vector3.up,direction=Vector3.up,intensity=8f,radius=.4f,impulse=2f,element="net"};
            int n=ReleaseAuthoritativeIndices(indices,dummy);
            if(n>0){
                graph.ApplyApproximateLoad();
                RecomputeSupport();
                if(releaseLocalUnsupported)ReleaseUnsupported(dummy);
            }
            return n;
        }

        /// <summary>
        /// Authoritative holes when client ashlar names differ (Block_DamageLower_* kits vs server Block_Damage_###).
        /// Breaks the nearest alive chunk to each world center. No local cascade by default (server owns support).
        /// </summary>
        public int ApplyBrokenCenters(IEnumerable<Vector3> worldCenters,float maxDist=1.25f,bool releaseLocalUnsupported=false){
            if(graph==null||worldCenters==null||chunkTransforms==null||centers==null)return 0;
            float maxSqr=maxDist*maxDist;
            var indices=new List<int>(8);
            var taken=new HashSet<int>();
            foreach(var c in worldCenters){
                int best=-1;float bestD=maxSqr;
                for(int i=0;i<centers.Length;i++){
                    if(!alive[i]||dynamic[i]||taken.Contains(i))continue;
                    float d=(centers[i]-c).sqrMagnitude;
                    if(d<=bestD){bestD=d;best=i;}
                }
                if(best<0)continue;
                taken.Add(best);
                indices.Add(best);
            }
            var dummy=new DestructionImpact{point=transform.position,normal=Vector3.up,direction=Vector3.up,intensity=8f,radius=.45f,impulse=2f,element="net"};
            int n=ReleaseAuthoritativeIndices(indices,dummy);
            if(n>0){
                graph.ApplyApproximateLoad();
                RecomputeSupport();
                if(releaseLocalUnsupported)ReleaseUnsupported(dummy);
            }
            return n;
        }

        /// <summary>
        /// Apply server chunkSoften residuals + severed mortar keys before authoritative holes.
        /// Scales are multipliers on current node strength (floor 0.08); keys use "a|b" (a&lt;b).
        /// </summary>
        public int ApplyAuthoritativeSoftener(
            IEnumerable<KeyValuePair<string,float>> scales,
            IEnumerable<string> severedBondKeys
        ){
            if(graph==null)return 0;
            int n=0;
            if(scales!=null){
                foreach(var kv in scales){
                    if(string.IsNullOrEmpty(kv.Key))continue;
                    float scale=Mathf.Clamp(kv.Value,.08f,1f);
                    if(scale>=.999f)continue;
                    if(!graph.TryGet(kv.Key,out var node)){
                        // Fallback: match transform name when id differs.
                        bool found=false;
                        if(chunkTransforms!=null){
                            for(int i=0;i<chunkTransforms.Length;i++){
                                if(!chunkTransforms[i]||chunkTransforms[i].name!=kv.Key)continue;
                                node=graph.Nodes[i];found=true;break;
                            }
                        }
                        if(!found)continue;
                    }
                    if(!node.alive)continue;
                    // Absolute residual vs bind strength (server chunkSoften), not stacked on local prep.
                    node.strength=Mathf.Max(.08f,node.originalStrength*scale);
                    n++;
                }
            }
            if(severedBondKeys!=null){
                foreach(var key in severedBondKeys){
                    if(string.IsNullOrEmpty(key))continue;
                    int bar=key.IndexOf('|');
                    if(bar<=0||bar>=key.Length-1)continue;
                    string a=key.Substring(0,bar);
                    string b=key.Substring(bar+1);
                    if(graph.SeverBondByIds(a,b))n++;
                }
            }
            return n;
        }

        /// <summary>
        /// Match ids first, then apply centers for remaining/mismatched ashlar names.
        /// Clusters connected authoritative breaks into SpawnCluster for tip torque.
        /// </summary>
        public int ApplyAuthoritativeBreaks(IEnumerable<string> ids,IEnumerable<Vector3> worldCenters){
            var indices=new List<int>(16);
            var taken=new HashSet<int>();
            if(ids!=null&&graph!=null&&chunkTransforms!=null){
                var set=new HashSet<string>(ids);
                for(int i=0;i<graph.Nodes.Count;i++){
                    if(!alive[i]||dynamic[i])continue;
                    if(!set.Contains(graph.Nodes[i].id)&&!set.Contains(chunkTransforms[i]?chunkTransforms[i].name:""))continue;
                    taken.Add(i);indices.Add(i);
                }
            }
            if(worldCenters!=null&&centers!=null){
                // Resolve id-mismatched authored ashlar. Nearest already taken by brokenChunkIds
                // must NOT fall through to a neighbor (1.0m stack spacing < 1.25m pad stole survivors).
                const float maxDist=1.25f;float maxSqr=maxDist*maxDist;
                foreach(var c in worldCenters){
                    int best=-1;float bestD=float.PositiveInfinity;
                    for(int i=0;i<centers.Length;i++){
                        if(dynamic[i])continue;
                        float d=(centers[i]-c).sqrMagnitude;
                        if(d<bestD){bestD=d;best=i;}
                    }
                    if(best<0||bestD>maxSqr)continue;
                    if(taken.Contains(best)||!alive[best])continue;
                    taken.Add(best);indices.Add(best);
                }
            }
            var dummy=new DestructionImpact{point=transform.position,normal=Vector3.up,direction=Vector3.up,intensity=8f,radius=.45f,impulse=2f,element="net"};
            return ReleaseAuthoritativeIndices(indices,dummy);
        }

        /// <summary>
        /// Soft-launch only the listed indices. Multi-chunk bond-connected runs become one Rigidbody
        /// (SpawnCluster tip/lever); singles DetachChunk. Does not invent extra cascade members.
        /// </summary>
        int ReleaseAuthoritativeIndices(List<int> indices,in DestructionImpact impact){
            if(indices==null||indices.Count==0||graph==null)return 0;
            var inSet=new HashSet<int>(indices);
            var seen=new HashSet<int>();
            int n=0;
            for(int s=0;s<indices.Count;s++){
                int start=indices[s];
                if(!alive[start]||dynamic[start]||seen.Contains(start))continue;
                var comp=new List<int>(4);
                var q=new Queue<int>();
                q.Enqueue(start);seen.Add(start);
                while(q.Count>0){
                    int u=q.Dequeue();comp.Add(u);
                    var node=graph.Nodes[u];
                    for(int b=0;b<node.bonds.Count;b++){
                        var bond=graph.Bonds[node.bonds[b]];
                        if(!bond.Intact)continue;
                        int v=bond.a==u?bond.b:bond.a;
                        if(!inSet.Contains(v)||!alive[v]||dynamic[v]||seen.Contains(v))continue;
                        seen.Add(v);q.Enqueue(v);
                    }
                }
                if(comp.Count>=2)SpawnCluster(comp,impact);
                else DetachChunk(comp[0],impact);
                n+=comp.Count;
            }
            return n;
        }

        /// <summary>Support-neighbor AABB pad — keep equal to server CHUNK_CONTACT_PAD (destructionChunks.ts).</summary>
        public const float ContactPad=0.12f;

        void FillProximityBonds(Transform[] chunks,int n,bool onlyOrphans,float strengthScale=1f){
            if(chunks==null||graph==null||n<=0)return;
            bool[] orphan=null;
            if(onlyOrphans){
                orphan=new bool[n];
                for(int i=0;i<n;i++)orphan[i]=graph.Degree(i)<=0;
            }
            for(int i=0;i<n;i++){
                var bi=BoundsOf(chunks[i]);
                for(int j=i+1;j<n;j++){
                    if(onlyOrphans&&!orphan[i]&&!orphan[j])continue;
                    var bj=BoundsOf(chunks[j]);
                    if(!Expand(bi,ContactPad).Intersects(bj))continue;
                    float area=ContactAreaApprox(bi,bj);
                    if(area<.002f)continue;
                    float bond=strengthScale*(.4f+area*2f)*bondBreakScale;
                    graph.AddBond(graph.Nodes[i].id,graph.Nodes[j].id,bond,area);
                }
            }
        }

        /// <summary>
        /// Wind-blade / directional cut: detach chunks along a ray slab (server predictDirectionalCut parity);
        /// optionally slice one mesh via IFractureBackend.
        /// </summary>
        public bool ApplyDirectionalCut(Vector3 origin,Vector3 direction,float length,float thickness,float intensity,string element="wind"){
            if(graph==null||chunkTransforms==null)return false;
            direction=direction.sqrMagnitude>.0001f?direction.normalized:Vector3.forward;
            float half=Mathf.Max(.08f,thickness*.5f);
            float len=Mathf.Max(.5f,length);
            // Mirror server predictDirectionalCut: intensity * elementIntensityScale(kind, element).
            float scaled=intensity*(materialProfile?materialProfile.ElementScale(element):1f);
            var toDetach=new List<int>(16);
            for(int i=0;i<centers.Length;i++){
                if(!alive[i])continue;
                // Ray-slab (parity with server predictDirectionalCut): along cut axis + radial distance.
                // Plane.GetDistanceToPoint(normal=dir) equals |along| and wrongly collapsed long cuts.
                Vector3 v=centers[i]-origin;
                float along=Vector3.Dot(v,direction);
                if(along<-.1f||along>len)continue;
                float dist=(v-direction*along).magnitude;
                var ext=BoundsOf(chunkTransforms[i]).extents;
                float alongExtent=Mathf.Abs(direction.x)*ext.x+Mathf.Abs(direction.y)*ext.y+Mathf.Abs(direction.z)*ext.z;
                float extentPerp=Mathf.Sqrt(Mathf.Max(0f,ext.sqrMagnitude-alongExtent*alongExtent));
                if(dist>half+extentPerp+ContactPad)continue;
                float need=graph.Nodes[i].strength*.55f;
                float falloff=1f-Mathf.Clamp01(Mathf.Max(0f,along)/Mathf.Max(.01f,len))*.35f;
                if(scaled*falloff<need*.28f)continue;
                toDetach.Add(i);
            }
            // Server nearest-cell fallback when the slab is empty but the blade still grazes cover.
            if(toDetach.Count==0&&scaled>.5f){
                int best=-1;float bestD=float.PositiveInfinity;
                for(int i=0;i<centers.Length;i++){
                    if(!alive[i])continue;
                    Vector3 v=centers[i]-origin;
                    float along=Vector3.Dot(v,direction);
                    if(along<-.1f||along>len)continue;
                    float d=v.sqrMagnitude;
                    if(d<bestD){bestD=d;best=i;}
                }
                if(best>=0)toDetach.Add(best);
            }
            // Optional runtime slice on the largest readable chunk in the cut slab (OpenFracture).
            if(toDetach.Count>=1&&fracture!=null&&fracture!=NullFractureBackend.Instance){
                int best=-1;float bestVol=-1f;
                for(int t=0;t<toDetach.Count;t++){
                    int i=toDetach[t];
                    var mf=chunkTransforms[i]?chunkTransforms[i].GetComponent<MeshFilter>():null;
                    if(!mf||!mf.sharedMesh||!fracture.CanFracture(mf.sharedMesh))continue;
                    float vol=mf.sharedMesh.bounds.size.x*mf.sharedMesh.bounds.size.y*mf.sharedMesh.bounds.size.z;
                    if(vol>bestVol){bestVol=vol;best=i;}
                }
                if(best>=0){
                    var sliceTf=chunkTransforms[best];
                    var mf=sliceTf.GetComponent<MeshFilter>();
                    // MeshSlicer works in mesh-local space — convert world cut to local.
                    Vector3 localPoint=sliceTf.InverseTransformPoint(origin);
                    Vector3 localNormal=sliceTf.InverseTransformDirection(direction);
                    if(localNormal.sqrMagnitude<.0001f)localNormal=Vector3.forward;
                    var localPlane=new Plane(localNormal.normalized,localPoint);
                    if(fracture.TrySlice(mf.sharedMesh,localPlane,out var pos,out var neg)&&pos&&neg){
                        SpawnSlicedHalf(sliceTf,pos,origin,direction,intensity);
                        SpawnSlicedHalf(sliceTf,neg,origin,-direction,intensity);
                        var sliceImpact=new DestructionImpact{point=origin,normal=direction,direction=direction,intensity=intensity,radius=thickness,impulse=intensity*.2f,element=element};
                        brokenIds.Clear();
                        brokenIds.Add(graph.Nodes[best].id);
                        // Halves own debris mass — hide source so Test K does not triple mass.
                        ConsumeChunkForSlice(best);
                        var rest=new List<int>(toDetach.Count);
                        for(int t=0;t<toDetach.Count;t++){
                            int i=toDetach[t];
                            if(i==best||!alive[i])continue;
                            brokenIds.Add(graph.Nodes[i].id);
                            rest.Add(i);
                        }
                        // Bond-connected cut runs → SpawnCluster tip (not sand-pile soft-launches).
                        ReleaseAuthoritativeIndices(rest,sliceImpact);
                        graph.ApplyApproximateLoad();RecomputeSupport();ReleaseUnsupported(sliceImpact);PublishNet(sliceImpact);
                        return true;
                    }
                }
            }
            if(toDetach.Count==0)return false;
            var impact=new DestructionImpact{point=origin+direction*(length*.5f),normal=direction,direction=direction,intensity=intensity,radius=Mathf.Max(thickness,length*.15f),impulse=Mathf.Clamp(intensity*.25f,2f,16f),element=element};
            brokenIds.Clear();
            for(int t=0;t<toDetach.Count;t++)brokenIds.Add(graph.Nodes[toDetach[t]].id);
            ReleaseAuthoritativeIndices(toDetach,impact);
            graph.ApplyApproximateLoad();RecomputeSupport();ReleaseUnsupported(impact);PublishNet(impact);
            return true;
        }

        void SpawnSlicedHalf(Transform source,Mesh mesh,Vector3 origin,Vector3 push,float intensity){
            if(!source||!mesh)return;
            var go=new GameObject(source.name+"_slice");
            go.transform.SetPositionAndRotation(source.position,source.rotation);
            go.transform.localScale=source.lossyScale;
            var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;
            var mr=go.AddComponent<MeshRenderer>();
            var srcMr=source.GetComponent<MeshRenderer>();
            if(srcMr)mr.sharedMaterials=srcMr.sharedMaterials;
            var mc=go.AddComponent<MeshCollider>();mc.sharedMesh=mesh;mc.convex=true;
            var rb=go.AddComponent<Rigidbody>();
            rb.mass=Mathf.Max(.08f,EstimateVolume(source)*.5f);
            rb.AddForce(push.normalized*intensity*.3f+Vector3.up*.5f,ForceMode.Impulse);
            go.AddComponent<DebrisImpactRelay>();
            TrackBody(rb);
        }

        void PublishNet(in DestructionImpact impact){
            if(brokenIds.Count==0)return;
            netSequence++;
            var evt=new DestructionNetEvent{
                assetId=assetId,
                buildingInstanceId=string.IsNullOrEmpty(assetId)?name:assetId,
                seed=seed,
                point=impact.point,
                normal=impact.normal,
                intensity=impact.intensity,
                radius=impact.radius,
                impulse=impact.impulse,
                element=impact.element,
                brokenChunkIds=brokenIds.ToArray(),
                sequence=netSequence
            };
            netSink?.Publish(evt);
            var log=DestructionStateLog.Instance;
            if(!log){
                var host=FindFirstObjectByType<DestructionLaboratory>();
                if(host)log=host.gameObject.AddComponent<DestructionStateLog>();
            }
            log?.Record(evt.buildingInstanceId,evt.brokenChunkIds,evt);
            if(!string.IsNullOrEmpty(assetId)&&assetId!=evt.buildingInstanceId)
                log?.Record(assetId,evt.brokenChunkIds,evt);
            // Offline training / Lab: suite-F neighbor splash when PhysX relay is quiet.
            // Online rooms use server planMasonryCascadeSplash — skip when a custom net sink is set.
            TryOfflineMasonryCascadeSplash(impact,evt.brokenChunkIds.Length);
        }

        void TryOfflineMasonryCascadeSplash(in DestructionImpact impact,int chunkCount){
            if(offlineCascadeDepth>0)return;
            if(!ReferenceEquals(netSink,LocalDestructionNetSink.Instance))return;
            if(chunkCount<MasonryCascadeSplash.MinChunks)return;
            var kind=(impact.damageKind??"").Trim().ToLowerInvariant();
            if(kind=="debris_cascade"||kind=="net")return;
            var sourceId=string.IsNullOrEmpty(assetId)?name:assetId;
            var sourceXZ=transform.position;
            var neighbors=new System.Collections.Generic.List<(string id,Vector3 xz,bool fixedCover)>(8);
            var all=FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None);
            for(int i=0;i<all.Length;i++){
                var b=all[i];
                if(!b||b==this)continue;
                var st=b.GetComponent<BrawlArcano.World.StructureView>();
                bool fixedCover=st&&st.spec!=null&&st.spec.@fixed;
                string id=!string.IsNullOrEmpty(b.AssetId)?b.AssetId:b.name;
                if(st&&st.spec!=null&&!string.IsNullOrEmpty(st.spec.id))id=st.spec.id;
                neighbors.Add((id,b.transform.position,fixedCover));
            }
            if(neighbors.Count==0)return;
            var plan=MasonryCascadeSplash.Plan(
                sourceId,sourceXZ,neighbors,chunkCount,impact.point,impact.intensity);
            if(plan==null||plan.Count==0)return;
            offlineCascadeDepth++;
            try{
                MasonryCascadeSplash.ApplyToBuildings(plan,id=>{
                    for(int i=0;i<all.Length;i++){
                        var b=all[i];
                        if(!b||b==this)continue;
                        if(!string.IsNullOrEmpty(b.AssetId)&&b.AssetId==id)return b;
                        if(b.name==id)return b;
                        var st=b.GetComponent<BrawlArcano.World.StructureView>();
                        if(st&&st.spec!=null&&st.spec.id==id)return b;
                    }
                    return null;
                });
            }finally{
                offlineCascadeDepth--;
            }
        }

        void WeakenBondsAt(int node,float amount){
            var n=graph.Nodes[node];
            for(int b=0;b<n.bonds.Count;b++)graph.DamageBond(n.bonds[b],amount);
        }

        /// <summary>
        /// Mark chunk dead and hide its mesh/colliders after OpenFracture spawned halves.
        /// Does not soft-launch — avoids duplicating mass/visual with SpawnSlicedHalf.
        /// </summary>
        void ConsumeChunkForSlice(int i){
            if(i<0||i>=alive.Length||!alive[i])return;
            alive[i]=false;
            graph.Kill(i);
            hash.Remove(i);
            aliveStructural--;
            var t=chunkTransforms[i];
            if(!t)return;
            var cols=t.GetComponentsInChildren<Collider>(true);
            for(int c=0;c<cols.Length;c++)if(cols[c])cols[c].enabled=false;
            var rends=t.GetComponentsInChildren<Renderer>(true);
            for(int r=0;r<rends.Length;r++)if(rends[r])rends[r].enabled=false;
            var rb=chunkBodies[i];
            if(rb){
                rb.isKinematic=true;
                rb.detectCollisions=false;
                rb.linearVelocity=Vector3.zero;
                rb.angularVelocity=Vector3.zero;
            }
            dynamic[i]=false;
        }

        void DetachChunk(int i,in DestructionImpact impact){
            if(!alive[i])return;
            alive[i]=false;
            graph.Kill(i);
            hash.Remove(i);
            aliveStructural--;
            var t=chunkTransforms[i];
            if(!t)return;
            // Soft-launch: enable physics on this shard, parent to world
            t.SetParent(null,true);
            ApplyInteriorFractureTint(t);
            var rb=chunkBodies[i];
            if(!rb){rb=t.gameObject.AddComponent<Rigidbody>();chunkBodies[i]=rb;}
            rb.isKinematic=false;rb.useGravity=true;
            rb.mass=graph.Nodes[i].mass;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            rb.interpolation=RigidbodyInterpolation.Interpolate;
            Vector3 away=centers[i]-impact.point;if(away.sqrMagnitude<.0001f)away=impact.normal;
            away.Normalize();
            Vector3 impulse=away*impact.impulse+impact.direction*(impact.impulse*.35f)+Vector3.up*(impact.impulse*.25f);
            rb.AddForce(impulse,ForceMode.Impulse);
            ApplyTipTorque(rb,centers[i],graph.Nodes[i].mass,impact);
            if(!t.GetComponent<DebrisImpactRelay>())t.gameObject.AddComponent<DebrisImpactRelay>();
            dynamic[i]=true;
            TrackBody(rb);
        }

        /// <summary>
        /// Tombamento: torque from COM vs remaining support footprint (same lever as SpawnCluster).
        /// Small residual random spin keeps shards from looking welded.
        /// </summary>
        void ApplyTipTorque(Rigidbody rb,Vector3 com,float mass,in DestructionImpact impact){
            if(!rb)return;
            Vector3 support=SupportFootprint();
            Vector3 lever=com-support;lever.y=0f;
            if(lever.sqrMagnitude>.0025f){
                Vector3 axis=Vector3.Cross(Vector3.up,lever.normalized);
                float tip=mass*lever.magnitude*Mathf.Clamp(impact.impulse*.15f,.8f,6f);
                rb.AddTorque(axis*tip,ForceMode.Impulse);
            }
            rb.AddTorque(Random.insideUnitSphere*impact.impulse*.15f,ForceMode.Impulse);
        }

        void ApplyInteriorFractureTint(Transform t){
            if(!materialProfile||!t)return;
            var mrs=t.GetComponentsInChildren<MeshRenderer>(true);
            Color interior=materialProfile.interiorColor;
            for(int i=0;i<mrs.Length;i++){
                var mr=mrs[i];
                if(!mr)continue;
                if(Application.isPlaying){
                    // Instance material so intact neighbors keep ashlar albedo.
                    var mats=mr.materials;
                    for(int m=0;m<mats.Length;m++){
                        if(!mats[m])continue;
                        if(mats[m].HasProperty("_BaseColor")){
                            var c=mats[m].GetColor("_BaseColor");
                            mats[m].SetColor("_BaseColor",Color.Lerp(c,interior,.55f));
                        }else if(mats[m].HasProperty("_Color")){
                            var c=mats[m].color;
                            mats[m].color=Color.Lerp(c,interior,.55f);
                        }
                    }
                    mr.materials=mats;
                }else{
                    // EditMode: MPB avoids renderer.materials cloning imported assets.
                    var block=new MaterialPropertyBlock();
                    mr.GetPropertyBlock(block);
                    block.SetColor("_BaseColor",interior);
                    block.SetColor("_Color",interior);
                    mr.SetPropertyBlock(block);
                }
            }
        }

        void RecomputeSupport(){
            if(supported==null||supported.Length!=graph.Nodes.Count)supported=new bool[graph.Nodes.Count];
            graph.ComputeSupport(supported);
            if(overloaded==null||overloaded.Length!=supported.Length)overloaded=new bool[supported.Length];
        }

        void ReleaseUnsupported(in DestructionImpact impact){
            var comps=graph.ConnectedComponents(true,supported);
            for(int c=0;c<comps.Count;c++){
                var comp=comps[c];
                if(comp.Count==0)continue;
                // Skip purely decorative components — they only fall when directly hit.
                bool anyStructural=false;
                for(int k=0;k<comp.Count;k++)if(graph.Nodes[comp[k]].structural){anyStructural=true;break;}
                if(!anyStructural)continue;
                if(comp.Count==1){
                    int i=comp[0];
                    if(alive[i]&&!dynamic[i])DetachChunk(i,impact);
                    continue;
                }
                // Multi-chunk cluster → one rigidbody parent
                SpawnCluster(comp,impact);
            }
        }

        void SpawnCluster(List<int> indices,in DestructionImpact impact){
            var go=new GameObject($"DebrisCluster_{assetId}_{indices[0]}");
            go.transform.position=Centroid(indices);
            var rb=go.AddComponent<Rigidbody>();
            float mass=0f;Vector3 com=Vector3.zero;
            for(int k=0;k<indices.Count;k++){
                int i=indices[k];
                if(!alive[i]||dynamic[i])continue;
                mass+=graph.Nodes[i].mass;
                com+=centers[i]*graph.Nodes[i].mass;
            }
            if(mass<.01f){DestroyPlayAware(go);return;}
            com/=mass;
            go.transform.position=com;
            rb.mass=mass;
            rb.interpolation=RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            for(int k=0;k<indices.Count;k++){
                int i=indices[k];
                if(!alive[i]||dynamic[i])continue;
                alive[i]=false; // leave visual parented under cluster but mark gone from static building
                graph.Kill(i);hash.Remove(i);aliveStructural--;
                var t=chunkTransforms[i];
                if(!t)continue;
                // Keep as compound colliders
                if(chunkBodies[i]){DestroyPlayAware(chunkBodies[i]);chunkBodies[i]=null;}
                t.SetParent(go.transform,true);
                dynamic[i]=true;
            }
            // Blast push + gravity-biased tip: torque from COM offset vs remaining supports (tombamento).
            Vector3 push=(com-impact.point);if(push.sqrMagnitude<.0001f)push=impact.direction;
            push=push.normalized*impact.impulse*.4f+Vector3.up*.5f+Vector3.down*Mathf.Clamp(mass*.15f,1f,8f);
            rb.AddForce(push,ForceMode.Impulse);
            ApplyTipTorque(rb,com,mass,impact);
            if(!go.GetComponent<DebrisImpactRelay>())go.AddComponent<DebrisImpactRelay>();
            if(indices.Count>=2&&!go.GetComponent<ClusterSecondaryFracture>())
                go.AddComponent<ClusterSecondaryFracture>();
            TrackBody(rb);
        }

        Vector3 SupportFootprint(){
            Vector3 s=Vector3.zero;int n=0;
            if(supported!=null&&centers!=null){
                for(int i=0;i<centers.Length;i++){
                    if(i>=supported.Length||!supported[i]||alive==null||i>=alive.Length||!alive[i]||(dynamic!=null&&i<dynamic.Length&&dynamic[i]))continue;
                    s+=centers[i];n++;
                }
            }
            return n>0?s/n:transform.position;
        }

        PhysicsMaterial cachedPhysMat;

        Collider EnsureCollider(Transform t){
            var c=t.GetComponent<Collider>();
            if(!c){
                var mf=t.GetComponent<MeshFilter>();
                if(mf&&mf.sharedMesh){
                    // Convex mesh keeps PhysX stable for ashlar chunks.
                    var mc=t.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh=mf.sharedMesh;mc.convex=true;c=mc;
                }else c=t.gameObject.AddComponent<BoxCollider>();
            }
            ApplyMaterialPhysics(c);
            return c;
        }

        void ApplyMaterialPhysics(Collider c){
            if(!c||!materialProfile)return;
            if(!cachedPhysMat)cachedPhysMat=materialProfile.BuildPhysicsMaterial();
            c.sharedMaterial=cachedPhysMat;
        }

        Vector3 Centroid(List<int> indices){
            Vector3 s=Vector3.zero;int n=0;
            for(int k=0;k<indices.Count;k++){int i=indices[k];if(!alive[i])continue;s+=centers[i];n++;}
            return n>0?s/n:transform.position;
        }

        void TrackBody(Rigidbody rb){
            activeBodies.Add(rb);
            while(activeBodies.Count>maxActiveBodies){
                var old=activeBodies[0];activeBodies.RemoveAt(0);
                if(!old)continue;
                // Prefer sleep over destroying gameplay collision; disable only when far over budget.
                if(old.linearVelocity.sqrMagnitude<.04f){old.Sleep();continue;}
                old.isKinematic=true;
                // Keep colliders so holes/debris still block projectiles at rest.
            }
        }

        static void DestroyPlayAware(Object obj){
            if(!obj)return;
            if(Application.isPlaying)Destroy(obj);
            else DestroyImmediate(obj);
        }

        static Bounds BoundsOf(Transform t){
            var c=t.GetComponent<Collider>();
            if(c)return c.bounds;
            var r=t.GetComponent<Renderer>();
            if(r)return r.bounds;
            return new Bounds(t.position,Vector3.one*.3f);
        }
        static Bounds Expand(Bounds b,float p){b.Expand(p);return b;}
        static float ContactAreaApprox(Bounds a,Bounds b){
            var i=a;i.min=Vector3.Max(a.min,b.min);i.max=Vector3.Min(a.max,b.max);
            if(i.min.x>=i.max.x||i.min.y>=i.max.y||i.min.z>=i.max.z)return 0f;
            float sx=i.max.x-i.min.x,sy=i.max.y-i.min.y,sz=i.max.z-i.min.z;
            return Mathf.Min(sx*sy,Mathf.Min(sy*sz,sx*sz));
        }
        static float EstimateVolume(Transform t){
            var b=BoundsOf(t);return Mathf.Max(.01f,b.size.x*b.size.y*b.size.z);
        }

        void OnDrawGizmosSelected(){
            if(!drawDebug||centers==null)return;
            for(int i=0;i<centers.Length;i++){
                if(!alive[i])continue;
                Gizmos.color=supported!=null&&supported[i]?new Color(.2f,.8f,.3f,.5f):new Color(.9f,.3f,.1f,.6f);
                Gizmos.DrawWireSphere(centers[i],.12f);
            }
            if(graph==null)return;
            Gizmos.color=new Color(1f,.85f,.2f,.35f);
            for(int b=0;b<graph.Bonds.Count;b++){
                var bond=graph.Bonds[b];
                if(!bond.Intact)continue;
                if(!alive[bond.a]||!alive[bond.b])continue;
                Gizmos.DrawLine(centers[bond.a],centers[bond.b]);
            }
        }
    }
}
