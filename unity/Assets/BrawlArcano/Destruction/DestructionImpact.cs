using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Magic → Destruction Engine contract. SpellCombat maps into this; engine owns response.</summary>
    public struct DestructionImpact {
        public Vector3 origin;
        public Vector3 point;
        public Vector3 normal;
        public Vector3 direction;
        public float intensity;
        public float radius;
        public float impulse;
        public string element;
        public string damageKind;
        public GameObject source;

        public static DestructionImpact FromSpell(Vector3 point,Vector3 normal,Vector3 fromOrigin,float structureDamage,float spellRadius,string element,GameObject source=null){
            var dir=point-fromOrigin;if(dir.sqrMagnitude<.0001f)dir=normal.sqrMagnitude>.0001f?-normal:Vector3.forward;
            dir.Normalize();
            float intensity=Mathf.Max(.15f,structureDamage);
            // Match server predictBrokenChunks radius: clamp(amount*0.035+0.35, 0.35, 1.8).
            // Spell radius can widen the hole for large projectiles/AoE, never shrink below server parity.
            float fromDamage=Mathf.Clamp(intensity*.035f+.35f,.35f,1.8f);
            float fromSpell=spellRadius>0f?Mathf.Max(.25f,spellRadius*.85f+.2f):0f;
            float radius=Mathf.Max(fromDamage,fromSpell);
            return new DestructionImpact{
                origin=fromOrigin,point=point,normal=normal.sqrMagnitude>.0001f?normal.normalized:-dir,direction=dir,
                intensity=intensity,radius=radius,
                impulse=Mathf.Clamp(intensity*.35f,1.5f,18f),element=element??"",damageKind="spell",source=source
            };
        }
    }
}
