using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.Player;
using BrawlArcano.VFX;

public sealed class ChaosAnomalySmoke {
    const string EventId="chaos_relics";

    static string ExpectedArtifact(LiveEventFrame frame,int slot){
        bool blade=((frame.Seed+(uint)slot)&1u)!=0;
        return FestivalRelicMesh.ChaosName(blade?FestivalRelicMesh.ChaosLightBladeId:FestivalRelicMesh.ChaosProjectorId);
    }

    static void AssertAssignments(TrainingSession s){
        var expected=s.Actors.Select(a=>ExpectedArtifact(s.LiveEvent,a.Slot)).ToArray();
        Assert.That(expected.Distinct().Count(),Is.EqualTo(2));
        Assert.That(expected.All(n=>!string.IsNullOrEmpty(n)),Is.True);
        Assert.That(s.Actors.Select(a=>a.staffRelic.FestivalArtifact).ToArray(),Is.EqualTo(expected));
        Assert.That(s.cameraRig.Relic.FestivalArtifact,Is.EqualTo(ExpectedArtifact(s.LiveEvent,s.Local.Slot)));
        Assert.That(s.ChaosEquipmentName,Is.EqualTo(s.cameraRig.Relic.FestivalArtifact));
    }
    static void AssertOriginalLoadouts(TrainingSession s,string[][] loadouts,string[] rituals){
        Assert.That(s.Actors.Count,Is.EqualTo(loadouts.Length));
        for(int i=0;i<loadouts.Length;i++){
            Assert.That(s.Actors[i].Loadout,Is.EqualTo(loadouts[i]),"original arcane spells must survive the anomaly");
            Assert.That(s.Actors[i].RitualId,Is.EqualTo(rituals[i]));
        }
    }
    static void AssertOriginalVisuals(TrainingSession s,int[] renderCounts,int viewCount){
        Assert.That(s.Actors.All(a=>a.staffRelic.FestivalArtifact==""),Is.True);
        Assert.That(s.cameraRig.Relic.FestivalArtifact,Is.Empty);
        Assert.That(s.cameraRig.Inspecting,Is.False);
        Assert.That(s.Actors.Select(a=>a.staffRelic.GetComponentsInChildren<Renderer>(true).Length).ToArray(),Is.EqualTo(renderCounts));
        Assert.That(s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length,Is.EqualTo(viewCount));
    }
    static int[] StaffRenderCounts(TrainingSession s)=>s.Actors.Select(a=>a.staffRelic.GetComponentsInChildren<Renderer>(true).Length).ToArray();

    [UnityTest] public IEnumerator OptionalChaosAnomalyWorksWithinAllSixNormalDuels(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        var def=LiveEventCatalog.Find(EventId);Assert.That(def,Is.Not.Null);
        foreach(var arenaId in new[]{"island","sky","glacier","volcano","forest","traps"}){
            Assert.That(s.SelectArena(arenaId),Is.True);
            s.SetChaosEnabled(false);
            s.Begin(GameData.Elements,"meteorfall",401);yield return new WaitForFixedUpdate();s.enabled=false;
            Assert.That(s.TryReviewLiveEvent(EventId),Is.False,arenaId+" is opt-in");
            Assert.That(s.ChaosActive,Is.False);
            var aim=s.Local.Center+s.Local.transform.forward*3;
            Assert.That(s.TryChaosAttackForReview(aim),Is.False);
            Assert.That(s.cameraRig.Relic.FestivalArtifact,Is.Empty);
            s.BackToLobby();s.enabled=true;yield return null;

            s.SetChaosEnabled(true);
            s.Begin(GameData.Elements,"meteorfall",401);yield return new WaitForFixedUpdate();s.enabled=false;
            Assert.That(s.Playing,Is.True);Assert.That(s.ArenaId,Is.EqualTo(arenaId));
            var loadouts=s.Actors.Select(a=>a.Loadout.ToArray()).ToArray();
            var rituals=s.Actors.Select(a=>a.RitualId).ToArray();
            Assert.That(s.SelectSpellSlot(3),Is.True);
            int selected=s.Selected;var selectedSpell=s.SelectedSpell;
            float mana=s.Local.State.Mana,baseGravity=s.MatchGravity,baseFriction=s.MatchFriction;
            int arenaColliders=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            int[] renderCounts=StaffRenderCounts(s);
            int viewCount=s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length;
            aim=s.Local.Center+s.Local.transform.forward*3;
            Assert.That(s.TryChaosAttackForReview(aim),Is.False,"normal duel is still magical before the event");
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True,arenaId);
            float start=s.Clock,activeTime=start+def.Warning+.95f;
            s.SampleLiveEventForReview(start+def.Warning*.8f);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Warning));
            Assert.That(s.ChaosActive,Is.False);Assert.That(s.TryChaosAttackForReview(aim),Is.False);
            Assert.That(s.MatchGravity,Is.EqualTo(baseGravity));Assert.That(s.MatchFriction,Is.EqualTo(baseFriction));
            Assert.That(s.Local.State.Mana,Is.EqualTo(mana));

            s.SampleLiveEventForReview(activeTime);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Active));
            Assert.That(s.ChaosActive,Is.True);
            AssertAssignments(s);
            Assert.That(s.MatchGravity,Is.EqualTo(baseGravity));Assert.That(s.MatchFriction,Is.EqualTo(baseFriction));
            Assert.That(s.Arena.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(arenaColliders));
            var modelRoot=s.Arena.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Live event presentation • "+EventId);
            Assert.That(modelRoot.GetComponentsInChildren<Collider>(true),Is.Empty);
            AssertOriginalLoadouts(s,loadouts,rituals);
            Assert.That(s.Magic.TryCast(s.Local,selectedSpell,aim,s.Clock),Is.False,"arcane attack suppressed only in active anomaly");
            Assert.That(s.Local.State.Mana,Is.EqualTo(mana));

            Assert.That(s.cameraRig.TryInspectArtifact(),Is.True);
            Assert.That(s.cameraRig.Inspecting,Is.True);
            for(int i=0;i<6;i++)s.cameraRig.Present(.04f);
            Assert.That(s.TryChaosAttackForReview(aim),Is.True);
            Assert.That(s.cameraRig.Inspecting,Is.False,"accepted fictional attack cancels inspection");
            Assert.That(s.ChaosAttackRemaining,Is.GreaterThan(0));
            Assert.That(s.TryChaosAttackForReview(aim),Is.False,"same simulation tick cannot attack twice");
            Assert.That(s.Local.State.Mana,Is.EqualTo(mana),"temporary equipment has independent cooldown, not mana");
            s.SampleLiveEventForReview(activeTime+2f);
            Assert.That(s.ChaosAttackRemaining,Is.LessThan(.001f));
            Assert.That(s.TryChaosAttackForReview(aim),Is.True,"elapsed simulation time—not wall time—recharges attack");
            Assert.That(s.Local.State.Mana,Is.EqualTo(mana));
            Assert.That(s.Selected,Is.EqualTo(selected));Assert.That(s.SelectedSpell,Is.SameAs(selectedSpell));

            s.SampleLiveEventForReview(start+def.Warning+def.Duration+def.Recovery*.5f);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Recovery));
            Assert.That(s.ChaosActive,Is.False);Assert.That(s.TryChaosAttackForReview(aim),Is.False);
            s.SampleLiveEventForReview(start+def.Total+.05f);yield return null;
            Assert.That(s.LiveEvent.IsActive,Is.False);Assert.That(s.ChaosActive,Is.False);
            Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);Assert.That(s.ChaosEquipmentName,Is.Empty);
            Assert.That(s.TryChaosAttackForReview(aim),Is.False);
            AssertOriginalVisuals(s,renderCounts,viewCount);
            AssertOriginalLoadouts(s,loadouts,rituals);
            Assert.That(s.Selected,Is.EqualTo(selected));Assert.That(s.SelectedSpell,Is.SameAs(selectedSpell));
            Assert.That(s.Local.State.Mana,Is.EqualTo(mana));
            Assert.That(s.Arena.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(arenaColliders));
            // Existing, canonical projectile spell is active again. Use a
            // deterministic selection instead of assuming every variant can cast.
            var ordinary=s.catalog.Spell(s.Local.Loadout[0]);
            Assert.That(s.Magic.TryCast(s.Local,ordinary,aim,s.Clock),Is.True,"normal magic restored after anomaly");
            s.BackToLobby();s.enabled=true;yield return null;
        }
        s.SetChaosEnabled(false);
    }

    // Select a deterministic match seed which produces the requested local
    // fictional item, instead of hard-coding PRNG outputs or changing slots.
    static int SeedFor(bool blade){
        for(int seed=1;seed<=128;seed++){
            var sched=new LiveEventSchedule("island",seed,chaos:true);
            Assert.That(sched.TryStart(EventId,0,180,false),Is.True);
            if(((sched.Current(0).Seed&1u)!=0)==blade)return seed;
        }
        Assert.Fail("Both event assignments must be reachable with deterministic seeds.");return -1;
    }

    // Find two nearby free standing volumes on the actual arena before
    // repositioning actors. No bypass of cover, enemy or damage authority.
    static void PlaceNearbyOpponent(TrainingSession s,ArcaneActor opponent){
        float spacing=1.6f;
        foreach(var tile in s.Arena.terrain.Where(t=>t.Alive)){
            var center=tile.WorldCenter;
            foreach(var d in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down}){
                var a=center-d*(spacing*.5f);var b=center+d*(spacing*.5f);
                if(!s.Arena.TryFloor(a.x,a.y,s.Clock,out var y0)||!s.Arena.TryFloor(b.x,b.y,s.Clock,out var y1)||Mathf.Abs(y0-y1)>.22f)continue;
                var p=new Vector3(a.x,y0+.15f,a.y);var q=new Vector3(b.x,y1+.15f,b.y);
                if(Physics.OverlapSphere(p+Vector3.up*.9f,.57f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Length!=0||
                   Physics.OverlapSphere(q+Vector3.up*.9f,.57f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Length!=0)continue;
                if(s.Magic.Covered(p+Vector3.up,q+Vector3.up))continue;
                s.Local.Respawn(p);opponent.Respawn(q);
                s.Local.transform.rotation=Quaternion.LookRotation(q-p);
                Physics.SyncTransforms();s.cameraRig.LookAt(opponent.Center);s.cameraRig.Present(.033f);
                return;
            }
        }
        Assert.Fail("Fixture requires two actual nearby unobstructed standing volumes on Cidadela.");
    }

    [UnityTest] public IEnumerator ChaosDamageAndRitualPreemptionUseRealAuthorityAndReenterCleanly(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        Assert.That(s.SelectArena("island"),Is.True);s.SetChaosEnabled(true);
        var def=LiveEventCatalog.Find(EventId);Assert.That(def,Is.Not.Null);
        foreach(bool blade in new[]{false,true}){
            s.Begin(GameData.Elements,"astral_shift",SeedFor(blade));yield return new WaitForFixedUpdate();s.enabled=false;
            var opponent=s.Actors[1];PlaceNearbyOpponent(s,opponent);
            var loadouts=s.Actors.Select(a=>a.Loadout.ToArray()).ToArray();
            var rituals=s.Actors.Select(a=>a.RitualId).ToArray();
            int[] renderCounts=StaffRenderCounts(s);int viewCount=s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length;
            float mana=s.Local.State.Mana,hp=opponent.State.Hp;
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True);
            float start=s.Clock;
            s.SampleLiveEventForReview(start+def.Warning*.8f);
            Assert.That(s.TryChaosAttackForReview(opponent.Center),Is.False);
            Assert.That(opponent.State.Hp,Is.EqualTo(hp));
            s.SampleLiveEventForReview(start+def.Warning+1.1f);
            Assert.That(s.ChaosActive,Is.True);AssertAssignments(s);
            Assert.That(s.ChaosEquipmentName,Is.EqualTo(FestivalRelicMesh.ChaosName(blade?FestivalRelicMesh.ChaosLightBladeId:FestivalRelicMesh.ChaosProjectorId)));
            Assert.That(s.TryChaosAttackForReview(opponent.Center),Is.True);
            Assert.That(opponent.State.Hp,Is.LessThan(hp),"real nearby enemy receives temporary item damage");
            Assert.That(opponent.State.LastAttacker,Is.EqualTo(s.Local.State.Id));
            float damaged=opponent.State.Hp;
            Assert.That(s.TryChaosAttackForReview(opponent.Center),Is.False);
            Assert.That(opponent.State.Hp,Is.EqualTo(damaged));
            Assert.That(s.Local.State.Mana,Is.EqualTo(mana));

            Assert.That(s.cameraRig.TryInspectArtifact(),Is.True);
            Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.False,"no ritual charge; rejected ult cannot preempt the anomaly");
            Assert.That(s.ChaosActive,Is.True);Assert.That(s.cameraRig.Inspecting,Is.True);
            for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
            Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.True);
            Assert.That(s.Ritual.ActiveId,Is.EqualTo("astral_shift"));
            Assert.That(s.LiveEvent.IsActive,Is.False);Assert.That(s.ChaosActive,Is.False);
            Assert.That(s.TryChaosAttackForReview(opponent.Center),Is.False);
            Assert.That(s.TryReviewLiveEvent(EventId),Is.False,"accepted ritual warning owns presentation");
            yield return null;
            AssertOriginalVisuals(s,renderCounts,viewCount);AssertOriginalLoadouts(s,loadouts,rituals);
            Assert.That(opponent.State.Hp,Is.EqualTo(damaged),"visual restore never heals prior damage");

            s.Ritual.Clear();yield return null;
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True,"controlled review can reenter after a clean ritual release");
            s.SampleLiveEventForReview(s.Clock+def.Warning+1.1f);
            Assert.That(s.ChaosActive,Is.True);AssertAssignments(s);
            Assert.That(s.ChaosAttackRemaining,Is.LessThan(.001f),"new anomaly has a fresh cooldown");
            s.SampleLiveEventForReview(s.Clock+def.Total+.05f);yield return null;
            AssertOriginalVisuals(s,renderCounts,viewCount);AssertOriginalLoadouts(s,loadouts,rituals);
            Assert.That(s.ChaosActive,Is.False);Assert.That(s.TryChaosAttackForReview(opponent.Center),Is.False);
            Assert.That(opponent.State.Hp,Is.EqualTo(damaged));
            s.BackToLobby();s.enabled=true;yield return null;
        }
        s.SetChaosEnabled(false);
    }
    [UnityTest] public IEnumerator EndOfDuelAndRagdollReleaseTemporaryArtifacts(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        s.SetChaosEnabled(true);s.Begin(GameData.Elements,"meteorfall",SeedFor(false));yield return new WaitForFixedUpdate();s.enabled=false;
        var def=LiveEventCatalog.Find(EventId);
        var ordinary=s.catalog.Spell(s.Local.Loadout[0]);var aim=s.Local.Center+s.Local.transform.forward*3;
        Assert.That(s.Magic.TryCast(s.Local,ordinary,aim,s.Clock),Is.True);
        float mana=s.Local.State.Mana,ordinaryCooldown=s.Local.State.Remaining(ordinary.spec.id,s.Clock);
        Assert.That(ordinaryCooldown,Is.GreaterThan(0));Assert.That(s.TryReviewLiveEvent(EventId),Is.True);
        float active=s.Clock+def.Warning+.95f;
        s.SampleLiveEventForReview(active);Assert.That(s.ChaosActive,Is.True);
        Assert.That(s.ChaosCharge,Is.EqualTo(100).Within(.001f));
        Assert.That(s.TryChaosAttackForReview(aim),Is.True);
        Assert.That(s.ChaosCharge,Is.LessThan(100));
        Assert.That(s.Local.State.Mana,Is.EqualTo(mana));
        Assert.That(s.Local.State.Remaining(ordinary.spec.id,s.Clock),Is.EqualTo(ordinaryCooldown));
        // The game has a real victory branch after ReviewFixedStep. Select
        // the active phase here to exercise death and victory on that exact
        // fixed simulation tick, rather than invoking private Finish directly.
        bool sampled=false;
        s.ReviewFixedStep=now=>{
            s.ReviewFixedStep=null;s.SampleLiveEventForReview(active);
            Assert.That(s.ChaosActive,Is.True);sampled=true;
            var opponent=s.Actors[1];Assert.That(opponent.transform.position.y,Is.GreaterThan(s.Arena.Spec.killY+1));
            opponent.State.Eliminate();
            for(int i=0;i<10;i++)s.Local.State.CreditKill(false);
        };
        s.enabled=true;yield return new WaitForFixedUpdate();yield return null;
        Assert.That(sampled,Is.True);Assert.That(s.Playing,Is.False);Assert.That(s.Finished,Is.True);
        Assert.That(s.LiveEvent.IsActive,Is.False);Assert.That(s.ChaosActive,Is.False);
        Assert.That(s.ChaosCharge,Is.Zero);Assert.That(s.ChaosEquipmentName,Is.Empty);
        Assert.That(s.Magic.SuppressPlayerMagic,Is.False);
        Assert.That(s.TryChaosAttackForReview(aim),Is.False);
        Assert.That(s.cameraRig.Relic.FestivalArtifact,Is.Empty);
        var corpse=GameObject.Find("Familiar • ragdoll");Assert.That(corpse,Is.Not.Null);
        Assert.That(corpse.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Anomalia •")||t.name.StartsWith("Feira •")),Is.False);
        var housing=corpse.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r=>r.name=="KeeperSceptre");
        Assert.That(housing,Is.Not.Null);Assert.That(housing.forceRenderingOff,Is.False);
        Assert.That(s.effects.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="Chaos optical crescent"||t.name=="Chaos prismatic pulse"),Is.False);
        Assert.That(s.effects.GetComponentsInChildren<AudioSource>(true).Any(x=>x.clip&&(x.clip.name=="Original prism pulse cue"||x.clip.name=="Original optical crescent cue")),Is.False);
        s.BackToLobby();s.SetChaosEnabled(false);yield return null;
    }

}
