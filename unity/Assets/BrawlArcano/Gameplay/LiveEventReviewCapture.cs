using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Player;
using BrawlArcano.VFX;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.Gameplay {
    /// <summary>Native, phase-controlled review of the very same event
    /// director used by the match. No offline compositing. Frame timing
    /// is real wall time while the review controls simulation timestamps.</summary>
    public static class LiveEventReviewCapture {
        [Serializable] sealed class Phase {
            public string phase,screenshot;public float elapsed,intensity,gravity,friction;
            public int objects,uniqueTriangles,festivalRelics,carnivalHats,carnivalCharms;public Vector4 cloud,gust,eventSky;
            public float districtDisplacement,crownAlignment,volcanicPulse;
            public string firstPersonArtifact;public string[] worldArtifacts;
        }
        [Serializable] sealed class ArtifactShot {public string artifact,screenshot;}
        [Serializable] sealed class OpticalSample {
            public bool emitterExpected,worldOwned,localOwned,hasEmission,hasLocalConnector,hasPacket,finiteEndpoints,passed,fullWorldLinkVisible,hasLocalTail,hasLocalPacket,clippedLinkPassed;
            public Vector3 worldAnchorTransform,localAnchorTransform,worldOrigin,worldRecordedAnchor,localOrigin,localRecordedAnchor,
                contact,confirmedContact,localConnectorEnd,packetPosition,worldJoin,localTailOrigin,visiblePacketPosition;
            public float worldError,localError,contactError,packetProgress,packetError,worldJoinProgress,worldJoinError,tailJoinError,viewportJoinError,visiblePacketError;
        }
        [Serializable] sealed class OpticalProof {
            public OpticalSample first,second;public bool passed;public float localAnchorTravel,localConnectorTravel;
        }
        [Serializable] sealed class Report {
            public string mode,arena,eventId,renderer,device,screenshot,quality;public int width,height,frames,matchSeed,collidersBefore,collidersAfter;
            public float medianMs,p90Ms,p99Ms,baselineMs;public bool restored;
            public Phase[] phases;public NativeProfile.Report beforePerformance,performance;
            public bool inspectionStarted;public float inspectionDisplacement;public string inspectionScreenshot;
            public ArtifactShot[] artifactScreenshots;
            public OpticalProof opticalAnchorProof,switchOpticalAnchorProof;public bool opticalCleanup;
            // Optional global Chaos review: real attack acceptance, pose and
            // target damage are separate from the normal event lifecycle.
            public string chaosProfile,attackScreenshot,attackGesture,restoredCastScreenshot;
            public bool attackStarted,attackCancelledInspection,preAttackRejected,warningAttackRejected,postAttackRejected,
                chaosAssignmentCorrect,loadoutRestored,castRestored,damagePreserved,impactConfirmed,attackEffectPresent,cooldownRestored;
            public float attackDisplacement,attackRotation,attackDamage,attackTargetHpBefore,attackTargetHpAfter,
                attackManaBefore,attackManaAfter,attackChargeBefore,attackChargeAfter;
            public string switchProfile,switchScreenshot,switchInspectScreenshot,switchAttackScreenshot,switchAttackGesture;
            public bool preSelectRejected,warningSelectRejected,postSelectRejected,switchAccepted,switchMeshChanged,switchChargePreserved,
                switchReadinessPreserved,switchCooldownBlocked,switchLatchBlocked,switchInspectStarted,switchAttackStarted,
                switchAttackCancelledInspection,switchImpactConfirmed,switchAttackEffectPresent;
            public float switchChargeBefore,switchChargeAfter,switchReadyBefore,switchReadyAfter,switchInspectDisplacement,
                switchAttackDamage,switchAttackHpBefore,switchAttackHpAfter,switchAttackManaBefore,switchAttackManaAfter,
                switchAttackChargeBefore,switchAttackChargeAfter,switchAttackDisplacement,switchAttackRotation;
        }
        static string Other(string path,string suffix)=>Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+suffix+".png");
        static IEnumerator Save(string path){
            if(File.Exists(path))File.Delete(path);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&(!File.Exists(path)||new FileInfo(path).Length<1024);i++)yield return null;
            if(!File.Exists(path)||new FileInfo(path).Length<1024)throw new IOException("Native event capture missing: "+path);
        }
        static Phase Snapshot(TrainingSession s,string phase,string file,Dictionary<Transform,(Vector3 position,Quaternion rotation,Vector3 scale)> districts){
            var f=s.LiveEvent;
            float displacement=0;foreach(var d in districts)if(d.Key)displacement=Mathf.Max(displacement,Vector3.Distance(d.Key.localPosition,d.Value.position));
            var artifacts=s.Actors.Select(a=>a.staffRelic?a.staffRelic.FestivalArtifact:"").ToArray();
            var fp=s.cameraRig.Relic?s.cameraRig.Relic.FestivalArtifact:"";
            float alignment=s.Arena.GetComponentsInChildren<CrownAmbience>(true).Select(c=>c.EventAlignment).DefaultIfEmpty(0).Max();
            return new Phase{phase=phase,screenshot=Path.GetFileName(file),elapsed=f.Elapsed,intensity=f.Intensity,
                gravity=s.MatchGravity,friction=s.LiveEvents.Friction,objects=s.LiveEvents.VisibleObjects,uniqueTriangles=s.LiveEvents.MeshTriangles,
                cloud=Shader.GetGlobalVector("_ArcaneLiveCloud"),gust=Shader.GetGlobalVector("_ArcaneSkyGust"),eventSky=Shader.GetGlobalVector("_ArcaneEventSky"),
                districtDisplacement=displacement,crownAlignment=alignment,volcanicPulse=Shader.GetGlobalFloat("_ArcaneVolcanicPulse"),firstPersonArtifact=fp,worldArtifacts=artifacts,
                festivalRelics=artifacts.Count(n=>!string.IsNullOrEmpty(n))+(string.IsNullOrEmpty(fp)?0:1),
                carnivalHats=s.Arena.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith(ForestLiveEventVisual.HatPrefix)),
                carnivalCharms=s.Arena.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith(ForestLiveEventVisual.CharmPrefix))};
        }
        static float P(List<float> f,float p){f.Sort();return f[Mathf.Clamp(Mathf.CeilToInt(f.Count*p)-1,0,f.Count-1)];}
        static bool Standable(TrainingSession s,Vector3 candidate,out Vector3 feet){
            feet=candidate;
            if(!s.Arena.TryFloor(candidate.x,candidate.z,s.Clock,out var y))return false;
            feet.y=y+.16f;
            var p=feet; // do not capture the out parameter in query lambdas
            if(s.Arena.Spec.hazards!=null&&s.Arena.Spec.hazards.Any(h=>Vector2.Distance(new Vector2(h.x,h.z),new Vector2(p.x,p.z))<h.r+.62f))return false;
            if(s.Arena.structures.Any(st=>st.IsAlive&&ArenaMath.SurfaceDistance(st.spec,p.x,p.z)<.68f))return false;
            // Review fixtures go on existing floor, never on a cover collider.
            // Other two actors remain at their actual spawn positions.
            if(s.Actors.Skip(2).Any(a=>Vector3.Distance(a.transform.position,p)<1.25f))return false;
            return !Physics.OverlapCapsule(feet+Vector3.up*.48f,feet+Vector3.up*1.28f,.42f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Any(c=>c&&!c.GetComponentInParent<ArcaneActor>());
        }
        static bool TryClearChaosPair(TrainingSession s,Vector3 preferred,Vector3 lookTarget,out Vector3 localFeet,out Vector3 targetFeet){
            localFeet=targetFeet=Vector3.zero;
            var candidates=new List<Vector3>{preferred};
            for(int i=0;i<s.Arena.Spec.spawns.Length;i++){
                var spawn=s.Arena.Spawn(i);candidates.Add(spawn);
                for(int j=0;j<8;j++){
                    float a=j*Mathf.PI/4;candidates.Add(spawn+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.4f);
                }
            }
            foreach(var candidate in candidates){
                if(!Standable(s,candidate,out var a))continue;
                var heading=lookTarget-a;heading.y=0;
                if(heading.sqrMagnitude<.001f)heading=Vector3.forward;else heading.Normalize();
                for(int i=0;i<16;i++){
                    var d=Quaternion.Euler(0,(i==0?0:((i+1)/2)*22.5f*(i%2==1?1:-1)),0)*heading;
                    if(!Standable(s,a+d*1.9f,out var b)||Mathf.Abs(a.y-b.y)>.28f)continue;
                    var origin=a+Vector3.up*1.0f;var delta=b+Vector3.up*1.0f-origin;
                    if(Physics.SphereCastAll(origin,.30f,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                        .Any(hit=>hit.collider&&!hit.collider.GetComponentInParent<ArcaneActor>()))continue;
                    localFeet=a;targetFeet=b;return true;
                }
            }
            return false;
        }
        static int ChaosMatchSeed(string arena,int variant){
            // Sample the same schedule and PRNG as the authority; choose a
            // seed, never replace the actual event seed or assign a mesh by hand.
            for(int seed=400;seed<600;seed++){
                var probe=new LiveEventSchedule(arena,seed,chaos:true);
                if(probe.TryStart("chaos_relics",0,180,false)&&(probe.Current(0).Seed&1u)==(uint)variant)return seed;
            }
            return -1;
        }
        static bool EmitterMeshOwnsAnchor(StaffRelic relic,Transform anchor){
            if(!relic||!anchor||!anchor.gameObject.activeInHierarchy||!anchor.IsChildOf(relic.transform))return false;
            var housing=anchor.GetComponentInParent<MeshFilter>();
            string meshName=FestivalRelicMesh.ChaosName(FestivalRelicMesh.ChaosProjectorId);
            return housing&&housing.sharedMesh&&housing.sharedMesh.name==meshName&&housing.gameObject.activeInHierarchy
                &&housing.GetComponent<Renderer>()&&housing.GetComponent<Renderer>().enabled;
        }
        static bool FiniteOptical(Vector3 p)=>GameData.Finite(p.x)&&GameData.Finite(p.y)&&GameData.Finite(p.z);
        static OpticalSample Optical(TrainingSession s,bool emitter,Vector3 confirmedContact){
            var world=s.Local.staffRelic.OpticalEmitterAnchor;var local=s.cameraRig.Relic.OpticalEmitterAnchor;
            var result=new OpticalSample{emitterExpected=emitter,confirmedContact=confirmedContact};
            if(!emitter){result.passed=!world&&!local;return result;}
            s.effects.RefreshChaosOpticalPresentation();
            result.worldOwned=EmitterMeshOwnsAnchor(s.Local.staffRelic,world);
            result.localOwned=EmitterMeshOwnsAnchor(s.cameraRig.Relic,local)&&local.gameObject.layer==s.cameraRig.StaffMount.gameObject.layer;
            result.hasEmission=s.effects.HasChaosEmission;result.hasLocalConnector=s.effects.HasChaosLocalConnector;
            result.worldAnchorTransform=world?world.position:Vector3.zero;result.localAnchorTransform=local?local.position:Vector3.zero;
            result.worldOrigin=s.effects.LastChaosWorldOrigin;result.worldRecordedAnchor=s.effects.LastChaosWorldAnchor;
            result.localOrigin=s.effects.LastChaosLocalOrigin;result.localRecordedAnchor=s.effects.LastChaosLocalAnchor;
            result.contact=s.effects.LastChaosContact;result.localConnectorEnd=s.effects.LastChaosLocalConnectorEnd;
            result.hasPacket=s.effects.HasChaosOpticalPacket;result.packetPosition=s.effects.LastChaosPacketPosition;
            result.packetProgress=s.effects.LastChaosPacketProgress;
            result.packetError=Vector3.Distance(result.packetPosition,Vector3.Lerp(result.worldOrigin,result.contact,result.packetProgress));
            result.finiteEndpoints=FiniteOptical(result.worldOrigin)&&FiniteOptical(result.localOrigin)&&FiniteOptical(result.contact)
                &&FiniteOptical(result.localConnectorEnd)&&FiniteOptical(result.packetPosition)
                &&Vector3.Distance(result.worldOrigin,result.contact)>.003f&&Vector3.Distance(result.localOrigin,result.localConnectorEnd)>.003f;
            result.worldError=Mathf.Max(Vector3.Distance(result.worldOrigin,result.worldAnchorTransform),Vector3.Distance(result.worldRecordedAnchor,result.worldAnchorTransform));
            result.localError=Mathf.Max(Vector3.Distance(result.localOrigin,result.localAnchorTransform),Vector3.Distance(result.localRecordedAnchor,result.localAnchorTransform));
            result.contactError=Vector3.Distance(result.contact,confirmedContact);
            result.fullWorldLinkVisible=s.effects.ChaosFullWorldLinkVisible;
            result.hasLocalTail=s.effects.HasChaosLocalTail;result.hasLocalPacket=s.effects.HasChaosLocalPacket;
            result.worldJoin=s.effects.LastChaosWorldJoin;result.worldJoinProgress=s.effects.LastChaosWorldJoinProgress;
            result.localTailOrigin=s.effects.LastChaosLocalTailOrigin;result.visiblePacketPosition=s.effects.LastChaosVisiblePacketPosition;
            result.worldJoinError=Vector3.Distance(result.worldJoin,Vector3.Lerp(result.worldOrigin,result.contact,result.worldJoinProgress));
            result.tailJoinError=result.hasLocalTail?Vector3.Distance(result.localTailOrigin,result.worldJoin):result.localTailOrigin.magnitude;
            var localViewport=s.cameraRig.WeaponCamera.WorldToViewportPoint(result.localConnectorEnd);
            var worldViewport=s.cameraRig.view.WorldToViewportPoint(result.worldJoin);
            result.viewportJoinError=Vector2.Distance(new Vector2(localViewport.x,localViewport.y),new Vector2(worldViewport.x,worldViewport.y));
            var visibleExpected=result.hasLocalPacket?Vector3.Lerp(result.localOrigin,result.localConnectorEnd,result.packetProgress/Mathf.Max(result.worldJoinProgress,.0001f)):result.packetPosition;
            result.visiblePacketError=Vector3.Distance(result.visiblePacketPosition,visibleExpected);
            result.clippedLinkPassed=!result.fullWorldLinkVisible&&result.hasLocalConnector
                &&result.worldJoinProgress>0&&result.worldJoinProgress<=1&&result.worldJoinError<.003f
                &&result.tailJoinError<.003f&&(result.hasLocalTail==(result.worldJoinProgress<.999f))
                &&result.hasLocalPacket==(result.packetProgress<result.worldJoinProgress)&&result.visiblePacketError<.003f
                &&FiniteOptical(result.worldJoin)&&FiniteOptical(result.visiblePacketPosition)
                &&FiniteOptical(localViewport)&&FiniteOptical(worldViewport)&&localViewport.z>0&&worldViewport.z>0&&result.viewportJoinError<.003f;
            result.passed=result.worldOwned&&result.localOwned&&result.hasEmission&&result.hasLocalConnector&&result.hasPacket&&result.finiteEndpoints&&result.clippedLinkPassed
                &&result.worldError<.003f&&result.localError<.003f&&result.contactError<.003f&&result.packetError<.003f
                &&result.packetProgress>=.059f&&result.packetProgress<=.961f;
            return result;
        }
        static OpticalProof FinishOptical(OpticalSample first,OpticalSample second){
            float anchor=Vector3.Distance(first.localAnchorTransform,second.localAnchorTransform);
            float connector=Vector3.Distance(first.localOrigin,second.localOrigin);
            return new OpticalProof{first=first,second=second,localAnchorTravel=anchor,localConnectorTravel=connector,
                passed=first.passed&&second.passed&&(!first.emitterExpected||anchor>.001f&&Mathf.Abs(anchor-connector)<.003f)};
        }
        static bool OpticalClean(TrainingSession s)=>!s.effects.HasChaosEmission&&!s.effects.HasChaosLocalConnector&&!s.effects.HasChaosOpticalPacket
            &&s.effects.LastChaosWorldOrigin==Vector3.zero&&s.effects.LastChaosWorldAnchor==Vector3.zero
            &&s.effects.LastChaosLocalOrigin==Vector3.zero&&s.effects.LastChaosLocalAnchor==Vector3.zero
            &&s.effects.LastChaosContact==Vector3.zero&&s.effects.LastChaosLocalConnectorEnd==Vector3.zero
            &&s.effects.LastChaosPacketPosition==Vector3.zero&&s.effects.LastChaosPacketProgress==0
            &&!s.effects.ChaosFullWorldLinkVisible&&!s.effects.HasChaosLocalTail&&!s.effects.HasChaosLocalPacket
            &&s.effects.LastChaosWorldJoin==Vector3.zero&&s.effects.LastChaosLocalTailOrigin==Vector3.zero
            &&s.effects.LastChaosVisiblePacketPosition==Vector3.zero&&s.effects.LastChaosWorldJoinProgress==0&&s.Actors.All(a=>!a.staffRelic.OpticalEmitterAnchor)&&!s.cameraRig.Relic.OpticalEmitterAnchor;
        static bool VisibleChaosMesh(StaffRelic relic,string name){
            return relic&&relic.GetComponentsInChildren<MeshFilter>(true).Any(f=>f&&f.gameObject.activeInHierarchy
                &&f.sharedMesh&&f.sharedMesh.name==name&&f.GetComponent<Renderer>()&&f.GetComponent<Renderer>().enabled);
        }
        public static IEnumerator Run(TrainingSession s,string mode,string path,string[] args){
            if(mode=="chaos-event-shuffle"||mode=="chaos-event-swap"){
                yield return ChaosWorldReviewCapture.Run(s,mode,path,args);yield break;
            }
            string id=mode switch {
                "chaos-event-emitter"=>"chaos_relics","chaos-event-blade"=>"chaos_relics",
                "chaos-event-switch-emitter"=>"chaos_relics","chaos-event-switch-blade"=>"chaos_relics",
                "sky-event-tide"=>"sky_tide","sky-event-leviathans"=>"sky_leviathans","sky-event-windturn"=>"sky_windturn",
                "citadel-event-alignment"=>"citadel_alignment","citadel-event-parade"=>"citadel_parade","citadel-event-festival"=>"citadel_festival","citadel-event-festival-classic"=>"citadel_festival",
                "glacier-event-aurora"=>"glacier_aurora","glacier-event-fracture"=>"glacier_fracture","glacier-event-giant"=>"glacier_giant",
                "volcano-event-caldera"=>"volcano_caldera","volcano-event-ash"=>"volcano_ash","volcano-event-inversion"=>"volcano_inversion",
                "forest-event-bloom"=>"forest_bloom","forest-event-walking"=>"forest_walking","forest-event-carnival"=>"forest_carnival",
                "traps-event-ghostbells"=>"sanctuary_ghostbells","traps-event-resonance"=>"sanctuary_resonance","traps-event-mirror-moon"=>"sanctuary_mirror_moon",_=>""};
            bool chaos=id=="chaos_relics";
            bool switchReview=mode=="chaos-event-switch-emitter"||mode=="chaos-event-switch-blade";
            int chaosVariant=mode=="chaos-event-blade"||mode=="chaos-event-switch-blade"?1:0;
            var spec=LiveEventCatalog.Find(id);
            if(spec==null||(!chaos&&s.ArenaId!=spec.Arena)){Debug.LogError("Unknown event review: "+mode);Application.Quit(4);yield break;}
            int frames=30;
            var arg=args.FirstOrDefault(a=>a.StartsWith("--review-frames=",StringComparison.Ordinal));
            if(arg!=null&&int.TryParse(arg.Substring(16),out var count))frames=Mathf.Clamp(count,8,120);
            int matchSeed=chaos?ChaosMatchSeed(s.ArenaId,chaosVariant):mode=="citadel-event-festival-classic"?400:401;
            if(matchSeed<0){Debug.LogError("Could not find deterministic Chaos profile seed");Application.Quit(4);yield break;}
            s.ReviewControlled=true;
            if(chaos)s.SetChaosEnabled(true);
            s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate,matchSeed);
            yield return new WaitForFixedUpdate();
            bool citadel=s.ArenaId=="island";var feet=s.ArenaId switch{
                "island"=>new Vector3(12.15f,0,8.35f),"sky"=>new Vector3(5.3f,0,1.2f),
                "forest"=>id=="forest_bloom"?new Vector3(3,0,-5):id=="forest_walking"?new Vector3(0,0,-8):new Vector3(4,0,9.4f),"glacier"=>new Vector3(7,0,4.5f),
                "volcano"=>new Vector3(0,0,4.8f),"traps"=>new Vector3(0,0,-4),_=>s.Arena.Spawn(0)};
            var lookTarget=s.ArenaId switch{
                "island"=>new Vector3(0,4.2f,0),"sky"=>new Vector3(-16,3.5f,0),"forest"=>id=="forest_bloom"?new Vector3(12,3,2):id=="forest_walking"?new Vector3(0,14,55):new Vector3(0,4.1f,-12),
                "glacier"=>id=="glacier_giant"?new Vector3(-55,22,12):new Vector3(-6.2f,3.6f,0),"volcano"=>id=="volcano_inversion"?new Vector3(0,5.2f,-19.5f):new Vector3(-16,22,-68),"traps"=>id=="sanctuary_mirror_moon"?new Vector3(0,10,-33):new Vector3(0,7,-27),_=>Vector3.zero};
            ArcaneActor attackTarget=null;
            if(chaos){
                if(!TryClearChaosPair(s,feet,lookTarget,out var clearFeet,out var targetFeet)){
                    Debug.LogError("No clear Chaos attack fixture on the real floor");Application.Quit(4);yield break;
                }
                feet=clearFeet;attackTarget=s.Actors[1];attackTarget.Respawn(targetFeet);
            }else if(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var floor))feet.y=floor+.16f;else feet=s.Arena.Spawn(0);
            s.Local.Respawn(feet);Physics.SyncTransforms();s.cameraRig.LookAt(lookTarget);
            yield return null;yield return null;
            s.enabled=false; // controlled camera; timeline comes from the real authority
            s.cameraRig.Present(.033f);s.hud.Refresh(false);
            yield return null;yield return null;
            var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;var baseDensity=RenderSettings.fogDensity;
            var baseSun=s.atmosphere.sun.intensity;var baseCloud=Shader.GetGlobalVector("_ArcaneCloudParams");
            var existingColliders=s.Arena.GetComponentsInChildren<Collider>(true);
            int colliderCount=existingColliders.Length;
            var colliderState=existingColliders.ToDictionary(c=>c,c=>(enabled:c.enabled,position:c.transform.position,rotation:c.transform.rotation,scale:c.transform.lossyScale));
            float structureHp=s.Arena.structures.Sum(t=>t.Hp),terrainHp=s.Arena.terrain.Sum(t=>t.Hp);
            var baseSource=-s.atmosphere.sun.transform.forward;
            var actorRendererCounts=s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).ToArray();
            int fpRendererCount=s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length;
            var districts=s.Arena.GetComponentsInChildren<Transform>(true).Where(v=>v.name.StartsWith(CitadelLiveEventVisual.DistrictPrefix,StringComparison.Ordinal))
                .ToDictionary(v=>v,v=>(position:v.localPosition,rotation:v.localRotation,scale:v.localScale));
            var artifactShots=new List<ArtifactShot>();string inspectFile="";bool inspectStarted=false;float inspectOffset=0;
            OpticalProof opticalAnchorProof=null,switchOpticalAnchorProof=null;bool opticalCleanup=false;
            string attackFile="",attackGesture="",castFile="",chaosProfile=chaos?(chaosVariant==0?"emitter":"blade"):"";
            bool preRejected=false,warningRejected=false,postRejected=false,attackStarted=false,attackCancelledInspect=false,
                assignmentCorrect=false,loadoutRestored=false,castRestored=false,damagePreserved=false,environmentBeforeAttack=true,
                impactConfirmed=false,attackEffectPresent=false,cooldownRestored=false;
            float attackOffset=0,attackAngle=0,attackHpBefore=0,attackHpAfter=0,attackManaBefore=0,attackManaAfter=0,attackChargeBefore=0,attackChargeAfter=0;
            string switchProfile="",switchFile="",switchInspectFile="",switchAttackFile="",switchAttackGesture="";
            bool preSelectRejected=false,warningSelectRejected=false,postSelectRejected=false,switchAccepted=false,switchMeshChanged=false,
                switchChargePreserved=false,switchReadinessPreserved=false,switchCooldownBlocked=false,switchLatchBlocked=false,
                switchInspectStarted=false,switchAttackStarted=false,switchAttackCancelledInspect=false,switchImpactConfirmed=false,switchAttackEffectPresent=false;
            float switchChargeBefore=0,switchChargeAfter=0,switchReadyBefore=0,switchReadyAfter=0,switchInspectOffset=0,
                switchAttackHpBefore=0,switchAttackHpAfter=0,switchAttackManaBefore=0,switchAttackManaAfter=0,
                switchAttackChargeBefore=0,switchAttackChargeAfter=0,switchAttackOffset=0,switchAttackAngle=0;
            var originalLoadouts=s.Actors.Select(a=>a.Loadout.ToArray()).ToArray();
            var originalSpell=s.SelectedSpell;int originalSlot=s.Selected;
            var originalCooldowns=s.Local.Loadout.Select(spell=>s.Local.State.Remaining(spell,s.Clock)).ToArray();
            // The independent Chaos attacks must be rejected before the event.
            if(chaos)preRejected=!s.TryChaosAttackForReview(attackTarget.Center);
            if(switchReview)preSelectRejected=!s.TryChaosSelectForReview(chaosVariant==0);
            var phaseRows=new List<Phase>();var beforeTimes=new List<float>();var activeTimes=new List<float>();
            string quality=GraphicsQuality.Key(s.graphics.Current);
            NativeProfile.Report baseline;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){yield return null;beforeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();}
                baseline=prof.Finish(s,quality);
            }
            var before=Other(path,"before");yield return Save(before);phaseRows.Add(Snapshot(s,"before",before,districts));
            float start=s.Clock;
            if(!s.TryReviewLiveEvent(id)){Debug.LogError("Director rejected review event");Application.Quit(5);yield break;}
            s.SampleLiveEventForReview(start+spec.Warning*.86f);s.hud.Refresh(false);
            if(chaos)warningRejected=!s.TryChaosAttackForReview(attackTarget.Center);
            if(switchReview)warningSelectRejected=!s.TryChaosSelectForReview(chaosVariant==0);
            yield return null;yield return null;
            var warning=Other(path,"warning");yield return Save(warning);phaseRows.Add(Snapshot(s,"warning",warning,districts));
            float middle=start+spec.Warning+spec.Duration*.48f;
            s.SampleLiveEventForReview(middle);s.hud.Refresh(false);yield return null;yield return null;
            NativeProfile.Report activeProfile;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){
                    s.SampleLiveEventForReview(middle+i/30f);s.hud.Refresh(false);
                    yield return null;activeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();
                }
                activeProfile=prof.Finish(s,quality);
            }
            yield return Save(path);phaseRows.Add(Snapshot(s,"active",path,districts));
            if(id=="citadel_festival"||chaos){
                // A live optical artifact uses the existing I-inspection API.
                var initial=s.cameraRig.StaffMount.localPosition;var initialRot=s.cameraRig.StaffMount.localRotation;
                if(chaos){
                    var artifacts=s.Actors.Select(a=>a.staffRelic.FestivalArtifact).ToArray();
                    string emitter=FestivalRelicMesh.ChaosName(FestivalRelicMesh.ChaosProjectorId),blade=FestivalRelicMesh.ChaosName(FestivalRelicMesh.ChaosLightBladeId);
                    string expected=chaosVariant==0?emitter:blade;
                    assignmentCorrect=(s.LiveEvent.Seed&1u)==(uint)chaosVariant
                        &&artifacts.Count(n=>n==emitter)==2&&artifacts.Count(n=>n==blade)==2
                        &&s.Local.staffRelic.FestivalArtifact==expected&&s.cameraRig.Relic.FestivalArtifact==expected;
                }
                inspectStarted=s.cameraRig.TryInspectArtifact();
                if(!inspectStarted){Debug.LogError("Relic inspection missing");Application.Quit(7);yield break;}
                for(int i=0;i<(mode=="citadel-event-festival-classic"?20:30);i++)s.cameraRig.Present(.035f);
                inspectOffset=Vector3.Distance(initial,s.cameraRig.StaffMount.localPosition);
                var inspect=Other(path,"inspect");yield return Save(inspect);inspectFile=Path.GetFileName(inspect);
                if(chaos){
                    // Stop on the real authority's attack confirmation, not a
                    // fake cinematic pose. The attack must cancel inspection.
                    environmentBeforeAttack=colliderCount==s.Arena.GetComponentsInChildren<Collider>(true).Length
                        &&Mathf.Abs(s.Arena.structures.Sum(t=>t.Hp)-structureHp)<.01f&&Mathf.Abs(s.Arena.terrain.Sum(t=>t.Hp)-terrainHp)<.01f;
                    s.cameraRig.LookAt(attackTarget.Center);Physics.SyncTransforms();
                    attackHpBefore=attackTarget.State.Hp;attackManaBefore=s.Local.State.Mana;attackChargeBefore=s.ChaosCharge;
                    string attackId=chaosVariant==0?"chaos_pulse":"chaos_blade";
                    Vector3 confirmedContact=Vector3.zero;
                    Action<ArcaneActor,Vector3,string> impact=(actor,point,impactId)=>{if(actor==s.Local&&impactId==attackId){impactConfirmed=true;confirmedContact=point;}};
                    s.Magic.ImpactConfirmed+=impact;
                    try{attackStarted=s.TryChaosAttackForReview(attackTarget.Center);}
                    finally{s.Magic.ImpactConfirmed-=impact;}
                    attackEffectPresent=s.effects.GetComponentsInChildren<Transform>(true)
                        .Any(t=>t.name.StartsWith(chaosVariant==0?"Chaos prismatic pulse":"Chaos optical crescent",StringComparison.Ordinal));
                    attackHpAfter=attackTarget.State.Hp;attackManaAfter=s.Local.State.Mana;attackChargeAfter=s.ChaosCharge;
                    attackCancelledInspect=!s.cameraRig.Inspecting;
                    for(int i=0;i<2;i++)s.cameraRig.Present(.033f);
                    var firstOptical=Optical(s,chaosVariant==0,confirmedContact);
                    for(int i=0;i<3;i++)s.cameraRig.Present(.033f);
                    opticalAnchorProof=FinishOptical(firstOptical,Optical(s,chaosVariant==0,confirmedContact));
                    attackGesture=s.cameraRig.Gesture.ToString();
                    attackOffset=Vector3.Distance(initial,s.cameraRig.StaffMount.localPosition);
                    attackAngle=Quaternion.Angle(initialRot,s.cameraRig.StaffMount.localRotation);
                    s.hud.Refresh(false);var attack=Other(path,"attack");yield return Save(attack);attackFile=Path.GetFileName(attack);
                    // An intentional accepted hit is authoritative; compare
                    // later restoration to the new HP, never resurrect damage.
                    structureHp=s.Arena.structures.Sum(t=>t.Hp);terrainHp=s.Arena.terrain.Sum(t=>t.Hp);
                    s.cameraRig.LookAt(lookTarget);
                    if(switchReview){
                        // Real optional choice during the same active event.
                        // No new mana, charge pool, or cooldown on switching.
                        bool firstBlade=chaosVariant==1,otherBlade=!firstBlade;
                        switchProfile=otherBlade?"blade":"emitter";
                        string oldName=FestivalRelicMesh.ChaosName(firstBlade?FestivalRelicMesh.ChaosLightBladeId:FestivalRelicMesh.ChaosProjectorId);
                        string otherName=FestivalRelicMesh.ChaosName(otherBlade?FestivalRelicMesh.ChaosLightBladeId:FestivalRelicMesh.ChaosProjectorId);
                        float chosenAt=s.LiveEvent.Start+s.LiveEvent.Elapsed;
                        switchChargeBefore=s.ChaosCharge;switchReadyBefore=s.ChaosAttackRemaining;
                        switchAccepted=s.ChaosBladeSelected==firstBlade&&s.TryChaosSelectForReview(otherBlade)&&s.ChaosBladeSelected==otherBlade;
                        switchChargeAfter=s.ChaosCharge;switchReadyAfter=s.ChaosAttackRemaining;
                        switchChargePreserved=switchChargeBefore<99.9f&&Mathf.Abs(switchChargeAfter-switchChargeBefore)<.001f;
                        switchReadinessPreserved=switchReadyBefore>.25f&&switchReadyAfter>=switchReadyBefore-.001f&&switchReadyAfter>=.299f;
                        var names=s.Actors.Select(a=>a.staffRelic.FestivalArtifact).ToArray();
                        switchMeshChanged=VisibleChaosMesh(s.cameraRig.Relic,otherName)&&VisibleChaosMesh(s.Local.staffRelic,otherName)
                            &&!VisibleChaosMesh(s.cameraRig.Relic,oldName)&&!VisibleChaosMesh(s.Local.staffRelic,oldName)
                            &&names.Count(name=>name==otherName)==3&&names.Count(name=>name==oldName)==1;
                        switchCooldownBlocked=!s.TryChaosAttackForReview(attackTarget.Center)&&Mathf.Abs(s.ChaosCharge-switchChargeAfter)<.001f;
                        switchLatchBlocked=!s.TryChaosSelectForReview(firstBlade)&&s.ChaosBladeSelected==otherBlade;
                        // Capture an authored transition before inspecting
                        // the opposite live model in the same first-person view.
                        for(int i=0;i<4;i++)s.cameraRig.Present(.033f);
                        s.hud.Refresh(false);var change=Other(path,"switch");yield return Save(change);switchFile=Path.GetFileName(change);
                        for(int i=0;i<12;i++)s.cameraRig.Present(.033f);
                        var secondIdle=s.cameraRig.StaffMount.localPosition;var secondRot=s.cameraRig.StaffMount.localRotation;
                        switchInspectStarted=s.cameraRig.TryInspectArtifact();
                        for(int i=0;i<30;i++)s.cameraRig.Present(.035f);
                        switchInspectOffset=Vector3.Distance(secondIdle,s.cameraRig.StaffMount.localPosition);
                        var secondInspect=Other(path,"switch-inspect");yield return Save(secondInspect);switchInspectFile=Path.GetFileName(secondInspect);
                        // Only now allow time to pass enough for the shared
                        // readiness. The second attack cannot bypass the first.
                        s.SampleLiveEventForReview(chosenAt+1.3f);
                        s.cameraRig.LookAt(attackTarget.Center);Physics.SyncTransforms();
                        switchAttackHpBefore=attackTarget.State.Hp;switchAttackManaBefore=s.Local.State.Mana;switchAttackChargeBefore=s.ChaosCharge;
                        string secondId=otherBlade?"chaos_blade":"chaos_pulse";
                        Vector3 secondContact=Vector3.zero;
                        Action<ArcaneActor,Vector3,string> secondImpact=(actor,point,impactId)=>{if(actor==s.Local&&impactId==secondId){switchImpactConfirmed=true;secondContact=point;}};
                        s.Magic.ImpactConfirmed+=secondImpact;
                        try{switchAttackStarted=s.TryChaosAttackForReview(attackTarget.Center);}
                        finally{s.Magic.ImpactConfirmed-=secondImpact;}
                        switchAttackHpAfter=attackTarget.State.Hp;switchAttackManaAfter=s.Local.State.Mana;switchAttackChargeAfter=s.ChaosCharge;
                        switchAttackCancelledInspect=!s.cameraRig.Inspecting;
                        switchAttackEffectPresent=s.effects.GetComponentsInChildren<Transform>(true)
                            .Any(t=>t.name.StartsWith(otherBlade?"Chaos optical crescent":"Chaos prismatic pulse",StringComparison.Ordinal));
                        for(int i=0;i<2;i++)s.cameraRig.Present(.033f);
                        var switchedOptical=Optical(s,!otherBlade,secondContact);
                        for(int i=0;i<3;i++)s.cameraRig.Present(.033f);
                        switchOpticalAnchorProof=FinishOptical(switchedOptical,Optical(s,!otherBlade,secondContact));
                        switchAttackGesture=s.cameraRig.Gesture.ToString();
                        switchAttackOffset=Vector3.Distance(secondIdle,s.cameraRig.StaffMount.localPosition);
                        switchAttackAngle=Quaternion.Angle(secondRot,s.cameraRig.StaffMount.localRotation);
                        s.hud.Refresh(false);var secondAttack=Other(path,"switch-attack");yield return Save(secondAttack);switchAttackFile=Path.GetFileName(secondAttack);
                        structureHp=s.Arena.structures.Sum(t=>t.Hp);terrainHp=s.Arena.terrain.Sum(t=>t.Hp);
                        s.cameraRig.LookAt(lookTarget);
                    }
                }
                s.cameraRig.CancelInspect();for(int i=0;i<(chaos?30:20);i++)s.cameraRig.Present(.035f);
            }
            // Separate cinematic angle at the same active phase, with no
            // HUD/staff hiding the actual horizon or scenery interaction.
            var cam=s.cameraRig.transform;var pos=cam.position;var rot=cam.rotation;float fov=s.cameraRig.view.fieldOfView;
            var staff=s.cameraRig.StaffMount;if(staff)staff.gameObject.SetActive(false);s.hud.gameObject.SetActive(false);
            var wide=Other(path,"wide");
            if(id=="citadel_festival"||id=="forest_carnival"||chaos){
                // Actual three remote/world magos in the match, not a
                // preview mannequin and not an isolated Blender render.
                s.cameraRig.view.fieldOfView=48;
                for(int i=1;i<s.Actors.Count;i++){
                    var a=s.Actors[i];cam.position=a.Center+a.transform.forward*(id=="forest_carnival"?3.5f:2.85f)+a.transform.right*.65f+Vector3.up*.28f;
                    cam.LookAt(a.Center+Vector3.up*(id=="forest_carnival"?.46f:.24f));
                    yield return null;yield return null;
                    var file=i==1?wide:Other(path,"artifact-"+i);
                    yield return Save(file);artifactShots.Add(new ArtifactShot{artifact=id=="forest_carnival"?"Familiar "+(i+1):a.staffRelic.FestivalArtifact,screenshot=Path.GetFileName(file)});
                }
            }else{
                if(citadel){
                    cam.position=new Vector3(31,18,28);cam.LookAt(id=="citadel_alignment"?new Vector3(-24,18,-12):new Vector3(-13,2,-8));
                }else if(s.ArenaId=="sky"){
                    cam.position=mode=="sky-event-windturn"?new Vector3(19,9,18):new Vector3(18,9,20);
                    cam.LookAt(mode=="sky-event-leviathans"?new Vector3(-83,42,-8):(mode=="sky-event-windturn"?new Vector3(-50,20,-8):new Vector3(-24,1,-8)));
                }else if(s.ArenaId=="volcano"){
                    cam.position=id=="volcano_inversion"?new Vector3(21,19,21):new Vector3(17,15,19);
                    cam.LookAt(id=="volcano_caldera"?new Vector3(-16,48,-68):id=="volcano_ash"?new Vector3(-16,31,-68):new Vector3(-10,13,-24));
                }else if(s.ArenaId=="glacier"){
                    cam.position=id=="glacier_giant"?new Vector3(20,10,5):new Vector3(21,12,24);cam.LookAt(id=="glacier_giant"?new Vector3(-50,27,13):id=="glacier_aurora"?new Vector3(-50,35,-10):new Vector3(-7,-2,0));
                }else if(s.ArenaId=="forest"){
                    cam.position=id=="forest_walking"?new Vector3(12,20,-22):new Vector3(15,10,18);cam.LookAt(id=="forest_walking"?new Vector3(0,12,65):new Vector3(12,3,2));
                }else{
                    cam.position=id=="sanctuary_resonance"?new Vector3(20,17,20):id=="sanctuary_mirror_moon"?new Vector3(5,11,20):new Vector3(10,13,15);
                    cam.LookAt(id=="sanctuary_mirror_moon"?new Vector3(0,21,-62):id=="sanctuary_resonance"?new Vector3(0,7,-7):new Vector3(0,13,-40));
                }
                yield return null;yield return null;yield return Save(wide);
            }
            phaseRows.Add(Snapshot(s,"wide",wide,districts));
            cam.position=pos;cam.rotation=rot;s.cameraRig.view.fieldOfView=fov;if(staff)staff.gameObject.SetActive(true);s.hud.gameObject.SetActive(true);
            s.SampleLiveEventForReview(start+spec.Warning+spec.Duration+spec.Recovery*.55f);s.hud.Refresh(false);
            yield return null;yield return null;var recovery=Other(path,"recovery");yield return Save(recovery);phaseRows.Add(Snapshot(s,"recovery",recovery,districts));
            s.SampleLiveEventForReview(start+spec.Total+.05f);s.hud.Refresh(false);yield return null;yield return null;
            var after=Other(path,"after");yield return Save(after);phaseRows.Add(Snapshot(s,"after",after,districts));
            int afterCount=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            bool restored=!s.LiveEvent.IsActive&&s.atmosphere.ActiveLiveEvent==""&&s.atmosphere.ActiveWeather==""&&s.MatchGravity==1
                &&RenderSettings.skybox==baseSky&&RenderSettings.fogColor==baseFog&&RenderSettings.fogDensity==baseDensity
                &&Mathf.Abs(s.atmosphere.sun.intensity-baseSun)<.001f&&Shader.GetGlobalVector("_ArcaneCloudParams")==baseCloud
                &&Shader.GetGlobalVector("_ArcaneLiveCloud")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneSkyGust")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneEventSky")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneEventSourceDir")==Vector4.zero
                &&colliderCount==afterCount&&colliderState.All(c=>c.Key&&c.Key.enabled==c.Value.enabled&&c.Key.transform.position==c.Value.position&&c.Key.transform.rotation==c.Value.rotation&&c.Key.transform.lossyScale==c.Value.scale)
                &&Mathf.Abs(s.Arena.structures.Sum(t=>t.Hp)-structureHp)<.01f&&Mathf.Abs(s.Arena.terrain.Sum(t=>t.Hp)-terrainHp)<.01f
                &&Vector3.Angle(-s.atmosphere.sun.transform.forward,baseSource)<.01f&&Shader.GetGlobalFloat("_ArcaneVolcanicPulse")==0
                &&s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).SequenceEqual(actorRendererCounts)
                &&s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length==fpRendererCount
                &&!s.Arena.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Live event presentation"))
                &&districts.All(d=>d.Key&&d.Key.localPosition==d.Value.position&&d.Key.localRotation==d.Value.rotation&&d.Key.localScale==d.Value.scale)
                &&s.Arena.GetComponentsInChildren<CrownAmbience>(true).All(c=>c.EventAlignment==0)
                &&s.Actors.All(a=>a.staffRelic.FestivalArtifact=="")&&s.cameraRig.Relic.FestivalArtifact==""&&!s.cameraRig.Inspecting;
            if(chaos){
                postRejected=!s.TryChaosAttackForReview(attackTarget.Center);
                opticalCleanup=OpticalClean(s);
                damagePreserved=Mathf.Abs(attackTarget.State.Hp-(switchReview?switchAttackHpAfter:attackHpAfter))<.01f;
                if(switchReview)postSelectRejected=!s.TryChaosSelectForReview(chaosVariant==1);
                loadoutRestored=originalLoadouts.Length==s.Actors.Count
                    &&s.Actors.Select((a,i)=>a.Loadout.SequenceEqual(originalLoadouts[i])).All(v=>v)
                    &&s.Selected==originalSlot&&s.SelectedSpell==originalSpell;
                cooldownRestored=s.Local.Loadout.Length==originalCooldowns.Length
                    &&s.Local.Loadout.Select((spell,i)=>Mathf.Abs(s.Local.State.Remaining(spell,s.Clock)-originalCooldowns[i])<.001f).All(v=>v);
                bool allAttacksValid=assignmentCorrect&&preRejected&&warningRejected&&postRejected
                    &&attackStarted&&attackCancelledInspect&&impactConfirmed&&attackEffectPresent&&attackHpAfter<attackHpBefore-.01f
                    &&attackGesture==(chaosVariant==0?"EnergyPulse":"BladeArc")&&(attackOffset>.005f||attackAngle>1f)
                    &&Mathf.Abs(attackManaBefore-attackManaAfter)<.01f&&Mathf.Abs(attackChargeBefore-attackChargeAfter-(chaosVariant==0?28f:34f))<.05f
                    &&damagePreserved&&environmentBeforeAttack;
                // Separately prove that the exact original spell can be
                // accepted after the event. This deliberate cast occurs
                // AFTER baseline/after snapshots and preservation checks.
                float mana=s.Local.State.Mana;
                castRestored=s.Magic.TryCast(s.Local,originalSpell,attackTarget.Center,s.Clock)
                    &&Mathf.Abs(s.Local.State.Mana-(mana-originalSpell.spec.cost))<.01f;
                if(castRestored){
                    for(int i=0;i<5;i++)s.cameraRig.Present(.033f);
                    s.hud.Refresh(false);var cast=Other(path,"cast-restored");yield return Save(cast);castFile=Path.GetFileName(cast);
                }
                restored&=allAttacksValid&&loadoutRestored&&cooldownRestored&&castRestored&&opticalCleanup
                    &&opticalAnchorProof!=null&&opticalAnchorProof.passed;
                if(switchReview){
                    bool otherBlade=chaosVariant==0;
                    restored&=switchOpticalAnchorProof!=null&&switchOpticalAnchorProof.passed
                        &&preSelectRejected&&warningSelectRejected&&postSelectRejected&&switchAccepted&&switchMeshChanged
                        &&switchChargePreserved&&Mathf.Abs(switchChargeBefore-attackChargeAfter)<.001f&&switchReadinessPreserved&&switchCooldownBlocked&&switchLatchBlocked&&switchInspectStarted
                        &&switchInspectOffset>.005f&&switchAttackStarted&&switchAttackCancelledInspect&&switchImpactConfirmed&&switchAttackEffectPresent
                        &&switchAttackGesture==(otherBlade?"BladeArc":"EnergyPulse")&&(switchAttackOffset>.005f||switchAttackAngle>1f)
                        &&Mathf.Abs(switchAttackHpBefore-attackHpAfter)<.01f
                        &&Mathf.Abs(switchAttackHpBefore-switchAttackHpAfter-(otherBlade?23f:13f))<.05f
                        &&Mathf.Abs(switchAttackManaBefore-switchAttackManaAfter)<.01f&&Mathf.Abs(switchAttackManaBefore-attackManaBefore)<.01f
                        &&Mathf.Abs(switchAttackChargeBefore-switchAttackChargeAfter-(otherBlade?34f:28f))<.05f;
                }
            }
            var report=new Report{mode=mode,arena=s.ArenaId,eventId=id,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,
                screenshot=path,quality=quality,width=Screen.width,height=Screen.height,frames=frames,matchSeed=s.MatchSeed,
                baselineMs=P(beforeTimes,.5f),medianMs=P(activeTimes,.5f),p90Ms=P(activeTimes,.9f),p99Ms=P(activeTimes,.99f),
                restored=restored,collidersBefore=colliderCount,collidersAfter=afterCount,phases=phaseRows.ToArray(),beforePerformance=baseline,performance=activeProfile,
                inspectionStarted=inspectStarted,inspectionDisplacement=inspectOffset,inspectionScreenshot=inspectFile,artifactScreenshots=artifactShots.ToArray(),
                opticalAnchorProof=opticalAnchorProof,switchOpticalAnchorProof=switchOpticalAnchorProof,opticalCleanup=opticalCleanup,
                chaosProfile=chaosProfile,attackScreenshot=attackFile,attackGesture=attackGesture,restoredCastScreenshot=castFile,
                attackStarted=attackStarted,attackCancelledInspection=attackCancelledInspect,preAttackRejected=preRejected,warningAttackRejected=warningRejected,
                postAttackRejected=postRejected,chaosAssignmentCorrect=assignmentCorrect,loadoutRestored=loadoutRestored,castRestored=castRestored,
                damagePreserved=damagePreserved,impactConfirmed=impactConfirmed,attackEffectPresent=attackEffectPresent,cooldownRestored=cooldownRestored,
                attackDisplacement=attackOffset,attackRotation=attackAngle,attackDamage=attackHpBefore-attackHpAfter,
                attackTargetHpBefore=attackHpBefore,attackTargetHpAfter=attackHpAfter,attackManaBefore=attackManaBefore,attackManaAfter=attackManaAfter,
                attackChargeBefore=attackChargeBefore,attackChargeAfter=attackChargeAfter,
                switchProfile=switchProfile,switchScreenshot=switchFile,switchInspectScreenshot=switchInspectFile,switchAttackScreenshot=switchAttackFile,switchAttackGesture=switchAttackGesture,
                preSelectRejected=preSelectRejected,warningSelectRejected=warningSelectRejected,postSelectRejected=postSelectRejected,switchAccepted=switchAccepted,
                switchMeshChanged=switchMeshChanged,switchChargePreserved=switchChargePreserved,switchReadinessPreserved=switchReadinessPreserved,
                switchCooldownBlocked=switchCooldownBlocked,switchLatchBlocked=switchLatchBlocked,switchInspectStarted=switchInspectStarted,
                switchAttackStarted=switchAttackStarted,switchAttackCancelledInspection=switchAttackCancelledInspect,switchImpactConfirmed=switchImpactConfirmed,
                switchAttackEffectPresent=switchAttackEffectPresent,switchChargeBefore=switchChargeBefore,switchChargeAfter=switchChargeAfter,switchReadyBefore=switchReadyBefore,
                switchReadyAfter=switchReadyAfter,switchInspectDisplacement=switchInspectOffset,switchAttackDamage=switchAttackHpBefore-switchAttackHpAfter,
                switchAttackHpBefore=switchAttackHpBefore,switchAttackHpAfter=switchAttackHpAfter,switchAttackManaBefore=switchAttackManaBefore,
                switchAttackManaAfter=switchAttackManaAfter,switchAttackChargeBefore=switchAttackChargeBefore,switchAttackChargeAfter=switchAttackChargeAfter,
                switchAttackDisplacement=switchAttackOffset,switchAttackRotation=switchAttackAngle};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("LIVE_EVENT_REVIEW "+id+" "+quality+" restored="+restored);
            s.BackToLobby();Application.Quit(restored?0:6);
        }
    }
}
