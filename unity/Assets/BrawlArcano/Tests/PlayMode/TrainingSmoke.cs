using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using BrawlArcano.Gameplay;
using BrawlArcano.Core;
public sealed class TrainingSmoke {
    [UnityTest] public IEnumerator NativeArenaAndSpellLoop(){
        yield return SceneManager.LoadSceneAsync("Training");
        yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        Assert.That(session,Is.Not.Null);
        session.Begin(session.catalog.presets[0].spells,session.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        Assert.That(session.Local,Is.Not.Null);
        Assert.That(session.Actors.Count,Is.EqualTo(4));
        Assert.That(session.Arena.structures.Length,Is.EqualTo(37));
        var target=session.Arena.structures[1];float hp=target.Hp;
        session.Magic.DamageStructure(target,hp+1,session.catalog.Spell("fire"),session.Local,session.Clock);
        Assert.That(target.IsAlive,Is.False);Assert.That(target.collision.enabled,Is.False);
        target.ApplyHp(target.spec.hp,session.Clock,Color.clear);Assert.That(target.collision.enabled,Is.True);
        var p=session.Local.State;Assert.That(p.TryCast(session.catalog.Spell("fire").spec,session.Clock),Is.True);
        Assert.That(p.CanCast(session.catalog.Spell("water").spec,session.Clock),Is.EqualTo(CastRejection.Recovery));
        session.BackToLobby();yield return null;
        Assert.That(session.Playing,Is.False);
    }
}
