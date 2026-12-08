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
    /// </summary>
    public sealed class DestructionNetBridge : MonoBehaviour {
        DestructionStateLog log;
        readonly Dictionary<string,StructureView> onlineIce=new Dictionary<string,StructureView>();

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
                // Apply final ashlar holes if present, then despawn the temporary cover.
                ApplyOne(payload);
                DespawnOnlineIceWall(payload);
                return;
            }
            if(type!="struct_hit"&&type!="struct_break")return;
            // Only temporary ice cover uses wall ids (w*); never spawn/despawn permanent arena structures here.
            if(IsTempWallId(ReadS(payload,"id"))){
                if(type=="struct_hit")EnsureOnlineIceWall(payload); // late packet if wall_placed was missed
                ApplyOne(payload);
                if(type=="struct_break")DespawnOnlineIceWall(payload);
                return;
            }
            ApplyOne(payload);
        }

        static bool IsTempWallId(string id)=>!string.IsNullOrEmpty(id)&&id.StartsWith("w");

        /// <summary>Spawn temporary ice cover from wall_placed / late-join schema / sync events.</summary>
        public void EnsureOnlineIceWall(IReadOnlyDictionary<string,object> payload){
            string id=ReadS(payload,"id");
            if(string.IsNullOrEmpty(id))return;
            if(onlineIce.TryGetValue(id,out var existing)&&existing)return;
            if(FindStructure(id))return; // already present (local caster / prior spawn)
            var art=ResolveArt();
            var arena=Object.FindFirstObjectByType<ArenaRuntime>();
            if(!art||!arena)return;
            // Prefer explicit x/y/z; destruction_sync may only carry ox/oy/oz from the blast.
            float x=ReadF(payload,"x",ReadF(payload,"ox"));
            float y=ReadF(payload,"y",ReadF(payload,"oy"));
            float z=ReadF(payload,"z",ReadF(payload,"oz"));
            float ry=ReadF(payload,"ry"),w=ReadF(payload,"w",3.2f),d=ReadF(payload,"d",.55f),h=ReadF(payload,"h",2.4f);
            float hp=ReadF(payload,"hp",80f);
            // Minimal wall_placed / struct_hit may omit size — keep a playable default envelope.
            if(w<.1f)w=3.2f;if(d<.05f)d=.55f;if(h<.1f)h=2.4f;
            var spec=new StructureSpec{
                id=id,kind="icewall",shape="box",
                x=x,y=y,z=z,ry=ry,w=w,d=d,h=h,hp=hp
            };
            var view=ArenaFactory.CreateStructure(spec,art,arena.transform,true);
            view.Initialize();
            arena.Cover.Add(view);
            onlineIce[id]=view;
        }

        void DespawnOnlineIceWall(IReadOnlyDictionary<string,object> payload){
            string id=ReadS(payload,"id");
            if(!IsTempWallId(id))return;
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
                    // Late joiners never saw wall_placed — ensure temp ice cover before hole apply.
                    if(IsTempWallId(ReadS(dict,"id")))EnsureOnlineIceWall(dict);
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
