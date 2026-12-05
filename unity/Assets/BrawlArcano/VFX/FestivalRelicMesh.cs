using System.Collections.Generic;
using BrawlArcano.Art;
using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Two deterministic cohorts of ORIGINAL impossible utensils / modern props.
    /// Both retain the same 0.08m grip and crystal location as the sceptre.</summary>
    public static class FestivalRelicMesh {
        public static readonly string[] Names={
            "Bule do Oráculo","Sino do Riso","Lamparina do Caos","Ampulheta Desastrada",
            "Scanner Interdimensional","Câmera do Amanhã","Holofote da Realidade","Console do Outro Mundo"
        };
        // A seed selects one complete cohort so every mage still has a distinct
        // artifact; the same authority seed produces the same optical/world prop.
        public static int GroupBase(uint seed)=>(seed&4u)==0?4:0;
        // Optional Chaos-only IDs. The eight Festival IDs and deterministic
        // group rules are deliberately unchanged, including Names.Length.
        public const int ChaosProjectorId=8,ChaosLightBladeId=9;
        public static string ChaosName(int id)=>id==ChaosProjectorId?"Projetor do Paradoxo":
            id==ChaosLightBladeId?"Lâmina do Horizonte Partido":throw new System.ArgumentOutOfRangeException(nameof(id));
        public static int BuildVariant(uint seed,int slot)=>GroupBase(seed)+(slot+(int)(seed%4))%4;
        static readonly string[] Slots={"StaffLeather","StaffBronze","StaffGoldEdge","FestivalPorcelain","FestivalEnamel","FestivalInk",
            "FestivalRubber","FestivalMachined","FestivalChrome","FestivalPolymer","FestivalOptic","FestivalDisplay","FestivalLabel","FestivalOrange"};
        const int Leather=0,Bronze=1,Gold=2,Porcelain=3,Enamel=4,Ink=5;
        const int Rubber=6,Machined=7,Chrome=8,Polymer=9,Optic=10,Display=11,Label=12,Orange=13;
        public static Material[] Materials(ArtCatalog art){
            var result=new Material[Slots.Length];for(int i=0;i<Slots.Length;i++)result[i]=art.Material(Slots[i]);return result;
        }
        sealed class Forge {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int>[] triangles=new List<int>[Slots.Length];
            readonly Dictionary<int,Vector3> exactNormals=new Dictionary<int,Vector3>();
            public Forge(){for(int i=0;i<triangles.Length;i++)triangles[i]=new List<int>();}

            // Rounded precision housings: sample a cuboid, project its
            // corners onto the inset sphere, and use true analytic normals.
            // Separate face UVs prevent a stretched micro-finish on bevels.
            public void Box(int mat,Vector3 center,Vector3 size,float bevel,Quaternion rotation, int segments=2){
                var half=size*.5f;bevel=Mathf.Clamp(bevel,.0001f,Mathf.Min(half.x,Mathf.Min(half.y,half.z))*.98f);
                var inner=half-Vector3.one*bevel;
                foreach(var face in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back}){
                    var u=Mathf.Abs(face.y)>.5f?Vector3.right:Vector3.Cross(Vector3.up,face);
                    var v=Vector3.Cross(face,u);
                    float hu=Mathf.Abs(Vector3.Dot(half,u)),hv=Mathf.Abs(Vector3.Dot(half,v)),hn=Mathf.Abs(Vector3.Dot(half,face));
                    float[] Coordinates(float h){
                        var line=new List<float>();
                        for(int j=0;j<=segments;j++)line.Add(-h+bevel*j/segments);
                        for(int j=segments;j>=0;j--)line.Add(h-bevel*j/segments);
                        return line.ToArray();
                    }
                    var us=Coordinates(hu);var vs=Coordinates(hv);int first=vertices.Count;
                    foreach(var y in vs)foreach(var x in us){
                        var q=face*hn+u*x+v*y;var closest=new Vector3(
                            Mathf.Clamp(q.x,-inner.x,inner.x),Mathf.Clamp(q.y,-inner.y,inner.y),Mathf.Clamp(q.z,-inner.z,inner.z));
                        var n=(q-closest).normalized;
                        exactNormals[vertices.Count]=rotation*n;
                        vertices.Add(center+rotation*(closest+n*bevel));uv.Add(new Vector2(x/hu*.5f+.5f,y/hv*.5f+.5f));
                    }
                    int w=us.Length;
                    for(int y=0;y<vs.Length-1;y++)for(int x=0;x<w-1;x++){
                        int a=first+y*w+x,b=a+1,c=a+w+1,d=a+w;
                        triangles[mat].AddRange(new[]{a,b,c,a,c,d});
                    }
                }
            }
            public void Box(int mat,Vector3 center,Vector3 size,float bevel,int segments=2)
                =>Box(mat,center,size,bevel,Quaternion.identity,segments);
            public void AxisProfile(int mat,Vector3 center,Vector3 axis,int sides,params (float offset,float radius)[] entries){
                var p=new Vector3[entries.Length];var r=new Vector2[entries.Length];axis.Normalize();
                for(int i=0;i<p.Length;i++){p[i]=center+axis*entries[i].offset;r[i]=Vector2.one*entries[i].radius;}
                Loft(p,r,mat,sides);
            }
            // Moulded grooves on focus, adjustment and rubber cuffs. One
            // annulus rather than dozens of tiny disconnected cubes.
            public void Knurl(int mat,Vector3 center,Vector3 axis,float radial,float length,int teeth=26,float tooth=.003f){
                axis.Normalize();var u=Mathf.Abs(axis.y)>.94f?Vector3.right:Vector3.Cross(Vector3.up,axis).normalized;
                var v=Vector3.Cross(axis,u);int sides=teeth*4,first=vertices.Count;
                float[] offsets={-length*.50f,-length*.42f,length*.42f,length*.50f};
                for(int j=0;j<offsets.Length;j++)for(int i=0;i<sides;i++){
                    float a=i*Mathf.PI*2/sides;
                    float toothScale=i%4==1||i%4==2?1:0;
                    float radius=radial+(j==0||j==3?-tooth*.55f:tooth*toothScale);
                    vertices.Add(center+axis*offsets[j]+radius*(Mathf.Cos(a)*u+Mathf.Sin(a)*v));
                    uv.Add(new Vector2(i/(float)sides,j/(float)(offsets.Length-1)));
                }
                for(int j=0;j<offsets.Length-1;j++)for(int i=0;i<sides;i++){
                    int a=first+j*sides+i,b=first+j*sides+(i+1)%sides,c=b+sides,d=a+sides;
                    triangles[mat].AddRange(new[]{a,b,c,a,c,d});
                }
            }
            public void Disc(int mat,Vector3 center,Vector3 normal,float radius,int sides=24){
                normal.Normalize();var u=Mathf.Abs(normal.y)>.95f?Vector3.right:Vector3.Cross(Vector3.up,normal).normalized;
                var v=Vector3.Cross(normal,u);int first=vertices.Count;exactNormals[first]=normal;vertices.Add(center);uv.Add(Vector2.one*.5f);
                for(int i=0;i<sides;i++){
                    float a=i*Mathf.PI*2/sides;var p=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    exactNormals[vertices.Count]=normal;
                    vertices.Add(center+radius*(p.x*u+p.y*v));uv.Add(Vector2.one*.5f+p*.5f);
                }
                for(int i=0;i<sides;i++)triangles[mat].AddRange(new[]{first,first+1+i,first+1+(i+1)%sides});
            }
            // Discrete stamped text and monochrome screen glyphs. The font
            // is original 3x5 bit geometry; no imported brands or UI assets.
            public void Quad(int mat,Vector3 center,Vector3 right,Vector3 up,float width,float height){
                var n=Vector3.Cross(right,up).normalized;int first=vertices.Count;
                var a=right*width*.5f;var b=up*height*.5f;
                foreach(var q in new[]{center-a-b,center+a-b,center+a+b,center-a+b}){
                    exactNormals[vertices.Count]=n;vertices.Add(q);
                    uv.Add(new Vector2((vertices.Count-first==2||vertices.Count-first==3)?1:0,(vertices.Count-first>2)?1:0));
                }
                triangles[mat].AddRange(new[]{first,first+1,first+2,first,first+2,first+3});
            }
            static readonly Dictionary<char,string> Glyphs=new Dictionary<char,string>{
                {'A',"010101111101101"},{'C',"011100100100011"},{'D',"110101101101110"},
                {'E',"111100110100111"},{'F',"111100110100100"},{'G',"011100101101011"},
                {'I',"111010010010111"},{'L',"100100100100111"},{'M',"101111111101101"},
                {'N',"101111111111101"},{'O',"010101101101010"},{'P',"110101110100100"},
                {'R',"110101110101101"},{'S',"011100010001110"},{'T',"111010010010010"},
                {'U',"101101101101111"},{'V',"101101101101010"},{'W',"101101111111101"},
                {'X',"101101010101101"},{'Y',"101101010010010"},{'Z',"111001010100111"},
                {'0',"111101101101111"},{'1',"010110010010111"},{'2',"110001010100111"},
                {'3',"110001010001110"},{'4',"101101111001001"},{'5',"111100110001110"},
                {'6',"011100110101010"},{'7',"111001010010010"},{'8',"010101010101010"},{'9',"010101011001110"},
                {'-',"000000111000000"},{'?',"110001010000010"}
            };
            public void Type(int mat,string value,Vector3 center,Vector3 right,Vector3 up,float pixel){
                float x0=-(value.Length*4-1)*pixel*.5f;
                for(int i=0;i<value.Length;i++){
                    if(!Glyphs.TryGetValue(value[i],out var glyph))continue;
                    for(int row=0;row<5;row++)for(int col=0;col<3;col++)if(glyph[row*3+col]=='1')
                        Quad(mat,center+right*(x0+(i*4+col+.5f)*pixel)+up*((2-row)*pixel),right,up,pixel*.83f,pixel*.84f);
                }
            }
            // A flat facet with its own normal and UV projection. The
            // separated light shards below are volumetric, not sprite cards.
            void Facet(int mat,Vector3 a,Vector3 b,Vector3 c){
                int first=vertices.Count;var n=Vector3.Cross(b-a,c-a).normalized;
                foreach(var p in new[]{a,b,c}){
                    exactNormals[vertices.Count]=n;vertices.Add(p);
                    // Dominant-axis projection avoids zero-area UVs on
                    // perimeter/sidewall facets of the closed housing.
                    var an=new Vector3(Mathf.Abs(n.x),Mathf.Abs(n.y),Mathf.Abs(n.z));
                    uv.Add(an.z>=Mathf.Max(an.x,an.y)?new Vector2(p.x*2+.5f,p.y):
                        an.y>=an.x?new Vector2(p.x*2+.5f,p.z*2+.5f):new Vector2(p.z*2+.5f,p.y));
                }
                triangles[mat].AddRange(new[]{first,first+1,first+2});
            }
            // Closed chamfered optical housings built as tapering octagonal
            // cross sections. Separate planar face normals keep the broad
            // anodized surfaces flat and only the chamfers catch highlights.
            public void Chassis(int mat,float cy,params (float z,float rx,float ry,float bevel)[] layers){
                var rings=new Vector3[layers.Length][];
                for(int i=0;i<layers.Length;i++){
                    var (z,x,y,c)=layers[i];c=Mathf.Clamp(c,.0001f,Mathf.Min(x,y)*.7f);
                    rings[i]=new[]{
                        new Vector3(-x+c,cy-y,z),new Vector3(x-c,cy-y,z),
                        new Vector3(x,cy-y+c,z),new Vector3(x,cy+y-c,z),
                        new Vector3(x-c,cy+y,z),new Vector3(-x+c,cy+y,z),
                        new Vector3(-x,cy+y-c,z),new Vector3(-x,cy-y+c,z)
                    };
                }
                for(int k=0;k<rings.Length-1;k++)for(int i=0;i<8;i++){
                    int j=(i+1)%8;var a=rings[k][i];var b=rings[k][j];
                    var c=rings[k+1][j];var d=rings[k+1][i];
                    Facet(mat,a,b,c);Facet(mat,a,c,d);
                }
                var first=new Vector3(0,cy,layers[0].z);var last=new Vector3(0,cy,layers[layers.Length-1].z);
                for(int i=0;i<8;i++){
                    int j=(i+1)%8;
                    Facet(mat,first,rings[0][j],rings[0][i]);
                    Facet(mat,last,rings[rings.Length-1][i],rings[rings.Length-1][j]);
                }
            }
            public void LightShard(int face,int highlight,int rim,Vector2[] border,float z,float thickness,float ridge){
                // CCW convex contours; both faces have ridges and individually
                // faceted lighting. Thin metallic-looking rim is cosmetic.
                var centroid=Vector2.zero;foreach(var p in border)centroid+=p;centroid/=border.Length;
                var front=new Vector3(centroid.x,centroid.y,z+ridge);
                var back=new Vector3(centroid.x,centroid.y,z-ridge);
                float hz=thickness*.5f;
                for(int i=0;i<border.Length;i++){
                    var a=border[i];var b=border[(i+1)%border.Length];
                    var fa=new Vector3(a.x,a.y,z+hz);var fb=new Vector3(b.x,b.y,z+hz);
                    var ba=new Vector3(a.x,a.y,z-hz);var bb=new Vector3(b.x,b.y,z-hz);
                    int material=i%3==0?highlight:face;
                    Facet(material,front,fa,fb);Facet(material,back,bb,ba);
                    Facet(rim,fa,ba,bb);Facet(rim,fa,bb,fb);
                }
            }
            public void Loft(Vector3[] path,Vector2[] radii,int material,int sides=16,bool closed=false){
                var ids=triangles[material];int first=vertices.Count,n=path.Length;
                for(int i=0;i<n;i++){
                    var tangent=(path[closed?(i+1)%n:Mathf.Min(n-1,i+1)]-path[closed?(i+n-1)%n:Mathf.Max(0,i-1)]).normalized;
                    var reference=Mathf.Abs(Vector3.Dot(tangent,Vector3.right))>.94f?Vector3.up:Vector3.right;
                    var u=(reference-tangent*Vector3.Dot(reference,tangent)).normalized;var v=Vector3.Cross(tangent,u);
                    for(int j=0;j<sides;j++){
                        float a=j*2*Mathf.PI/sides;
                        vertices.Add(path[i]+u*(Mathf.Cos(a)*radii[i].x)+v*(Mathf.Sin(a)*radii[i].y));
                        uv.Add(new Vector2(j/(float)sides,i/(float)Mathf.Max(1,n-1)));
                    }
                }
                for(int i=0;i<(closed?n:n-1);i++)for(int j=0;j<sides;j++){
                    int a=first+i*sides+j,b=first+i*sides+(j+1)%sides,c=first+((i+1)%n)*sides+(j+1)%sides,d=first+((i+1)%n)*sides+j;
                    ids.AddRange(new[]{a,b,c,a,c,d});
                }
                if(!closed){
                    int a=vertices.Count;vertices.Add(path[0]);uv.Add(Vector2.zero);
                    int b=vertices.Count;vertices.Add(path[n-1]);uv.Add(Vector2.one);
                    int end=first+(n-1)*sides;
                    for(int j=0;j<sides;j++)ids.AddRange(new[]{a,first+(j+1)%sides,first+j,b,end+j,end+(j+1)%sides});
                }
            }
            public void Profile(int mat,params (float y,float r)[] entries){
                var path=new Vector3[entries.Length];var radii=new Vector2[entries.Length];
                for(int i=0;i<entries.Length;i++){path[i]=Vector3.up*entries[i].y;radii[i]=Vector2.one*entries[i].r;}
                Loft(path,radii,mat,28);
            }
            public void Pipe(int mat,float radius,params Vector3[] p){
                var r=new Vector2[p.Length];for(int i=0;i<r.Length;i++)r[i]=Vector2.one*radius;
                Loft(p,r,mat,10);
            }
            public void Loop(int mat,Vector3 center,Vector3 u,Vector3 v,float a,float b,float radius,int sides=36){
                var p=new Vector3[sides];var r=new Vector2[sides];
                for(int i=0;i<sides;i++){
                    float t=i*Mathf.PI*2/sides;p[i]=center+u*Mathf.Cos(t)*a+v*Mathf.Sin(t)*b;r[i]=Vector2.one*radius;
                }
                Loft(p,r,mat,8,true);
            }
            public void Band(float y,float r,float width,int mat=Gold)=>Loop(mat,Vector3.up*y,Vector3.right,Vector3.forward,r,r,width,48);
            public void Ornament(float y,float surface,float scale){
                foreach(int sign in new[]{-1,1}){
                    Vector3 p=new Vector3(0,y,surface*sign);
                    Loop(Gold,p,Vector3.right,Vector3.up,scale,scale,.0042f,24);
                    var path=new Vector3[8];var radii=new Vector2[8];
                    for(int k=0;k<8;k++){
                        float a=k*Mathf.PI/4;float rr=k%2==0?scale*.85f:scale*.31f;
                        path[k]=p+new Vector3(Mathf.Cos(a)*rr,Mathf.Sin(a)*rr,sign*.004f);radii[k]=Vector2.one*.0038f;
                    }
                    Loft(path,radii,Gold,6,true);
                }
            }
            public Mesh Finish(string name){
                var m=new Mesh{name=name};m.SetVertices(vertices);m.SetUVs(0,uv);m.subMeshCount=Slots.Length;
                for(int i=0;i<Slots.Length;i++)m.SetTriangles(triangles[i],i);
                m.RecalculateNormals();
                if(exactNormals.Count>0){var normals=m.normals;foreach(var entry in exactNormals)normals[entry.Key]=entry.Value;m.normals=normals;}
                m.RecalculateBounds();return m;
            }
        }
        static void Grip(Forge f){
            // Same axis/diameter and palm position as KeeperSceptre.
            f.Profile(Leather,(-.17f,.036f),(-.15f,.041f),(.14f,.041f),(.17f,.036f),(.235f,.032f));
            f.Profile(Bronze,(-.21f,.018f),(-.20f,.033f),(-.18f,.043f),(-.16f,.036f));
            f.Band(-.177f,.039f,.0042f);f.Band(.148f,.042f,.0042f);
            f.Profile(Bronze,(.14f,.04f),(.18f,.048f),(.22f,.067f),(.25f,.065f));
            f.Band(.211f,.062f,.005f);
            // Real spiral lacing: not a blank cylinder.
            var p=new Vector3[37];for(int i=0;i<p.Length;i++){float t=i/(float)(p.Length-1),a=t*5*Mathf.PI*2;p[i]=new Vector3(.042f*Mathf.Cos(a),-.14f+t*.27f,.042f*Mathf.Sin(a));}
            f.Pipe(Ink,.0028f,p);
        }
        public static Mesh Build(int variant){
            if(variant>=4)return Modern(variant);
            var f=new Forge();Grip(f);
            switch(variant){
                case 0:
                    // Bule: bulging glazed porcelain vessel with a soft
                    // belly, a real curved spout, an oval bronze handle.
                    f.Profile(Porcelain,(.23f,.065f),(.26f,.105f),(.30f,.161f),(.36f,.202f),(.43f,.216f),
                        (.49f,.202f),(.545f,.166f),(.579f,.114f),(.597f,.085f));
                    f.Profile(Enamel,(.265f,.100f),(.272f,.118f),(.284f,.137f),(.294f,.148f));f.Band(.282f,.136f,.0052f);
                    f.Band(.548f,.164f,.006f);f.Band(.586f,.098f,.006f);
                    f.Profile(Bronze,(.59f,.075f),(.607f,.109f),(.624f,.119f),(.64f,.110f),(.652f,.068f));
                    f.Band(.63f,.117f,.006f);
                    f.Loft(new[]{new Vector3(.155f,.365f,0),new Vector3(.229f,.37f,0),new Vector3(.29f,.41f,0),
                        new Vector3(.329f,.48f,0),new Vector3(.36f,.553f,0),new Vector3(.385f,.568f,0)},
                        new[]{Vector2.one*.060f,Vector2.one*.058f,Vector2.one*.052f,Vector2.one*.040f,Vector2.one*.031f,Vector2.one*.036f},Porcelain,18);
                    f.Loop(Gold,new Vector3(.385f,.568f,0),new Vector3(-.18f,.98f,0).normalized,Vector3.forward,.035f,.035f,.005f,20);
                    f.Pipe(Bronze,.029f,new Vector3(-.14f,.52f,0),new Vector3(-.213f,.555f,0),new Vector3(-.288f,.533f,0),
                        new Vector3(-.319f,.459f,0),new Vector3(-.304f,.377f,0),new Vector3(-.257f,.306f,0),new Vector3(-.168f,.302f,0));
                    f.Pipe(Gold,.0055f,new Vector3(-.161f,.54f,.025f),new Vector3(-.244f,.565f,.027f),new Vector3(-.316f,.511f,.026f),
                        new Vector3(-.333f,.439f,.024f),new Vector3(-.294f,.35f,.025f),new Vector3(-.196f,.298f,.024f));
                    f.Ornament(.435f,.217f,.061f);
                    break;
                case 1:
                    // Bell: wide rolled lip and dark interior medallion.
                    f.Profile(Bronze,(.23f,.084f),(.24f,.173f),(.255f,.223f),(.277f,.219f),(.294f,.188f),
                        (.34f,.165f),(.43f,.122f),(.52f,.105f),(.59f,.082f),(.64f,.065f));
                    f.Profile(Ink,(.231f,.112f),(.235f,.172f),(.242f,.17f));f.Band(.258f,.221f,.008f);f.Band(.293f,.19f,.005f);
                    f.Band(.43f,.124f,.0048f);f.Band(.59f,.085f,.0058f);
                    f.Profile(Enamel,(.405f,.126f),(.417f,.133f),(.432f,.126f));
                    f.Profile(Gold,(.626f,.068f),(.649f,.085f),(.672f,.061f),(.69f,.039f));
                    for(int i=0;i<8;i++){
                        float a=i*Mathf.PI*2/8;
                        Vector3 P(float y,float r)=>new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
                        f.Pipe(Gold,.004f,P(.297f,.186f),P(.35f,.16f),P(.425f,.126f),P(.49f,.113f),P(.56f,.097f));
                    }
                    f.Ornament(.36f,.16f,.047f);
                    break;
                case 2:
                    // Lantern: six bowed metal ribs and an enamel jewel
                    // plinth, the genuine elemental crystal remains above.
                    f.Profile(Bronze,(.235f,.07f),(.252f,.13f),(.275f,.151f),(.298f,.143f),(.32f,.108f));
                    f.Band(.276f,.151f,.006f);f.Band(.319f,.11f,.006f);
                    f.Profile(Enamel,(.322f,.083f),(.37f,.109f),(.44f,.118f),(.5f,.105f),(.56f,.064f));
                    f.Band(.372f,.108f,.0035f);f.Band(.505f,.104f,.0042f);
                    f.Profile(Bronze,(.565f,.065f),(.583f,.145f),(.604f,.168f),(.626f,.161f),(.649f,.111f),(.671f,.058f));
                    f.Band(.608f,.168f,.006f);
                    for(int i=0;i<6;i++){
                        float a=i*Mathf.PI*2/6;
                        Vector3 P(float y,float r)=>new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
                        f.Pipe(Gold,.011f,P(.303f,.117f),P(.365f,.16f),P(.457f,.174f),P(.548f,.159f),P(.607f,.147f));
                        f.Pipe(Bronze,.006f,P(.348f,.151f),P(.414f,.172f),P(.481f,.172f),P(.535f,.16f));
                        f.Pipe(Gold,.0065f,P(.644f,.10f),P(.692f,.175f),P(.765f,.196f),P(.835f,.154f),P(.898f,.059f));
                    }
                    f.Band(.899f,.061f,.006f);f.Ornament(.44f,.12f,.044f);
                    break;
                default:
                    // Hourglass: two contoured bowls and a central narrow
                    // waist, sculpted sand/enamel rather than an opaque box.
                    f.Profile(Bronze,(.24f,.07f),(.255f,.135f),(.278f,.16f),(.30f,.146f),(.317f,.112f));
                    f.Band(.277f,.161f,.006f);f.Profile(Enamel,(.31f,.111f),(.333f,.116f),(.372f,.088f),
                        (.418f,.039f),(.444f,.025f),(.471f,.047f),(.515f,.091f),(.552f,.115f),(.576f,.112f));
                    f.Profile(Porcelain,(.319f,.105f),(.354f,.092f),(.37f,.071f),(.38f,.038f));
                    f.Profile(Porcelain,(.512f,.061f),(.536f,.094f),(.565f,.108f),(.577f,.11f));
                    f.Profile(Bronze,(.578f,.112f),(.595f,.148f),(.615f,.16f),(.64f,.148f),(.661f,.068f));
                    f.Band(.616f,.16f,.007f);
                    for(int i=0;i<3;i++){
                        float a=i*Mathf.PI*2/3+.20f;
                        Vector3 P(float y,float r)=>new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
                        f.Pipe(Gold,.010f,P(.29f,.142f),P(.35f,.175f),P(.444f,.185f),P(.535f,.175f),P(.604f,.143f));
                    }
                    f.Band(.445f,.026f,.005f);
                    break;
            }
            return f.Finish(Names[variant]);
        }
        static void ModernGrip(Forge f){
            // All modern instruments mount on the same existing fist. The
            // four real digits and elemental crystal are not remeshed.
            f.Profile(Rubber,(-.17f,.036f),(-.15f,.041f),(.145f,.041f),(.174f,.036f),(.209f,.034f));
            f.Knurl(Rubber,new Vector3(0,-.004f,0),Vector3.up,.041f,.27f,16,.0024f);
            f.Profile(Machined,(-.21f,.021f),(-.205f,.033f),(-.188f,.041f),(-.172f,.036f));
            f.Profile(Machined,(.15f,.041f),(.17f,.048f),(.204f,.052f),(.235f,.051f),(.25f,.055f));
            f.Band(-.173f,.039f,.0028f,Chrome);
            f.Band(.221f,.052f,.0032f,Chrome);
        }
        static void Fastener(Forge f,Vector3 p,float rad=.010f){
            // The fastener is an exterior stamped detail only.
            f.AxisProfile(Machined,p,Vector3.back,16,(-.002f,rad*.9f),(0,rad),(.003f,rad*.78f));
            f.Quad(Rubber,p+Vector3.back*.0032f,Vector3.left,Vector3.up,rad*1.10f,rad*.22f);
        }
        static void Screen(Forge f,Vector3 p,Vector2 size,string main,string secondary){
            f.Box(Rubber,p+Vector3.forward*.003f,new Vector3(size.x+.023f,size.y+.022f,.026f),.008f,2);
            f.Box(Display,p,new Vector3(size.x,size.y,.018f),.004f,2);
            float z=p.z-.0092f;var right=Vector3.left;var up=Vector3.up;
            // Border/tiny grid lines are embossed monochrome UI marks.
            var mid=new Vector3(p.x,p.y,z);
            foreach(float sign in new[]{-1f,1f}){
                f.Quad(Label,mid+right*size.x*.425f*sign+up*size.y*.31f,right,up,.006f,.024f);
                f.Quad(Label,mid+right*size.x*.425f*sign-up*size.y*.33f,right,up,.006f,.024f);
            }
            f.Type(Label,main,mid+up*size.y*.11f,right,up,Mathf.Min(.008f,size.x/(main.Length*4+2)));
            f.Type(Label,secondary,mid-up*size.y*.24f,right,up,Mathf.Min(.0053f,size.x/(secondary.Length*4+2)));
            f.Quad(Label,mid+up*size.y*.40f,right,up,size.x*.56f,.0025f);
        }
        static Mesh Modern(int variant){
            var f=new Forge();ModernGrip(f);
            switch(variant){
                case 4:{
                    // High-visibility fictional geophysical survey instrument.
                    // No depiction of a weapon, mechanical operation or actual
                    // electronics; the screen stubbornly reads magic nonsense.
                    f.Box(Rubber,new Vector3(0,.45f,0),new Vector3(.310f,.401f,.173f),.027f,3);
                    f.Box(Orange,new Vector3(0,.459f,.014f),new Vector3(.289f,.371f,.158f),.023f,3);
                    f.Box(Machined,new Vector3(0,.638f,0),new Vector3(.251f,.046f,.139f),.009f,2);
                    f.Box(Polymer,new Vector3(0,.266f,0),new Vector3(.255f,.041f,.132f),.012f,2);
                    f.Box(Rubber,new Vector3(0,.455f,-.079f),new Vector3(.249f,.306f,.029f),.012f,2);
                    Screen(f,new Vector3(0,.491f,-.09f),new Vector2(.205f,.144f),"ERR 404","RUNE?");
                    foreach(float x in new[]{-.061f,0,.061f}){
                        f.Box(Polymer,new Vector3(x,.366f,-.093f),new Vector3(.046f,.036f,.031f),.005f,1);
                        f.Quad(Label,new Vector3(x,.366f,-.109f),Vector3.left,Vector3.up,.017f,.004f);
                    }
                    f.Box(Machined,new Vector3(0,.608f,-.078f),new Vector3(.184f,.023f,.018f),.0035f,1);
                    f.Type(Polymer,"ARC 04",new Vector3(0,.608f,-.0875f),Vector3.left,Vector3.up,.004f);
                    foreach(float sign in new[]{-1f,1f}){
                        for(int i=0;i<6;i++)f.Box(Rubber,new Vector3(sign*.151f,.339f+i*.038f,.009f),new Vector3(.017f,.018f,.090f),.005f,1);
                        Fastener(f,new Vector3(sign*.103f,.59f,-.085f),.008f);Fastener(f,new Vector3(sign*.103f,.316f,-.085f),.008f);
                    }
                    // A purely decorative sensor window on the opposite face.
                    f.AxisProfile(Chrome,new Vector3(0,.493f,.075f),Vector3.forward,28,(0,.108f),(.009f,.108f),(.02f,.097f));
                    f.AxisProfile(Optic,new Vector3(0,.493f,.075f),Vector3.forward,28,(.017f,.088f),(.025f,.086f),(.031f,.056f),(.033f,.001f));
                    f.Box(Polymer,new Vector3(0,.60f,.086f),new Vector3(.17f,.027f,.014f),.004f,1);
                    f.Type(Label,"SCAN",new Vector3(0,.60f,.0936f),Vector3.right,Vector3.up,.005f);
                    break;
                }
                case 5:{
                    // Professional-film-inspired camera from a fictional
                    // alternate reality. Geometric lens rings are purely art.
                    // Rear display and markings are visible at the actual
                    // first-person rest pose; inspection shows side highlights.
                    f.Box(Polymer,new Vector3(0,.451f,-.002f),new Vector3(.436f,.317f,.226f),.025f,3);
                    f.Box(Machined,new Vector3(-.005f,.618f,.003f),new Vector3(.424f,.044f,.215f),.010f,2);
                    f.Box(Machined,new Vector3(-.005f,.289f,.003f),new Vector3(.408f,.038f,.214f),.009f,2);
                    f.Box(Rubber,new Vector3(.182f,.455f,-.01f),new Vector3(.094f,.278f,.235f),.027f,3);
                    f.Box(Polymer,new Vector3(.17f,.645f,-.015f),new Vector3(.093f,.028f,.096f),.009f,2);
                    f.AxisProfile(Orange,new Vector3(.17f,.659f,-.016f),Vector3.up,20,(0,.025f),(.008f,.020f));
                    f.Box(Machined,new Vector3(-.105f,.644f,.016f),new Vector3(.119f,.026f,.073f),.0045f,1);
                    f.Box(Polymer,new Vector3(-.105f,.659f,.016f),new Vector3(.091f,.015f,.064f),.003f,1);
                    var lens=new Vector3(-.053f,.460f,0);
                    f.AxisProfile(Machined,lens,Vector3.forward,40,(.099f,.135f),(.116f,.147f),(.15f,.147f),(.160f,.137f));
                    f.AxisProfile(Polymer,lens,Vector3.forward,40,(.145f,.138f),(.188f,.138f),(.19f,.126f),(.236f,.126f));
                    f.Knurl(Rubber,lens+Vector3.forward*.186f,Vector3.forward,.138f,.056f,36,.0043f);
                    f.Knurl(Rubber,lens+Vector3.forward*.237f,Vector3.forward,.128f,.041f,30,.0032f);
                    f.AxisProfile(Machined,lens,Vector3.forward,40,(.244f,.129f),(.257f,.139f),(.273f,.139f),(.278f,.127f));
                    f.AxisProfile(Chrome,lens,Vector3.forward,40,(.272f,.128f),(.279f,.132f),(.284f,.129f));
                    f.AxisProfile(Polymer,lens,Vector3.forward,40,(.276f,.121f),(.284f,.121f),(.287f,.111f));
                    // Convex optical face, not a projected circle; bright
                    // sky glints move on the surfaces in real camera motion.
                    f.AxisProfile(Optic,lens,Vector3.forward,40,(.282f,.110f),(.289f,.103f),(.295f,.089f),
                        (.300f,.068f),(.303f,.037f),(.3045f,.001f));
                    Screen(f,new Vector3(-.042f,.475f,-.123f),new Vector2(.235f,.151f),"NO FILM","ARC24");
                    f.AxisProfile(Machined,new Vector3(.145f,.524f,-.123f),Vector3.back,22,(-.003f,.026f),(.007f,.026f),(.011f,.019f));
                    f.Disc(Orange,new Vector3(.145f,.524f,-.1342f),Vector3.back,.011f,16);
                    f.AxisProfile(Polymer,new Vector3(.145f,.432f,-.119f),Vector3.back,24,(0,.029f),(.008f,.029f),(.013f,.025f));
                    f.Knurl(Machined,new Vector3(.145f,.432f,-.131f),Vector3.back,.026f,.015f,12,.0018f);
                    f.Disc(Polymer,new Vector3(.145f,.432f,-.140f),Vector3.back,.017f,18);
                    f.Type(Label,"CAM",new Vector3(.145f,.395f,-.124f),Vector3.left,Vector3.up,.004f);
                    f.Type(Label,"MANA 24",new Vector3(-.032f,.598f,-.111f),Vector3.left,Vector3.up,.0045f);
                    for(int i=0;i<5;i++)f.Quad(Rubber,new Vector3(-.224f,.368f+i*.019f,.006f),new Vector3(0,0,1),Vector3.up,.115f,.006f);
                    Fastener(f,new Vector3(-.185f,.571f,-.114f),.008f);Fastener(f,new Vector3(-.185f,.355f,-.114f),.008f);
                    break;
                }
                case 6:{
                    // Retro chrome studio spotlight, strapped onto a staff
                    // handle by physics-defying comedy rather than machinery.
                    // A wide dome catches the actual panorama's reflection.
                    var axis=new Vector3(0,.474f,0);
                    f.Box(Polymer,new Vector3(0,.269f,0),new Vector3(.165f,.062f,.167f),.016f,2);
                    f.AxisProfile(Chrome,axis,Vector3.forward,48,(-.184f,.051f),(-.176f,.083f),(-.15f,.115f),
                        (-.107f,.154f),(-.045f,.181f),(.043f,.188f),(.138f,.185f),(.155f,.177f));
                    f.AxisProfile(Machined,axis,Vector3.forward,40,(-.18f,.059f),(-.191f,.059f),(-.205f,.044f),(-.207f,.032f));
                    f.AxisProfile(Polymer,axis,Vector3.forward,40,(.132f,.182f),(.146f,.195f),(.173f,.195f),(.180f,.187f));
                    f.AxisProfile(Chrome,axis,Vector3.forward,48,(.174f,.188f),(.183f,.190f),(.196f,.175f),(.201f,.163f));
                    f.AxisProfile(Machined,axis,Vector3.forward,40,(.193f,.161f),(.202f,.155f),(.206f,.148f));
                    f.AxisProfile(Optic,axis,Vector3.forward,48,(.203f,.144f),(.213f,.142f),(.221f,.119f),
                        (.227f,.091f),(.231f,.046f),(.232f,.001f));
                    f.Knurl(Machined,axis+Vector3.forward*.071f,Vector3.forward,.189f,.042f,30,.003f);
                    foreach(int side in new[]{-1,1}){
                        f.Box(Polymer,new Vector3(side*.188f,.47f,.05f),new Vector3(.037f,.133f,.09f),.013f,2);
                        f.AxisProfile(Machined,new Vector3(side*.208f,.47f,.05f),Vector3.right*side,24,(0,.031f),(.01f,.034f),(.017f,.027f));
                    }
                    f.Disc(Rubber,axis+Vector3.back*.208f,Vector3.back,.031f,24);
                    f.Type(Label,"LIGHT",axis+Vector3.back*.210f,Vector3.left,Vector3.up,.0037f);
                    f.Box(Orange,new Vector3(0,.316f,-.102f),new Vector3(.055f,.025f,.026f),.006f,2);
                    f.Quad(Label,new Vector3(0,.316f,-.1154f),Vector3.left,Vector3.up,.018f,.004f);
                    break;
                }
                default:{
                    // Retro pocket console with actual beveled shell, glass
                    // surface, molded dummy buttons and static nonsense label.
                    f.Box(Machined,new Vector3(0,.451f,0),new Vector3(.431f,.332f,.139f),.028f,3);
                    f.Box(Polymer,new Vector3(0,.454f,-.055f),new Vector3(.417f,.319f,.071f),.024f,3);
                    f.Box(Rubber,new Vector3(0,.471f,-.086f),new Vector3(.261f,.209f,.028f),.015f,2);
                    Screen(f,new Vector3(0,.479f,-.105f),new Vector2(.223f,.159f),"NO SAVE","MANA 0");
                    foreach(float side in new[]{-1f,1f}){
                        f.AxisProfile(Machined,new Vector3(side*.172f,.499f,-.087f),Vector3.back,24,(0,.037f),(.008f,.036f));
                        f.AxisProfile(Rubber,new Vector3(side*.172f,.499f,-.097f),Vector3.back,24,(0,.023f),(.012f,.026f),(.017f,.023f));
                        f.Disc(Polymer,new Vector3(side*.172f,.499f,-.115f),Vector3.back,.014f,20);
                    }
                    f.Box(Rubber,new Vector3(-.168f,.394f,-.091f),new Vector3(.058f,.024f,.024f),.005f,1);
                    f.Box(Rubber,new Vector3(-.168f,.394f,-.092f),new Vector3(.024f,.058f,.026f),.005f,1);
                    foreach(int j in new[]{0,1,2,3}){
                        float angle=j*Mathf.PI*.5f;
                        var p=new Vector3(.170f+Mathf.Cos(angle)*.026f,.395f+Mathf.Sin(angle)*.026f,-.091f);
                        f.AxisProfile(j==0?Orange:j==1?Chrome:Polymer,p,Vector3.back,16,(0,.0125f),(.009f,.0125f),(.012f,.0095f));
                    }
                    f.Box(Polymer,new Vector3(0,.602f,.015f),new Vector3(.303f,.038f,.084f),.009f,2);
                    f.Type(Label,"OTHER WORLD",new Vector3(0,.345f,-.091f),Vector3.left,Vector3.up,.005f);
                    for(int j=0;j<6;j++){
                        f.Box(Rubber,new Vector3(-.157f+j*.027f,.453f,.071f),new Vector3(.011f,.103f,.006f),.0019f,1);
                    }
                    f.Box(Orange,new Vector3(0,.456f,.075f),new Vector3(.130f,.058f,.011f),.006f,2);
                    f.Type(Polymer,"ARC OS",new Vector3(0,.456f,.081f),Vector3.right,Vector3.up,.0048f);
                    Fastener(f,new Vector3(-.18f,.573f,-.09f),.007f);Fastener(f,new Vector3(.18f,.573f,-.09f),.007f);
                    break;
                }
            }
            // A small factory socket reaches the untouched magical crystal.
            // The deliberate crystal/factory-object contradiction is the joke.
            f.Profile(Machined,(.625f,.042f),(.647f,.052f),(.681f,.046f),(.699f,.039f));
            f.AxisProfile(Chrome,new Vector3(0,.690f,0),Vector3.up,28,(-.006f,.046f),(0,.051f),(.008f,.046f));
            return f.Finish(Names[variant]);
        }
        // Original Chaos-only cosmetic instruments. They intentionally
        // have neither colliders nor a parallel gameplay system. The
        // caller retains StaffCore, fingers, StaffFocusFx and spell authority.
        public static Mesh BuildChaos(int id){
            var f=new Forge();ModernGrip(f);
            switch(id){
                case ChaosProjectorId:MakeChaosProjector(f);break;
                case ChaosLightBladeId:MakeChaosLightBlade(f);break;
                default:throw new System.ArgumentOutOfRangeException(nameof(id));
            }
            // Crystal is still the actual character-owned elemental jewel at
            // local Y=.747 and stays visible in the existing inspection pose.
            f.Profile(Machined,(.625f,.042f),(.647f,.052f),(.681f,.046f),(.699f,.039f));
            f.AxisProfile(Chrome,new Vector3(0,.690f,0),Vector3.up,28,(-.006f,.046f),(0,.051f),(.008f,.046f));
            return f.Finish(ChaosName(id));
        }
        // Model-local visual marker. Keep the decorative prism face and
        // pulse origin together; never use this to change collision authority.
        const float ChaosOpticalHeight=.433f,ChaosLensFace=.357f;
        public static readonly Vector3 ChaosOpticalOutlet=new Vector3(0,ChaosOpticalHeight,ChaosLensFace+.008f);
        static void MakeChaosProjector(Forge f){
            // Contemporary industrial optics rather than a colorful toy
            // or alien tentacle. All surfaces are original, closed visual
            // shells: no barrel, actual firing mechanism or copied design.
            // The broad graphite housing reads matte; thin steel chamfers
            // and the optical window supply controlled specular contrast.
            f.Chassis(Polymer,.433f,(-.162f,.091f,.090f,.018f),(-.135f,.121f,.116f,.022f),
                (.045f,.126f,.110f,.021f),(.214f,.116f,.101f,.019f),(.260f,.093f,.085f,.014f));
            // Narrow protective rear plate and a small status display,
            // readable from first person without turning it into a camera.
            f.Chassis(Rubber,.433f,(-.182f,.084f,.083f,.015f),(-.160f,.105f,.098f,.018f),(-.145f,.112f,.103f,.020f));
            f.Box(Machined,new Vector3(0,.495f,-.181f),new Vector3(.128f,.025f,.009f),.003f,1);
            f.Box(Display,new Vector3(0,.435f,-.184f),new Vector3(.121f,.073f,.013f),.005f,2);
            f.Type(Label,"ARC 07",new Vector3(0,.447f,-.191f),Vector3.left,Vector3.up,.0036f);
            f.Quad(Label,new Vector3(0,.416f,-.191f),Vector3.left,Vector3.up,.064f,.003f);
            f.Type(Polymer,"VOID",new Vector3(0,.495f,-.186f),Vector3.left,Vector3.up,.0036f);
            // Silent industrial details: distinct inset side panels, fine
            // edge trim, stamped numbers and restrained dull-gray ribbing.
            foreach(float side in new[]{-1f,1f}){
                f.Box(Rubber,new Vector3(side*.125f,.426f,.025f),new Vector3(.014f,.131f,.270f),.004f,2);
                f.Box(Machined,new Vector3(side*.135f,.491f,.040f),new Vector3(.012f,.022f,.229f),.0035f,1);
                f.Box(Machined,new Vector3(side*.134f,.359f,.046f),new Vector3(.012f,.015f,.208f),.003f,1);
                f.Box(Polymer,new Vector3(side*.134f,.428f,.025f),new Vector3(.013f,.077f,.158f),.004f,2);
                var right=side>0?Vector3.back:Vector3.forward;
                f.Type(Label,"ARC 07",new Vector3(side*.141f,.447f,.018f),right,Vector3.up,.0046f);
                f.Quad(Label,new Vector3(side*.141f,.408f,.018f),right,Vector3.up,.110f,.003f);
                for(int i=0;i<3;i++)f.Box(Rubber,new Vector3(side*.133f,.429f,.121f+i*.028f),
                    new Vector3(.013f,.057f,.013f),.003f,1);
            }
            // A completely fictional optical prism at the nose: chamfered
            // shoulder and an opaque glass face with a subtle light sigil.
            // Its visual shape is independent from magic's collision/range.
            f.Chassis(Polymer,.433f,(.200f,.124f,.107f,.018f),(.232f,.142f,.121f,.025f),
                (.304f,.137f,.113f,.021f),(.326f,.119f,.096f,.019f));
            f.Chassis(Machined,.433f,(.307f,.137f,.113f,.021f),(.316f,.138f,.114f,.022f),
                (.328f,.122f,.099f,.018f),(.334f,.107f,.084f,.016f));
            f.Chassis(Rubber,.433f,(.332f,.108f,.085f,.014f),(.340f,.104f,.081f,.013f));
            f.Chassis(Optic,.433f,(.339f,.095f,.071f,.018f),(.347f,.091f,.067f,.018f),(.354f,.084f,.060f,.015f));
            // Tiny abstract aether glyph, not sights or an imported logo.
            f.Pipe(Label,.003f,new Vector3(-.048f,.433f,.356f),new Vector3(0,.468f,.356f),new Vector3(.048f,.433f,.356f));
            f.Pipe(Label,.003f,new Vector3(.048f,.433f,.356f),new Vector3(0,.398f,.356f),new Vector3(-.048f,.433f,.356f));
            f.Disc(Optic,new Vector3(0,ChaosOpticalHeight,ChaosLensFace),Vector3.forward,.018f,20);
            // Continuous decorative mount reaches from the untouched fist
            // to the actual character-owned crystal's existing axis.
            f.Profile(Machined,(.238f,.046f),(.260f,.052f),(.296f,.048f),(.327f,.050f),(.348f,.043f));
            f.Profile(Polymer,(.535f,.041f),(.564f,.054f),(.610f,.046f),(.640f,.043f));
            f.AxisProfile(Machined,new Vector3(0,.579f,0),Vector3.up,24,(-.008f,.051f),(.004f,.054f),(.011f,.047f));
            // Slender muted steel collars rather than reflective sheets;
            // keep the original industrial material palette reusable.
        }
        static void MakeChaosLightBlade(Forge f){
            // A single short, broad, materialized-light prism. This is an
            // optical fantasy shard with an asymmetric faceted silhouette,
            // not a physical/reproduced knife; animation/gameplay stays
            // entirely with the existing arcane system.
            f.Box(Polymer,new Vector3(0,.274f,0),new Vector3(.142f,.075f,.111f),.013f,2);
            f.Box(Machined,new Vector3(.058f,.309f,0),new Vector3(.153f,.055f,.089f),.008f,Quaternion.Euler(0,0,25f),2);
            f.Box(Polymer,new Vector3(.114f,.347f,0),new Vector3(.118f,.076f,.087f),.014f,Quaternion.Euler(0,0,19f),2);
            f.Box(Polymer,new Vector3(0,.418f,.009f),new Vector3(.101f,.222f,.104f),.014f,2);
            f.Box(Machined,new Vector3(0,.529f,.011f),new Vector3(.116f,.023f,.109f),.0045f,1);
            f.Profile(Polymer,(.523f,.039f),(.553f,.043f),(.604f,.040f),(.633f,.041f));
            f.Box(Display,new Vector3(0,.414f,-.047f),new Vector3(.075f,.063f,.014f),.005f,2);
            f.Type(Label,"LUX",new Vector3(0,.424f,-.0544f),Vector3.left,Vector3.up,.0051f);
            f.Quad(Label,new Vector3(0,.395f,-.0544f),Vector3.left,Vector3.up,.039f,.003f);
            // One convex solid light volume (both faces faceted); narrower
            // top and a distinct pale outline keep the silhouette legible
            // in the first-person inspection. Its outer edge is light, not
            // a sharpened metal object. The real crystal stays at x=0,.747.
            f.LightShard(Optic,Label,Machined,new[]{
                new Vector2(.092f,.365f),new Vector2(.235f,.393f),
                new Vector2(.292f,.560f),new Vector2(.224f,.815f),
                new Vector2(.165f,.756f)
            },.006f,.020f,.038f);
            // Continuous outline on both faces, contrasting dark glass
            // with a narrow pale emissive rim already in the shared shader.
            foreach(float z in new[]{-.006f,.018f}){
                f.Pipe(Label,.0048f,new Vector3(.235f,.393f,z),new Vector3(.292f,.560f,z),
                    new Vector3(.224f,.815f,z),new Vector3(.165f,.756f,z),new Vector3(.092f,.365f,z));
            }
            // Small internal diagonal light highlight, separated from the
            // rim to emphasize the optical facets rather than mirror glare.
            f.Pipe(Label,.0035f,new Vector3(.172f,.432f,.026f),new Vector3(.214f,.566f,.047f),
                new Vector3(.219f,.746f,.028f));
            f.Pipe(Label,.0035f,new Vector3(.172f,.432f,-.014f),new Vector3(.214f,.566f,-.035f),
                new Vector3(.219f,.746f,-.016f));
        }
        public static int Triangles(Mesh m){int count=0;for(int i=0;i<m.subMeshCount;i++)count+=(int)m.GetIndexCount(i)/3;return count;}
    }
}
