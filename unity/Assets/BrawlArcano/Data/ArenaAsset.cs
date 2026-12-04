using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.Data {
    [CreateAssetMenu(menuName="Brawl Arcano/Arena")]
    public sealed class ArenaAsset : ScriptableObject {
        public ArenaSpec spec;
        public GameObject prefab;
    }
}
