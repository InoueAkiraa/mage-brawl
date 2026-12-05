using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Shared art/terrain coordinates. The ritual clearing is a
    /// stone ring surrounded by moss, not an evenly paved disk. Curved trails
    /// connect the gate and existing spawns without changing their XZ.</summary>
    public static class ForestGroundLayout {
        public const float CourtRadius=5.20f;
        public static float NorthCenter(float z)=>3.65f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(z/28f))+.45f*Mathf.Sin(z*.31f);
        public static float PathDistance(Vector2 p){
            float z=p.y,x=p.x;
            float north=z>=0?NorthCenter(z):-.68f*Mathf.Sin(z*.37f);
            float vertical=Mathf.Abs(x-north);
            float east=1.65f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(x/28f));
            float horizontal=x>=0?Mathf.Abs(z-east):Mathf.Abs(z-.54f*x-.9f*Mathf.Sin(x*.24f))*.87f;
            float diagonal=x>0?Mathf.Abs(z+.575f*x-1.1f*Mathf.Sin(x*.25f))*.87f:100;
            return Mathf.Min(vertical,Mathf.Min(horizontal,diagonal));
        }
        public static bool Paved(Vector2 p,float variation,float growth){
            float r=p.magnitude;
            if(r<CourtRadius)return true;
            // Weathered, discontinuous apron; the far approach is a path.
            if(r<6.85f&&r<CourtRadius+growth*1.25f+variation*.45f)return true;
            if(p.y< -10.5f&&p.y> -15.8f&&Mathf.Abs(p.x)<4.95f)return true;
            float distance=PathDistance(p);
            float width=r<17?1.53f+growth*.54f:1.10f+growth*.26f;
            return r<32&&distance<width&&variation>(r<17?.13f:.34f);
        }
        /// <summary>Vertex weights: gravel, moss, leaf litter. Remainder is
        /// compact soil. Shared positions produce continuous blend seams.</summary>
        public static Color SoilWeights(Vector2 p){
            float n=Mathf.PerlinNoise(p.x*.28f+37,p.y*.28f+18);
            float m=Mathf.PerlinNoise(p.x*.53f+91,p.y*.53f+21);
            float away=Mathf.SmoothStep(0,1,(PathDistance(p)-.75f)/1.72f);
            float gravel=(1-away)*(.56f+.24f*n);
            float moss=away*Mathf.Lerp(.61f,.91f,n)*(.88f+.12f*m);
            float leaves=away*(1-moss)*Mathf.SmoothStep(.30f,.73f,m)*.62f;
            if(p.magnitude<CourtRadius)gravel=Mathf.Max(gravel,.58f);
            float sum=gravel+moss+leaves;if(sum>1){gravel/=sum;moss/=sum;leaves/=sum;}
            return new Color(gravel,moss,leaves,1);
        }
        public static float Relief(Vector2 p){
            // Long-wave hummocks beside the path. No sharp invisible bumps.
            float shoulder=Mathf.SmoothStep(0,1,(PathDistance(p)-1.0f)/2.45f);
            float outside=Mathf.SmoothStep(0,1,(p.magnitude-CourtRadius)/3.5f);
            return outside*shoulder*(.14f+.27f*Mathf.PerlinNoise(p.x*.17f+37,p.y*.17f+99));
        }
    }
}
