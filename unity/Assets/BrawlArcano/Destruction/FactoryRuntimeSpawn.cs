using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Spawns factory hero buildings from Resources/Destruction/Factory without Editor prefabs.
    /// Prefers hier.manifest, then plain manifest; falls back to BindFromChildren(Block_*).
    /// </summary>
    public static class FactoryRuntimeSpawn {
        public const string ResourcesRoot="Destruction/Factory";

        public static readonly string[] LabHeroes={
            "wall_stone_42","wall_wood_07","pillar_11","wizard_tower_99",
            "bridge_21","house_55","glass_03","curtain_77","ruins_88","gate_33",
            "door_05","window_08","stairs_14","foundation_02",
            "beam_17","roof_19","floor_27",
            // PreferFactory cover heroes (KitLayout→Factory stems) for Lab suite G / ashlar probes.
            "tree_201","bigtree_202","statue_303","obelisk_404","crystal_301",
            // Biome PreferFactory stems (portals/buttresses/props) for Lab ashlar probes.
            "astral_buttress_501","glacier_buttress_502",
            "glacier_portal_511","volcano_portal_512","sanctuary_portal_513",
            "sky_winch_521","sanctuary_brazier_531"
        };

        public static GameObject TryLoadModel(string stem){
            if(string.IsNullOrEmpty(stem))return null;
            return Resources.Load<GameObject>($"{ResourcesRoot}/{stem}");
        }

        public static TextAsset TryLoadManifest(string stem){
            if(string.IsNullOrEmpty(stem))return null;
            var hier=Resources.Load<TextAsset>($"{ResourcesRoot}/{stem}.hier.manifest");
            if(hier)return hier;
            return Resources.Load<TextAsset>($"{ResourcesRoot}/{stem}.manifest");
        }

        public static bool TrySpawn(string stem,Vector3 position,out DestructibleBuilding building,out GameObject root){
            building=null;root=null;
            var model=TryLoadModel(stem);
            if(!model)return false;
            root=Object.Instantiate(model);
            root.name=stem;
            root.transform.position=position;
            foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)){
                if(!mf||!mf.sharedMesh)continue;
                if(mf.GetComponent<Collider>())continue;
                var mc=mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh=mf.sharedMesh;
                mc.convex=true;
            }
            building=root.GetComponent<DestructibleBuilding>()??root.AddComponent<DestructibleBuilding>();
            building.MaterialProfile=DestructibleMaterialCatalog.Get(MaterialForStem(stem));
            var man=TryLoadManifest(stem);
            if(man&&HierarchyManifestBinder.TryBind(root,man.text,building,out _)){
                if(!root.GetComponent<DestructionDebugDraw>())root.AddComponent<DestructionDebugDraw>();
                return true;
            }
            building.BindFromChildren(stem,0);
            if(!root.GetComponent<DestructionDebugDraw>())root.AddComponent<DestructionDebugDraw>();
            return building.AliveChunkCount>0||building.Graph!=null;
        }

        /// <summary>Map factory stem → material profile (wood/glass/ice vs stone default).</summary>
        public static string MaterialForStem(string stem){
            if(string.IsNullOrEmpty(stem))return "stone";
            var s=stem.ToLowerInvariant();
            if(s.Contains("wood")||s.Contains("curtain")||s.Contains("beam")||s.Contains("tree"))return "wood";
            if(s.Contains("glass")||s.Contains("window")||s.Contains("crystal"))return "glass";
            if(s.Contains("ice")||s.Contains("glacier"))return "ice";
            if(s.Contains("metal")||s.Contains("iron")||s.Contains("gate")||s.Contains("winch"))return "metal";
            if(s.Contains("volcano"))return "stone";
            if(s.Contains("roof")||s.Contains("floor"))return "wood";
            return "stone";
        }

        public static int SpawnLabHeroes(Vector3 origin,float spacing=6f){
            int spawned=0;
            for(int i=0;i<LabHeroes.Length;i++){
                float x=(i%5)*spacing;
                float z=(i/5)*spacing;
                if(TrySpawn(LabHeroes[i],origin+new Vector3(x,0,z),out _,out _))spawned++;
            }
            return spawned;
        }
    }
}
