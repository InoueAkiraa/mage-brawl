using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using BrawlArcano.Core;
static class Program
{
    static int count;
    static void Assert(bool ok,string label){if(!ok)throw new Exception(label);count++;}
    static void Near(float a,float b,string label,float tolerance=.01f)=>Assert(Math.Abs(a-b)<tolerance,label+" "+a+" != "+b);
    static void Main(string[] args)
    {
        var root=args[0];var opts=new JsonSerializerOptions{IncludeFields=true};
        var book=JsonSerializer.Deserialize<SpellBook>(File.ReadAllText(Path.Combine(root,"client/data/spells.json")),opts);
        GameData.Validate(book);Assert(book.spells.Length==24,"spell catalog");
        foreach(var p in book.presets)Assert(GameData.ResolveLoadout(book,p.spells).SequenceEqual(p.spells),"preset "+p.id);
        Assert(GameData.ResolveLoadout(book,new[]{"water_wave","fire_fan","water_tide","not_a_spell"})[1]=="water_wave","one per element");
        var generated=Path.Combine(root,"unity/Assets/BrawlArcano/Generated/Data/arenas");
        foreach(var path in Directory.GetFiles(generated,"*.json")){
            var a=JsonSerializer.Deserialize<ArenaSpec>(File.ReadAllText(path),opts);GameData.Validate(a);
            Assert(a.spawns.Length>=4,"spawns "+a.id);
            Assert(!ArenaMath.TryFloor(a,200,200,0,out _),"void "+a.id);
            foreach(var f in a.floors.Where(f=>f.move!=null)){
                ArenaMath.Offset(f,0,out var x,out var z);
                ArenaMath.Offset(f,f.move.period,out var x1,out var z1);
                Near(x,x1,"platform cycle x");Near(z,z1,"platform cycle z");
            }
            foreach(var s in a.structures)Near(ArenaMath.SurfaceDistance(s,s.x,s.z),0,"center "+s.id);
        }
        var fire=GameData.Spell(book,"fire");var water=GameData.Spell(book,"water");var thunder=GameData.Spell(book,"thunder");
        var ice=GameData.Spell(book,"ice");var light=GameData.Spell(book,"light");
        CombatState Actor(string id,int team)=>new CombatState(id,team,book.player,book.combat,book.spells.Select(s=>s.id));
        var a1=Actor("a",1);var rival=Actor("b",2);var ally=Actor("c",1);
        var lava=Actor("lava-test",1);lava.ApplyEnvironmentalBurn(12,1.5f);
        Near(lava.Burn,1.5f,"lava refresh");lava.Tick(.5f,.5f);Near(lava.Hp,book.player.maxHp-6,"lava half second damage");
        Assert(lava.BurnBy==""&&lava.LastAttacker=="","neutral lava ownership");lava.Soak();Near(lava.Burn,0,"water extinguishes lava burn");
        Assert(!a1.IsEnemy(ally)&&a1.IsEnemy(rival),"team rules");
        Assert(a1.TryCast(fire,1),"cast");Near(a1.Mana,100-fire.cost,"mana");
        Assert(a1.CanCast(water,1.1f)==CastRejection.Recovery,"global recovery");
        Assert(a1.CanCast(fire,1.4f)==CastRejection.Cooldown,"per-spell cooldown");
        Assert(a1.TryCast(water,1.4f),"other spell after recovery");a1.Tick(4,2);Near(a1.Mana,92,"regen + costs");
        rival.Hit(fire,fire.damage,"a",1);Assert(rival.Burn>0,"burn");
        rival.Tick(1.5f,.5f);Near(rival.Hp,100-fire.damage-fire.burn.dps*.5f,"burn tick");
        rival.Hit(water,water.damage,"a",1.5f);Assert(rival.Burn==0&&rival.Wet>0,"water extinguishes");
        var hit=rival.Hit(thunder,thunder.damage,"a",2);
        Near(hit.Damage,thunder.damage+book.combat.wetThunderBonus,"conduct damage");Assert(hit.Reaction==Reaction.Conduct&&rival.Wet==0,"conduct consumes wet");
        rival.Respawn();rival.Soak();hit=rival.Hit(ice,ice.damage,"a",10);Assert(hit.Reaction==Reaction.Freeze&&rival.Frozen>0,"wet ice freezes");
        rival.Hit(fire,fire.damage,"a",10.1f);Assert(rival.Frozen==0&&rival.Slow==0,"fire thaws");
        rival.Respawn();rival.Soak();hit=rival.Hit(fire,fire.damage,"a",20);Assert(hit.Reaction==Reaction.Steam,"steam");
        rival.Tick(20.5f,.5f);Near(rival.Hp,100-fire.damage-fire.burn.dps*book.combat.wetBurnMultiplier*.5f,"reduced burn");
        rival.Heal(light.heal);Assert(rival.Burn==0&&rival.Wet==0,"heal cleanses");
        rival.ApplyShield(GameData.Spell(book,"light_barrier").shield);Near(rival.Damage(20,"a",22),20*GameData.Spell(book,"light_barrier").shield.mult,"barrier");
        Near(rival.KnockScale(23),1,"first knock");Near(rival.KnockScale(23.1f),book.combat.knockRepeatMultiplier,"repeat knock");
        rival.Respawn();rival.Hit(thunder,1,"a",30);var stun=rival.Stun;rival.Hit(thunder,1,"a",30.1f);Near(rival.Stun,stun,"control immunity");
        rival.Damage(1000,"a",31);Assert(!rival.Alive&&rival.Deaths==1,"death");rival.Respawn();Assert(rival.Alive&&rival.Deaths==1,"respawn resets state not stats");
        Assert(!a1.TryRitual(),"ritual gated");a1.CreditKill(true);Assert(a1.RitualCharge==0,"no ritual kill charge");
        for(int i=0;i<book.combat.ultimateKills;i++)a1.CreditKill(false);
        Assert(a1.TryRitual()&&!a1.TryRitual(),"one ritual per match");
        var look30=new LookDynamics();var look120=new LookDynamics();
        look30.Reset(359,0);look120.Reset(359,0);
        look30.Add(20,15);look120.Add(20,15);
        look30.Step(1f/30);for(int i=0;i<4;i++)look120.Step(1f/120);
        Near(LookDynamics.Delta(look30.Yaw,look120.Yaw),0,"mouse at 30/120 Hz",.002f);
        Near(look30.Pitch,look120.Pitch,"pitch at 30/120 Hz",.002f);
        Near(look30.TargetYaw,1.4f,"yaw wraps without losing mouse delta");
        var flick=new LookDynamics();flick.Reset(12,0);flick.Add(1250,1200);flick.Step(.004f);
        Assert(Math.Abs(LookDynamics.Delta(flick.Yaw,flick.TargetYaw))<=LookDynamics.MaxYawLag+.001f,"bounded flick lag");
        Assert(Math.Abs(flick.Pitch-flick.TargetPitch)<=LookDynamics.MaxPitchLag+.001f,"bounded pitch lag");
        Near(flick.TargetPitch,-86,"pitch safety limit");
        for(int i=0;i<20;i++)flick.Step(1f/120);
        Near(LookDynamics.Delta(flick.Yaw,flick.TargetYaw),0,"flick settles",.002f);
        flick.Reset(54,17);flick.Add(float.NaN,0);Near(flick.TargetYaw,54,"invalid input ignored");
        Near(flick.Pitch,17,"respawn/review reset immediate");
        Console.WriteLine("CORE TEST PASS: "+count+" assertions");
    }
}
