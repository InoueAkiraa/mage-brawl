using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Applies online struct_hit/struct_break payloads. Call HandleMessage from the session host
    /// (avoids Runtime↔Networking asmdef cycles).
    /// </summary>
    public sealed class DestructionNetBridge : MonoBehaviour {
        DestructionStateLog log;

        void Awake(){
            log=GetComponent<DestructionStateLog>()??gameObject.AddComponent<DestructionStateLog>();
        }

        public void HandleMessage(string type,IReadOnlyDictionary<string,object> payload){
            if(type!="struct_hit"&&type!="struct_break")return;
            if(payload==null)return;
            string id=payload.TryGetValue("id",out var v)&&v!=null?v.ToString():"";
            if(string.IsNullOrEmpty(id))return;
            DestructionNetApplicator.TryApply(id,payload);
            if(payload.TryGetValue("brokenChunkIds",out var raw)&&raw is System.Collections.IEnumerable list){
                var ids=new List<string>();
                foreach(var o in list)if(o!=null)ids.Add(o.ToString());
                if(ids.Count>0){
                    var dummy=new DestructionNetEvent{buildingInstanceId=id,brokenChunkIds=ids.ToArray(),element=payload.TryGetValue("element",out var e)?e?.ToString():""};
                    log?.Record(id,ids,dummy);
                }
            }
        }
    }
}
