using System;
using System.Collections.Generic;
using BrawlArcano.Core;
using BrawlArcano.Player;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Magic {
    /// <summary>Optional world anomaly: exchange two live familiar positions
    /// once at Active entry, only if BOTH original standing volumes and BOTH
    /// destinations are safe. No respawn, new collider, rollback of battle
    /// movement, damage or writes to CombatState. Teleports are a fictional
    /// game world rule independent of graphics or presentation objects.</summary>
    public sealed class ChaosWorldRules {
        public const string SwapEventId="chaos_swap";
        public readonly struct SwapPair {
            public readonly ArcaneActor First,Second;
            public SwapPair(ArcaneActor first,ArcaneActor second){First=first;Second=second;}
        }
        readonly Collider[] occupied=new Collider[96];
        readonly RaycastHit[] supportHits=new RaycastHit[64];
        uint seed;
        float start;
        bool attempted;
        public bool SwapAttempted=>attempted;
        public uint LastMovedMask{get;private set;}
        public int MovedPairs{get;private set;}
        public event Action<SwapPair> Swapped;
        // All proposed pairs come from the same slots and seed at warning
        // and on activation. Unsafe/dead candidates cause that entire pair
        // to be skipped, never silently re-pair with a different familiar.
        public static SwapPair[] PlanPairs(uint seed,IReadOnlyList<ArcaneActor> actors){
            var ordered=new List<ArcaneActor>(actors?.Count??0);
            if(actors!=null)foreach(var a in actors)if(a&&!ordered.Contains(a))ordered.Add(a);
            ordered.Sort((a,b)=>a.Slot.CompareTo(b.Slot));
            uint rng=seed^0x67ac147du;if(rng==0)rng=1;
            for(int i=ordered.Count-1;i>0;i--){
                unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;}
                int j=(int)(rng%(uint)(i+1));var other=ordered[j];ordered[j]=ordered[i];ordered[i]=other;
            }
            var pairs=new SwapPair[ordered.Count/2];
            for(int i=0;i<pairs.Length;i++)pairs[i]=new SwapPair(ordered[2*i],ordered[2*i+1]);
            return pairs;
        }
        static bool Active(LiveEventFrame frame,float now){
            if(frame.Spec==null||frame.Spec.Id!=SwapEventId||frame.Phase!=LiveEventPhase.Active||!GameData.Finite(now))return false;
            float first=frame.Start+frame.Spec.Warning;
            return now>=first&&now<first+frame.Spec.Duration;
        }
        /// <summary>Return actual count on the first activation only.
        /// Recovery, interruption and match stop clear bookkeeping, never
        /// reverse a successful swap or any subsequent player movement.</summary>
        public int Tick(LiveEventFrame frame,float now,ArenaRuntime arena,IReadOnlyList<ArcaneActor> actors,ArcaneCamera camera){
            if(!Active(frame,now)){Clear();return 0;}
            if(attempted&&start==frame.Start&&seed==frame.Seed)return 0;
            Clear();attempted=true;start=frame.Start;seed=frame.Seed;
            if(!arena||actors==null)return 0;
            // The session may have just sampled a moving floor. Safety runs
            // against synchronized actual physical geometry, not visuals.
            Physics.SyncTransforms();
            foreach(var pair in PlanPairs(seed,actors)){
                if(!CanSwap(arena,actors,pair.First,pair.Second,now))continue;
                Exchange(pair,camera);
                MovedPairs++;LastMovedMask|=SlotMask(pair.First)|SlotMask(pair.Second);
                Swapped?.Invoke(pair);
            }
            return MovedPairs;
        }
        static uint SlotMask(ArcaneActor a)=>a&&a.Slot>=0&&a.Slot<32?1u<<a.Slot:0;
        public bool WasMoved(ArcaneActor a)=>(LastMovedMask&SlotMask(a))!=0;
        static bool Finite(Vector3 v)=>GameData.Finite(v.x)&&GameData.Finite(v.y)&&GameData.Finite(v.z);
        static Vector2 Plane(Vector3 v)=>new Vector2(v.x,v.z);
        static float BodyRadius(ArcaneActor a){
            var scale=a.transform.lossyScale;
            return a.Controller.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z));
        }
        static float BodyHeight(ArcaneActor a)=>Mathf.Max(BodyRadius(a)*2,a.Controller.height*Mathf.Abs(a.transform.lossyScale.y));
        static bool LiveGrounded(ArcaneActor a){
            // Keep existing dash cooldown/remaining dash, status, vertical
            // and horizontal momentum untouched. Currently dashing or
            // airborne/unstable actors simply aren't relocated.
            return a&&a.State!=null&&a.State.Alive&&!a.DeathPresented&&a.gameObject.activeInHierarchy&&a.Controller
                &&a.Controller.enabled&&a.Controller.isGrounded&&!a.Dashing&&Finite(a.transform.position)&&Finite(a.Velocity)
                &&Mathf.Abs(a.Velocity.y)<2.6f&&Plane(a.Velocity).sqrMagnitude<12f*12f;
        }
        static bool HazardFree(ArenaRuntime arena,Vector2 p,float margin){
            if(arena.Spec.hazards!=null)foreach(var hazard in arena.Spec.hazards)
                if(Vector2.Distance(p,new Vector2(hazard.x,hazard.z))<=hazard.r+margin)return false;
            return true;
        }
        static bool ActualSurface(ArenaRuntime arena,Collider collider){
            if(!collider||!collider.enabled||!collider.gameObject.activeInHierarchy)return false;
            if(collider.GetComponentInParent<StructureView>()||collider.GetComponentInParent<ArcaneActor>()
                ||collider.GetComponentInParent<FloorMover>())return false;
            var tile=collider.GetComponentInParent<TerrainTile>();
            if(tile)return tile.Alive;
            // Locally authored stone stairs may have a stand-alone registered
            // collider. Older walkable primitives are under this real root.
            foreach(var terrace in arena.terraces)if(terrace==collider)return true;
            var floorRoot=arena.transform.Find("Walkable floor");
            return floorRoot&&collider.transform.IsChildOf(floorRoot);
        }
        bool HasPhysicalSupport(ArenaRuntime arena,float x,float z,float y,float minSlopeDot){
            int count=Physics.RaycastNonAlloc(new Vector3(x,y+.55f,z),Vector3.down,supportHits,1.1f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(count>=supportHits.Length)return false;
            for(int i=0;i<count;i++){
                var hit=supportHits[i];
                if(Mathf.Abs(hit.point.y-y)<.13f&&hit.normal.y>=minSlopeDot&&ActualSurface(arena,hit.collider))return true;
            }
            return false;
        }
        bool SafeFootprint(ArenaRuntime arena,ArcaneActor a,Vector3 feet,float now){
            if(!Finite(feet)||!arena.TryFloor(feet.x,feet.z,now,out var y)||!GameData.Finite(y)
                ||y<arena.Spec.killY+2.5f||feet.y-y<-.14f||feet.y-y>.28f)return false;
            float margin=BodyRadius(a)+.50f;
            if(!HazardFree(arena,Plane(feet),margin))return false;
            float normal=Mathf.Cos(Mathf.Min(40,a.Controller.slopeLimit)*Mathf.Deg2Rad);
            if(!HasPhysicalSupport(arena,feet.x,feet.z,y,normal))return false;
            // Entire footprint PLUS a narrow safety buffer must be supported
            // by intact, non-moving physical surfaces. Do not snap to an
            // arbitrary nearby floor or across a broken sector/edge.
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI*.25f;float x=feet.x+Mathf.Cos(angle)*margin,z=feet.z+Mathf.Sin(angle)*margin;
                if(!arena.TryFloor(x,z,now,out var ground)||!GameData.Finite(ground)||Mathf.Abs(y-ground)>.31f
                    ||ground<arena.Spec.killY+2.5f||!HasPhysicalSupport(arena,x,z,ground,normal))return false;
            }
            return true;
        }
        bool CapsuleClear(ArcaneActor a,ArcaneActor b,IReadOnlyList<ArcaneActor> actors,Vector3 feet){
            float r=BodyRadius(a)+.14f,h=BodyHeight(a);
            var center=feet+a.transform.TransformVector(a.Controller.center);
            // Keep the padded volume slightly above the already-validated
            // floor to avoid treating skin contact as an obstruction.
            float bottom=center.y-h*.5f+r+.30f,top=center.y+h*.5f-r;
            var low=new Vector3(center.x,bottom,center.z);var high=new Vector3(center.x,Mathf.Max(bottom,top),center.z);
            int count=Physics.OverlapCapsuleNonAlloc(low,high,r,occupied,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            if(count>=occupied.Length)return false;
            for(int i=0;i<count;i++){
                var c=occupied[i];if(!c)continue;
                var actor=c.GetComponentInParent<ArcaneActor>();
                if(actor&&(actor==a||actor==b))continue;
                // Other actor, solid ruin, temporary wall, or actual world
                // geometry in the standing volume: decline this entire pair.
                return false;
            }
            // Conservative actor envelope check in addition to PhysX (e.g.
            // an actor collider may temporarily be ignored by the query).
            foreach(var other in actors)if(other&&other!=a&&other!=b&&other.State!=null&&other.State.Alive&&other.Controller&&other.Controller.enabled){
                float yOther=other.transform.position.y;
                bool verticallyOverlapping=feet.y+h>yOther+.05f&&feet.y<yOther+BodyHeight(other)-.05f;
                if(verticallyOverlapping&&Vector2.Distance(Plane(feet),Plane(other.transform.position))<r+BodyRadius(other)+.07f)return false;
            }
            return true;
        }
        bool CanStandForSwap(ArenaRuntime arena,ArcaneActor a,ArcaneActor b,IReadOnlyList<ArcaneActor> actors,Vector3 feet,float now){
            if(!SafeFootprint(arena,a,feet,now)||!CapsuleClear(a,b,actors,feet))return false;
            // Keep the incoming actor's legitimate planar velocity. A
            // short predictive support sample conservatively avoids
            // dropping a moving player at an edge in the next few ticks.
            Vector3 ahead=feet+new Vector3(a.Velocity.x,0,a.Velocity.z)*.17f;
            return (ahead-feet).sqrMagnitude<.12f*.12f||SafeFootprint(arena,a,ahead,now);
        }
        /// <summary>Read-only fixture/authority check. Does not move either
        /// actor, mutate controls, or consume any event charge.</summary>
        public bool CanSwap(ArenaRuntime arena,IReadOnlyList<ArcaneActor> actors,ArcaneActor a,ArcaneActor b,float now){
            if(!arena||arena.Spec==null||actors==null||a==b||!GameData.Finite(now)||!LiveGrounded(a)||!LiveGrounded(b))return false;
            var pa=a.transform.position;var pb=b.transform.position;
            if(Vector2.Distance(Plane(pa),Plane(pb))<BodyRadius(a)+BodyRadius(b)+.30f)return false;
            // A pair is valid only if both actors can occupy both current
            // volumes: never rescue one actor from lava/void/cover by
            // relocating the other one into that unsafe position.
            return CanStandForSwap(arena,a,b,actors,pa,now)&&CanStandForSwap(arena,b,a,actors,pb,now)
                &&CanStandForSwap(arena,a,b,actors,pb,now)&&CanStandForSwap(arena,b,a,actors,pa,now);
        }
        static void Exchange(SwapPair pair,ArcaneCamera camera){
            var a=pair.First;var b=pair.Second;var pa=a.transform.position;var pb=b.transform.position;
            // Disable BOTH capsules for the atomic exchange, so neither
            // sees the partner's intermediate old pose. All authority state,
            // facing, velocities, animation and score remain untouched.
            try{
                a.Controller.enabled=false;b.Controller.enabled=false;
                a.transform.position=pb;b.transform.position=pa;
            }catch{
                a.transform.position=pa;b.transform.position=pb;throw;
            }finally{
                a.Controller.enabled=true;b.Controller.enabled=true;
                Physics.SyncTransforms();
            }
            if(camera){
                if(a.Local)camera.NotifyRelocation(pa);
                else if(b.Local)camera.NotifyRelocation(pb);
            }
        }
        public void Clear(){attempted=false;LastMovedMask=0;MovedPairs=0;}
    }
}
