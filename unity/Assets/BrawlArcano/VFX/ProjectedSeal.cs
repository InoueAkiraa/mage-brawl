using System.Collections.Generic;
using BrawlArcano.World;
using UnityEngine;
namespace BrawlArcano.VFX {
    /// <summary>Conforms rare authoritative warning seals to actual walkable
    /// elevation. The horizontal radius is unchanged and the mesh owns no collider.</summary>
    public sealed class ProjectedSeal:MonoBehaviour{
        Mesh owned;
        public void Build(ArenaRuntime arena,Vector3 center,float radius,float now){
            const int rings=5,sides=64;
            var vertices=new List<Vector3>(1+rings*sides);
            var uv=new List<Vector2>(vertices.Capacity);
            var valid=new List<bool>(vertices.Capacity);
            var triangles=new List<int>(sides*(rings*2-1)*3);
            void Vertex(Vector2 q){
                bool floor=arena.TryFloor(center.x+q.x*radius,center.z+q.y*radius,now,out var height);
                vertices.Add(new Vector3(q.x,(floor?height:center.y)-center.y+.075f,q.y));
                uv.Add(q*.5f+Vector2.one*.5f);valid.Add(floor);
            }
            void Triangle(int a,int b,int c){if(valid[a]&&valid[b]&&valid[c]){triangles.Add(a);triangles.Add(b);triangles.Add(c);}}
            Vertex(Vector2.zero);
            for(int ring=1;ring<=rings;ring++)for(int k=0;k<sides;k++){
                float a=k*Mathf.PI*2/sides;Vertex(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*ring/rings);
            }
            for(int k=0;k<sides;k++)Triangle(0,1+(k+1)%sides,1+k);
            for(int ring=1;ring<rings;ring++)for(int k=0;k<sides;k++){
                int a=1+(ring-1)*sides+k,b=1+(ring-1)*sides+(k+1)%sides;
                Triangle(a,b,b+sides);Triangle(a,b+sides,a+sides);
            }
            owned=new Mesh{name="VFX • floor-conforming danger seal",hideFlags=HideFlags.DontSave};
            owned.SetVertices(vertices);owned.SetUVs(0,uv);owned.SetTriangles(triangles,0);owned.RecalculateBounds();owned.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh=owned;
        }
        void OnDestroy(){if(owned)Destroy(owned);}
    }
}
