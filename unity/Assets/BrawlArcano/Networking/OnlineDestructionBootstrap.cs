using System.Collections.Generic;
using BrawlArcano.Networking.Generated;
using UnityEngine;

namespace BrawlArcano.Networking {
    /// <summary>
    /// Forwards Colyseus struct_hit/struct_break into DestructionNetBridge and re-binds arena structures.
    /// Auto-created on JoinAsync via <see cref="NotifyJoined"/>; also listens to AnyDestructionJoined.
    /// Seeds live ice walls from <see cref="BrawlState.walls"/> so late joiners see cover + ashlar holes.
    /// Subsequent walls arrive via wall_placed → DestructionSessionHook (no Room.Callbacks needed).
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
            SeedIceWallsFromState(session);
            Debug.Log("[OnlineDestruction] session bound; structures re-scanned; ice walls seeded");
        }

        void SeedIceWallsFromState(IOnlineSession session){
            var state=session?.State;
            if(state?.walls==null)return;
            var bridge=ResolveBridge();
            if(!bridge)return;
            int n=0;
            state.walls.ForEach((string key,IceWall wall)=>{
                if(string.IsNullOrEmpty(key)||wall==null)return;
                bridge.EnsureOnlineIceWall(WallPayload(key,wall));
                n++;
            });
            if(n>0)BrawlArcano.Destruction.StructureDestructibleBootstrap.BindAll();
        }

        BrawlArcano.Destruction.DestructionNetBridge ResolveBridge(){
            var fromHook=GetComponent<BrawlArcano.Destruction.DestructionNetBridge>();
            if(fromHook)return fromHook;
            return Object.FindFirstObjectByType<BrawlArcano.Destruction.DestructionNetBridge>()
                ??gameObject.AddComponent<BrawlArcano.Destruction.DestructionNetBridge>();
        }

        static Dictionary<string,object> WallPayload(string id,IceWall wall)=>new Dictionary<string,object>{
            {"id",id},
            {"x",(float)wall.x},{"y",(float)wall.y},{"z",(float)wall.z},
            {"ry",(float)wall.ry},{"w",(float)wall.w},{"d",(float)wall.d},{"h",(float)wall.h},
            {"hp",(float)wall.hp}
        };
    }
}
