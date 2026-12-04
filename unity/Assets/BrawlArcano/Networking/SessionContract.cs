using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BrawlArcano.Networking.Generated;
namespace BrawlArcano.Networking {
    [Serializable] public sealed class JoinRequest {public string name,mode,ultimate;public string[] loadout;}
    [Serializable] public struct MoveCommand {public float x,y,z,ry;}
    [Serializable] public struct CastCommand {public string spell;public float x,y,z;}
    [Serializable] public struct SelectCommand {public string spell;}
    [Serializable] public struct ArenaCommand {public string id;}
    public readonly struct WireEvent {
        public readonly string Type;public readonly IReadOnlyDictionary<string,object> Payload;
        public WireEvent(string type,IReadOnlyDictionary<string,object> payload){Type=type;Payload=payload;}
    }
    // State belongs to the Node room. Observers read callbacks on the engine main thread and
    // must not mutate the schema or keep snapshots as if they were immutable.
    public interface IOnlineSession : IDisposable {
        bool Connected {get;}
        string SessionId {get;}
        BrawlState State {get;}
        event Action<BrawlState> StateChanged;
        event Action<WireEvent> Message;
        event Action<string> Disconnected;
        event Action<string> Error;
        Task JoinAsync(Uri endpoint,JoinRequest request,CancellationToken cancellation);
        Task LeaveAsync();
        Task Move(MoveCommand move);
        Task Cast(CastCommand cast);
        Task Select(SelectCommand select);
        Task ChooseArena(ArenaCommand arena);
        Task FillBots();
        Task StartMatch();
        Task Ultimate();
        void Pump();
    }
}
