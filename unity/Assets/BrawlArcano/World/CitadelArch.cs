using System;
using System.Collections.Generic;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Original vaulted crown for the imported carved pillar kit.
    /// Real open geometry: individual voussoirs, no opaque panel behind the arch.</summary>
    public static class CitadelArch {
        public static Mesh Crown(Func<string,Mesh,Mesh> save){
            const int count=11;
            var verts=new List<Vector3>();var uv=new List<Vector2>();var ids=new[]{new List<int>(),new List<int>()};
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat){
                int n=verts.Count;
                foreach(var p in new[]{a,b,c,d}){verts.Add(p);uv.Add(new Vector2(p.x*.65f+p.z*.30f,p.y*.65f));}
                ids[mat].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            Vector3 P(float radius,float angle,float z)=>new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius,z);
            for(int j=0;j<count;j++){
                // Slightly irregular mortar, a wider raised keystone.
                float a=(j+.018f)*Mathf.PI/count,b=(j+.982f)*Mathf.PI/count;
                float inner=2.52f,outer=j==count/2?3.14f:3.02f;
                float half=j==count/2?.55f:.46f;
                var ia=P(inner,a,-half);var ib=P(inner,b,-half);var oa=P(outer,a,-half);var ob=P(outer,b,-half);
                var ja=P(inner,a,half);var jb=P(inner,b,half);var pa=P(outer,a,half);var pb=P(outer,b,half);
                int m=j==count/2||j%4==0?1:0;
                Face(ia,ib,ob,oa,m);Face(ja,pa,pb,jb,m);
                Face(oa,ob,pb,pa,m);Face(ib,ia,ja,jb,0);
                Face(ia,oa,pa,ja,0);Face(ib,jb,pb,ob,0);
            }
            var mesh=new Mesh{name="Observatory vaulted voussoirs"};mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.subMeshCount=2;
            for(int i=0;i<2;i++)mesh.SetTriangles(ids[i],i);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return save("citadel_kitbash_arch_crown",mesh);
        }
    }
}
