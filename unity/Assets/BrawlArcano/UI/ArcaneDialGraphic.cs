using UnityEngine;
using UnityEngine.UI;
namespace BrawlArcano.UI {
    public enum ArcaneDialKind {Vital,SlotMask,SlotRim,Reticle,RitualMark,ClockFiligree,CaptionGround,ChargeRibbon}
    /// <summary>Original, resolution-independent engraved instruments.
    /// The same bevel/metal palette as the staff, not a generic UI sprite pack.
    /// Actual values only change the luminous segments. No world overlay.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArcaneDialGraphic : MaskableGraphic {
        public ArcaneDialKind kind;
        float amount=1,ghost=1;Color pigment=new Color(.8f,.63f,.33f,1);bool focused;
        public float Value=>amount;
        public bool Focused=>focused;
        static readonly Color metalDark=new Color(.17f,.115f,.065f,.96f),
            bronze=new Color(.58f,.43f,.24f,.94f),gold=new Color(.87f,.72f,.43f,.95f),
            bevel=new Color(.37f,.27f,.15f,.96f),dark=new Color(.029f,.026f,.035f,.92f);
        public void State(float value,float trailing,Color accent,bool active=false){
            value=Mathf.Clamp01(value);trailing=Mathf.Clamp01(trailing);
            if(Mathf.Abs(value-amount)<.0015f&&Mathf.Abs(trailing-ghost)<.002f&&Vector4.SqrMagnitude((Vector4)accent-(Vector4)pigment)<.00005f&&focused==active)return;
            amount=value;ghost=trailing;pigment=accent;focused=active;SetVerticesDirty();
        }
        static Vector2 P(float r,float a)=>new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
        static Color Alpha(Color c,float a){c.a*=a;return c;}
        static UIVertex V(Vector2 p,Color c){var v=UIVertex.simpleVert;v.position=p;v.color=c;v.uv0=Vector2.zero;return v;}
        static void Tri(VertexHelper h,Vector2 a,Vector2 b,Vector2 c,Color ca,Color cb,Color cc){
            int i=h.currentVertCount;h.AddVert(V(a,ca));h.AddVert(V(b,cb));h.AddVert(V(c,cc));h.AddTriangle(i,i+1,i+2);
        }
        static void Quad(VertexHelper h,Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color inner,Color outer){
            int i=h.currentVertCount;h.AddVert(V(a,inner));h.AddVert(V(b,inner));h.AddVert(V(c,outer));h.AddVert(V(d,outer));h.AddTriangle(i,i+1,i+2);h.AddTriangle(i,i+2,i+3);
        }
        static void Polygon(VertexHelper h,float r,int sides,float start,Color core,Color edge){
            for(int j=0;j<sides;j++){
                float a=start+j*2*Mathf.PI/sides,b=start+(j+1)*2*Mathf.PI/sides;
                Tri(h,Vector2.zero,P(r,a),P(r,b),core,edge,edge);
            }
        }
        static void Ring(VertexHelper h,float inside,float outside,int sides,float start,float sweep,Color inner,Color outer){
            for(int j=0;j<sides;j++){
                float a=start+sweep*j/sides,b=start+sweep*(j+1)/sides;
                Quad(h,P(inside,a),P(inside,b),P(outside,b),P(outside,a),inner,outer);
            }
        }
        static void Segment(VertexHelper h,Vector2 from,Vector2 to,float width,Color c,Color edge){
            var d=to-from;if(d.sqrMagnitude<.001f)return;var n=new Vector2(-d.y,d.x).normalized*width*.5f;
            Quad(h,from-n,to-n,to+n,from+n,c,edge);
        }
        static void Diamond(VertexHelper h,Vector2 c,float rx,float ry,Color fill,Color edge){
            var a=c+Vector2.up*ry;var b=c+Vector2.right*rx;var d=c-Vector2.right*rx;var down=c-Vector2.up*ry;
            Tri(h,c,a,b,fill,edge,edge);Tri(h,c,b,down,fill,edge,edge);Tri(h,c,down,d,fill,edge,edge);Tri(h,c,d,a,fill,edge,edge);
        }
        static void OctBevel(VertexHelper h,float radius,int sides,float angle){
            Ring(h,radius*.895f,radius*.985f,sides,angle,2*Mathf.PI,metalDark,bevel);
            Ring(h,radius*.858f,radius*.895f,sides,angle,2*Mathf.PI,gold,bronze);
            Ring(h,radius*.970f,radius*1.0f,sides,angle,2*Mathf.PI,bronze,metalDark);
            for(int i=0;i<sides;i++){
                float a=angle+i*2*Mathf.PI/sides;
                Segment(h,P(radius*.86f,a),P(radius*.98f,a),radius*.024f,metalDark,gold);
            }
        }
        void Vital(VertexHelper h,float r){
            // A purpose-built dial: stone-dark enamel well, forged twelve-
            // sided rim, channel, divisions and a very quiet interior.
            float a=Mathf.PI/12;Polygon(h,r*1.0f,12,a,new Color(.009f,.009f,.013f,.93f),new Color(.008f,.007f,.010f,.35f));
            Polygon(h,r*.88f,12,a,dark,new Color(.085f,.065f,.055f,.97f));
            OctBevel(h,r*.96f,12,a);
            Ring(h,r*.685f,r*.830f,64,Mathf.PI*.5f,2*Mathf.PI,new Color(.105f,.080f,.055f),new Color(.19f,.145f,.095f));
            Ring(h,r*.662f,r*.681f,64,0,2*Mathf.PI,metalDark,bronze);
            Ring(h,r*.835f,r*.852f,64,0,2*Mathf.PI,bronze,metalDark);
            float start=Mathf.PI*.5f;
            if(ghost>amount+.002f)Ring(h,r*.69f,r*.825f,Mathf.Max(2,Mathf.CeilToInt((ghost-amount)*64)),start-amount*2*Mathf.PI,-(ghost-amount)*2*Mathf.PI,
                Alpha(Color.Lerp(pigment,gold,.38f),.58f),Alpha(pigment,.34f));
            if(amount>.0001f){
                Ring(h,r*.69f,r*.826f,Mathf.Max(2,Mathf.CeilToInt(amount*64)),start,-amount*2*Mathf.PI,
                    Color.Lerp(pigment,Color.black,.18f),Color.Lerp(pigment,Color.white,.32f));
                Ring(h,r*.810f,r*.826f,Mathf.Max(2,Mathf.CeilToInt(amount*64)),start,-amount*2*Mathf.PI,
                    Color.Lerp(pigment,Color.white,.48f),Alpha(pigment,.85f));
            }
            for(int i=0;i<12;i++){
                float t=start-i*2*Mathf.PI/12;
                Segment(h,P(r*.671f,t),P(r*.715f,t),r*.022f,Alpha(metalDark,.82f),Alpha(gold,.73f));
            }
            // Small engraved rivets and radial sign. No huge icon beside a bar.
            Diamond(h,P(r*.91f,Mathf.PI*.5f),r*.044f,r*.068f,gold,metalDark);
            Diamond(h,P(r*.91f,-Mathf.PI*.5f),r*.044f,r*.068f,bronze,metalDark);
            Ring(h,r*.52f,r*.531f,12,Mathf.PI/12,2*Mathf.PI,Alpha(bronze,.35f),Alpha(gold,.22f));
        }
        void Slot(VertexHelper h,float r){
            float a=Mathf.PI/8;
            // Strong dark silhouette, then an engraved bevel over the masked
            // painting. Secondary frames remain muted; active pigment lives
            // only on the thin inset and a small compass point.
            Ring(h,r*.76f,r*.985f,8,a,2*Mathf.PI,metalDark,metalDark);
            OctBevel(h,r*.98f,8,a);
            Ring(h,r*.752f,r*.782f,8,a,2*Mathf.PI,focused?Color.Lerp(pigment,Color.white,.32f):Alpha(gold,.62f),focused?pigment:metalDark);
            if(focused){
                Ring(h,r*.982f,r*1.022f,8,a,2*Mathf.PI,Alpha(pigment,.87f),Alpha(pigment,.13f));
                Diamond(h,new Vector2(0,r*.96f),r*.095f,r*.12f,Color.Lerp(pigment,Color.white,.45f),metalDark);
            }
            for(int i=0;i<4;i++){
                float z=Mathf.PI/4+i*Mathf.PI/2;
                Diamond(h,P(r*.89f,z),r*.035f,r*.035f,focused?gold:bronze,metalDark);
            }
        }
        void Reticle(VertexHelper h,float r){
            var c=focused?Color.Lerp(pigment,Color.white,.47f):Color.Lerp(pigment,new Color(.72f,.66f,.58f),.65f);
            // Exact centre remains transparent apart from a 2-pixel diamond.
            Diamond(h,Vector2.zero,2f,2f,Color.Lerp(c,Color.white,.55f),new Color(.015f,.009f,.019f,.98f));
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI*.5f;var d=P(1,a);
                Segment(h,d*(r*.42f),d*(r*.91f),1.9f,new Color(.015f,.009f,.019f,.98f),new Color(.015f,.009f,.019f,.98f));
                Segment(h,d*(r*.47f),d*(r*.85f),.94f,Alpha(c,.96f),Alpha(c,.96f));
            }
        }
        void Charge(VertexHelper h,float radius){
            // Small engraved segments, independent of colour and readable
            // alongside the numerical charge state. Fixed geometry budget.
            float w=rectTransform.rect.width*.5f,ry=Mathf.Min(radius,5f);
            var baseInk=new Color(.025f,.016f,.036f,.94f);
            Segment(h,new Vector2(-w*.96f,0),new Vector2(w*.96f,0),ry*1.8f,baseInk,baseInk);
            int n=10;float span=w*1.86f/n;
            for(int i=0;i<n;i++){
                float x=-w*.93f+(i+.5f)*span;
                float fill=Mathf.Clamp01(amount*n-i);
                var c=new Color(.14f,.11f,.16f,.92f);
                Diamond(h,new Vector2(x,0),span*.44f,ry*.65f,c,Alpha(bronze,.85f));
                if(fill>.001f){
                    var accent=Color.Lerp(pigment,Color.white,focused?.4f:.18f);
                    Diamond(h,new Vector2(x-span*.38f*(1-fill),0),span*.38f*fill,ry*.43f,accent,Alpha(pigment,.92f));
                }
            }
            Diamond(h,new Vector2(-w*.985f,0),ry*.52f,ry*.75f,gold,metalDark);
            Diamond(h,new Vector2(w*.985f,0),ry*.52f,ry*.75f,gold,metalDark);
        }
        protected override void OnPopulateMesh(VertexHelper h){
            h.Clear();float r=Mathf.Min(rectTransform.rect.width,rectTransform.rect.height)*.5f;
            if(r<=0)return;
            switch(kind){
                case ArcaneDialKind.Vital:Vital(h,r);break;
                case ArcaneDialKind.SlotMask:Polygon(h,r*.765f,8,Mathf.PI/8,Color.white,Color.white);break;
                case ArcaneDialKind.SlotRim:Slot(h,r);break;
                case ArcaneDialKind.Reticle:Reticle(h,r);break;
                case ArcaneDialKind.RitualMark:
                    Diamond(h,Vector2.zero,r*.93f,r*.74f,metalDark,bevel);
                    Diamond(h,Vector2.zero,r*.76f,r*.61f,focused?Color.Lerp(pigment,Color.white,.18f):dark,focused?pigment:bronze);
                    Diamond(h,Vector2.zero,r*.26f,r*.27f,focused?Color.Lerp(pigment,Color.white,.54f):Alpha(gold,.21f),metalDark);
                    break;
                case ArcaneDialKind.CaptionGround:
                    // A tapered ink/wax impression underneath typography;
                    // stronger inner opacity prevents bright snow and pale
                    // skies washing out the lettering, feathered corners
                    // remain transparent instead of a rigid HUD plate.
                    float rx=rectTransform.rect.width*.5f,ry=rectTransform.rect.height*.5f;
                    const int n=36;
                    for(int j=0;j<n;j++){
                        float a=j*2*Mathf.PI/n,b=(j+1)*2*Mathf.PI/n;
                        Vector2 Point(float theta){
                            float x=Mathf.Cos(theta),y=Mathf.Sin(theta);
                            return new Vector2(rx*Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.54f),ry*Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),.62f));
                        }
                        var p1=Point(a);var p2=Point(b);
                        var c=new Color(.025f,.015f,.033f,.86f);
                        var e=new Color(.025f,.015f,.033f,0);
                        Tri(h,Vector2.zero,p1*.77f,p2*.77f,c,c,c);
                        Quad(h,p1*.77f,p2*.77f,p2,p1,c,e);
                    }
                    break;
                case ArcaneDialKind.ChargeRibbon:Charge(h,r);break;
                case ArcaneDialKind.ClockFiligree:
                    float half=rectTransform.rect.width*.5f;
                    for(int sign=-1;sign<=1;sign+=2){
                        Segment(h,new Vector2(sign*half*.38f,0),new Vector2(sign*half*.88f,0),1.35f,metalDark,bronze);
                        Segment(h,new Vector2(sign*half*.44f,-2),new Vector2(sign*half*.73f,-2),.75f,Alpha(gold,.77f),Alpha(gold,.40f));
                        Diamond(h,new Vector2(sign*half*.88f,0),3.7f,2.7f,gold,metalDark);
                        Diamond(h,new Vector2(sign*half*.40f,0),2,3.8f,bronze,metalDark);
                    }
                    break;
            }
        }
    }
}
