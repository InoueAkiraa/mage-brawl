using System.Collections;
using System.Linq;
using UnityEngine.UI;
using BrawlArcano.Gameplay;
using BrawlArcano.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BrawlArcano.Tests {
    public sealed class GrimoireUiSmoke {
        [UnityTest] public IEnumerator PhysicalLeafTurnsViaActualPointerAndKeyboard(){
            yield return SceneManager.LoadSceneAsync("Training");yield return null;
            var session=Object.FindAnyObjectByType<TrainingSession>();
            Assert.That(session,Is.Not.Null);
            yield return GrimoireReviewCapture.ProbeAutomaticTurn(session);
            Assert.That(session.hud.CurrentGrimoireSpread,Is.EqualTo(GrimoireSpread.Duel));
            Assert.That(session.hud.GrimoireTurning,Is.False);
            Assert.That(session.hud.GrimoireTurn.Leaf.gameObject.activeInHierarchy,Is.False);
        }
        [UnityTest] public IEnumerator VisibleInkControlsPreserveRealMatchState(){
            yield return SceneManager.LoadSceneAsync("Training");yield return null;
            var session=Object.FindAnyObjectByType<TrainingSession>();
            Assert.That(session,Is.Not.Null);
            GrimoireReviewCapture.Report result=null;
            yield return GrimoireReviewCapture.Exercise(session,null,false,8,row=>result=row);
            Assert.That(result,Is.Not.Null);
            Assert.That(result.passed,Is.True);
            Assert.That(result.realClicks,Is.GreaterThan(20));
            Assert.That(result.controlsChecked,Is.GreaterThan(30));
            Assert.That(result.spellsTested,Is.EqualTo(8));
            Assert.That(result.bookThickness,Is.GreaterThan(.02f));
            Assert.That(result.turnNonplanarity,Is.GreaterThan(.005f));
            Assert.That(result.turnGateProved&&result.cleanupProved&&result.keyboardPageTurnProved,Is.True);
            Assert.That(result.submitDuringTurnBlocked&&result.turnCancelledOnHide&&result.turnReentryProved&&result.turnDisableReentryProved,Is.True);
            Assert.That(result.inputDevicesRestored&&result.bookCameraRestored,Is.True);
        }
        [UnityTest] public IEnumerator RitualEngravingsAndLedgerReflectActualState(){
            yield return SceneManager.LoadSceneAsync("Training");yield return null;
            var session=Object.FindAnyObjectByType<TrainingSession>();
            session.ReviewControlled=true;session.SetChaosEnabled(false);
            session.Begin(session.catalog.presets[0].spells,session.catalog.presets[0].ultimate);
            yield return new WaitForFixedUpdate();
            var state=session.Local.State;
            var battle=session.hud.GetComponentsInChildren<RectTransform>(true).Single(x=>x.name=="HUD • keeper instruments");
            var labels=battle.GetComponentsInChildren<Text>(true);
            var ritual=labels.Single(x=>x.name=="Ritual charge");
            var score=labels.Single(x=>x.name=="Scores");
            var marks=battle.GetComponentsInChildren<ArcaneDialGraphic>(true).Where(x=>x.name.StartsWith("Ritual engraving ")).ToArray();
            Assert.That(marks.Length,Is.EqualTo(session.catalog.combat.ultimateKills));
            for(int i=0;i<marks.Length;i++){
                state.CreditKill(false);session.hud.Refresh(true);
                Assert.That(marks.Count(x=>x.Focused),Is.EqualTo(i+1));
            }
            Assert.That(ritual.text,Does.Contain("RITUAL PRONTO"));
            Assert.That(score.gameObject.activeInHierarchy,Is.True);
            foreach(var actor in session.Actors)
                Assert.That(score.text,Does.Contain($"{actor.DisplayName}  {actor.State.Kills} / {actor.State.Deaths}"));
            session.hud.Refresh(false);Assert.That(score.gameObject.activeInHierarchy,Is.False);
            Assert.That(session.Ritual.TryStart(session.Local,session.Clock,session.Remaining),Is.True);
            session.hud.Refresh(false);
            Assert.That(ritual.text,Is.EqualTo(session.catalog.Ritual(session.ActiveRitual).name));
            Assert.That(marks.All(x=>x.Focused),Is.True);
            session.BackToLobby();yield return null;
            Assert.That(battle.gameObject.activeInHierarchy,Is.False);
            Assert.That(session.hud.GrimoireVisible,Is.True);
        }
    }
}
