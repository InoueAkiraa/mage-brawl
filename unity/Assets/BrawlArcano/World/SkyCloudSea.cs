using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Scenic density data for the actual depth-clipped atmospheric
    /// pass. No proxy mesh, rigidbody, trigger, collider or damage rule.</summary>
    public sealed class SkyCloudSea:MonoBehaviour {
        public Texture3D density;
        public const float NearCeiling=-5.5f;
        public const float MaxDistance=232f;
        public const float ScenicRadius=45f;
    }
}
