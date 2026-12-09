using System.IO;
using UnityEditor;
using UnityEngine;
using BrawlArcano.Destruction;

namespace BrawlArcano.EditorTools {
    /// <summary>Builds a playable DestructibleBuilding prefab from factory FBX + .manifest.json.</summary>
    public static class DestructiblePrefabBuilder {
        const string GenRoot="Assets/BrawlArcano/Art/Generated/Buildings";

        [MenuItem("Brawl Arcano/Destruction/Build Prefabs From Generated FBX")]
        public static void BuildAll(){
            if(!Directory.Exists(Path.Combine(Application.dataPath,"BrawlArcano/Art/Generated/Buildings"))){
                Debug.LogWarning("No Generated/Buildings folder yet.");
                return;
            }
            foreach(var fbx in Directory.GetFiles(Path.Combine(Application.dataPath,"BrawlArcano/Art/Generated/Buildings"),"*.fbx")){
                var stem=Path.GetFileNameWithoutExtension(fbx);
                var fbxPath=$"{GenRoot}/{stem}.fbx";
                var man=HierarchyManifestBinder.ResolveManifestAssetPath(fbxPath)??$"{GenRoot}/{stem}.manifest.json";
                BuildOne(fbxPath,man,$"{GenRoot}/{stem}.prefab");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static GameObject BuildOne(string fbxAssetPath,string manifestAssetPath,string prefabPath){
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(fbxAssetPath);
            if(!model){Debug.LogError("Missing FBX "+fbxAssetPath);return null;}
            var instance=PrefabUtility.InstantiatePrefab(model) as GameObject;
            if(!instance)instance=Object.Instantiate(model);
            instance.name=Path.GetFileNameWithoutExtension(fbxAssetPath);
            // Ensure chunk meshes have colliders for holes
            foreach(var mf in instance.GetComponentsInChildren<MeshFilter>(true)){
                if(!mf.GetComponent<Collider>()&&mf.sharedMesh){
                    var mc=mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh=mf.sharedMesh;mc.convex=true;
                }
            }
            var building=instance.GetComponent<DestructibleBuilding>()??instance.AddComponent<DestructibleBuilding>();
            string json=null;
            var resolved=HierarchyManifestBinder.ResolveManifestAssetPath(fbxAssetPath)??manifestAssetPath;
            var absManifest=Path.Combine(Directory.GetParent(Application.dataPath)!.FullName,resolved);
            if(File.Exists(absManifest))json=File.ReadAllText(absManifest);
            else{
                var ta=AssetDatabase.LoadAssetAtPath<TextAsset>(resolved);
                if(ta)json=ta.text;
            }
            if(!string.IsNullOrEmpty(json)&&HierarchyManifestBinder.TryBind(instance,json,building,out _)){
                // hierarchy / factory bind complete
            }else{
                var chunks=new System.Collections.Generic.List<Transform>();
                foreach(var t in instance.GetComponentsInChildren<Transform>(true))
                    if(t.name.StartsWith("Block_")||t.name.StartsWith("Chunk_"))chunks.Add(t);
                if(DestructibleManifest.TryParse(json,out var man)&&chunks.Count>0)
                    building.BindFromManifest(man,chunks.ToArray());
                else
                    building.BindFromChildren(instance.name,0);
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(instance,prefabPath);
            Object.DestroyImmediate(instance);
            Debug.Log("Built destructible prefab "+prefabPath);
            return prefab;
        }
    }
}
