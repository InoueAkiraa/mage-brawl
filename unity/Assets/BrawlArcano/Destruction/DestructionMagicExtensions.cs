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

        /// <summary>Fire softens flammable profiles (wood/ceramic) near the impact before further hits.</summary>
        public static void ApplyFireWeaken(this DestructibleBuilding building,Vector3 point,float radius,float weaken=.35f,float duration=8f){
            if(!building)return;
            var profile=building.MaterialProfile;
            if(profile&&profile.fireMultiplier<1.05f&&profile.id!="wood"&&profile.id!="ceramic")return;
            var host=building.gameObject.GetComponent<IceBrittleZone>();
            if(!host)host=building.gameObject.AddComponent<IceBrittleZone>();
            host.Configure(building,point,radius,weaken,duration);
        }
    }

    [DisallowMultipleComponent]
    public sealed class IceBrittleZone : MonoBehaviour {
        DestructibleBuilding building;
        Vector3 point;
        float radius,extra,until;
        float[] original;

        public void Configure(DestructibleBuilding b,Vector3 p,float r,float brittleExtra,float duration){
            building=b;point=p;radius=r;extra=brittleExtra;until=Time.time+duration;
            if(building.Graph==null)return;
            var nodes=building.Graph.Nodes;
            if(original==null||original.Length!=nodes.Count){
                original=new float[nodes.Count];
                for(int i=0;i<nodes.Count;i++)original[i]=nodes[i].strength;
            }
            for(int i=0;i<nodes.Count;i++){
                if(!nodes[i].alive)continue;
                if((nodes[i].center-point).sqrMagnitude>radius*radius)continue;
                nodes[i].strength=Mathf.Max(.08f,original[i]*(1f-extra));
            }
        }

        void Update(){
            if(Time.time<until||building==null||building.Graph==null||original==null)return;
            var nodes=building.Graph.Nodes;
            for(int i=0;i<nodes.Count&&i<original.Length;i++)nodes[i].strength=original[i];
            Destroy(this);
        }
    }
}
