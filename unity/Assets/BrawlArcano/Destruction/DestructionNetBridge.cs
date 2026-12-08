using System.Collections;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Applies online struct_hit/struct_break/destruction_sync payloads. Call HandleMessage from the session host
    /// (avoids Runtime↔Networking asmdef cycles). Also spawns/despawns temporary ice cover from wall_placed/wall_break.
    /// Live icewalls for late joiners come from schema seed + wall_placed; sync never revives dead walls from ox-only events.
    /// </summary>
    public sealed class DestructionNetBridge : MonoBehaviour {
        DestructionStateLog log;
        readonly Dictionary<string,StructureView> onlineIce=new Dictionary<string,StructureView>();
        /// <summary>Hole events that arrived before the wall was seeded/spawned (sync races seed).</summary>
        readonly Dictionary<string,List<IReadOnlyDictionary<string,object>>> pendingIceHoles=
            new Dictionary<string,List<IReadOnlyDictionary<string,object>>>();

        void Awake(){
            log=GetComponent<DestructionStateLog>()??gameObject.AddComponent<DestructionStateLog>();
        }

        public void HandleMessage(string type,IReadOnlyDictionary<string,object> payload){
            if(payload==null)return;
            if(type=="destruction_sync"){
                ApplySync(payload);
                return;
            }
            if(type=="wall_placed"){
                EnsureOnlineIceWall(payload);
                return;
            }
            if(type=="wall_break"){
                // Apply final ashlar holes if present, then despawn the temporary cover (TTL or shatter).
                ApplyOne(payload);
                DespawnOnlineIceWall(payload);
                return;
            }
            if(type!="struct_hit"&&type!="struct_break")return;
            // Only temporary ice cover uses wall ids (w*); never spawn/despawn permanent arena structures here.
            string wallId=ReadS(payload,"id");
            if(IsTempWallId(wallId)){
                if(type=="struct_hit"&&HasExplicitWallPose(payload))
                    EnsureOnlineIceWall(payload); // missed wall_placed but pose is authoritative
                if(HasIceCover(wallId))ApplyOne(payload);
                else if(type=="struct_hit")QueuePendingIceHole(payload);
                if(type=="struct_break")DespawnOnlineIceWall(payload);
                return;
            }
            ApplyOne(payload);
        }

        static bool IsTempWallId(string id)=>!string.IsNullOrEmpty(id)&&id.StartsWith("w");

        /// <summary>True when payload carries wall placement fields (not merely blast ox/oy/oz).</summary>
        public static bool HasExplicitWallPose(IReadOnlyDictionary<string,object> payload){
            if(payload==null)return false;
            return payload.ContainsKey("x")||payload.ContainsKey("w")||payload.ContainsKey("h");
        }

        bool HasIceCover(string id){
            if(string.IsNullOrEmpty(id))return false;
            if(onlineIce.TryGetValue(id,out var v)&&v)return true;
            return FindStructure(id)!=null;
        }

        /// <summary>Spawn temporary ice cover from wall_placed / late-join schema / pose-rich hits.</summary>
        public void EnsureOnlineIceWall(IReadOnlyDictionary<string,object> payload){
            string id=ReadS(payload,"id");
            if(string.IsNullOrEmpty(id))return;
            if(onlineIce.TryGetValue(id,out var existing)&&existing){
                FlushPendingIceHoles(id);
                return;
            }
            if(FindStructure(id)){
                FlushPendingIceHoles(id);
                return;
            }
            // Refuse ox-only sync/hit — that recreates dead walls at the blast point with default size.
            if(!HasExplicitWallPose(payload)){
                QueuePendingIceHole(payload);
                return;
            }
            var art=ResolveArt();
            var arena=Object.FindFirstObjectByType<ArenaRuntime>();
            if(!art||!arena)return;
            float x=ReadF(payload,"x"),y=ReadF(payload,"y"),z=ReadF(payload,"z");
            float ry=ReadF(payload,"ry"),w=ReadF(payload,"w",3.2f),d=ReadF(payload,"d",.55f),h=ReadF(payload,"h",2.4f);
            float hp=ReadF(payload,"hp",80f);
            if(w<.1f)w=3.2f;if(d<.05f)d=.55f;if(h<.1f)h=2.4f;
            var spec=new StructureSpec{
                id=id,kind="icewall",shape="box",
                x=x,y=y,z=z,ry=ry,w=w,d=d,h=h,hp=hp
            };
            var view=ArenaFactory.CreateStructure(spec,art,arena.transform,true);
            view.Initialize();
            arena.Cover.Add(view);
            onlineIce[id]=view;
            FlushPendingIceHoles(id);
        }

        void QueuePendingIceHole(IReadOnlyDictionary<string,object> payload){
            string id=ReadS(payload,"id");
            if(!IsTempWallId(id))return;
            if(!pendingIceHoles.TryGetValue(id,out var list)){
                list=new List<IReadOnlyDictionary<string,object>>();
                pendingIceHoles[id]=list;
            }
            list.Add(payload);
        }

        void FlushPendingIceHoles(string id){
            if(!pendingIceHoles.TryGetValue(id,out var list))return;
            pendingIceHoles.Remove(id);
            foreach(var p in list)ApplyOne(p);
        }

        void DespawnOnlineIceWall(IReadOnlyDictionary<string,object> payload){
            string id=ReadS(payload,"id");
            if(!IsTempWallId(id))return;
            pendingIceHoles.Remove(id);
            StructureView view=null;
            if(onlineIce.TryGetValue(id,out var tracked))view=tracked;
            if(!view){
                view=FindStructure(id);
                if(view&&!view.temporary)view=null;
            }
            onlineIce.Remove(id);
            if(!view)return;
            var arena=Object.FindFirstObjectByType<ArenaRuntime>();
            arena?.Cover.Remove(view);
            if(view.collision)view.collision.enabled=false;
            Object.Destroy(view.gameObject);
        }

        static StructureView FindStructure(string id){
            foreach(var st in Object.FindObjectsByType<StructureView>(FindObjectsSortMode.None))
                if(st&&st.spec!=null&&st.spec.id==id)return st;
            return null;
        }

        static ArtCatalog ResolveArt(){
            var session=Object.FindFirstObjectByType<BrawlArcano.Gameplay.TrainingSession>();
            if(session&&session.art)return session.art;
            return Resources.Load<ArtCatalog>("ArtCatalog");
        }

        static float ReadF(IReadOnlyDictionary<string,object> p,string key,float fallback=0f){
            if(!p.TryGetValue(key,out var v)||v==null)return fallback;
            try{return System.Convert.ToSingle(v);}catch{return fallback;}
        }
        static string ReadS(IReadOnlyDictionary<string,object> p,string key){
            if(!p.TryGetValue(key,out var v)||v==null)return "";
            return v.ToString();
        }

        void ApplySync(IReadOnlyDictionary<string,object> payload){
            if(!payload.TryGetValue("events",out var raw)||raw==null)return;
            int n=0;
            if(raw is IEnumerable list){
                foreach(var item in list){
                    IReadOnlyDictionary<string,object> dict=null;
                    if(item is IReadOnlyDictionary<string,object> d)dict=d;
                    else if(item is IDictionary plain){
                        var wrap=new Dictionary<string,object>();
                        foreach(DictionaryEntry e in plain)if(e.Key!=null)wrap[e.Key.ToString()]=e.Value;
                        dict=wrap;
                    }
                    if(dict==null)continue;
                    string id=ReadS(dict,"id");
                    if(IsTempWallId(id)){
                        // Never spawn ghosts from historical ox-only events. Live walls are
                        // seeded from state.walls; pending holes flush after Ensure/seed.
                        if(HasIceCover(id)){if(ApplyOne(dict))n++;}
                        else QueuePendingIceHole(dict);
                        continue;
                    }
                    if(ApplyOne(dict))n++;
                }
            }
            Debug.Log($"[DestructionNet] destruction_sync applied {n} events");
        }

        bool ApplyOne(IReadOnlyDictionary<string,object> payload){
            string id=payload.TryGetValue("id",out var v)&&v!=null?v.ToString():"";
            if(string.IsNullOrEmpty(id))return false;
            bool ok=DestructionNetApplicator.TryApply(id,payload);
            if(payload.TryGetValue("brokenChunkIds",out var raw)&&raw is IEnumerable list){
                var ids=new List<string>();
                foreach(var o in list)if(o!=null)ids.Add(o.ToString());
                if(ids.Count>0){
                    var dummy=new DestructionNetEvent{buildingInstanceId=id,brokenChunkIds=ids.ToArray(),element=payload.TryGetValue("element",out var e)?e?.ToString():""};
                    log?.Record(id,ids,dummy);
                }
            }
            return ok;
        }
    }
}
