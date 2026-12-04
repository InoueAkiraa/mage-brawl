using System;
using System.Collections.Generic;

namespace BrawlArcano.Core
{
    public enum CastRejection { None, Dead, Stunned, NotEquipped, Mana, Cooldown, Recovery }
    public enum Reaction { None, Conduct, Steam, Freeze }
    public readonly struct HitResult {
        public readonly float Damage; public readonly Reaction Reaction;
        public HitResult(float damage,Reaction reaction){Damage=damage;Reaction=reaction;}
    }
    // State belongs to the session authority. Renderers never decide damage.
    public sealed class CombatState
    {
        readonly PlayerSpec player;
        readonly CombatSpec rules;
        readonly Dictionary<string,float> ready = new Dictionary<string,float>(StringComparer.Ordinal);
        readonly HashSet<string> equipped;
        float recoveryAt, controlAt, knockAt = -1000, burnDps, burnAccumulator, shieldMult=1;
        public string Id {get;}
        public int Team {get;}
        public float Hp {get;private set;}
        public float Mana {get;private set;}
        public bool Alive => Hp > 0;
        public float Wet {get;private set;}
        public float Burn {get;private set;}
        public float Slow {get;private set;}
        public float SlowMultiplier {get;private set;}=1;
        public string SlowKind {get;private set;}="";
        public float Stun {get;private set;}
        public float Frozen {get;private set;}
        public float Shield {get;private set;}
        public string BurnBy {get;private set;}="";
        public string LastAttacker {get;private set;}="";
        public string LastAttackKind {get;private set;}="";
        string burnKind="burn";
        public float LastAttackTime {get;private set;}=-1000;
        public int Kills {get;private set;}
        public int Deaths {get;private set;}
        public int RitualCharge {get;private set;}
        public bool RitualUsed {get;private set;}

        public CombatState(string id,int team,PlayerSpec player,CombatSpec rules,IEnumerable<string> loadout)
        {
            Id=id;Team=team;this.player=player;this.rules=rules;equipped=new HashSet<string>(loadout,StringComparer.Ordinal);
            Respawn();
        }
        public void Respawn()
        {
            Hp=player.maxHp;Mana=player.maxMana;Wet=Burn=Slow=Stun=Frozen=Shield=0;SlowMultiplier=shieldMult=1;SlowKind="";
            BurnBy=LastAttacker=LastAttackKind="";LastAttackTime=-1000;burnDps=burnAccumulator=0;
            ready.Clear();recoveryAt=controlAt=0;knockAt=-1000;
        }
        public float Remaining(string spell,float now) => ready.TryGetValue(spell,out var t)?Math.Max(0,t-now):0;
        public float Recovery(float now)=>Math.Max(0,recoveryAt-now);
        public CastRejection CanCast(SpellSpec s,float now)
        {
            if(!Alive)return CastRejection.Dead;
            if(Stun>0)return CastRejection.Stunned;
            if(s==null||!equipped.Contains(s.id))return CastRejection.NotEquipped;
            if(Mana<s.cost)return CastRejection.Mana;
            if(Remaining(s.id,now)>0)return CastRejection.Cooldown;
            if(Recovery(now)>0)return CastRejection.Recovery;
            return CastRejection.None;
        }
        public bool TryCast(SpellSpec s,float now)
        {
            if(CanCast(s,now)!=CastRejection.None)return false;
            Mana-=s.cost;ready[s.id]=now+s.cooldown;recoveryAt=now+rules.castRecovery;return true;
        }
        public bool IsEnemy(CombatState other)=>other!=null&&other!=this&&other.Team!=Team;
        public float Damage(float amount,string by,float now,string kind="")
        {
            if(!Alive||!GameData.Finite(amount)||amount<=0)return 0;
            amount*=Shield>0?shieldMult:1;
            var applied=Math.Min(Hp,amount);Hp-=applied;
            Tag(by,now,kind);
            if(!Alive)Deaths++;
            return applied;
        }
        public void Tag(string by,float now,string kind=""){if(!string.IsNullOrEmpty(by)&&by!=Id){LastAttacker=by;LastAttackTime=now;if(!string.IsNullOrEmpty(kind))LastAttackKind=kind;}}
        public void Soak(){Wet=rules.wetTime;Extinguish();}
        /// <summary>Canonical lava keeps the existing burn refreshed. It never
        /// creates a player attacker or bypasses shielding and the fixed tick cadence.</summary>
        public void ApplyEnvironmentalBurn(float dps,float duration){
            if(!Alive||dps<=0||duration<=0)return;
            Burn=Math.Max(Burn,duration);burnDps=Math.Max(burnDps,dps);BurnBy="";burnKind="lava";
        }
        void Extinguish(){Burn=burnDps=burnAccumulator=0;BurnBy="";}
        public void ClearSlow(){Slow=0;SlowMultiplier=1;SlowKind="";}
        public void ApplySlow(float mult,float time,string kind)
        {
            if(time<=0)return;
            if(Slow<=0||mult<SlowMultiplier){SlowMultiplier=mult;Slow=time;SlowKind=kind;}
            else if(mult==SlowMultiplier){Slow=Math.Max(Slow,time);SlowKind=kind;}
        }
        void ApplyStun(float time,float now,bool freeze=false)
        {
            if(time<=0||now<controlAt)return;
            Stun=time;if(freeze)Frozen=time;controlAt=now+time+rules.controlImmunity;
        }
        public void Heal(float amount)
        {
            if(!Alive)return;
            Hp=Math.Min(player.maxHp,Hp+Math.Max(0,amount));Wet=0;Extinguish();ClearSlow();
            if(Frozen>0){Frozen=Stun=0;}
        }
        public void ApplyShield(ShieldSpec s)
        {
            if(s==null||s.time<=0||!Alive)return;
            Shield=Math.Max(Shield,s.time);shieldMult=Math.Max(0,Math.Min(1,s.mult));
        }
        public HitResult Hit(SpellSpec def,float amount,string by,float now,float scale=1,bool control=true,bool allowStun=true)
        {
            if(!Alive)return new HitResult(0,Reaction.None);
            var reaction=Reaction.None;
            if(control&&def.element=="water")Soak();
            if(control&&def.element=="thunder"&&Wet>0&&amount>0){amount+=rules.wetThunderBonus;Wet=0;reaction=Reaction.Conduct;}
            bool wetFire=control&&def.element=="fire"&&Wet>0;
            bool hotIce=control&&def.element=="ice"&&Burn>0;
            if(control&&def.element=="fire"){
                if(Frozen>0){Frozen=Stun=0;}
                if(SlowKind=="ice")ClearSlow();
                if(wetFire){Wet=0;reaction=Reaction.Steam;}
            }
            if(hotIce){Extinguish();reaction=Reaction.Steam;}
            float damage=Damage(amount,by,now,def.id);
            if(!Alive||!control)return new HitResult(damage,reaction);
            if(def.burn!=null&&def.burn.time>0){
                var dps=def.burn.dps*(wetFire?rules.wetBurnMultiplier:1);
                if(Burn<=0||dps>=burnDps){Burn=Math.Max(Burn,def.burn.time*scale);burnDps=dps;BurnBy=by;burnKind=def.id!=null&&def.id.StartsWith("ult_")?def.id:"burn";}
            }
            if(def.slow!=null&&def.slow.time>0)ApplySlow(hotIce?.82f:def.slow.mult,def.slow.time*scale*(hotIce?.5f:1),def.element);
            if(def.element=="ice"&&Wet>0&&!hotIce&&scale>=.8f){
                Wet=0;ApplyStun(rules.wetFreezeTime,now,true);reaction=Reaction.Freeze;
            }
            if(allowStun&&def.stun>0)ApplyStun(def.stun*scale,now);
            return new HitResult(damage,reaction);
        }
        public float KnockScale(float now)
        {
            var scale=now-knockAt<rules.knockWindow?rules.knockRepeatMultiplier:1;
            knockAt=now;return scale;
        }
        public void Tick(float now,float dt)
        {
            if(!Alive||dt<=0)return;
            Mana=Math.Min(player.maxMana,Mana+player.manaRegen*dt);
            Wet=Math.Max(0,Wet-dt);Stun=Math.Max(0,Stun-dt);Frozen=Math.Max(0,Frozen-dt);Shield=Math.Max(0,Shield-dt);
            Slow=Math.Max(0,Slow-dt);if(Slow<=0)ClearSlow();
            if(Burn>0){
                // Fixed half-second ticks: same cadence as the server.
                burnAccumulator+=Math.Min(Burn,dt);Burn=Math.Max(0,Burn-dt);
                while(burnAccumulator>=.5f&&Alive){burnAccumulator-=.5f;Damage(burnDps*.5f,BurnBy,now,burnKind);}
                if(Burn<=0)Extinguish();
            }
        }
        public void CreditKill(bool ritual)
        { Kills++;if(!ritual&&!RitualUsed)RitualCharge=Math.Min(rules.ultimateKills,RitualCharge+1); }
        public bool TryRitual()
        {
            if(!Alive||Stun>0||RitualUsed||RitualCharge<rules.ultimateKills)return false;
            RitualUsed=true;RitualCharge=0;return true;
        }
        public void Eliminate(){if(Alive){Hp=0;Deaths++;}}
    }
}
