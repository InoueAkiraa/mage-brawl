using System;
namespace BrawlArcano.Core
{
    public static class ArenaMath
    {
        public static void Offset(FloorSpec f,float time,out float x,out float z)
        {
            var m=f.move;
            float s=m==null||m.period<=0?0:(float)Math.Sin(time/m.period*Math.PI*2+m.phase);
            x=f.x+(m?.x??0)*s;z=f.z+(m?.z??0)*s;
        }
        public static float Inside(FloorSpec f,float x,float z,float time)
        {
            Offset(f,time,out var cx,out var cz);
            x-=cx; z-=cz;
            if(f.shape=="cyl")return f.r-(float)Math.Sqrt(x*x+z*z);
            var c=(float)Math.Cos(f.ry);var s=(float)Math.Sin(f.ry);
            return Math.Min(f.w*.5f-Math.Abs(x*c-z*s),f.d*.5f-Math.Abs(x*s+z*c));
        }
        public static bool TryFloor(ArenaSpec arena,float x,float z,float time,out float y)
        {
            float best=-1;y=0;
            foreach(var f in arena.floors) { var d=Inside(f,x,z,time);if(d<0||d<=best)continue;best=d;y=f.y; }
            return best>=0;
        }
        public static float SurfaceDistance(StructureSpec s,float x,float z)
        {
            x-=s.x;z-=s.z;
            if(s.shape=="cyl") return Math.Max(0,(float)Math.Sqrt(x*x+z*z)-s.r);
            var c=(float)Math.Cos(s.ry);var n=(float)Math.Sin(s.ry);
            var a=Math.Max(0,Math.Abs(x*c-z*n)-s.w*.5f);var b=Math.Max(0,Math.Abs(x*n+z*c)-s.d*.5f);
            return (float)Math.Sqrt(a*a+b*b);
        }
    }
}
