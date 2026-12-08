using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Instance-scoped pool for empty debris hosts / markers.
    /// Cosmetic chips/dust should use <see cref="DestructionDebrisPool"/> (shared, typed).
    /// Does not pool gameplay structural chunks.
    /// </summary>
    public sealed class DebrisPool {
        readonly Stack<GameObject> free=new Stack<GameObject>(32);
        readonly Transform root;
        readonly int capacity;

        public DebrisPool(Transform parent,int capacity=48){
            this.capacity=Mathf.Max(8,capacity);
            var go=new GameObject("DebrisPool");
            go.transform.SetParent(parent,false);
            root=go.transform;
        }

        public GameObject Rent(string name="Debris"){
            GameObject g;
            if(free.Count>0){g=free.Pop();g.SetActive(true);}
            else g=new GameObject(name);
            g.transform.SetParent(null,true);
            return g;
        }

        public void Return(GameObject g){
            if(!g)return;
            if(free.Count>=capacity){Object.Destroy(g);return;}
            var rb=g.GetComponent<Rigidbody>();
            if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;}
            g.SetActive(false);
            g.transform.SetParent(root,false);
            free.Push(g);
        }

        /// <summary>Convenience: burst cosmetic FX through the shared typed pool.</summary>
        public void BurstCosmetic(Vector3 point,Vector3 normal,string material,int shards,float scale=1f)=>
            DestructionFeedback.Burst(point,normal,material,shards,scale);
    }
}
