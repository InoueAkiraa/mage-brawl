#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using BrawlArcano.World;

namespace BrawlArcano.EditorTools {
    /// <summary>Conservative exact caster batching for audited opaque shaders
    /// that all use the URP Lit ShadowCaster. No texture/alpha clipping,
    /// deformation, special culling or changed material appearance.</summary>
    public static class TerrainShadowPacking {
        static bool Compatible(Material m){
            string shader=m.shader.name;
            if(shader!="Universal Render Pipeline/Lit"&&shader!="BrawlArcano/CitadelPaving"&&shader!="BrawlArcano/ForestGroundBlend"&&shader!="BrawlArcano/GlacierGroundBlend")return false;
            if(!m.HasProperty("_Cull")||Mathf.RoundToInt(m.GetFloat("_Cull"))!=(int)CullMode.Back)return false;
            if(m.IsKeywordEnabled("_ALPHATEST_ON")||m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"))return false;
            if(m.HasProperty("_AlphaClip")&&m.GetFloat("_AlphaClip")>.01f)return false;
            if(m.HasProperty("_Surface")&&m.GetFloat("_Surface")>.01f)return false;
            return true;
        }
        public static Mesh BuildMesh(Mesh source,Material[] materials,out int slots){
            slots=0;if(!source||materials.Length!=source.subMeshCount)return null;
            var included=new List<int>();
            for(int i=0;i<materials.Length;i++){
                if(source.GetIndexCount(i)==0)continue;
                var material=materials[i];
                if(!material)return null;
                // Only materials that actually participate in the native
                // shadow pass are allowed in the proxy.
                if(!material.GetShaderPassEnabled("ShadowCaster")||material.FindPass("ShadowCaster")<0)continue;
                if(!Compatible(material))return null;
                included.Add(i);
            }
            if(included.Count<3)return null;
            var positions=source.vertices;var normals=source.normals;
            if(normals.Length!=positions.Length)return null;
            // Shadow vertices need only position and normal (for shadow bias).
            // Keep exact normal seams, not UV/tangent/color seams.
            var map=new Dictionary<(Vector3,Vector3),int>();
            var p=new List<Vector3>();var n=new List<Vector3>();var indices=new List<int>();
            foreach(int i in included)foreach(int old in source.GetTriangles(i)){
                var key=(positions[old],normals[old]);
                if(!map.TryGetValue(key,out int index)){index=p.Count;map.Add(key,index);p.Add(key.Item1);n.Add(key.Item2);}
                indices.Add(index);
            }
            var mesh=new Mesh{name=source.name+"_shadow",indexFormat=p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetTriangles(indices,0,false);mesh.bounds=source.bounds;
            slots=included.Count;return mesh;
        }
        public static int Bake(ArenaRuntime arena,Material material,Func<string,Mesh,Mesh> save){
            int total=0;
            foreach(var tile in arena.terrain){
                var renderer=tile.surface.GetComponent<MeshRenderer>();
                if(!renderer||renderer.shadowCastingMode!=ShadowCastingMode.On||renderer.HasPropertyBlock())continue;
                var mesh=BuildMesh(tile.stages[0],renderer.sharedMaterials,out int slots);
                if(!mesh)continue;
                mesh=save(mesh.name,mesh);
                var g=new GameObject("Intact terrain • shadow-only batch");
                g.transform.SetParent(tile.surface.transform,false);g.layer=tile.surface.gameObject.layer;
                var filter=g.AddComponent<MeshFilter>();filter.sharedMesh=mesh;
                var proxy=g.AddComponent<MeshRenderer>();proxy.sharedMaterial=material;
                proxy.shadowCastingMode=ShadowCastingMode.ShadowsOnly;proxy.receiveShadows=false;
                proxy.lightProbeUsage=LightProbeUsage.Off;proxy.reflectionProbeUsage=ReflectionProbeUsage.Off;
                var batch=tile.gameObject.AddComponent<TerrainShadowBatch>();batch.source=renderer;batch.shadow=proxy;batch.proxy=filter;batch.mergedSlots=slots;
                tile.shadowBatch=batch;batch.Present(0,true,false);total++;
            }
            return total;
        }
    }
}
#endif
