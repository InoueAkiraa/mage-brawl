using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Shared material profiles (ART_BIBLE). Resources optional; runtime defaults always available.</summary>
    public static class DestructibleMaterialCatalog {
        static readonly Dictionary<string,DestructibleMaterialProfile> cache=new Dictionary<string,DestructibleMaterialProfile>();

        public static DestructibleMaterialProfile Get(string id){
            if(string.IsNullOrEmpty(id))id="stone";
            if(cache.TryGetValue(id,out var cached)&&cached)return cached;
            var fromRes=Resources.Load<DestructibleMaterialProfile>("Destruction/Materials/"+id);
            if(fromRes){cache[id]=fromRes;return fromRes;}
            var created=CreateDefault(id);
            cache[id]=created;
            return created;
        }

        static DestructibleMaterialProfile CreateDefault(string id){
            var p=ScriptableObject.CreateInstance<DestructibleMaterialProfile>();
            p.name="Runtime_"+id;
            p.id=id;
            // Element multipliers must match server destructionChunks.elementIntensityScale tables.
            switch(id){
                case "wood":
                    p.density=700;p.structuralStrength=.72f;p.impactStrength=.65f;p.fragility=.48f;
                    p.friction=.55f;p.bounciness=.08f;p.energyAbsorb=.55f;p.fractureGrain=.55f;
                    p.interiorColor=new Color(.35f,.24f,.16f);
                    p.fireMultiplier=1.55f;p.waterMultiplier=1.15f;p.iceMultiplier=1f;
                    p.windMultiplier=1.05f;p.thunderMultiplier=1.1f;p.rockMultiplier=1.05f;
                    p.gravityMultiplier=1.1f;p.chaosMultiplier=1.25f;
                    break;
                case "ice":
                    p.density=920;p.structuralStrength=.45f;p.impactStrength=.4f;p.fragility=.72f;
                    p.friction=.15f;p.bounciness=.12f;p.energyAbsorb=.25f;p.fractureGrain=.28f;
                    p.interiorColor=new Color(.55f,.72f,.82f);
                    p.fireMultiplier=1.6f;p.iceMultiplier=.7f;p.waterMultiplier=.95f;
                    p.windMultiplier=1f;p.thunderMultiplier=1.2f;p.rockMultiplier=1.05f;
                    p.gravityMultiplier=1.1f;p.chaosMultiplier=1.25f;
                    break;
                case "glass":
                    // Server maps glass → crystal bucket for elementIntensityScale.
                    p.density=2500;p.structuralStrength=.25f;p.impactStrength=.2f;p.fragility=.92f;
                    p.friction=.2f;p.bounciness=.05f;p.energyAbsorb=.12f;p.fractureGrain=.18f;
                    p.interiorColor=new Color(.7f,.82f,.85f);
                    p.fireMultiplier=1.05f;p.iceMultiplier=1.1f;p.waterMultiplier=.9f;
                    p.windMultiplier=1f;p.thunderMultiplier=1.45f;p.rockMultiplier=1.15f;
                    p.gravityMultiplier=1.1f;p.chaosMultiplier=1.3f;
                    break;
                case "crystal":
                    p.density=2600;p.structuralStrength=.9f;p.impactStrength=.8f;p.fragility=.55f;
                    p.friction=.4f;p.bounciness=.15f;p.energyAbsorb=.3f;p.fractureGrain=.25f;
                    p.interiorColor=new Color(.2f,.55f,.52f);
                    p.fireMultiplier=1.05f;p.iceMultiplier=1.1f;p.waterMultiplier=.9f;
                    p.windMultiplier=1f;p.thunderMultiplier=1.45f;p.rockMultiplier=1.15f;
                    p.gravityMultiplier=1.1f;p.chaosMultiplier=1.3f;
                    break;
                case "metal":
                    p.density=7800;p.structuralStrength=1.6f;p.impactStrength=1.4f;p.fragility=.18f;
                    p.friction=.45f;p.bounciness=.08f;p.energyAbsorb=.65f;p.fractureGrain=.42f;
                    p.interiorColor=new Color(.45f,.42f,.4f);p.fireMultiplier=.7f;p.rockMultiplier=.85f;
                    break;
                case "ceramic":
                    p.density=1800;p.structuralStrength=.4f;p.impactStrength=.35f;p.fragility=.78f;
                    p.friction=.5f;p.bounciness=.04f;p.energyAbsorb=.22f;p.fractureGrain=.22f;
                    p.interiorColor=new Color(.55f,.42f,.35f);
                    break;
                default:
                    p.id="stone";
                    p.density=2200;p.structuralStrength=1f;p.impactStrength=1f;p.fragility=.32f;
                    p.friction=.62f;p.bounciness=.04f;p.energyAbsorb=.42f;p.fractureGrain=.38f;
                    p.interiorColor=new Color(.43f,.39f,.35f);
                    p.fireMultiplier=1f;p.iceMultiplier=1.05f;p.waterMultiplier=.9f;
                    p.windMultiplier=1f;p.thunderMultiplier=1.15f;p.rockMultiplier=1.05f;
                    p.gravityMultiplier=1.1f;p.chaosMultiplier=1.25f;
                    break;
            }
            return p;
        }
    }
}
