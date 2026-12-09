using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Optional runtime mesh slice via vendored OpenFracture (com.dgreenheck.openfracture @ 6d0ddff).
    /// Localized destruction still uses precomputed chunks; this complements wind-blade style cuts.
    /// Limits: open/self-intersecting meshes, multi-submesh, no joint transfer, CPU cost on complex cuts.
    /// </summary>
    public sealed class OpenFractureBackend : IFractureBackend {
        public bool Enabled{get;set;}=true;

        public bool CanFracture(Mesh mesh){
            if(!Enabled||mesh==null)return false;
            if(mesh.subMeshCount>1)return false;
            // Unity 6 EditMode may report isReadable=false on freshly allocated Mesh even when
            // vertices are accessible — probe access instead of trusting the flag alone.
            Vector3[] verts;
            int[] tris;
            try{
                verts=mesh.vertices;
                tris=mesh.triangles;
            }catch{
                return false;
            }
            if(verts==null||verts.Length<4||tris==null||tris.Length<3)return false;
            return true;
        }

        public bool TrySlice(Mesh mesh,Plane plane,out Mesh positive,out Mesh negative){
            positive=null;negative=null;
            if(!CanFracture(mesh))return false;
            try{
                var data=new FragmentData(mesh);
                // Plane must already be mesh-local (DestructibleBuilding converts world→local).
                // Closest point on plane to mesh bounds center keeps the slice through the volume.
                Vector3 pointOnPlane=plane.ClosestPointOnPlane(mesh.bounds.center);
                Vector3 normal=plane.normal.sqrMagnitude>.0001f?plane.normal.normalized:Vector3.up;
                MeshSlicer.Slice(
                    data,
                    normal,
                    pointOnPlane,
                    Vector2.one,
                    Vector2.zero,
                    out var top,
                    out var bottom);
                if(top==null||bottom==null)return false;
                positive=top.ToMesh();
                negative=bottom.ToMesh();
                if(positive)positive.name=mesh.name+"_pos";
                if(negative)negative.name=mesh.name+"_neg";
                return positive!=null&&negative!=null;
            }catch(System.Exception ex){
                Debug.LogWarning($"[OpenFractureBackend] slice failed: {ex.Message}");
                positive=null;negative=null;
                return false;
            }
        }
    }
}
