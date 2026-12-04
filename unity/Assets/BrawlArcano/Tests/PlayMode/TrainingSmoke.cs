using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using BrawlArcano.Gameplay;
using BrawlArcano.Core;
using BrawlArcano.World;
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
        Assert.That(session.Arena.structures.Length,Is.EqualTo(49));
        var target=session.Arena.structures[1];float hp=target.Hp;
        session.Magic.DamageStructure(target,hp+1,session.catalog.Spell("fire"),session.Local,session.Clock);
        Assert.That(target.IsAlive,Is.False);Assert.That(target.collision.enabled,Is.False);
        target.ApplyHp(target.spec.hp,session.Clock,Color.clear);Assert.That(target.collision.enabled,Is.True);
        var p=session.Local.State;Assert.That(p.TryCast(session.catalog.Spell("fire").spec,session.Clock),Is.True);
        Assert.That(p.CanCast(session.catalog.Spell("water").spec,session.Clock),Is.EqualTo(CastRejection.Recovery));
        session.BackToLobby();yield return null;
        Assert.That(session.Playing,Is.False);
    }
    [UnityTest] public IEnumerator ProgressiveMasonryAndPhysicalHole(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        session.ReviewControlled=true;session.Begin(session.catalog.presets[0].spells,session.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        var st=session.Arena.structures.First(x=>x.spec.kind=="column");
        Assert.That(st.HasStages,Is.True);Assert.That(st.top,Is.Not.Null);
        var spell=session.catalog.Spell("fire");
        session.Magic.DamageStructure(st,st.spec.hp*.30f,spell,session.Local,session.Clock);
        Assert.That(st.DamageStage,Is.EqualTo(1));Assert.That(st.top.gameObject.activeSelf,Is.False);Assert.That(st.collision.enabled,Is.True);
        session.Magic.DamageStructure(st,st.spec.hp*.36f,spell,session.Local,session.Clock);
        Assert.That(st.DamageStage,Is.EqualTo(2));Assert.That(st.middle.gameObject.activeSelf,Is.False);Assert.That(st.collision.enabled,Is.True);
        session.Magic.DamageStructure(st,st.spec.hp,spell,session.Local,session.Clock);
        Assert.That(st.DamageStage,Is.EqualTo(3));Assert.That(st.collision.enabled,Is.False);Assert.That(st.ruin.gameObject.activeSelf,Is.True);
        st.ApplyHp(st.spec.hp,session.Clock,Color.clear);Assert.That(st.top.gameObject.activeSelf,Is.True);Assert.That(st.collision.enabled,Is.True);
        float lo=100,hi=-100;
        for(int x=-28;x<=28;x+=4)for(int z=-28;z<=28;z+=4)if(x*x+z*z<900){
            Assert.That(session.Arena.TryFloor(x,z,session.Clock,out var surfaceY),Is.True,$"Continuous intact floor: {x},{z}");
            lo=Mathf.Min(lo,surfaceY);hi=Mathf.Max(hi,surfaceY);
        }
        Assert.That(hi-lo,Is.GreaterThan(1.1f),"Terrain has physical elevation variation");
        var tile=session.Arena.terrain.First(t=>{
            var center=(t.min+t.max)*.5f;
            return !t.reinforced&&center.magnitude<26&&t.Contains(center.x,center.y)&&
                session.Arena.structures.All(x=>t.Distance(x.spec.x,x.spec.z)>1.8f)&&
                session.Arena.terrain.All(other=>other==t||other.Distance(center.x,center.y)>1.1f);
        });
        var p=(tile.min+tile.max)*.5f;
        Assert.That(session.Arena.TryFloor(p.x,p.y,session.Clock,out var y),Is.True);
        var hit=new Vector3(p.x,y,p.y);
        session.Magic.DamageTerrain(tile,49,spell,session.Local,session.Clock,hit);
        Assert.That(tile.DamageStage,Is.EqualTo(1));Assert.That(tile.collision.enabled,Is.True);
        session.Magic.DamageTerrain(tile,64,spell,session.Local,session.Clock,hit);
        Assert.That(tile.DamageStage,Is.EqualTo(2));Assert.That(tile.collision.enabled,Is.True);
        session.Magic.DamageTerrain(tile,100,spell,session.Local,session.Clock,hit);
        Physics.SyncTransforms();
        Assert.That(tile.DamageStage,Is.EqualTo(3));Assert.That(tile.collision.enabled,Is.False);
        Assert.That(session.Arena.TryFloor(p.x,p.y,session.Clock,out _),Is.False);
        session.Local.Respawn(hit+Vector3.up*.20f);
        yield return new WaitForSeconds(.85f);
        Assert.That(session.Local.transform.position.y,Is.LessThan(y-.4f));
        var safe=session.Arena.terrain.First(t=>t.reinforced);
        session.Magic.DamageTerrain(safe,999,spell,session.Local,session.Clock,hit);
        Assert.That(safe.Alive,Is.True);
        tile.Restore();Physics.SyncTransforms();
        Assert.That(session.Arena.TryFloor(p.x,p.y,session.Clock,out _),Is.True);
        session.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator EveryElementConfirmsCastAndUniqueImpact(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        session.ReviewControlled=true;session.Begin(GameData.Elements,session.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        string confirmed=null;
        session.Magic.ImpactConfirmed+=(actor,point,id)=>{if(actor==session.Local)confirmed=id;};
        foreach(var id in GameData.Elements){
            confirmed=null;
            var feet=new Vector3(18,0,0);
            Assert.That(session.Arena.TryFloor(feet.x,feet.z,session.Clock,out var y),Is.True);
            feet.y=y+.2f;session.Local.Respawn(feet);
            var spell=session.catalog.Spell(id);
            var target=session.Arena.structures[1].transform.position+Vector3.up*1.3f;
            Assert.That(session.Magic.TryCast(session.Local,spell,target,session.Clock),Is.True,"Cast "+id);
            float deadline=Time.realtimeSinceStartup+10;
            while(confirmed!=id&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(confirmed,Is.EqualTo(id),"Confirmed impact "+id);
            Assert.That(session.effects.GetComponentsInChildren<BrawlArcano.VFX.FxEnvelope>().Any(x=>x.name.Contains("• "+id)),Is.True,"Element signature "+id);
            if(id=="gravity")Assert.That(session.effects.GetComponentsInChildren<BrawlArcano.VFX.ZoneVisual>().Any(z=>z.element=="gravity"),Is.True);
        }
        session.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator WalkableObservatoryTerracesAndAttachedDressing(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        session.ReviewControlled=true;session.Begin(GameData.Elements,session.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        for(int i=0;i<4;i++){
            float x=CitadelTerrace.Radius-i*.62f-.22f;
            Assert.That(session.Arena.TryFloor(x,0,session.Clock,out var y),Is.True);
            Assert.That(y,Is.EqualTo(CitadelTerrace.Base+CitadelTerrace.Step*(i+1)).Within(.025f));
            Assert.That(session.Arena.terrain.Any(t=>t.reinforced&&t.Contains(x,0)),Is.True);
        }
        var owner=session.Arena.terrain.First(t=>!t.reinforced&&t.surface.GetComponentsInChildren<Transform>(true).Any(x=>x.name.StartsWith("Library · ")));
        var root=owner.surface.gameObject;
        owner.Damage(200,session.Clock);
        Assert.That(root.activeSelf,Is.False,"Outboard architecture/rubble must disappear with collapsed sector");
        owner.Restore();Assert.That(root.activeSelf,Is.True);
        session.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator ObservatoryCrownAndInlayFollowDestruction(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        session.ReviewControlled=true;session.Begin(GameData.Elements,session.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        var hero=session.Arena.structures.First(s=>s.spec.kind=="tower");
        Assert.That(hero.instrument.gameObject.activeInHierarchy,Is.True);
        Assert.That(hero.instrument.GetComponent<CrownAmbience>(),Is.Not.Null);
        session.Magic.DamageStructure(hero,hero.Hp*.65f,session.catalog.Spell("fire"),session.Local,session.Clock);
        Assert.That(hero.instrument.gameObject.activeSelf,Is.False);
        hero.ApplyHp(hero.spec.hp,session.Clock,Color.clear);
        Assert.That(hero.instrument.gameObject.activeSelf,Is.True);
        var tile=session.Arena.terrain.First(t=>!t.reinforced&&t.stages[0].GetIndexCount(5)>0);
        var before=tile.stages[0].GetIndexCount(5);
        Assert.That(tile.stages[2].GetIndexCount(5),Is.LessThanOrEqualTo(before));
        tile.Damage(200,session.Clock);Assert.That(tile.surface.gameObject.activeSelf,Is.False);
        tile.Restore();Assert.That(tile.surface.sharedMesh,Is.EqualTo(tile.stages[0]));
        session.BackToLobby();yield return null;
    }
}
