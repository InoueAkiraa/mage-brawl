using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Stores original chunk poses for future magical reconstruction (architecture prep, not required for v1 gameplay).</summary>
    public sealed class FragmentPoseRegistry {
        public struct Pose {
            public string id;
            public Vector3 localPosition;
            public Quaternion localRotation;
            public Vector3 localScale;
            public string parentId;
        }

        readonly Dictionary<string,Pose> poses=new Dictionary<string,Pose>();
        public int Count=>poses.Count;

        public void Capture(Transform root,IEnumerable<Transform> chunks){
            poses.Clear();
            foreach(var t in chunks){
                if(!t)continue;
                poses[t.name]=new Pose{
                    id=t.name,
                    localPosition=t.localPosition,
                    localRotation=t.localRotation,
                    localScale=t.localScale,
                    parentId=t.parent?t.parent.name:root.name
                };
            }
        }

        public bool TryGet(string id,out Pose pose)=>poses.TryGetValue(id,out pose);

        /// <summary>Restore transform if the chunk GameObject still exists under root hierarchy or world.</summary>
        public int RestoreExisting(Transform root,Transform[] chunks,bool[] aliveFlags){
            int n=0;
            if(chunks==null)return 0;
            for(int i=0;i<chunks.Length;i++){
                var t=chunks[i];
                if(!t||!TryGet(t.name,out var pose))continue;
                t.SetParent(root,true);
                t.localPosition=pose.localPosition;
                t.localRotation=pose.localRotation;
                t.localScale=pose.localScale;
                var rb=t.GetComponent<Rigidbody>();
                if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;rb.useGravity=false;}
                if(aliveFlags!=null&&i<aliveFlags.Length)aliveFlags[i]=true;
                t.gameObject.SetActive(true);
                n++;
            }
            return n;
        }
    }
}
