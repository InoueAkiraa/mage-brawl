using System.Collections.Generic;
using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    public sealed class ArenaRuntime : MonoBehaviour {
        public StructureView[] structures;
        public FloorMover[] platforms;
        public TerrainTile[] terrain=System.Array.Empty<TerrainTile>();
        public Collider[] terraces=System.Array.Empty<Collider>();
        Bounds terraceBounds;bool hasTerraceBounds;
        readonly Dictionary<TerrainTile,List<Collider>> ownedTerraces=new Dictionary<TerrainTile,List<Collider>>();
        readonly List<Collider> freeTerraces=new List<Collider>();
        public int libraryPlacements;
        TerrainSpatialIndex spatial;
        // Review-only A/B: the optimized path preserves the original results.
        public bool UseSpatialQueries{get;set;}=true;
        public bool UseShadowBatches{get;set;}=true;
        public bool ReleaseVisualCpuCopies{get;set;}
        public int SpatialCells=>spatial?.CellCount??0;
        public int MovingSectors=>spatial?.Moving.Length??0;
        public long FloorQueries{get;private set;}
        public long FloorCandidateChecks{get;private set;}
        public long RangeQueries{get;private set;}
        public long RangeCandidates{get;private set;}
        public ArenaSpec Spec {get;private set;}
        public readonly List<StructureView> Cover=new List<StructureView>();
        public void Initialize(ArenaSpec spec){
            Spec=spec;Cover.Clear();foreach(var t in terrain){
                t.UseShadowBatch=UseShadowBatches;t.ReleaseVisualCpuCopy=ReleaseVisualCpuCopies;t.Restore();
            }
            spatial=new TerrainSpatialIndex(terrain);
            FloorQueries=FloorCandidateChecks=RangeQueries=RangeCandidates=0;
            if(terraces.Length>0)Physics.SyncTransforms();
            ownedTerraces.Clear();freeTerraces.Clear();
            hasTerraceBounds=false;foreach(var c in terraces)if(c){
                var owner=c.GetComponentInParent<TerrainTile>();
                if(owner){
                    if(!ownedTerraces.TryGetValue(owner,out var list))ownedTerraces[owner]=list=new List<Collider>();
                    list.Add(c);
                }else freeTerraces.Add(c);
                if(!hasTerraceBounds){terraceBounds=c.bounds;hasTerraceBounds=true;}else terraceBounds.Encapsulate(c.bounds);
            }
            foreach(var s in structures){s.Initialize();Cover.Add(s);}
        }
        public void Sample(float clock){foreach(var p in platforms)p.Sample(clock);}
        bool TryTile(TerrainTile t,float x,float z,out float y){
            FloorCandidateChecks++;
            if(!t.TryHeight(x,z,out y))return false;
            // Raised physical stone courses are still resolved using the
            // same owner and original raycast/envelope.
            if(hasTerraceBounds&&x>=terraceBounds.min.x-.01f&&x<=terraceBounds.max.x+.01f&&z>=terraceBounds.min.z-.01f&&z<=terraceBounds.max.z+.01f){
                var ray=new Ray(new Vector3(x,20,z),Vector3.down);
                foreach(var c in freeTerraces)if(c&&c.enabled&&c.gameObject.activeInHierarchy&&c.Raycast(ray,out var hit,40))y=Mathf.Max(y,hit.point.y);
                if(ownedTerraces.TryGetValue(t,out var list))
                    foreach(var c in list)if(c&&c.enabled&&c.gameObject.activeInHierarchy&&c.Raycast(ray,out var hit,40))y=Mathf.Max(y,hit.point.y);
            }
            return true;
        }
        public bool TryFloor(float x,float z,float now,out float y){
            FloorQueries++;
            if(terrain.Length==0)return ArenaMath.TryFloor(Spec,x,z,now,out y);
            if(!UseSpatialQueries||spatial==null||float.IsNaN(x)||float.IsNaN(z)||float.IsInfinity(x)||float.IsInfinity(z)){
                foreach(var t in terrain)if(TryTile(t,x,z,out y))return true;
            }else{
                var stat=spatial.At(x,z);var movable=spatial.Moving;int a=0,b=0;
                while(a<stat.Length||b<movable.Length){
                    int i=b==movable.Length||(a<stat.Length&&stat[a]<movable[b])?stat[a++]:movable[b++];
                    if(TryTile(terrain[i],x,z,out y))return true;
                }
            }
            y=0;return false;
        }
        /// <summary>Returns conservative candidates in original order. The
        /// caller must still evaluate Alive/Distance/Contains and all rules.</summary>
        public void CollectTerrain(float x,float z,float radius,List<TerrainTile> output){
            RangeQueries++;
            if(UseSpatialQueries&&spatial!=null)spatial.Collect(x,z,radius,output);
            else{output.Clear();output.AddRange(terrain);}
            RangeCandidates+=output.Count;
        }
        public Vector3 Spawn(int index){var p=Spec.spawns[index%Spec.spawns.Length];return new Vector3(p.x,TryFloor(p.x,p.z,0,out var y)?y+.16f:p.y,p.z);}
        public Vector3 GroundDelta(Vector3 feet) {
            foreach(var f in platforms){
                var prev=f.transform.position-f.Delta;
                var local=Quaternion.Euler(0,-f.floor.ry*Mathf.Rad2Deg,0)*(feet-prev);
                bool inside=f.floor.shape=="cyl"?local.x*local.x+local.z*local.z<f.floor.r*f.floor.r:
                    Mathf.Abs(local.x)<=f.floor.w*.5f && Mathf.Abs(local.z)<=f.floor.d*.5f;
                if(Mathf.Abs(feet.y-f.floor.y)<.35f&&inside)return f.Delta;
            }
            return Vector3.zero;
        }
    }
}
