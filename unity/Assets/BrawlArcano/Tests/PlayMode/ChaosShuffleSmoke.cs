using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.Player;

/// <summary>The experimental shuffle changes only physical key mapping.
/// Authority, equipped IDs, normal casting cost and cooldowns stay intact.</summary>
public sealed class ChaosShuffleSmoke {
    const string EventId="chaos_shuffle";

    static string[] Mapping(TrainingSession s,ArcaneActor actor)=>
        Enumerable.Range(0,actor.Loadout.Length).Select(i=>s.SpellIdAtSlot(actor,i)).ToArray();

    static void AssertMapping(TrainingSession s,string[][] original,bool shuffled){
        Assert.That(s.Actors.Count,Is.EqualTo(original.Length));
        for(int a=0;a<s.Actors.Count;a++){
            var actor=s.Actors[a];
            Assert.That(actor.Loadout,Is.EqualTo(original[a]),"the equipped IDs/order are never rewritten");
            var mapping=Mapping(s,actor);
            if(shuffled){
                CollectionAssert.AreEquivalent(original[a],mapping,"same mage's eight original spells");
                Assert.That(Enumerable.Range(0,mapping.Length).All(i=>mapping[i]!=original[a][i]),Is.True,
                    "all physical keys are shuffled during the active phase");
            }else Assert.That(mapping,Is.EqualTo(original[a]));
        }
    }

    static void AssertLocalHud(TrainingSession s){
        s.hud.Refresh(false);
        var mapping=Mapping(s,s.Local);
        var rects=s.hud.GetComponentsInChildren<RectTransform>(true);
        for(int i=0;i<mapping.Length;i++){
            var root=rects.Single(r=>r.name=="Grimoire seal "+(i+1));
            Assert.That(root.gameObject.activeSelf,Is.True,"shuffle retains all real spell slots");
            var painting=root.GetComponentsInChildren<Image>(true).Single(x=>x.name=="Original spell painting");
            Assert.That(painting.sprite,Is.SameAs(s.catalog.Spell(mapping[i]).illustration),"painting follows the currently bound ID");
            var key=root.GetComponentsInChildren<Text>(true).Single(x=>x.name=="Key "+i);
            Assert.That(key.text,Is.EqualTo((i+1).ToString()),"physical number does not change");
        }
        var selected=s.hud.GetComponentsInChildren<Text>(true).Single(x=>x.name=="Selected spell");
        Assert.That(selected.text,Is.EqualTo(s.SelectedSpell.spec.name));
    }

    [UnityTest] public IEnumerator OptionalShuffleRemapsRealCastsAndRestoresAcrossAllSixArenas(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        var def=LiveEventCatalog.Find(EventId);Assert.That(def,Is.Not.Null);

        // Global anomaly remains opt-in; ordinary matches are not shuffled.
        Assert.That(s.SelectArena("island"),Is.True);s.SetChaosEnabled(false);
        s.Begin(s.catalog.presets[0].spells,"astral_shift",401);yield return new WaitForFixedUpdate();s.enabled=false;
        Assert.That(s.TryReviewLiveEvent(EventId),Is.False);
        Assert.That(Mapping(s,s.Local),Is.EqualTo(s.Local.Loadout));
        s.BackToLobby();s.enabled=true;yield return null;

        foreach(var arenaId in new[]{"island","sky","glacier","volcano","forest","traps"}){
            Assert.That(s.SelectArena(arenaId),Is.True);
            s.SetChaosEnabled(true);
            s.Begin(s.catalog.presets[0].spells,"astral_shift",401);yield return new WaitForFixedUpdate();s.enabled=false;
            Assert.That(s.Playing,Is.True);Assert.That(s.ArenaId,Is.EqualTo(arenaId));
            var original=s.Actors.Select(x=>x.Loadout.ToArray()).ToArray();
            var originalLocal=s.Local.Loadout.ToArray();
            var st=s.Local.State;
            AssertMapping(s,original,false);

            // A long self-spell cooldown established before the warning
            // must survive mapping changes. This is an actual accepted cast.
            int lightKey=System.Array.IndexOf(originalLocal,"light");
            Assert.That(lightKey,Is.GreaterThanOrEqualTo(0));
            Assert.That(s.SelectSpellSlot(lightKey),Is.True);
            var sentinel=s.SelectedSpell;
            Assert.That(sentinel.spec.id,Is.EqualTo("light"));
            float start=s.Clock;
            var aim=s.Local.Center+s.Local.transform.forward*8;
            Assert.That(s.Magic.TryCast(s.Local,sentinel,aim,start),Is.True);
            float priorMana=st.Mana;

            Assert.That(s.TryReviewLiveEvent(EventId),Is.True,arenaId);
            s.SampleLiveEventForReview(start+def.Warning*.8f);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Warning));
            AssertMapping(s,original,false);
            Assert.That(s.SelectedSpell,Is.SameAs(sentinel));
            Assert.That(st.Mana,Is.EqualTo(priorMana).Within(.001f));
            AssertLocalHud(s);

            float activeAt=start+def.Warning+Mathf.Min(.95f,def.Duration*.25f);
            s.SampleLiveEventForReview(activeAt);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Active));
            Assert.That(s.LiveEvent.Spec.Id,Is.EqualTo(EventId));
            Assert.That(s.ChaosActive,Is.False,"relic combat must not suppress normal magic during the shuffle");
            AssertMapping(s,original,true);
            var activeMapping=s.Actors.Select(a=>Mapping(s,a)).ToArray();
            // A second sample in the very same active phase is stable.
            s.SampleLiveEventForReview(activeAt+.05f);
            for(int a=0;a<s.Actors.Count;a++)
                Assert.That(Mapping(s,s.Actors[a]),Is.EqualTo(activeMapping[a]));

            // Select the moved fire spell by its actual remapped physical key.
            int physical=System.Array.IndexOf(Mapping(s,s.Local),"fire");
            Assert.That(physical,Is.GreaterThanOrEqualTo(0));
            Assert.That(physical,Is.Not.EqualTo(System.Array.IndexOf(originalLocal,"fire")));
            Assert.That(s.SelectSpellSlot(physical),Is.True);
            var fire=s.SelectedSpell;
            Assert.That(fire.spec.id,Is.EqualTo("fire"));
            Assert.That(st.Mana,Is.EqualTo(priorMana).Within(.001f),"mapping itself costs no mana");
            AssertLocalHud(s);

            float castAt=activeAt+.05f;
            float oldLightRemaining=st.Remaining(sentinel.spec.id,castAt);
            Assert.That(oldLightRemaining,Is.GreaterThan(0),"prior cooldown is still running");
            string confirmed="";
            s.Magic.CastConfirmed+=(actor,spell)=>{if(actor==s.Local)confirmed=spell.spec.id;};
            float beforeCastMana=st.Mana;
            Assert.That(s.Magic.TryCast(s.Local,fire,aim,castAt),Is.True);
            Assert.That(confirmed,Is.EqualTo("fire"),"real cast confirmation must use the remapped effective ID");
            Assert.That(st.Mana,Is.EqualTo(beforeCastMana-fire.spec.cost).Within(.001f));
            Assert.That(st.Remaining(fire.spec.id,castAt),Is.EqualTo(fire.spec.cooldown).Within(.001f));
            Assert.That(st.Remaining(sentinel.spec.id,castAt),Is.EqualTo(oldLightRemaining).Within(.001f));
            Assert.That(s.Magic.TryCast(s.Local,fire,aim,castAt),Is.False,"normal recovery/cooldown applies");
            AssertMapping(s,original,true);
            float afterCastMana=st.Mana;

            s.SampleLiveEventForReview(start+def.Warning+def.Duration+def.Recovery*.5f);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Recovery));
            AssertMapping(s,original,false);
            Assert.That(s.Selected,Is.EqualTo(physical),"the chosen key remains the key");
            Assert.That(s.SelectedSpell.spec.id,Is.EqualTo(originalLocal[physical]));
            AssertLocalHud(s);
            // Compare stored timers at the same timestamp, not their natural
            // expiry in real future time. Review changes no simulation time.
            Assert.That(st.Mana,Is.EqualTo(afterCastMana).Within(.001f));
            Assert.That(st.Remaining(fire.spec.id,castAt),Is.EqualTo(fire.spec.cooldown).Within(.001f));
            Assert.That(st.Remaining(sentinel.spec.id,castAt),Is.EqualTo(oldLightRemaining).Within(.001f));
            s.SampleLiveEventForReview(start+def.Total+.05f);yield return null;
            Assert.That(s.LiveEvent.IsActive,Is.False);
            AssertMapping(s,original,false);AssertLocalHud(s);

            // A rejected ult may not end the active shuffle. Real accepted
            // ritual preemption restores the original key mapping immediately.
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True);
            s.SampleLiveEventForReview(s.Clock+def.Warning+.95f);
            AssertMapping(s,original,true);
            Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.False);
            Assert.That(s.LiveEvent.Spec.Id,Is.EqualTo(EventId));
            AssertMapping(s,original,true);
            for(int n=0;n<s.catalog.combat.ultimateKills;n++)st.CreditKill(false);
            Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.True);
            Assert.That(s.LiveEvent.IsActive,Is.False);
            AssertMapping(s,original,false);AssertLocalHud(s);
            Assert.That(st.Mana,Is.EqualTo(afterCastMana).Within(.001f));
            Assert.That(st.Remaining(fire.spec.id,castAt),Is.EqualTo(fire.spec.cooldown).Within(.001f));

            // Leaving a match mid-anomaly also clears the direct phase-derived
            // mapping and none of its presentation may survive the lobby.
            s.Ritual.Clear();yield return null;
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True);
            s.SampleLiveEventForReview(s.Clock+def.Warning+.95f);
            AssertMapping(s,original,true);
            s.BackToLobby();
            Assert.That(s.LiveEvent.IsActive,Is.False);
            Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);
            s.enabled=true;yield return null;
        }
    }
}
