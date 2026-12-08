using System.Collections.Generic;
using System;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Session log of broken chunk ids per building for late join / reconstruct divergence.
    /// Server can eventually snapshot this; locally it accumulates from ApplyImpact / net events.
    /// </summary>
    public sealed class DestructionStateLog : MonoBehaviour {
        [Serializable] struct Snapshot {
            public List<BuildingBroken> buildings;
        }
        [Serializable] struct BuildingBroken {
            public string id;
            public List<string> broken;
        }

        public static DestructionStateLog Instance{get;private set;}
        readonly Dictionary<string,HashSet<string>> broken=new Dictionary<string,HashSet<string>>();
        readonly List<DestructionNetEvent> history=new List<DestructionNetEvent>(128);

        void Awake(){
            if(Instance&&Instance!=this){Destroy(this);return;}
            Instance=this;
        }

        void OnDestroy(){if(Instance==this)Instance=null;}

        public void Record(string buildingId,IEnumerable<string> chunkIds,in DestructionNetEvent evt){
            if(string.IsNullOrEmpty(buildingId)||chunkIds==null)return;
            if(!broken.TryGetValue(buildingId,out var set)){set=new HashSet<string>();broken[buildingId]=set;}
            foreach(var id in chunkIds)if(!string.IsNullOrEmpty(id))set.Add(id);
            history.Add(evt);
            if(history.Count>512)history.RemoveRange(0,history.Count-512);
        }

        public bool TryGetBroken(string buildingId,out HashSet<string> ids)=>broken.TryGetValue(buildingId,out ids);

        public IReadOnlyList<DestructionNetEvent> History=>history;

        /// <summary>Apply compacted broken set to a building (late join).</summary>
        public int ApplyTo(DestructibleBuilding building){
            if(!building)return 0;
            string key=building.AssetId;
            if(string.IsNullOrEmpty(key))key=building.name;
            if(!broken.TryGetValue(key,out var set)||set.Count==0){
                // also try instance name
                if(!broken.TryGetValue(building.name,out set)||set.Count==0)return 0;
            }
            return building.ApplyBrokenChunkIds(set);
        }

        public void Clear(){broken.Clear();history.Clear();}

        /// <summary>Compact JSON snapshot for late join (no StructureState schema change).</summary>
        public string ExportSnapshotJson(){
            var snap=new Snapshot{buildings=new List<BuildingBroken>(broken.Count)};
            foreach(var kv in broken){
                if(string.IsNullOrEmpty(kv.Key)||kv.Value==null||kv.Value.Count==0)continue;
                var ids=new List<string>(kv.Value);
                ids.Sort(StringComparer.Ordinal);
                snap.buildings.Add(new BuildingBroken{id=kv.Key,broken=ids});
            }
            snap.buildings.Sort((a,b)=>string.CompareOrdinal(a.id,b.id));
            return JsonUtility.ToJson(snap);
        }

        /// <summary>Merge a snapshot produced by ExportSnapshotJson (best-effort parser).</summary>
        public void ImportSnapshotJson(string json){
            if(string.IsNullOrEmpty(json))return;
            try{
                var snap=JsonUtility.FromJson<Snapshot>(json);
                if(snap.buildings!=null&&snap.buildings.Count>0){
                    for(int i=0;i<snap.buildings.Count;i++){
                        var e=snap.buildings[i];
                        if(string.IsNullOrEmpty(e.id)||e.broken==null||e.broken.Count==0)continue;
                        Record(e.id,e.broken,default);
                    }
                    return;
                }
            }catch{}
            // Backward compatibility for legacy {"buildings":{"id":["chunk"]}} snapshots.
            ImportLegacySnapshot(json);
        }

        void ImportLegacySnapshot(string json){
            int i=0;
            while(i<json.Length){
                int keyStart=json.IndexOf('"',i);
                if(keyStart<0)break;
                int keyEnd=json.IndexOf('"',keyStart+1);
                if(keyEnd<0)break;
                string key=json.Substring(keyStart+1,keyEnd-keyStart-1);
                if(key=="buildings"){i=keyEnd+1;continue;}
                int arr=json.IndexOf('[',keyEnd);
                int arrEnd=arr>=0?json.IndexOf(']',arr):-1;
                if(arr<0||arrEnd<0){i=keyEnd+1;continue;}
                if(key.Length>0){
                    var list=new List<string>();
                    int p=arr+1;
                    while(p<arrEnd){
                        int a=json.IndexOf('"',p);if(a<0||a>=arrEnd)break;
                        int b=json.IndexOf('"',a+1);if(b<0||b>arrEnd)break;
                        list.Add(json.Substring(a+1,b-a-1));
                        p=b+1;
                    }
                    if(list.Count>0)Record(key,list,default);
                }
                i=arrEnd+1;
            }
        }
    }
}
