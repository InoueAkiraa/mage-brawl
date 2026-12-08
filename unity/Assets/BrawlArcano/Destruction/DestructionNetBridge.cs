using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Applies online struct_hit/struct_break/destruction_sync payloads. Call HandleMessage from the session host
    /// (avoids Runtime↔Networking asmdef cycles).
    /// </summary>
    public sealed class DestructionNetBridge : MonoBehaviour {
        DestructionStateLog log;

        void Awake(){
            log=GetComponent<DestructionStateLog>()??gameObject.AddComponent<DestructionStateLog>();
        }

        public void HandleMessage(string type,IReadOnlyDictionary<string,object> payload){
            if(payload==null)return;
            if(type=="destruction_sync"){
                ApplySync(payload);
                return;
            }
            if(type!="struct_hit"&&type!="struct_break")return;
            ApplyOne(payload);
        }

        void ApplySync(IReadOnlyDictionary<string,object> payload){
            if(!payload.TryGetValue("events",out var raw)||raw==null)return;
            int n=0;
            if(raw is IEnumerable list){
                foreach(var item in list){
                    if(item is IReadOnlyDictionary<string,object> dict){if(ApplyOne(dict))n++;}
                    else if(item is IDictionary plain){
                        var wrap=new Dictionary<string,object>();
                        foreach(DictionaryEntry e in plain)if(e.Key!=null)wrap[e.Key.ToString()]=e.Value;
                        if(ApplyOne(wrap))n++;
                    }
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
