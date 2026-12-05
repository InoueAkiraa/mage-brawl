using System.Collections.Generic;
using BrawlArcano.Art;
using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Four deliberately absurd ORIGINAL arcane utensils. All
    /// have the same 0.08m grip and same crystal location as the sceptre.</summary>
    public static class FestivalRelicMesh {
        public static readonly string[] Names={"Bule do Oráculo","Sino do Riso","Lamparina do Caos","Ampulheta Desastrada"};
        static readonly string[] Slots={"StaffLeather","StaffBronze","StaffGoldEdge","FestivalPorcelain","FestivalEnamel","FestivalInk"};
        const int Leather=0,Bronze=1,Gold=2,Porcelain=3,Enamel=4,Ink=5;
        public static Material[] Materials(ArtCatalog art){
            var result=new Material[Slots.Length];for(int i=0;i<Slots.Length;i++)result[i]=art.Material(Slots[i]);return result;
        }
        sealed class Forge {
            readonly List<Vector3> vertices=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int>[] triangles={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};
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
                m.RecalculateNormals();m.RecalculateBounds();return m;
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
        public static int Triangles(Mesh m){int count=0;for(int i=0;i<m.subMeshCount;i++)count+=(int)m.GetIndexCount(i)/3;return count;}
    }
}
