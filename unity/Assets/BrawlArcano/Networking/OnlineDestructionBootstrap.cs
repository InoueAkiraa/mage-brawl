using UnityEngine;

namespace BrawlArcano.Networking {
    /// <summary>
    /// Attach once in a networked scene. Subscribes ColyseusSession.DestructionJoined → DestructionSessionHook.
    /// Safe no-op offline.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OnlineDestructionBootstrap : MonoBehaviour {
        DestructionSessionHook hook;

        public void BindSession(IOnlineSession session){
            if(session==null)return;
            if(!hook)hook=GetComponent<DestructionSessionHook>()??gameObject.AddComponent<DestructionSessionHook>();
            hook.Bind(session);
        }

        void OnEnable(){
            // Late subscription if a ColyseusSession already exists as component host elsewhere is caller-driven.
        }
    }
}
