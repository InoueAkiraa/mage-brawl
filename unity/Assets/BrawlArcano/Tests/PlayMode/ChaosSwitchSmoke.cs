using System.Collections;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using BrawlArcano.Magic;
using BrawlArcano.Player;
using BrawlArcano.VFX;
using BrawlArcano.UI;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class ChaosSwitchSmoke {
    const string EventId=ChaosCombat.EventId;
    static int SeedFor(bool blade){
        for(int seed=1;seed<=128;seed++){
            var schedule=new LiveEventSchedule("island",seed,chaos:true);
            if(schedule.TryStart(EventId,0,180,false)&&((schedule.Current(0).Seed&1u)!=0)==blade)return seed;
        }
        Assert.Fail("Both seeded virtual starting choices must be reachable");return -1;
    }
    static void PlaceOpponent(TrainingSession s,ArcaneActor opponent){
        // Clear real standing volumes on the native Cidadela, not bypassed
        // hit authority. Both variants can reach the same close game target.
        foreach(var tile in s.Arena.terrain.Where(t=>t.Alive)){
            var center=tile.WorldCenter;
            foreach(var direction in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down}){
                var a=center-direction*.85f;var b=center+direction*.85f;
                if(!s.Arena.TryFloor(a.x,a.y,s.Clock,out var y0)||!s.Arena.TryFloor(b.x,b.y,s.Clock,out var y1)||Mathf.Abs(y0-y1)>.22f)continue;
                var p=new Vector3(a.x,y0+.15f,a.y);var q=new Vector3(b.x,y1+.15f,b.y);
                if(Physics.OverlapSphere(p+Vector3.up*.9f,.57f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Length!=0||
                    Physics.OverlapSphere(q+Vector3.up*.9f,.57f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Length!=0)continue;
                if(s.Magic.Covered(p+Vector3.up,q+Vector3.up))continue;
                s.Local.Respawn(p);opponent.Respawn(q);Physics.SyncTransforms();
                s.cameraRig.LookAt(opponent.Center);s.cameraRig.Present(.033f);return;
            }
        }
        Assert.Fail("Need two actual unobstructed volumes on Cidadela");
    }
    static float Cost(bool blade)=>blade?ChaosCombat.BladeCharge:ChaosCombat.PulseCharge;
    static float Damage(bool blade)=>blade?ChaosCombat.BladeDamage:ChaosCombat.PulseDamage;
    static string Id(bool blade)=>blade?ChaosCombat.BladeId:ChaosCombat.PulseId;
    static StaffGesture Gesture(bool blade)=>blade?StaffGesture.BladeArc:StaffGesture.EnergyPulse;
    static string Name(bool blade)=>FestivalRelicMesh.ChaosName(blade?FestivalRelicMesh.ChaosLightBladeId:FestivalRelicMesh.ChaosProjectorId);
    static void AssertChoice(TrainingSession s,bool blade){
        Assert.That(s.ChaosBladeSelected,Is.EqualTo(blade));
        Assert.That(s.Local.staffRelic.FestivalArtifact,Is.EqualTo(Name(blade)));
        Assert.That(s.cameraRig.Relic.FestivalArtifact,Is.EqualTo(Name(blade)));
        Assert.That(s.ChaosEquipmentName,Is.EqualTo(Name(blade)));
        Assert.That(s.Local.staffRelic.Presentation,Is.EqualTo(blade?ArtifactPresentation.Blade:ArtifactPresentation.Emitter));
        Assert.That(s.cameraRig.Relic.Presentation,Is.EqualTo(blade?ArtifactPresentation.Blade:ArtifactPresentation.Emitter));
        var world=s.Local.staffRelic.OpticalEmitterAnchor;var view=s.cameraRig.Relic.OpticalEmitterAnchor;
        if(blade){Assert.That(world,Is.Null);Assert.That(view,Is.Null);}
        else{Assert.That(world,Is.Not.Null);Assert.That(view,Is.Not.Null);}
    }
    static void AssertHud(TrainingSession s,bool equipment,string eventPhase){
        s.hud.Refresh(false);
        var labels=s.hud.GetComponentsInChildren<Text>(true);
        var selected=labels.Single(x=>x.name=="Selected spell");
        var metadata=labels.Single(x=>x.name=="Selected spell state");
        var ribbon=s.hud.GetComponentsInChildren<ArcaneDialGraphic>(true).Single(x=>x.kind==ArcaneDialKind.ChargeRibbon);
        Assert.That(ribbon.gameObject.activeInHierarchy,Is.EqualTo(equipment),"the real charge instrument is exclusive to the equipment anomaly");
        for(int i=1;i<=8;i++){
            var slot=s.hud.GetComponentsInChildren<RectTransform>(true).Single(x=>x.name=="Grimoire seal "+i);
            Assert.That(slot.gameObject.activeInHierarchy,Is.EqualTo(!equipment),"no obsolete spell/charge UI during the temporary action");
        }
        if(equipment){
            Assert.That(selected.text,Is.EqualTo(s.ChaosEquipmentName));
            Assert.That(metadata.text,Does.Contain($"CARGA {Mathf.FloorToInt(s.ChaosCharge)}/100"));
            Assert.That(ribbon.Value,Is.EqualTo(s.ChaosCharge*.01f).Within(.002f));
            if(s.ChaosAttackRemaining>.01f&&s.Local.State.Stun<=0)Assert.That(metadata.text,Does.Contain("RECARGA"));
        }else Assert.That(selected.text,Is.EqualTo(s.SelectedSpell.spec.name));
        var eventTitle=labels.Single(x=>x.name=="World event title");
        var phase=labels.Single(x=>x.name=="World event phase");
        Assert.That(eventTitle.gameObject.activeInHierarchy,Is.EqualTo(eventPhase!=null));
        if(eventPhase!=null){Assert.That(phase.text,Does.StartWith(eventPhase));Assert.That(eventTitle.text,Is.EqualTo(s.LiveEvent.Spec.Title));}
    }
    static void AssertEmission(TrainingSession s,bool blade){
        if(blade)return;
        s.cameraRig.Present(.033f);s.effects.RefreshChaosOpticalPresentation();
        Assert.That(s.effects.HasChaosEmission,Is.True);
        Assert.That(s.effects.HasChaosLocalConnector,Is.True);
        Assert.That(s.effects.HasChaosOpticalPacket,Is.True);
        Assert.That(Vector3.Distance(s.effects.LastChaosWorldOrigin,s.Local.staffRelic.OpticalEmitterAnchor.position),Is.LessThan(.003f));
        Assert.That(Vector3.Distance(s.effects.LastChaosLocalOrigin,s.cameraRig.Relic.OpticalEmitterAnchor.position),Is.LessThan(.003f));
        Assert.That(Vector3.Distance(s.effects.LastChaosPacketPosition,Vector3.Lerp(s.effects.LastChaosWorldOrigin,s.effects.LastChaosContact,s.effects.LastChaosPacketProgress)),Is.LessThan(.003f));
        Assert.That(s.effects.ChaosFullWorldLinkVisible,Is.False,"do not draw a phantom branch from the hidden local body");
        if(s.effects.HasChaosLocalTail)
            Assert.That(Vector3.Distance(s.effects.LastChaosLocalTailOrigin,s.effects.LastChaosWorldJoin),Is.LessThan(.003f));
        var overlay=s.cameraRig.WeaponCamera;
        try{
            // A spectator/world view still uses the actual world model
            // outlet, not the first-person cosmetic connection.
            overlay.enabled=false;s.effects.RefreshChaosOpticalPresentation();
            Assert.That(s.effects.ChaosFullWorldLinkVisible,Is.True);
            Assert.That(s.effects.HasChaosLocalConnector,Is.False);
            Assert.That(Vector3.Distance(s.effects.LastChaosWorldOrigin,s.Local.staffRelic.OpticalEmitterAnchor.position),Is.LessThan(.003f));
        }finally{overlay.enabled=true;s.effects.RefreshChaosOpticalPresentation();}
        Assert.That(s.effects.HasChaosLocalConnector,Is.True);
    }
    [UnityTest] public IEnumerator SwitchingUsesOneSharedChargeAndRecoveryAndRestoresNormalSelection(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SetChaosEnabled(true);
        var def=LiveEventCatalog.Find(EventId);Assert.That(def,Is.Not.Null);
        foreach(bool initialBlade in new[]{false,true}){
            s.Begin(GameData.Elements,"meteorfall",SeedFor(initialBlade));yield return new WaitForFixedUpdate();s.enabled=false;
            var local=s.Local;var target=s.Actors[1];PlaceOpponent(s,target);
            Assert.That(s.SelectSpellSlot(3),Is.True);int originalSlot=s.Selected;var originalSpell=s.SelectedSpell;
            var originalLoadout=local.Loadout.ToArray();int worldRenderers=local.staffRelic.GetComponentsInChildren<Renderer>(true).Length;
            int opticalRenderers=s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length;
            // A real canonical cast creates a NONZERO original cooldown,
            // proving the event's independent bank never overwrites it.
            var ordinary=s.catalog.Spell(local.Loadout[0]);
            Assert.That(s.Magic.TryCast(local,ordinary,local.Center+Vector3.up*4,s.Clock),Is.True);
            float mana=local.State.Mana,normalCooldown=local.State.Remaining(ordinary.spec.id,s.Clock),normalRecovery=local.State.Recovery(s.Clock);
            Assert.That(normalCooldown,Is.GreaterThan(0));
            Assert.That(s.TryChaosSelectForReview(!initialBlade),Is.False);
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True);
            float start=s.LiveEvent.Start,active=start+def.Warning+.7f;
            s.SampleLiveEventForReview(start+def.Warning*.8f);AssertHud(s,false,"AVISO");
            Assert.That(s.TryChaosSelectForReview(!initialBlade),Is.False,"selection not available during warning");
            s.SampleLiveEventForReview(active);AssertChoice(s,initialBlade);AssertHud(s,true,"EVENTO ATIVO");
            Assert.That(s.ChaosCharge,Is.EqualTo(ChaosCombat.Capacity).Within(.001f));
            var otherNames=s.Actors.Skip(1).Select(a=>a.staffRelic.FestivalArtifact).ToArray();
            string impact="";s.Magic.ImpactConfirmed+=(a,point,id)=>{if(a==local)impact=id;};
            float hp=target.State.Hp;Assert.That(s.TryChaosAttackForReview(target.Center),Is.True);
            Assert.That(target.State.Hp,Is.EqualTo(hp-Damage(initialBlade)).Within(.001f));Assert.That(impact,Is.EqualTo(Id(initialBlade)));
            Assert.That(s.cameraRig.Gesture,Is.EqualTo(Gesture(initialBlade)));AssertEmission(s,initialBlade);AssertHud(s,true,"EVENTO ATIVO");
            float spent=s.ChaosCharge,originalWait=s.ChaosAttackRemaining;
            Assert.That(spent,Is.EqualTo(ChaosCombat.Capacity-Cost(initialBlade)).Within(.001f));
            Assert.That(originalWait,Is.GreaterThan(ChaosCombat.SelectionDelay));
            Assert.That(s.cameraRig.TryInspectArtifact(),Is.True);
            Assert.That(s.TryChaosSelectForReview(!initialBlade),Is.True,"select opposite virtual tool even during prior attack recovery");
            AssertChoice(s,!initialBlade);AssertHud(s,true,"EVENTO ATIVO");Assert.That(s.cameraRig.Inspecting,Is.False,"switch cancels obsolete inspection");
            Assert.That(s.ChaosCharge,Is.EqualTo(spent).Within(.001f),"selection cannot refill or spend the shared charge");
            Assert.That(s.ChaosAttackRemaining,Is.GreaterThanOrEqualTo(originalWait-.001f),"selection never shortens an earlier action cooldown");
            Assert.That(s.TryChaosSelectForReview(!initialBlade),Is.False,"same choice is a no-op");
            Assert.That(s.TryChaosSelectForReview(initialBlade),Is.False,"immediate select latch prevents toggling exploit");
            Assert.That(s.TryChaosAttackForReview(target.Center),Is.False);
            Assert.That(s.Actors.Skip(1).Select(a=>a.staffRelic.FestivalArtifact).ToArray(),Is.EqualTo(otherNames),"switch is actor-owned, not a global remap");
            s.SampleLiveEventForReview(active+originalWait-.055f);
            Assert.That(s.TryChaosAttackForReview(target.Center),Is.False,"opposite equipment cannot fire before initial recovery");
            s.SampleLiveEventForReview(active+originalWait+.06f);
            float chargeBefore=s.ChaosCharge;hp=target.State.Hp;impact="";
            Assert.That(s.TryChaosAttackForReview(target.Center),Is.True);
            Assert.That(target.State.Hp,Is.EqualTo(hp-Damage(!initialBlade)).Within(.001f));
            Assert.That(impact,Is.EqualTo(Id(!initialBlade)),"authority now resolves selected counterpart, not seed parity");
            Assert.That(s.cameraRig.Gesture,Is.EqualTo(Gesture(!initialBlade)));AssertEmission(s,!initialBlade);AssertHud(s,true,"EVENTO ATIVO");
            Assert.That(s.ChaosCharge,Is.EqualTo(chargeBefore-Cost(!initialBlade)).Within(.001f));

            // Switching when otherwise ready introduces the short common
            // action delay too. It is not a second attack cooldown/resource.
            float readyAt=active+originalWait+.06f+s.ChaosAttackRemaining+2f;
            s.SampleLiveEventForReview(readyAt);Assert.That(s.ChaosAttackRemaining,Is.LessThan(.001f));
            float preSelect=s.ChaosCharge;
            Assert.That(s.TryChaosSelectForReview(initialBlade),Is.True);AssertChoice(s,initialBlade);
            Assert.That(s.ChaosCharge,Is.EqualTo(preSelect).Within(.001f));
            Assert.That(s.ChaosAttackRemaining,Is.GreaterThan(ChaosCombat.SelectionDelay-.002f));
            Assert.That(s.TryChaosAttackForReview(target.Center),Is.False);
            s.SampleLiveEventForReview(readyAt+ChaosCombat.SelectionDelay+.04f);
            Assert.That(s.TryChaosAttackForReview(target.Center),Is.True);Assert.That(s.cameraRig.Gesture,Is.EqualTo(Gesture(initialBlade)));AssertEmission(s,initialBlade);

            Assert.That(local.State.Mana,Is.EqualTo(mana));
            Assert.That(local.State.Remaining(ordinary.spec.id,s.Clock),Is.EqualTo(normalCooldown).Within(.001f));
            Assert.That(local.State.Recovery(s.Clock),Is.EqualTo(normalRecovery).Within(.001f));
            Assert.That(local.Loadout,Is.EqualTo(originalLoadout));Assert.That(s.Selected,Is.EqualTo(originalSlot));Assert.That(s.SelectedSpell,Is.SameAs(originalSpell));
            // Leave the selection set to the non-seeded tool again so
            // restoration cannot accidentally pass on the initial mapping.
            s.SampleLiveEventForReview(readyAt+ChaosCombat.SelectionDelay+.4f);
            Assert.That(s.TryChaosSelectForReview(!initialBlade),Is.True);
            float retainedHp=target.State.Hp;
            s.SampleLiveEventForReview(start+def.Warning+def.Duration+.3f);AssertHud(s,false,"RETORNO");
            Assert.That(s.TryChaosSelectForReview(initialBlade),Is.False);
            s.SampleLiveEventForReview(start+def.Total+.1f);yield return null;AssertHud(s,false,null);
            Assert.That(s.ChaosActive,Is.False);Assert.That(s.Local.staffRelic.FestivalArtifact,Is.Empty);Assert.That(s.cameraRig.Relic.FestivalArtifact,Is.Empty);
            Assert.That(local.staffRelic.OpticalEmitterAnchor,Is.Null);Assert.That(s.cameraRig.Relic.OpticalEmitterAnchor,Is.Null);
            Assert.That(s.effects.HasChaosEmission,Is.False);Assert.That(s.effects.HasChaosOpticalPacket,Is.False);Assert.That(s.effects.HasChaosLocalConnector,Is.False);
            Assert.That(s.cameraRig.Inspecting,Is.False);
            Assert.That(local.staffRelic.GetComponentsInChildren<Renderer>(true).Length,Is.EqualTo(worldRenderers));
            Assert.That(s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length,Is.EqualTo(opticalRenderers));
            Assert.That(local.State.Mana,Is.EqualTo(mana));
            Assert.That(local.State.Remaining(ordinary.spec.id,s.Clock),Is.EqualTo(normalCooldown).Within(.001f));
            Assert.That(s.Selected,Is.EqualTo(originalSlot));Assert.That(s.SelectedSpell,Is.SameAs(originalSpell));
            Assert.That(target.State.Hp,Is.EqualTo(retainedHp),"restoration never heals the accepted contacts");

            // Fresh event owns fresh seeded selection/bank; no previously
            // chosen optic, select latch or resource leaks into it.
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True);
            bool newSeedChoice=((s.LiveEvent.Seed+(uint)local.Slot)&1u)!=0;
            s.SampleLiveEventForReview(s.LiveEvent.Start+def.Warning+.7f);
            AssertChoice(s,newSeedChoice);Assert.That(s.ChaosCharge,Is.EqualTo(ChaosCombat.Capacity).Within(.001f));
            Assert.That(s.ChaosAttackRemaining,Is.LessThan(.001f));
            s.BackToLobby();s.enabled=true;yield return null;
        }
        s.SetChaosEnabled(false);
    }

    [UnityTest] public IEnumerator OpticalPresentationCanJoinAVisibleWorldContinuation(){
        yield return SceneManager.LoadSceneAsync("Training");yield return null;
        var s=Object.FindAnyObjectByType<TrainingSession>();s.ReviewControlled=true;s.SetChaosEnabled(true);
        var def=LiveEventCatalog.Find(EventId);
        s.Begin(GameData.Elements,"meteorfall",SeedFor(false));yield return new WaitForFixedUpdate();
        s.enabled=false;
        try{
            Assert.That(s.TryReviewLiveEvent(EventId),Is.True);
            s.SampleLiveEventForReview(s.LiveEvent.Start+def.Warning+.7f);
            AssertChoice(s,false);
            var rig=s.cameraRig;rig.Present(.033f);
            var state=s.Local.State;float hp=state.Hp,mana=state.Mana,charge=s.ChaosCharge;
            Vector3 end=Vector3.zero;bool found=false;
            // Presentation-only diagnostic points in the virtual world.
            // No contact, damage, aim or gameplay rules are resolved here.
            // Near real-contact cases have already been tested above; cover
            // the world-tail branch using actual camera and model geometry.
            foreach(float z in new[]{5f,9f,14f}){
                if(found)break;
                for(int y=1;y<=9&&!found;y++)for(int x=1;x<=9&&!found;x++){
                    s.effects.ClearChaosAttacks();
                    end=rig.view.ViewportToWorldPoint(new Vector3(x*.1f,y*.1f,z));
                    var marker=s.Local.staffRelic.OpticalEmitterAnchor;
                    s.effects.ChaosAttack(marker.position,(end-marker.position).normalized,end,false,false,s.Local.staffRelic,rig);
                    s.effects.RefreshChaosOpticalPresentation();
                    found=s.effects.HasChaosLocalTail;
                }
            }
            Assert.That(found,Is.True,"At least one on-screen virtual endpoint must admit the world-tail presentation");
            Assert.That(s.effects.HasChaosLocalConnector,Is.True);
            Assert.That(s.effects.ChaosFullWorldLinkVisible,Is.False);
            float t=s.effects.LastChaosWorldJoinProgress;
            Assert.That(t,Is.GreaterThan(0).And.LessThan(1));
            var worldJoin=Vector3.Lerp(s.effects.LastChaosWorldOrigin,end,t);
            Assert.That(Vector3.Distance(s.effects.LastChaosLocalTailOrigin,worldJoin),Is.LessThan(.003f));
            Assert.That(Vector3.Distance(s.effects.LastChaosContact,end),Is.LessThan(.003f));
            Assert.That(Vector3.Distance(s.effects.LastChaosLocalOrigin,rig.Relic.OpticalEmitterAnchor.position),Is.LessThan(.003f));
            var fp=rig.WeaponCamera.WorldToViewportPoint(s.effects.LastChaosLocalConnectorEnd);
            var wp=rig.view.WorldToViewportPoint(worldJoin);
            Assert.That(Vector2.Distance(new Vector2(fp.x,fp.y),new Vector2(wp.x,wp.y)),Is.LessThan(.003f));
            Assert.That(s.effects.HasChaosLocalPacket,Is.True);
            Assert.That(s.effects.HasChaosOpticalPacket,Is.True);
            Assert.That(s.effects.LastChaosPacketProgress,Is.LessThan(t));
            Assert.That(state.Hp,Is.EqualTo(hp));Assert.That(state.Mana,Is.EqualTo(mana));Assert.That(s.ChaosCharge,Is.EqualTo(charge));
        }finally{
            s.effects.ClearChaosAttacks();s.BackToLobby();s.enabled=true;s.SetChaosEnabled(false);
        }
        yield return null;
        Assert.That(s.effects.HasChaosEmission,Is.False);
        Assert.That(s.effects.HasChaosLocalTail,Is.False);
        Assert.That(s.effects.HasChaosLocalPacket,Is.False);
    }
}
