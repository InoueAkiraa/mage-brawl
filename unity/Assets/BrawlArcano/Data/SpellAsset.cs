using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.Data {
    [CreateAssetMenu(menuName="Brawl Arcano/Feitiço")]
    public sealed class SpellAsset : ScriptableObject {
        public SpellSpec spec;
        public Sprite illustration;
        public Color Color { get { return ColorUtility.TryParseHtmlString(spec.color,out var c)?c:UnityEngine.Color.white; } }
    }
}
