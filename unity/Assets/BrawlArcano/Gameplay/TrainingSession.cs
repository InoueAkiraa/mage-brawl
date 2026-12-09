using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Destruction;
using BrawlArcano.Magic;
using BrawlArcano.Player;
using BrawlArcano.UI;
using BrawlArcano.VFX;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Gameplay {
    /// <summary>Offline vertical slice. Existing network protocol and Node room are untouched.</summary>
    public sealed class TrainingSession : MonoBehaviour
    {
        [SerializeField] public GameCatalog catalog;
        [SerializeField] public ArtCatalog art;
        [SerializeField] public ArcaneActor actorPrefab;
        [SerializeField] public ArcaneCamera cameraRig;
        [SerializeField] public MapAtmosphere atmosphere;
        [SerializeField] public ArcaneFx effects;
        [SerializeField] public TrainingHud hud;
        [SerializeField] public GraphicsQuality graphics;
        readonly List<ArcaneActor> actors=new List<ArcaneActor>();
        readonly float[] nextBotCast=new float[4];
        readonly float[] botUltReadyAt=new float[4];
        readonly RaycastHit[] aimHits=new RaycastHit[64];
        ArcaneInput input;ArenaRuntime arena;ArcaneActor local;SpellCombat magic;RitualController ritual;MapMechanics mapMechanics;LiveEventDirector liveEvents;ChaosCombat chaosCombat;ChaosWorldRules chaosWorldRules;
        float clock,remaining;int selected;bool jumpQueued,dashQueued,ritualQueued,castHeld;
        Vector2 movement;bool? chaosSelectionQueued;
        public double LobbyReadyMs{get;private set;}
        public double LastArenaSetupMs{get;private set;}
        public double LastVisualBudgetSetupMs{get;private set;}
        public double LastMatchSetupMs{get;private set;}
        public bool Playing{get;private set;}
        public bool ReviewControlled{get;set;}
        public System.Action<float> ReviewFixedStep;
        public bool Finished{get;private set;}
        public float Clock=>clock;
        public float Remaining=>remaining;
        public int Selected=>selected;
        public bool SelectSpellSlot(int slot){
            if(!Playing||local==null||slot<0||slot>=local.Loadout.Length)return false;
            selected=slot;return true;
        }

        public ArcaneActor Local=>local;
        public IReadOnlyList<ArcaneActor> Actors=>actors;
        public ArenaRuntime Arena=>arena;
        public string ArenaId=>arena?arena.Spec.id:"island";
        public string ActiveRitual=>ritual?.ActiveId??"";
        public string Winner{get;private set;}
        public SpellAsset SelectedSpell=>local?catalog.Spell(SpellIdAtSlot(local,selected)):null;
        /// <summary>The effective key mapping never mutates the mage's equipped IDs.
        /// The same actor/event seed yields the same deranged order each call.</summary>
        public string SpellIdAtSlot(ArcaneActor actor,int slot){
            var equipped=actor?actor.Loadout:null;
            if(equipped==null||slot<0||slot>=equipped.Length)return null;
            var frame=LiveEvent;
            if(frame.Spec?.Id!="chaos_shuffle"||frame.Phase!=LiveEventPhase.Active||equipped.Length!=8)return equipped[slot];
            // Eight four-bit indices in one value: Sattolo's shuffle makes
            // one cycle, ensuring no key stays in its original slot. Stable
            // actor/event seed, no Unity/global RNG, no allocated arrays.
            uint order=0x76543210u;
            unchecked{
                uint rng=frame.Seed^((uint)(actor.Slot+1)*0x9e3779b9u);
                if(rng==0)rng=0x6d2b79f5u;
                for(int i=7;i>0;i--){
                    rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;
                    int j=(int)(rng%(uint)i),si=i*4,sj=j*4;
                    uint xor=((order>>si)^(order>>sj))&15u;
                    order^=(xor<<si)|(xor<<sj);
                }
            }
            return equipped[(int)((order>>(slot*4))&15u)];
        }
        public SpellCombat Magic=>magic;
        public RitualController Ritual=>ritual;
        public MapMechanics MapMechanics=>mapMechanics;
        public LiveEventDirector LiveEvents=>liveEvents;
        public LiveEventFrame LiveEvent=>liveEvents?.Frame??default;
        public int MatchSeed{get;private set;}
        // Experimental anomalies are an opt-in rule of the normal duel,
        // not a separate match type. The default remains disabled.
        public bool ChaosEnabled{get;private set;}
        public void SetChaosEnabled(bool enabled){if(!Playing)ChaosEnabled=enabled;}
        public bool ChaosActive=>LiveEvent.Spec?.Id=="chaos_relics"&&LiveEvent.Phase==LiveEventPhase.Active;
        public string ChaosEquipmentName=>local&&local.staffRelic?local.staffRelic.FestivalArtifact:"";
        public float ChaosAttackRemaining=>ChaosActive&&chaosCombat!=null?chaosCombat.Remaining(local,LiveEvent,ReviewControlled?LiveEvent.Start+LiveEvent.Elapsed:clock):0;
        public float ChaosCharge=>ChaosActive&&chaosCombat!=null?chaosCombat.Charge(local,LiveEvent,ReviewControlled?LiveEvent.Start+LiveEvent.Elapsed:clock):0;
        public bool ChaosBladeSelected=>ChaosActive&&chaosCombat!=null&&chaosCombat.CurrentBlade(local,LiveEvent,ReviewControlled?LiveEvent.Start+LiveEvent.Elapsed:clock);
        public bool TryChaosSelectForReview(bool blade)=>ReviewControlled&&Playing&&ChaosActive&&chaosCombat!=null&&chaosCombat.TrySelect(local,LiveEvent,blade,LiveEvent.Start+LiveEvent.Elapsed);
        public bool TryChaosAttackForReview(Vector3 aim)=>ReviewControlled&&Playing&&ChaosActive&&chaosCombat!=null&&chaosCombat.TryAttack(local,LiveEvent,aim,LiveEvent.Start+LiveEvent.Elapsed);
        public uint ChaosSwapMovedMask=>chaosWorldRules?.LastMovedMask??0;
        public bool ChaosSwapAttempted=>chaosWorldRules?.SwapAttempted??false;
        void SyncChaos(float now){
            if(magic!=null)magic.SuppressPlayerMagic=ChaosActive;
            chaosCombat?.Tick(LiveEvent,now);
            if(chaosWorldRules!=null){
                chaosWorldRules.Tick(LiveEvent,now,arena,actors,cameraRig);
                if(chaosWorldRules.SwapAttempted)liveEvents?.SetSwapOutcome(chaosWorldRules.LastMovedMask);
            }
        }
        public float MatchGravity=>(ritual?.Gravity??1)*(liveEvents?.Gravity??1);
        public float MatchFriction=>(arena&&arena.Spec.friction>0?arena.Spec.friction:1)*(ritual?.Friction??1)*(liveEvents?.Friction??1);
        public bool TryReviewLiveEvent(string id)=>ReviewControlled&&Playing&&liveEvents.TryStartReview(id,clock,remaining,ritual.ActiveId!="");
        // The actual director is sampled by native review and tests with a
        // controlled simulation time. Regular gameplay has no debug trigger.
        public bool SampleLiveEventForReview(float now){
            if(!ReviewControlled||!Playing||liveEvents==null)return false;
            liveEvents.Tick(now,Mathf.Max(0,180-now),ritual.ActiveId!="",false);SyncChaos(now);return true;
        }
        ArenaVisualBudget visualBudget;
        public ArenaVisualBudget VisualBudget=>visualBudget;
        float previewAngle,stepDistance;bool localWasGrounded;int stepIndex;
        void Start(){
            if(!catalog||!art||!actorPrefab||!cameraRig||!hud||!effects||!atmosphere||!graphics)throw new InvalidOperationException("Run Brawl Arcano > Build Foundation before play.");
            graphics.Initialize();graphics.Changed+=OnGraphicsChanged;GameData.Validate(catalog.Book);Time.fixedDeltaTime=1f/30f;input=new ArcaneInput();effects.Initialize(art);
            SelectArena("island");hud.Initialize(this,catalog,art);hud.ShowLobby();Pointer(false);LobbyReadyMs=Time.realtimeSinceStartupAsDouble*1000;
        }
        /// <summary>Switch only outside a match. One physical arena and one weather profile
        /// are active, including during the frame in which the old prefab is destroyed.</summary>
        public bool SelectArena(string id){
            if(Playing)return false;
            var level=catalog.Arena(id);if(!level||!level.prefab)return false;
            if(arena&&arena.Spec.id==id)return true;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            StopMatch();Finished=false;
            if(arena){arena.gameObject.SetActive(false);Destroy(arena.gameObject);}
            arena=Instantiate(level.prefab).GetComponent<ArenaRuntime>();
            var args=System.Environment.GetCommandLineArgs();
            arena.UseSpatialQueries=!System.Array.Exists(args,a=>a=="--physics-queries=linear");
            arena.UseShadowBatches=!System.Array.Exists(args,a=>a=="--terrain-shadows=original");
            arena.ReleaseVisualCpuCopies=!Application.isEditor&&!System.Array.Exists(args,a=>a=="--retain-visual-mesh-cpu");
            arena.Initialize(level.spec);
            BindDestructibleStructures();
            arena.Sample(0);Physics.SyncTransforms();atmosphere.Apply(level.spec,art);
            previewAngle=.18f;PreviewCamera();
            double beforeBudget=timer.Elapsed.TotalMilliseconds;
            visualBudget=arena.GetComponent<ArenaVisualBudget>();
            if(!visualBudget)throw new InvalidOperationException("Run Build Foundation: arena visual budget missing");
            visualBudget.Initialize(cameraRig.view);
            LastVisualBudgetSetupMs=timer.Elapsed.TotalMilliseconds-beforeBudget;
            LastArenaSetupMs=timer.Elapsed.TotalMilliseconds;
            return true;
        }
        void OnGraphicsChanged(GraphicsTier tier){visualBudget?.Apply();atmosphere.ApplyVisualBudget();liveEvents?.ApplyBudget();}
        void PreviewCamera(){
            float r=arena.Spec.radius;
            var pos=new Vector3(Mathf.Sin(previewAngle)*r*.92f,Mathf.Max(9,r*.33f),Mathf.Cos(previewAngle)*r*.92f);
            cameraRig.transform.position=pos;cameraRig.transform.rotation=Quaternion.LookRotation(new Vector3(0,2,0)-pos);
        }
        public void Begin(string[] requested,string ultimate,int? matchSeed=null){
            if(Playing)return;
            var timer=System.Diagnostics.Stopwatch.StartNew();
            StopMatch();
            clock=0;remaining=180;selected=0;Winner="";Finished=false;Playing=true;
            MatchSeed=matchSeed??(ReviewControlled?401:Guid.NewGuid().GetHashCode());
            arena.Sample(0);Physics.SyncTransforms();
            foreach(var t in arena.terrain)t.Restore();
            foreach(var st in arena.structures)st.ApplyHp(st.spec.hp,clock,Color.clear);
            BindDestructibleStructures();
            var book=catalog.Book;var playerLoadout=GameData.ResolveLoadout(book,requested);
            if(catalog.Ritual(ultimate)==null)ultimate=catalog.ultimates[0].id;
            for(int i=0;i<4;i++){
                var preset=catalog.presets[(i-1+catalog.presets.Length)%catalog.presets.Length];
                var a=Instantiate(actorPrefab);
                a.name=i==0?"Familiar local":"Familiar "+i;
                a.Slot=i;
                a.Initialize("p"+i,i==0?"Você":new[]{"","Brasa","Garoa","Faísca"}[i],i+1,catalog.player,catalog.combat,
                    i==0?playerLoadout:GameData.ResolveLoadout(book,preset.spells),i==0?ultimate:preset.ultimate,i==0);
                a.Respawn(arena.Spawn(i));effects.AttachStatus(a);
                if(i!=0){
                    var block=new MaterialPropertyBlock();
                    var tint=new[]{Color.white,new Color(.68f,.35f,.23f),new Color(.28f,.57f,.58f),new Color(.57f,.37f,.65f)}[i];
                    foreach(var r in a.visual.GetComponentsInChildren<Renderer>()){
                        var mats=r.sharedMaterials;for(int m=0;m<mats.Length;m++)if(mats[m]&&mats[m].name.Contains("Team")){block.SetColor("_BaseColor",tint);r.SetPropertyBlock(block,m);}
                    }
                }
                actors.Add(a);nextBotCast[i]=1+i*.3f;botUltReadyAt[i]=0;
            }
            local=actors[0];stepDistance=0;localWasGrounded=false;cameraRig.Initialize(local,art);
            magic=new SpellCombat(catalog,art,arena,effects,actors);ritual=new RitualController(arena,effects,magic,catalog,atmosphere,actors);mapMechanics=new MapMechanics(arena,catalog,magic,effects,actors);
            liveEvents=new LiveEventDirector(arena,art,atmosphere,MatchSeed,actors,cameraRig,ChaosEnabled);
            if(ChaosEnabled){
                chaosCombat=new ChaosCombat(magic,effects,actors,cameraRig);
                chaosCombat.AttackConfirmed+=(a,blade)=>{a.CastPose(blade?new Color(.71f,.84f,.95f):new Color(1,.71f,.32f));if(a==local)cameraRig.ConfirmChaosAttack(blade);};
                chaosCombat.EquipmentChanged+=(a,blade)=>{liveEvents?.SetChaosEquipment(a,blade);if(a==local)cameraRig.ConfirmChaosSwitch();};
                chaosWorldRules=new ChaosWorldRules();
            }
            ritual.Accepted+=now=>{liveEvents.Interrupt(now);SyncChaos(now);};
            magic.CastConfirmed+=(a,s)=>{if(a==local)cameraRig.ConfirmCast(s);};
            magic.ImpactConfirmed+=(a,p,id)=>{
                if(!local||!local.State.Alive)return;
                var spell=catalog.Spell(id);float radius=spell?Mathf.Max(spell.spec.aoe,spell.spec.radius):4f;
                float strength=Mathf.Clamp(.20f+radius*.065f,.22f,.57f);
                cameraRig.Shake(Mathf.Clamp01(1-Vector3.Distance(local.Center,p)/(10+radius*1.2f))*strength);
            };
            hud.ShowGame();Pointer(true);LastMatchSetupMs=timer.Elapsed.TotalMilliseconds;
        }
        public void StopMatch(){
            Playing=false;castHeld=jumpQueued=dashQueued=ritualQueued=false;chaosSelectionQueued=null;movement=Vector2.zero;
            liveEvents?.Dispose();liveEvents=null;chaosCombat?.Dispose();chaosCombat=null;chaosWorldRules?.Clear();chaosWorldRules=null;ritual?.Clear();magic?.Reset();mapMechanics?.Clear();effects?.ResetEffects();FamiliarRagdoll.Clear();
            foreach(var a in actors)if(a){a.Controller.enabled=false;Destroy(a.gameObject);}actors.Clear();
            local=null;magic=null;ritual=null;mapMechanics=null;
            cameraRig?.ClearActor();
            Pointer(false);
        }
        public void BackToLobby(){
            StopMatch();Finished=false;hud.ShowLobby();
        }
        void Pointer(bool captured){
            Cursor.lockState=captured?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!captured;
        }
        void Update(){
            if(input==null||ReviewControlled)return;
            if(!Playing){
                if(!Finished){previewAngle+=Time.deltaTime*.07f;PreviewCamera();}
                return;
            }
            if(input.Release){Pointer(false);castHeld=false;movement=Vector2.zero;}
            if(input.Menu){hud.ShowPause(!hud.Paused);Pointer(!hud.Paused);castHeld=false;}
            if(hud.Paused)return;
            if(Cursor.lockState!=CursorLockMode.Locked){if(input.CastPressed){Pointer(true);}castHeld=false;movement=Vector2.zero;return;}
            if(!local.State.Alive){movement=Vector2.zero;castHeld=false;return;}
            cameraRig.Look(input.Look);if(input.Inspect)cameraRig.TryInspectArtifact();
            if(ChaosActive){
                bool blade=ChaosBladeSelected,next=input.SelectChaos(blade);
                if(next!=blade)chaosSelectionQueued=next;
            }else SelectSpellSlot(input.Select(selected));
            movement=input.Move;
            jumpQueued|=input.Jump;dashQueued|=input.Dash;ritualQueued|=input.Ritual;castHeld=input.Cast;
        }
        void LateUpdate(){if(Playing||Finished){if(SelectedSpell&&!ChaosActive)cameraRig.SelectStaff(SelectedSpell.Color);cameraRig.Present(Time.deltaTime);}if(local)hud.Refresh(input!=null&&input.Score);}
        Vector3 Aim(){
            var c=cameraRig.view;var ray=new Ray(c.transform.position,c.transform.forward);
            int count=Physics.RaycastNonAlloc(ray,aimHits,85,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            float best=float.PositiveInfinity;var point=ray.origin+ray.direction*50;
            for(int i=0;i<count;i++){
                var h=aimHits[i];if(h.collider.GetComponentInParent<ArcaneActor>()==local)continue;
                if(h.distance<best){best=h.distance;point=h.point;}
            }
            if(float.IsInfinity(best)&&!ChaosActive&&SelectedSpell?.spec.type=="lob"){var d=ray.direction;d.y=0;point=local.transform.position+d.normalized*35;point.y=0;}
            return point;
        }
        void FixedUpdate(){
            if(!Playing)return;
            float dt=Time.fixedDeltaTime;clock+=dt;remaining=Mathf.Max(0,remaining-dt);
            arena.Sample(clock);ritual.Tick(clock);
            liveEvents.Tick(clock,remaining,ritual.ActiveId!="",!ReviewControlled);SyncChaos(clock);
            if(ChaosActive&&chaosSelectionQueued.HasValue)chaosCombat.TrySelect(local,LiveEvent,chaosSelectionQueued.Value,clock);
            chaosSelectionQueued=null;
            Physics.SyncTransforms();
            // Snapshot one rule set for local and bots throughout a tick,
            // even if a ritual is accepted during one actor's input.
            float gravity=MatchGravity,friction=MatchFriction;
            for(int i=0;i<actors.Count;i++){
                var a=actors[i];a.State.Tick(clock,dt);
                if(!a.State.Alive){if(!a.DeathPresented)Death(a);if(clock>=a.RespawnAt)Respawn(a);continue;}
                if(a.Local){
                    var wish=hud.Paused?Vector3.zero:cameraRig.FlatForward*movement.y+cameraRig.FlatRight*movement.x;
                    a.transform.rotation=Quaternion.LookRotation(cameraRig.FlatForward);
                    a.Step(wish,jumpQueued&&!hud.Paused,dashQueued&&!hud.Paused,dt,clock,gravity,friction,arena);
                    bool grounded=a.Controller.isGrounded;
                    if(grounded&&!localWasGrounded){effects.Play("landing",a.transform.position,.32f);cameraRig.Shake(.045f);}
                    localWasGrounded=grounded;
                    if(grounded){
                        stepDistance+=new Vector2(a.Velocity.x,a.Velocity.z).magnitude*dt;
                        if(stepDistance>2.15f){stepDistance=0;effects.Play("footstep_"+(1+stepIndex++%2),a.transform.position,.24f);}
                    }else stepDistance=0;
                    if(!hud.Paused&&Cursor.lockState==CursorLockMode.Locked){
                        if(castHeld){if(ChaosActive)chaosCombat.TryAttack(a,LiveEvent,Aim(),clock);else magic.TryCast(a,SelectedSpell,Aim(),clock);}
                        if(ritualQueued)TryLocalRitual(a);
                    }
                }else if(!ReviewControlled)Bot(a,dt,gravity,friction);
                if(a.transform.position.y<arena.Spec.killY)a.State.Eliminate();
            }
            jumpQueued=dashQueued=ritualQueued=false;
            Physics.SyncTransforms();if(ReviewControlled)ReviewFixedStep?.Invoke(clock);mapMechanics?.Tick(clock);magic.Tick(clock,dt);
            foreach(var a in actors)if(!a.State.Alive&&!a.DeathPresented)Death(a);
            foreach(var a in actors)if(a.State.Kills>=10){Finish(a.DisplayName);return;}
            if(remaining<=0){
                ArcaneActor best=actors[0];bool tie=false;
                foreach(var a in actors){if(a==best)continue;if(a.State.Kills>best.State.Kills||a.State.Kills==best.State.Kills&&a.State.Deaths<best.State.Deaths){best=a;tie=false;}
                    else if(a.State.Kills==best.State.Kills&&a.State.Deaths==best.State.Deaths)tie=true;}
                Finish(tie?"Empate":best.DisplayName);
            }
        }
        void Bot(ArcaneActor a,float dt,float gravity,float friction){
            ArcaneActor rival=null;float dist=999;
            foreach(var b in actors)if(b.State.Alive&&a.State.IsEnemy(b.State)){
                float d=Vector3.Distance(a.transform.position,b.transform.position);if(d<dist){dist=d;rival=b;}}
            if(!rival){a.Step(Vector3.zero,false,false,dt,clock,gravity,friction,arena);return;}
            var dir=rival.transform.position-a.transform.position;dir.y=0;var f=dir.normalized;var lateral=Vector3.Cross(Vector3.up,f);
            var wish=ChaosActive&&chaosCombat.CurrentBlade(a,LiveEvent,clock)?f*(dist>2.1f?1:0)+lateral*.30f:f*(dist>11?1:dist<5?-.6f:0)+lateral*Mathf.Sin(clock*.8f+a.Slot*3)*.65f;
            bool jump=false;
            var avoid=ritual.Avoid(a.transform.position,a);wish+=avoid;
            if(arena.Spec.hazards!=null)foreach(var h in arena.Spec.hazards){
                var away=a.transform.position-new Vector3(h.x,a.transform.position.y,h.z);float d=away.magnitude;
                if(d<h.r+1.85f&&d>.05f)wish+=away/d*(1.25f-Mathf.Clamp01((d-h.r)/1.85f)*.7f);
            }
            var test=a.transform.position+wish.normalized*3.0f;
            if(!arena.TryFloor(test.x,test.z,clock,out _))wish=-new Vector3(a.transform.position.x,0,a.transform.position.z).normalized;
            if(Physics.Raycast(a.Center,wish.normalized,out var obstruction,1.8f)&&obstruction.collider.GetComponentInParent<StructureView>()){
                wish=Vector3.Cross(Vector3.up,wish.normalized)*(a.Slot%2==0?-1:1);
                jump=obstruction.collider.bounds.max.y-a.transform.position.y<1.8f;
            }
            var face=dir.normalized;if(face.sqrMagnitude>.001f)a.transform.rotation=Quaternion.LookRotation(face);
            a.Step(wish,jump,false,dt,clock,gravity,friction,arena);
            if(clock<nextBotCast[a.Slot]||a.State.Stun>0)return;
            nextBotCast[a.Slot]=clock+.65f+UnityEngine.Random.value*.55f;
            if(ChaosActive){
                bool blade=chaosCombat.CurrentBlade(a,LiveEvent,clock);
                // Choose abstract event abilities with hysteresis, not on
                // every frame; both share the authority's charge/recovery.
                bool desired=blade?dist<4:dist<2.4f;
                if(desired!=blade)chaosCombat.TrySelect(a,LiveEvent,desired,clock);
                float reach=chaosCombat.CurrentBlade(a,LiveEvent,clock)?ChaosCombat.BladeReach:ChaosCombat.PulseReach;
                // Bots conserve the temporary optical charge until the
                // fictional ability can actually contact the arena target.
                if(Vector3.Distance(a.Center,rival.Center)<=reach)chaosCombat.TryAttack(a,LiveEvent,rival.Center,clock);
                TryBotRitual(a,dt);
                return;
            }
            int offset=UnityEngine.Random.Range(0,a.Loadout.Length);
            for(int n=0;n<a.Loadout.Length;n++){
                var spell=catalog.Spell(SpellIdAtSlot(a,(offset+n)%a.Loadout.Length));var s=spell.spec;
                if(s.type=="self"&&a.State.Hp>65)continue;if(s.type=="nova"&&dist>s.aoe)continue;
                if(s.type=="leap"||s.type=="wall")continue;
                if(s.type=="projectile"&&dist>s.range)continue;
                if(magic.TryCast(a,spell,rival.Center,clock))break;
            }
            TryBotRitual(a,dt);
        }
        void TryLocalRitual(ArcaneActor a){
            if(ritual.TryStart(a,clock,remaining))return;
            hud.Notify(RitualBlockReason(a));
        }
        string RitualBlockReason(ArcaneActor a){
            if(!a.State.Alive)return "Ritual: espere o retorno";
            if(a.State.Stun>0)return "Ritual: atordoado";
            if(a.State.RitualUsed)return "Ritual já usado nesta partida";
            if(a.State.RitualCharge<catalog.combat.ultimateKills)
                return $"Ritual: precise de {catalog.combat.ultimateKills} abates";
            if(remaining<6)return "Ritual: pouco tempo restante";
            if(!string.IsNullOrEmpty(ritual.ActiveId))return "Ritual: aguarde a catástrofe atual";
            return "Ritual indisponível";
        }
        void TryBotRitual(ArcaneActor a,float dt){
            int slot=a.Slot;
            if(slot<0||slot>=botUltReadyAt.Length)return;
            if(a.State.RitualCharge<catalog.combat.ultimateKills||a.State.RitualUsed||a.State.Stun>0||!string.IsNullOrEmpty(ritual.ActiveId)||remaining<6){
                botUltReadyAt[slot]=0;return;
            }
            if(botUltReadyAt[slot]<=0)botUltReadyAt[slot]=clock;
            bool humanReady=local&&local.State.Alive&&!local.State.RitualUsed&&local.State.RitualCharge>=catalog.combat.ultimateKills;
            if(humanReady||clock-botUltReadyAt[slot]<2.5f||UnityEngine.Random.value>=dt*.45f)return;
            if(ritual.TryStart(a,clock,remaining))hud.Notify($"{a.DisplayName} invocou o ritual");
        }
        void Death(ArcaneActor a){
            if(a.DeathPresented)return;
            if(clock-a.State.LastAttackTime<=6){
                var by=actors.Find(x=>x.State.Id==a.State.LastAttacker);
                if(by&&by.State.IsEnemy(a.State))by.State.CreditKill(a.State.LastAttackKind.StartsWith("ult_",StringComparison.Ordinal));
            }
            if(a.transform.position.y>arena.Spec.killY+1)FamiliarRagdoll.Spawn(a,actors);
            a.PresentDeath();a.RespawnAt=clock+catalog.player.respawnTime;
            if(a==local)cameraRig.Shake(.5f);
        }
        void Respawn(ArcaneActor a){
            Vector3 best=arena.Spawn(a.Slot);float bestScore=-999;
            for(int i=0;i<arena.Spec.spawns.Length;i++){
                var pos=arena.Spawn(i);float score=999;
                foreach(var other in actors)if(other!=a&&other.State.Alive)score=Mathf.Min(score,Vector3.Distance(pos,other.transform.position));
                if(score>bestScore){best=pos;bestScore=score;}
            }
            a.Respawn(best);if(a==local)cameraRig.ResetLook();
        }
        void Finish(string winner){
            Playing=false;Finished=true;Winner=winner;liveEvents?.Dispose();liveEvents=null;chaosCombat?.Dispose();chaosCombat=null;chaosWorldRules?.Clear();chaosWorldRules=null;ritual.Clear();magic.Reset();mapMechanics?.Clear();Pointer(false);hud.ShowResult(winner);
        }
        void BindDestructibleStructures(){
            if(!arena)return;
            foreach(var st in arena.structures)StructureDestructibleBootstrap.TryBind(st);
            // Spell-created cover (ice walls, etc.) lives in Cover, not structures[].
            if(arena.Cover!=null)
                foreach(var st in arena.Cover)StructureDestructibleBootstrap.TryBind(st);
        }
        void OnDestroy(){chaosCombat?.Dispose();chaosWorldRules?.Clear();liveEvents?.Dispose();if(graphics)graphics.Changed-=OnGraphicsChanged;input?.Dispose();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
}
