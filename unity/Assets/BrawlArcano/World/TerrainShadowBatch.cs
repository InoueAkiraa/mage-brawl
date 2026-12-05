using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>One exact opaque shadow draw for the intact surface, rather
    /// than one draw per material. Damaged stages use their original caster
    /// so no extra meshes are needed for the three fracture states.</summary>
    public sealed class TerrainShadowBatch:MonoBehaviour {
        public MeshRenderer source,shadow;
        public MeshFilter proxy;
        public int mergedSlots;
        public bool Active=>shadow&&shadow.gameObject.activeSelf&&shadow.gameObject.activeInHierarchy;
        public void Present(int stage,bool enabled,bool releaseCpu){
            bool use=enabled&&stage==0;
            source.shadowCastingMode=use?ShadowCastingMode.Off:ShadowCastingMode.On;
            shadow.gameObject.SetActive(use);
            if(use&&releaseCpu&&proxy.sharedMesh.isReadable)proxy.sharedMesh.UploadMeshData(true);
        }
    }
}
