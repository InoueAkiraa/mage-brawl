using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Applies a factory / hierarchy bake manifest onto an imported FBX root:
    /// prefers *.hier.manifest.json, spawns missing L4 Box shards, shells expanded parents.
    /// </summary>
    public static class HierarchyManifestBinder {
        public static string ResolveManifestAssetPath(string fbxAssetPath){
            if(string.IsNullOrEmpty(fbxAssetPath))return null;
            var hier=fbxAssetPath.Replace(".fbx",".hier.manifest.json");
            var plain=fbxAssetPath.Replace(".fbx",".manifest.json");
            var dataParent=Directory.GetParent(Application.dataPath)?.FullName;
            if(dataParent!=null){
                if(File.Exists(Path.Combine(dataParent,hier)))return hier;
                if(File.Exists(Path.Combine(dataParent,plain)))return plain;
            }
            return File.Exists(plain)?plain:hier;
        }

        public static bool TryBind(GameObject root,string manifestJson,DestructibleBuilding building,out int spawned){
            spawned=0;
            if(!root||!building||string.IsNullOrEmpty(manifestJson))return false;
            if(!DestructibleManifest.TryParse(manifestJson,out var man)||man.chunks==null||man.chunks.Count==0)
                return false;

            var byName=new Dictionary<string,Transform>(64);
            foreach(var t in root.GetComponentsInChildren<Transform>(true)){
                if(!byName.ContainsKey(t.name))byName[t.name]=t;
            }

            Material shared=null;
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true)){
                if(r&&r.sharedMaterial){shared=r.sharedMaterial;break;}
            }

            var host=root.transform.Find("HierarchyShards");
            if(!host){
                var go=new GameObject("HierarchyShards");
                go.transform.SetParent(root.transform,false);
                host=go.transform;
            }

            var chunkById=new Dictionary<string,DestructibleManifest.ManifestChunk>(man.chunks.Count);
            for(int i=0;i<man.chunks.Count;i++){
                var c=man.chunks[i];
                if(c!=null&&!string.IsNullOrEmpty(c.id))chunkById[c.id]=c;
            }

            var bindList=new List<Transform>(man.chunks.Count);
            for(int i=0;i<man.chunks.Count;i++){
                var mc=man.chunks[i];
                var key=string.IsNullOrEmpty(mc.name)?mc.id:mc.name;
                if(string.IsNullOrEmpty(key))continue;

                // Non-structural shells: visuals only. Structural shells stay in the graph —
                // server layoutFromSource keeps structural===true even when shell/expanded.
                if((mc.expanded||mc.shell)&&!mc.structural){
                    if(TryFind(byName,mc,out var shellTf)){
                        var col=shellTf.GetComponent<Collider>();
                        if(col)col.enabled=false;
                        var mr=shellTf.GetComponent<MeshRenderer>();
                        if(mr)mr.enabled=false;
                    }
                    continue;
                }

                // Parity with server layoutFromSource (`structural === false` skip).
                // hier.manifest lists L4 fragments + cosmetic infill; online predict keeps structural only
                // (tower 183 of 411). TryParse defaults missing `structural` to true (JsonUtility false trap).
                if(!mc.structural)continue;

                Transform tf=null;
                if(TryFind(byName,mc,out tf)){/* reuse authored mesh */}
                else{
                    Transform parentTf=null;
                    DestructibleManifest.ManifestChunk parentMc=null;
                    if(!string.IsNullOrEmpty(mc.parent)&&chunkById.TryGetValue(mc.parent,out parentMc))
                        TryFind(byName,parentMc,out parentTf);
                    tf=SpawnBox(host,mc,shared,root.transform,parentTf,parentMc);
                    byName[tf.name]=tf;
                    spawned++;
                }
                if(tf)bindList.Add(tf);
            }

            // Hide non-structural authored meshes (L4 Frag / cosmetic infill / non-structural shells).
            for(int i=0;i<man.chunks.Count;i++){
                var mc=man.chunks[i];
                if(mc.structural)continue;
                if(!TryFind(byName,mc,out var hideTf)||!hideTf)continue;
                var mr=hideTf.GetComponent<MeshRenderer>();
                if(mr)mr.enabled=false;
                var col=hideTf.GetComponent<Collider>();
                if(col)col.enabled=false;
            }

            if(bindList.Count==0)return false;
            building.BindFromManifest(man,bindList.ToArray());
            return true;
        }

        static bool TryFind(Dictionary<string,Transform> byName,DestructibleManifest.ManifestChunk mc,out Transform tf){
            tf=null;
            if(mc==null)return false;
            if(!string.IsNullOrEmpty(mc.name)&&byName.TryGetValue(mc.name,out tf))return true;
            if(!string.IsNullOrEmpty(mc.id)&&byName.TryGetValue(mc.id,out tf))return true;
            return false;
        }

        static Transform SpawnBox(
            Transform host,
            DestructibleManifest.ManifestChunk mc,
            Material mat,
            Transform buildingRoot,
            Transform parentTf,
            DestructibleManifest.ManifestChunk parentMc
        ){
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var autoCol=go.GetComponent<Collider>();
            if(autoCol){
                if(Application.isPlaying)Object.Destroy(autoCol);
                else Object.DestroyImmediate(autoCol);
            }
            go.name=string.IsNullOrEmpty(mc.name)?(mc.id??"Block_Frag"):mc.name;
            go.transform.SetParent(host,false);
            Vector3 sizeU=BlenderSizeToUnity(mc.size);
            if(parentTf&&parentMc!=null&&parentMc.center!=null&&mc.center!=null&&mc.center.Length>=3&&parentMc.center.Length>=3){
                // Relative placement in parent local space (avoids Blender→Unity axis drift).
                var d=new Vector3(
                    mc.center[0]-parentMc.center[0],
                    mc.center[1]-parentMc.center[1],
                    mc.center[2]-parentMc.center[2]
                );
                var dU=new Vector3(d.x,d.z,-d.y); // axis_forward=-Z, axis_up=Y
                go.transform.position=parentTf.position+parentTf.rotation*dU;
            }else{
                go.transform.position=buildingRoot.TransformPoint(BlenderPointToUnity(mc.center));
            }
            go.transform.localScale=sizeU;
            var mr=go.GetComponent<MeshRenderer>();
            if(mat)mr.sharedMaterial=mat;
            var mcCol=go.AddComponent<BoxCollider>();
            mcCol.size=Vector3.one;
            return go.transform;
        }

        /// <summary>Factory Blender coords (X,Y,Z-up) → Unity after FBX axis_forward=-Z axis_up=Y.</summary>
        static Vector3 BlenderPointToUnity(float[] a){
            if(a==null||a.Length<3)return Vector3.zero;
            return new Vector3(a[0],a[2],-a[1]);
        }
        static Vector3 BlenderSizeToUnity(float[] a){
            if(a==null||a.Length<3)return Vector3.one*.35f;
            return new Vector3(Mathf.Max(.05f,a[0]),Mathf.Max(.05f,a[2]),Mathf.Max(.05f,a[1]));
        }
    }
}
