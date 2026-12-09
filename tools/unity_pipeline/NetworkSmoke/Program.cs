using System;
using System.Threading;
using System.Threading.Tasks;
using BrawlArcano.Networking;
static class Program{
    static readonly string[] Spells={"fire","water","thunder","rock","ice_freeze","gravity","wind_leap","light"};
    static async Task Main(string[] args){
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(55));
        using var a=new ColyseusSession();using var b=new ColyseusSession();
        int patches=0,impacts=0,destructionJoins=0; a.StateChanged+=_=>Interlocked.Increment(ref patches);
        a.Message+=e=>{if(e.Type=="impact")Interlocked.Increment(ref impacts);};
        a.DestructionJoined+=_=>Interlocked.Increment(ref destructionJoins);
        a.Error+=x=>Console.WriteLine("a error "+x);b.Error+=x=>Console.WriteLine("b error "+x);
        var endpoint=new Uri(args[0]);var request=new JoinRequest{name="Unity C# host",mode="ffa",loadout=Spells,ultimate="astral_shift"};
        await a.JoinAsync(endpoint,request,cts.Token);
        request.name="Unity C# guest";await b.JoinAsync(endpoint,request,cts.Token);
        async Task Until(Func<bool> done,string name){
            var limit=DateTime.UtcNow.AddSeconds(12);
            while(!done()){
                if(DateTime.UtcNow>limit)throw new Exception("Timeout: "+name);
                cts.Token.ThrowIfCancellationRequested();a.Pump();b.Pump();await Task.Delay(25,cts.Token);
            }
            Console.WriteLine("PASS "+name);
        }
        await Until(()=>a.State!=null&&a.State.players.Count==2&&b.State!=null&&b.State.players.Count==2,"two real C# sessions decoded");
        if(destructionJoins<1)throw new Exception("DestructionJoined hook missing after Colyseus join");
        Console.WriteLine("PASS destruction join hook");
        async Task Delay(int milliseconds){
            var until=DateTime.UtcNow.AddMilliseconds(milliseconds);
            while(DateTime.UtcNow<until){a.Pump();b.Pump();await Task.Delay(25,cts.Token);}
        }
        async Task Place(float ax,float az,float bx,float bz){
            await a.Move(new MoveCommand{x=ax,y=0,z=az,ry=0});
            await b.Move(new MoveCommand{x=bx,y=0,z=bz,ry=0});
            await Delay(150);
        }
        await a.ChooseArena(new ArenaCommand{id="island"});
        await Place(17,6,25,6);
        await a.Cast(new CastCommand{spell="ice_freeze",x=21,y=0,z=6});
        await Until(()=>a.State.walls.Count==1&&b.State.walls.Count==1,"temporary wall replicated");
        double hp=b.State.players[b.SessionId].hp;
        await Delay(450);
        await a.Cast(new CastCommand{spell="water",x=25,y=1.2f,z=6});
        await Delay(700);
        if(b.State.players[b.SessionId].hp!=hp)throw new Exception("Projectile traversed ice wall");
        Console.WriteLine("PASS server cover blocks projectile");
        await a.Cast(new CastCommand{spell="fire",x=21,y=1.2f,z=6});
        await Until(()=>a.State.walls.Count==0&&b.State.walls.Count==0,"fire melted synchronized wall");
        await a.StartMatch();
        await Until(()=>a.State.phase=="playing"&&b.State.phase=="playing","match countdown and start");
        await a.Select(new SelectCommand{spell="water"});
        for(int i=0;i<3;i++){
            await Until(()=>b.State.players[b.SessionId].alive,"rival alive");
            await Place(17,6,23,6);
            await a.Cast(new CastCommand{spell="water",x=23,y=1.15f,z=6});
            await Until(()=>b.State.players[b.SessionId].wet>0,"water reaction received");
            await b.Move(new MoveCommand{x=23,y=-16,z=6,ry=0});
            int target=i+1;
            await Until(()=>a.State.players[a.SessionId].ultCharge==target,"scored ring-out "+target);
        }
        await a.Ultimate();
        await Until(()=>a.State.cataclysm=="astral_shift"&&b.State.cataclysm=="astral_shift"&&a.State.marks.Count>0,"ritual marks replicated");
        await Until(()=>a.State.gravityMult<.9&&b.State.gravityMult<.9,"astral gravity synchronized");
        await Until(()=>impacts>0,"real impact broadcast decoded");
        if(patches==0)throw new Exception("No state patches");
        Console.WriteLine("COLYSEUS C# SMOKE PASS: "+patches+" patches, "+impacts+" impacts; unchanged server.");
        await b.LeaveAsync();await a.LeaveAsync();
        request.name="Unity bot test";
        await a.JoinAsync(endpoint,request,cts.Token);
        await a.FillBots();
        await Until(()=>a.State.players.Count==4,"four-player bot fill");
        await a.LeaveAsync();
    }
}
