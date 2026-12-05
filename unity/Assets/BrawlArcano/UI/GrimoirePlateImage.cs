using UnityEngine;
using UnityEngine.UI;

namespace BrawlArcano.UI {
    /// <summary>Original vector engraving, drawn in the UI's existing mesh.
    /// The button remains one Image/Selectable and keeps its exact hit box.
    /// ColorTint handles hover/press/focus, while color is authoritative
    /// equipped/selected pigment. No textures, extra Canvas or Update.</summary>
    public sealed class GrimoirePlateImage:Image {
        public static void Style(Button button){
            var c=button.colors;c.normalColor=new Color(.88f,.88f,.88f,1);
            c.highlightedColor=new Color(1,.98f,.84f,1);c.selectedColor=new Color(1,.85f,.57f,1);
            c.pressedColor=new Color(.72f,.62f,.48f,1);c.disabledColor=new Color(.55f,.51f,.49f,1);
            c.colorMultiplier=1.08f;c.fadeDuration=.09f;button.colors=c;
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();var r=GetPixelAdjustedRect();
            if(r.width<4||r.height<4)return;
            Color pigment=color;
            bool equipped=pigment.maxColorComponent>.17f;
            // Outer edge, dark bronze bevel, inner engraved fillet, enamel
            // plane. A selected school retains its own elemental pigment.
            float cut=Mathf.Clamp(r.height*.14f,3,9);
            var edge=Paint(pigment,equipped?new Color(.98f,.70f,.30f):new Color(.65f,.40f,.19f),equipped?.88f:.84f);
            var bevel=Paint(pigment,new Color(.35f,.18f,.08f),equipped?.46f:.82f);
            var fill=Paint(pigment,new Color(.055f,.026f,.044f),equipped?.05f:.25f);
            Polygon(vh,r,cut,Paint(pigment,new Color(.075f,.032f,.032f),.92f));
            Polygon(vh,Inset(r,.75f),cut,edge);
            Polygon(vh,Inset(r,2f),Mathf.Max(1,cut-1),bevel);
            Polygon(vh,Inset(r,3f),Mathf.Max(1,cut-2),fill);
            // Narrow inner gilt shoulder with folded corners. The centre
            // stays a quiet reading plane, preserving small spell art/text.
            float y=r.yMax-4f,x1=r.xMin+cut+1,x2=r.xMax-cut-1;
            if(x2>x1){
                Line(vh,new Vector2(x1,y),new Vector2(x2,y),.8f,Paint(edge,Color.white,equipped?.18f:.08f));
                Line(vh,new Vector2(x1,r.yMin+4),new Vector2(x2,r.yMin+4),.70f,Paint(edge,Color.black,.34f));
            }
            Color corner=Paint(edge,new Color(1,.82f,.48f),equipped?.32f:.17f);
            for(int sx=-1;sx<=1;sx+=2)for(int sy=-1;sy<=1;sy+=2){
                var p=new Vector2(sx<0?r.xMin+4:r.xMax-4,sy<0?r.yMin+4:r.yMax-4);
                var a=p+new Vector2(-sx*(cut+3),0);
                var b=p+new Vector2(0,-sy*(cut+3));
                Line(vh,a,p+new Vector2(-sx*(cut*.35f),-sy*(cut*.35f)),1,corner);
                Line(vh,p+new Vector2(-sx*(cut*.35f),-sy*(cut*.35f)),b,1,corner);
            }
            if(equipped&&r.width>=100){
                // Tiny central seal on both long edges is a shape cue as
                // well as colour; it remains clear under elemental tint.
                Gem(vh,new Vector2(r.center.x,r.yMax-2.6f),3.2f,1.6f,corner);
                Gem(vh,new Vector2(r.center.x,r.yMin+2.6f),3.2f,1.6f,corner);
            }
        }
        static Rect Inset(Rect r,float t)=>Rect.MinMaxRect(r.xMin+t,r.yMin+t,r.xMax-t,r.yMax-t);
        static Color Paint(Color a,Color b,float k){var c=Color.Lerp(a,b,k);c.a=a.a;return c;}
        static void V(VertexHelper h,Vector2 p,Color color){var v=UIVertex.simpleVert;v.position=p;v.color=color;v.uv0=new Vector2(.5f,.5f);h.AddVert(v);}
        static void Polygon(VertexHelper h,Rect r,float c,Color color){
            if(r.width<.5f||r.height<.5f)return;
            c=Mathf.Min(c,r.width*.22f,r.height*.22f);
            int n=h.currentVertCount;V(h,r.center,color);
            V(h,new Vector2(r.xMin+c,r.yMin),color);V(h,new Vector2(r.xMin,r.yMin+c),color);
            V(h,new Vector2(r.xMin,r.yMax-c),color);V(h,new Vector2(r.xMin+c,r.yMax),color);
            V(h,new Vector2(r.xMax-c,r.yMax),color);V(h,new Vector2(r.xMax,r.yMax-c),color);
            V(h,new Vector2(r.xMax,r.yMin+c),color);V(h,new Vector2(r.xMax-c,r.yMin),color);
            for(int i=0;i<8;i++)h.AddTriangle(n,n+1+i,n+1+(i+1)%8);
        }
        internal static void Line(VertexHelper h,Vector2 a,Vector2 b,float width,Color color){
            var d=b-a;if(d.sqrMagnitude<.0001f)return;
            var n=new Vector2(-d.y,d.x).normalized*(width*.5f);
            int i=h.currentVertCount;V(h,a-n,color);V(h,a+n,color);V(h,b+n,color);V(h,b-n,color);
            h.AddTriangle(i,i+1,i+2);h.AddTriangle(i,i+2,i+3);
        }
        internal static void Gem(VertexHelper h,Vector2 c,float w,float t,Color color){
            int i=h.currentVertCount;V(h,c+Vector2.down*t,color);V(h,c+Vector2.left*w,color);
            V(h,c+Vector2.up*t,color);V(h,c+Vector2.right*w,color);
            h.AddTriangle(i,i+1,i+2);h.AddTriangle(i,i+2,i+3);
        }
    }

    /// <summary>Quiet hand-engraved chapter rules, never a raycast target.</summary>
    public sealed class GrimoireRuleGraphic:MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();var r=GetPixelAdjustedRect();float x=r.center.x,y=r.center.y;
            float left=r.xMin+5,right=r.xMax-5;
            var strong=color;var fine=new Color(strong.r,strong.g,strong.b,strong.a*.58f);
            GrimoirePlateImage.Line(vh,new Vector2(left+5,y),new Vector2(x-12,y),1.1f,strong);
            GrimoirePlateImage.Line(vh,new Vector2(x+12,y),new Vector2(right-5,y),1.1f,strong);
            GrimoirePlateImage.Line(vh,new Vector2(left+20,y-2.6f),new Vector2(x-16,y-2.6f),.65f,fine);
            GrimoirePlateImage.Line(vh,new Vector2(x+16,y-2.6f),new Vector2(right-20,y-2.6f),.65f,fine);
            GrimoirePlateImage.Gem(vh,new Vector2(x,y),5.5f,4f,strong);
            GrimoirePlateImage.Gem(vh,new Vector2(left,y),2.6f,2.1f,strong);
            GrimoirePlateImage.Gem(vh,new Vector2(right,y),2.6f,2.1f,strong);
        }
    }
}
