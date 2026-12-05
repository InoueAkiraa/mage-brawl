using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.VFX {
    /// <summary>Original vertex-painted botanic geometry. Petal veins are
    /// physical relief; growth and locomotion are presentation, never cover.</summary>
    public static class ForestLiveEventMesh {
        const float Tau=Mathf.PI*2;
        static Color Pig(float r,float g,float b,float vitality=0){var c=new Color(r,g,b).linear;c.a=vitality;return c;}
        static readonly Color Moss=Pig(.32f,.48f,.16f),Bark=Pig(.39f,.25f,.16f),Root=Pig(.27f,.19f,.12f),
            Leaf=Pig(.40f,.69f,.20f),Sap=Pig(.84f,.67f,.19f,.42f),Seed=Pig(.98f,.76f,.20f,.65f),
            Cream=Pig(1,.92f,.67f),Gold=Pig(1,.65f,.13f,.18f);
        public static readonly string[] CarnivalNames={"Chapéu Amanita Gigante","Coroa do Girassol","Duque da Couve","Caracol Mensageiro"};
        static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        static Vector3 Up(Vector3 d)=>Mathf.Abs(Vector3.Dot(d,Vector3.up))>.92f?Vector3.forward:Vector3.up;
        static bool Finite(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
        static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        // Reject invalid procedural inputs before uploading to Unity. This
        // turns an engine AABB assertion into an actionable asset error.
        static Mesh FinishMesh(string name,List<Vector3> vertices,List<int> triangles,List<Color> colors,List<Vector2> uvs){
            for(int i=0;i<vertices.Count;i++){
                var v=vertices[i];var c=colors[i];var uv=uvs[i];
                if(!Finite(v)||!Finite(c.r)||!Finite(c.g)||!Finite(c.b)||!Finite(c.a)||!Finite(uv.x)||!Finite(uv.y))
                    throw new System.InvalidOperationException(name+" invalid procedural vertex "+i+": "+v);
            }
            for(int i=0;i<triangles.Count;i++)if(triangles[i]<0||triangles[i]>=vertices.Count)
                throw new System.InvalidOperationException(name+" invalid procedural index "+i+": "+triangles[i]);
            var m=new Mesh{name=name};m.SetVertices(vertices);m.SetTriangles(triangles,0);m.SetColors(colors);m.SetUVs(0,uvs);m.RecalculateNormals();m.RecalculateBounds();
            var n=m.normals;
            if(!Finite(m.bounds.center)||!Finite(m.bounds.extents)){Object.Destroy(m);throw new System.InvalidOperationException(name+" nonfinite bounds");}
            for(int i=0;i<n.Length;i++)if(!Finite(n[i])){Object.Destroy(m);throw new System.InvalidOperationException(name+" nonfinite normal "+i);}
            return m;
        }

        sealed class Brush {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Color> c=new List<Color>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> t=new List<int>();
            public int Vertex(Vector3 p,Color color,float u,float w){int k=v.Count;v.Add(p);c.Add(color);uv.Add(new Vector2(u,w));return k;}
            public void Tri(int a,int b,int q){t.Add(a);t.Add(b);t.Add(q);}
            public void Quad(int a,int b,int q,int d){Tri(a,b,q);Tri(a,q,d);}
            public void Tube(Vector3[] path,float[] radii,Color start,Color end,int sides=10,float twist=.12f){
                int first=v.Count;
                for(int j=0;j<path.Length;j++){
                    Vector3 dir=(path[Mathf.Min(path.Length-1,j+1)]-path[Mathf.Max(0,j-1)]).normalized;
                    Vector3 r=Vector3.Cross(dir,Up(dir)).normalized,other=Vector3.Cross(dir,r).normalized;
                    for(int i=0;i<sides;i++){
                        float a=Tau*i/sides,mod=1+twist*Mathf.Sin(a*3+j*.78f)+twist*.5f*Mathf.Cos(a*5-j*.85f);
                        float shade=.80f+.20f*(.5f+.5f*Mathf.Sin(a*3.1f+j*1.9f));
                        var color=Color.Lerp(start,end,j/(float)(path.Length-1));float energy=color.a;color*=shade;color.a=energy;
                        Vertex(path[j]+(r*Mathf.Cos(a)+other*Mathf.Sin(a))*radii[j]*mod,color,i/(float)sides,j/(float)(path.Length-1));
                        if(j>0){int a0=first+(j-1)*sides+i,b0=first+(j-1)*sides+(i+1)%sides;Quad(a0,b0,b0+sides,a0+sides);}
                    }
                }
                for(int j=0;j<2;j++){
                    int k=j==0?0:path.Length-1;int center=Vertex(path[k],j==0?start:end,.5f,.5f);
                    for(int i=0;i<sides;i++){
                        int a=first+k*sides+i,b=first+k*sides+(i+1)%sides;
                        if(j==0)Tri(center,b,a);else Tri(center,a,b);
                    }
                }
            }
            public void Ellipsoid(Vector3 p,Vector3 size,Color low,Color high,int sides=12,int rows=7,float lobe=.065f){
                int bottom=Vertex(p-Vector3.up*size.y,low,.5f,0),first=v.Count;
                for(int j=1;j<rows;j++){
                    float lat=-Mathf.PI*.5f+Mathf.PI*j/rows,co=Mathf.Cos(lat),si=Mathf.Sin(lat);
                    for(int i=0;i<sides;i++){
                        float a=Tau*i/sides,k=1+lobe*Mathf.Sin(3*a+j*.6f)+lobe*.48f*Mathf.Cos(5*a-j*.6f);
                        var color=Color.Lerp(low,high,(si+1)*.5f);
                        float alpha=color.a;color*=.87f+.13f*Mathf.Sin(a*4+j)*Mathf.Sin(a*4+j);color.a=alpha;
                        Vertex(p+Vector3.Scale(size,P(Mathf.Cos(a)*co*k,si,Mathf.Sin(a)*co*k)),color,i/(float)sides,j/(float)rows);
                    }
                }
                int top=Vertex(p+Vector3.up*size.y,high,.5f,1);
                for(int i=0;i<sides;i++){
                    int next=(i+1)%sides;Tri(bottom,first+i,first+next);
                    for(int j=0;j<rows-2;j++){int a=first+j*sides;Quad(a+i,a+i+sides,a+next+sides,a+next);}
                    int last=first+(rows-2)*sides;Tri(top,last+next,last+i);
                }
            }
            // Wide cupped petals with a center rib and curled lip. The
            // parametric surface is 4 x 6 quads, not a camera-facing decal.
            public void Petal(Vector3 center,Vector3 outward,Vector3 plane,float length,float width,float curl,Color stem,Color tip){
                outward=outward.normalized;plane=plane.normalized;Vector3 side=Vector3.Cross(plane,outward).normalized;
                const int nu=4,nv=6;int k=v.Count;
                for(int j=0;j<=nv;j++){
                    // sin(float.PI) is a tiny NEGATIVE value at u=1.
                    // A fractional exponent of that endpoint is NaN.
                    float u=j/(float)nv;float petalEnvelope=Mathf.Clamp01(Mathf.Sin(Mathf.PI*u));
                    float w=width*(.06f+.94f*Mathf.Pow(petalEnvelope,.78f));
                    for(int i=0;i<=nu;i++){
                        float x=i*2f/nu-1;float fold=(1-x*x)*width*.3f*petalEnvelope+curl*u*u;
                        Color pigment=Color.Lerp(stem,tip,u);
                        float alpha=pigment.a; pigment*=.78f+.22f*(1-Mathf.Abs(x));pigment.a=alpha;
                        Vertex(center+outward*(u*length)+side*x*w+plane*fold,pigment,x*.5f+.5f,u);
                        if(i>0&&j>0){int at=k+j*(nu+1)+i;Quad(at-nu-2,at-1,at,at-nu-1);}
                    }
                }
            }
            public void Flower(Vector3 center,Vector3 plane,float radius,int petals,Color inner,Color outer,float twist){
                plane=plane.normalized;Vector3 r=Vector3.Cross(plane,Up(plane)).normalized,h=Vector3.Cross(plane,r).normalized;
                for(int i=0;i<petals;i++){
                    float a=i*Tau/petals+twist;var dir=r*Mathf.Cos(a)+h*Mathf.Sin(a);
                    Petal(center+dir*radius*.08f,dir,plane,radius,radius*.35f,radius*.25f,inner,outer);
                    // Tapered, raised pollen ridge on each large petal.
                    Tube(new[]{center+dir*radius*.12f+plane*radius*.05f,center+dir*radius*.52f+plane*radius*.16f,center+dir*radius*.84f+plane*radius*.22f},
                        new[]{radius*.016f,radius*.022f,radius*.007f},Sap,outer,5,0);
                }
                Ellipsoid(center+plane*radius*.115f,Vector3.one*radius*.23f,inner,Seed,12,5,.02f);
                for(int i=0;i<8;i++){
                    float a=i*Tau/8+twist;var dir=r*Mathf.Cos(a)+h*Mathf.Sin(a);
                    Vector3 seed=center+dir*radius*.17f+plane*radius*.28f;
                    Ellipsoid(seed,Vector3.one*radius*.038f,Seed,Cream,6,3,0);
                }
            }
            public void Profile(float[] h,float[] rad,Color[] color,int sides=44){
                int k=v.Count;
                for(int j=0;j<h.Length;j++)for(int i=0;i<sides;i++){
                    float a=i*Tau/sides;float m=1+.015f*Mathf.Sin(a*7+j*.7f);
                    Vertex(P(Mathf.Cos(a)*rad[j]*m,h[j]+.009f*Mathf.Sin(a*9),Mathf.Sin(a)*rad[j]*m),color[j],i/(float)sides,j/(float)(h.Length-1));
                }
                for(int j=0;j<h.Length-1;j++)for(int i=0;i<sides;i++){int a=k+j*sides+i,b=k+j*sides+(i+1)%sides;Quad(a,a+sides,b+sides,b);}
                int lo=Vertex(P(0,h[0],0),color[0],.5f,0),hi=Vertex(P(0,h[h.Length-1],0),color[h.Length-1],.5f,1);
                for(int i=0;i<sides;i++){Tri(lo,k+i,k+(i+1)%sides);int z=k+(h.Length-1)*sides;Tri(hi,z+(i+1)%sides,z+i);}
            }
            public Mesh Finish(string name){
                return FinishMesh(name,v,t,c,uv);
            }
        }

        public static Mesh Bloom(int variant){
            Brush b=new Brush();
            Color blush=variant==0?Pig(.98f,.32f,.27f,.14f):Pig(.86f,.23f,.60f,.16f);
            Color tip=variant==0?Pig(1,.81f,.31f,.36f):Pig(1,.69f,.92f,.32f);
            b.Tube(new[]{P(-.3f,.12f,0),P(.24f,.66f,.09f),P(-.38f,1.28f,.22f),P(.32f,1.92f,.11f),P(-.16f,2.54f,.05f)},
                new[]{.12f,.10f,.073f,.052f,.025f},Root,Moss,9);
            for(int i=0;i<6;i++){
                float y=.40f+i*.39f,x=(i%2==0?-.29f:.31f)+.12f*Mathf.Sin(i*2),z=.20f;
                Vector3 root=P(x,y-.20f,.12f),basePt=P(x+(i%2==0?-.13f:.13f),y,z);
                b.Tube(new[]{root,basePt,basePt+P(0,.07f,.11f)},new[]{.048f,.036f,.025f},Moss,Leaf,7);
                b.Petal(basePt,P(i%2==0?-1:1,.51f,.15f),Vector3.forward,.63f,.17f,.16f,Moss,Leaf);
                float r=.29f+(i%3)*.075f;
                b.Flower(basePt+P(.05f,.02f,.17f),P(.17f*Mathf.Sin(i),.19f,1),r,i%2==0?6:7,blush,tip,i*.83f);
            }
            b.Flower(P(.05f,2.63f,.16f),P(0,.22f,1),.49f,8,blush,tip,variant*.43f);
            return b.Finish("Original climbing arcane orchid "+variant);
        }
        public static Mesh SporeOrbit(){
            var p=new List<Vector3>();var ids=new List<int>();var colors=new List<Color>();var uv=new List<Vector2>();
            const int seeds=48;
            for(int i=0;i<seeds;i++){
                float a=i*2.39996f,rad=7.5f+(i%7)*.79f,y=.6f+(i%11)*.49f;
                Vector3 center=P(Mathf.Cos(a)*rad,y,Mathf.Sin(a)*rad);
                float size=.037f+.014f*(i%5);
                Color col=i%3==0?new Color(.72f,1,.49f,.80f):new Color(1,.78f,.37f,.82f);
                int k=p.Count;
                p.AddRange(new[]{center+Vector3.up*size*2.1f,center+Vector3.down*size*1.6f,center+Vector3.right*size,center+Vector3.forward*size,center-Vector3.right*size,center-Vector3.forward*size});
                for(int j=0;j<6;j++){colors.Add(col);uv.Add(new Vector2(i/(float)seeds,j/6f));}
                for(int j=0;j<4;j++){int l=k+2+j,r=k+2+(j+1)%4;ids.AddRange(new[]{k,l,r,k+1,r,l});}
            }
            return FinishMesh("Foretold botanical spore stars",p,ids,colors,uv);
        }

        // Enormous walking trees deliberately read as creatures in the
        // distant woodland, not moved gameplay trunks or an enemy hitbox.
        public static Mesh GiantBody(){
            Brush b=new Brush();
            b.Tube(new[]{P(0,0,0),P(.8f,5,0),P(-.8f,11,.1f),P(-.2f,18,-.4f),P(.6f,24,.5f),P(-1,29,-.5f)},
                new[]{3.5f,3.1f,2.9f,2.3f,1.9f,.64f},Root,Bark,16,.17f);
            for(int i=0;i<6;i++){
                float a=i*Tau/6;var d=P(Mathf.Cos(a),0,Mathf.Sin(a));
                b.Tube(new[]{d*2+Vector3.up*.5f,d*2.8f+Vector3.up*7,d*2.6f+Vector3.up*15,d*1.9f+Vector3.up*22},
                    new[]{.80f,.52f,.30f,.18f},Moss,Sap,7,.20f);
            }
            for(int sign=-1;sign<=1;sign+=2){
                float s=sign;
                b.Tube(new[]{P(s*2.1f,15,0),P(s*5.5f,17,1.3f),P(s*8.3f,12.7f,2.7f),P(s*10.3f,8.1f,3.8f),P(s*11.7f,6.3f,5.1f)},
                    new[]{1.8f,1.45f,1.10f,.76f,.25f},Bark,Root,12,.17f);
                for(int i=0;i<3;i++)b.Tube(new[]{P(s*10.0f,8.4f,3.9f),P(s*(10.6f+i*.8f),6.9f,5.8f),P(s*(12.1f+i*.8f),4.8f+i*.6f,6.3f)},
                    new[]{.52f,.34f,.085f},Bark,Moss,7,.18f);
                b.Tube(new[]{P(s*.6f,18,.1f),P(s*4.2f,23,.75f),P(s*7.4f,27,-.8f),P(s*9.5f,28,-3.2f)},
                    new[]{1.53f,1.13f,.75f,.20f},Bark,Moss,11,.17f);
                b.Tube(new[]{P(s*4.0f,22.5f,.5f),P(s*7.4f,24,3.5f),P(s*11.7f,23.5f,4.9f)},new[]{.88f,.54f,.13f},Bark,Moss,9);
                // Ocher knots at the face, an organic amber eye in a bark socket.
                b.Ellipsoid(P(s*1.28f,15.1f,2.25f),P(.96f,.65f,.69f),Root,Bark,12,7);
                b.Ellipsoid(P(s*1.28f,15.12f,2.84f),P(.50f,.30f,.22f),Sap,Seed,12,6);
                b.Tube(new[]{P(s*.39f,15.28f,2.82f),P(s*1.2f,15.83f,2.71f),P(s*2.11f,15.5f,2.35f)},new[]{.26f,.35f,.17f},Bark,Root,10);
            }
            for(int j=0;j<11;j++){
                float a=j*2.39996f,rad=j<5?5.1f:8.8f;
                Vector3 q=P(Mathf.Cos(a)*rad,25.8f+(j%4)*1.55f,Mathf.Sin(a)*rad*.70f);
                Color dark=Pig(.18f,.31f,.09f),lit=Pig(.49f,.64f,.21f);
                b.Ellipsoid(q,P(4.6f+(j%3)*.6f,2.2f+(j%2)*.37f,3.9f),dark,lit,14,6,.15f);
                // A few broad sculpted leaf plates break the lumpy crown
                // into readable oak-like lobes, visible above the canopy.
                for(int i=0;i<5;i++){
                    float angle=i*Tau/5+j*.63f;var d=P(Mathf.Cos(angle),.13f+Mathf.Sin(i)*.15f,Mathf.Sin(angle));
                    b.Petal(q+Vector3.up*1.35f,d,Vector3.up,5.7f,1.35f,.47f,dark,lit);
                }
            }
            return b.Finish("Walking ancient bough • crown and trunk");
        }
        public static Mesh GiantLeg(int variant){
            Brush b=new Brush();float s=variant==0?-1:1;
            b.Tube(new[]{P(0,0,0),P(.50f*s,-3.8f,.36f),P(.22f*s,-7.3f,-.6f),P(0,-10.7f,.2f)},
                new[]{1.65f,1.37f,.99f,.69f},Root,Bark,12,.22f);
            for(int i=0;i<4;i++){
                float a=i*Tau/4+.28f;
                Vector3 dir=P(Mathf.Cos(a),0,Mathf.Sin(a));
                b.Tube(new[]{P(0,-9.2f,.1f),P(dir.x*1.25f,-10.36f,dir.z*1.3f),P(dir.x*2.9f,-10.86f,dir.z*3.7f)},
                    new[]{.94f,.66f,.14f},Bark,Moss,8,.21f);
            }
            return b.Finish("Walking ancient bough • ankle roots "+variant);
        }

        public static Mesh CarnivalHat(int variant){
            Brush b=new Brush();
            if(variant==0){
                Color ruby=Pig(.72f,.13f,.09f),scarlet=Pig(.97f,.27f,.11f),ivory=Pig(1,.90f,.68f);
                b.Profile(new[]{.045f,.075f,.115f,.17f,.28f,.40f,.46f},new[]{.20f,.50f,.71f,.70f,.61f,.40f,.025f},
                    new[]{Moss,Cream,ivory,ruby,scarlet,scarlet,ruby});
                b.Ellipsoid(P(0,.014f,0),P(.21f,.11f,.21f),Moss,Cream,22,7,.04f);
                for(int i=0;i<18;i++){
                    float a=i*2.39996f,rad=.15f+(i%6)*.084f;
                    float y=.17f+.29f*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(rad/.71f,2)));
                    b.Ellipsoid(P(Mathf.Cos(a)*rad,y,Mathf.Sin(a)*rad),P(.045f+(i%3)*.017f,.018f,.055f),ivory,Cream,8,4,0);
                }
                for(int i=0;i<20;i++){
                    float a=i*Tau/20;var d=P(Mathf.Cos(a),0,Mathf.Sin(a));
                    b.Tube(new[]{d*.21f+Vector3.up*.056f,d*.46f+Vector3.up*.081f,d*.66f+Vector3.up*.118f},
                        new[]{.011f,.013f,.006f},Moss,Cream,5,0);
                }
            }else if(variant==1){
                b.Profile(new[]{.01f,.11f,.16f},new[]{.29f,.33f,.31f},new[]{Moss,Leaf,Moss},24);
                for(int i=0;i<14;i++){
                    float a=i*Tau/14;Vector3 dir=P(Mathf.Cos(a),.2f,Mathf.Sin(a));
                    b.Petal(P(0,.16f,0)+dir*.20f,dir,Vector3.up,.65f,.19f,.24f,Gold,Seed);
                    b.Petal(P(0,.20f,0)+dir*.15f,dir,Vector3.up,.48f,.12f,.31f,Seed,Cream);
                }
                b.Ellipsoid(P(0,.27f,0),P(.36f,.18f,.36f),Root,Gold,22,8,.03f);
                for(int i=0;i<36;i++){
                    float a=i*2.39996f,rad=.045f+.27f*Mathf.Sqrt(i/35f);
                    b.Ellipsoid(P(Mathf.Cos(a)*rad,.27f+.17f*Mathf.Sqrt(Mathf.Max(0,1-rad*rad/.13f)),Mathf.Sin(a)*rad),P(.022f,.022f,.022f),Gold,Seed,6,3,0);
                }
            }else if(variant==2){
                Color verdant=Pig(.61f,.82f,.26f),shade=Pig(.18f,.36f,.11f);
                b.Ellipsoid(P(0,.28f,0),P(.36f,.30f,.32f),shade,verdant,20,9,.12f);
                for(int ring=0;ring<3;ring++)for(int i=0;i<8;i++){
                    float a=i*Tau/8+ring*.41f;var d=P(Mathf.Cos(a),.25f+ring*.28f,Mathf.Sin(a));
                    var center=P(0,.10f+ring*.03f,0)+d*.12f;
                    b.Petal(center,d,Vector3.up,.60f-ring*.10f,.27f-ring*.04f,.31f,shade,verdant);
                    b.Tube(new[]{center+Vector3.up*.015f,center+d*.22f+Vector3.up*.08f,center+d*.38f+Vector3.up*.17f},
                        new[]{.010f,.013f,.004f},Moss,verdant,5,0);
                }
                b.Ellipsoid(P(0,.57f,.04f),P(.16f,.09f,.12f),Gold,Seed,10,6,0);
            }else{
                Color shell=Pig(.75f,.43f,.18f),spiral=Pig(.92f,.76f,.35f),soft=Pig(.45f,.72f,.35f);
                b.Ellipsoid(P(0,.10f,.03f),P(.48f,.13f,.25f),Moss,soft,20,7,.06f);
                b.Ellipsoid(P(-.02f,.39f,-.04f),P(.36f,.34f,.25f),Bark,shell,22,12,.05f);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3[] path=new Vector3[45];float[] r=new float[45];
                    for(int i=0;i<path.Length;i++){float u=i/44f,a=u*Tau*2.1f,rad=.015f+u*.30f;path[i]=P(rad*Mathf.Cos(a),.39f+rad*Mathf.Sin(a),sign*(.27f-.13f*rad/.31f));r[i]=.018f+.006f*u;}
                    b.Tube(path,r,Gold,spiral,8,.03f);
                }
                b.Ellipsoid(P(.36f,.23f,.09f),P(.14f,.20f,.16f),soft,Leaf,12,8,0);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 a=P(.38f,.34f,.09f+sign*.06f),z=P(.56f,.63f,.09f+sign*.18f);
                    b.Tube(new[]{a,P(.43f,.52f,.09f+sign*.12f),z},new[]{.036f,.026f,.018f},Moss,Leaf,7);
                    b.Ellipsoid(z,P(.052f,.05f,.052f),Bark,Seed,12,6,0);
                }
                b.Petal(P(-.32f,.11f,.02f),P(-1,.13f,.09f),Vector3.up,.37f,.16f,.11f,Moss,Leaf);
            }
            return b.Finish("Carnival • "+CarnivalNames[variant]);
        }
    }
}
