using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Spawns a free-standing ashlar building from Resources KitLayouts for Lab/PlayMode.
    /// Uses the same Block_* names + contact bonds as arena DamageKits overlays so PhysX
    /// acceptance exercises the real structural graph (not only proximity primitive grids).
    /// </summary>
    public static class KitLayoutHarness {
        public static bool TrySpawn(
            string kind,
            Vector3 worldPosition,
            out DestructibleBuilding building,
            out GameObject root,
            string objectName=null,
            string material=null
        ){
            building=null;root=null;
            var key=RuntimeMeshChunker.PlanKeyFor(kind);
            if(string.IsNullOrEmpty(key))return false;
            var ta=Resources.Load<TextAsset>("Destruction/KitLayouts/"+key);
            if(!ta||string.IsNullOrEmpty(ta.text))return false;
            if(!DestructibleManifest.TryParse(ta.text,out var man)||man.chunks==null||man.chunks.Count<4)
                return false;

            root=new GameObject(string.IsNullOrEmpty(objectName)?("Kit_"+key):objectName);
            root.transform.position=worldPosition;
            building=root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get(
                string.IsNullOrEmpty(material)?MaterialForKind(key):material);

            var chunks=new List<Transform>(man.chunks.Count);
            for(int i=0;i<man.chunks.Count;i++){
                var mc=man.chunks[i];
                if(mc==null||mc.center==null||mc.center.Length<3||mc.size==null||mc.size.Length<3)continue;
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name=string.IsNullOrEmpty(mc.name)?(mc.id??$"Block_Damage_{i:000}"):mc.name;
                go.transform.SetParent(root.transform,false);
                // KitLayout centers/sizes are Blender Z-up (same as factory plans).
                go.transform.localPosition=new Vector3(mc.center[0],mc.center[2],-mc.center[1]);
                go.transform.localScale=new Vector3(
                    Mathf.Max(.05f,mc.size[0]),
                    Mathf.Max(.05f,mc.size[2]),
                    Mathf.Max(.05f,mc.size[1]));
                chunks.Add(go.transform);
            }
            if(chunks.Count<4){
                if(Application.isPlaying)Object.Destroy(root);
                else Object.DestroyImmediate(root);
                building=null;root=null;
                return false;
            }
            building.BindFromManifest(man,chunks.ToArray());
            building.SetIdentity(string.IsNullOrEmpty(objectName)?key:objectName,man.@params!=null?man.@params.seed:0);
            if(!root.GetComponent<DestructionDebugDraw>())root.AddComponent<DestructionDebugDraw>();
            return building.AliveChunkCount>=4;
        }

        static string MaterialForKind(string key){
            if(key=="tree"||key=="bigtree")return "wood";
            if(key=="icepillar"||key=="crystal")return key=="crystal"?"crystal":"ice";
            return "stone";
        }
    }
}
