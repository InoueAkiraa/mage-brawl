using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Gameplay;
using GraphicsTier=BrawlArcano.Gameplay.GraphicsTier;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.VFX {
    /// <summary>Volcanic temple events, all outside the authored combat diameter.
    /// A real summit supplies the eruption and shadow. Six exterior channels
    /// supply the reversed falls. No collider, hitbox, terrain change, or shared
    /// material mutation: the atmosphere is owned by the director's lease.</summary>
    public sealed class VolcanoLiveEventVisual:ILiveEventVisual {
        const float Tau=Mathf.PI*2;
        const string MaterialKey="LiveVolcanoPhenomenon";
        static readonly int Intensity=Shader.PropertyToID("_EventIntensity"),
            Clock=Shader.PropertyToID("_EventClock"),Mode=Shader.PropertyToID("_PhenomenonMode"),
            Pigment=Shader.PropertyToID("_BaseColor"),Phase=Shader.PropertyToID("_SeedPhase"),
            ThermalPulse=Shader.PropertyToID("_ArcaneVolcanicPulse");
        enum Kind{Core,Billow,Shock,Cinder,AshBank,Shaft,Braid,Drop}
        sealed class Piece {
            public MeshRenderer Renderer;public Kind Type;public int Index;
            public GraphicsTier Minimum;public float Seed;
        }
        readonly GameObject root;
        readonly string id;
        readonly Material material;
        readonly List<Piece> pieces=new List<Piece>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly AudioClip cue;
        readonly AudioSource audio;
        readonly float variant,basinY;
        readonly Vector3 crater=BiomeLook.VolcanoCrater;
        readonly float[] channelAngles=new float[6];
        bool climaxPlayed,disposed;
        int triangles;
        public int VisibleObjects{
            get{int n=0;foreach(var p in pieces)if(p.Renderer&&p.Renderer.enabled&&p.Renderer.gameObject.activeInHierarchy)n++;return n;}
        }
        public int MeshTriangles=>triangles;
        public VolcanoLiveEventVisual(LiveEventFrame frame,ArenaRuntime arena,ArtCatalog art){
            id=frame.Spec.Id;
            if(id!="volcano_caldera"&&id!="volcano_ash"&&id!="volcano_inversion")throw new ArgumentException("Unknown volcanic event: "+id);
            material=art.Material(MaterialKey);
            if(!material)throw new InvalidOperationException("Live event material not baked: "+MaterialKey);
            variant=(frame.Seed%997)/997f;
            basinY=arena.Spec.theme.belowY;
            root=new GameObject("Live event presentation • "+id);root.transform.SetParent(arena.transform,false);
            if(id=="volcano_caldera"){
                var plume=Own(Tube(false));
                Add("Crater • incandescent column",plume,Kind.Core,0,GraphicsTier.Potato);
                var cloud=Own(Billow());
                for(int i=0;i<10;i++)
                    Add("Crater • cauliflower lobe "+(i+1),cloud,Kind.Billow,i,i<4?GraphicsTier.Potato:i<7?GraphicsTier.Medium:GraphicsTier.High);
                var ring=Own(Ring());
                Add("Crater • expanding condensation wave",ring,Kind.Shock,0,GraphicsTier.Potato);
                Add("Crater • echo of eruption",ring,Kind.Shock,1,GraphicsTier.High);
                var shard=Own(Clinker());
                for(int i=0;i<8;i++)
                    Add("Crater • distant molten clinker "+(i+1),shard,Kind.Cinder,i,i<3?GraphicsTier.Potato:i<5?GraphicsTier.Medium:GraphicsTier.High);
            }else if(id=="volcano_ash"){
                var cloud=Own(Billow(.45f));
                // The first bank is centered exactly along the real crater
                // direction. It blocks that source before cooling the key.
                for(int i=0;i<9;i++)
                    Add("Obsidian front • turbulent ash bank "+(i+1),cloud,Kind.AshBank,i,i<5?GraphicsTier.Potato:i<7?GraphicsTier.Medium:GraphicsTier.High);
            }else{
                // Use the same channel equation as ExtremeDressing.MoltenBasin.
                // Six roots come from non-walkable drainage rills, r=42m.
                const float r=42;
                int found=0;float previous=Channel(0,r);
                for(int j=1;j<=720&&found<6;j++){
                    float a=Tau*j/720f,p=Channel(a,r);
                    if(previous*p<0){channelAngles[found++]=a-Tau/1440f;}
                    previous=p;
                }
                if(found<6)for(int i=0;i<6;i++)channelAngles[i]=i*Tau/6f;
                var shaft=Own(Tube(true));
                for(int i=0;i<6;i++)
                    Add("Reversed waterfall • exterior drainage shaft "+i,shaft,Kind.Shaft,i,GraphicsTier.Potato);
                var braid=Own(Tube(true,.38f));
                for(int i=0;i<6;i++)
                    Add("Reversed waterfall • braided filament "+i,braid,Kind.Braid,i,i<3?GraphicsTier.Medium:GraphicsTier.High);
                var shard=Own(Clinker());
                for(int i=0;i<8;i++)
                    Add("Reversed waterfall • rising obsidian bead "+i,shard,Kind.Drop,i,i<3?GraphicsTier.Potato:i<5?GraphicsTier.Medium:GraphicsTier.High);
            }
            cue=VolcanoCue(id,frame.Seed);
            audio=root.AddComponent<AudioSource>();audio.clip=cue;audio.playOnAwake=false;audio.spatialBlend=0;
            audio.volume=.30f;audio.Play();
            ApplyBudget();
        }
        static float Channel(float a,float r)=>Mathf.Sin(a*3+r*.056f+.58f*Mathf.Sin(a*2+r*.09f));
        Mesh Own(Mesh mesh){meshes.Add(mesh);for(int i=0;i<mesh.subMeshCount;i++)triangles+=(int)mesh.GetIndexCount(i)/3;return mesh;}
        void Add(string name,Mesh mesh,Kind type,int index,GraphicsTier tier){
            var g=new GameObject(name);g.transform.SetParent(root.transform,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            pieces.Add(new Piece{Renderer=r,Type=type,Index=index,Minimum=tier,Seed=index*1.719f+variant*9.4f});
        }
        public void ApplyBudget(){
            foreach(var p in pieces)if(p.Renderer)p.Renderer.enabled=(int)GraphicsQuality.Active>=(int)p.Minimum;
        }
        void Place(Piece p,Vector3 where,Vector3 scale,Quaternion rotation,Color tint,float mode,float intensity,float elapsed){
            p.Renderer.transform.localPosition=where;p.Renderer.transform.localScale=scale;
            p.Renderer.transform.localRotation=rotation;
            block.Clear();block.SetColor(Pigment,tint);block.SetFloat(Mode,mode);
            block.SetFloat(Intensity,intensity);block.SetFloat(Clock,elapsed);block.SetFloat(Phase,p.Seed);
            p.Renderer.SetPropertyBlock(block);
        }
        public LiveAtmosphereFrame Apply(LiveEventFrame f){
            if(disposed)return new LiveAtmosphereFrame(Color.white,0,1);
            float s=f.Intensity,t=f.Elapsed;
            if(f.Phase==LiveEventPhase.Active&&!climaxPlayed){
                climaxPlayed=true;audio.Stop();audio.pitch=id=="volcano_caldera"?.66f:id=="volcano_ash"?.82f:1.12f;
                audio.volume=.34f;audio.Play();
            }
            // Smooth warning-to-climax spatial change as well as fade.
            float rise=Mathf.SmoothStep(.10f,1.0f,s);
            if(id=="volcano_caldera"){
                foreach(var p in pieces){
                    if(!p.Renderer.enabled)continue;
                    int i=p.Index;float a=Tau*i/10+variant*.36f;
                    if(p.Type==Kind.Core){
                        var height=31+4*Mathf.Sin(t*.83f);
                        Place(p,crater+Vector3.up*.6f,new Vector3(3.6f*rise,height*rise,3.6f*rise),
                            Quaternion.Euler(0,t*9,0),new Color(1f,.78f,.55f,.94f),1,s,t);
                    }else if(p.Type==Kind.Billow){
                        // Lower connected neck; upper broad umbrella travels
                        // downwind only AFTER emerging from the real summit.
                        float top=i<4?(.17f+i*.15f):(.68f+.13f*Mathf.Sin(i*2.17f));
                        float spread=(i<4?2.35f+i*.9f:8.0f+(i%3)*3.1f)*rise;
                        var pos=crater+Vector3.up*((9f+top*33f)*rise)+
                            new Vector3(Mathf.Cos(a)*spread+(top*top*5f*rise),0,Mathf.Sin(a)*spread);
                        float width=(i<4?3.8f+i*1.3f:8.1f+(i%3)*1.5f)*rise;
                        float wobble=1+.07f*Mathf.Sin(t*1.4f+p.Seed);
                        var tint=i<3?new Color(.80f,.37f,.19f,.82f):new Color(.33f,.29f,.36f,.90f);
                        Place(p,pos,new Vector3(width*wobble,width*(i<4?1.15f:.84f),width),
                            Quaternion.Euler(7*Mathf.Sin(t*.5f+p.Seed),a*Mathf.Rad2Deg+t*1.4f,6*Mathf.Sin(p.Seed)),tint,0,s,t);
                    }else if(p.Type==Kind.Shock){
                        float wave=Mathf.Repeat(t*.24f+i*.53f,1);
                        float size=4+wave*25;
                        var pos=crater+Vector3.up*((15+wave*18)*rise);
                        Place(p,pos,new Vector3(size,.66f+wave*.55f,size),Quaternion.Euler(7,11,-5),
                            new Color(1.08f,.53f,.17f,.64f),2,s*(1-wave)*.9f,t);
                    }else if(p.Type==Kind.Cinder){
                        float u=Mathf.Repeat(t*.28f+i*.133f,1);
                        a=Tau*i/8+variant*.61f;
                        // Purely scenic high parabola; minimum distance to
                        // canonical arena radius is always >22m.
                        float r=2+u*18*rise;
                        var pos=crater+new Vector3(Mathf.Cos(a)*r,(1+Mathf.Sin(u*Mathf.PI)*27)*rise,Mathf.Sin(a)*r);
                        float size=(.48f+(i%3)*.27f)*rise;
                        Place(p,pos,Vector3.one*size,Quaternion.Euler(t*48+i*31,t*69+i*22,t*42),
                            new Color(1.1f,.95f,.66f,.95f),3,s*Mathf.Sin(u*Mathf.PI),t);
                    }
                }
                Shader.SetGlobalFloat(ThermalPulse,0);
                return new LiveAtmosphereFrame(new Color(1,.46f,.20f),s*.38f,1+s*.15f);
            }
            if(id=="volcano_ash"){
                float sourceAngle=Mathf.Atan2(crater.z,crater.x);
                foreach(var p in pieces){
                    if(!p.Renderer.enabled)continue;
                    int i=p.Index;
                    // Five spanning banks; additional upper folds on better
                    // profiles. The middle soot mass stays on the source ray.
                    float offset=i==0?0:(i%2==1?1:-1)*((i+1)/2)*.31f;
                    float a=sourceAngle+offset+.075f*Mathf.Sin(t*.27f+p.Seed);
                    float radius=53+(i%3)*1.3f;
                    float sourceHeight=radius*crater.y/new Vector2(crater.x,crater.z).magnitude;
                    float height=sourceHeight-1.2f+2.1f*Mathf.Sin(i*1.71f);
                    // Interlock the higher rolls with the base front; their
                    // centres are not isolated floating separate masses.
                    if(i>=5){
                        a=sourceAngle+(i-6.5f)*.29f+.06f*Mathf.Sin(t*.26f+p.Seed);
                        height=sourceHeight+8.5f+2.1f*Mathf.Sin(i*2.0f);
                        radius=56+(i%2)*2.7f;
                    }
                    var pos=new Vector3(Mathf.Cos(a)*radius,height+1.25f*Mathf.Sin(t*.30f+i),Mathf.Sin(a)*radius);
                    // Continuously overlapping rounded banks cover the
                    // actual light-source ray, never the walkable floor.
                    float width=(i==0?21.5f:19f+(i%3)*2.2f)*rise;
                    Place(p,pos,new Vector3(width,(i>=5?10.3f:13.3f)*rise,width*.81f),Quaternion.Euler(2,-a*Mathf.Rad2Deg+90,4),
                        new Color(.38f,.34f,.39f,.91f),4,s,t);
                }
                Shader.SetGlobalFloat(ThermalPulse,s*(.52f+.35f*Mathf.Sin(t*2.18f)));
                // Source—not a second artificial sun—is obscured. Hazard
                // emission pulses while hue and physical boundaries remain.
                return new LiveAtmosphereFrame(new Color(.28f,.30f,.42f),s*.63f,1-s*.42f);
            }
            if(id=="volcano_inversion"){
                foreach(var p in pieces){
                    if(!p.Renderer.enabled)continue;
                    int i=p.Index;float a=channelAngles[i%6];var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    var tangent=new Vector3(-radial.z,0,radial.x);
                    var foot=radial*42+Vector3.up*(basinY+.40f);
                    float height=(49+(i%3)*8)*rise*(.93f+.07f*Mathf.Sin(t*.78f+p.Seed));
                    float width=(1.75f+(i%2)*.50f)*rise;
                    if(p.Type==Kind.Shaft){
                        Place(p,foot,new Vector3(width,height,width),Quaternion.Euler(0,t*11+i*33,0),
                            new Color(1,.82f,.52f,.93f),1,s,t);
                    }else if(p.Type==Kind.Braid){
                        var pos=foot+tangent*(1.15f+Mathf.Sin(t*.6f+i)*.42f)*rise;
                        Place(p,pos,new Vector3(width*1.25f,height*1.08f,width*1.25f),
                            Quaternion.Euler(0,-t*19+i*49,0),new Color(1.18f,1.03f,.73f,.67f),1,s,t);
                    }else{
                        float u=Mathf.Repeat(t*.22f+p.Seed*.20f,1);
                        var pos=foot+Vector3.up*(height*u)+tangent*Mathf.Sin(t*1.5f+i)*2.4f*rise;
                        float size=(.63f+(i%3)*.32f)*rise*(1-.30f*u);
                        Place(p,pos,Vector3.one*size,Quaternion.Euler(i*27+t*38,i*13+t*49,t*57),
                            new Color(1.1f,.83f,.51f,.95f),3,s*Mathf.Sin(u*Mathf.PI),t);
                    }
                }
                Shader.SetGlobalFloat(ThermalPulse,s*.36f);
                return new LiveAtmosphereFrame(new Color(1,.57f,.30f),s*.23f,1+s*.09f);
            }
            return new LiveAtmosphereFrame(Color.white,0,1);
        }
        public void Dispose(){
            if(disposed)return;disposed=true;
            Shader.SetGlobalFloat(ThermalPulse,0);
            if(root){root.SetActive(false);UnityEngine.Object.Destroy(root);}
            foreach(var mesh in meshes)if(mesh)UnityEngine.Object.Destroy(mesh);
            meshes.Clear();pieces.Clear();triangles=0;if(cue)UnityEngine.Object.Destroy(cue);
        }

        // Original triangulated shapes. The shared meshes use metre-scale
        // transforms; no particle cards impersonate the distant landmarks.
        static Mesh Finish(string name,List<Vector3> vertices,List<Vector2> uv,List<int> triangles,float padding=0){
            var m=new Mesh{name=name};m.SetVertices(vertices);m.SetUVs(0,uv);m.SetTriangles(triangles,0);
            m.RecalculateNormals();m.RecalculateBounds();
            var bounds=m.bounds;bounds.Expand(padding);m.bounds=bounds;
            return m;
        }
        static Mesh Billow(float amplitude=1f){
            const int sides=24,rows=17,stride=sides+1;
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int j=0;j<=rows;j++){
                float y=j/(float)rows,theta=y*Mathf.PI;
                for(int i=0;i<=sides;i++){
                    float x=i/(float)sides,a=x*Tau;
                    var d=new Vector3(Mathf.Sin(theta)*Mathf.Cos(a),Mathf.Cos(theta),Mathf.Sin(theta)*Mathf.Sin(a));
                    // Rounded lobes rather than uniformly smooth sphere or
                    // random jagged rock. Seam and poles use identical field.
                    float lobe=.13f*Mathf.Sin(d.x*7.5f+d.y*4.3f)*Mathf.Cos(d.z*6.4f-d.y*3f)
                        +.11f*Mathf.Sin(d.z*9.1f+d.x*3.7f)*Mathf.Cos(d.y*7.7f)
                        +.055f*Mathf.Cos(d.x*13+d.z*8.1f);
                    v.Add(d*(.97f+lobe*amplitude));uv.Add(new Vector2(x,y));
                    if(i<sides&&j<rows){int q=j*stride+i;tri.AddRange(new[]{q,q+1,q+stride+1,q,q+stride+1,q+stride});}
                }
            }
            return Finish("Caldera • sculpted rolling smoke",v,uv,tri);
        }
        static Mesh Tube(bool inverse,float strand=1f){
            const int sides=22,rows=32,stride=sides+1;
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int j=0;j<=rows;j++){
                float y=j/(float)rows;float twist=(inverse?1.9f:1.25f)*Tau*y;
                float spiral=(inverse?.34f:.18f)*Mathf.Sin(y*Mathf.PI);
                float profile=inverse?(.55f+.51f*Mathf.Sin(y*Mathf.PI))*(1-.68f*Mathf.Pow(y,2.9f)):
                    (.43f+.75f*Mathf.Sin(y*Mathf.PI))*(1-.86f*Mathf.Pow(y,4));
                for(int i=0;i<=sides;i++){
                    float x=i/(float)sides,a=x*Tau+twist;
                    float radius=profile*strand*(1+.16f*Mathf.Sin(a*3-twist*1.51f)+.08f*Mathf.Cos(a*5+y*27));
                    v.Add(new Vector3(Mathf.Cos(a)*radius+Mathf.Cos(twist)*spiral,y,Mathf.Sin(a)*radius+Mathf.Sin(twist)*spiral));
                    uv.Add(new Vector2(x,y));
                    if(i<sides&&j<rows){int q=j*stride+i;tri.AddRange(new[]{q,q+stride,q+stride+1,q,q+stride+1,q+1});}
                }
            }
            return Finish(inverse?"Caldera • rising helical melt":"Caldera • turbulent fire column",v,uv,tri,.45f);
        }
        static Mesh Ring(){
            const int sides=64,rows=6,stride=rows+1;
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            for(int i=0;i<=sides;i++){
                float x=i/(float)sides,a=x*Tau,baseR=1+.035f*Mathf.Sin(a*9)+.028f*Mathf.Sin(a*17);
                for(int j=0;j<=rows;j++){
                    float y=j/(float)rows,b=y*Tau;
                    float radius=baseR+.027f*Mathf.Cos(b);
                    v.Add(new Vector3(Mathf.Cos(a)*radius,.091f*Mathf.Sin(b),Mathf.Sin(a)*radius));
                    uv.Add(new Vector2(x,y));
                    if(i<sides&&j<rows){int q=i*stride+j;tri.AddRange(new[]{q,q+1,q+stride+1,q,q+stride+1,q+stride});}
                }
            }
            return Finish("Caldera • warped toroidal shock",v,uv,tri);
        }
        static Mesh Clinker(){
            var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
            // Twisted triangular polyhedron, no built-in primitive/collider.
            const int n=7;
            var upper=new Vector3[n];var lower=new Vector3[n];
            for(int i=0;i<n;i++){
                float a=i*Tau/n,r=.7f+.21f*Mathf.Sin(i*4.1f);
                upper[i]=new Vector3(Mathf.Cos(a)*r,.36f+.14f*Mathf.Sin(a*3),Mathf.Sin(a)*r);
                lower[i]=new Vector3(Mathf.Cos(a+.21f)*r*.72f,-.44f,Mathf.Sin(a+.21f)*r*.72f);
            }
            void Face(Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.up);tri.AddRange(new[]{k,k+1,k+2});}
            for(int i=0;i<n;i++){
                int next=(i+1)%n;
                Face(new Vector3(.13f,1.1f,-.15f),upper[next],upper[i]);
                Face(lower[i],upper[i],upper[next]);Face(lower[i],upper[next],lower[next]);
                Face(new Vector3(-.10f,-.93f,.10f),lower[i],lower[next]);
            }
            return Finish("Caldera • faceted incandescent clinker",v,uv,tri);
        }

        // Original deterministic audio, distinct from magical hit cues.
        static AudioClip VolcanoCue(string id,uint seed){
            const int rate=22050,count=rate*3;
            var wave=new float[count];float low=0,last=0,phase=0,peak=.001f;
            uint rng=seed==0?187u:seed;
            for(int i=0;i<count;i++){
                float u=i/(float)(count-1);
                unchecked{rng^=rng<<13;rng^=rng>>17;rng^=rng<<5;}
                float n=(rng&65535)/32767.5f-1;
                low=Mathf.Lerp(low,n,.026f);float grit=n-last;last=n;
                float hz=id=="volcano_caldera"?Mathf.Lerp(46,30,u):id=="volcano_ash"?Mathf.Lerp(112,67,u):Mathf.Lerp(47,158,u);
                phase+=Tau*hz/rate;
                float envelope=Mathf.Pow(Mathf.Sin(Mathf.PI*u),1.55f);
                float signal=id=="volcano_caldera"?.63f*Mathf.Sin(phase)+.48f*low+.17f*grit*Mathf.Exp(-5*Mathf.Abs(u-.32f)):
                    id=="volcano_ash"?.42f*low+.17f*grit+.11f*Mathf.Sin(phase*.74f)+.08f*Mathf.Sin(phase*1.5f):
                    .26f*Mathf.Sin(phase)+.21f*Mathf.Sin(phase*1.51f)+.16f*Mathf.Sin(phase*2.01f)+.17f*low;
                wave[i]=signal*envelope;peak=Mathf.Max(peak,Mathf.Abs(wave[i]));
            }
            for(int i=0;i<count;i++)wave[i]*=.65f/peak;
            var clip=AudioClip.Create("Original volcanic phenomenon • "+id,count,1,rate,false);clip.SetData(wave,0);return clip;
        }
    }
}
