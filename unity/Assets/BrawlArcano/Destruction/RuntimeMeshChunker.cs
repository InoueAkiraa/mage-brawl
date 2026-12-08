using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Builds Block_* children from renderer bounds when an authored ashlar hierarchy is missing.
    /// Citadel-leaning ashlar cells with mortar gaps; preserves shared materials; keeps StructureView envelopes untouched.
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
            if(!mat)mat=FallbackMaterial(kind);

            cell=Mathf.Clamp(cell,.28f,1.2f);
            // Wood/crystal prefer slightly different grain.
            if(kind=="wood")cell=Mathf.Clamp(cell*1.15f,.35f,1.3f);
            if(kind=="crystal"||kind=="glass")cell=Mathf.Clamp(cell*.85f,.25f,1f);
            if(kind=="ice")cell=Mathf.Clamp(cell*.9f,.28f,1.1f);

            Vector3 size=world.size;
            // Aspect-aware: tall-thin → drum stack; long-low → wall courses; otherwise box grid.
            bool pillarLike=size.y>size.x*1.6f&&size.y>size.z*1.6f;
            bool wallLike=size.x>size.z*1.8f||size.z>size.x*1.8f;
            int nx,ny,nz;
            if(pillarLike){
                nx=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(size.x,size.z)/Mathf.Max(cell,.4f)),1,3);
                nz=nx;
                ny=Mathf.Clamp(Mathf.CeilToInt(size.y/(cell*.85f)),3,12);
            }else if(wallLike){
                float along=size.x>=size.z?size.x:size.z;
                float thick=size.x>=size.z?size.z:size.x;
                int nAlong=Mathf.Clamp(Mathf.CeilToInt(along/cell),2,10);
                int nThick=Mathf.Clamp(Mathf.CeilToInt(thick/Mathf.Max(cell*.7f,.25f)),1,3);
                ny=Mathf.Clamp(Mathf.CeilToInt(size.y/(cell*.75f)),2,10);
                if(size.x>=size.z){nx=nAlong;nz=nThick;}
                else{nx=nThick;nz=nAlong;}
            }else{
                nx=Mathf.Clamp(Mathf.CeilToInt(size.x/cell),1,8);
                ny=Mathf.Clamp(Mathf.CeilToInt(size.y/cell),1,10);
                nz=Mathf.Clamp(Mathf.CeilToInt(size.z/cell),1,8);
            }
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
            // Mortar gap: leave ~4% between ashlar faces (Citadel look) without shrinking gameplay hole budget.
            const float mortar=.04f;
            // Running bond on wall-like masses: odd courses shift half a brick (deterministic).
            bool runningBond=wallLike&&nx>=3;
            for(int y=0;y<ny;y++){
                float xOff=runningBond&&(y%2==1)?step.x*.5f:0f;
                int xCount=nx;
                // Trim the shifted course so blocks stay inside the bounds volume.
                if(runningBond&&y%2==1&&nx>1)xCount=nx-1;
                for(int z=0;z<nz;z++)
                for(int x=0;x<xCount;x++){
                    var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    // Keep BoxCollider — BindChunks will reuse it; convex mesh not required for cells.
                    go.name=$"Block_Damage_{id:000}";
                    go.transform.SetParent(host.transform,false);
                    Vector3 local=new Vector3((x+.5f)*step.x+xOff,(y+.5f)*step.y,(z+.5f)*step.z);
                    go.transform.localPosition=local;
                    // Ashlar jitter + mortar: deterministic from id (no Random — net-stable shapes).
                    float jx=((id*37)%7)*.004f;
                    float jy=((id*53)%5)*.003f;
                    float jz=((id*19)%7)*.004f;
                    // End-of-course stretch on running-bond edges for irregular masonry.
                    float sx=step.x*(1f-mortar)+jx;
                    if(runningBond&&(x==0||x==xCount-1))sx*=1.04f;
                    go.transform.localScale=new Vector3(
                        sx,
                        step.y*(1f-mortar*.6f)+jy,
                        step.z*(1f-mortar)+jz);
                    var mr=go.GetComponent<MeshRenderer>();
                    if(mr){
                        mr.sharedMaterial=mat;
                        // Mild interior-ish darkening on alternate courses for depth without new textures.
                        if((x+y+z)%3==0&&mr.sharedMaterial){
                            var inst=new Material(mr.sharedMaterial);
                            if(inst.HasProperty("_BaseColor")){
                                var c=inst.GetColor("_BaseColor");
                                inst.SetColor("_BaseColor",c*new Color(.92f,.9f,.88f,1f));
                            }
                            mr.sharedMaterial=inst;
                        }
                    }
                    id++;
                }
            }
            return id;
        }

        static Material FallbackMaterial(string kind){
            var sh=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");
            var m=new Material(sh);
            m.name="RuntimeChunk_"+kind;
            Color c=kind switch{
                "wood"=>new Color(.42f,.3f,.18f),
                "ice"=>new Color(.65f,.78f,.9f),
                "crystal"=>new Color(.25f,.55f,.52f),
                "glass"=>new Color(.7f,.82f,.85f),
                _=>new Color(.57f,.52f,.47f) // Citadel ashlar #918479-ish
            };
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
            else m.color=c;
            return m;
        }
    }
}
