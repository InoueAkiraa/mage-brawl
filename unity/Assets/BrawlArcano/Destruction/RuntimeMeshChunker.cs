using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Builds Block_* children from renderer bounds when an authored ashlar hierarchy is missing.
    /// Preserves shared materials; keeps envelope collision on StructureView untouched.
    /// </summary>
    public static class RuntimeMeshChunker {
        public static int EnsureChunks(Transform visualRoot,string kind="stone",float cell=.55f,int maxChunks=64){
            if(!visualRoot)return 0;
            int authored=0;
            var existing=visualRoot.GetComponentsInChildren<Transform>(true);
            for(int i=0;i<existing.Length;i++){
                var n=existing[i].name;
                if(n.StartsWith("Block_")||n.StartsWith("Chunk_"))authored++;
            }
            if(authored>=4)return authored;

            var renderers=visualRoot.GetComponentsInChildren<Renderer>(true);
            if(renderers==null||renderers.Length==0)return 0;
            Bounds world=renderers[0].bounds;
            for(int i=1;i<renderers.Length;i++){
                if(!renderers[i]||!renderers[i].enabled)continue;
                world.Encapsulate(renderers[i].bounds);
            }
            if(world.size.sqrMagnitude<.01f)return 0;

            // Hide monolithic meshes so Block_* become the visible shell; keep original for ruin/stage tools.
            for(int i=0;i<renderers.Length;i++){
                var r=renderers[i];
                if(!r)continue;
                var n=r.name;
                if(n.StartsWith("Block_")||n.StartsWith("Chunk_")||n.StartsWith("Ruin"))continue;
                r.enabled=false;
            }

            Material mat=null;
            for(int i=0;i<renderers.Length;i++){
                if(renderers[i]&&renderers[i].sharedMaterial){mat=renderers[i].sharedMaterial;break;}
            }

            cell=Mathf.Clamp(cell,.28f,1.2f);
            Vector3 size=world.size;
            int nx=Mathf.Clamp(Mathf.CeilToInt(size.x/cell),1,8);
            int ny=Mathf.Clamp(Mathf.CeilToInt(size.y/cell),1,10);
            int nz=Mathf.Clamp(Mathf.CeilToInt(size.z/cell),1,8);
            while(nx*ny*nz>maxChunks){
                if(ny>=nx&&ny>=nz&&ny>1)ny--;
                else if(nx>=nz&&nx>1)nx--;
                else if(nz>1)nz--;
                else break;
            }
            Vector3 step=new Vector3(size.x/nx,size.y/ny,size.z/nz);
            var host=new GameObject("RuntimeChunks_"+kind);
            host.transform.SetParent(visualRoot,false);
            host.transform.position=world.center-world.extents;
            int id=0;
            for(int y=0;y<ny;y++)
            for(int z=0;z<nz;z++)
            for(int x=0;x<nx;x++){
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(go.GetComponent<Collider>());
                go.name=$"Block_Damage_{id:000}";
                go.transform.SetParent(host.transform,false);
                Vector3 local=new Vector3((x+.5f)*step.x,(y+.5f)*step.y,(z+.5f)*step.z);
                go.transform.localPosition=local;
                go.transform.localScale=step*0.96f;
                var mr=go.GetComponent<MeshRenderer>();
                if(mat)mr.sharedMaterial=mat;
                // Slight ashlar jitter for Citadel silhouette without breaking contact bonds.
                float j=(id%5)*.008f;
                go.transform.localScale=new Vector3(step.x*(.94f+j),step.y*.96f,step.z*(.94f+(1f-j)));
                id++;
            }
            return id;
        }
    }
}
