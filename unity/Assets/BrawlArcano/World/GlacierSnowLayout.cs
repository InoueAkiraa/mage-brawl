using BrawlArcano.Core;
using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Correlated deposition in actual floor coordinates. Snow is
    /// carried by the owning floe, and the small relief is shared with physics.</summary>
    public static class GlacierSnowLayout {
        static float Smooth(float a,float b,float x)=>Mathf.SmoothStep(0,1,(x-a)/(b-a));
        public static float Relief(Vector2 p){
            float outside=Mathf.SmoothStep(0,1,(p.magnitude-3.8f)/3.6f);
            float n=Mathf.PerlinNoise(p.x*.22f+79,p.y*.22f+43);
            return outside*(.035f+.14f*Smooth(.28f,.78f,n));
        }
        public static Color Weights(Vector2 p,Vector2 world,FloorSpec floor,bool bridge){
            float rim=floor.shape=="box"?Mathf.Min(floor.w*.5f-Mathf.Abs(p.x),floor.d*.5f-Mathf.Abs(p.y)):floor.r-p.magnitude;
            float edge=1-Mathf.SmoothStep(0,1,(rim-.18f)/2.45f);
            float wind=Mathf.PerlinNoise(world.x*.20f+37,world.y*.20f+63);
            float drift=Mathf.PerlinNoise(world.x*.43f+11,world.y*.39f+89);
            // Exposed routes stay visually readable, snow gathers off-lane.
            float traffic;
            if(bridge)traffic=1-Smooth(.24f,1.15f,floor.w<floor.d?Mathf.Abs(p.x):Mathf.Abs(p.y));
            else{
                var dir=new Vector2(floor.x,floor.z).normalized;
                var tangent=new Vector2(-dir.y,dir.x);
                traffic=1-Smooth(.5f,2.3f,Mathf.Abs(Vector2.Dot(world-new Vector2(floor.x,floor.z),tangent)));
                if(dir.sqrMagnitude<.001f){
                    float best=99;for(int i=0;i<3;i++){float a=Mathf.PI*.5f+i*Mathf.PI*2/3;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                        if(Vector2.Dot(p,d)>0)best=Mathf.Min(best,Mathf.Abs(Vector2.Dot(p,new Vector2(-d.y,d.x))));
                    }
                    traffic=1-Smooth(.7f,2.15f,best);
                }
                if(world.magnitude<3.6f)traffic=1;
            }
            float snow=Mathf.Clamp01(.15f+.50f*wind+.23f*drift+.43f*edge-.36f*traffic);
            if(world.magnitude<3.6f)snow*=.22f;
            float glaze=(1-snow)*(.13f+.57f*Smooth(.24f,.75f,drift));
            return new Color(snow,glaze,0,1);
        }
    }
}
