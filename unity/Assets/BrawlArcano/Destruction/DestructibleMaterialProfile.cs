using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Physical + visual profile for destructible materials (ART_BIBLE aligned).</summary>
    [CreateAssetMenu(menuName="Brawl Arcano/Destruction/Material Profile")]
    public sealed class DestructibleMaterialProfile : ScriptableObject {
        public string id="stone";
        public float density=2200f;
        public float structuralStrength=1f;
        public float impactStrength=1f;
        public float fragility=.35f;
        public float friction=.6f;
        public float bounciness=.05f;
        public float energyAbsorb=.4f;
        [Range(.05f,1.5f)] public float fractureGrain=.35f;
        public Color interiorColor=new Color(.43f,.39f,.35f,1f);
        public float fireMultiplier=1f;
        public float iceMultiplier=1f;
        public float windMultiplier=1f;
        public float gravityMultiplier=1.1f;
        public float thunderMultiplier=1.15f;
        public float waterMultiplier=.9f;
        public float rockMultiplier=1.05f;
        public float chaosMultiplier=1.25f;
        public float neutralMultiplier=1f;

        public float ElementScale(string element){
            switch(element){
                case "fire": return fireMultiplier;
                case "ice": return iceMultiplier;
                case "wind": return windMultiplier;
                case "gravity": return gravityMultiplier;
                case "thunder": return thunderMultiplier;
                case "water": return waterMultiplier;
                case "rock": return rockMultiplier;
                case "chaos": return chaosMultiplier;
                case "chaos_neutral": return neutralMultiplier;
                // light_lance has structure damage in data/spells.json — treat as focused rock pressure.
                case "light": return rockMultiplier;
                default: return 1f;
            }
        }

        /// <summary>Build a PhysX material from profile friction/restitution (Unity 6 PhysicsMaterial).</summary>
        public PhysicsMaterial BuildPhysicsMaterial(){
            var m=new PhysicsMaterial(id+"_pm"){
                dynamicFriction=Mathf.Clamp01(friction),
                staticFriction=Mathf.Clamp01(friction),
                bounciness=Mathf.Clamp01(bounciness),
                frictionCombine=PhysicsMaterialCombine.Average,
                bounceCombine=PhysicsMaterialCombine.Minimum
            };
            return m;
        }
    }
}
