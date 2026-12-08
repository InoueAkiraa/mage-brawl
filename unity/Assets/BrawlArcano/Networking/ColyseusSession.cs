using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BrawlArcano.Networking.Generated;
using Colyseus;
namespace BrawlArcano.Networking {
    /// <summary>Real Colyseus 0.18 adapter. Tested against the unchanged TypeScript room separately from Unity presentation.</summary>
    public sealed class ColyseusSession : IOnlineSession {
        Room<BrawlState> room;
        bool disposed;
        public bool Connected=>room!=null;
        public string SessionId=>room?.SessionId??"";
        public BrawlState State=>room?.State;
        public event Action<BrawlState> StateChanged;
        public event Action<WireEvent> Message;
        public event Action<string> Disconnected;
        public event Action<string> Error;
        static readonly string[] EventTypes={"respawn","knock","hit","heal","impact","reaction","struct_hit","struct_break","destruction_sync","wall_placed","wall_break","cast_rejected","trap","kill","match_end","cataclysm","cataclysm_impact"};
        public async Task JoinAsync(Uri endpoint,JoinRequest request,CancellationToken cancellation){
            if(disposed)throw new ObjectDisposedException(nameof(ColyseusSession));
            if(endpoint==null||(endpoint.Scheme!="ws"&&endpoint.Scheme!="wss"&&endpoint.Scheme!="http"&&endpoint.Scheme!="https"))
                throw new ArgumentException("Use a valid Colyseus endpoint.",nameof(endpoint));
            if(request==null)throw new ArgumentNullException(nameof(request));
            cancellation.ThrowIfCancellationRequested();await LeaveAsync();
            var client=new Client(endpoint.ToString().TrimEnd('/'));
            var candidate=await client.JoinOrCreate<BrawlState>("brawl",new Dictionary<string,object>{
                {"name",request.name},{"mode",request.mode},{"loadout",request.loadout},{"ultimate",request.ultimate}
            });
            if(cancellation.IsCancellationRequested||disposed){await candidate.Leave();cancellation.ThrowIfCancellationRequested();throw new ObjectDisposedException(nameof(ColyseusSession));}
            room=candidate;
            candidate.OnLeave+=code=>{if(room==candidate){room=null;Disconnected?.Invoke("Colyseus closed: "+code);}};
            candidate.OnError+=(code,message)=>{if(room==candidate)Error?.Invoke(code+": "+message);};
            candidate.OnStateChange+=(state,first)=>{if(room==candidate)StateChanged?.Invoke(state);};
            foreach(var type in EventTypes){
                var t=type;
                candidate.OnMessage<Dictionary<string,object>>(t,payload=>{if(room==candidate)Message?.Invoke(new WireEvent(t,payload));});
            }
            if(candidate.State!=null)StateChanged?.Invoke(candidate.State);
            // Auto-wire destruction net bridge (Networking→Runtime) without Runtime→Networking cycle.
            OnlineDestructionBootstrap.NotifyJoined(this);
            AnyDestructionJoined?.Invoke(this);
            DestructionJoined?.Invoke(this);
        }
        /// <summary>Fired after JoinAsync succeeds so hosts can Bind DestructionSessionHook.</summary>
        public event Action<IOnlineSession> DestructionJoined;
        /// <summary>Optional extra listeners (tests / custom hosts).</summary>
        public static event Action<IOnlineSession> AnyDestructionJoined;
        Room<BrawlState> RequireRoom()=>room??throw new InvalidOperationException("Not connected.");
        public Task Move(MoveCommand m)=>RequireRoom().Send("move",new Dictionary<string,object>{{"x",m.x},{"y",m.y},{"z",m.z},{"ry",m.ry}});
        public Task Cast(CastCommand c)=>RequireRoom().Send("cast",new Dictionary<string,object>{{"spell",c.spell},{"x",c.x},{"y",c.y},{"z",c.z}});
        public Task Select(SelectCommand c)=>RequireRoom().Send("select",new Dictionary<string,object>{{"spell",c.spell}});
        public Task ChooseArena(ArenaCommand a)=>RequireRoom().Send("arena",new Dictionary<string,object>{{"id",a.id}});
        public Task FillBots()=>RequireRoom().Send("fill_bots");
        public Task StartMatch()=>RequireRoom().Send("start");
        public Task Ultimate()=>RequireRoom().Send("ultimate");
        // Unity SDK marshals callbacks via SynchronizationContext. Standalone .NET can pump explicitly.
        public void Pump(){room?.Connection.DispatchMessageQueue();}
        public async Task LeaveAsync(){var old=room;room=null;if(old!=null)await old.Leave();}
        public void Dispose(){if(disposed)return;disposed=true;var old=room;room=null;if(old!=null)_=old.Leave();}
    }
}
