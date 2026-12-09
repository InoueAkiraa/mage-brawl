using System;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Multiplayer-ready destruction event contract. Server owns structure HP; clients apply cosmetic+collider holes.
    /// PhysX is non-deterministic — replicate discrete events, not per-particle debris.
    /// </summary>
    [Serializable]
    public struct DestructionNetEvent {
        public string assetId;
        public string buildingInstanceId;
        public int seed;
        public Vector3 point;
        public Vector3 normal;
        public float intensity;
        public float radius;
        public float impulse;
        public string element;
        public string[] brokenChunkIds;
        public uint sequence;
    }

    public interface IDestructionNetSink {
        void Publish(in DestructionNetEvent evt);
    }

    /// <summary>Local lab sink; online uses DestructionNetBridge + room struct_hit/destruction_sync.</summary>
    public sealed class LocalDestructionNetSink : IDestructionNetSink {
        public static readonly LocalDestructionNetSink Instance=new LocalDestructionNetSink();
        public event Action<DestructionNetEvent> Published;
        public void Publish(in DestructionNetEvent evt)=>Published?.Invoke(evt);
    }
}
