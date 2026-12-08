using UnityEngine;

namespace BrawlArcano.Destruction {
    public enum DestructionQualityTier{Low,Medium,High,Ultra}

    [CreateAssetMenu(menuName="Brawl Arcano/Destruction/Quality Profile")]
    public sealed class DestructionQualityProfile : ScriptableObject {
        public DestructionQualityTier tier=DestructionQualityTier.High;
        public int maxActiveBodies=96;
        public int maxCosmeticDebris=48;
        public float simulationDistance=48f;
        public float secondaryFractureBudget=.35f;
        public float particleScale=1f;
        [Tooltip("Must not change essential multiplayer-authoritative hole outcomes.")]
        public bool preserveGameplayHoles=true;

        public static DestructionQualityProfile CreateRuntime(DestructionQualityTier tier){
            var p=CreateInstance<DestructionQualityProfile>();
            p.tier=tier;
            switch(tier){
                case DestructionQualityTier.Low:p.maxActiveBodies=32;p.maxCosmeticDebris=12;p.simulationDistance=24f;p.secondaryFractureBudget=.1f;p.particleScale=.45f;break;
                case DestructionQualityTier.Medium:p.maxActiveBodies=64;p.maxCosmeticDebris=28;p.simulationDistance=36f;p.secondaryFractureBudget=.22f;p.particleScale=.75f;break;
                case DestructionQualityTier.High:p.maxActiveBodies=96;p.maxCosmeticDebris=48;p.simulationDistance=48f;p.secondaryFractureBudget=.35f;p.particleScale=1f;break;
                case DestructionQualityTier.Ultra:p.maxActiveBodies=160;p.maxCosmeticDebris=80;p.simulationDistance=64f;p.secondaryFractureBudget=.55f;p.particleScale=1.2f;break;
            }
            return p;
        }
    }
}
