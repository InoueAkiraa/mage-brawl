using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Telekinesis + ice modifiers on destructible chunks/clusters without coupling to spell classes.</summary>
    public static class DestructionMagicExtensions {
        /// <summary>Try to rip a chunk or small cluster at point if force exceeds bond strength.</summary>
        public static bool TryTelekinesisRip(this DestructibleBuilding building,Vector3 point,Vector3 pullDir,float force,float radius=.55f){
            if(!building||building.Graph==null)return false;
            var impact=new DestructionImpact{
                origin=point-pullDir,
                point=point,
                normal=pullDir.sqrMagnitude>.0001f?pullDir.normalized:Vector3.up,
                direction=pullDir.sqrMagnitude>.0001f?pullDir.normalized:Vector3.up,
                intensity=force,
                radius=radius,
                impulse=Mathf.Clamp(force*.4f,2f,22f),
                element="gravity",
                damageKind="telekinesis"
            };
            return building.ApplyImpact(impact);
        }

        /// <summary>Throw an already-dynamic debris Rigidbody (telekinesis fling).</summary>
        public static bool TryTelekinesisThrow(Rigidbody body,Vector3 velocity){
            if(!body||body.isKinematic)return false;
            body.linearVelocity=velocity;
            body.angularVelocity=Random.insideUnitSphere*velocity.magnitude*.25f;
            return true;
        }

        /// <summary>Temporary ice: raise fragility / lower strength on nearby alive nodes via material profile scale.</summary>
        public static void ApplyIceBrittle(this DestructibleBuilding building,Vector3 point,float radius,float brittleExtra=.45f,float duration=6f){
            if(!building)return;
            var host=building.gameObject.GetComponent<IceBrittleZone>();
            if(!host)host=building.gameObject.AddComponent<IceBrittleZone>();
            host.Configure(building,point,radius,brittleExtra,duration);
        }

        /// <summary>Quake: damage bonds near ground anchors (foundations) without instantly deleting the asset.</summary>
        public static bool ApplyQuakeToFoundations(this DestructibleBuilding building,float intensity,float heightBand=1.1f){
            if(!building||building.Graph==null)return false;
            var impact=new DestructionImpact{
                origin=building.transform.position,
                point=building.transform.position+Vector3.up*.2f,
                normal=Vector3.up,
                direction=Vector3.up,
                intensity=intensity,
                radius=Mathf.Max(1.2f,heightBand*1.4f),
                impulse=Mathf.Clamp(intensity*.15f,1.5f,10f),
                element="rock",
                damageKind="quake"
            };
            return building.ApplyImpact(impact);
        }

        /// <summary>
        /// Fire softens flammable profiles (wood/ceramic) near the impact.
        /// Amount matches server softenAmountForElement("fire") — no unilateral masonry discount.
        /// </summary>
        public static void ApplyFireWeaken(this DestructibleBuilding building,Vector3 point,float radius,float weaken=.38f,float duration=8f){
            if(!building)return;
            var profile=building.MaterialProfile;
            if(profile){
                var id=(profile.id??"").Trim().ToLowerInvariant();
                bool flammable=id=="wood"||id=="ceramic"||profile.fireMultiplier>=1.05f;
                bool masonry=id=="stone"||id=="ice"||id=="basalt"||id.Length==0;
                if(!flammable&&!masonry)return;
            }
            var host=building.gameObject.GetComponent<MaterialWeakenZone>()??building.gameObject.AddComponent<MaterialWeakenZone>();
            host.Configure(building,point,radius,weaken,duration,"fire");
        }

        /// <summary>Softener sphere — mirrors server softenBlastRadius (max(0.35,r)*1.35).</summary>
        public static float SoftenBlastRadius(float radius)=>Mathf.Max(.35f,radius)*1.35f;

        /// <summary>Water soaks porous materials (wood/ceramic/stone) — temporary bond softener.</summary>
        public static void ApplyWaterSoak(this DestructibleBuilding building,Vector3 point,float radius,float soften=.25f,float duration=7f){
            if(!building)return;
            var profile=building.MaterialProfile;
            if(profile&&profile.waterMultiplier<.95f&&profile.id=="metal")return;
            var host=building.gameObject.GetComponent<MaterialWeakenZone>()??building.gameObject.AddComponent<MaterialWeakenZone>();
            host.Configure(building,point,radius,soften,duration,"water");
        }

        /// <summary>Thunder shock: brittle spike on glass/crystal/metal near point.</summary>
        public static void ApplyThunderShock(this DestructibleBuilding building,Vector3 point,float radius,float brittle=.4f,float duration=3.5f){
            if(!building)return;
            var host=building.gameObject.GetComponent<MaterialWeakenZone>()??building.gameObject.AddComponent<MaterialWeakenZone>();
            host.Configure(building,point,radius,brittle,duration,"thunder");
        }

        /// <summary>Chaos rattle: strong short softener on any profile (parity with chaosMultiplier).</summary>
        public static void ApplyChaosRattle(this DestructibleBuilding building,Vector3 point,float radius,float amount=.48f,float duration=4f){
            if(!building)return;
            var host=building.gameObject.GetComponent<MaterialWeakenZone>()??building.gameObject.AddComponent<MaterialWeakenZone>();
            host.Configure(building,point,radius,amount,duration,"chaos");
        }
    }

    [DisallowMultipleComponent]
    public sealed class IceBrittleZone : MonoBehaviour {
        MaterialWeakenZone zone;
        public void Configure(DestructibleBuilding b,Vector3 p,float r,float brittleExtra,float duration){
            zone=GetComponent<MaterialWeakenZone>()??gameObject.AddComponent<MaterialWeakenZone>();
            zone.Configure(b,p,r,brittleExtra,duration,"ice");
        }
    }

    /// <summary>
    /// Temporary local strength reduction used by ice/fire/water/thunder/wind/chaos modifiers.
    /// Successive hits accumulate like server <c>chunkSoften</c>: scale = max(0.08, prev*(1-amount)).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MaterialWeakenZone : MonoBehaviour {
        DestructibleBuilding building;
        Vector3 point;
        float radius,extra,until;
        float[] original;
        /// <summary>Per-node residual strength multipliers (1 = untouched). Mirrors server chunkSoften.</summary>
        float[] softenScale;
        string element;

        /// <summary>Read-only residual scale for EditMode parity checks (1 when unset).</summary>
        public float SoftenScaleAt(int index){
            if(softenScale==null||index<0||index>=softenScale.Length)return 1f;
            return softenScale[index];
        }

        public void Configure(DestructibleBuilding b,Vector3 p,float r,float amount,float duration,string elem){
            building=b;point=p;radius=r;extra=amount;until=Time.time+duration;element=elem??"ice";
            if(building==null||building.Graph==null)return;
            var nodes=building.Graph.Nodes;
            if(original==null||original.Length!=nodes.Count){
                original=new float[nodes.Count];
                softenScale=new float[nodes.Count];
                for(int i=0;i<nodes.Count;i++){
                    original[i]=nodes[i].strength;
                    softenScale[i]=1f;
                }
            }else if(softenScale==null||softenScale.Length!=nodes.Count){
                softenScale=new float[nodes.Count];
                for(int i=0;i<nodes.Count;i++)softenScale[i]=1f;
            }
            // Water/thunder prioritize mortar; wind is a light scour after directional cut.
            // Amounts ≡ server softenAmountForElement / softenBondDamageForElement (no extra thunder chip).
            float bondMul=element=="water"?0.62f:element=="thunder"?0.72f:element=="wind"?0.35f:0.42f;
            float bondDmg=Mathf.Clamp(extra*bondMul,.05f,.85f);
            float softenAmt=Mathf.Clamp(extra,0f,.92f);
            float blastR=DestructionMagicExtensions.SoftenBlastRadius(radius);
            float r2=blastR*blastR;
            for(int i=0;i<nodes.Count;i++){
                if(!nodes[i].alive)continue;
                if((nodes[i].center-point).sqrMagnitude>r2)continue;
                float prev=softenScale[i];
                float next=Mathf.Max(.08f,prev*(1f-softenAmt));
                softenScale[i]=next;
                nodes[i].strength=Mathf.Max(.08f,original[i]*next);
                var bonds=nodes[i].bonds;
                for(int bIdx=0;bIdx<bonds.Count;bIdx++)
                    building.Graph.DamageBond(bonds[bIdx],bondDmg);
            }
        }

        void Update(){
            // Server chunkSoften never expires until the structure dies — keep residual strength,
            // only drop the MonoBehaviour so later hits can re-Configure the same scales.
            if(Time.time<until||building==null)return;
            Destroy(this);
        }
    }
}
