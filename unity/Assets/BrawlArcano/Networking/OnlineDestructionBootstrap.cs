using UnityEngine;

namespace BrawlArcano.Networking {
    /// <summary>
    /// Forwards Colyseus struct_hit/struct_break into DestructionNetBridge and re-binds arena structures.
    /// Auto-created on JoinAsync via <see cref="NotifyJoined"/>; also listens to AnyDestructionJoined.
    /// Safe no-op offline. Lives in Networking asmdef (references Runtime).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OnlineDestructionBootstrap : MonoBehaviour {
        DestructionSessionHook hook;

        void OnEnable(){
            ColyseusSession.AnyDestructionJoined+=BindSession;
        }

        void OnDisable(){
            ColyseusSession.AnyDestructionJoined-=BindSession;
        }

        /// <summary>Called from ColyseusSession after join — ensures a bootstrap exists in the active scene.</summary>
        public static void NotifyJoined(IOnlineSession session){
            if(session==null)return;
            var boot=Object.FindFirstObjectByType<OnlineDestructionBootstrap>();
            if(!boot){
                var go=new GameObject("OnlineDestructionBootstrap");
                Object.DontDestroyOnLoad(go);
                boot=go.AddComponent<OnlineDestructionBootstrap>();
            }
            boot.BindSession(session);
        }

        public void BindSession(IOnlineSession session){
            if(session==null)return;
            if(!hook)hook=GetComponent<DestructionSessionHook>()??gameObject.AddComponent<DestructionSessionHook>();
            hook.Bind(session);
            // Ensure StructureViews have DestructibleBuilding so net applicator can open holes.
            BrawlArcano.Destruction.StructureDestructibleBootstrap.BindAll();
            Debug.Log("[OnlineDestruction] session bound; structures re-scanned for DestructibleBuilding");
        }
    }
}
