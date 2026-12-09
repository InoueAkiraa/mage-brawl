using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Authoritative suite-F splash planner — mirrors server planMasonryCascadeSplash.
    /// DebrisImpactRelay remains PhysX/VFX-local; this path matches online debris_cascade energy.
    /// </summary>
    public static class MasonryCascadeSplash {
        public const int MinChunks=8;

        public struct Hit {
            public string id;
            public float damage;
            public Vector3 origin;
            public Vector3 dirXZ;
        }

        /// <summary>Same radius/energy as server destructionChunks.planMasonryCascadeSplash.</summary>
        public static float SplashRadius(int chunkCount)=>Mathf.Min(4.5f,2.2f+chunkCount*0.045f);
        public static float SplashEnergy(int chunkCount,float parentAmount)=>
            Mathf.Min(48f,12f+chunkCount*1.05f+Mathf.Max(0f,parentAmount)*0.12f);

        /// <summary>
        /// Plan reduced rock splash onto neighbors. surfaceDistanceXZ is |horizontal| to neighbor origin
        /// (server injects ArenaMath/surfaceDistance; lab uses planar distance).
        /// </summary>
        public static List<Hit> Plan(
            string sourceId,
            Vector3 sourceXZ,
            IReadOnlyList<(string id,Vector3 xz,bool fixedCover)> neighbors,
            int chunkCount,
            Vector3 blastOrigin,
            float parentAmount,
            System.Func<Vector3,Vector3,float> surfaceDistanceXZ=null
        ){
            var hits=new List<Hit>(4);
            if(chunkCount<MinChunks||neighbors==null)return hits;
            float radius=SplashRadius(chunkCount);
            float energy=SplashEnergy(chunkCount,parentAmount);
            for(int i=0;i<neighbors.Count;i++){
                var n=neighbors[i];
                if(string.IsNullOrEmpty(n.id)||n.id==sourceId||n.fixedCover)continue;
                float d=surfaceDistanceXZ!=null
                    ?surfaceDistanceXZ(sourceXZ,n.xz)
                    :HorizontalDistance(sourceXZ,n.xz);
                if(d>radius)continue;
                var delta=n.xz-blastOrigin;
                delta.y=0f;
                float h=delta.magnitude;if(h<.0001f)h=1f;
                float falloff=Mathf.Max(.2f,1f-(d/Mathf.Max(.01f,radius))*0.55f);
                hits.Add(new Hit{
                    id=n.id,
                    damage=energy*falloff,
                    origin=blastOrigin,
                    dirXZ=delta/h
                });
            }
            return hits;
        }

        /// <summary>Apply planned splash as rock impacts (offline/lab). Online cover uses server debris_cascade.</summary>
        public static int ApplyToBuildings(
            IReadOnlyList<Hit> hits,
            System.Func<string,DestructibleBuilding> resolve
        ){
            if(hits==null||hits.Count==0||resolve==null)return 0;
            int n=0;
            for(int i=0;i<hits.Count;i++){
                var hit=hits[i];
                var building=resolve(hit.id);
                if(!building)continue;
                var impact=new DestructionImpact{
                    origin=hit.origin,
                    point=building.transform.position+Vector3.up*.9f,
                    normal=hit.dirXZ.sqrMagnitude>.0001f?-hit.dirXZ.normalized:Vector3.up,
                    direction=hit.dirXZ.sqrMagnitude>.0001f?hit.dirXZ.normalized:Vector3.forward,
                    intensity=Mathf.Max(.2f,hit.damage),
                    radius=Mathf.Clamp(hit.damage*.035f+.35f,.35f,1.8f),
                    impulse=Mathf.Clamp(hit.damage*.22f,1.5f,14f),
                    element="rock",
                    damageKind="debris_cascade",
                    source=null
                };
                if(building.ApplyImpact(impact))n++;
            }
            return n;
        }

        static float HorizontalDistance(Vector3 a,Vector3 b){
            float dx=a.x-b.x,dz=a.z-b.z;
            return Mathf.Sqrt(dx*dx+dz*dz);
        }
    }
}
