using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.UI {
    /// <summary>Physical hardcover, sewn spine, paper stacks and binding
    /// details. Local XY is the spread, with -Z facing the book camera.
    /// Content is printed on two flat safe rectangles; the turning leaf is
    /// intentionally separate from this stationary volume.</summary>
    public sealed class GrimoirePresentationMesh:IDisposable {
        public const float PageWidth=1.65f,PageHeight=2.30f,PaperDepth=-.08f,HingeDepth=-.085f;
        public Transform Root{get;private set;}
        public Transform LeftAnchor{get;private set;}
        public Transform RightAnchor{get;private set;}
        public Transform Hinge{get;private set;}
        public Vector2 ContentSize=>new Vector2(1.38f,1.98f);
        public Vector2 LeafSize=>new Vector2(PageWidth,PageHeight);
        public Material PaperMaterial{get;private set;}
        public Material PaperReverseMaterial{get;private set;}
        public Material PaperEdgeMaterial{get;private set;}
        public int TriangleCount{get;private set;}
        Mesh mesh;
        readonly List<Material> ownedMaterials=new List<Material>();
        readonly List<Texture2D> ownedTextures=new List<Texture2D>();
        bool disposed;
        enum Surface { Leather,LeatherEdge,Brass,Paper,PaperEdge,Fold,Thread,Ribbon,Ink,Count }

        public static GrimoirePresentationMesh Build(Transform parent,ArtCatalog art,int layer){
            var book=new GrimoirePresentationMesh();
            try{book.Create(parent,art,layer);return book;}
            catch{book.Dispose();throw;}
        }
        void Create(Transform parent,ArtCatalog art,int layer){
            Root=Node("Bound grimoire • original 3D volume",parent,layer,Vector3.zero);
            LeftAnchor=Node("Left planar ink rectangle",Root,layer,new Vector3(-.83f,0,PaperDepth-.001f));
            RightAnchor=Node("Right planar ink rectangle",Root,layer,new Vector3(.83f,0,PaperDepth-.001f));
            Hinge=Node("Sewn leaf hinge",Root,layer,new Vector3(0,0,HingeDepth));
            var mats=new Material[(int)Surface.Count];
            var baseLit=art.Material("StaffDarkLeather");
            if(!baseLit)throw new InvalidOperationException("Missing referenced URP Lit material StaffDarkLeather");
            mats[(int)Surface.Leather]=Clone(baseLit,"Grimoire • waxed oxblood leather",new Color(.52f,.30f,.29f),.32f);
            mats[(int)Surface.LeatherEdge]=Clone(baseLit,"Grimoire • sealed hide edge",new Color(.30f,.16f,.12f),.26f);
            // Reuse the original leather normal/occlusion. Smaller grain
            // on the large board makes it read as binding, not a terrain.
            foreach(var index in new[]{(int)Surface.Leather,(int)Surface.LeatherEdge}){
                var m=mats[index];m.SetTextureScale("_BaseMap",new Vector2(2,2));m.SetTextureScale("_BumpMap",new Vector2(2,2));m.SetFloat("_BumpScale",.24f);
            }
            var brass=art.Material("Bronze");
            mats[(int)Surface.Brass]=Clone(brass?brass:baseLit,"Grimoire • old brass fittings",new Color(.95f,.72f,.42f),.40f);
            mats[(int)Surface.Brass].SetTexture("_MetallicGlossMap",null);
            mats[(int)Surface.Brass].DisableKeyword("_METALLICSPECGLOSSMAP");
            mats[(int)Surface.Brass].SetFloat("_Metallic",.40f);
            mats[(int)Surface.Brass].SetFloat("_BumpScale",.23f);
            var paperTexture=MakePaper();
            PaperMaterial=Plain(baseLit,"Grimoire • rag parchment face",Color.white,.15f,paperTexture);
            // A very small emission floor keeps cream parchment legible
            // under a low-key menu light; the lit response remains primary.
            PaperMaterial.SetTexture("_EmissionMap",paperTexture);
            PaperMaterial.SetColor("_EmissionColor",new Color(.085f,.075f,.058f));PaperMaterial.EnableKeyword("_EMISSION");
            PaperReverseMaterial=Clone(PaperMaterial,"Grimoire • parchment verso",new Color(.97f,.95f,.88f),.13f);
            PaperEdgeMaterial=Plain(baseLit,"Grimoire • layered cut paper edges",Color.white,.10f,MakeEdges());
            mats[(int)Surface.Paper]=PaperMaterial;mats[(int)Surface.PaperEdge]=PaperEdgeMaterial;
            mats[(int)Surface.Fold]=Plain(baseLit,"Grimoire • shadow in gutter",new Color(.29f,.19f,.115f),.12f);
            mats[(int)Surface.Thread]=Plain(baseLit,"Grimoire • linen sewing",new Color(.48f,.35f,.22f),.19f);
            var cloth=art.Material("Cloth");
            mats[(int)Surface.Ribbon]=Clone(cloth?cloth:baseLit,"Grimoire • dyed ribbon",new Color(.19f,.32f,.31f),.26f);
            mats[(int)Surface.Ink]=Plain(baseLit,"Grimoire • faded sepia marginalia",new Color(.48f,.30f,.16f),.10f);

            var g=new Geometry();
            for(int side=-1;side<=1;side+=2){
                // The thick leather-wrapped cover is larger than the
                // gathered folios. All ornaments sit outside the ink area.
                var c=new Vector2(side*.875f,0);
                g.Board(c,new Vector2(.884f,1.26f),.089f,.109f,.205f,.021f,Surface.Leather,Surface.LeatherEdge);
                g.Board(c,new Vector2(.856f,1.231f),.075f,.094f,.117f,.006f,Surface.LeatherEdge,Surface.LeatherEdge);
                g.PaperStack(side);
                foreach(int ySide in new[]{-1,1})Corner(g,side,ySide);
                // Border imprint stays in the unused outside page margin.
                // Thin and imperfect by construction, not a rectangular HUD.
                float x=side*1.585f;
                g.Strip(new Vector3(x,-1.052f,PaperDepth-.0014f),new Vector3(x,1.052f,PaperDepth-.0014f),.0038f,Surface.Ink);
                g.Strip(new Vector3(side*.145f,1.074f,PaperDepth-.0014f),new Vector3(x,1.074f,PaperDepth-.0014f),.0038f,Surface.Ink);
                g.Strip(new Vector3(side*.145f,-1.074f,PaperDepth-.0014f),new Vector3(x,-1.074f,PaperDepth-.0014f),.0038f,Surface.Ink);
                foreach(float y in new[]{-1.073f,1.073f}){
                    var p=new Vector3(side*1.585f,y,PaperDepth-.002f);
                    g.Diamond(p,.020f,.020f,Surface.Ink);
                }
            }
            // Spine binding is a true rounded volume behind the folds.
            g.Board(Vector2.zero,new Vector2(.138f,1.248f),.060f,.026f,.252f,.025f,Surface.LeatherEdge,Surface.Leather);
            // Sewn hinge/gutter is visibly recessed between the pages,
            // but all safe-area text remains exactly coplanar.
            g.Gutter();
            for(int i=0;i<5;i++){
                float y=-.945f+i*.465f;
                g.Board(new Vector2(0,y),new Vector2(.124f,.029f),.014f,.054f,.258f,.006f,Surface.Leather,Surface.Brass);
                g.Pipe(Surface.Thread,.0058f,new Vector3(-.055f,y+.015f,-.054f),new Vector3(0,y+.026f,-.021f),
                    new Vector3(.055f,y+.015f,-.054f));
            }
            // Single bookmark with a true fold, falling beyond the head of
            // the paper block, not painted onto the parchment.
            g.Bookmark();
            mesh=g.Finish();
            TriangleCount=mesh.triangles.Length/3;
            var volume=Node("Binding and folios • single mesh",Root,layer,Vector3.zero).gameObject;
            volume.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=volume.AddComponent<MeshRenderer>();renderer.sharedMaterials=mats;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        static Transform Node(string name,Transform parent,int layer,Vector3 pos){
            var g=new GameObject(name);g.layer=layer;g.transform.SetParent(parent,false);g.transform.localPosition=pos;return g.transform;
        }
        Material Clone(Material source,string name,Color color,float smoothness){
            var result=new Material(source){name=name};
            result.SetColor("_BaseColor",color);result.SetFloat("_Smoothness",smoothness);
            ownedMaterials.Add(result);return result;
        }
        Material Plain(Material source,string name,Color color,float smoothness,Texture2D texture=null){
            var m=Clone(source,name,color,smoothness);
            foreach(var map in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_SpecGlossMap","_OcclusionMap","_EmissionMap","_DetailAlbedoMap","_DetailNormalMap"}){
                m.SetTexture(map,null);
                m.SetTextureScale(map,Vector2.one);
                m.SetTextureOffset(map,Vector2.zero);
            }
            foreach(var key in new[]{"_NORMALMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP","_EMISSION","_DETAIL_MULX2","_DETAIL_SCALED"})m.DisableKeyword(key);
            m.SetTexture("_BaseMap",texture);
            m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",smoothness);
            return m;
        }
        static float Hash(int x,int y){
            unchecked {
                uint h=(uint)x*374761393u+(uint)y*668265263u+312839873u;
                h=(h^(h>>13))*1274126177u;
                return (h^(h>>16))/4294967295f;
            }
        }
        Texture2D MakePaper(){
            const int size=512;
            var tex=new Texture2D(size,size,TextureFormat.RGB24,true,false){name="Original • rag paper fibers",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=2};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                float u=x/(size-1f),v=y/(size-1f),edge=Mathf.Min(Mathf.Min(u,1-u),Mathf.Min(v,1-v));
                float wear=Mathf.Pow(Mathf.Clamp01((.105f-edge)/.105f),1.5f);
                float cloud=(Mathf.PerlinNoise(3.4f*u+14,4.1f*v+8)-.5f)*.062f;
                float mottled=(Mathf.PerlinNoise(33*u+9,38*v+3)-.5f)*.014f;
                // Original deterministic thin rag fibers. Never draw ink
                // patterns beneath actual menu text in the quiet safe zone.
                float grain=(Hash(x,y)-.5f)*.018f;
                float fiber=Hash(x/3,y*7+x/16)<.022f?-.024f:0;
                float stain=cloud+mottled+grain+fiber;
                pixels[y*size+x]=new Color(.91f-wear*.13f+stain,.83f-wear*.16f+stain,.66f-wear*.17f+stain,1);
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);ownedTextures.Add(tex);return tex;
        }
        Texture2D MakeEdges(){
            const int w=256,h=128;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,true,false){name="Original • deckled folio strata",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=2};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float v=y/(h-1f),u=x/(w-1f);
                float layer=Mathf.Repeat(v*26+.22f*Mathf.PerlinNoise(u*13+7,v*3),1);
                float line=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(layer,1-layer)/.11f));
                float fleck=(Hash(x,y)-.5f)*.032f+Mathf.PerlinNoise(u*19,v*7)*.035f;
                float s=fleck-line*.14f;
                pixels[y*w+x]=new Color(.70f+s,.58f+s,.40f+s,1);
            }
            tex.SetPixels32(pixels);tex.Apply(true,true);ownedTextures.Add(tex);return tex;
        }
        static void Corner(Geometry g,int sx,int sy){
            // Original cut-corner electrotype: two metal strips, a bevelled
            // triangular plate, raised studs and a tiny embossed crest.
            Vector3 P(float x,float y,float z)=>new Vector3(sx*x,sy*y,z);
            g.Board(new Vector2(sx*1.703f,sy*1.105f),new Vector2(.046f,.109f),.014f,.072f,.179f,.008f,Surface.Brass,Surface.Brass);
            g.Board(new Vector2(sx*1.596f,sy*1.211f),new Vector2(.109f,.039f),.012f,.072f,.178f,.008f,Surface.Brass,Surface.Brass);
            var face=new[]{P(1.57f,1.247f,.074f),P(1.689f,1.247f,.074f),P(1.745f,1.191f,.074f),P(1.745f,1.078f,.074f),P(1.668f,1.148f,.074f)};
            g.Polygon(face,Surface.Brass,Vector3.back);
            var back=new Vector3[face.Length];for(int i=0;i<face.Length;i++)back[i]=face[i]+Vector3.forward*.067f;
            for(int i=0;i<face.Length;i++){int j=(i+1)%face.Length;g.Quad(face[i],face[j],back[j],back[i],Surface.Brass,((face[i]+face[j])*.5f-P(1.674f,1.181f,.074f)).normalized);}
            foreach(var pos in new[]{P(1.604f,1.214f,.059f),P(1.704f,1.111f,.059f),P(1.709f,1.212f,.057f)})
                g.DomedStud(pos,.013f,.012f);
            g.Diamond(P(1.685f,1.179f,.064f),.023f,.026f,Surface.LeatherEdge);
        }

        // Small, batched indexed geometry. Explicit winding and hard seams
        // are retained where binding pieces meet. Rounded corners use real
        // silhouettes, and page surface vertices are all exactly coplanar.
        sealed class Geometry {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector3> normals=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int>[] indices=new List<int>[(int)Surface.Count];
            public Geometry(){for(int i=0;i<indices.Length;i++)indices[i]=new List<int>();}
            public void Tri(Vector3 a,Vector3 b,Vector3 c,Surface mat,Vector3 normal,Vector2 ua,Vector2 ub,Vector2 uc){
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)<0){(b,c)=(c,b);(ub,uc)=(uc,ub);}
                Vector3 n=Vector3.Cross(b-a,c-a).normalized;
                if(n.sqrMagnitude<.5f)return;
                int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);
                normals.Add(n);normals.Add(n);normals.Add(n);
                uv.Add(ua);uv.Add(ub);uv.Add(uc);
                indices[(int)mat].Add(i);indices[(int)mat].Add(i+1);indices[(int)mat].Add(i+2);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Surface mat,Vector3 normal){
                QuadUV(a,b,c,d,mat,normal,new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1));
            }
            void QuadUV(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Surface mat,Vector3 normal,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud){
                Tri(a,b,c,mat,normal,ua,ub,uc);Tri(a,c,d,mat,normal,ua,uc,ud);
            }
            Vector2[] Round(Vector2 center,Vector2 half,float radius){
                const int steps=4;
                var list=new List<Vector2>(4*(steps+1));
                for(int corner=0;corner<4;corner++){
                    float a0=Mathf.PI+corner*Mathf.PI*.5f;
                    var offset=new Vector2(corner<1||corner==3?-1:1,corner<2?-1:1);
                    var c=center+Vector2.Scale(offset,half-Vector2.one*radius);
                    for(int i=0;i<=steps;i++){
                        float a=a0+(Mathf.PI*.5f)*i/steps;
                        list.Add(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius);
                    }
                }
                return list.ToArray();
            }
            Vector3 At(Vector2 p,float z)=>new Vector3(p.x,p.y,z);
            void Cap(Vector2[] ring,Vector2 center,Vector2 half,float z,Surface mat,Vector3 normal){
                var o=At(center,z);Vector2 U(Vector2 p)=>new Vector2(.5f+(p.x-center.x)/(2*half.x),.5f+(p.y-center.y)/(2*half.y));
                for(int k=0;k<ring.Length;k++){int n=(k+1)%ring.Length;Tri(o,At(ring[k],z),At(ring[n],z),mat,normal,new Vector2(.5f,.5f),U(ring[k]),U(ring[n]));}
            }
            void Belt(Vector2[] a,Vector2[] b,Vector2 center,float za,float zb,Surface mat,float va,float vb){
                float length=0;
                for(int i=0;i<a.Length;i++)length+=Vector2.Distance(a[i],a[(i+1)%a.Length]);
                float u=0;
                for(int k=0;k<a.Length;k++){
                    int n=(k+1)%a.Length;
                    float next=u+4*Vector2.Distance(a[k],a[n])/Mathf.Max(.001f,length);
                    Vector2 out2=(a[k]+a[n])*.5f-center;
                    QuadUV(At(a[k],za),At(a[n],za),At(b[n],zb),At(b[k],zb),mat,new Vector3(out2.x,out2.y,0),
                        new Vector2(u,va),new Vector2(next,va),new Vector2(next,vb),new Vector2(u,vb));
                    u=next;
                }
            }
            public void Board(Vector2 center,Vector2 half,float radius,float front,float back,float bevel,Surface cap,Surface side){
                float inset=Mathf.Min(bevel,Mathf.Min(half.x,half.y)*.3f);
                var inner=Round(center,half-Vector2.one*inset,Mathf.Max(.002f,radius-inset));
                var outer=Round(center,half,radius);
                float b=Mathf.Min(inset,(back-front)*.45f);
                Cap(inner,center,half,front,cap,Vector3.back);
                Belt(inner,outer,center,front,front+b,side,0,.12f);
                Belt(outer,outer,center,front+b,back-b,side,.12f,.88f);
                Belt(outer,inner,center,back-b,back,side,.88f,1);
                Cap(inner,center,half,back,cap,Vector3.forward);
            }
            public void PaperStack(int side){
                var center=new Vector2(side*.837f,0);
                var half=new Vector2(.813f,1.15f);
                var face=Round(center,half,.025f);
                Cap(face,center,half,PaperDepth,Surface.Paper,Vector3.back);
                var last=face;float prev=PaperDepth;
                // Tiny real edge offsets create a worn, layered silhouette;
                // the finely striped edge texture fills the intervals.
                const int bands=11;const float depth=.183f;
                for(int i=1;i<=bands;i++){
                    float t=i/(float)bands,z=PaperDepth+t*depth;
                    float offset=(i%3==1?.0045f:i%3==2?-.002f:.001f);
                    var ring=Round(center+new Vector2(side*offset*.55f,Mathf.Sin(i*1.9f)*.0014f),half+Vector2.one*offset,.025f);
                    Belt(last,ring,center,prev,z,Surface.PaperEdge,(i-1)/(float)bands,t);
                    last=ring;prev=z;
                }
                Cap(last,center,half,prev,Surface.PaperEdge,Vector3.forward);
            }
            public void Polygon(Vector3[] face,Surface mat,Vector3 normal){
                Vector3 center=Vector3.zero,min=face[0],max=face[0];
                foreach(var p in face){center+=p;min=Vector3.Min(min,p);max=Vector3.Max(max,p);}center/=face.Length;
                Vector2 U(Vector3 p)=>new Vector2((p.x-min.x)/Mathf.Max(.001f,max.x-min.x),(p.y-min.y)/Mathf.Max(.001f,max.y-min.y));
                for(int i=0;i<face.Length;i++){int j=(i+1)%face.Length;
                    Tri(center,face[i],face[j],mat,normal,U(center),U(face[i]),U(face[j]));}
            }
            public void Strip(Vector3 a,Vector3 b,float width,Surface mat){
                Vector3 w=Vector3.Cross((b-a).normalized,Vector3.back)*width*.5f;
                Quad(a-w,b-w,b+w,a+w,mat,Vector3.back);
            }
            public void Diamond(Vector3 p,float w,float h,Surface mat){
                Quad(p+Vector3.left*w,p+Vector3.up*h,p+Vector3.right*w,p+Vector3.down*h,mat,Vector3.back);
            }
            public void DomedStud(Vector3 p,float radius,float height){
                const int count=12;
                for(int i=0;i<count;i++){
                    float a=i*Mathf.PI*2/count,b=(i+1)*Mathf.PI*2/count;
                    Vector3 u=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0),v=new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                    Vector3 n=(u+v).normalized+Vector3.back;
                    Quad(p+u*radius,p+v*radius,p+v*(radius*.66f)+Vector3.back*(height*.72f),
                        p+u*(radius*.66f)+Vector3.back*(height*.72f),Surface.Brass,n);
                    Tri(p+u*(radius*.66f)+Vector3.back*(height*.72f),p+v*(radius*.66f)+Vector3.back*(height*.72f),
                        p+Vector3.back*height,Surface.Brass,Vector3.back,new Vector2(0,0),new Vector2(1,0),Vector2.one*.5f);
                }
            }
            public void Pipe(Surface mat,float radius,params Vector3[] pts){
                const int sides=8;
                for(int j=0;j<pts.Length-1;j++){
                    Vector3 d=(pts[j+1]-pts[j]).normalized;
                    Vector3 a=Vector3.Cross(d,Vector3.forward).normalized;
                    if(a.sqrMagnitude<.5f)a=Vector3.Cross(d,Vector3.up).normalized;
                    Vector3 b=Vector3.Cross(d,a).normalized;
                    for(int i=0;i<sides;i++){
                        float t=i*Mathf.PI*2/sides,q=(i+1)*Mathf.PI*2/sides;
                        Vector3 u=a*Mathf.Cos(t)+b*Mathf.Sin(t),v=a*Mathf.Cos(q)+b*Mathf.Sin(q);
                        Quad(pts[j]+u*radius,pts[j]+v*radius,pts[j+1]+v*radius,pts[j+1]+u*radius,mat,(u+v).normalized);
                    }
                }
            }
            public void Gutter(){
                // Cross section of the recessed central seam, behind
                // planar leaves; make the turned page hide it naturally.
                float[] xs={-.075f,-.044f,-.024f,0,.024f,.044f,.075f};
                float[] zs={-.072f,-.069f,-.041f,-.023f,-.041f,-.069f,-.072f};
                for(int i=0;i<xs.Length-1;i++){
                    Quad(new Vector3(xs[i],-1.146f,zs[i]),new Vector3(xs[i],1.146f,zs[i]),
                        new Vector3(xs[i+1],1.146f,zs[i+1]),new Vector3(xs[i+1],-1.146f,zs[i+1]),Surface.Fold,Vector3.back);
                }
            }
            public void Bookmark(){
                var left=new[]{new Vector3(.023f,-.94f,-.084f),new Vector3(.025f,-1.10f,-.085f),new Vector3(.046f,-1.22f,-.061f),new Vector3(.066f,-1.32f,-.091f)};
                var right=new[]{new Vector3(.095f,-.94f,-.084f),new Vector3(.097f,-1.10f,-.085f),new Vector3(.116f,-1.22f,-.062f),new Vector3(.136f,-1.32f,-.091f)};
                for(int i=0;i<left.Length-1;i++){
                    Quad(left[i],left[i+1],right[i+1],right[i],Surface.Ribbon,Vector3.back);
                    // Slightly raised stitch line on each visible edge.
                    Strip(left[i]+Vector3.back*.001f,left[i+1]+Vector3.back*.001f,.0025f,Surface.Thread);
                    Strip(right[i]+Vector3.back*.001f,right[i+1]+Vector3.back*.001f,.0025f,Surface.Thread);
                }
                Vector3 a=left[3]+Vector3.down*.075f,b=right[3]+Vector3.down*.075f,m=(left[3]+right[3])*.5f+Vector3.down*.034f;
                Tri(left[3],a,m,Surface.Ribbon,Vector3.back,Vector2.zero,Vector2.up,Vector2.one);
                Tri(left[3],m,right[3],Surface.Ribbon,Vector3.back,Vector2.zero,Vector2.up,Vector2.one);
                Tri(right[3],m,b,Surface.Ribbon,Vector3.back,Vector2.zero,Vector2.up,Vector2.one);
            }
            public Mesh Finish(){
                var m=new Mesh{name="Original grimoire • leather, sewn spine and paper folios"};
                if(vertices.Count>65535)m.indexFormat=IndexFormat.UInt32;
                m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.subMeshCount=indices.Length;
                for(int i=0;i<indices.Length;i++)m.SetTriangles(indices[i],i,false);
                m.RecalculateBounds();m.RecalculateTangents();return m;
            }
        }

        public void Dispose(){
            if(disposed)return;disposed=true;
            if(Root){Root.gameObject.SetActive(false);UnityEngine.Object.Destroy(Root.gameObject);}
            if(mesh)UnityEngine.Object.Destroy(mesh);
            foreach(var m in ownedMaterials)if(m)UnityEngine.Object.Destroy(m);
            foreach(var t in ownedTextures)if(t)UnityEngine.Object.Destroy(t);
            ownedMaterials.Clear();ownedTextures.Clear();
        }
    }
}
