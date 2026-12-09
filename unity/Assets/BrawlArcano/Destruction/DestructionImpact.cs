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
            // Match server damageStructure radius exactly: clamp(amount*0.035+0.35, 0.35, 1.8).
            // spellRadius kept for call-site compatibility; must not widen past authoritative online.
            float radius=Mathf.Clamp(intensity*.035f+.35f,.35f,1.8f);
            if(spellRadius<0f)radius=Mathf.Clamp(intensity*.035f+.35f,.35f,1.8f);
            return new DestructionImpact{
                origin=fromOrigin,point=point,normal=normal.sqrMagnitude>.0001f?normal.normalized:-dir,direction=dir,
                intensity=intensity,radius=radius,
                // Match server BrawlRoom damageStructure: max(1.5, min(14, amount*0.22)).
                impulse=Mathf.Clamp(intensity*.22f,1.5f,14f),element=element??"",damageKind="spell",source=source
            };
        }
    }
}
