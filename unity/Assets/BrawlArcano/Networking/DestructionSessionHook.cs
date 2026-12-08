using System.Collections.Generic;
using BrawlArcano.Destruction;
using UnityEngine;

namespace BrawlArcano.Networking {
    /// <summary>Optional bridge: forwards Colyseus WireEvents into DestructionNetBridge.</summary>
    public sealed class DestructionSessionHook : MonoBehaviour {
        [SerializeField] DestructionNetBridge bridge;
        IOnlineSession session;

        public void Bind(IOnlineSession online,DestructionNetBridge target=null){
            if(session!=null)session.Message-=OnMessage;
            session=online;
            if(target)bridge=target;
            if(!bridge)bridge=FindFirstObjectByType<DestructionNetBridge>();
            if(!bridge)bridge=gameObject.AddComponent<DestructionNetBridge>();
            if(session!=null)session.Message+=OnMessage;
        }

        void OnDestroy(){if(session!=null)session.Message-=OnMessage;}

        void OnMessage(WireEvent evt){
            if(bridge==null)return;
            bridge.HandleMessage(evt.Type,evt.Payload as IReadOnlyDictionary<string,object>??evt.Payload);
        }
    }
}
