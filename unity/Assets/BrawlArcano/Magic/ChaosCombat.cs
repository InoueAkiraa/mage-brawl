using System;
using System.Collections.Generic;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Player;
using BrawlArcano.VFX;
using UnityEngine;

namespace BrawlArcano.Magic {
    /// <summary>Opt-in temporary virtual-light abilities. The event is the
    /// only authority for eligibility. This private charge bank is never
    /// inserted into spell loadouts, mana, spell recovery or canonical JSON.
    /// The two deliberately impossible implements use abstract game rules;
    /// no firearm, ammunition, real weapon operation or physical blade.</summary>
    public sealed class ChaosCombat:IDisposable {
        public const string EventId="chaos_relics",PulseId="chaos_pulse",BladeId="chaos_blade",NeutralElement="chaos_neutral";
        public const float Capacity=100,Regeneration=20,PulseCharge=28,BladeCharge=34,
            PulseCadence=.92f,BladeCadence=1.05f,PulseReach=17,BladeReach=2.8f,
            PulseDamage=13,BladeDamage=23,SelectionDelay=.30f;
        sealed class Bank {
            public float Charge=Capacity;
            public float Updated,Ready,SelectReady;
            public bool Blade;
        }
        readonly SpellCombat magic;
        readonly ArcaneFx fx;
        readonly ArcaneCamera presentationCamera;
        readonly IReadOnlyList<ArcaneActor> actors;
        readonly Dictionary<ArcaneActor,Bank> banks=new Dictionary<ArcaneActor,Bank>();
        readonly SpellAsset pulse,blade;
        uint seed;
        float start;
        bool active,disposed;
        public event Action<ArcaneActor,bool> AttackConfirmed;
        // true = fictional crescent, false = fictional prismatic projection
        public event Action<ArcaneActor,bool> EquipmentChanged;
        public ChaosCombat(SpellCombat magic,ArcaneFx fx,IReadOnlyList<ArcaneActor> actors,ArcaneCamera presentationCamera=null){
            this.magic=magic??throw new ArgumentNullException(nameof(magic));
            this.fx=fx;this.presentationCamera=presentationCamera;this.actors=actors??throw new ArgumentNullException(nameof(actors));
            // Offline descriptors are internal adapters for the existing damage
            // path, not real spells and never passed to CombatState.TryCast.
            pulse=Descriptor(PulseId,"Pulso prismático","#68EFF9",PulseDamage,18,.28f,PulseReach,3.0f,.65f);
            blade=Descriptor(BladeId,"Crescente óptico","#F1A9FF",BladeDamage,31,.64f,BladeReach,5.2f,1.0f);
        }
        static SpellAsset Descriptor(string id,string label,string color,float damage,float structure,float radius,float range,float knock,float lift){
            var s=ScriptableObject.CreateInstance<SpellAsset>();s.name="Temporary optical game contact • "+id;s.hideFlags=HideFlags.DontSave;
            s.spec=new SpellSpec{id=id,name=label,element=NeutralElement,color=color,type="event_contact",damage=damage,structure=structure,
                radius=radius,range=range,knock=knock,lift=lift};
            return s;
        }
        public static bool IsActive(LiveEventFrame frame,float now){
            if(frame.Spec==null||frame.Spec.Id!=EventId||frame.Phase!=LiveEventPhase.Active||!GameData.Finite(now))return false;
            float first=frame.Start+frame.Spec.Warning,limit=first+frame.Spec.Duration;
            return now>=first&&now<limit;
        }
        /// <summary>INITIAL seeded choice only. After activation use
        /// CurrentBlade to read the authoritative shared-bank selection.</summary>
        public static bool BladeFor(ArcaneActor actor,LiveEventFrame frame)=>actor&&((unchecked(frame.Seed+(uint)actor.Slot)&1u)!=0);
        static float Cost(bool blade)=>blade?BladeCharge:PulseCharge;
        static float Cadence(bool blade)=>blade?BladeCadence:PulseCadence;
        bool Owns(ArcaneActor a){
            if(!a||a.State==null)return false;
            for(int i=0;i<actors.Count;i++)if(actors[i]==a)return true;
            return false;
        }
        /// <summary>Called even when nobody attempts an attack. Interruption,
        /// recovery and lobby therefore discard event-owned charge/timing and
        /// optical effects immediately, leaving any pre-existing magic alone.</summary>
        public void Tick(LiveEventFrame frame,float now){
            if(disposed||!IsActive(frame,now)){Clear();return;}
            if(active&&start==frame.Start&&seed==frame.Seed)return;
            Clear();active=true;start=frame.Start;seed=frame.Seed;
            if(fx)fx.BeginChaosAttacks();
        }
        Bank ReadBank(ArcaneActor actor,LiveEventFrame frame,float now){
            Tick(frame,now);
            if(!active||!Owns(actor))return null;
            if(!banks.TryGetValue(actor,out var b)){
                b=new Bank{Updated=now,Ready=now,SelectReady=now,Blade=BladeFor(actor,frame)};
                banks.Add(actor,b);
            }
            // Charging uses the simulation clock, not Time.time or the
            // graphics tier; respawn does not refill event charge for free.
            if(now>b.Updated){b.Charge=Mathf.Min(Capacity,b.Charge+(now-b.Updated)*Regeneration);b.Updated=now;}
            return b;
        }
        public float Charge(ArcaneActor actor,LiveEventFrame frame,float now)=>ReadBank(actor,frame,now)?.Charge??0;
        public bool CurrentBlade(ArcaneActor actor,LiveEventFrame frame,float now)=>ReadBank(actor,frame,now)?.Blade??false;
        /// <summary>Switch between the two fantastical optical implements.
        /// No additional resource/recovery slot, no refill. Even switching
        /// during an existing action delay can only extend readiness,
        /// never bring the next accepted attack forward. The short select
        /// latch prevents repeated visual replacement on held input.</summary>
        public bool TrySelect(ArcaneActor actor,LiveEventFrame frame,bool blade,float now){
            var b=ReadBank(actor,frame,now);
            if(b==null||!actor.State.Alive||actor.State.Stun>0||!magic.SuppressPlayerMagic||b.Blade==blade
                ||now<b.Updated||now<b.SelectReady)return false;
            b.Blade=blade;b.SelectReady=now+SelectionDelay;b.Ready=Mathf.Max(b.Ready,b.SelectReady);
            EquipmentChanged?.Invoke(actor,blade);return true;
        }
        public float Remaining(ArcaneActor actor,LiveEventFrame frame,float now){
            var b=ReadBank(actor,frame,now);
            if(b==null)return 0;
            float chargeWait=Mathf.Max(0,Cost(b.Blade)-b.Charge)/Regeneration;
            return Mathf.Max(chargeWait,Mathf.Max(0,b.Ready-now));
        }
        public bool TryAttack(ArcaneActor actor,LiveEventFrame frame,Vector3 aim,float now){
            var b=ReadBank(actor,frame,now);
            if(b==null||!actor.State.Alive||actor.State.Stun>0||now<b.Updated||now<b.Ready
                ||!GameData.Finite(aim.x)||!GameData.Finite(aim.y)||!GameData.Finite(aim.z))return false;
            bool useBlade=b.Blade;float cost=Cost(useBlade);
            if(b.Charge<cost)return false;
            // Contact/miss both consume charge only once the temporary
            // ability was accepted. An event-end rejection is a no-op.
            if(!magic.TryChaosContact(actor,useBlade?blade:pulse,aim,now,useBlade,actor.Local?presentationCamera:null))return false;
            b.Charge=Mathf.Max(0,b.Charge-cost);b.Ready=now+Cadence(useBlade);
            AttackConfirmed?.Invoke(actor,useBlade);return true;
        }
        public void Clear(){
            if(!active&&banks.Count==0)return;
            active=false;banks.Clear();if(fx)fx.ClearChaosAttacks();
        }
        public void Dispose(){
            if(disposed)return;Clear();disposed=true;
            if(pulse)UnityEngine.Object.Destroy(pulse);if(blade)UnityEngine.Object.Destroy(blade);
        }
    }
}
