#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.EditorTools {
    /// <summary>Lossless packing of the project's generated, unskinned visual
    /// stage meshes. Identical position/normal/tangent/UV/color tuples share
    /// one vertex; no welding by distance, decimation, quantization or physics.
    /// The independent collision mesh is never passed here.</summary>
    public static class ExactMeshPacking {
        public static int Pack(Mesh mesh){
            int n=mesh.vertexCount;if(n<3)return 0;
            var p=mesh.vertices;var normal=mesh.normals;var tang=mesh.tangents;var uv=mesh.uv;var color=mesh.colors;
            if(normal.Length!=n||tang.Length!=n||uv.Length!=n||(color.Length!=0&&color.Length!=n))throw new ArgumentException("Unexpected generated stage vertex channels: "+mesh.name);
            // Only these known procedural meshes have exclusively UV0. If a
            // future stage gains other vertex streams, refuse to discard them.
            if(mesh.uv2.Length!=0||mesh.uv3.Length!=0||mesh.uv4.Length!=0||mesh.blendShapeCount!=0||mesh.boneWeights.Length!=0)
                throw new ArgumentException("Unexpected stage attributes: "+mesh.name);
            bool colored=color.Length==n;
            var map=new Dictionary<(Vector3,Vector3,Vector4,Vector2,Color),int>(n);
            var outP=new List<Vector3>(n);var outN=new List<Vector3>(n);var outT=new List<Vector4>(n);var outU=new List<Vector2>(n);var outC=new List<Color>(colored?n:0);
            var remap=new int[n];
            for(int i=0;i<n;i++){
                var c=colored?color[i]:default;
                var key=(p[i],normal[i],tang[i],uv[i],c);
                if(!map.TryGetValue(key,out var j)){j=outP.Count;map.Add(key,j);outP.Add(p[i]);outN.Add(normal[i]);outT.Add(tang[i]);outU.Add(uv[i]);if(colored)outC.Add(c);}
                remap[i]=j;
            }
            if(outP.Count==n)return 0;
            var submeshes=new int[mesh.subMeshCount][];var bounds=mesh.bounds;
            for(int i=0;i<submeshes.Length;i++){
                var ids=mesh.GetTriangles(i);for(int j=0;j<ids.Length;j++)ids[j]=remap[ids[j]];submeshes[i]=ids;
            }
            mesh.Clear();mesh.indexFormat=outP.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
            mesh.SetVertices(outP);mesh.SetNormals(outN);mesh.SetTangents(outT);mesh.SetUVs(0,outU);if(colored)mesh.SetColors(outC);
            mesh.subMeshCount=submeshes.Length;
            for(int i=0;i<submeshes.Length;i++)mesh.SetTriangles(submeshes[i],i,false);
            mesh.bounds=bounds;
            return n-outP.Count;
        }
    }
}
#endif
