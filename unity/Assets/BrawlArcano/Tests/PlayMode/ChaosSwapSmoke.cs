using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.Magic;
using BrawlArcano.Player;
using BrawlArcano.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class ChaosSwapSmoke {
    const string EventId="chaos_swap";
    static uint Slot(ArcaneActor a)=>1u<<a.Slot;
    static Vector3[] Positions(TrainingSession s)=>s.Actors.Select(a=>a.transform.position).ToArray();
    static Vector2 Plane(Vector3 p)=>new Vector2(p.x,p.z);
    static void SamePositions(TrainingSession s,Vector3[] expected){
        for(int i=0;i<expected.Length;i++)Assert.That(Vector3.Distance(s.Actors[i].transform.position,expected[i]),Is.LessThan(.015f),s.Actors[i].name);
    }
    static ChaosWorldRules.SwapPair LocalPair(TrainingSession s){
        return ChaosWorldRules.PlanPairs(s.LiveEvent.Seed,s.Actors).Single(x=>x.First.Local||x.Second.Local);
    }
    static void AssertPlanStable(TrainingSession s){
        var forward=ChaosWorldRules.PlanPairs(s.LiveEvent.Seed,s.Actors);
        var reverse=ChaosWorldRules.PlanPairs(s.LiveEvent.Seed,s.Actors.Reverse().ToArray());
        Assert.That(forward.Length,Is.EqualTo(2));Assert.That(reverse.Length,Is.EqualTo(2));
        Assert.That(forward.SelectMany(p=>new[]{p.First.Slot,p.Second.Slot}).Distinct().Count(),Is.EqualTo(4));
        for(int i=0;i<forward.Length;i++){
            Assert.That(forward[i].First,Is.SameAs(reverse[i].First));Assert.That(forward[i].Second,Is.SameAs(reverse[i].Second));
        }
    }
    static bool PlaceGrounded(TrainingSession s,ArcaneActor actor,Vector2 p){
        if(!s.Arena.TryFloor(p.x,p.y,s.Clock,out var y))return false;
        // Fixture setup only. The anomaly is tested against these live
        // CharacterControllers and does not invoke Respawn itself.
        actor.Respawn(new Vector3(p.x,y+.16f,p.y));Physics.SyncTransforms();
        actor.Controller.Move(Vector3.down*.48f);Physics.SyncTransforms();
        return actor.Controller.isGrounded;
    }
    static List<Vector2> Candidates(TrainingSession s){
        var result=new List<Vector2>();
        foreach(var p in s.Arena.Spec.spawns)result.Add(new Vector2(p.x,p.z));
        foreach(var t in s.Arena.terrain)
            if(t&&t.Alive&&!t.GetComponentInParent<FloorMover>())result.Add(t.WorldCenter);
        foreach(var spawn in s.Arena.Spec.spawns)for(int i=0;i<8;i++){
            float a=i*Mathf.PI/4;
            result.Add(new Vector2(spawn.x+2.2f*Mathf.Cos(a),spawn.z+2.2f*Mathf.Sin(a)));
        }
        // Cheap real-floor prefilter. Final approval is the same runtime
        // CanSwap implementation, never a bypass of its clearance policy.
        var valid=new List<Vector2>();
        foreach(var p in result){
            if(valid.Any(q=>Vector2.Distance(q,p)<.65f))continue;
            if(!s.Arena.TryFloor(p.x,p.y,s.Clock,out var y))continue;
            if(s.Arena.Spec.hazards!=null&&s.Arena.Spec.hazards.Any(h=>Vector2.Distance(p,new Vector2(h.x,h.z))<h.r+1.05f))continue;
            bool supported=true;
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI/4;float x=p.x+.95f*Mathf.Cos(angle),z=p.y+.95f*Mathf.Sin(angle);
                if(!s.Arena.TryFloor(x,z,s.Clock,out var h)||Mathf.Abs(h-y)>.29f){supported=false;break;}
            }
            if(supported)valid.Add(p);
        }
        return valid;
    }
    static void PlaceValidPair(TrainingSession s,ChaosWorldRules rules,ChaosWorldRules.SwapPair pair){
        var candidates=Candidates(s);int attempts=0;
        // Try the known spawns first, then spread the attempts across the
        // actual arena rather than exhaust every candidate on a bad origin.
        for(int ii=0;ii<Mathf.Min(40,candidates.Count)&&attempts<320;ii++){
            int i=ii<4?ii:(ii*67)%candidates.Count;
            for(int offset=0;offset<Mathf.Min(14,candidates.Count)&&attempts<320;offset++){
                int j=offset<4?offset:(candidates.Count-1-((offset*47)%candidates.Count)+candidates.Count)%candidates.Count;
                if(Vector2.Distance(candidates[i],candidates[j])<3.2f)continue;
                var pa=candidates[i];var pb=candidates[j];attempts++;
                if(!s.Arena.TryFloor(pa.x,pa.y,s.Clock,out var y0)||!s.Arena.TryFloor(pb.x,pb.y,s.Clock,out var y1))continue;
                // Set both fixture feet first; the old partner location
                // must not interfere with the downward placement.
                pair.First.Respawn(new Vector3(pa.x,y0+.16f,pa.y));pair.Second.Respawn(new Vector3(pb.x,y1+.16f,pb.y));
                Physics.SyncTransforms();pair.First.Controller.Move(Vector3.down*.48f);pair.Second.Controller.Move(Vector3.down*.48f);Physics.SyncTransforms();
                if(rules.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock))return;
            }
        }
        Assert.Fail("Could not find a safe pair on actual static floor in "+s.ArenaId+"; candidates="+candidates.Count+", tried="+attempts);
    }
    sealed class StateStamp {
        readonly float[] numbers;
        readonly string[] text,loadout;
        readonly int[] counters;
        readonly Vector3 velocity;readonly Quaternion facing;
        readonly bool dashing;
        public StateStamp(ArcaneActor a,float now){
            var q=a.State;
            numbers=new[]{q.Hp,q.Mana,q.Wet,q.Burn,q.Slow,q.SlowMultiplier,q.Stun,q.Frozen,q.Shield,q.LastAttackTime,q.Recovery(now),a.DashRemaining(now)};
            numbers=numbers.Concat(a.Loadout.Select(x=>q.Remaining(x,now))).ToArray();
            text=new[]{q.SlowKind,q.BurnBy,q.LastAttacker,q.LastAttackKind,a.RitualId,q.Id};
            loadout=a.Loadout.ToArray();
            counters=new[]{q.Team,q.Kills,q.Deaths,q.RitualCharge,q.RitualUsed?1:0};
            velocity=a.Velocity;facing=a.transform.rotation;dashing=a.Dashing;
        }
        public void AssertSame(ArcaneActor a,float now){
            var next=new StateStamp(a,now);
            Assert.That(next.numbers.Length,Is.EqualTo(numbers.Length));
            for(int i=0;i<numbers.Length;i++)Assert.That(next.numbers[i],Is.EqualTo(numbers[i]).Within(.0001f),"HP/mana/status/cast and dash cooldown "+i+" unchanged");
            Assert.That(next.text,Is.EqualTo(text));Assert.That(next.loadout,Is.EqualTo(loadout));
            Assert.That(next.counters,Is.EqualTo(counters));
            Assert.That(Vector3.Distance(next.velocity,velocity),Is.LessThan(.0001f));
            Assert.That(Quaternion.Angle(next.facing,facing),Is.LessThan(.1f));
            Assert.That(next.dashing,Is.EqualTo(dashing));
            Assert.That(a.Controller.enabled,Is.True);
        }
    }

    [UnityTest] public IEnumerator ActualSwapIsOneTimeAndPreservesCombatInAllSixMaps(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SetChaosEnabled(true);
        var def=LiveEventCatalog.Find(EventId);Assert.That(def,Is.Not.Null);
        var oracle=new ChaosWorldRules();
        foreach(var arenaId in new[]{"island","sky","forest","glacier","volcano","traps"}){
            Assert.That(s.SelectArena(arenaId),Is.True);s.Begin(GameData.Elements,"meteorfall",401);
            yield return new WaitForFixedUpdate();s.enabled=false;
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True,arenaId);
            AssertPlanStable(s);var pair=LocalPair(s);PlaceValidPair(s,oracle,pair);
            var local=s.Local;var partner=pair.First==local?pair.Second:pair.First;
            // Nontrivial state: an actual ordinary accepted spell establishes
            // mana cost/recovery/cooldowns, and status effects remain owned by
            // CombatState. Fixture clock stays frozen across review samples.
            var spell=s.catalog.Spell(local.Loadout[0]);Assert.That(s.Magic.TryCast(local,spell,local.Center+Vector3.up*4,s.Clock),Is.True);
            local.State.Damage(7,partner.State.Id,s.Clock,"swap_fixture");
            local.State.Soak();local.State.ApplyEnvironmentalBurn(2,3);local.State.ApplySlow(.74f,4,"ice");
            local.State.ApplyShield(new ShieldSpec{mult=.67f,time=3});
            local.State.CreditKill(false);local.Pull(Vector3.right*.35f);
            Assert.That(local.State.Mana,Is.LessThan(s.catalog.player.maxMana));Assert.That(local.State.Remaining(spell.spec.id,s.Clock),Is.GreaterThan(0));
            Assert.That(oracle.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.True);
            var original=Positions(s);var stamps=s.Actors.Select(a=>new StateStamp(a,s.Clock)).ToArray();
            int arenaColliders=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            s.cameraRig.Present(.033f);var cameraPos=s.cameraRig.transform.position;var cameraFacing=s.cameraRig.transform.rotation;
            float start=s.LiveEvent.Start,activeTime=start+def.Warning+.50f;
            s.SampleLiveEventForReview(start+def.Warning*.9f);
            Assert.That(s.ChaosSwapMovedMask,Is.Zero);SamePositions(s,original);
            s.SampleLiveEventForReview(activeTime);
            uint mask=s.ChaosSwapMovedMask;
            Assert.That((mask&(Slot(local)|Slot(partner))),Is.EqualTo(Slot(local)|Slot(partner)),arenaId+" safe planned pair did not swap");
            var expected=(Vector3[])original.Clone();
            foreach(var p in ChaosWorldRules.PlanPairs(s.LiveEvent.Seed,s.Actors)){
                bool first=(mask&Slot(p.First))!=0,second=(mask&Slot(p.Second))!=0;
                Assert.That(first,Is.EqualTo(second),"both partners move or both decline");
                if(first){expected[p.First.Slot]=original[p.Second.Slot];expected[p.Second.Slot]=original[p.First.Slot];}
            }
            SamePositions(s,expected);
            Assert.That(Vector3.Distance(s.cameraRig.transform.position,cameraPos+expected[local.Slot]-original[local.Slot]),Is.LessThan(.025f));
            Assert.That(Quaternion.Angle(s.cameraRig.transform.rotation,cameraFacing),Is.LessThan(.1f),"view yaw and pitch preserved through world relocation");
            for(int i=0;i<stamps.Length;i++)stamps[i].AssertSame(s.Actors[i],s.Clock);
            Assert.That(s.Arena.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(arenaColliders));
            s.SampleLiveEventForReview(activeTime+1);SamePositions(s,expected);
            Assert.That(s.ChaosSwapMovedMask,Is.EqualTo(mask),"second Active sample must not exchange again");
            s.SampleLiveEventForReview(start+def.Warning+def.Duration+.25f);SamePositions(s,expected);
            s.SampleLiveEventForReview(start+def.Total+.1f);yield return null;
            Assert.That(s.ChaosSwapMovedMask,Is.Zero);Assert.That(s.LiveEvent.IsActive,Is.False);SamePositions(s,expected);
            for(int i=0;i<stamps.Length;i++)stamps[i].AssertSame(s.Actors[i],s.Clock);
            s.BackToLobby();s.enabled=true;yield return null;
        }
        s.SetChaosEnabled(false);
    }

    [UnityTest] public IEnumerator UnsafePairIsSkippedWithoutRetryAndRitualDoesNotReverseASwap(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        Assert.That(s.SelectArena("island"),Is.True);s.SetChaosEnabled(false);s.Begin(GameData.Elements,"astral_shift",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        Assert.That(s.TryReviewLiveEvent(EventId),Is.False,"normal mode excludes global anomalies");
        s.BackToLobby();s.enabled=true;yield return null;
        s.SetChaosEnabled(true);s.Begin(GameData.Elements,"astral_shift",401);yield return new WaitForFixedUpdate();s.enabled=false;
        var def=LiveEventCatalog.Find(EventId);var oracle=new ChaosWorldRules();
        Assert.That(s.TryReviewLiveEvent(EventId),Is.True);var pair=LocalPair(s);PlaceValidPair(s,oracle,pair);
        var local=s.Local;var partner=pair.First==local?pair.Second:pair.First;Vector3 saved=local.transform.position;
        // A legitimate dash enters the unstable exclusion and must not be
        // interrupted by the anomaly. No direct mutation of the motor.
        local.Step(local.transform.forward,false,true,.01f,s.Clock,s.MatchGravity,s.MatchFriction,s.Arena);
        Assert.That(local.Dashing,Is.True);Assert.That(oracle.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.False);
        Vector3 pa=local.transform.position,pb=partner.transform.position;
        float start=s.LiveEvent.Start,active=start+def.Warning+.5f;
        s.SampleLiveEventForReview(active);
        Assert.That(s.ChaosSwapMovedMask&(Slot(local)|Slot(partner)),Is.Zero);
        Assert.That(local.transform.position,Is.EqualTo(pa));Assert.That(partner.transform.position,Is.EqualTo(pb));
        // Re-enable an actual safe grounded fixture while Active is already
        // in progress. The once-per-event guard prohibits a late surprise.
        Assert.That(PlaceGrounded(s,local,Plane(saved)),Is.True);
        Assert.That(oracle.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.True);
        pa=local.transform.position;pb=partner.transform.position;
        s.SampleLiveEventForReview(active+1);
        Assert.That(s.ChaosSwapMovedMask&(Slot(local)|Slot(partner)),Is.Zero);
        Assert.That(local.transform.position,Is.EqualTo(pa));Assert.That(partner.transform.position,Is.EqualTo(pb));
        s.SampleLiveEventForReview(start+def.Total+.1f);yield return null;
        // New event may choose a different pair. It has an independent
        // warning, and an accepted real ritual must not undo its relocation.
        Assert.That(s.TryReviewLiveEvent(EventId),Is.True);pair=LocalPair(s);PlaceValidPair(s,oracle,pair);
        // Exercise a NONZERO dash cooldown as well: let a legitimate dash
        // finish, then arrange the original safe test volume without invoking
        // Respawn (which would reset the cooldown under test).
        Vector3 safeFeet=local.transform.position;
        local.Step(local.transform.forward,false,true,.01f,s.Clock,s.MatchGravity,s.MatchFriction,s.Arena);
        for(int i=0;i<90&&local.Dashing;i++)local.Step(Vector3.zero,false,false,.02f,s.Clock+(i+1)*.02f,s.MatchGravity,s.MatchFriction,s.Arena);
        Assert.That(local.Dashing,Is.False);
        local.Pull(-local.Velocity);local.Controller.enabled=false;local.transform.position=safeFeet+Vector3.up*.16f;
        local.Controller.enabled=true;Physics.SyncTransforms();local.Controller.Move(Vector3.down*.48f);Physics.SyncTransforms();
        Assert.That(local.Controller.isGrounded,Is.True);
        float dashCooldown=local.DashRemaining(s.Clock);Assert.That(dashCooldown,Is.GreaterThan(0));
        Assert.That(oracle.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.True);
        start=s.LiveEvent.Start;s.SampleLiveEventForReview(start+def.Warning+.5f);
        Assert.That(local.DashRemaining(s.Clock),Is.EqualTo(dashCooldown).Within(.0001f));
        Assert.That(s.ChaosSwapMovedMask&Slot(local),Is.Not.Zero);
        var swapped=Positions(s);
        Assert.That(s.Ritual.TryStart(local,s.Clock,s.Remaining),Is.False,"rejected ritual cannot preempt");
        SamePositions(s,swapped);Assert.That(s.LiveEvent.Spec?.Id,Is.EqualTo(EventId));
        for(int i=0;i<s.catalog.combat.ultimateKills;i++)local.State.CreditKill(false);
        Assert.That(s.Ritual.TryStart(local,s.Clock,s.Remaining),Is.True);
        Assert.That(s.ChaosSwapMovedMask,Is.Zero);Assert.That(s.LiveEvent.IsActive,Is.False);
        SamePositions(s,swapped);
        s.SampleLiveEventForReview(start+def.Total+.2f);yield return null;SamePositions(s,swapped);
        s.BackToLobby();s.enabled=true;yield return null;s.SetChaosEnabled(false);
    }

    [UnityTest] public IEnumerator AirborneUnsafeEdgeAndLavaFailTheRealSwapOracle(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        var rules=new ChaosWorldRules();
        Assert.That(s.SelectArena("island"),Is.True);s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        var pair=new ChaosWorldRules.SwapPair(s.Actors[0],s.Actors[1]);PlaceValidPair(s,rules,pair);
        Vector2 stable=Plane(pair.First.transform.position);
        // A third familiar is actual solid occupancy of a destination;
        // the two-person exchange must not tunnel into that volume.
        var third=s.Actors[2];Vector2 thirdOld=Plane(third.transform.position);
        third.Respawn(pair.First.transform.position+Vector3.right*.68f);Physics.SyncTransforms();
        Assert.That(rules.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.False,"another familiar occupies padded swap volume");
        PlaceGrounded(s,third,thirdOld);Assert.That(PlaceGrounded(s,pair.First,stable),Is.True);
        var above=pair.First.transform.position+Vector3.up*2;pair.First.Respawn(above);Physics.SyncTransforms();
        // CharacterController.isGrounded is the result of its most recent
        // Move, not a new support query after teleporting the test fixture.
        // Sample an actual small movement in the air before testing it.
        pair.First.Controller.Move(Vector3.down*.025f);Physics.SyncTransforms();
        Assert.That(pair.First.Controller.isGrounded,Is.False);
        Assert.That(rules.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.False,"airborne actor rejected");
        Assert.That(PlaceGrounded(s,pair.First,stable),Is.True);
        bool edgeFound=false;
        for(int i=0;i<48&&!edgeFound;i++){
            float a=i*Mathf.PI/24;var outward=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            for(float inset=.18f;inset<=.86f;inset+=.17f){
                var p=outward*(s.Arena.Spec.radius-inset);
                var outside=p+outward*1.02f;
                if(!s.Arena.TryFloor(p.x,p.y,s.Clock,out _)||s.Arena.TryFloor(outside.x,outside.y,s.Clock,out _))continue;
                if(!PlaceGrounded(s,pair.First,p))continue;
                var actual=Plane(pair.First.transform.position);bool unsupported=false;
                for(int k=0;k<8;k++){
                    var endpoint=actual+new Vector2(Mathf.Cos(k*Mathf.PI/4),Mathf.Sin(k*Mathf.PI/4))*.95f;
                    if(!s.Arena.TryFloor(endpoint.x,endpoint.y,s.Clock,out _)){unsupported=true;break;}
                }
                if(!unsupported)continue;
                edgeFound=true;Assert.That(rules.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.False,"footprint beyond real rim rejected");break;
            }
        }
        Assert.That(edgeFound,Is.True,"test needs an actual reachable edge, not an invisible safety barrier");
        s.BackToLobby();s.enabled=true;yield return null;
        Assert.That(s.SelectArena("volcano"),Is.True);s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        pair=new ChaosWorldRules.SwapPair(s.Actors[0],s.Actors[1]);PlaceValidPair(s,rules,pair);
        bool lavaFound=false;
        foreach(var hazard in s.Arena.Spec.hazards){
            var p=new Vector2(hazard.x,hazard.z);
            if(!PlaceGrounded(s,pair.First,p)||Vector2.Distance(Plane(pair.First.transform.position),p)>=hazard.r+.95f)continue;
            lavaFound=true;Assert.That(rules.CanSwap(s.Arena,s.Actors,pair.First,pair.Second,s.Clock),Is.False,"actual grounded lava occupant must not swap");break;
        }
        Assert.That(lavaFound,Is.True,"test needs actual physical lava floor");
        s.BackToLobby();s.enabled=true;yield return null;
    }
}
