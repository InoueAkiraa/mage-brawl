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
            string spellId=ReadS(payload,"spellId");
            if(string.IsNullOrEmpty(spellId))spellId=ReadS(payload,"kind");
            // Authoritative hole set from server when present — avoids PhysX/impact divergence.
            // brokenCenters map authored damage_* ashlar (Block_DamageLower_*) when ids do not match.
            var ids=new System.Collections.Generic.List<string>();
            if(payload.TryGetValue("brokenChunkIds",out var raw)&&raw is System.Collections.IEnumerable list){
                foreach(var o in list)if(o!=null)ids.Add(o.ToString());
            }
            var centers=ReadCenters(payload,"brokenCenters");
            if(ids.Count>0||centers.Count>0){
                // Authoritative softener residual from server (late-join / multi-hit mortar parity).
                // When present, skip local ApplyElementPrep to avoid double-weakening survivors.
                var scales=ReadSoftenerScales(payload,"softenScales");
                var severed=ReadStringList(payload,"severedBonds");
                if(scales.Count>0||severed.Count>0)
                    building.ApplyAuthoritativeSoftener(scales,severed);
                else
                    DestructionSpellRouter.ApplyElementPrep(building,point,radius,element);
                int n=building.ApplyAuthoritativeBreaks(ids,centers);
                if(n>0)return true;
            }
            // Same wind cut / quake / tele path as SpellCombat + Lab when hole list empty/mismatched.
            var req=new DestructionSpellRouter.Request{
                hitPoint=point,
                blast=dir,
                origin=point-dir,
                intensity=intensity,
                radius=radius,
                element=element,
                spellId=spellId,
                source=null
            };
            if(DestructionSpellRouter.Apply(building,req))return true;
            // Last resort if router declined (e.g. zero intensity): raw impact with impulse.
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

        static System.Collections.Generic.List<Vector3> ReadCenters(IReadOnlyDictionary<string,object> p,string key){
            var result=new System.Collections.Generic.List<Vector3>();
            if(!p.TryGetValue(key,out var raw)||raw==null)return result;
            if(raw is System.Collections.IEnumerable list){
                foreach(var item in list){
                    if(item==null)continue;
                    if(item is Vector3 v3){result.Add(v3);continue;}
                    if(item is System.Collections.IDictionary dict){
                        float x=DictF(dict,"x"),y=DictF(dict,"y"),z=DictF(dict,"z");
                        result.Add(new Vector3(x,y,z));
                        continue;
                    }
                    // Colyseus / JSON.NET often boxes as Dictionary<string,object>
                    var props=item.GetType().GetProperties();
                    float px=0,py=0,pz=0;bool ok=false;
                    foreach(var prop in props){
                        if(prop.Name=="x"||prop.Name=="X"){px=ToF(prop.GetValue(item));ok=true;}
                        if(prop.Name=="y"||prop.Name=="Y")py=ToF(prop.GetValue(item));
                        if(prop.Name=="z"||prop.Name=="Z")pz=ToF(prop.GetValue(item));
                    }
                    if(ok)result.Add(new Vector3(px,py,pz));
                }
            }
            return result;
        }

        static float DictF(System.Collections.IDictionary dict,string key){
            if(!dict.Contains(key)||dict[key]==null)return 0f;
            return ToF(dict[key]);
        }
        static float ToF(object v){
            try{return System.Convert.ToSingle(v);}catch{return 0f;}
        }

        static System.Collections.Generic.List<string> ReadStringList(IReadOnlyDictionary<string,object> p,string key){
            var result=new System.Collections.Generic.List<string>();
            if(!p.TryGetValue(key,out var raw)||raw==null)return result;
            if(raw is System.Collections.IEnumerable list){
                foreach(var o in list)if(o!=null)result.Add(o.ToString());
            }
            return result;
        }

        /// <summary>Accepts [{name,scale}|{n,s}, ...] or { name: scale } maps from Colyseus/JSON.</summary>
        static System.Collections.Generic.List<KeyValuePair<string,float>> ReadSoftenerScales(
            IReadOnlyDictionary<string,object> p,string key
        ){
            var result=new System.Collections.Generic.List<KeyValuePair<string,float>>();
            if(!p.TryGetValue(key,out var raw)||raw==null)return result;
            if(raw is System.Collections.IDictionary map){
                foreach(System.Collections.DictionaryEntry e in map){
                    if(e.Key==null||e.Value==null)continue;
                    result.Add(new KeyValuePair<string,float>(e.Key.ToString(),ToF(e.Value)));
                }
                return result;
            }
            if(raw is System.Collections.IEnumerable list){
                foreach(var item in list){
                    if(item==null)continue;
                    if(item is System.Collections.IDictionary dict){
                        string name=dict.Contains("name")&&dict["name"]!=null?dict["name"].ToString()
                            :(dict.Contains("n")&&dict["n"]!=null?dict["n"].ToString():"");
                        float scale=dict.Contains("scale")?DictF(dict,"scale"):DictF(dict,"s");
                        if(!string.IsNullOrEmpty(name))result.Add(new KeyValuePair<string,float>(name,scale));
                        continue;
                    }
                    var props=item.GetType().GetProperties();
                    string nm="";float sc=1f;
                    foreach(var prop in props){
                        if(prop.Name=="name"||prop.Name=="n"||prop.Name=="Name")nm=prop.GetValue(item)?.ToString()??"";
                        if(prop.Name=="scale"||prop.Name=="s"||prop.Name=="Scale")sc=ToF(prop.GetValue(item));
                    }
                    if(!string.IsNullOrEmpty(nm))result.Add(new KeyValuePair<string,float>(nm,sc));
                }
            }
            return result;
        }
    }
}
