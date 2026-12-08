using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Applies server struct_hit/struct_break destruction payloads to matching DestructibleBuilding instances.</summary>
    public static class DestructionNetApplicator {
        public static bool TryApply(string structureId,IReadOnlyDictionary<string,object> payload){
            if(payload==null)return false;
            var building=FindBuilding(structureId);
            if(!building)return false;
            Vector3 point=ReadVec(payload,"ox","oy","oz",building.transform.position+Vector3.up);
            Vector3 dir=new Vector3(ReadF(payload,"dx"),0f,ReadF(payload,"dz"));
            if(dir.sqrMagnitude<.0001f)dir=Vector3.forward;
            dir.Normalize();
            float intensity=Mathf.Max(.2f,ReadF(payload,"intensity",ReadF(payload,"amount",12f)));
            float radius=Mathf.Max(.25f,ReadF(payload,"radius",.8f));
            float impulse=Mathf.Max(1f,ReadF(payload,"impulse",4f));
            string element=ReadS(payload,"element");
            if(string.IsNullOrEmpty(element))element=ReadS(payload,"kind");
            // Authoritative hole set from server when present — avoids PhysX/impact divergence.
            if(payload.TryGetValue("brokenChunkIds",out var raw)&&raw is System.Collections.IEnumerable list){
                var ids=new System.Collections.Generic.List<string>();
                foreach(var o in list)if(o!=null)ids.Add(o.ToString());
                if(ids.Count>0){
                    int n=building.ApplyBrokenChunkIds(ids);
                    if(n>0)return true;
                }
            }
            var impact=new DestructionImpact{
                origin=point-dir,
                point=point,
                normal=-dir,
                direction=dir,
                intensity=intensity,
                radius=radius,
                impulse=impulse,
                element=element,
                damageKind="net",
                source=null
            };
            return building.ApplyImpact(impact);
        }

        static DestructibleBuilding FindBuilding(string structureId){
            if(string.IsNullOrEmpty(structureId))return null;
            foreach(var b in Object.FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None)){
                if(!b)continue;
                if(b.AssetId==structureId||b.name==structureId)return b;
                if(b.gameObject.name.Contains(structureId))return b;
                var st=b.GetComponent<BrawlArcano.World.StructureView>();
                if(st&&st.spec!=null&&st.spec.id==structureId)return b;
            }
            return null;
        }

        static float ReadF(IReadOnlyDictionary<string,object> p,string key,float fallback=0f){
            if(!p.TryGetValue(key,out var v)||v==null)return fallback;
            try{return System.Convert.ToSingle(v);}catch{return fallback;}
        }
        static string ReadS(IReadOnlyDictionary<string,object> p,string key){
            if(!p.TryGetValue(key,out var v)||v==null)return "";
            return v.ToString();
        }
        static Vector3 ReadVec(IReadOnlyDictionary<string,object> p,string x,string y,string z,Vector3 fallback){
            if(!p.ContainsKey(x))return fallback;
            return new Vector3(ReadF(p,x,fallback.x),ReadF(p,y,fallback.y),ReadF(p,z,fallback.z));
        }
    }
}
