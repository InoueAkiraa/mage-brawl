using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Magic;
using BrawlArcano.Player;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Gameplay {
    /// <summary>Native controlled phase/authority review of the two optional
    /// world anomalies. Unlike the equipment anomaly, these never suppress
    /// the mage's existing magic. No mock movement or fake HUD assignment.</summary>
    public static class ChaosWorldReviewCapture {
        [Serializable] sealed class MageState {
            public int slot,kills,deaths,ritualCharge;public float hp,mana;
            public Vector3 position,velocity;public bool alive,grounded,ritualUsed;
            public string[] equipped,effective;public float[] cooldowns;
        }
        [Serializable] sealed class Phase {
            public string phase,screenshot;public float elapsed,intensity,gravity,friction;
            public int objects,uniqueTriangles;public uint movedMask;
            public bool magicSuppressed;public Vector3 sourceDirection;public MageState[] mages;
        }
        [Serializable] sealed class PairProof {
            public int first,second;public bool moved;
            public Vector3 firstBefore,secondBefore,firstAfter,secondAfter;
        }
        [Serializable] sealed class Report {
            public string mode,arena,eventId,renderer,device,screenshot,quality;
            public int width,height,frames,matchSeed,collidersBefore,collidersAfter;
            public float medianMs,p90Ms,p99Ms,baselineMs,referenceClock;
            public uint swapMovedMask;public PairProof[] pairs;
            public bool restored,optInRejected,optInEnabled,fixturePrepared,normalMagicAllPhases,warningIntact,activeStatePreserved,
                statePreservedAfterCast,loadoutRestored,activeMappingCorrect,mappingStable,swapValid,swapStable,noReversal,
                castDuring,castAfter,activeCastMapped,selectedRestored,sourcePreserved;
            public int castSlot;public string castSpell,castAfterSpell,castScreenshot,castAfterScreenshot;
            public float castManaBefore,castManaAfter,castCost,castCooldownBefore,castCooldownAfter;
            public Phase[] phases;public MageState[] afterDeliberateCast;public NativeProfile.Report beforePerformance,performance;
        }
        static string Other(string path,string suffix)=>Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+suffix+".png");
        static IEnumerator Save(string path){
            if(File.Exists(path))File.Delete(path);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&(!File.Exists(path)||new FileInfo(path).Length<1024);i++)yield return null;
            if(!File.Exists(path)||new FileInfo(path).Length<1024)throw new IOException("Native anomaly capture missing: "+path);
        }
        static float P(List<float> f,float p){f.Sort();return f[Mathf.Clamp(Mathf.CeilToInt(f.Count*p)-1,0,f.Count-1)];}
        static bool Near(float a,float b)=>Mathf.Abs(a-b)<.015f;
        static bool Near(Vector3 a,Vector3 b)=>Vector3.Distance(a,b)<.06f;
        static MageState[] States(TrainingSession s,float reference)=>s.Actors.OrderBy(a=>a.Slot).Select(a=>new MageState{
            slot=a.Slot,kills=a.State.Kills,deaths=a.State.Deaths,ritualCharge=a.State.RitualCharge,ritualUsed=a.State.RitualUsed,
            hp=a.State.Hp,mana=a.State.Mana,position=a.transform.position,velocity=a.Velocity,alive=a.State.Alive,grounded=a.Controller.isGrounded,
            equipped=a.Loadout.ToArray(),effective=Enumerable.Range(0,a.Loadout.Length).Select(i=>s.SpellIdAtSlot(a,i)).ToArray(),
            cooldowns=a.Loadout.Select(id=>a.State.Remaining(id,reference)).ToArray()
        }).ToArray();
        static Phase Snapshot(TrainingSession s,string phase,string path,float reference)=>new Phase{
            phase=phase,screenshot=Path.GetFileName(path),elapsed=s.LiveEvent.Elapsed,intensity=s.LiveEvent.Intensity,
            gravity=s.MatchGravity,friction=s.MatchFriction,objects=s.LiveEvents.VisibleObjects,uniqueTriangles=s.LiveEvents.MeshTriangles,
            movedMask=s.ChaosSwapMovedMask,magicSuppressed=s.Magic.SuppressPlayerMagic,sourceDirection=-s.atmosphere.sun.transform.forward,mages=States(s,reference)
        };
        static bool StateSame(MageState a,MageState b,bool positions=false,bool effective=false){
            return a.slot==b.slot&&a.kills==b.kills&&a.deaths==b.deaths&&a.ritualCharge==b.ritualCharge&&a.ritualUsed==b.ritualUsed&&a.alive==b.alive
                &&Near(a.hp,b.hp)&&Near(a.mana,b.mana)&&Near(a.velocity,b.velocity)&&a.equipped.SequenceEqual(b.equipped)
                &&a.cooldowns.Length==b.cooldowns.Length&&a.cooldowns.Zip(b.cooldowns,(x,y)=>Near(x,y)).All(x=>x)
                &&(!positions||Near(a.position,b.position))&&(!effective||a.effective.SequenceEqual(b.effective));
        }
        static bool StatesSame(MageState[] a,MageState[] b,bool positions=false,bool effective=false)
            =>a.Length==b.Length&&a.Zip(b,(x,y)=>StateSame(x,y,positions,effective)).All(x=>x);
        static bool Identity(MageState[] a)=>a.All(x=>x.effective.SequenceEqual(x.equipped));
        static bool MappingCorrect(MageState[] before,MageState[] after,bool shuffle)
            =>before.Length==after.Length&&before.Zip(after,(a,b)=>a.equipped.SequenceEqual(b.equipped)
                &&b.effective.OrderBy(x=>x,StringComparer.Ordinal).SequenceEqual(a.equipped.OrderBy(x=>x,StringComparer.Ordinal))
                &&(shuffle?a.equipped.Zip(b.effective,(x,y)=>x!=y).All(v=>v):b.effective.SequenceEqual(a.equipped))).All(v=>v);
        static bool Foot(TrainingSession s,Vector3 candidate,out Vector3 result){
            result=candidate;if(!s.Arena.TryFloor(candidate.x,candidate.z,s.Clock,out var y)||y<s.Arena.Spec.killY+2.7f)return false;
            result.y=y+.16f;var p=result;
            if(s.Arena.Spec.hazards!=null&&s.Arena.Spec.hazards.Any(h=>Vector2.Distance(new Vector2(h.x,h.z),new Vector2(p.x,p.z))<h.r+1.10f))return false;
            if(s.Arena.structures.Any(st=>st.IsAlive&&ArenaMath.SurfaceDistance(st.spec,p.x,p.z)<.87f))return false;
            // Verify visual fixture lies on actual floor, not in cover;
            // CanSwap below applies its complete nonmoving support oracle.
            return !Physics.OverlapCapsule(p+Vector3.up*.55f,p+Vector3.up*1.25f,.42f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Any(c=>c&&!c.GetComponentInParent<ArcaneActor>());
        }
        static void Ground(ArcaneActor actor,Vector3 p){
            // Fixture positioning only, BEFORE any measured baselines.
            actor.Respawn(p);Physics.SyncTransforms();
            actor.Controller.Move(Vector3.down*.50f);Physics.SyncTransforms();
        }
        static float PlanarDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
        static bool SetupPair(TrainingSession s,Vector3 preferred,uint eventSeed){
            var points=new List<Vector3>{preferred};
            // Canonical spawns first, then real terrain centres + surrounding
            // candidates; do not invent surfaces or use a collider bypass.
            for(int i=0;i<s.Arena.Spec.spawns.Length;i++)points.Add(s.Arena.Spawn(i));
            for(int i=0;i<s.Arena.Spec.spawns.Length;i++){
                var p=s.Arena.Spawn(i);
                for(int j=0;j<8;j++){
                    float a=j*Mathf.PI/4;points.Add(p+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.8f);
                }
            }
            foreach(var tile in s.Arena.terrain){
                if(!tile.Alive||tile.GetComponentInParent<FloorMover>())continue;
                var p=tile.WorldCenter;points.Add(new Vector3(p.x,0,p.y));
            }
            var candidates=new List<Vector3>();
            foreach(var point in points){
                if(!Foot(s,point,out var p)||candidates.Any(x=>PlanarDistance(x,p)<1.25f))continue;
                candidates.Add(p);if(candidates.Count>=72)break;
            }
            if(candidates.Count<s.Actors.Count)return false;
            var placed=new List<Vector3>();
            foreach(var actor in s.Actors){
                int j=candidates.FindIndex(p=>placed.All(v=>PlanarDistance(v,p)>2.2f));
                if(j<0)return false;
                Ground(actor,candidates[j]);placed.Add(actor.transform.position);
            }
            var pairs=ChaosWorldRules.PlanPairs(eventSeed,s.Actors);
            var localPair=pairs.FirstOrDefault(p=>p.First==s.Local||p.Second==s.Local);
            if(!localPair.First||!localPair.Second)return false;
            var rules=new ChaosWorldRules();
            if(rules.CanSwap(s.Arena,s.Actors,localPair.First,localPair.Second,s.Clock)
                &&PlanarDistance(localPair.First.transform.position,localPair.Second.transform.position)>=2.6f)return true;
            var other=s.Actors.Where(a=>a!=localPair.First&&a!=localPair.Second).ToArray();
            var usable=candidates.Where(p=>other.All(a=>PlanarDistance(p,a.transform.position)>2.2f)).ToArray();
            foreach(var p in usable)foreach(var q in usable){
                if(PlanarDistance(p,q)<2.6f)continue;
                Ground(localPair.First,p);Ground(localPair.Second,q);
                if(rules.CanSwap(s.Arena,s.Actors,localPair.First,localPair.Second,s.Clock))return true;
            }
            return false;
        }
        static Vector3 Preferred(TrainingSession s)=>s.ArenaId switch{
            "island"=>new Vector3(12.15f,0,8.35f),"sky"=>new Vector3(5.3f,0,1.2f),
            "forest"=>new Vector3(4,0,9.4f),"glacier"=>new Vector3(7,0,4.5f),"volcano"=>new Vector3(0,0,4.8f),
            "traps"=>new Vector3(0,0,-4),_=>s.Arena.Spawn(0)};
        static Vector3 LookTarget(TrainingSession s)=>s.ArenaId switch{
            "island"=>new Vector3(0,4.2f,0),"sky"=>new Vector3(-16,3.5f,0),"forest"=>new Vector3(0,4.1f,-12),
            "glacier"=>new Vector3(-6.2f,3.6f,0),"volcano"=>new Vector3(-16,20,-68),"traps"=>new Vector3(0,7,-27),_=>Vector3.zero};
        static int SafeCastSlot(TrainingSession s,float now,bool changed){
            for(int i=0;i<s.Local.Loadout.Length;i++){
                var id=s.SpellIdAtSlot(s.Local,i);
                if(changed&&id==s.Local.Loadout[i])continue;
                var spell=s.catalog.Spell(id);
                if(spell&&spell.spec.type=="projectile"&&spell.spec.cost>0
                    &&s.Local.State.CanCast(spell.spec,now)==CastRejection.None)return i;
            }
            return -1;
        }
        static bool Cast(TrainingSession s,int slot,float now,out string spellId,out float cost){
            spellId="";cost=0;
            if(slot<0||!s.SelectSpellSlot(slot))return false;
            var spell=s.SelectedSpell;if(!spell||spell.spec.id!=s.SpellIdAtSlot(s.Local,slot))return false;
            spellId=spell.spec.id;cost=spell.spec.cost;bool confirmed=false;string expected=spellId;
            Action<ArcaneActor,BrawlArcano.Data.SpellAsset> callback=(a,asset)=>{
                if(a==s.Local&&asset&&asset.spec.id==expected)confirmed=true;
            };
            // Actual confirmed normal projectile from the current slot.
            // Aim skyward; the controlled phase review does not move its
            // shot through the physical arena before preservation samples.
            s.Magic.CastConfirmed+=callback;
            bool accepted;
            try{accepted=s.Magic.TryCast(s.Local,spell,s.Local.Center+s.cameraRig.FlatForward*2+Vector3.up*20,now);}
            finally{s.Magic.CastConfirmed-=callback;}
            return accepted&&confirmed;
        }
        public static IEnumerator Run(TrainingSession s,string mode,string path,string[] args){
            bool shuffle=mode=="chaos-event-shuffle";
            string id=shuffle?"chaos_shuffle":"chaos_swap";var spec=LiveEventCatalog.Find(id);
            if(spec==null){Debug.LogError("Missing world anomaly "+id);Application.Quit(4);yield break;}
            int frames=30,seed=401;var arg=args.FirstOrDefault(a=>a.StartsWith("--review-frames=",StringComparison.Ordinal));
            if(arg!=null&&int.TryParse(arg.Substring(16),out var n))frames=Mathf.Clamp(n,8,120);
            // Prove the actual disabled TrainingSession rejects an explicit
            // trigger, then begin an opted-in real match with the same arena.
            s.ReviewControlled=true;s.SetChaosEnabled(false);
            s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate,seed);
            yield return new WaitForFixedUpdate();
            bool optInRejected=!s.TryReviewLiveEvent(id)&&!s.LiveEvent.IsActive;
            s.BackToLobby();yield return null;yield return null;
            s.SetChaosEnabled(true);bool optInEnabled=s.ChaosEnabled;
            s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate,seed);
            yield return new WaitForFixedUpdate();s.enabled=false;
            var probe=new LiveEventSchedule(s.ArenaId,seed,chaos:true);
            if(!probe.TryStart(id,0,180,false)){Debug.LogError("Opted-in schedule rejected "+id);Application.Quit(4);yield break;}
            uint eventSeed=probe.Current(0).Seed;
            if(!shuffle){
                if(!SetupPair(s,Preferred(s),eventSeed)){
                    Debug.LogError("No safe real grounded pair for swap review on "+s.ArenaId);Application.Quit(4);yield break;
                }
            }else if(Foot(s,Preferred(s),out var p))Ground(s.Local,p);
            Physics.SyncTransforms();s.cameraRig.LookAt(LookTarget(s));s.cameraRig.Present(.033f);s.hud.Refresh(false);
            float reference=s.Clock;
            // Nontrivial fixture state: give each mage distinct HP and an
            // existing spell cooldown/mana expenditure from CombatState.
            // The actual anomaly then has no excuse to 'restore' to full HP.
            bool fixturePrepared=true;
            foreach(var actor in s.Actors){
                var spell=s.catalog.Spell(actor.Loadout[0]);
                float oldHp=actor.State.Hp,oldMana=actor.State.Mana;
                actor.State.Damage(6+actor.Slot*3,"",reference,"review_fixture");
                fixturePrepared&=spell&&actor.State.TryCast(spell.spec,reference)
                    &&actor.State.Hp<oldHp&&actor.State.Mana<oldMana&&actor.State.Remaining(spell.spec.id,reference)>0;
            }
            s.hud.Refresh(false);yield return null;yield return null;
            var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;float baseDensity=RenderSettings.fogDensity;
            float baseSun=s.atmosphere.sun.intensity;var baseSource=-s.atmosphere.sun.transform.forward;
            var baseCloud=Shader.GetGlobalVector("_ArcaneCloudParams");float baseGravity=s.MatchGravity,baseFriction=s.LiveEvents.Friction;
            var colliders=s.Arena.GetComponentsInChildren<Collider>(true);
            var colliderState=colliders.ToDictionary(c=>c,c=>(enabled:c.enabled,position:c.transform.position,rotation:c.transform.rotation,scale:c.transform.lossyScale));
            float structureHp=s.Arena.structures.Sum(t=>t.Hp),terrainHp=s.Arena.terrain.Sum(t=>t.Hp);
            var actorRendererCounts=s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).ToArray();
            int fpRendererCount=s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length;
            var phases=new List<Phase>();var baselineTimes=new List<float>();var activeTimes=new List<float>();
            string quality=GraphicsQuality.Key(s.graphics.Current);
            NativeProfile.Report baseline;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){yield return null;baselineTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();}
                baseline=prof.Finish(s,quality);
            }
            var beforePath=Other(path,"before");yield return Save(beforePath);
            var before=Snapshot(s,"before",beforePath,reference);phases.Add(before);
            float start=s.Clock;
            if(!s.TryReviewLiveEvent(id)||s.LiveEvent.Seed!=eventSeed){Debug.LogError("Real director rejected world anomaly or disagrees with seed");Application.Quit(5);yield break;}
            s.SampleLiveEventForReview(start+spec.Warning*.86f);s.hud.Refresh(false);yield return null;yield return null;
            var warningPath=Other(path,"warning");yield return Save(warningPath);
            var warning=Snapshot(s,"warning",warningPath,reference);phases.Add(warning);
            float activeNow=start+spec.Warning+.9f;
            s.SampleLiveEventForReview(activeNow);s.cameraRig.Present(.033f);s.hud.Refresh(false);
            yield return null;yield return null;
            var initialActive=States(s,reference);uint movedMask=s.ChaosSwapMovedMask;
            NativeProfile.Report activeProfile;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){
                    activeNow=start+spec.Warning+.9f+i/30f;
                    s.SampleLiveEventForReview(activeNow);s.hud.Refresh(false);
                    yield return null;activeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();
                }
                activeProfile=prof.Finish(s,quality);
            }
            yield return Save(path);
            var active=Snapshot(s,"active",path,reference);phases.Add(active);
            bool warningIntact=Identity(warning.mages)&&StatesSame(before.mages,warning.mages,true,true)&&warning.movedMask==0;
            bool activeStatePreserved=StatesSame(before.mages,active.mages,shuffle,false);
            bool activeMappingCorrect=MappingCorrect(before.mages,active.mages,shuffle);
            bool mappingStable=StatesSame(initialActive,active.mages,true,true);
            bool swapStable=movedMask==active.movedMask&&mappingStable;
            var pairProofs=new List<PairProof>();bool swapValid=shuffle?movedMask==0:true;
            if(!shuffle){
                uint expectedMask=0;
                foreach(var pair in ChaosWorldRules.PlanPairs(eventSeed,s.Actors)){
                    int a=pair.First.Slot,b=pair.Second.Slot;uint mask=(1u<<a)|(1u<<b);
                    bool moved=(movedMask&mask)==mask;
                    if((movedMask&mask)!=0&&!moved)swapValid=false;
                    if(moved){
                        expectedMask|=mask;
                        swapValid&=Near(active.mages[a].position,before.mages[b].position)&&Near(active.mages[b].position,before.mages[a].position)
                            &&PlanarDistance(before.mages[a].position,active.mages[a].position)>1.2f;
                    }else swapValid&=Near(active.mages[a].position,before.mages[a].position)&&Near(active.mages[b].position,before.mages[b].position);
                    pairProofs.Add(new PairProof{first=a,second=b,moved=moved,firstBefore=before.mages[a].position,secondBefore=before.mages[b].position,
                        firstAfter=active.mages[a].position,secondAfter=active.mages[b].position});
                }
                swapValid&=(movedMask&(1u<<s.Local.Slot))!=0&&expectedMask==movedMask;
            }
            // Camera-only wide view of the actual phase/real actors.
            var cam=s.cameraRig.transform;var cameraPosition=cam.position;var cameraRotation=cam.rotation;
            float fov=s.cameraRig.view.fieldOfView;var staff=s.cameraRig.StaffMount;
            if(staff)staff.gameObject.SetActive(false);s.hud.gameObject.SetActive(false);
            if(shuffle){
                float r=s.Arena.Spec.radius;cam.position=new Vector3(r*.75f,r*.52f,r*.78f);cam.LookAt(Vector3.up*5);
            }else{
                var localPair=pairProofs.First(x=>x.first==s.Local.Slot||x.second==s.Local.Slot);
                var center=(localPair.firstAfter+localPair.secondAfter)*.5f;
                float span=PlanarDistance(localPair.firstAfter,localPair.secondAfter);
                cam.position=center+new Vector3(Mathf.Max(7,span*.64f),Mathf.Max(8,span*.45f),Mathf.Max(7,span*.64f));
                cam.LookAt(center+Vector3.up*1.6f);
            }
            yield return null;yield return null;var widePath=Other(path,"wide");yield return Save(widePath);
            var wide=Snapshot(s,"wide",widePath,reference);phases.Add(wide);
            cam.position=cameraPosition;cam.rotation=cameraRotation;s.cameraRig.view.fieldOfView=fov;
            if(staff)staff.gameObject.SetActive(true);s.hud.gameObject.SetActive(true);
            // Deliberate normal cast during active phase. Its mana/cooldown
            // must stay spent after the mapping/position event ends.
            int castSlot=SafeCastSlot(s,activeNow,shuffle);var beforeCast=States(s,reference);
            float castManaBefore=s.Local.State.Mana;
            string castSpell="",castAfterSpell="";float castCost=0;
            bool castDuring=Cast(s,castSlot,activeNow,out castSpell,out castCost);
            bool activeCastMapped=castSlot>=0&&castSpell==active.mages[s.Local.Slot].effective[castSlot]
                &&(!shuffle||castSpell!=before.mages[s.Local.Slot].equipped[castSlot]);
            var afterCast=States(s,reference);
            float castManaAfter=s.Local.State.Mana;
            int equippedIndex=Array.IndexOf(beforeCast[s.Local.Slot].equipped,castSpell);
            float castCooldownBefore=equippedIndex<0?0:beforeCast[s.Local.Slot].cooldowns[equippedIndex];
            float castCooldownAfter=equippedIndex<0?0:afterCast[s.Local.Slot].cooldowns[equippedIndex];
            bool spendOnly=castDuring&&activeCastMapped&&Near(castManaBefore-castManaAfter,castCost)&&castCooldownAfter>castCooldownBefore;
            for(int i=0;i<beforeCast.Length;i++){
                var a=beforeCast[i];var b=afterCast[i];
                if(i!=s.Local.Slot)spendOnly&=StateSame(a,b,true,true);
                else{
                    spendOnly&=Near(a.hp,b.hp)&&a.equipped.SequenceEqual(b.equipped)&&a.effective.SequenceEqual(b.effective)&&Near(a.position,b.position)
                        &&a.kills==b.kills&&a.deaths==b.deaths&&a.ritualCharge==b.ritualCharge;
                    for(int j=0;j<a.cooldowns.Length;j++)if(j!=equippedIndex)spendOnly&=Near(a.cooldowns[j],b.cooldowns[j]);
                }
            }
            for(int i=0;i<5;i++)s.cameraRig.Present(.033f);
            s.hud.Refresh(false);var castPath=Other(path,"cast");yield return Save(castPath);
            s.SampleLiveEventForReview(start+spec.Warning+spec.Duration+spec.Recovery*.55f);
            s.cameraRig.Present(.033f);s.hud.Refresh(false);yield return null;yield return null;
            var recoveryPath=Other(path,"recovery");yield return Save(recoveryPath);
            var recovery=Snapshot(s,"recovery",recoveryPath,reference);phases.Add(recovery);
            float afterNow=start+spec.Total+.05f;
            s.SampleLiveEventForReview(afterNow);s.cameraRig.Present(.033f);s.hud.Refresh(false);yield return null;yield return null;
            var afterPath=Other(path,"after");yield return Save(afterPath);
            var after=Snapshot(s,"after",afterPath,reference);phases.Add(after);
            bool noReversal=NearPositions(active.mages,recovery.mages)&&NearPositions(active.mages,after.mages);
            bool loadoutRestored=Identity(recovery.mages)&&Identity(after.mages)&&before.mages.Zip(after.mages,(a,b)=>a.equipped.SequenceEqual(b.equipped)).All(v=>v);
            bool selectedRestored=castSlot>=0&&s.Selected==castSlot&&s.SelectedSpell&&s.SelectedSpell.spec.id==before.mages[s.Local.Slot].equipped[castSlot];
            bool statePreservedAfterCast=spendOnly&&StatesSame(afterCast,recovery.mages,true,false)&&StatesSame(afterCast,after.mages,true,false);
            bool normalMagicAllPhases=phases.All(p=>!p.magicSuppressed)&&!s.ChaosActive;
            var afterColliders=s.Arena.GetComponentsInChildren<Collider>(true);
            bool sourcePreserved=phases.All(p=>Vector3.Angle(p.sourceDirection,baseSource)<.01f)&&Vector3.Angle(-s.atmosphere.sun.transform.forward,baseSource)<.01f;
            bool restored=optInRejected&&optInEnabled&&fixturePrepared&&warningIntact&&activeStatePreserved&&activeMappingCorrect&&mappingStable
                &&swapValid&&swapStable&&noReversal&&loadoutRestored&&selectedRestored&&statePreservedAfterCast&&normalMagicAllPhases
                &&!s.LiveEvent.IsActive&&s.ChaosSwapMovedMask==0&&s.atmosphere.ActiveLiveEvent==""&&s.atmosphere.ActiveWeather==""
                &&Near(s.MatchGravity,baseGravity)&&Near(s.LiveEvents.Friction,baseFriction)
                &&RenderSettings.skybox==baseSky&&RenderSettings.fogColor==baseFog&&Near(RenderSettings.fogDensity,baseDensity)
                &&Near(s.atmosphere.sun.intensity,baseSun)&&sourcePreserved&&Shader.GetGlobalVector("_ArcaneCloudParams")==baseCloud
                &&Shader.GetGlobalVector("_ArcaneLiveCloud")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneSkyGust")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneEventSky")==Vector4.zero
                &&Shader.GetGlobalVector("_ArcaneEventSourceDir")==Vector4.zero&&Shader.GetGlobalFloat("_ArcaneVolcanicPulse")==0
                &&afterColliders.Length==colliders.Length&&colliderState.All(c=>c.Key&&c.Key.enabled==c.Value.enabled&&c.Key.transform.position==c.Value.position&&c.Key.transform.rotation==c.Value.rotation&&c.Key.transform.lossyScale==c.Value.scale)
                &&Near(s.Arena.structures.Sum(t=>t.Hp),structureHp)&&Near(s.Arena.terrain.Sum(t=>t.Hp),terrainHp)
                &&s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).SequenceEqual(actorRendererCounts)
                &&s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length==fpRendererCount
                &&s.Actors.All(a=>a.staffRelic.FestivalArtifact=="")&&s.cameraRig.Relic.FestivalArtifact==""
                &&!s.Arena.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Live event presentation"));
            // Demonstrate ordinary authority accepts another canonical cast
            // only AFTER preservation was measured; do not compare its spend
            // to the earlier HP/mana/cooldown fixture.
            int afterSlot=SafeCastSlot(s,afterNow,false);
            float beforeNormalMana=s.Local.State.Mana;
            bool castAfter=Cast(s,afterSlot,afterNow,out castAfterSpell,out var costAfter)&&Near(beforeNormalMana-s.Local.State.Mana,costAfter);
            for(int i=0;i<5;i++)s.cameraRig.Present(.033f);
            s.hud.Refresh(false);var castAfterPath=Other(path,"cast-restored");yield return Save(castAfterPath);
            restored&=castAfter;
            var report=new Report{mode=mode,arena=s.ArenaId,eventId=id,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,
                screenshot=path,quality=quality,width=Screen.width,height=Screen.height,frames=frames,matchSeed=s.MatchSeed,referenceClock=reference,
                baselineMs=P(baselineTimes,.5f),medianMs=P(activeTimes,.5f),p90Ms=P(activeTimes,.9f),p99Ms=P(activeTimes,.99f),
                collidersBefore=colliders.Length,collidersAfter=afterColliders.Length,restored=restored,optInRejected=optInRejected,optInEnabled=optInEnabled,
                fixturePrepared=fixturePrepared,normalMagicAllPhases=normalMagicAllPhases,warningIntact=warningIntact,activeStatePreserved=activeStatePreserved,
                activeMappingCorrect=activeMappingCorrect,mappingStable=mappingStable,swapValid=swapValid,swapStable=swapStable,noReversal=noReversal,
                statePreservedAfterCast=statePreservedAfterCast,loadoutRestored=loadoutRestored,selectedRestored=selectedRestored,sourcePreserved=sourcePreserved,
                castDuring=castDuring,castAfter=castAfter,activeCastMapped=activeCastMapped,castSlot=castSlot,castSpell=castSpell,castAfterSpell=castAfterSpell,
                castScreenshot=Path.GetFileName(castPath),castAfterScreenshot=Path.GetFileName(castAfterPath),castManaBefore=castManaBefore,castManaAfter=castManaAfter,
                castCost=castCost,castCooldownBefore=castCooldownBefore,castCooldownAfter=castCooldownAfter,
                swapMovedMask=movedMask,pairs=pairProofs.ToArray(),phases=phases.ToArray(),afterDeliberateCast=afterCast,
                beforePerformance=baseline,performance=activeProfile};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("CHAOS_WORLD_REVIEW "+id+" "+quality+" restored="+restored+" movedMask="+movedMask);
            s.BackToLobby();Application.Quit(restored?0:6);
        }
        static bool NearPositions(MageState[] a,MageState[] b)=>a.Length==b.Length&&a.Zip(b,(x,y)=>Near(x.position,y.position)).All(v=>v);
    }
}
