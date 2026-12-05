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
        var schedule=new LiveEventSchedule("sky",401);
        var same=new LiveEventSchedule("sky",401);
        Near(schedule.NextTime,same.NextTime,"deterministic event first time");
        Assert(schedule.NextTime>=30&&schedule.NextTime<=40,"event warning delay");
        Assert(!schedule.Tick(10,170,false,true).IsActive,"no early world event");
        Assert(!schedule.TryStart("sky_windturn",0,8,false),"no event in short match");
        Assert(!new LiveEventSchedule("forest",1).TryStart("sky_tide",0,180,false),"arena event scoping");
        var seen=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<3;i++){
            float t=schedule.NextTime;
            var e=schedule.Tick(t,180,false,true);var f=same.Tick(t,180,false,true);
            Assert(e.IsActive&&e.Phase==LiveEventPhase.Warning&&e.Spec.Id==f.Spec.Id&&e.Seed==f.Seed,"stable lottery and phase");
            Assert(seen.Add(e.Spec.Id),"no repeats");
            Near(e.Gravity,1,"warning does not change gravity");
            float at=t+e.Spec.Warning+1;
            var a=schedule.Tick(at,180,false,true);Assert(a.Phase==LiveEventPhase.Active&&a.Intensity>.9f,"active after telegraph");
            Near(a.Gravity,e.Spec.Gravity,"authoritative gravity");
            var r=schedule.Tick(t+e.Spec.Warning+e.Spec.Duration+e.Spec.Recovery*.5f,180,false,true);
            Assert(r.Phase==LiveEventPhase.Recovery&&r.Intensity>.4f&&r.Intensity<.6f,"smooth recovery");
            float end=t+e.Spec.Total+.01f;
            Assert(!schedule.Tick(end,180,false,true).IsActive,"event expires");same.Tick(end,180,false,true);
            Near(schedule.NextTime,same.NextTime,"same deterministic cooldown");
        }
        Assert(!schedule.Tick(900,180,false,true).IsActive&&schedule.EventsStarted==3,"one occurrence per event");
        var interrupt=new LiveEventSchedule("sky",7);
        Assert(interrupt.TryStart("sky_windturn",0,180,false),"manual authority trigger");
        Assert(!interrupt.TryStart("sky_tide",1,179,false),"exclusive event");
        Assert(!interrupt.Tick(5,175,true,true).IsActive,"ritual interrupts active event");
        Assert(!interrupt.Tick(90,90,true,true).IsActive,"blocked schedule");
        Assert(!interrupt.Tick(91,89,false,true).IsActive&&interrupt.NextTime>=99,"post-ritual buffer");
        Near(interrupt.Current(91).Gravity,1,"no persistent modifier");
        var citadelSchedule=new LiveEventSchedule("island",401);
        var citadelSeen=new System.Collections.Generic.HashSet<string>();
        Assert(LiveEventCatalog.ForArena("island").Length==3&&LiveEventCatalog.ForArena("sky").Length==3,"six implemented world events");
        Assert(!citadelSchedule.TryStart("sky_tide",0,180,false),"Citadel cannot receive Sky event");
        for(int i=0;i<3;i++){
            float t=citadelSchedule.NextTime;var e=citadelSchedule.Tick(t,180-t,false,true);
            Assert(e.IsActive&&e.Spec.Arena=="island"&&citadelSeen.Add(e.Spec.Id),"Citadel selection without repeats");
            Near(e.Gravity,1,"Citadel warning safety");
            var active=citadelSchedule.Tick(t+e.Spec.Warning+1,180-t,false,true);
            Near(active.Gravity,e.Spec.Gravity,"Citadel event rule");
            Assert(!citadelSchedule.Tick(t+e.Spec.Total+.02f,180-t,false,true).IsActive,"Citadel expiration");
        }
        Assert(citadelSeen.SetEquals(new[]{"citadel_alignment","citadel_parade","citadel_festival"}),"all Citadel event IDs");
        // All six arenas have their own complete deterministic lottery.
        var allLive=new System.Collections.Generic.HashSet<string>();
        foreach(var arena in new[]{"island","sky","forest","glacier","volcano","traps"}){
            var defs=LiveEventCatalog.ForArena(arena);
            Assert(defs.Length==3,"exactly three live events: "+arena);
            var a=new LiveEventSchedule(arena,401);var b=new LiveEventSchedule(arena,401);
            var ids=new System.Collections.Generic.HashSet<string>();
            for(int k=0;k<3;k++){
                float t=a.NextTime;var f=a.Tick(t,180,false,true);var g=b.Tick(t,180,false,true);
                Assert(f.IsActive&&f.Spec.Arena==arena&&f.Spec.Id==g.Spec.Id&&f.Seed==g.Seed,"stable arena lottery "+arena);
                Assert(ids.Add(f.Spec.Id)&&allLive.Add(f.Spec.Id),"globally unique event id");
                Near(f.Friction,1,"warning friction unchanged");Near(f.Gravity,1,"warning gravity unchanged");
                var c=a.Tick(t+f.Spec.Warning+1.5f,180,false,true);
                Near(c.Gravity,f.Spec.Gravity,"active gravity");Near(c.Friction,f.Spec.Friction,"active friction");
                var rec=a.Tick(t+f.Spec.Warning+f.Spec.Duration+f.Spec.Recovery*.5f,180,false,true);
                Assert(rec.Phase==LiveEventPhase.Recovery,"recovery");
                Near(rec.Gravity,(1+f.Spec.Gravity)*.5f,"gravity smooth recovery");Near(rec.Friction,(1+f.Spec.Friction)*.5f,"friction smooth recovery");
                Assert(!a.Tick(t+f.Spec.Total+.1f,180,false,true).IsActive,"natural expiration");b.Tick(t+f.Spec.Total+.1f,180,false,true);
                Near(a.NextTime,b.NextTime,"deterministic cooldown");
            }
        }
        Assert(allLive.Count==18,"all 18 live events are unique");
        // Pin the pre-chaos seed sequence including RNG draws and cooldown.
        var legacy=new LiveEventSchedule("sky",401);
        var legacyIds=new[]{"sky_tide","sky_leviathans","sky_windturn"};
        var legacySeeds=new uint[]{184555057,3193234939,3106779158};
        var legacyCooldowns=new[]{29f,33f,32f};
        Near(legacy.NextTime,39,"normal initial delay unchanged");
        for(int i=0;i<3;i++){
            float t=legacy.NextTime;var e=legacy.Tick(t,1000-t,false,true);
            Assert(e.Spec.Id==legacyIds[i]&&e.Seed==legacySeeds[i],"legacy event order and seed");
            float end=t+e.Spec.Total+.1f;legacy.Tick(end,1000-end,false,true);
            Near(legacy.NextTime-end,legacyCooldowns[i],"legacy cooldown");
        }
        Assert(legacy.EventsStarted==3&&!legacy.Tick(900,1000,false,true).IsActive,"normal rotation remains three");

        var anomalyIds=new[]{"chaos_relics","chaos_shuffle","chaos_swap"};
        var anomalies=anomalyIds.Select(LiveEventCatalog.Find).ToArray();
        Assert(anomalies.All(s=>s!=null&&s.Arena=="*")&&anomalies[0].Duration==18f&&
            anomalies[1].Duration==18f&&anomalies[2].Duration==16f,"three distinct global chaos definitions");
        Assert(anomalies[0].ActiveText.Contains("I · Inspecionar")&&anomalies[0].ActiveText.Contains("Atacar"),"equipment anomaly rule disclosure");
        Assert(anomalies[1].Title=="GRIMÓRIO EMBARALHADO"&&anomalies[1].ActiveText.Contains("recargas intactas"),"shuffle rule disclosure");
        Assert(anomalies[2].Title=="TROCA DE DESTINOS"&&anomalies[2].ActiveText.Contains("seguras"),"swap rule disclosure");
        Assert(LiveEventCatalog.ForArena("*").Length==0&&LiveEventCatalog.ForArena("unknown",true).Length==0,"wildcard is not a standalone arena");
        Assert(!new LiveEventSchedule("unknown",7,chaos:true).TryStart(anomalyIds[0],0,180,false),"no unknown-map chaos");
        foreach(var arena in new[]{"island","sky","forest","glacier","volcano","traps"}){
            var defs=LiveEventCatalog.ForArena(arena);var extended=LiveEventCatalog.ForArena(arena,chaos:true);
            Assert(defs.Length==3&&extended.Length==6&&extended.Take(3).SequenceEqual(defs)&&
                extended.Skip(3).SequenceEqual(anomalies),"all three global anomalies eligible only when opt-in "+arena);
            foreach(var anomaly in anomalies){
                Assert(!new LiveEventSchedule(arena,401).TryStart(anomaly.Id,0,180,false),"chaos explicit gate off "+arena);
                var direct=new LiveEventSchedule(arena,411,chaos:true);
                Assert(!direct.TryStart(anomaly.Id,0,180,true),"ritual vetoes chaos "+arena);
                Assert(!direct.TryStart(anomaly.Id,0,anomaly.Total+1.99f,false),"chaos cannot start near match end "+arena);
                Assert(direct.TryStart(anomaly.Id,0,anomaly.Total+2,false),"any chaos review on each real arena "+arena);
                Assert(!direct.TryStart(defs[0].Id,1,180,false),"chaos excludes local overlap "+arena);
                Assert(!direct.TryStart(anomalies.First(v=>v!=anomaly).Id,1,180,false),"chaos excludes another global overlap");
                var frame=direct.Current(0);Assert(frame.IsActive&&frame.Spec==anomaly&&frame.Phase==LiveEventPhase.Warning,"chaos warning "+arena);
                Near(frame.Gravity,1,"chaos warning gravity");Near(frame.Friction,1,"chaos warning friction");
                frame=direct.Tick(anomaly.Warning+1,180,false,false);
                Assert(frame.Phase==LiveEventPhase.Active&&frame.Intensity>.99f,"chaos active");
                Near(frame.Gravity,1,"chaos active gravity");Near(frame.Friction,1,"chaos active friction");
                frame=direct.Tick(anomaly.Warning+anomaly.Duration+anomaly.Recovery*.5f,180,false,false);
                Assert(frame.Phase==LiveEventPhase.Recovery&&frame.Intensity>.4f&&frame.Intensity<.6f,"chaos smooth recovery");
                Near(frame.Gravity,1,"chaos recovery gravity");Near(frame.Friction,1,"chaos recovery friction");
                frame=direct.Tick(anomaly.Total+.01f,180,false,false);
                Assert(!frame.IsActive&&frame.Phase==LiveEventPhase.Idle&&frame.Intensity==0,"chaos restoration");
                Near(frame.Gravity,1,"chaos idle gravity");Near(frame.Friction,1,"chaos idle friction");
            }
            // A long synthetic clock proves all four entries; actual short
            // matches may end before later entries fit, by design.
            var a=new LiveEventSchedule(arena,793,chaos:true);var b=new LiveEventSchedule(arena,793,chaos:true);
            var ids=new System.Collections.Generic.HashSet<string>();int globals=0;
            for(int k=0;k<4;k++){
                Near(a.NextTime,b.NextTime,"chaos stable cooldown");
                float t=a.NextTime;var e=a.Tick(t,1000-t,false,true);var f=b.Tick(t,1000-t,false,true);
                Assert(e.IsActive&&e.Spec.Id==f.Spec.Id&&e.Seed==f.Seed&&e.Phase==LiveEventPhase.Warning,"stable chaos lottery and seed "+arena);
                Assert((e.Spec.Arena==arena||anomalies.Contains(e.Spec))&&ids.Add(e.Spec.Id),"chaos queue contains only local and eligible wildcard");
                if(e.Spec.Arena=="*")globals++;
                Assert(!a.TryStart(anomalyIds[0],t,1000-t,false),"queue cannot overlap chaos");
                float end=t+e.Spec.Total+.1f;
                Assert(!a.Tick(end,1000-end,false,true).IsActive&&!b.Tick(end,1000-end,false,true).IsActive,"chaos queue expiration");
            }
            Assert(globals==1&&defs.All(d=>ids.Contains(d.Id))&&!a.Tick(900,1000,false,true).IsActive&&a.EventsStarted==4,
                "exactly three local events plus one wildcard "+arena);
        }
        // Broad deterministic distribution gate, not forced alternation.
        var distribution=anomalyIds.ToDictionary(id=>id,_=>0);
        for(int seed=1;seed<=128;seed++){
            var lottery=new LiveEventSchedule("sky",seed,chaos:true);int globals=0;
            for(int k=0;k<4;k++){
                float t=lottery.NextTime;var e=lottery.Tick(t,1000-t,false,true);
                if(e.Spec.Arena=="*"){distribution[e.Spec.Id]++;globals++;}
                lottery.Tick(t+e.Spec.Total+.1f,1000-t,false,true);
            }
            Assert(globals==1,"one wildcard per sampled seed");
        }
        Assert(distribution.Values.Sum()==128&&distribution.Values.All(n=>n>=20&&n<=70),"each wildcard represented across seeds");

        // A rejected time/ritual gate does not begin the selected wildcard;
        // interruption consumes that choice rather than endlessly retrying.
        int firstChaosSeed=Enumerable.Range(1,128).First(seed=>{
            var q=new LiveEventSchedule("sky",seed,chaos:true);
            return q.Tick(q.NextTime,180,false,true).Spec.Arena=="*";
        });
        var preview=new LiveEventSchedule("sky",firstChaosSeed,chaos:true);
        var chosen=preview.Tick(preview.NextTime,180,false,true).Spec;
        var chaosQueue=new LiveEventSchedule("sky",firstChaosSeed,chaos:true);
        float nextChaos=chaosQueue.NextTime;
        Assert(!chaosQueue.Tick(nextChaos,chosen.Total+1.99f,false,true).IsActive&&chaosQueue.EventsStarted==0,
            "automatic wildcard obeys time gate");
        Assert(chaosQueue.Tick(nextChaos,chosen.Total+2,false,true).Spec==chosen,"automatic wildcard fits exactly");
        float interruptAt=nextChaos+chosen.Warning+1;
        Assert(!chaosQueue.Tick(interruptAt,180-interruptAt,true,true).IsActive,"ritual interrupts active wildcard");
        Assert(!chaosQueue.Current(interruptAt).IsActive&&!chaosQueue.Tick(100,80,true,true).IsActive,"no wildcard during ritual");
        Assert(!chaosQueue.Tick(101,79,false,true).IsActive&&chaosQueue.NextTime>=109,"post-ritual buffer");
        for(int k=0;k<3;k++){
            float t=chaosQueue.NextTime;var e=chaosQueue.Tick(t,1000-t,false,true);
            Assert(e.IsActive&&e.Spec.Arena=="sky","interrupted wildcard is not chosen again");
            chaosQueue.Tick(t+e.Spec.Total+.01f,1000-t,false,true);
        }
        Assert(chaosQueue.EventsStarted==4&&!chaosQueue.Tick(900,1000,false,true).IsActive,"interruption consumes one queue entry");
        Console.WriteLine("CORE TEST PASS: "+count+" assertions");
    }
}
