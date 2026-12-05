using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using BrawlArcano.Gameplay;
using GraphicsTier=BrawlArcano.Gameplay.GraphicsTier;
using BrawlArcano.Core;
using BrawlArcano.World;
public sealed class TrainingSmoke {
    [UnityTest] public IEnumerator FissuresAndBloomsTrackRealDestructionWithoutResurrection(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        Assert.That(s.SelectArena("glacier"),Is.True);s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        var def=LiveEventCatalog.Find("glacier_fracture");Assert.That(s.TryReviewLiveEvent(def.Id),Is.True);
        s.SampleLiveEventForReview(s.Clock+def.Warning+4);
        var root=s.Arena.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Live event presentation • "+def.Id);
        var traces=root.GetComponentsInChildren<MeshRenderer>(true);
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.Alive&&traces.Any(r=>r.name=="Luminous fissure • "+t.name&&r.enabled));
        var mark=traces.First(r=>r.name=="Luminous fissure • "+tile.name&&r.enabled);
        tile.Damage(TerrainTile.MaxHp,s.Clock);
        s.SampleLiveEventForReview(s.Clock+def.Warning+5);
        Assert.That(mark.enabled,Is.False);Assert.That(tile.Alive,Is.False);Assert.That(tile.collision.enabled,Is.False);
        s.SampleLiveEventForReview(s.Clock+def.Total+.1f);yield return null;
        Assert.That(tile.Hp,Is.Zero);Assert.That(tile.collision.enabled,Is.False);
        s.BackToLobby();s.enabled=true;yield return null;
        Assert.That(s.SelectArena("forest"),Is.True);s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        def=LiveEventCatalog.Find("forest_bloom");Assert.That(s.TryReviewLiveEvent(def.Id),Is.True);
        s.SampleLiveEventForReview(s.Clock+def.Warning+4);
        root=s.Arena.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Live event presentation • "+def.Id);
        var blooms=root.GetComponentsInChildren<MeshRenderer>(true);
        var owner=s.Arena.structures.First(t=>!t.spec.@fixed&&t.IsAlive&&blooms.Any(r=>r.name==BrawlArcano.VFX.ForestLiveEventVisual.BloomPrefix+t.spec.id&&r.enabled));
        var flower=blooms.First(r=>r.name==BrawlArcano.VFX.ForestLiveEventVisual.BloomPrefix+owner.spec.id);
        owner.ApplyHp(owner.spec.hp*.25f,s.Clock,Color.clear);
        s.SampleLiveEventForReview(s.Clock+def.Warning+5);
        Assert.That(owner.DamageStage,Is.EqualTo(2));Assert.That(flower.enabled,Is.False);
        s.SampleLiveEventForReview(s.Clock+def.Total+.1f);yield return null;
        Assert.That(owner.DamageStage,Is.EqualTo(2));Assert.That(owner.Hp,Is.EqualTo(owner.spec.hp*.25f));
        s.BackToLobby();s.enabled=true;yield return null;
    }
    [UnityTest] public IEnumerator OtherFourArenasHaveThreeOwnedLiveEventsAndRealRestoration(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        foreach(var arenaId in new[]{"glacier","volcano","forest","traps"}){
            Assert.That(s.SelectArena(arenaId),Is.True);s.Begin(GameData.Elements,"astral_shift",401);
            yield return new WaitForFixedUpdate();s.enabled=false;
            var defs=LiveEventCatalog.ForArena(arenaId);Assert.That(defs.Length,Is.EqualTo(3));
            var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;var baseDensity=RenderSettings.fogDensity;float baseSun=s.atmosphere.sun.intensity;var source=-s.atmosphere.sun.transform.forward;
            var colliders=s.Arena.GetComponentsInChildren<Collider>(true);
            var physical=colliders.ToDictionary(c=>c,c=>(enable:c.enabled,pos:c.transform.position,rot:c.transform.rotation,scale:c.transform.lossyScale));
            var actorRender=s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).ToArray();
            int fpRender=s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length;
            float structures=s.Arena.structures.Sum(t=>t.Hp),terrain=s.Arena.terrain.Sum(t=>t.Hp);
            foreach(var def in defs){
                s.graphics.Apply(GraphicsTier.High,false);
                Assert.That(s.TryReviewLiveEvent(def.Id),Is.True,def.Id);
                float start=s.Clock;
                s.SampleLiveEventForReview(start+def.Warning*.86f);
                Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Warning),def.Id);
                Assert.That(s.LiveEvents.Gravity,Is.EqualTo(1));Assert.That(s.LiveEvents.Friction,Is.EqualTo(1));
                s.SampleLiveEventForReview(start+def.Warning+def.Duration*.48f);
                Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Active));
                Assert.That(s.LiveEvents.Gravity,Is.EqualTo(def.Gravity).Within(.001f));Assert.That(s.LiveEvents.Friction,Is.EqualTo(def.Friction).Within(.001f));
                var root=s.Arena.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Live event presentation • "+def.Id);
                Assert.That(root.GetComponentsInChildren<Collider>(true),Is.Empty,def.Id);
                Assert.That(s.LiveEvents.VisibleObjects,Is.GreaterThan(0),def.Id);
                Assert.That(s.LiveEvents.MeshTriangles,Is.InRange(1,200000),def.Id);
                int high=s.LiveEvents.VisibleObjects;
                if(def.Id.StartsWith("volcano_")&&def.Id!="volcano_caldera")Assert.That(Shader.GetGlobalFloat("_ArcaneVolcanicPulse"),Is.GreaterThan(0));
                if(def.Id=="glacier_aurora")Assert.That(Shader.GetGlobalVector("_ArcaneEventSky").x,Is.EqualTo(31));
                s.graphics.Apply(GraphicsTier.Medium,false);int medium=s.LiveEvents.VisibleObjects;
                s.graphics.Apply(GraphicsTier.Potato,false);int potato=s.LiveEvents.VisibleObjects;
                Assert.That(potato,Is.InRange(1,medium),def.Id);Assert.That(medium,Is.InRange(potato,high),def.Id);
                Assert.That(s.LiveEvents.Gravity,Is.EqualTo(def.Gravity).Within(.001f));Assert.That(s.LiveEvents.Friction,Is.EqualTo(def.Friction).Within(.001f));
                s.graphics.Apply(GraphicsTier.High,false);
                Assert.That(physical.All(v=>v.Key&&v.Key.enabled==v.Value.enable&&v.Key.transform.position==v.Value.pos&&v.Key.transform.rotation==v.Value.rot&&v.Key.transform.lossyScale==v.Value.scale),Is.True,def.Id+" physical invariant");
                Assert.That(s.Arena.structures.Sum(x=>x.Hp),Is.EqualTo(structures));Assert.That(s.Arena.terrain.Sum(x=>x.Hp),Is.EqualTo(terrain));
                Assert.That(Vector3.Angle(-s.atmosphere.sun.transform.forward,source),Is.LessThan(.01f));
                s.SampleLiveEventForReview(start+def.Warning+def.Duration+def.Recovery*.5f);
                Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Recovery));
                s.SampleLiveEventForReview(start+def.Total+.02f);yield return null;
                Assert.That(s.LiveEvent.IsActive,Is.False);Assert.That(s.LiveEvents.VisibleObjects,Is.Zero);
                Assert.That(s.Arena.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Live event presentation")),Is.False);
                Assert.That(s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).ToArray(),Is.EqualTo(actorRender),def.Id);
                Assert.That(s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length,Is.EqualTo(fpRender),def.Id);
                Assert.That(RenderSettings.skybox,Is.SameAs(baseSky));Assert.That(RenderSettings.fogColor,Is.EqualTo(baseFog));
                Assert.That(RenderSettings.fogDensity,Is.EqualTo(baseDensity));Assert.That(s.atmosphere.sun.intensity,Is.EqualTo(baseSun).Within(.001f));
                Assert.That(Shader.GetGlobalFloat("_ArcaneVolcanicPulse"),Is.Zero);Assert.That(Shader.GetGlobalVector("_ArcaneEventSky"),Is.EqualTo(Vector4.zero));
                Assert.That(s.Arena.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(colliders.Length));
            }
            // Re-entry and arbitration use the live authority, not a debug
            // root deletion; accepted rituals preempt before presentation.
            Assert.That(s.TryReviewLiveEvent(defs[2].Id),Is.True);
            s.SampleLiveEventForReview(s.Clock+defs[2].Warning+2f);
            Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.False);
            Assert.That(s.LiveEvent.IsActive,Is.True);
            for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
            Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.True);
            Assert.That(s.LiveEvent.IsActive,Is.False);Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);
            Assert.That(s.atmosphere.ActiveWeather,Is.EqualTo("astral_shift"));yield return null;
            Assert.That(s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).ToArray(),Is.EqualTo(actorRender));
            Assert.That(s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length,Is.EqualTo(fpRender));
            s.BackToLobby();s.enabled=true;yield return null;
        }
    }
    [UnityTest] public IEnumerator CitadelEventsMoveOnlySceneryAndPreserveDestroyedCrown(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        var hero=s.Arena.structures.Single(t=>t.spec.kind=="tower");
        var crown=hero.instrument.GetComponent<CrownAmbience>();var orbit=hero.instrument.GetComponent<IdleOrbit>();
        var districts=s.Arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith(BrawlArcano.VFX.CitadelLiveEventVisual.DistrictPrefix))
            .ToDictionary(t=>t,t=>(position:t.localPosition,rotation:t.localRotation,scale:t.localScale));
        Assert.That(districts.Count,Is.EqualTo(10));Assert.That(districts.Keys.All(t=>t.GetComponentsInChildren<Collider>(true).Length==0),Is.True);
        var colliders=s.Arena.GetComponentsInChildren<Collider>(true);
        var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;float baseSun=s.atmosphere.sun.intensity;
        foreach(var id in new[]{"citadel_alignment","citadel_parade"}){
            // Compare to the combat state at this event's entry: prior deliberate
            // tower damage is not an event-induced geometry change.
            var physical=colliders.ToDictionary(c=>c,c=>c.transform.position);
            s.graphics.Apply(GraphicsTier.High,false);
            var def=LiveEventCatalog.Find(id);Assert.That(s.TryReviewLiveEvent(id),Is.True);
            s.SampleLiveEventForReview(s.Clock+def.Warning*.8f);Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Warning));
            Assert.That(s.MatchGravity,Is.EqualTo(1));
            s.SampleLiveEventForReview(s.Clock+def.Warning+def.Duration*.56f);
            Assert.That(s.MatchGravity,Is.EqualTo(def.Gravity).Within(.001f));
            var root=s.Arena.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Live event presentation • "+id);
            Assert.That(root.GetComponentsInChildren<Collider>(true),Is.Empty);Assert.That(root.GetComponent<AudioSource>().clip.samples,Is.GreaterThan(1000));
            if(id=="citadel_alignment"){
                Assert.That(s.LiveEvents.VisibleObjects,Is.EqualTo(7));
                Assert.That(crown.EventAlignment,Is.GreaterThan(.99f));Assert.That(orbit.EventMultiplier,Is.GreaterThan(1));
                Assert.That(Shader.GetGlobalVector("_ArcaneEventSky").y,Is.GreaterThan(.99f));
                var source=Shader.GetGlobalVector("_ArcaneEventSourceDir");
                Assert.That(Vector3.Dot(new Vector3(source.x,source.y,source.z),-s.atmosphere.sun.transform.forward),Is.GreaterThan(.999f));
                hero.ApplyHp(hero.spec.hp*.60f,s.Clock,Color.clear);Assert.That(hero.instrument.gameObject.activeSelf,Is.False);
                s.SampleLiveEventForReview(s.Clock+def.Warning+8);
                Assert.That(hero.instrument.gameObject.activeSelf,Is.False,"astral visual cannot resurrect a damaged instrument");
            }else{
                Assert.That(s.LiveEvents.VisibleObjects,Is.EqualTo(10));
                Assert.That(districts.Max(d=>Vector3.Distance(d.Key.localPosition,d.Value.position)),Is.GreaterThan(20));
                Assert.That(physical.All(x=>x.Key.transform.position==x.Value),Is.True);
            }
            s.graphics.Apply(GraphicsTier.Potato,false);
            Assert.That(s.LiveEvents.VisibleObjects,Is.EqualTo(id=="citadel_alignment"?4:5));
            Assert.That(s.MatchGravity,Is.EqualTo(def.Gravity).Within(.001f));s.graphics.Apply(GraphicsTier.High,false);
            s.SampleLiveEventForReview(s.Clock+def.Warning+def.Duration+def.Recovery*.5f);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Recovery));
            s.SampleLiveEventForReview(s.Clock+def.Total+.05f);yield return null;
            Assert.That(s.LiveEvent.IsActive,Is.False);Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);
            Assert.That(s.MatchGravity,Is.EqualTo(1));Assert.That(Shader.GetGlobalVector("_ArcaneEventSky"),Is.EqualTo(Vector4.zero));
            Assert.That(Shader.GetGlobalVector("_ArcaneEventSourceDir"),Is.EqualTo(Vector4.zero));Assert.That(crown.EventAlignment,Is.Zero);Assert.That(orbit.EventMultiplier,Is.EqualTo(1));
            Assert.That(districts.All(d=>d.Key.localPosition==d.Value.position&&d.Key.localRotation==d.Value.rotation&&d.Key.localScale==d.Value.scale),Is.True);
            Assert.That(RenderSettings.skybox,Is.SameAs(baseSky));Assert.That(RenderSettings.fogColor,Is.EqualTo(baseFog));
            Assert.That(s.atmosphere.sun.intensity,Is.EqualTo(baseSun).Within(.001f));Assert.That(hero.DamageStage,Is.EqualTo(1));
            Assert.That(hero.instrument.gameObject.activeSelf,Is.False);
        }
        s.BackToLobby();s.enabled=true;yield return null;
    }
    [UnityTest] public IEnumerator FestivalKeepsGripCrystalCastAndRestoresOnRitualAndRespawn(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        var fp=s.cameraRig.Relic;var existing=fp.GetComponentsInChildren<Renderer>(true).ToDictionary(r=>r,r=>r.forceRenderingOff);
        var jewel=fp.CrystalPivot;var palm=fp.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="StaffGripPalm");
        Assert.That(fp.HasGrip,Is.True);Assert.That(s.cameraRig.TryInspectArtifact(),Is.False);
        Assert.That(BrawlArcano.VFX.FestivalRelicMesh.Names.Length,Is.EqualTo(8));
        for(int i=0;i<8;i++){var model=BrawlArcano.VFX.FestivalRelicMesh.Build(i);
            Assert.That(BrawlArcano.VFX.FestivalRelicMesh.Triangles(model),Is.InRange(100,14000),BrawlArcano.VFX.FestivalRelicMesh.Names[i]);
            Object.Destroy(model);}
        Assert.That(BrawlArcano.VFX.FestivalRelicMesh.GroupBase(0),Is.Not.EqualTo(BrawlArcano.VFX.FestivalRelicMesh.GroupBase(4)));
        var def=LiveEventCatalog.Find("citadel_festival");
        Assert.That(s.TryReviewLiveEvent(def.Id),Is.True);s.SampleLiveEventForReview(s.Clock+def.Warning*.8f);
        Assert.That(fp.FestivalArtifact,Is.Empty,"warning precedes actual transformation");
        s.SampleLiveEventForReview(s.Clock+def.Warning+2);
        Assert.That(s.LiveEvents.VisibleObjects,Is.EqualTo(5));Assert.That(s.Actors.Select(a=>a.staffRelic.FestivalArtifact).Distinct().Count(),Is.EqualTo(4));
        Assert.That(fp.FestivalArtifact,Is.EqualTo(s.Local.staffRelic.FestivalArtifact));Assert.That(fp.CrystalPivot,Is.SameAs(jewel));Assert.That(palm.gameObject.activeInHierarchy,Is.True);
        Assert.That(existing.Keys.Where(r=>r.name=="KeeperSceptre").All(r=>r.forceRenderingOff),Is.True);
        Assert.That(existing.Keys.Where(r=>r.name=="StaffCore"||r.name=="StaffGripPalm"||r.name.StartsWith("StaffFinger")).All(r=>r.forceRenderingOff==existing[r]),Is.True);
        var prop=fp.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name.StartsWith("Feira •"));
        Assert.That(prop.GetComponentsInChildren<Collider>(true),Is.Empty);
        Assert.That(BrawlArcano.VFX.FestivalRelicMesh.Triangles(prop.sharedMesh),Is.LessThan(14000));
        Assert.That(prop.sharedMesh.bounds.size.magnitude,Is.InRange(.7f,1.25f));
        string variant=fp.FestivalArtifact;s.Local.Respawn(s.Arena.Spawn(0));s.cameraRig.ResetLook();
        Assert.That(fp.FestivalArtifact,Is.EqualTo(variant));Assert.That(s.Local.staffRelic.FestivalArtifact,Is.EqualTo(variant));
        var pos=s.cameraRig.StaffMount.localPosition;
        Assert.That(s.cameraRig.TryInspectArtifact(),Is.True);
        for(int i=0;i<20;i++)s.cameraRig.Present(.035f);
        Assert.That(Vector3.Distance(pos,s.cameraRig.StaffMount.localPosition),Is.GreaterThan(.045f));
        var spell=s.catalog.Spell(s.Local.Loadout[0]);float mana=s.Local.State.Mana;
        Assert.That(s.Magic.TryCast(s.Local,spell,s.Local.transform.position+s.cameraRig.FlatForward*9,s.Clock),Is.True);
        Assert.That(s.Local.State.Mana,Is.EqualTo(mana-spell.spec.cost).Within(.01f));
        Assert.That(s.cameraRig.Focus.LastSpell,Is.EqualTo(spell.spec.id));Assert.That(s.cameraRig.Inspecting,Is.False);
        Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.False);Assert.That(fp.FestivalArtifact,Is.EqualTo(variant));
        for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
        Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.True);yield return null;
        Assert.That(fp.FestivalArtifact,Is.Empty);Assert.That(s.Actors.All(a=>a.staffRelic.FestivalArtifact==""),Is.True);
        Assert.That(existing.All(x=>x.Key&&x.Key.forceRenderingOff==x.Value),Is.True);
        Assert.That(fp.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Feira •")),Is.False);
        Assert.That(s.cameraRig.TryInspectArtifact(),Is.False);
        Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);Assert.That(s.LiveEvent.IsActive,Is.False);
        s.BackToLobby();s.enabled=true;yield return null;
    }
    [UnityTest] public IEnumerator SkyEventsUseRealPhasesAndRestoreOnlyPresentation(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        Assert.That(s.SelectArena("sky"),Is.True);s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        var sky=RenderSettings.skybox;var fog=RenderSettings.fogColor;var density=RenderSettings.fogDensity;
        float sun=s.atmosphere.sun.intensity;var baseCloud=Shader.GetGlobalVector("_ArcaneCloudParams");
        int colliders=s.Arena.GetComponentsInChildren<Collider>(true).Length;
        var tile=s.Arena.terrain.First(t=>!t.reinforced);tile.Damage(TerrainTile.MaxHp*.3f,s.Clock);
        int damageStage=tile.DamageStage;var collision=tile.collision.sharedMesh;
        foreach(var spec in LiveEventCatalog.ForArena("sky")){
            s.graphics.Apply(GraphicsTier.High,false);
            Assert.That(s.TryReviewLiveEvent(spec.Id),Is.True);
            float start=s.Clock;
            Assert.That(s.SampleLiveEventForReview(start+spec.Warning*.8f),Is.True);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Warning));
            Assert.That(s.MatchGravity,Is.EqualTo(1));
            s.hud.Refresh(false);
            Assert.That(GameObject.Find("Live world event"),Is.Not.Null);
            s.SampleLiveEventForReview(start+spec.Warning+1.5f);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Active));
            Assert.That(s.atmosphere.ActiveLiveEvent,Is.EqualTo(spec.Id));
            Assert.That(s.MatchGravity,Is.EqualTo(spec.Gravity).Within(.001f));
            Assert.That(Quaternion.Angle(s.atmosphere.sun.transform.rotation,Quaternion.Euler(s.atmosphere.Look.KeyAngles)),Is.LessThan(.1f));
            var root=s.Arena.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Live event presentation • "+spec.Id);
            Assert.That(root.GetComponentsInChildren<Collider>(true),Is.Empty);
            Assert.That(root.GetComponent<AudioSource>().clip.samples,Is.GreaterThan(1000));
            if(spec.Id=="sky_tide"){
                Assert.That(Shader.GetGlobalVector("_ArcaneLiveCloud").x,Is.GreaterThan(20));
                Assert.That(s.LiveEvents.VisibleObjects,Is.Zero);
            }else if(spec.Id=="sky_leviathans"){
                Assert.That(s.LiveEvents.VisibleObjects,Is.EqualTo(3));
                Assert.That(root.GetComponentsInChildren<MeshFilter>().Select(m=>m.sharedMesh).Distinct().Count(),Is.EqualTo(1));
                Assert.That(s.LiveEvents.MeshTriangles,Is.LessThan(10000));
                var material=root.GetComponentInChildren<MeshRenderer>().sharedMaterial;
                Assert.That(material.FindPass("DepthOnly"),Is.GreaterThanOrEqualTo(0));
                Assert.That(material.FindPass("DepthNormals"),Is.GreaterThanOrEqualTo(0));
            }else{
                Assert.That(Shader.GetGlobalVector("_ArcaneSkyGust").z,Is.GreaterThan(.5f));
                Assert.That(s.LiveEvents.VisibleObjects,Is.EqualTo(12));
                s.graphics.Apply(GraphicsTier.Potato,false);
                Assert.That(s.LiveEvents.VisibleObjects,Is.EqualTo(6));
                Assert.That(s.MatchGravity,Is.EqualTo(.78f).Within(.001f));
                s.graphics.Apply(GraphicsTier.High,false);
                var startPos=s.Local.transform.position+Vector3.up*6;
                s.Local.Respawn(startPos);s.Local.Step(Vector3.zero,false,false,1f/30,s.Clock,s.MatchGravity,s.MatchFriction,s.Arena);
                Assert.That(s.Local.Velocity.y,Is.EqualTo(-25*.78f/30).Within(.08f));
            }
            s.SampleLiveEventForReview(start+spec.Warning+spec.Duration+spec.Recovery*.5f);
            Assert.That(s.LiveEvent.Phase,Is.EqualTo(LiveEventPhase.Recovery));
            Assert.That(s.LiveEvent.Intensity,Is.EqualTo(.5f).Within(.01f));
            s.SampleLiveEventForReview(start+spec.Total+.05f);yield return null;
            Assert.That(s.LiveEvent.IsActive,Is.False);
            Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);
            Assert.That(s.MatchGravity,Is.EqualTo(1));Assert.That(s.LiveEvents.VisibleObjects,Is.Zero);
            Assert.That(Shader.GetGlobalVector("_ArcaneLiveCloud"),Is.EqualTo(Vector4.zero));
            Assert.That(Shader.GetGlobalVector("_ArcaneSkyGust"),Is.EqualTo(Vector4.zero));
            Assert.That(Shader.GetGlobalVector("_ArcaneCloudParams"),Is.EqualTo(baseCloud));
            Assert.That(RenderSettings.skybox,Is.SameAs(sky));Assert.That(RenderSettings.fogColor,Is.EqualTo(fog));
            Assert.That(RenderSettings.fogDensity,Is.EqualTo(density));Assert.That(s.atmosphere.sun.intensity,Is.EqualTo(sun).Within(.001f));
            Assert.That(s.Arena.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(colliders));
            Assert.That(tile.DamageStage,Is.EqualTo(damageStage));Assert.That(tile.collision.sharedMesh,Is.SameAs(collision));
            Assert.That(s.Arena.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Live event presentation")),Is.False);
        }
        s.BackToLobby();s.enabled=true;yield return null;
    }
    [UnityTest] public IEnumerator LiveEventPreemptionIsAtomicAndStaleLeaseCannotEraseRitual(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("sky");s.Begin(GameData.Elements,"astral_shift");
        yield return new WaitForFixedUpdate();s.enabled=false;
        Assert.That(s.TryReviewLiveEvent("sky_windturn"),Is.True);
        s.SampleLiveEventForReview(s.Clock+6);
        Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.False);
        Assert.That(s.LiveEvent.Spec.Id,Is.EqualTo("sky_windturn"),"rejected ritual must not interrupt event");
        for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
        Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.True);
        Assert.That(s.LiveEvent.IsActive,Is.False);Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);
        Assert.That(s.TryReviewLiveEvent("sky_tide"),Is.False,"ritual warning has priority");
        s.Ritual.Tick(s.Clock+s.catalog.combat.ultWarning+.1f);
        Assert.That(s.atmosphere.ActiveWeather,Is.EqualTo("astral_shift"));
        var ritualSky=RenderSettings.skybox;
        s.SampleLiveEventForReview(s.Clock+9);
        Assert.That(RenderSettings.skybox,Is.SameAs(ritualSky));
        s.Ritual.Clear();
        Assert.That(s.atmosphere.TryBeginLiveEvent("test-lease",out int lease),Is.True);
        s.atmosphere.BeginWeather("frost_age",Color.cyan,s.Arena);
        ritualSky=RenderSettings.skybox;s.atmosphere.ReleaseLiveEvent(lease);
        Assert.That(RenderSettings.skybox,Is.SameAs(ritualSky));Assert.That(s.atmosphere.ActiveWeather,Is.EqualTo("frost_age"));
        s.atmosphere.Restore();
        Assert.That(s.TryReviewLiveEvent("sky_tide"),Is.True);s.SampleLiveEventForReview(s.Clock+5);
        s.BackToLobby();Assert.That(s.atmosphere.ActiveLiveEvent,Is.Empty);
        Assert.That(s.SelectArena("forest"),Is.True);
        Assert.That(Shader.GetGlobalVector("_ArcaneLiveCloud"),Is.EqualTo(Vector4.zero));
        Assert.That(Shader.GetGlobalVector("_ArcaneSkyGust"),Is.EqualTo(Vector4.zero));
        s.Begin(GameData.Elements,"meteorfall");Assert.That(s.TryReviewLiveEvent("sky_tide"),Is.False);
        s.BackToLobby();s.enabled=true;yield return null;
    }
    [UnityTest] public IEnumerator TerrainShadowBatchFollowsTheExactDamageStageAndRestoration(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();var arena=session.Arena;
        var tile=arena.terrain.First(t=>t.shadowBatch&&!t.reinforced);
        var batch=tile.shadowBatch;var collision=tile.collision.sharedMesh;
        Assert.That(batch.Active,Is.True);
        Assert.That(batch.source.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
        tile.Damage(TerrainTile.MaxHp*.30f,1);
        Assert.That(tile.DamageStage,Is.EqualTo(1));Assert.That(batch.Active,Is.False);
        Assert.That(batch.source.shadowCastingMode,Is.EqualTo(ShadowCastingMode.On));
        tile.Damage(TerrainTile.MaxHp,2);
        Assert.That(tile.Alive,Is.False);Assert.That(batch.Active,Is.False);Assert.That(tile.collision.enabled,Is.False);
        tile.Restore();
        Assert.That(batch.Active,Is.True);Assert.That(tile.collision.sharedMesh,Is.SameAs(collision));Assert.That(tile.collision.enabled,Is.True);
        tile.UseShadowBatch=false;tile.Restore();
        Assert.That(batch.Active,Is.False);Assert.That(batch.source.shadowCastingMode,Is.EqualTo(ShadowCastingMode.On));
        tile.UseShadowBatch=true;tile.Restore();
        Assert.That(batch.Active,Is.True);
    }
    [UnityTest] public IEnumerator SpatialFloorAndAreaQueriesMatchOrderedLinearAuthority(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();session.ReviewControlled=true;
        var candidates=new System.Collections.Generic.List<TerrainTile>();
        long indexedChecks=0,linearChecks=0;
        foreach(var entry in session.catalog.arenas){
            Assert.That(session.SelectArena(entry.spec.id),Is.True);
            yield return null;
            var arena=session.Arena;
            Assert.That(arena.SpatialCells,Is.GreaterThan(0),entry.spec.id);
            var points=new System.Collections.Generic.List<Vector2>();
            float r=entry.spec.radius+18;
            for(float x=-r;x<=r;x+=3.2f)for(float z=-r;z<=r;z+=3.2f)points.Add(new Vector2(x,z));
            foreach(var tile in arena.terrain)points.Add(tile.WorldCenter);
            foreach(float moment in new[]{0f,4.5f,11.2f}){
                arena.Sample(moment);Physics.SyncTransforms();
                foreach(var point in points){
                    arena.UseSpatialQueries=true;long before=arena.FloorCandidateChecks;
                    bool fast=arena.TryFloor(point.x,point.y,moment,out var a);indexedChecks+=arena.FloorCandidateChecks-before;
                    arena.UseSpatialQueries=false;before=arena.FloorCandidateChecks;
                    bool slow=arena.TryFloor(point.x,point.y,moment,out var b);linearChecks+=arena.FloorCandidateChecks-before;
                    if(fast!=slow||fast&&Mathf.Abs(a-b)>.0001f)Assert.Fail($"{entry.spec.id} {moment} {point}: {fast}/{a} vs {slow}/{b}");
                }
                for(int i=0;i<points.Count;i+=67)foreach(float radius in new[]{1f,4.5f,15f}){
                    var p=points[i];arena.UseSpatialQueries=true;
                    arena.CollectTerrain(p.x,p.y,radius,candidates);
                    var got=candidates.Where(t=>t.Distance(p.x,p.y)<=radius).ToArray();
                    var expected=arena.terrain.Where(t=>t.Distance(p.x,p.y)<=radius).ToArray();
                    Assert.That(got,Is.EqualTo(expected),entry.spec.id+" range query preserves all candidates and order");
                }
            }
            var destroyed=arena.terrain.First(t=>!t.reinforced);var center=destroyed.WorldCenter;
            destroyed.Damage(TerrainTile.MaxHp,12);Physics.SyncTransforms();
            arena.UseSpatialQueries=true;bool indexed=arena.TryFloor(center.x,center.y,12,out var iy);
            arena.UseSpatialQueries=false;bool reference=arena.TryFloor(center.x,center.y,12,out var ry);
            Assert.That(indexed,Is.EqualTo(reference));Assert.That(iy,Is.EqualTo(ry).Within(.0001));
            destroyed.Restore();arena.UseSpatialQueries=true;
        }
        Assert.That(indexedChecks,Is.LessThan(linearChecks/3));
        Debug.Log($"BRAWL SPATIAL PARITY {indexedChecks} indexed vs {linearChecks} linear candidate checks");
    }
    [UnityTest] public IEnumerator AlpineAndSanctuaryContextIsSceneryNotNewAuthority(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();
        s.graphics.Apply(GraphicsTier.High,false);
        Assert.That(s.SelectArena("glacier"),Is.True);yield return null;
        var mountainRoots=s.Arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · glacier_massif_")).ToArray();
        Assert.That(mountainRoots.Length,Is.EqualTo(10));
        var near=mountainRoots.Where(t=>!t.name.StartsWith("Biome · glacier_massif_low_")).ToArray();
        var far=mountainRoots.Where(t=>t.name.StartsWith("Biome · glacier_massif_low_")).ToArray();
        Assert.That(near.Length,Is.EqualTo(5));Assert.That(far.Length,Is.EqualTo(5));
        Assert.That(mountainRoots.All(t=>t.GetComponentsInChildren<Collider>(true).Length==0),Is.True);
        Assert.That(near.All(t=>new Vector2(t.position.x,t.position.z).magnitude>60),Is.True);
        Assert.That(far.All(t=>new Vector2(t.position.x,t.position.z).magnitude>100),Is.True);
        var heights=near.Select(t=>t.GetComponentInChildren<MeshRenderer>(true).bounds.max.y).ToArray();
        Assert.That(heights.Max()-heights.Min(),Is.GreaterThan(10));
        var alpine=near[0].GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
        Assert.That(alpine.HasProperty("_RockNormal")&&alpine.HasProperty("_RockSurface"),Is.True);
        Assert.That(alpine.GetTexture("_RockNormal"),Is.Not.Null);Assert.That(alpine.GetTexture("_RockSurface"),Is.Not.Null);
        Assert.That(s.SelectArena("traps"),Is.True);yield return null;
        var districts=s.Arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Distant Sanctuary district • no gameplay collision").ToArray();
        Assert.That(districts.Length,Is.EqualTo(4));
        Assert.That(districts.All(t=>t.GetComponentsInChildren<Collider>(true).Length==0),Is.True);
        Assert.That(districts.All(t=>t.GetComponentsInChildren<Light>(true).Length==0),Is.True);
        Assert.That(districts.SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).All(r=>r.shadowCastingMode==ShadowCastingMode.Off),Is.True);
        var roots=districts.SelectMany(t=>t.GetComponentsInChildren<Transform>(true)).ToArray();
        Assert.That(roots.Count(t=>t.name.StartsWith("Biome · sanctuary_cloister_")),Is.EqualTo(12));
        Assert.That(roots.Count(t=>t.name.StartsWith("Biome · sanctuary_gothic_vault")),Is.EqualTo(2));
        Assert.That(roots.Count(t=>t.name.StartsWith("Biome · hero_sanctuary_pier")),Is.EqualTo(4));
        Assert.That(districts.All(t=>new Vector2(t.position.x,t.position.z).magnitude>50),Is.True);
    }
    [UnityTest] public IEnumerator RealSceneryLodRestoresFullMeshWithoutAuthorityChanges(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        session.graphics.Apply(GraphicsTier.High,false);
        Assert.That(session.SelectArena("glacier"),Is.True);
        var budget=session.VisualBudget;
        Assert.That(budget.Baked,Is.True);Assert.That(budget.LodCandidates,Is.EqualTo(5));
        var roots=session.Arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · glacier_massif_")&&!t.name.StartsWith("Biome · glacier_massif_low_")).ToArray();
        var filters=roots.Select(t=>t.GetComponentInChildren<MeshFilter>(true)).ToArray();
        var originals=filters.Select(f=>f.sharedMesh).ToArray();
        session.graphics.Apply(GraphicsTier.Potato,false);
        Assert.That(budget.ActiveLods,Is.GreaterThan(0));
        Assert.That(filters.Where((f,i)=>f.sharedMesh!=originals[i]).All(f=>f.sharedMesh.vertexCount<5000),Is.True);
        session.graphics.Apply(GraphicsTier.High,false);
        Assert.That(budget.ActiveLods,Is.EqualTo(0));
        for(int i=0;i<filters.Length;i++)Assert.That(filters[i].sharedMesh,Is.SameAs(originals[i]));
        Assert.That(session.Arena.terrain.Length,Is.EqualTo(76));
        yield return null;
    }
    [UnityTest] public IEnumerator GraphicsSelectionPersistsWithoutChangingTheMatch(){
        bool saved=PlayerPrefs.HasKey(GraphicsQuality.PreferenceKey);
        int old=PlayerPrefs.GetInt(GraphicsQuality.PreferenceKey,2);
        try{
            yield return SceneManager.LoadSceneAsync("Training");yield return null;
            var session=Object.FindAnyObjectByType<TrainingSession>();
            session.graphics.Apply(GraphicsTier.Potato,true);
            Assert.That(PlayerPrefs.GetInt(GraphicsQuality.PreferenceKey),Is.EqualTo(0));
            Assert.That(QualitySettings.renderPipeline,Is.SameAs(session.graphics.potato));
            Assert.That(QualitySettings.globalTextureMipmapLimit,Is.EqualTo(2));
            session.ReviewControlled=true;
            Assert.That(session.hud.SetGrimoireManualSamplingForReview(true),Is.True);
            Assert.That(session.hud.RequestGrimoireSpread(BrawlArcano.UI.GrimoireSpread.Settings),Is.True);
            Assert.That(session.hud.SampleGrimoireTurnForReview(1),Is.True);
            var medium=session.hud.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(x=>x.gameObject.activeInHierarchy&&x.name=="Grimoire control · quality-medium");
            medium.onClick.Invoke();
            Assert.That(session.graphics.Current,Is.EqualTo(GraphicsTier.Medium));
            Assert.That(PlayerPrefs.GetInt(GraphicsQuality.PreferenceKey),Is.EqualTo(1));
            Assert.That(session.SelectArena("traps"),Is.True);
            session.ReviewControlled=true;session.Begin(session.catalog.presets[0].spells,session.catalog.presets[0].ultimate);
            yield return new WaitForFixedUpdate();
            var arena=session.Arena;var sector=arena.terrain[0];var structure=arena.structures[0];var hp=structure.Hp;
            var mesh=sector.collision.sharedMesh;var position=session.Local.transform.position;
            session.hud.ShowPause(true);
            var potato=session.hud.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(x=>x.gameObject.activeInHierarchy&&x.name=="Grimoire control · pause-quality-potato");
            potato.onClick.Invoke();
            Assert.That(session.graphics.Current,Is.EqualTo(GraphicsTier.Potato));
            Assert.That(PlayerPrefs.GetInt(GraphicsQuality.PreferenceKey),Is.EqualTo(0));
            Assert.That(session.hud.Paused,Is.True);
            Assert.That(session.Arena,Is.SameAs(arena));Assert.That(sector.collision.sharedMesh,Is.SameAs(mesh));
            Assert.That(structure.Hp,Is.EqualTo(hp));Assert.That(session.Local.transform.position,Is.EqualTo(position));
            Assert.That(arena.terrain.Length,Is.EqualTo(87));Assert.That(arena.structures.Length,Is.EqualTo(27));
            session.graphics.Apply(GraphicsTier.High,false);
            Assert.That(session.VisualBudget.CulledDetails,Is.EqualTo(0));
            Assert.That(QualitySettings.renderPipeline,Is.SameAs(session.graphics.high));
            Assert.That(QualitySettings.globalTextureMipmapLimit,Is.EqualTo(0));
            Assert.That(PlayerPrefs.GetInt(GraphicsQuality.PreferenceKey),Is.EqualTo(0));
            session.hud.ShowPause(false);
            session.BackToLobby();yield return null;
        }finally{
            if(saved)PlayerPrefs.SetInt(GraphicsQuality.PreferenceKey,old);else PlayerPrefs.DeleteKey(GraphicsQuality.PreferenceKey);
            PlayerPrefs.Save();
        }
    }
    [UnityTest] public IEnumerator NativeArenaAndSpellLoop(){
        yield return SceneManager.LoadSceneAsync("Training");
        yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        Assert.That(session,Is.Not.Null);
        session.Begin(session.catalog.presets[0].spells,session.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        Assert.That(session.Local,Is.Not.Null);
        Assert.That(session.Actors.Count,Is.EqualTo(4));
        Assert.That(session.Arena.structures.Length,Is.EqualTo(53));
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
    [UnityTest] public IEnumerator SixArenasCanBeSelectedAndStarted(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        foreach(var level in s.catalog.arenas){
            Assert.That(s.SelectArena(level.spec.id),Is.True);
            Assert.That(s.ArenaId,Is.EqualTo(level.spec.id));yield return null;
            Assert.That(Object.FindObjectsByType<ArenaRuntime>(FindObjectsSortMode.None).Length,Is.EqualTo(1));
            foreach(var p in level.spec.spawns)Assert.That(s.Arena.TryFloor(p.x,p.z,0,out _),Is.True,level.spec.id+" spawn on physical floor");
            s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
            Assert.That(s.Actors.Count,Is.EqualTo(4));Assert.That(s.Local.State.Alive,Is.True);
            Assert.That(s.SelectArena("island"),Is.False,"Maps cannot change during a match");
            s.BackToLobby();yield return null;
        }
    }
    [UnityTest] public IEnumerator WoodlandTerrainAndLinkedRuins(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("forest");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var hero=s.Arena.structures.First(x=>x.spec.id=="forest_ancient_tree");
        Assert.That(hero.HasStages,Is.True);Assert.That(hero.top.gameObject.activeSelf,Is.True);
        s.Magic.DamageStructure(hero,hero.Hp*.30f,s.catalog.Spell("fire"),s.Local,s.Clock);
        Assert.That(hero.DamageStage,Is.EqualTo(1));Assert.That(hero.top.gameObject.activeSelf,Is.False);
        hero.ApplyHp(hero.spec.hp,s.Clock,Color.clear);
        var arch=s.Arena.GetComponentsInChildren<LinkedArch>().Single(x=>x.first.spec.id=="forest_gate_l");Assert.That(arch.crown.activeSelf,Is.True);
        s.Magic.DamageStructure(arch.first,arch.first.Hp*.40f,s.catalog.Spell("fire"),s.Local,s.Clock);
        yield return null;yield return null;
        Assert.That(arch.crown.activeSelf,Is.False);
        arch.first.ApplyHp(arch.first.spec.hp,s.Clock,Color.clear);yield return null;yield return null;
        Assert.That(arch.crown.activeSelf,Is.True);
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.Contains(t.WorldCenter.x,t.WorldCenter.y)&&s.Arena.structures.All(st=>t.Distance(st.spec.x,st.spec.z)>.15f));
        var p=tile.WorldCenter;Assert.That(s.Arena.TryFloor(p.x,p.y,s.Clock,out _),Is.True);
        tile.Damage(200,s.Clock);Physics.SyncTransforms();
        Assert.That(s.Arena.TryFloor(p.x,p.y,s.Clock,out _),Is.False);Assert.That(tile.surface.gameObject.activeSelf,Is.False);
        tile.Restore();s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator SkyBridgeCarriesTerrainAndPhysicalDamage(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("sky");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var mover=s.Arena.platforms[0];var tile=mover.GetComponentsInChildren<TerrainTile>().First(t=>!t.reinforced&&t.Contains(t.WorldCenter.x,t.WorldCenter.y));
        var before=tile.WorldCenter;var deco=tile.surface.transform.GetChild(0);
        var pos=deco.position;
        mover.Sample(3);Physics.SyncTransforms();
        var after=tile.WorldCenter;Assert.That(Vector2.Distance(after,before),Is.GreaterThan(.5f));
        Assert.That(Vector3.Distance(deco.position,pos),Is.GreaterThan(.5f));
        Assert.That(s.Arena.TryFloor(after.x,after.y,s.Clock,out _),Is.True);
        tile.Damage(200,s.Clock);Physics.SyncTransforms();
        Assert.That(tile.collision.enabled,Is.False);Assert.That(deco.gameObject.activeInHierarchy,Is.False);
        tile.Restore();Assert.That(tile.collision.enabled,Is.True);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator GlacierHasRealPassagesAndDestructibleIce(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("glacier");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        foreach(var f in s.Arena.Spec.floors)Assert.That(s.Arena.TryFloor(f.x,f.z,s.Clock,out _),Is.True,"All ten original floes and rotated passages have physical centers");
        var fgap=new Vector2(0,0);bool gapFound=false;
        for(int x=-25;x<=25&&!gapFound;x+=2)for(int z=-25;z<=25;z+=2)if(x*x+z*z<24*24&&!ArenaMath.TryFloor(s.Arena.Spec,x,z,0,out _)){
            fgap=new Vector2(x,z);gapFound=true;break;}
        Assert.That(gapFound,Is.True);Assert.That(s.Arena.TryFloor(fgap.x,fgap.y,s.Clock,out _),Is.False);
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.Contains(t.WorldCenter.x,t.WorldCenter.y)&&s.Arena.terrain.All(o=>o==t||!o.Contains(t.WorldCenter.x,t.WorldCenter.y)));
        var p=tile.WorldCenter;Assert.That(s.Arena.TryFloor(p.x,p.y,s.Clock,out _),Is.True);tile.Damage(200,s.Clock);Physics.SyncTransforms();
        Assert.That(s.Arena.TryFloor(p.x,p.y,s.Clock,out _),Is.False);tile.Restore();
        var gate=s.Arena.structures.Single(st=>st.spec.id=="glacier_sanctuary");
        s.Magic.DamageStructure(gate,gate.Hp*.4f,s.catalog.Spell("fire"),s.Local,s.Clock);Assert.That(gate.top.gameObject.activeSelf,Is.False);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator VolcanicLavaBurnsAndJumpingAvoidsIt(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("volcano");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var h=s.Arena.Spec.hazards[0];Assert.That(s.Arena.TryFloor(h.x,h.z,s.Clock,out var y),Is.True);
        s.Local.Respawn(new Vector3(h.x,y+.08f,h.z));var st=s.Local.State;float hp=st.Hp;
        s.MapMechanics.Tick(30);Assert.That(st.Burn,Is.EqualTo(h.burn).Within(.01f));Assert.That(st.BurnBy,Is.Empty);
        st.Tick(30.5f,.5f);Assert.That(st.Hp,Is.EqualTo(hp-h.dps*.5f).Within(.03f));
        st.Soak();s.Local.Respawn(new Vector3(h.x,y+1.25f,h.z));s.MapMechanics.Tick(31);Assert.That(st.Burn,Is.Zero);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator ObeliskWarningAndNeutralIceNova(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("traps");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var ob=s.Arena.structures.Single(st=>st.spec.id=="s4");var view=ob.GetComponent<TrapObeliskView>();
        var edge=view.seal.GetPosition(0)-ob.transform.position;edge.y=0;
        Assert.That(edge.magnitude,Is.EqualTo(s.catalog.Spell("ice_nova").spec.aoe).Within(.03f),"Telegraph radius matches actual neutral nova area");
        var p=ob.transform.position+Vector3.right*2.7f;Assert.That(s.Arena.TryFloor(p.x,p.z,s.Clock,out var y),Is.True);
        s.Local.Respawn(new Vector3(p.x,y+.08f,p.z));Physics.SyncTransforms();float hp=s.Local.State.Hp;
        s.MapMechanics.Tick(100);Assert.That(view.Armed,Is.True);Assert.That(view.chargeArc.enabled&&view.chargeParticles.isPlaying,Is.True);Assert.That(view.targetReticle.enabled,Is.False);Assert.That(s.MapMechanics.ArmedCount,Is.GreaterThan(0));
        s.MapMechanics.Tick(100.5f);Assert.That(view.Armed,Is.True);Assert.That(view.chargeArc.positionCount,Is.GreaterThan(12));Assert.That(view.glyphLight.intensity,Is.GreaterThan(1f));Assert.That(s.MapMechanics.Fired,Is.Zero);
        s.MapMechanics.Tick(101);Assert.That(view.Armed,Is.False);Assert.That(view.chargeArc.enabled||view.chargeParticles.isPlaying,Is.False);Assert.That(s.MapMechanics.Fired,Is.GreaterThan(0));
        Assert.That(s.Local.State.Hp,Is.LessThan(hp));Assert.That(s.Local.State.LastAttacker,Is.Empty);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator ObservatoryCrownAndInlayFollowDestruction(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var session=Object.FindAnyObjectByType<TrainingSession>();
        session.ReviewControlled=true;session.Begin(GameData.Elements,session.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        var hero=session.Arena.structures.First(s=>s.spec.kind=="tower");
        Assert.That(hero.instrument.gameObject.activeInHierarchy,Is.True);
        Assert.That(hero.instrument.GetComponent<CrownAmbience>(),Is.Not.Null);
        yield return null;
        var gem=hero.instrument.GetComponentsInChildren<Renderer>().First(r=>r.sharedMaterials.Any(m=>m&&m.name=="AstralCrystal"));
        var index=System.Array.FindIndex(gem.sharedMaterials,m=>m&&m.name=="AstralCrystal");
        var pulse=new MaterialPropertyBlock();gem.GetPropertyBlock(pulse,index);
        Assert.That(pulse.GetColor("_EmissionColor").b,Is.GreaterThan(.02f),"New gemstone keeps the live crown pulse");
        Assert.That(pulse.GetFloat("_ArcaneRadiance"),Is.GreaterThan(.4f),"Radiance is scoped to the live crown");
        var crownLights=hero.instrument.GetComponentsInChildren<Light>(true);
        Assert.That(crownLights.Length,Is.EqualTo(2));Assert.That(crownLights.All(l=>l.gameObject.activeInHierarchy),Is.True);
        session.Magic.DamageStructure(hero,hero.Hp*.65f,session.catalog.Spell("fire"),session.Local,session.Clock);
        Assert.That(hero.instrument.gameObject.activeSelf,Is.False);
        Assert.That(crownLights.All(l=>!l.gameObject.activeInHierarchy),Is.True);
        hero.ApplyHp(hero.spec.hp,session.Clock,Color.clear);
        Assert.That(hero.instrument.gameObject.activeSelf,Is.True);
        Assert.That(crownLights.All(l=>l.gameObject.activeInHierarchy),Is.True);
        var gallery=session.Arena.GetComponentsInChildren<Transform>(true).First(t=>t.name.StartsWith("Perimeter gallery")&&!t.GetComponentInParent<TerrainTile>(true).reinforced);
        var edge=gallery.GetComponentInParent<TerrainTile>(true);
        edge.Damage(TerrainTile.MaxHp,session.Clock);Assert.That(gallery.gameObject.activeInHierarchy,Is.False);
        edge.Restore();Assert.That(gallery.gameObject.activeInHierarchy,Is.True);
        var tile=session.Arena.terrain.First(t=>!t.reinforced&&t.stages[0].GetIndexCount(5)>0);
        var before=tile.stages[0].GetIndexCount(5);
        Assert.That(tile.stages[2].GetIndexCount(5),Is.LessThanOrEqualTo(before));
        tile.Damage(200,session.Clock);Assert.That(tile.surface.gameObject.activeSelf,Is.False);
        tile.Restore();Assert.That(tile.surface.sharedMesh,Is.EqualTo(tile.stages[0]));
        session.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator NativeElementalMeshesAreVisualOnlyAndBounded(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        s.Begin(new[]{"ice_freeze"},s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var feet=new Vector3(18,0,0);Assert.That(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y),Is.True);
        feet.y=y+.1f;s.Local.Respawn(feet);Physics.SyncTransforms();
        var wall=s.catalog.Spell("ice_freeze");bool accepted=false;
        for(int i=0;i<16&&!accepted;i++)accepted=s.Magic.TryCast(s.Local,wall,feet+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*5.5f,s.Clock);
        Assert.That(accepted,Is.True);
        var cover=s.Arena.Cover.Single(t=>t.temporary);
        Assert.That(cover.collision.enabled,Is.True);Assert.That(cover.Hp,Is.EqualTo(wall.spec.wall.hp));
        Assert.That(cover.GetComponentsInChildren<MeshFilter>().Any(x=>x.sharedMesh&&x.sharedMesh.vertexCount>100),Is.True,"Baked glacial polygon mesh");
        var position=feet+Vector3.up*.4f;
        foreach(var spell in s.catalog.spells){
            var projectile=s.effects.Projectile(spell);
            Assert.That(projectile.GetComponentsInChildren<MeshFilter>().Length,Is.GreaterThan(0),spell.spec.id);
            Assert.That(projectile.GetComponentsInChildren<Collider>().Length,Is.Zero);
            Object.Destroy(projectile);
            s.effects.Impact(spell,position,3,false,feet);
        }
        var storm=s.effects.ZoneAt(s.catalog.Spell("thunder_storm"),feet,3.8f);
        var charged=storm.GetComponentsInChildren<ParticleSystem>().FirstOrDefault(p=>p.name=="Charged storm cloud");
        Assert.That(charged,Is.Not.Null);
        Assert.That(charged.main.maxParticles,Is.LessThanOrEqualTo(42));
        Assert.That(charged.GetComponent<ParticleSystemRenderer>().sharedMaterial.name,Is.EqualTo("VolcanicSmoke"));
        Assert.That(storm.GetComponentsInChildren<Collider>().Length,Is.Zero);
        Object.Destroy(storm);
        Assert.That(s.effects.Visuals.Meshes.MeshCount,Is.EqualTo(12));
        var m=s.effects.Visuals.Meshes;
        bool Finite(float f)=>!float.IsNaN(f)&&!float.IsInfinity(f);
        foreach(var mesh in new[]{m.Disk,m.Sphere,m.Dome,m.Shard,m.Rock,m.Torus,m.Wave,m.WaveRing,m.Spiral,m.Ray,m.Flow,m.Billow}){
            Assert.That(mesh.vertexCount,Is.GreaterThan(0));
            Assert.That(mesh.vertices.All(v=>Finite(v.x)&&Finite(v.y)&&Finite(v.z)),Is.True,mesh.name+" vertices");
            Assert.That(mesh.normals.All(v=>Finite(v.x)&&Finite(v.y)&&Finite(v.z)),Is.True,mesh.name+" normals");
            Assert.That(mesh.bounds.size.sqrMagnitude,Is.GreaterThan(.001f),mesh.name+" bounds");
        }
        Assert.That(s.effects.ParticlePoolCount,Is.LessThanOrEqualTo(32));
        Assert.That(s.effects.ActiveImpactCount,Is.LessThanOrEqualTo(22));
        Assert.That(s.effects.GetComponentsInChildren<BrawlArcano.VFX.FxEnvelope>().All(x=>x.GetComponentsInChildren<Collider>().Length==0),Is.True);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator CitadelReliefIsWeatheredAndStageOwned(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        Assert.That(s.SelectArena("island"),Is.True);s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var paving=s.art.Material("CitadelPaving");
        Assert.That(paving.shader.name,Is.EqualTo("BrawlArcano/CitadelPaving"));
        foreach(var key in new[]{"_BaseMap","_BumpMap","_StoneSurface","_MossMap","_MossNormal","_MossSurface"})
            Assert.That(paving.GetTexture(key),Is.Not.Null,key);
        var middle=s.Arena.terrain.Where(t=>t.WorldCenter.magnitude>9&&t.WorldCenter.magnitude<25).ToArray();
        Assert.That(middle.Average(t=>t.visualSlabCount),Is.GreaterThan(11),"Smaller stones in the active interior, not smaller colliders");
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.stages[0].GetIndexCount(10)>0);
        var mesh=tile.stages[0];var colors=mesh.colors;
        Assert.That(colors.Length,Is.EqualTo(mesh.vertexCount));
        Assert.That(colors.Any(c=>c.r>.9f&&c.g>.3f),Is.True,"weathered joints use a real seam mask");
        Assert.That(colors.Any(c=>c.r<.01f&&c.g<.01f),Is.True,"stone centres remain clean and legible");
        Assert.That(s.Arena.terrain.Any(t=>t.surface.GetComponentsInChildren<Transform>().Any(x=>x.name.StartsWith("Library · lib_grass_medium"))),Is.True,"CC0 grass attached to the real terrain owner");
        Assert.That(mesh.GetIndexCount(10),Is.GreaterThan(tile.stages[2].GetIndexCount(10)));
        Assert.That(tile.stages[2].GetIndexCount(10),Is.Zero);
        var collisionMesh=tile.collision.sharedMesh;
        tile.Damage(49,s.Clock);
        Assert.That(tile.collision.sharedMesh,Is.SameAs(collisionMesh));Assert.That(tile.collision.enabled,Is.True);
        tile.Restore();
        var col=s.Arena.structures.First(x=>x.spec.kind=="column");
        Assert.That(col.HasStages&&col.top&&col.middle&&col.lower&&col.ruin,Is.True);
        Assert.That(col.visual.GetComponentsInChildren<Transform>().Any(x=>x.name.Contains("hero_column")),Is.True);
        Assert.That(s.art.Material("CitadelAshlar").GetTexture("_OcclusionMap"),Is.Not.Null);
        foreach(var key in new[]{"Crystal","AstralCrystal","ForestRelicCrystal","SanctuaryPortalCrystal"}){
            var m=s.art.Material(key);Assert.That(m.shader.name,Is.EqualTo("BrawlArcano/AstralGem"),key);
            Assert.That(m.GetFloat("_InnerGlow"),Is.LessThan(.85f));
        }
        Assert.That(s.art.Material("ForestRelicCrystal").GetColor("_BaseColor"),Is.Not.EqualTo(s.art.Material("SanctuaryPortalCrystal").GetColor("_BaseColor")));
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator ImpactFlameHeightUsesMeshMetricsAndCameraBounds(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("traps");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var point=s.Local.Center;var fire=s.catalog.Spell("fire");const float radius=2.8f;
        var g=s.effects.Visuals.BuildImpact(fire,point,radius,point-Vector3.up,false,s.Arena,s.Clock);
        var tongues=g.GetComponentsInChildren<MeshFilter>().Where(m=>m.name.StartsWith("Swept tongues")).ToArray();
        Assert.That(tongues.Length,Is.EqualTo(fire.spec.multi!=null?3:6));
        var block=new MaterialPropertyBlock();
        foreach(var f in tongues){
            float height=f.sharedMesh.bounds.size.z*f.transform.localScale.z;
            Assert.That(height,Is.InRange(radius*.42f,radius*.71f),"A requested metric flame height must not multiply a 3.65-unit tail");
            var renderer=f.GetComponent<MeshRenderer>();renderer.GetPropertyBlock(block);
            var b=f.sharedMesh.bounds;
            Assert.That((Vector3)block.GetVector("_FxBoundsCenter"),Is.EqualTo(b.center));
            Assert.That((Vector3)block.GetVector("_FxBoundsExtent"),Is.EqualTo(b.extents));
            Assert.That(renderer.sharedMaterial.HasProperty("_FxBoundsExtent"),Is.True);
        }
        Assert.That(g.GetComponentsInChildren<Collider>(),Is.Empty);
        Object.Destroy(g);s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator ElementalContactsFollowRealSurfacesAndNeverBridgeCollapse(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        Assert.That(s.SelectArena("island"),Is.True);s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);
        yield return new WaitForFixedUpdate();
        var marks=s.effects.Residue;var fire=s.catalog.Spell("fire");
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.Contains(t.WorldCenter.x,t.WorldCenter.y)&&t.TryHeight(t.WorldCenter.x,t.WorldCenter.y,out _));
        Vector2 c=tile.WorldCenter;Assert.That(tile.TryHeight(c.x,c.y,out var y),Is.True);
        var hit=new Vector3(c.x,y,c.y);
        Assert.That(marks.OnGround(fire,s.Arena,hit,1.2f),Is.GreaterThan(0));
        var mark=tile.surface.transform.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.name.StartsWith("Elemental residue"));
        Assert.That(mark,Is.Not.Null);Assert.That(mark.sharedMesh,Is.SameAs(tile.surface.sharedMesh));
        Assert.That(mark.GetComponent<Collider>(),Is.Null);
        var block=new MaterialPropertyBlock();mark.GetComponent<MeshRenderer>().GetPropertyBlock(block);
        Assert.That(block.GetFloat("_Style"),Is.EqualTo(1));
        bool steam=false;marks.ThermalReaction+=_=>steam=true;
        marks.OnGround(s.catalog.Spell("water"),s.Arena,hit,1.2f);
        Assert.That(steam,Is.True,"Water replaces overlapping hot residue");
        Assert.That(mark.gameObject.activeSelf,Is.False);
        mark=tile.surface.transform.GetComponentsInChildren<MeshFilter>().First(f=>f.name.StartsWith("Elemental residue")&&f.gameObject.activeSelf);
        var old=mark;
        tile.Damage(200,s.Clock);tile.Restore();marks.Tick(0);
        Assert.That(old.gameObject.activeSelf,Is.False,"Restoration in the same frame must not revive a mark");
        marks.Clear();
        var st=s.Arena.structures.First(x=>x.spec.kind=="column"&&x.HasStages&&!x.spec.@fixed);
        Vector3 contact=st.collision.ClosestPoint(st.collision.bounds.center+Vector3.right*10);
        s.Magic.DamageStructure(st,1,fire,s.Local,s.Clock,contact,Vector3.right);
        Assert.That(marks.Count,Is.GreaterThan(0),"Actual structure damage paints surviving mesh");
        var surfaces=st.visual.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Elemental residue")).ToArray();
        Assert.That(surfaces.Length,Is.GreaterThan(0));
        Assert.That(surfaces.All(f=>f.sharedMesh==f.transform.parent.GetComponent<MeshFilter>().sharedMesh),Is.True);
        s.Magic.DamageStructure(st,st.Hp+1,fire,s.Local,s.Clock);
        marks.Tick(0);Assert.That(marks.Count,Is.Zero);
        marks.Clear();
        for(int i=0;i<100;i++){
            var t=s.Arena.terrain[i%s.Arena.terrain.Length];var q=t.WorldCenter;
            if(t.TryHeight(q.x,q.y,out var h))marks.OnGround(s.catalog.spells[i%s.catalog.spells.Length],s.Arena,new Vector3(q.x,h,q.y),3.5f);
        }
        Assert.That(marks.Count,Is.LessThanOrEqualTo(BrawlArcano.VFX.SurfaceResidue.MaxMarks));
        Assert.That(marks.VertexBudget,Is.LessThanOrEqualTo(BrawlArcano.VFX.SurfaceResidue.MaxVertices));
        Assert.That(marks.DrawBudget,Is.LessThanOrEqualTo(BrawlArcano.VFX.SurfaceResidue.MaxDraws));
        marks.Tick(11);Assert.That(marks.Count,Is.Zero);
        s.BackToLobby();yield return null;
        Assert.That(s.SelectArena("sky"),Is.True);s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var mover=s.Arena.platforms[0];
        tile=mover.GetComponentsInChildren<TerrainTile>().First(t=>t.Contains(t.WorldCenter.x,t.WorldCenter.y));
        c=tile.WorldCenter;Assert.That(tile.TryHeight(c.x,c.y,out y),Is.True);
        marks.OnTerrainContact(fire,tile,new Vector3(c.x,y,c.y),Vector3.up,1);
        mark=tile.surface.transform.GetComponentsInChildren<MeshFilter>().First(f=>f.name.StartsWith("Elemental residue"));
        var before=mark.transform.position;var surfaceBefore=tile.surface.transform.position;
        mover.Sample(s.Clock+mover.floor.move.period*.26f);Physics.SyncTransforms();
        Assert.That(Vector3.Distance(mark.transform.position-before,tile.surface.transform.position-surfaceBefore),Is.LessThan(.001f));
        s.BackToLobby();yield return null;Assert.That(marks.Count,Is.Zero);
    }
    [UnityTest] public IEnumerator RitualMeteorIsVisibleBeforeItsFirstAuthoritativeImpact(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.Begin(GameData.Elements,"meteorfall",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        float now=s.Clock;float warning=s.catalog.combat.ultWarning;
        for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
        int hits=0;s.Magic.ImpactConfirmed+=(a,p,id)=>{if(a==s.Local)hits++;};
        Assert.That(s.Ritual.TryStart(s.Local,now,s.Remaining),Is.True);
        s.Ritual.Tick(now+warning-1.25f);
        Assert.That(s.Ritual.running,Is.False);Assert.That(hits,Is.Zero);Assert.That(s.Ritual.IncomingMeteors,Is.EqualTo(1));
        var comet=s.effects.GetComponentsInChildren<Transform>().Single(t=>t.name=="Ritual comet • approaching mark");
        float y=comet.position.y;
        Assert.That(y,Is.GreaterThan(48));Assert.That(comet.GetComponentsInChildren<Collider>(),Is.Empty);
        Assert.That(comet.GetComponentsInChildren<Transform>().Any(t=>t.name=="Incandescent atmospheric spine"),Is.True);
        s.Ritual.Tick(now+warning-.20f);
        Assert.That(s.Ritual.running,Is.False);Assert.That(hits,Is.Zero);Assert.That(comet.position.y,Is.LessThan(y-30));
        s.Ritual.Tick(now+warning+.02f);
        Assert.That(s.Ritual.running,Is.True);Assert.That(hits,Is.GreaterThan(0));
        s.Ritual.Clear();yield return null;
        Assert.That(s.Ritual.IncomingMeteors,Is.Zero);
        Assert.That(s.effects.GetComponentsInChildren<Transform>().Any(t=>t.name=="Ritual comet • approaching mark"),Is.False);
        s.BackToLobby();s.enabled=true;yield return null;
    }
    [UnityTest] public IEnumerator FrostWeatherTracksDamageStagesWithoutOverwritingCombatMaterials(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.Begin(GameData.Elements,"frost_age",401);
        yield return new WaitForFixedUpdate();s.enabled=false;
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.Alive&&t.surface);
        var source=tile.surface.GetComponent<MeshRenderer>();
        var block=new MaterialPropertyBlock();source.GetPropertyBlock(block,0);block.SetColor("_BaseColor",Color.magenta);source.SetPropertyBlock(block,0);
        s.atmosphere.BeginWeather("frost_age",Color.cyan,s.Arena);
        s.atmosphere.SampleWeather(Color.cyan,1,2,true);
        var weather=s.atmosphere.transform.Find("Ritual weather • frost_age");
        var overlay=weather.GetComponentsInChildren<MeshFilter>(true).First(m=>m.name=="Frost • live surface overlay "+tile.name&&m.sharedMesh==tile.surface.sharedMesh);
        Assert.That(overlay.sharedMesh,Is.SameAs(tile.surface.sharedMesh));Assert.That(weather.GetComponentsInChildren<Collider>(true),Is.Empty);
        tile.Damage(TerrainTile.MaxHp*.38f,s.Clock);
        s.atmosphere.SampleWeather(Color.cyan,1,3,true);
        Assert.That(overlay.sharedMesh,Is.SameAs(tile.surface.sharedMesh),"frost follows real mesh stage");
        source.GetPropertyBlock(block,0);block.SetColor("_BaseColor",Color.yellow);source.SetPropertyBlock(block,0);
        tile.Damage(TerrainTile.MaxHp,s.Clock);s.atmosphere.SampleWeather(Color.cyan,1,4,true);
        Assert.That(tile.Alive,Is.False);Assert.That(overlay.GetComponent<MeshRenderer>().enabled,Is.False);
        s.atmosphere.Restore();yield return null;
        Assert.That(tile.Alive,Is.False);Assert.That(tile.Hp,Is.Zero);Assert.That(s.atmosphere.FrostedSlots,Is.Zero);
        source.GetPropertyBlock(block,0);Assert.That(block.GetColor("_BaseColor"),Is.EqualTo(Color.yellow));
        Assert.That(Shader.GetGlobalVector("_ArcaneRitualSky"),Is.EqualTo(Vector4.zero));
        s.BackToLobby();s.enabled=true;yield return null;
    }
    [UnityTest] public IEnumerator RitualWeatherUsesAuthorityAndRestoresAllMaps(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        foreach(var arena in new[]{"island","forest","glacier","volcano","sky","traps"}){
            Assert.That(s.SelectArena(arena),Is.True);yield return null;
            foreach(var ritual in s.catalog.ultimates){
                s.Begin(GameData.Elements,ritual.id);yield return new WaitForFixedUpdate();
                var before=RenderSettings.skybox;var fog=RenderSettings.fogColor;var density=RenderSettings.fogDensity;
                Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.False,"Ritual requires charges");
                for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
                Assert.That(s.Ritual.TryStart(s.Local,s.Clock,s.Remaining),Is.True);
                Assert.That(s.Ritual.running,Is.False);
                Assert.That(s.atmosphere.ActiveWeather,Is.EqualTo(ritual.id),"visual anticipation starts on accepted charge");
                s.Ritual.Tick(s.Clock+s.catalog.combat.ultWarning*.8f);
                Assert.That(s.Ritual.running,Is.False);Assert.That(s.Ritual.Gravity,Is.EqualTo(1));Assert.That(s.Ritual.Friction,Is.EqualTo(1));
                Assert.That(s.atmosphere.WeatherStrength,Is.InRange(.3f,.57f));
                var seals=s.effects.GetComponentsInChildren<BrawlArcano.VFX.ProjectedSeal>();
                Assert.That(seals.Length,Is.GreaterThan(0));
                Assert.That(seals.All(x=>x.GetComponent<MeshFilter>().sharedMesh.vertexCount==321&&x.GetComponent<Collider>()==null),Is.True);
                s.Ritual.Tick(s.Clock+s.catalog.combat.ultWarning+.1f);
                Assert.That(s.Ritual.running,Is.True);Assert.That(s.atmosphere.ActiveWeather,Is.EqualTo(ritual.id));
                Assert.That(RenderSettings.skybox,Is.Not.SameAs(before));
                if(ritual.id=="frost_age")Assert.That(s.atmosphere.FrostedSlots,Is.GreaterThan(0));
                s.Ritual.Clear();Assert.That(s.atmosphere.ActiveWeather,Is.Empty);Assert.That(Shader.GetGlobalVector("_ArcaneRitualSky"),Is.EqualTo(Vector4.zero));
                Assert.That(s.atmosphere.FrostedSlots,Is.Zero);
                Assert.That(RenderSettings.skybox,Is.SameAs(before));Assert.That(RenderSettings.fogColor,Is.EqualTo(fog));
                Assert.That(RenderSettings.fogDensity,Is.EqualTo(density));
                Assert.That(s.Ritual.Gravity,Is.EqualTo(1));Assert.That(s.Ritual.Friction,Is.EqualTo(1));
                s.BackToLobby();yield return null;
            }
        }
    }
    [UnityTest] public IEnumerator WideWaterProjectileDoesNotHitItsOwnLaunchFloor(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        s.Begin(new[]{"water_wave"},s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var feet=new Vector3(18,0,0);Assert.That(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y),Is.True);
        feet.y=y+.13f;s.Local.Respawn(feet);Physics.SyncTransforms();
        var wave=s.catalog.Spell("water_wave");var target=s.Arena.structures[1].transform.position+Vector3.up*(wave.spec.radius+.22f);
        bool hit=false;Vector3 point=Vector3.zero;
        s.Magic.ImpactConfirmed+=(a,p,id)=>{if(a==s.Local&&id==wave.spec.id){hit=true;point=p;}};
        Assert.That(s.Magic.TryCast(s.Local,wave,target,s.Clock),Is.True);
        s.Magic.Tick(s.Clock,.02f);Assert.That(hit,Is.False,"Wide spell must clear the launch floor");
        float deadline=Time.realtimeSinceStartup+12;
        while(!hit&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(hit,Is.True);Assert.That(point.sqrMagnitude,Is.GreaterThan(.01f));
        Assert.That(Vector3.Distance(point,feet),Is.GreaterThan(1.8f));
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator ActorEffectsFollowActualElementalStatus(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var enemy=s.Actors[1];var state=enemy.State;
        var burn=enemy.transform.Find("Burning embers").GetComponent<ParticleSystem>();
        var wet=enemy.transform.Find("Visible water droplets").GetComponent<ParticleSystem>();
        var frost=enemy.transform.Find("Frozen familiar presentation").gameObject;
        var shield=enemy.transform.Find("Actor's active ward").gameObject;
        state.Hit(s.catalog.Spell("fire").spec,1,s.Local.State.Id,s.Clock);yield return null;yield return null;
        Assert.That(state.Burn,Is.GreaterThan(0));Assert.That(burn.isPlaying,Is.True);
        state.Soak();yield return null;yield return null;
        Assert.That(state.Burn,Is.Zero);Assert.That(burn.isPlaying,Is.False);Assert.That(wet.isPlaying,Is.True);
        state.ApplySlow(.65f,2,"ice");yield return null;yield return null;Assert.That(frost.activeSelf,Is.True);
        state.ApplyShield(s.catalog.Spell("light_barrier").spec.shield);yield return null;yield return null;Assert.That(shield.activeSelf,Is.True);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator CitadelMonumentsAreDestructibleAndApproachesStayOpen(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var wings=s.Arena.structures.Where(st=>st.spec.kind=="astral_buttress").ToArray();
        Assert.That(wings.Length,Is.EqualTo(4));
        foreach(var st in wings){
            Assert.That(st.HasStages&&st.top&&st.middle&&st.lower&&st.ruin,Is.True);
            var box=st.collision as BoxCollider;Assert.That(box,Is.Not.Null);
            Assert.That(box.size.x,Is.EqualTo(st.spec.w).Within(.01f));
            Assert.That(box.size.y,Is.EqualTo(st.spec.h).Within(.01f));
            Assert.That(box.size.z,Is.EqualTo(st.spec.d).Within(.01f));
        }
        Physics.SyncTransforms();
        // The continuous walkable circumference lies outside the four
        // engaged volumes. Test with a real character-sized physics capsule,
        // not simply a floor-height query that ignores structures.
        for(int i=0;i<32;i++){
            float a=i*Mathf.PI*2/32;
            var p=new Vector3(Mathf.Cos(a)*6.70f,0,Mathf.Sin(a)*6.70f);
            Assert.That(s.Arena.TryFloor(p.x,p.z,s.Clock,out var y),Is.True);
            p.y=y;
            var obstacles=Physics.OverlapCapsule(p+Vector3.up*.46f,p+Vector3.up*1.34f,.42f).Where(c=>c.GetComponentInParent<StructureView>());
            Assert.That(obstacles,Is.Empty,"Outer circuit "+i);
        }
        for(int i=0;i<4;i++){
            float a=(i+.5f)*Mathf.PI*.5f;
            var p=new Vector3(Mathf.Cos(a)*4.72f,0,Mathf.Sin(a)*4.72f);
            Assert.That(s.Arena.TryFloor(p.x,p.z,s.Clock,out var y),Is.True);p.y=y;
            var obstacles=Physics.OverlapCapsule(p+Vector3.up*.46f,p+Vector3.up*1.34f,.42f).Where(c=>c.GetComponentInParent<StructureView>());
            Assert.That(obstacles,Is.Empty,"Diagonal terrace approach "+i);
        }
        foreach(var st in wings.Concat(s.Arena.structures.Where(st=>st.spec.kind=="statue"))){
            Assert.That(st.HasStages,Is.True);
            s.Magic.DamageStructure(st,st.spec.hp*.30f,s.catalog.Spell("fire"),s.Local,s.Clock);
            Assert.That(st.DamageStage,Is.EqualTo(1));Assert.That(st.top.gameObject.activeSelf,Is.False);Assert.That(st.collision.enabled,Is.True);
            s.Magic.DamageStructure(st,st.spec.hp*.37f,s.catalog.Spell("fire"),s.Local,s.Clock);
            Assert.That(st.DamageStage,Is.EqualTo(2));Assert.That(st.middle.gameObject.activeSelf,Is.False);
            s.Magic.DamageStructure(st,st.spec.hp,s.catalog.Spell("fire"),s.Local,s.Clock);
            Assert.That(st.DamageStage,Is.EqualTo(3));Assert.That(st.collision.enabled,Is.False);
            st.ApplyHp(st.spec.hp,s.Clock,Color.clear);Assert.That(st.top.gameObject.activeSelf&&st.collision.enabled,Is.True);
        }
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator GlacierMonumentAndIceCliffsFollowPhysicalOwners(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("glacier");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        Assert.That(s.Arena.Spec.floors.Length,Is.EqualTo(10));
        Assert.That(RenderSettings.skybox.shader.name,Is.EqualTo("BrawlArcano/SeamlessPanorama"));
        var wings=s.Arena.structures.Where(x=>x.spec.kind=="glacier_buttress").ToArray();Assert.That(wings.Length,Is.EqualTo(2));
        foreach(var bridge in s.Arena.Spec.floors.Where(f=>f.shape=="box"&&Mathf.Min(f.w,f.d)<4)){
            for(int i=-2;i<=2;i++){
                var offset=Quaternion.Euler(0,bridge.ry*Mathf.Rad2Deg,0)*new Vector3(i*bridge.w*.15f,0,0);
                var p=new Vector3(bridge.x,0,bridge.z)+offset;
                Assert.That(s.Arena.TryFloor(p.x,p.z,s.Clock,out var y),Is.True,"Canonical rotated bridge");
                p.y=y;Assert.That(Physics.OverlapCapsule(p+Vector3.up*.46f,p+Vector3.up*1.34f,.42f).Where(c=>c.GetComponentInParent<StructureView>()),Is.Empty,"No new bridge obstacle");
            }
        }
        var spell=s.catalog.Spell("fire");
        foreach(var st in wings.Concat(s.Arena.structures.Where(x=>x.spec.id=="s10"||x.spec.id=="s11"))){
            Assert.That(st.HasStages,Is.True);
            s.Magic.DamageStructure(st,st.spec.hp*.31f,spell,s.Local,s.Clock);
            Assert.That(st.DamageStage,Is.EqualTo(1));Assert.That(st.top.gameObject.activeSelf,Is.False);Assert.That(st.collision.enabled,Is.True);
            s.Magic.DamageStructure(st,st.spec.hp*.36f,spell,s.Local,s.Clock);
            Assert.That(st.DamageStage,Is.EqualTo(2));Assert.That(st.middle.gameObject.activeSelf,Is.False);
            s.Magic.DamageStructure(st,st.Hp+1,spell,s.Local,s.Clock);
            Assert.That(st.collision.enabled,Is.False);
            st.ApplyHp(st.spec.hp,s.Clock,Color.clear);Assert.That(st.top.gameObject.activeSelf&&st.collision.enabled,Is.True);
        }
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.surface.GetComponentsInChildren<Transform>(true).Any(p=>p.name.StartsWith("Biome · glacier_ice_cliff_")));
        var ice=tile.surface.GetComponentsInChildren<Transform>(true).First(p=>p.name.StartsWith("Biome · glacier_ice_cliff_"));
        Assert.That(ice.GetComponentsInChildren<Collider>(true).Length,Is.Zero);
        tile.Damage(200,s.Clock);Assert.That(ice.gameObject.activeInHierarchy,Is.False);Assert.That(tile.collision.enabled,Is.False);
        tile.Restore();Assert.That(ice.gameObject.activeInHierarchy&&tile.collision.enabled,Is.True);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator GlacierDaisSnowAndCurtainsRespectPhysicalFloor(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("glacier");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        // Courses and visible engraved surface use matching real collision.
        var points=new[]{new Vector2(.8f,.4f),new Vector2(2.6f,.15f),new Vector2(3.3f,.12f)};
        var levels=new[]{.51f,.34f,.17f};
        for(int i=0;i<points.Length;i++){
            var p=points[i];Assert.That(s.Arena.TryFloor(p.x,p.y,s.Clock,out var y),Is.True);
            Assert.That(y-CitadelTerrain.SurfaceHeight(s.Arena.Spec,p.x,p.y),Is.EqualTo(levels[i]).Within(.10f),"Physical glacial course "+i);
        }
        var curtain=s.Arena.terrain.First(t=>!t.reinforced&&t.surface.GetComponentsInChildren<Transform>(true).Any(p=>p.name.StartsWith("Biome · glacier_icicle_curtain_")));
        var ice=curtain.surface.GetComponentsInChildren<Transform>(true).First(p=>p.name.StartsWith("Biome · glacier_icicle_curtain_"));
        Assert.That(ice.GetComponentsInChildren<Collider>(true).Length,Is.Zero);
        curtain.Damage(200,s.Clock);Assert.That(ice.gameObject.activeInHierarchy,Is.False);Assert.That(curtain.collision.enabled,Is.False);
        curtain.Restore();Assert.That(ice.gameObject.activeInHierarchy&&curtain.collision.enabled,Is.True);
        foreach(var wall in s.Arena.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Biome · glacier_serac_")))
            Assert.That(s.Arena.TryFloor(wall.position.x,wall.position.z,s.Clock,out _),Is.False,"Scenic ice must not fill the gorge");
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator VolcanoTempleAndMagmaFollowPhysicalSectors(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("volcano");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        Assert.That(s.Arena.Spec.hazards.Length,Is.EqualTo(9));
        foreach(var h in s.Arena.Spec.hazards)Assert.That(s.Arena.TryFloor(h.x,h.z,s.Clock,out _),Is.True);
        foreach(var spawn in s.Arena.Spec.spawns)Assert.That(s.Arena.TryFloor(spawn.x,spawn.z,s.Clock,out _),Is.True);
        var spell=s.catalog.Spell("fire");
        foreach(var link in s.Arena.GetComponentsInChildren<LinkedArch>()){
            var st=link.first;Assert.That(st.HasStages,Is.True);Assert.That(link.crown.activeSelf,Is.True);
            s.Magic.DamageStructure(st,st.Hp*.36f,spell,s.Local,s.Clock);
            yield return null;
            Assert.That(st.top.gameObject.activeSelf,Is.False);Assert.That(st.collision.enabled,Is.True);
            Assert.That(link.crown.activeSelf,Is.False);
            st.ApplyHp(st.spec.hp,s.Clock,Color.clear);yield return null;
            Assert.That(link.crown.activeSelf,Is.True);
        }
        var tile=s.Arena.terrain.First(t=>!t.reinforced&&t.stages[0].GetIndexCount(7)>0);
        var point=tile.WorldCenter;
        Assert.That(tile.Damage(60,s.Clock),Is.True);Assert.That(tile.surface.sharedMesh.GetIndexCount(7),Is.GreaterThan(0));
        tile.Damage(200,s.Clock);Physics.SyncTransforms();
        Assert.That(tile.collision.enabled,Is.False);Assert.That(tile.surface.gameObject.activeSelf,Is.False);
        tile.Restore();Assert.That(tile.collision.enabled&&tile.surface.gameObject.activeSelf,Is.True);
        var vents=s.Arena.GetComponentsInChildren<ParticleSystem>().Where(p=>p.name.StartsWith("Magma vent")).ToArray();
        Assert.That(vents.Length,Is.GreaterThanOrEqualTo(9));
        foreach(var vent in vents){
            var owner=vent.GetComponentInParent<TerrainTile>();
            Assert.That(owner,Is.Not.Null);
            Assert.That(owner.stages[0].GetIndexCount(7),Is.GreaterThan(0));
            Assert.That(vent.main.maxParticles,Is.LessThanOrEqualTo(9));
        }
        var ownedVent=vents.First(v=>!v.GetComponentInParent<TerrainTile>().reinforced);
        var ventTile=ownedVent.GetComponentInParent<TerrainTile>();
        ventTile.Damage(200,s.Clock);Assert.That(ownedVent.gameObject.activeInHierarchy,Is.False);
        ventTile.Restore();Assert.That(ownedVent.gameObject.activeInHierarchy,Is.True);
        var cut=s.Arena.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Biome · lib_volcanic_cliff_cut_")&&!t.GetComponentInParent<TerrainTile>().reinforced);
        var cutTile=cut.GetComponentInParent<TerrainTile>();
        Assert.That(cut.GetComponentsInChildren<Collider>(true),Is.Empty);
        cutTile.Damage(200,s.Clock);Assert.That(cut.gameObject.activeInHierarchy,Is.False);
        cutTile.Restore();Assert.That(cut.gameObject.activeInHierarchy,Is.True);
        var cliffTile=s.Arena.terrain.First(t=>!t.reinforced&&t.surface.GetComponentsInChildren<Transform>().Any(p=>p.name.StartsWith("Biome · volcano_basalt_cliff_")));
        var cliff=cliffTile.surface.GetComponentsInChildren<Transform>().First(p=>p.name.StartsWith("Biome · volcano_basalt_cliff_"));
        Assert.That(cliff.GetComponentsInChildren<Collider>(true),Is.Empty);
        cliffTile.Damage(200,s.Clock);Assert.That(cliff.gameObject.activeInHierarchy,Is.False);
        cliffTile.Restore();Assert.That(cliff.gameObject.activeInHierarchy,Is.True);
        s.BackToLobby();yield return null;
    }

    [UnityTest] public IEnumerator AncientOakAndBrokenArchesHaveIndependentPhysicalOwners(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("forest");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var hero=s.Arena.structures.Single(x=>x.spec.id=="forest_ancient_tree");var spell=s.catalog.Spell("fire");
        Assert.That(hero.top.GetComponentsInChildren<Renderer>(true).Length,Is.GreaterThanOrEqualTo(2));
        s.Magic.DamageStructure(hero,hero.spec.hp*.38f,spell,s.Local,s.Clock);
        Assert.That(hero.top.gameObject.activeSelf,Is.False);Assert.That(hero.lower.gameObject.activeSelf&&hero.collision.enabled,Is.True);
        s.Magic.DamageStructure(hero,hero.Hp+1,spell,s.Local,s.Clock);Assert.That(hero.collision.enabled,Is.False);Assert.That(hero.ruin.gameObject.activeSelf,Is.True);
        hero.ApplyHp(hero.spec.hp,s.Clock,Color.clear);Assert.That(hero.top.gameObject.activeSelf&&hero.collision.enabled,Is.True);
        var link=s.Arena.GetComponentsInChildren<LinkedArch>().Single(x=>x.first.spec.id=="forest_gate_l");
        var a=link.first;var b=link.second;
        var left=a.top.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Biome · forest_split_vault"));
        var right=b.top.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("Biome · forest_split_vault"));
        s.Magic.DamageStructure(a,a.spec.hp*.34f,spell,s.Local,s.Clock);yield return null;
        Assert.That(left.gameObject.activeInHierarchy,Is.False);Assert.That(right.gameObject.activeInHierarchy,Is.True);Assert.That(link.crown.activeSelf,Is.False);
        a.ApplyHp(a.spec.hp,s.Clock,Color.clear);yield return null;Assert.That(link.crown.activeSelf&&left.gameObject.activeInHierarchy,Is.True);
        foreach(var spawn in s.Arena.Spec.spawns)Assert.That(s.Arena.TryFloor(spawn.x,spawn.z,s.Clock,out _),Is.True);
        var tree=s.Arena.structures.First(t=>t.spec.kind=="tree"&&!t.spec.@fixed&&t.GetComponentInParent<TerrainTile>()&&!t.GetComponentInParent<TerrainTile>().reinforced);
        var tile=tree.GetComponentInParent<TerrainTile>();tile.Damage(200,s.Clock);Assert.That(tree.gameObject.activeInHierarchy,Is.False);Assert.That(tile.collision.enabled,Is.False);
        tile.Restore();Assert.That(tree.gameObject.activeInHierarchy&&tile.collision.enabled,Is.True);
        s.BackToLobby();yield return null;
    }

    [UnityTest] public IEnumerator SkyRelicStairsCloudsAndMovingStrataRemainPhysical(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("sky");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        Assert.That(s.Arena.Spec.floors.Length,Is.EqualTo(9));Assert.That(s.Arena.platforms.Length,Is.EqualTo(4));
        for(int i=0;i<3;i++){
            float x=SkyTerrace.Radius-i*.45f-.19f;
            Assert.That(s.Arena.TryFloor(x,.041f,s.Clock,out var y),Is.True);
            Assert.That(y,Is.EqualTo(.25f+i*.17f).Within(.030f),"Real step tread "+i);
        }
        Assert.That(s.Arena.TryFloor(.11f,.09f,s.Clock,out var center),Is.True);Assert.That(center,Is.EqualTo(SkyTerrace.Top).Within(.02f));
        var relic=s.Arena.structures.Single(t=>t.spec.id=="s16");Assert.That(relic.transform.position.y,Is.EqualTo(SkyTerrace.Top-.035f).Within(.04f));
        foreach(var spawn in s.Arena.Spec.spawns)Assert.That(s.Arena.TryFloor(spawn.x,spawn.z,s.Clock,out _),Is.True);
        s.Arena.Sample(0);Physics.SyncTransforms();Assert.That(s.Arena.TryFloor(10.1f,5.1f,0,out _),Is.False,"Actual gap remains open");
        // Neither landings nor an aqueduct terrace outside the play radius
        // can become a place to stand, even after a moving-platform sample.
        foreach(var district in s.Arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · sky_scenic_island_"))){
            var p=district.position;
            Assert.That(s.Arena.TryFloor(p.x,p.z,0,out _),Is.False);
        }
        foreach(var mover in s.Arena.platforms){
            var tile=mover.GetComponentsInChildren<TerrainTile>().First(t=>!t.reinforced&&t.surface.GetComponentsInChildren<Transform>(true).Any(p=>p.name.StartsWith("Biome · sky_limestone_cliff_")));
            var rock=tile.surface.GetComponentsInChildren<Transform>(true).First(p=>p.name.StartsWith("Biome · sky_limestone_cliff_"));
            var before=rock.position;mover.Sample(mover.floor.move.period*.25f);Physics.SyncTransforms();
            // Depending on phase a quarter period can be near the same value;
            // compare to a second sample as necessary.
            if(Vector3.Distance(before,rock.position)<.3f)mover.Sample(mover.floor.move.period*.5f);
            Assert.That(Vector3.Distance(before,rock.position),Is.GreaterThan(.3f));Assert.That(rock.GetComponentsInChildren<Collider>(true),Is.Empty);
            tile.Damage(200,s.Clock);Assert.That(tile.collision.enabled,Is.False);Assert.That(rock.gameObject.activeInHierarchy,Is.False);
            tile.Restore();Assert.That(tile.collision.enabled&&rock.gameObject.activeInHierarchy,Is.True);
        }
        var link=s.Arena.GetComponentsInChildren<LinkedArch>().Single(t=>t.first.spec.id=="sky_gate_0_l");
        s.Magic.DamageStructure(link.first,link.first.Hp*.40f,s.catalog.Spell("fire"),s.Local,s.Clock);yield return null;
        Assert.That(link.crown.activeSelf,Is.False);link.first.ApplyHp(link.first.spec.hp,s.Clock,Color.clear);yield return null;Assert.That(link.crown.activeSelf,Is.True);
        var streams=s.Arena.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Falling spring")).ToArray();Assert.That(streams.Length,Is.EqualTo(5));
        foreach(var stream in streams)Assert.That(stream.GetComponentInParent<TerrainTile>(),Is.Not.Null);
        var cloud=s.Arena.GetComponentInChildren<SkyCloudSea>();Assert.That(cloud,Is.Not.Null);Assert.That(cloud.GetComponentsInChildren<Collider>(),Is.Empty);
        s.BackToLobby();yield return null;
    }

    [UnityTest] public IEnumerator SanctuaryRaisedApproachAndElementalWarningsFollowRealOwners(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("traps");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        float[] z={-21.91f,-22.72f,-23.68f};float[] h={.26f,.43f,.60f};
        for(int i=0;i<3;i++){Assert.That(s.Arena.TryFloor(.12f,z[i],s.Clock,out var y),Is.True);Assert.That(y,Is.EqualTo(h[i]).Within(.025f));}
        var gate=s.Arena.structures.Single(t=>t.spec.id=="traps_sanctuary");
        Assert.That(gate.transform.position.y,Is.EqualTo(SanctuaryStairs.Top-.035f).Within(.03f));
        var fragment=s.Arena.terraces.First(x=>!x.GetComponentInParent<TerrainTile>().reinforced);
        var tile=fragment.GetComponentInParent<TerrainTile>();var v=fragment.transform.TransformPoint(fragment.GetComponent<MeshFilter>().sharedMesh.vertices[0]);
        Assert.That(s.Arena.TryFloor(v.x,v.z,s.Clock,out _),Is.True);
        tile.Damage(200,s.Clock);Physics.SyncTransforms();Assert.That(fragment.gameObject.activeInHierarchy,Is.False);
        Assert.That(s.Arena.TryFloor(v.x,v.z,s.Clock,out _),Is.False);tile.Restore();Physics.SyncTransforms();Assert.That(s.Arena.TryFloor(v.x,v.z,s.Clock,out _),Is.True);
        var fire=s.catalog.Spell("fire");var brazier=s.Arena.structures.Single(t=>t.spec.id=="traps_brazier_0");
        var flame=brazier.top.GetComponentInChildren<ParticleSystem>();Assert.That(flame,Is.Not.Null);
        s.Magic.DamageStructure(brazier,brazier.Hp*.37f,fire,s.Local,s.Clock);Assert.That(flame.gameObject.activeInHierarchy,Is.False);Assert.That(brazier.collision.enabled,Is.True);
        brazier.ApplyHp(brazier.spec.hp,s.Clock,Color.clear);Assert.That(flame.gameObject.activeInHierarchy,Is.True);
        var link=s.Arena.GetComponentsInChildren<LinkedArch>().First();
        s.Magic.DamageStructure(link.first,link.first.Hp*.40f,fire,s.Local,s.Clock);yield return null;Assert.That(link.crown.activeSelf,Is.False);
        link.first.ApplyHp(link.first.spec.hp,s.Clock,Color.clear);yield return null;Assert.That(link.crown.activeSelf,Is.True);
        foreach(var trap in s.Arena.GetComponentsInChildren<TrapObeliskView>()){
            var target=new Vector3(trap.transform.position.x-1.4f,1.2f,trap.transform.position.z);
            trap.SetWarning(trap.idleColor,true,.55f,target);
            Assert.That(trap.chargeArc.enabled&&trap.chargeParticles.isPlaying&&trap.glyphLight.intensity>1,Is.True);
            Assert.That(trap.chargeArc.positionCount,Is.GreaterThan(25));
            Assert.That(trap.aim.enabled,Is.EqualTo(!trap.isNova));Assert.That(trap.targetReticle.enabled,Is.EqualTo(!trap.isNova));
            trap.SetWarning(trap.idleColor,false,0,Vector3.zero);Assert.That(trap.chargeArc.enabled||trap.chargeParticles.isPlaying||trap.targetReticle.enabled,Is.False);
        }
        s.BackToLobby();yield return null;
    }

    [UnityTest] public IEnumerator LightingFollowsEveryArenaAndRestoresAfterRitual(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();
        foreach(var id in new[]{"island","glacier","volcano","sky","forest","traps","island"}){
            Assert.That(s.SelectArena(id),Is.True);yield return null;
            var a=s.atmosphere;var look=BiomeLook.For(id);
            Assert.That(a.Look.Id,Is.EqualTo(id));
            Assert.That(Shader.GetGlobalVector("_ArcaneCloudParams").x,Is.EqualTo(id=="sky"?1:0));
            Assert.That(RenderSettings.ambientMode,Is.EqualTo(AmbientMode.Trilight));
            Assert.That(RenderSettings.ambientSkyColor,Is.EqualTo(look.Sky));
            Assert.That(RenderSettings.ambientEquatorColor,Is.EqualTo(look.Equator));
            Assert.That(RenderSettings.ambientGroundColor,Is.EqualTo(look.Ground));
            Assert.That(a.sun.intensity,Is.EqualTo(look.KeyEnergy).Within(.001f));Assert.That(a.fill.intensity,Is.EqualTo(look.FillEnergy).Within(.001f));
            Assert.That(Vector3.Angle(-a.sun.transform.forward,look.KeySource),Is.LessThan(.1f));
            Assert.That(a.fill.shadows,Is.EqualTo(LightShadows.None),"Bounce light must not introduce a second direction of shadows.");
            Assert.That(RenderSettings.skybox.GetFloat("_Rotation"),Is.EqualTo(look.PanoramaRotation).Within(.01f));
            Assert.That(RenderSettings.customReflectionTexture,Is.SameAs(s.art.Reflection(id)));
            Assert.That(Shader.GetGlobalVector("_ArcaneVeilParams"),Is.EqualTo(look.Mist));
            Assert.That(Shader.GetGlobalVector("_ArcaneSkyLook").z,Is.EqualTo(1));
            Assert.That(a.grading.profile.TryGet<ColorAdjustments>(out var grade),Is.True);
            Assert.That(grade.contrast.value,Is.EqualTo(look.Contrast));
            var original=RenderSettings.skybox;var cube=RenderSettings.customReflectionTexture;
            a.BeginWeather("frost_age",Color.cyan,s.Arena);a.Tint(Color.cyan,.9f);
            Assert.That(Shader.GetGlobalVector("_ArcaneSkyLook").z,Is.EqualTo(1),"ritual uses the same calibrated panorama reconstruction");
            Assert.That(Shader.GetGlobalVector("_ArcaneRitualSky").y,Is.EqualTo(.9f).Within(.001f));
            Assert.That(Vector3.Angle(-a.sun.transform.forward,look.KeySource),Is.LessThan(.1f));
            if(id=="sky")Assert.That(Shader.GetGlobalVector("_ArcaneCloudParams").z,Is.GreaterThan(1));
            Assert.That(RenderSettings.ambientSkyColor,Is.Not.EqualTo(look.Sky));
            Assert.That(Shader.GetGlobalVector("_ArcaneVeilParams").x,Is.GreaterThan(look.Mist.x));
            a.Restore();
            Assert.That(RenderSettings.skybox,Is.SameAs(original));
            Assert.That(RenderSettings.customReflectionTexture,Is.SameAs(cube));
            Assert.That(Shader.GetGlobalVector("_ArcaneCloudParams").z,Is.EqualTo(1));
            Assert.That(RenderSettings.ambientSkyColor,Is.EqualTo(look.Sky));
            Assert.That(Shader.GetGlobalVector("_ArcaneVeilParams"),Is.EqualTo(look.Mist));
            Assert.That(Shader.GetGlobalVector("_ArcaneSkyLook").z,Is.EqualTo(1));
        }
    }
    [UnityTest] public IEnumerator BattleGlyphsRetainInkEdgesOnAnyWorldBackground(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();
        s.SelectArena("sky");s.ReviewControlled=true;s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate);
        yield return null;
        var battle=s.hud.GetComponentsInChildren<RectTransform>(true).Single(t=>t.name=="HUD • keeper instruments");
        var labels=battle.GetComponentsInChildren<UnityEngine.UI.Text>(true);
        Assert.That(labels.Length,Is.EqualTo(30));
        Assert.That(labels.Count(t=>t.name.StartsWith("World event ")),Is.EqualTo(3));
        foreach(var label in labels){
            var edge=label.GetComponent<UnityEngine.UI.Outline>();
            Assert.That(edge,Is.Not.Null,label.name);
            Assert.That(edge.effectColor.a,Is.GreaterThan(.85f));Assert.That(edge.effectDistance.x,Is.GreaterThan(.7f));
        }
        var aim=battle.Find("Arcane aim reticle").GetComponent<BrawlArcano.UI.ArcaneDialGraphic>();
        Assert.That(aim.kind,Is.EqualTo(BrawlArcano.UI.ArcaneDialKind.Reticle));
        Assert.That(aim.rectTransform.anchoredPosition,Is.EqualTo(Vector2.zero));
        Assert.That(aim.rectTransform.rect.width,Is.LessThanOrEqualTo(18));
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator WoodlandRootStairsAndCrystalUsePhysicalDamageOwners(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("forest");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        float[] z={-11.17f,-12.03f,-13.65f};float[] y={.55f,.72f,ForestRootLayout.ApproachTop};
        for(int i=0;i<3;i++){
            Assert.That(s.Arena.TryFloor(.12f,z[i],s.Clock,out var h),Is.True);
            Assert.That(h,Is.EqualTo(y[i]).Within(.028f),$"Woodland tread {i}");
        }
        var gate=s.Arena.structures.Single(t=>t.spec.id=="forest_gate_l");
        Assert.That(gate.transform.position.y,Is.EqualTo(ForestRootLayout.ApproachTop-.035f).Within(.02f));
        var root=s.Arena.GetComponentsInChildren<ForestRootSurface>().First(r=>!r.owner.reinforced);
        var highest=root.intact.vertices.OrderByDescending(v=>v.y-(root.owner.TryHeight(v.x,v.z,out var floor)?floor:v.y)).First();
        Assert.That(root.owner.TryHeight(highest.x,highest.z,out var baseY),Is.True);
        Assert.That(s.Arena.TryFloor(highest.x,highest.z,s.Clock,out var rootY),Is.True);
        Assert.That(rootY-baseY,Is.GreaterThan(.10f),"Root is actual walkable geometry");
        var fire=s.catalog.Spell("fire");var owner=root.owner;
        s.Magic.DamageTerrain(owner,60,fire,s.Local,s.Clock,highest);yield return null;
        Assert.That(owner.DamageStage,Is.EqualTo(1));Assert.That(root.collision.sharedMesh,Is.SameAs(root.fractured));
        s.Magic.DamageTerrain(owner,70,fire,s.Local,s.Clock,highest);yield return null;
        Assert.That(owner.DamageStage,Is.EqualTo(2));Assert.That(root.collision.enabled||root.appearance.enabled,Is.False);
        s.Magic.DamageTerrain(owner,60,fire,s.Local,s.Clock,highest);yield return null;
        Assert.That(root.gameObject.activeInHierarchy,Is.False);
        Assert.That(s.Arena.TryFloor(highest.x,highest.z,s.Clock,out _),Is.False);
        owner.Restore();Physics.SyncTransforms();yield return null;
        Assert.That(root.collision.enabled&&root.appearance.enabled,Is.True);
        Assert.That(root.collision.sharedMesh,Is.SameAs(root.intact));
        var ward=s.Arena.structures.First(t=>t.spec.id=="forest_ward_l");Assert.That(ward.Hp,Is.EqualTo(40));
        s.Magic.DamageStructure(ward,ward.Hp+1,fire,s.Local,s.Clock);
        Assert.That(ward.IsAlive,Is.False);Assert.That(ward.collision.enabled,Is.False);
        ward.ApplyHp(ward.spec.hp,s.Clock,Color.clear);Assert.That(ward.collision.enabled,Is.True);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator SkyOuterTreadsAndWinchesFollowCanonicalFloorOffsets(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SelectArena("sky");
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        float[] at={1.75f,2.66f,4.10f},level={.17f,.335f,.50f};
        for(int k=0;k<4;k++){
            var dir=new Vector2(Mathf.Cos(k*Mathf.PI/2),Mathf.Sin(k*Mathf.PI/2));
            for(int i=0;i<3;i++){
                var local=dir*at[i];var world=dir*28+local;
                Assert.That(s.Arena.TryFloor(world.x,world.y,s.Clock,out var h),Is.True);
                Assert.That(h,Is.EqualTo(CitadelTerrain.HeightFor("sky",local.x,local.y)+level[i]).Within(.055f));
            }
        }
        var fragment=s.Arena.terraces.First(c=>c.name.StartsWith("Sky outer stair")&&!c.GetComponentInParent<TerrainTile>().reinforced);
        var tile=fragment.GetComponentInParent<TerrainTile>();
        var center=fragment.transform.TransformPoint(fragment.GetComponent<MeshFilter>().sharedMesh.vertices[0]);
        var fire=s.catalog.Spell("fire");
        Assert.That(s.Arena.TryFloor(center.x,center.z,s.Clock,out _),Is.True);
        s.Magic.DamageTerrain(tile,200,fire,s.Local,s.Clock,center);Physics.SyncTransforms();
        Assert.That(fragment.gameObject.activeInHierarchy,Is.False);Assert.That(s.Arena.TryFloor(center.x,center.z,s.Clock,out _),Is.False);
        tile.Restore();Physics.SyncTransforms();Assert.That(fragment.gameObject.activeInHierarchy,Is.True);
        var winch=s.Arena.GetComponentsInChildren<SkyWinchMotion>().First(w=>w.owner.IsAlive&&!w.anchor.reinforced);
        s.enabled=false;winch.carrier.Sample(0);winch.Refresh();var start=winch.wheel.localRotation;
        var end=winch.cable.GetPosition(winch.cable.positionCount-1);
        winch.carrier.Sample(3);Physics.SyncTransforms();winch.Refresh();
        Assert.That(Quaternion.Angle(start,winch.wheel.localRotation),Is.GreaterThan(10));
        Assert.That(Vector3.Distance(end,winch.cable.GetPosition(winch.cable.positionCount-1)),Is.GreaterThan(.50f));
        winch.anchor.Damage(200,s.Clock);winch.Refresh();Assert.That(winch.cable.enabled,Is.False);
        winch.anchor.Restore();winch.Refresh();Assert.That(winch.cable.enabled,Is.True);
        s.Magic.DamageStructure(winch.owner,winch.owner.Hp*.35f,fire,s.Local,s.Clock);winch.Refresh();
        Assert.That(winch.wheel.gameObject.activeInHierarchy||winch.cable.enabled,Is.False);
        Assert.That(winch.owner.collision.enabled,Is.True);
        winch.owner.ApplyHp(winch.owner.spec.hp,s.Clock,Color.clear);winch.Refresh();Assert.That(winch.wheel.gameObject.activeInHierarchy&&winch.cable.enabled,Is.True);
        s.enabled=true;s.BackToLobby();yield return null;
    }

    [UnityTest] public IEnumerator KeeperHudReflectsRealCooldownVitalsAndRitual(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        // The new physical lobby has an independent ritual engraving.
        // Validate the actual battle dials, never hidden menu Selectables.
        var dials=s.hud.GetComponentsInChildren<BrawlArcano.UI.ArcaneDialGraphic>(true).Where(x=>x.gameObject.activeInHierarchy).ToArray();
        var health=dials.Single(x=>x.name=="Vitality • engraved dial");var mana=dials.Single(x=>x.name=="Essence • engraved dial");
        Assert.That(dials.Count(x=>x.kind==BrawlArcano.UI.ArcaneDialKind.SlotMask),Is.EqualTo(8));
        Assert.That(s.hud.GetComponentsInChildren<UnityEngine.UI.Mask>(true).Length,Is.GreaterThanOrEqualTo(8));
        Assert.That(s.SelectSpellSlot(1),Is.True);var spell=s.SelectedSpell;
        Assert.That(s.Magic.TryCast(s.Local,spell,s.Local.transform.position+s.cameraRig.FlatForward*9,s.Clock),Is.True);
        s.Local.State.Hit(s.catalog.Spell("fire").spec,21,"review",s.Clock);s.Local.State.CreditKill(false);
        s.hud.Refresh(false);
        Assert.That(health.Value,Is.EqualTo(s.Local.State.Hp/s.catalog.player.maxHp).Within(.002f));
        Assert.That(mana.Value,Is.EqualTo(s.Local.State.Mana/s.catalog.player.maxMana).Within(.002f));
        Assert.That(dials.Count(x=>x.kind==BrawlArcano.UI.ArcaneDialKind.SlotRim&&x.Focused),Is.EqualTo(1));
        Assert.That(dials.Count(x=>x.kind==BrawlArcano.UI.ArcaneDialKind.RitualMark&&x.Focused),Is.EqualTo(1));
        var status=s.hud.GetComponentsInChildren<UnityEngine.UI.Text>(true).Single(t=>t.name=="Physical and elemental status");
        Assert.That(status.gameObject.activeSelf&&status.text.Contains("QUEIMANDO"),Is.True);
        Assert.That(s.hud.GetComponentsInChildren<UnityEngine.UI.Text>(true).Any(t=>t.name=="Cooldown seconds"&&t.gameObject.activeSelf),Is.True);
        s.BackToLobby();yield return null;
    }
    [UnityTest] public IEnumerator LocalViewmodelLayerMouseAndConfirmedGrip(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;
        s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var cam=s.cameraRig;var overlay=cam.WeaponCamera;var relic=cam.Relic;var view=cam.view;
        Assert.That(overlay,Is.Not.Null);Assert.That(overlay.GetUniversalAdditionalCameraData().renderType,Is.EqualTo(CameraRenderType.Overlay));
        Assert.That(overlay.GetUniversalAdditionalCameraData().clearDepth,Is.True);
        Assert.That(overlay.GetUniversalAdditionalCameraData().renderPostProcessing,Is.True);
        Assert.That(view.GetUniversalAdditionalCameraData().renderPostProcessing,Is.False);
        Assert.That(view.GetUniversalAdditionalCameraData().cameraStack.Count,Is.EqualTo(1));
        Assert.That(view.cullingMask&(1<<BrawlArcano.Player.ArcaneCamera.ViewmodelLayer),Is.Zero);
        Assert.That(overlay.cullingMask,Is.EqualTo(1<<BrawlArcano.Player.ArcaneCamera.ViewmodelLayer));
        Assert.That(cam.StaffMount.GetComponentsInChildren<Renderer>(true).All(r=>r.gameObject.layer==BrawlArcano.Player.ArcaneCamera.ViewmodelLayer),Is.True);
        Assert.That(cam.StaffMount.GetComponentsInChildren<Collider>(true),Is.Empty);
        Assert.That(relic.HasGrip&&relic.HasMechanism,Is.True);
        cam.LookState.Reset(359,0);cam.Look(new Vector2(20,10));cam.Present(.016f);
        Assert.That(cam.LookState.TargetYaw,Is.EqualTo(1.4f).Within(.03f));
        Assert.That(Mathf.Abs(LookDynamics.Delta(cam.LookState.Yaw,cam.LookState.TargetYaw)),Is.LessThan(2));
        Assert.That(Vector3.Dot(cam.FlatForward,new Vector3(view.transform.forward.x,0,view.transform.forward.z).normalized),Is.GreaterThan(.998f));
        var digit=cam.StaffMount.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="StaffFinger1");var before=digit.localRotation;
        var spell=s.catalog.Spell("fire");
        Assert.That(s.Magic.TryCast(s.Local,spell,s.Local.transform.position+cam.FlatForward*9,s.Clock),Is.True);
        cam.Present(.055f);relic.Sample(.055f);
        Assert.That(cam.Focus.Active&&cam.Focus.LastSpell=="fire",Is.True);
        Assert.That(cam.Focus.ParticleCount,Is.GreaterThan(0));
        Assert.That(cam.Focus.GetComponentsInChildren<Collider>(true),Is.Empty);
        Assert.That(cam.Pose.CastPulse,Is.GreaterThan(.6f));Assert.That(relic.Pulse,Is.GreaterThan(.6f));Assert.That(relic.GripWeight,Is.GreaterThan(.35f));
        Assert.That(Quaternion.Angle(before,digit.localRotation),Is.GreaterThan(.5f));
        Assert.That(Vector2.Distance(new Vector2(view.transform.position.x,view.transform.position.z),new Vector2(s.Local.transform.position.x,s.Local.transform.position.z)),Is.LessThan(.14f));
        cam.ResetLook();Assert.That(cam.Focus.Active,Is.False);Assert.That(cam.Focus.ParticleCount,Is.Zero);Assert.That(cam.Pose.CastPulse,Is.Zero);Assert.That(relic.GripWeight,Is.Zero);
        s.BackToLobby();yield return null;
        Assert.That(cam.WeaponCamera,Is.Null);
        Assert.That(s.hud.GrimoireVisible,Is.True);
        Assert.That(view.GetUniversalAdditionalCameraData().cameraStack,Is.EqualTo(new[]{s.hud.GrimoireCamera}));
        Assert.That(view.GetUniversalAdditionalCameraData().renderPostProcessing,Is.False);
        Assert.That(s.hud.GrimoireCamera.GetUniversalAdditionalCameraData().renderPostProcessing,Is.True);
    }
    [UnityTest] public IEnumerator AdaptedFamiliarGaitCastStaffAndConnectedRagdoll(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();
        s.ReviewControlled=true;s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);yield return new WaitForFixedUpdate();
        var a=s.Actors[2];var p=new Vector3(12.15f,0,8.35f);
        Assert.That(s.Arena.TryFloor(p.x,p.z,s.Clock,out var y),Is.True);p.y=y+.06f;
        a.Respawn(p);a.transform.rotation=Quaternion.LookRotation(new Vector3(.65f,0,.76f));
        for(int i=0;i<5;i++){yield return new WaitForFixedUpdate();a.Step(Vector3.zero,false,false,Time.fixedDeltaTime,s.Clock,1,1,s.Arena);}
        var hip=a.visual.GetComponentsInChildren<Transform>().First(t=>t.name=="HipL");var rest=hip.localRotation;
        var start=a.transform.position;
        float peakGaitAngle=0;for(int i=0;i<18;i++){yield return new WaitForFixedUpdate();a.Step(a.transform.forward,false,false,Time.fixedDeltaTime,s.Clock,1,1,s.Arena);a.pose.Sample(Time.fixedDeltaTime);peakGaitAngle=Mathf.Max(peakGaitAngle,Quaternion.Angle(rest,hip.localRotation));}
        Assert.That(Vector3.Distance(start,a.transform.position),Is.GreaterThan(.5f));Assert.That(a.pose.Gait,Is.GreaterThan(.25f));
        Assert.That(peakGaitAngle,Is.GreaterThan(2));
        Assert.That(a.staffRelic.HasMechanism,Is.True);Assert.That(s.cameraRig.Relic.HasMechanism,Is.True);
        var staffRenderers=a.staffRelic.GetComponentsInChildren<Renderer>();
        var bounds=staffRenderers[0].bounds;foreach(var r in staffRenderers)bounds.Encapsulate(r.bounds);
        Assert.That(bounds.size.magnitude,Is.InRange(.85f,1.85f),"World staff must be an artefact, not a 100-metre FBX mount");
        var skin=a.visual.GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.That(skin.bounds.size.y,Is.InRange(1.0f,3.0f),"Skin bounds in world metres");
        var orbit=a.staffRelic.GetComponentsInChildren<Transform>().Single(t=>t.name=="StaffOrbitA");var angle=orbit.localRotation;
        var spell=s.catalog.Spell(a.Loadout[0]);
        Assert.That(s.Magic.TryCast(a,spell,a.transform.position+a.transform.forward*7,s.Clock),Is.True);
        Assert.That(a.staffRelic.Pulse,Is.GreaterThan(.9f));a.staffRelic.Sample(.16f);
        Assert.That(Quaternion.Angle(angle,orbit.localRotation),Is.GreaterThan(10));Assert.That(a.pose.CastWeight,Is.GreaterThan(.1f));
        var gem=staffRenderers.First(r=>r.sharedMaterials.Any(m=>m&&m.name=="StaffCrystal"));
        var mi=System.Array.FindIndex(gem.sharedMaterials,m=>m&&m.name=="StaffCrystal");var block=new MaterialPropertyBlock();gem.GetPropertyBlock(block,mi);
        Assert.That(gem.sharedMaterials[mi].shader.name,Is.EqualTo("BrawlArcano/StaffGem"));
        Assert.That(Vector4.Distance(a.staffRelic.ElementColor,spell.Color),Is.LessThan(.015f));
        Assert.That(block.GetColor("_EmissionColor").maxColorComponent,Is.GreaterThan(.15f));
        var cam=s.cameraRig;cam.Present(.033f);
        Assert.That(cam.transform.position.y-s.Local.transform.position.y,Is.InRange(1.40f,1.84f));
        a.Impulse(-a.transform.forward*4+Vector3.up*3,s.Clock,false);a.State.Eliminate();
        yield return new WaitForFixedUpdate();yield return null;
        Assert.That(a.DeathPresented,Is.True);
        var rag=GameObject.Find("Familiar • ragdoll");Assert.That(rag,Is.Not.Null);
        Assert.That(rag.GetComponentsInChildren<Rigidbody>().Length,Is.EqualTo(10));
        var joints=rag.GetComponentsInChildren<CharacterJoint>();Assert.That(joints.Length,Is.EqualTo(9));
        Assert.That(joints.All(j=>j.connectedBody&&j.gameObject.layer==2),Is.True);
        Assert.That(joints.Where(j=>j.name=="HipL"||j.name=="HipR").All(j=>j.connectedBody.name=="Torso"),Is.True);
        for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();
        Assert.That(rag.GetComponentsInChildren<Rigidbody>().All(b=>float.IsFinite(b.position.x)&&float.IsFinite(b.position.y)&&float.IsFinite(b.position.z)),Is.True);
        s.BackToLobby();yield return null;Assert.That(BrawlArcano.Player.FamiliarRagdoll.ActiveCount,Is.Zero);
    }
}
