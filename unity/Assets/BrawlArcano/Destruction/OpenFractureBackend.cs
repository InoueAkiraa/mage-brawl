using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Optional runtime mesh slice backend placeholder. Wire dgreenheck/OpenFracture here when vendored.
    /// Localized destruction MUST work without this — precomputed chunks + structural graph are primary.
    /// Limitations to honor when integrating: open/self-intersecting meshes, multi-submesh, no joint transfer,
    /// no native local impact fracture, CPU spikes on complex cuts.
    /// </summary>
    public sealed class OpenFractureBackend : IFractureBackend {
        public bool Enabled{get;set;}

        public bool CanFracture(Mesh mesh){
            if(!Enabled||mesh==null)return false;
            // Refuse known-bad topologies without the real library.
            if(!mesh.isReadable)return false;
            if(mesh.subMeshCount>1)return false;
            return false; // not vendored yet — keep false until package lands under ThirdParty/
        }

        public bool TrySlice(Mesh mesh,Plane plane,out Mesh positive,out Mesh negative){
            positive=null;negative=null;
            return false;
        }
    }
}
