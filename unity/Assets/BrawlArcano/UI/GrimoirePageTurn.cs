using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.UI {
    /// <summary>A physical double-faced leaf for the real lobby grimoire.
    /// Root convention: XY pages, fixed central Y hinge, camera on -Z.
    /// Both paper surfaces and the original ink strokes deform together.
    /// Interactive page data remains native uGUI; this never captures UI
    /// into a screenshot or modifies the combat interface.</summary>
    public sealed class GrimoirePageTurn:MonoBehaviour {
        const int Columns=32,Rows=14;
        const float Thickness=.007f,InkLift=.0015f;
        public float Duration{get;set;}=.88f;
        public bool Busy{get;private set;}
        public float Progress{get;private set;}
        public bool TurningRightToLeft{get;private set;}
        // Explicit presentation-only review path. Production Update uses
        // unscaled UI time, so pause/timeScale never strands a turning page.
        public bool ManualSampling{get;set;}
        public Transform Leaf=>leaf?leaf.transform:null;
        public Mesh LeafMesh=>mesh;
        public int FrontVertexCount=>gridCount;
        public Vector3 FreeEdgeCenter=>leaf?leaf.transform.TransformPoint(Point(1,.5f,Progress)):Vector3.zero;
        public Vector3 HingeCenter=>leaf?leaf.transform.position:Vector3.zero;

        GameObject leaf;
        MeshFilter filter;MeshRenderer leafRenderer;Mesh mesh;
        Material inkMaterial;Material[] forwardMaterials,reverseMaterials;
        Vector2 leafSize;
        int gridCount,edgeStart,inkStart;
        Vector2[] grid;
        readonly List<(int a,int b)> boundary=new List<(int,int)>();
        readonly List<InkPatch> inkPatches=new List<InkPatch>();
        Vector3[] vertices,normals;
        Vector2[] uv;
        Action onCommit,onSettled;
        bool committed,initialized;
        int serial;

        public void Initialize(Transform hinge,Vector2 size,Material front,Material back,Material edge,int layer){
            if(!hinge||!front||!back||size.x<.1f||size.y<.1f)
                throw new ArgumentException("Grimoire turn requires a real hinge, two paper materials and a leaf size");
            ReleaseOwned();
            leafSize=size;
            leaf=new GameObject("Grimoire leaf • solid two-sided curl");
            leaf.hideFlags=HideFlags.DontSave;leaf.layer=Mathf.Clamp(layer,0,31);
            leaf.transform.SetParent(hinge,false);
            filter=leaf.AddComponent<MeshFilter>();
            leafRenderer=leaf.AddComponent<MeshRenderer>();
            leafRenderer.shadowCastingMode=ShadowCastingMode.Off;leafRenderer.receiveShadows=false;
            leafRenderer.lightProbeUsage=LightProbeUsage.Off;leafRenderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            // Borrow the book asset's referenced URP Lit paper shaders.
            // Only the ink clone is owned here. Do not mutate the shared
            // parchment or any post-process/pigment setting.
            var edgeMaterial=edge?edge:front;
            inkMaterial=new Material(edgeMaterial){name="Original turning-page ink",hideFlags=HideFlags.DontSave};
            if(inkMaterial.HasProperty("_BaseMap"))inkMaterial.SetTexture("_BaseMap",Texture2D.whiteTexture);
            if(inkMaterial.HasProperty("_BaseColor"))inkMaterial.SetColor("_BaseColor",new Color(.22f,.105f,.047f,1));
            if(inkMaterial.HasProperty("_Metallic"))inkMaterial.SetFloat("_Metallic",0);
            if(inkMaterial.HasProperty("_Smoothness"))inkMaterial.SetFloat("_Smoothness",.22f);
            forwardMaterials=new[]{front,back,edgeMaterial,inkMaterial};
            reverseMaterials=new[]{back,front,edgeMaterial,inkMaterial};
            mesh=new Mesh{name="Grimoire • double-faced deforming leaf",hideFlags=HideFlags.DontSave};
            mesh.MarkDynamic();filter.sharedMesh=mesh;
            CreateTopology();
            TurningRightToLeft=true;ConfigureDirection();
            Deform(0);
            leaf.SetActive(false);
            Progress=0;Busy=false;initialized=true;
        }

        /// <summary>Accepts only one navigation request at a time. The
        /// caller disables raycasts/navigation in native page canvases.
        /// At midpoint the real content callback executes exactly once;
        /// at settling, native controls may become interactive again.
        /// </summary>
        public bool TryTurn(bool rightToLeft,Action commit,Action settled){
            if(!initialized||!isActiveAndEnabled||!leaf||Busy)return false;
            serial++;Busy=true;committed=false;Progress=0;TurningRightToLeft=rightToLeft;
            onCommit=commit;onSettled=settled;ConfigureDirection();Deform(0);
            leaf.SetActive(true);return true;
        }

        void Update(){
            if(Busy&&!ManualSampling)Advance(Mathf.Max(0,Time.unscaledDeltaTime)/Mathf.Max(.15f,Duration)+Progress);
        }
        /// <summary>Monotonic normalized samples, only when explicitly in
        /// presentation review mode. Executes the same real callbacks and
        /// geometry as a normal turn, never a separate offline render.</summary>
        public bool SampleForReview(float normalizedProgress){
            if(!ManualSampling||!Busy||float.IsNaN(normalizedProgress)||float.IsInfinity(normalizedProgress)
                ||normalizedProgress<Progress)return false;
            Advance(normalizedProgress);return true;
        }
        void Advance(float p){
            if(!Busy)return;
            int current=serial;Progress=Mathf.Clamp01(p);Deform(Progress);
            if(Progress>=.5f&&!committed)CommitOnce();
            if(!Busy||current!=serial)return; // callback may close/reopen lobby
            if(Progress>=1)Settle();
        }
        void CommitOnce(){
            if(committed||!Busy)return;
            committed=true;var callback=onCommit;onCommit=null;
            try{callback?.Invoke();}
            catch{Cancel(false);throw;}
        }
        void Settle(){
            if(!Busy)return;
            var callback=onSettled;
            Busy=false;Progress=1;onCommit=null;onSettled=null;
            if(leaf)leaf.SetActive(false);
            callback?.Invoke();
        }
        /// <summary>Cancel(false) discards pending callbacks (already
        /// committed page belongs to the UI manager). Cancel(true) finishes
        /// the requested spread, committing and settling at most once.</summary>
        public void Cancel(bool completeRequested=false){
            if(!Busy){if(leaf)leaf.SetActive(false);return;}
            if(completeRequested){
                int current=serial;Progress=1;Deform(1);CommitOnce();
                if(Busy&&serial==current)Settle();
                return;
            }
            serial++;Busy=false;committed=false;Progress=0;onCommit=null;onSettled=null;
            if(leaf)leaf.SetActive(false);
        }
        void OnDisable()=>Cancel(false);
        void OnDestroy()=>ReleaseOwned();
        void ReleaseOwned(){
            Cancel(false);initialized=false;
            if(leaf)Release(leaf);
            if(mesh)Release(mesh);
            if(inkMaterial)Release(inkMaterial);
            leaf=null;filter=null;leafRenderer=null;mesh=null;inkMaterial=null;
            forwardMaterials=reverseMaterials=null;grid=null;vertices=normals=null;uv=null;
            boundary.Clear();inkPatches.Clear();
        }
        static void Release(UnityEngine.Object obj){
            if(!obj)return;if(Application.isPlaying)UnityEngine.Object.Destroy(obj);else UnityEngine.Object.DestroyImmediate(obj);
        }

        int At(int c,int r)=>r*(Columns+1)+c;
        void CreateTopology(){
            gridCount=(Columns+1)*(Rows+1);grid=new Vector2[gridCount];
            for(int y=0;y<=Rows;y++)for(int x=0;x<=Columns;x++)
                grid[At(x,y)]=new Vector2(x/(float)Columns,y/(float)Rows);
            // CCW boundary in UV space: hinge bottom -> free edge -> top
            // -> hinge. Each seam segment has its own physical side normals.
            for(int x=0;x<Columns;x++)boundary.Add((At(x,0),At(x+1,0)));
            for(int y=0;y<Rows;y++)boundary.Add((At(Columns,y),At(Columns,y+1)));
            for(int x=Columns;x>0;x--)boundary.Add((At(x,Rows),At(x-1,Rows)));
            for(int y=Rows;y>0;y--)boundary.Add((At(0,y),At(0,y-1)));
            edgeStart=gridCount*2;inkStart=edgeStart+boundary.Count*4;
            // Two independently authored sets of ornamental ink. These are
            // vector geometry attached to the leaf's UVs, not a screenshot.
            inkPatches.Add(Manuscript(true));inkPatches.Add(Manuscript(false));
            int total=inkStart;
            foreach(var p in inkPatches){p.Start=total;total+=p.Points.Count;}
            vertices=new Vector3[total];normals=new Vector3[total];uv=new Vector2[total];
            mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.subMeshCount=4;
            mesh.bounds=new Bounds(new Vector3(0,0,-leafSize.x*.5f),new Vector3(leafSize.x*2.08f,leafSize.y*1.10f,leafSize.x*1.1f));
        }
        static void Triangle(List<int> dst,int a,int b,int c,bool reverse){
            dst.Add(a);dst.Add(reverse?c:b);dst.Add(reverse?b:c);
        }
        static void Quad(List<int> dst,int a,int b,int c,int d,bool reverse){
            Triangle(dst,a,b,c,reverse);Triangle(dst,a,c,d,reverse);
        }
        void ConfigureDirection(){
            leafRenderer.sharedMaterials=TurningRightToLeft?forwardMaterials:reverseMaterials;
            var frontFaces=new List<int>(Columns*Rows*6);var backFaces=new List<int>(Columns*Rows*6);
            var edgeFaces=new List<int>(boundary.Count*6);var inkFaces=new List<int>();
            bool right=TurningRightToLeft;
            for(int y=0;y<Rows;y++)for(int x=0;x<Columns;x++){
                int a=At(x,y),b=At(x+1,y),c=At(x+1,y+1),d=At(x,y+1);
                Quad(frontFaces,a,b,c,d,right);Quad(backFaces,a+gridCount,b+gridCount,c+gridCount,d+gridCount,!right);
            }
            for(int i=0;i<boundary.Count;i++){int k=edgeStart+4*i;Quad(edgeFaces,k,k+1,k+2,k+3,!right);}
            foreach(var p in inkPatches)for(int i=0;i<p.Faces.Count;i+=3)
                Triangle(inkFaces,p.Start+p.Faces[i],p.Start+p.Faces[i+1],p.Start+p.Faces[i+2],true);
            for(int i=0;i<gridCount;i++){
                var q=grid[i];uv[i]=new Vector2(right?q.x:1-q.x,q.y);uv[gridCount+i]=new Vector2(right?1-q.x:q.x,q.y);
            }
            for(int i=0;i<boundary.Count;i++){
                int k=edgeStart+i*4;float u=i/(float)boundary.Count,v=(i+1)/(float)boundary.Count;
                uv[k]=new Vector2(u,0);uv[k+1]=new Vector2(v,0);uv[k+2]=new Vector2(v,1);uv[k+3]=new Vector2(u,1);
            }
            foreach(var p in inkPatches)for(int i=0;i<p.Points.Count;i++)uv[p.Start+i]=p.Points[i];
            mesh.uv=uv;mesh.SetTriangles(frontFaces,0,false);mesh.SetTriangles(backFaces,1,false);
            mesh.SetTriangles(edgeFaces,2,false);mesh.SetTriangles(inkFaces,3,false);
        }

        // The integral of a changing tangent angle along u gives a
        // length-preserving cylindrical curl; a small row-phase offset
        // gives the free top corner its own natural diagonal wave.
        Vector3 Point(float u,float v,float p){
            float flex=Mathf.Sin(Mathf.PI*Mathf.Clamp01(p));
            float ease=Mathf.SmoothStep(0,1,Mathf.Clamp01(p));
            float rowPhase=Mathf.Clamp01(ease+(v-.5f)*.145f*flex);
            float angle=Mathf.PI*rowPhase;
            float curl=Mathf.Min(.92f*flex,1.8f*Mathf.Min(angle,Mathf.PI-angle));
            float begin=angle-curl*.5f,along=begin+curl*u;
            float x,z;
            if(curl<.0002f){x=leafSize.x*u*Mathf.Cos(angle);z=-leafSize.x*u*Mathf.Sin(angle);}
            else{
                x=leafSize.x*(Mathf.Sin(along)-Mathf.Sin(begin))/curl;
                z=leafSize.x*(Mathf.Cos(along)-Mathf.Cos(begin))/curl;
            }
            if(!TurningRightToLeft)x=-x;
            float y=(v-.5f)*leafSize.y+.018f*leafSize.x*flex*Mathf.Sin(Mathf.PI*u)*(2*v-1);
            return new Vector3(x,y,z);
        }
        Vector3 FrontNormal(float u,float v,float p){
            const float e=.003f;
            var du=Point(Mathf.Min(1,u+e),v,p)-Point(Mathf.Max(0,u-e),v,p);
            var dv=Point(u,Mathf.Min(1,v+e),p)-Point(u,Mathf.Max(0,v-e),p);
            // Book front is -Z irrespective of the starting side.
            var n=Vector3.Cross(du,dv)*(TurningRightToLeft?-1:1);
            return n.sqrMagnitude>.0000000001f?n.normalized:Vector3.back;
        }
        void Deform(float p){
            if(!mesh||vertices==null)return;
            float half=Thickness*.5f;
            for(int i=0;i<gridCount;i++){
                var q=grid[i];var center=Point(q.x,q.y,p);var n=FrontNormal(q.x,q.y,p);
                vertices[i]=center+n*half;normals[i]=n;
                vertices[gridCount+i]=center-n*half;normals[gridCount+i]=-n;
            }
            for(int i=0;i<boundary.Count;i++){
                var pair=boundary[i];int a=pair.a,b=pair.b,k=edgeStart+i*4;
                vertices[k]=vertices[a];vertices[k+1]=vertices[b];
                vertices[k+2]=vertices[gridCount+b];vertices[k+3]=vertices[gridCount+a];
                var tangent=(vertices[b]+vertices[gridCount+b]-vertices[a]-vertices[gridCount+a]).normalized;
                var n=(TurningRightToLeft?1:-1)*Vector3.Cross((normals[a]+normals[b]).normalized,tangent);
                for(int j=0;j<4;j++)normals[k+j]=n.normalized;
            }
            foreach(var patch in inkPatches){
                bool front=patch.Preparation==TurningRightToLeft;
                // At each side's resting pose, ink reads left→right; the
                // reverse face never appears text-mirrored.
                bool mirrorU=front?!TurningRightToLeft:TurningRightToLeft;
                for(int i=0;i<patch.Points.Count;i++){
                    var q=patch.Points[i];float u=mirrorU?1-q.x:q.x;
                    var n=FrontNormal(u,q.y,p)*(front?1:-1);
                    vertices[patch.Start+i]=Point(u,q.y,p)+n*(half+InkLift);
                    normals[patch.Start+i]=n;
                }
            }
            mesh.vertices=vertices;mesh.normals=normals;
        }

        // Hand-authored original ink gestures in page coordinates. A
        // preparation sigil, rows of pseudo-script, and a reverse leaf of
        // ornamental sliders. They evoke the book while the actual uGUI
        // pages switch; no fake text or interactive screenshot is baked.
        sealed class InkPatch {
            public bool Preparation;public int Start;
            public readonly List<Vector2> Points=new List<Vector2>();
            public readonly List<int> Faces=new List<int>();
            public void Stroke(Vector2 a,Vector2 b,float width){
                Vector2 d=b-a;if(d.sqrMagnitude<.000001f)return;
                d.Normalize();var n=new Vector2(-d.y,d.x)*(width*.5f);int k=Points.Count;
                Points.Add(a-n);Points.Add(b-n);Points.Add(b+n);Points.Add(a+n);
                Faces.Add(k);Faces.Add(k+1);Faces.Add(k+2);Faces.Add(k);Faces.Add(k+2);Faces.Add(k+3);
            }
            public void Poly(float w,params Vector2[] p){for(int i=0;i<p.Length-1;i++)Stroke(p[i],p[i+1],w);}
            public void Dot(Vector2 center,float r){
                const int sides=10;int k=Points.Count;Points.Add(center);
                for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;Points.Add(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r);}
                for(int i=0;i<sides;i++){Faces.Add(k);Faces.Add(k+1+i);Faces.Add(k+1+(i+1)%sides);}
            }
            public void Ring(Vector2 center,float r,float width,int sides){
                for(int i=0;i<sides;i++){
                    float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;
                    Stroke(center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,center+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r,width);
                }
            }
        }
        static Vector2 P(float x,float y)=>new Vector2(x,y);
        static InkPatch Manuscript(bool preparation){
            var ink=new InkPatch{Preparation=preparation};
            // A broken hand-engraved frame, corners and page ornaments.
            float w=.0032f;
            ink.Poly(w,P(.08f,.91f),P(.08f,.08f),P(.92f,.08f),P(.92f,.91f),P(.08f,.91f));
            foreach(float x in new[]{.10f,.90f})foreach(float y in new[]{.10f,.89f})ink.Dot(P(x,y),.012f);
            ink.Poly(.005f,P(.29f,.77f),P(.71f,.77f));
            ink.Poly(.003f,P(.35f,.75f),P(.65f,.75f));
            if(preparation){
                var c=P(.5f,.84f);ink.Ring(c,.050f,.004f,16);ink.Ring(c,.036f,.003f,12);
                ink.Poly(.004f,c+P(-.026f,-.019f),c+P(0,.029f),c+P(.026f,-.019f),c+P(-.026f,-.019f));
                ink.Dot(c,.007f);
                for(int row=0;row<7;row++){
                    float y=.67f-row*.075f;
                    ink.Ring(P(.18f,y),.019f,.003f,row%2==0?5:6);
                    float end=.56f+.17f*Mathf.Sin(row*1.55f+.4f);
                    ink.Stroke(P(.23f,y+.006f),P(end,y+.006f),.0045f);
                    ink.Stroke(P(.23f,y-.010f),P(Mathf.Min(.79f,end-.045f),y-.010f),.0024f);
                    for(int j=0;j<2+(row%3);j++)ink.Dot(P(.75f+j*.028f,y),.0045f);
                }
            }else{
                var c=P(.5f,.84f);ink.Ring(c,.05f,.0045f,10);ink.Ring(c,.027f,.003f,10);
                for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));ink.Stroke(c+d*.049f,c+d*.065f,.009f);}
                for(int row=0;row<5;row++){
                    float y=.65f-row*.095f;ink.Stroke(P(.18f,y+.026f),P(.39f+.06f*Mathf.Sin(row),y+.026f),.005f);
                    ink.Stroke(P(.18f,y),P(.82f,y),.004f);
                    float x=.28f+row*.10f;ink.Ring(P(x,y),.018f,.005f,12);ink.Dot(P(x,y),.009f);
                    ink.Dot(P(.80f,y+.026f),.0055f);
                }
                ink.Poly(.004f,P(.32f,.135f),P(.50f,.115f),P(.68f,.135f));
            }
            return ink;
        }
    }
}
