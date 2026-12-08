using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Session log of broken chunk ids per building for late join / reconstruct divergence.
    /// Server can eventually snapshot this; locally it accumulates from ApplyImpact / net events.
    /// </summary>
    public sealed class DestructionStateLog : MonoBehaviour {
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
    }
}
