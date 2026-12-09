using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Optional runtime mesh fracture (OpenFracture etc). Localized destruction works without this.</summary>
    public interface IFractureBackend {
        bool CanFracture(Mesh mesh);
        /// <summary>Returns false when backend declines; caller keeps precomputed chunks.</summary>
        /// <param name="plane">Cut plane in the mesh's local space (same as MeshFilter.sharedMesh).</param>
        bool TrySlice(Mesh mesh,Plane plane,out Mesh positive,out Mesh negative);
    }

    /// <summary>No-op backend — precomputed chunks + structural graph handle destruction.</summary>
    public sealed class NullFractureBackend : IFractureBackend {
        public static readonly NullFractureBackend Instance=new NullFractureBackend();
        public bool CanFracture(Mesh mesh)=>false;
        public bool TrySlice(Mesh mesh,Plane plane,out Mesh positive,out Mesh negative){positive=null;negative=null;return false;}
    }
}
