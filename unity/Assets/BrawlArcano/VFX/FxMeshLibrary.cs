using System;
using System.Collections.Generic;
using UnityEngine;
namespace BrawlArcano.VFX {
    /// <summary>Reusable native meshes. No collider, no per-cast mesh allocation and
    /// no dependency on a proprietary effect pack. Radius-one fields retain real UVs.</summary>
    public sealed class FxMeshLibrary:IDisposable {
        public readonly Mesh Disk,Sphere,Dome,Shard,Rock,Torus,Wave,WaveRing,Spiral,Ray,Flow,Billow;
        readonly List<Mesh> all=new List<Mesh>();
        public FxMeshLibrary(){
            Disk=Own(MakeDisk());Sphere=Own(MakeSphere(false));Dome=Own(MakeSphere(true));
            Shard=Own(Faceted(false));Rock=Own(Faceted(true));Torus=Own(MakeTorus());
            Wave=Own(MakeWave());WaveRing=Own(MakeWaveRing());Spiral=Own(MakeSpiral());Ray=Own(MakeRay());Flow=Own(MakeFlow());Billow=Own(MakeBillow());
        }
        Mesh Own(Mesh m){m.hideFlags=HideFlags.DontSave;all.Add(m);return m;}
        public int MeshCount=>all.Count;
        public void Dispose(){foreach(var m in all)if(m)UnityEngine.Object.Destroy(m);all.Clear();}
        sealed class B {
            readonly List<Vector3> vertices=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> indices=new List<int>();
            public int Add(Vector3 p,Vector2 tc){
                if(float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsNaN(p.z)||float.IsInfinity(p.x)||float.IsInfinity(p.y)||float.IsInfinity(p.z))throw new InvalidOperationException("Non-finite procedural VFX geometry");
                vertices.Add(p);uv.Add(tc);return vertices.Count-1;
            }
            public void Tri(int a,int b,int c){if(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).sqrMagnitude<1e-9f)return;indices.Add(a);indices.Add(b);indices.Add(c);}
            public void Quad(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}
            public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d){int i=Add(a,new Vector2(0,0));Add(b,new Vector2(1,0));Add(c,new Vector2(1,1));Add(d,new Vector2(0,1));Quad(i,i+1,i+2,i+3);}
            public Mesh Finish(string name){
                var m=new Mesh{name=name};m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(indices,0);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
            }
        }
        static Mesh MakeDisk(){
            const int n=80;var b=new B();int center=b.Add(Vector3.zero,new Vector2(.5f,.5f));
            for(int i=0;i<=n;i++){float a=i*Mathf.PI*2/n;var q=new Vector2(Mathf.Cos(a),Mathf.Sin(a));b.Add(new Vector3(q.x,0,q.y),q*.5f+Vector2.one*.5f);}
            for(int i=0;i<n;i++)b.Tri(center,2+i,1+i);return b.Finish("VFX • polar field");
        }
        static Mesh MakeSphere(bool dome){
            const int n=32,m=14;var b=new B();
            for(int j=0;j<=m;j++){
                float v=j/(float)m,phi=dome?v*Mathf.PI*.5f:(v-.5f)*Mathf.PI;
                for(int i=0;i<=n;i++){float u=i/(float)n,a=u*Mathf.PI*2;var p=new Vector3(Mathf.Cos(a)*Mathf.Cos(phi),Mathf.Sin(phi),Mathf.Sin(a)*Mathf.Cos(phi));b.Add(p,new Vector2(u,v));}
            }
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){int a=j*(n+1)+i,d=a+n+1;b.Quad(a,d,d+1,a+1);}
            return b.Finish(dome?"VFX • shield dome":"VFX • spherical shell");
        }
        static Mesh Faceted(bool stone){
            var b=new B();int n=stone?7:6;float[] y=stone?new[]{-.46f,-.28f,.12f,.43f,.59f}:new[]{0,.16f,.61f,.86f,1.0f};
            float[] r=stone?new[]{.25f,.57f,.61f,.45f,.13f}:new[]{.18f,.34f,.28f,.15f,.008f};
            Vector3 P(int j,int i){
                float a=i*Mathf.PI*2/n+.21f;float wobble=1+.12f*Mathf.Sin(i*4.5f)+(stone?.12f*Mathf.Cos(i*2.3f+j*.72f):.03f*Mathf.Sin(j+i));
                return new Vector3(Mathf.Cos(a)*r[j]*wobble+(stone?.065f*Mathf.Sin(j):0),y[j],Mathf.Sin(a)*r[j]*wobble);
            }
            for(int j=0;j<y.Length-1;j++)for(int i=0;i<n;i++)b.Face(P(j,i),P(j+1,i),P(j+1,i+1),P(j,i+1));
            for(int i=0;i<n;i++){
                int a=b.Add(new Vector3(0,y[0],0),new Vector2(.5f,.5f)),c=b.Add(P(0,i),Vector2.zero),d=b.Add(P(0,i+1),Vector2.one);b.Tri(a,c,d);
                a=b.Add(new Vector3(0,y[y.Length-1],0),new Vector2(.5f,.5f));c=b.Add(P(y.Length-1,i),Vector2.zero);d=b.Add(P(y.Length-1,i+1),Vector2.one);b.Tri(a,d,c);
            }
            return b.Finish(stone?"VFX • fractured mineral":"VFX • crystal prism");
        }
        static Mesh MakeTorus(){
            var b=new B();const int n=56,m=8;
            for(int i=0;i<=n;i++)for(int j=0;j<=m;j++){
                float u=i/(float)n,v=j/(float)m,a=u*Mathf.PI*2,c=v*Mathf.PI*2;
                float rr=1+.085f*Mathf.Cos(c);b.Add(new Vector3(Mathf.Cos(a)*rr,.085f*Mathf.Sin(c),Mathf.Sin(a)*rr),new Vector2(u,v));
            }
            for(int i=0;i<n;i++)for(int j=0;j<m;j++){int a=i*(m+1)+j,d=a+m+1;b.Quad(a,a+1,d+1,d);}return b.Finish("VFX • solid orbital band");
        }
        static Mesh MakeWave(){
            var b=new B();const int n=24,m=10;
            for(int j=0;j<=m;j++)for(int i=0;i<=n;i++){
                float u=i/(float)n,v=j/(float)m;float x=(u*2-1)*1.22f;
                float side=Mathf.Pow(Mathf.Max(0,Mathf.Sin(u*Mathf.PI)),.54f);
                float y=(.05f+v*1.18f)*(.34f+.66f*side);
                float z=.42f*Mathf.Sin(v*Mathf.PI*.93f)+.14f*side-.36f*v*v+.065f*Mathf.Sin(u*11+v*7);
                b.Add(new Vector3(x,y,z),new Vector2(u,v));
            }
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){int a=j*(n+1)+i,d=a+n+1;b.Quad(a,a+1,d+1,d);}
            return b.Finish("VFX • curved wave crest");
        }
        static Mesh MakeWaveRing(){
            var b=new B();const int n=64,m=6;
            for(int j=0;j<=m;j++)for(int i=0;i<=n;i++){
                float u=i/(float)n,v=j/(float)m,a=u*Mathf.PI*2,r=.63f+.36f*v+.035f*Mathf.Sin(a*9+v*5);
                float y=Mathf.Sin(v*Mathf.PI)*(.23f+.06f*Mathf.Sin(a*5))+.015f;
                b.Add(new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r),new Vector2(u,v));
            }
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){int a=j*(n+1)+i,d=a+n+1;b.Quad(a,a+1,d+1,d);}
            return b.Finish("VFX • radial breaker");
        }
        static Mesh MakeSpiral(){
            var b=new B();const int n=112;
            for(int i=0;i<=n;i++){
                float v=i/(float)n,a=v*Mathf.PI*4.7f,r=Mathf.Lerp(.54f,.91f,v);
                var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=radial*r+Vector3.up*v*1.85f;
                float width=.11f+.12f*Mathf.Sin(v*Mathf.PI);var cross=Vector3.up*.84f+radial*.54f;
                b.Add(p-cross*width,new Vector2(0,v));b.Add(p+cross*width,new Vector2(1,v));
                if(i>0){int j=(i-1)*2;b.Quad(j,j+1,j+3,j+2);}
            }
            return b.Finish("VFX • spiralling pressure ribbon");
        }
        static Mesh MakeBillow(){
            const int n=32,m=20;var b=new B();
            for(int j=0;j<=m;j++){
                float v=j/(float)m,phi=(v-.5f)*Mathf.PI;
                for(int i=0;i<=n;i++){
                    float u=i/(float)n,a=u*Mathf.PI*2;
                    var p=new Vector3(Mathf.Cos(a)*Mathf.Cos(phi),Mathf.Sin(phi),Mathf.Sin(a)*Mathf.Cos(phi));
                    // Lobes share one silhouette but are not recognisable smooth spheres.
                    float wobble=1+.17f*Mathf.Sin(p.x*5.4f+p.y*2.7f+p.z*4.8f)+.11f*Mathf.Cos(p.x*9.5f-p.y*6.2f+p.z*4.1f)+.08f*Mathf.Sin(p.x*13.5f+p.y*11.2f);
                    p*=wobble;p.x+=.13f*v*v;p.z-=.12f*v;
                    b.Add(p,new Vector2(u,v));
                }
            }
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){int a=j*(n+1)+i,d=a+n+1;b.Quad(a,d,d+1,a+1);}
            return b.Finish("VFX • irregular rolling billow");
        }
        // +Z nose, -Z wake. Curved, unequal rings avoid the straight-sided
        // cone silhouette; shaders advect the material from nose to tail.
        static Mesh MakeFlow(){
            const int n=24,m=22;var b=new B();
            for(int j=0;j<=m;j++){
                float v=j/(float)m,z=.82f-v*3.65f;
                float radius=(.055f+.84f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(v*Mathf.PI)),.63f))*Mathf.Lerp(1.18f,.33f,v);
                for(int i=0;i<=n;i++){
                    float u=i/(float)n,a=u*Mathf.PI*2;
                    float w=1+.15f*Mathf.Sin(a*3+v*9)+.11f*Mathf.Cos(a*5-v*12);
                    var p=new Vector3(Mathf.Cos(a)*radius*w+.13f*Mathf.Sin(v*13)*v,Mathf.Sin(a)*radius*w+.12f*Mathf.Sin(v*8)*v,z);
                    b.Add(p,new Vector2(u,v));
                }
            }
            for(int j=0;j<m;j++)for(int i=0;i<n;i++){int a=j*(n+1)+i,d=a+n+1;b.Quad(a,a+1,d+1,d);}
            return b.Finish("VFX • advected tapered fluid");
        }
        static Mesh MakeRay(){
            var b=new B();const int n=24;float[] y={0,.12f,.67f,.98f,1};float[] r={.05f,.25f,.19f,.055f,.008f};
            for(int j=0;j<y.Length;j++)for(int i=0;i<=n;i++){
                float a=i*Mathf.PI*2/n;b.Add(new Vector3(Mathf.Cos(a)*r[j],y[j],Mathf.Sin(a)*r[j]),new Vector2(i/(float)n,y[j]));
            }
            for(int j=0;j<y.Length-1;j++)for(int i=0;i<n;i++){int a=j*(n+1)+i,d=a+n+1;b.Quad(a,d,d+1,a+1);}
            return b.Finish("VFX • tapered light ray");
        }
    }
}
