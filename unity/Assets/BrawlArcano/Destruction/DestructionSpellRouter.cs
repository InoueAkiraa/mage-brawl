using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Shared magic → Destruction Engine routing used by SpellCombat and the Laboratory.
    /// Keeps elemental modifiers / wind cut / quake / telekinesis in one place.
    /// </summary>
    public static class DestructionSpellRouter {
        public struct Request {
            public Vector3 hitPoint;
            public Vector3 blast;
            public Vector3 origin;
            public float intensity;
            public float radius;
            public string element;
            public string spellId;
            public GameObject source;
        }

        /// <summary>Lab / tests: map a click/shot into the same path as live combat.</summary>
        public static bool ApplyLabShot(
            DestructibleBuilding building,Vector3 point,Vector3 normal,
            float intensity,float radius,string element,string spellId=null){
            if(!building)return false;
            var blast=normal.sqrMagnitude>.0001f?normal.normalized:Vector3.forward;
            var req=new Request{
                hitPoint=point,
                blast=blast,
                origin=point-blast,
                intensity=Mathf.Max(.2f,intensity),
                radius=Mathf.Max(.2f,radius),
                element=string.IsNullOrEmpty(element)?"rock":element,
                spellId=spellId??"",
                source=null
            };
            return Apply(building,req);
        }

        /// <summary>
        /// Elemental softeners (ice/fire/water/thunder/chaos). Used before authoritative net holes
        /// so online magic still leaves residual weaken zones on surviving masonry.
        /// </summary>
        public static void ApplyElementPrep(DestructibleBuilding building,Vector3 hitPoint,float radius,string element){
            if(!building)return;
            element=(element??"").Trim().ToLowerInvariant();
            // Floor 0.35 matches server softenBlastRadius input; do not inflate past authoritative r.
            float r=Mathf.Max(.35f,radius);
            if(element=="ice")building.ApplyIceBrittle(hitPoint,r,.4f,5.5f);
            if(element=="fire")building.ApplyFireWeaken(hitPoint,r,.38f,8f);
            if(element=="water")building.ApplyWaterSoak(hitPoint,r,.28f,7f);
            if(element=="thunder")building.ApplyThunderShock(hitPoint,r,.42f,3.5f);
            if(element=="chaos"||element=="chaos_neutral")
                building.ApplyChaosRattle(hitPoint,r,.48f,4f);
            if(element=="wind"){
                // Light residual after directional cut — windMultiplier otherwise only hits ApplyImpact fallback.
                var host=building.gameObject.GetComponent<MaterialWeakenZone>()
                    ??building.gameObject.AddComponent<MaterialWeakenZone>();
                host.Configure(building,hitPoint,r,.18f,3f,"wind");
            }
        }

        public static bool Apply(DestructibleBuilding building,in Request req){
            if(!building)return false;
            string element=(req.element??"").Trim().ToLowerInvariant();
            string spellId=req.spellId??"";
            Vector3 hitPoint=req.hitPoint;
            Vector3 blast=req.blast.sqrMagnitude>.0001f?req.blast.normalized:Vector3.forward;
            float amount=Mathf.Max(.2f,req.intensity);
            float radius=Mathf.Max(.2f,req.radius);
            bool localized=false;

            bool windCut=element=="wind"
                ||spellId.IndexOf("blade",System.StringComparison.OrdinalIgnoreCase)>=0
                ||spellId.IndexOf("slash",System.StringComparison.OrdinalIgnoreCase)>=0;
            if(windCut){
                Vector3 dir=(hitPoint-req.origin);
                if(dir.sqrMagnitude<.0001f)dir=blast;
                building.SetFractureBackend(new OpenFractureBackend());
                localized=building.ApplyDirectionalCut(
                    hitPoint-dir.normalized*.2f,dir.normalized,Mathf.Max(1.2f,radius*2.5f),.35f,amount,"wind");
                if(localized)ApplyElementPrep(building,hitPoint,radius,"wind");
            }

            if(!localized){
                ApplyElementPrep(building,hitPoint,radius,element);

                bool quake=spellId=="rock_quake"
                    ||(element=="rock"&&spellId.IndexOf("quake",System.StringComparison.OrdinalIgnoreCase)>=0);
                if(quake)
                    localized=building.ApplyQuakeToFoundations(amount,Mathf.Max(1f,radius*1.5f));

                bool tele=element=="gravity"
                    ||spellId.IndexOf("tele",System.StringComparison.OrdinalIgnoreCase)>=0;
                if(tele&&!localized){
                    Vector3 pull=req.origin-hitPoint;
                    if(pull.sqrMagnitude<.0001f)pull=blast;
                    localized=building.TryTelekinesisRip(hitPoint,pull,amount,Mathf.Max(.5f,radius));
                    if(localized)FlingNearestDebris(building,hitPoint,pull,amount);
                }

                if(!localized){
                    var impact=DestructionImpact.FromSpell(
                        hitPoint,blast,req.origin,amount,radius,element,req.source);
                    localized=building.ApplyImpact(impact);
                }
            }
            return localized;
        }

        static void FlingNearestDebris(DestructibleBuilding building,Vector3 point,Vector3 pull,float force){
            if(!building)return;
            Rigidbody best=null;
            float bestDist=float.PositiveInfinity;
            foreach(var rb in building.GetComponentsInChildren<Rigidbody>(true)){
                if(!rb||rb.isKinematic)continue;
                float d=(rb.worldCenterOfMass-point).sqrMagnitude;
                if(d<bestDist){bestDist=d;best=rb;}
            }
            if(!best)return;
            Vector3 dir=pull.sqrMagnitude>.0001f?pull.normalized:Vector3.up;
            float speed=Mathf.Clamp(force*.35f,3f,18f);
            DestructionMagicExtensions.TryTelekinesisThrow(best,dir*speed);
        }
    }
}
