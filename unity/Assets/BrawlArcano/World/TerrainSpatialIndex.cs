using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.World {
    /// <summary>Conservative planar broad phase, never a replacement for a
    /// sector's polygon, collider raycast or damage rules. Moving/unsupported
    /// transforms stay in the ordered fallback list. Cells contain original
    /// terrain array indices so overlapping surfaces retain canonical order.</summary>
    public sealed class TerrainSpatialIndex {
        const float CellSize=8f, Padding=.025f;
        static readonly int[] Empty=Array.Empty<int>();
        readonly TerrainTile[] tiles;
        readonly Dictionary<long,int[]> cells=new Dictionary<long,int[]>();
        readonly int[] moving;
        readonly int[] marks;
        readonly List<int> scratch=new List<int>();
        int stamp;
        int minCellX=int.MaxValue,minCellZ=int.MaxValue,maxCellX=int.MinValue,maxCellZ=int.MinValue;
        public int[] Moving=>moving;
        public int CellCount=>cells.Count;
        static int Coord(float v)=>Mathf.FloorToInt(v/CellSize);
        static long Key(int x,int z)=>((long)x<<32)|(uint)z;
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public TerrainSpatialIndex(TerrainTile[] source){
            tiles=source;marks=new int[source.Length];
            var buckets=new Dictionary<long,List<int>>();var movingList=new List<int>();
            for(int i=0;i<tiles.Length;i++){
                var t=tiles[i];
                if(!t||t.GetComponentInParent<FloorMover>(true)){movingList.Add(i);continue;}
                float loX=t.min.x,hiX=t.max.x,loZ=t.min.y,hiZ=t.max.y;
                if(t.localCoordinates){
                    var scale=t.transform.lossyScale;
                    // Range distance is in the tile's local metres. Unknown
                    // scaling or tilted local planes use the safe fallback.
                    if(Mathf.Abs(Mathf.Abs(scale.x)-1)>.001f||Mathf.Abs(Mathf.Abs(scale.z)-1)>.001f||
                        Vector3.Dot(t.transform.up,Vector3.up)<.9999f){movingList.Add(i);continue;}
                    loX=loZ=float.PositiveInfinity;hiX=hiZ=float.NegativeInfinity;
                    for(int j=0;j<4;j++){
                        var p=t.transform.TransformPoint(new Vector3((j&1)==0?t.min.x:t.max.x,0,(j&2)==0?t.min.y:t.max.y));
                        loX=Mathf.Min(loX,p.x);hiX=Mathf.Max(hiX,p.x);loZ=Mathf.Min(loZ,p.z);hiZ=Mathf.Max(hiZ,p.z);
                    }
                }
                if(!Finite(loX)||!Finite(loZ)||!Finite(hiX)||!Finite(hiZ)||hiX<loX||hiZ<loZ){movingList.Add(i);continue;}
                int x0=Coord(loX-Padding),x1=Coord(hiX+Padding),z0=Coord(loZ-Padding),z1=Coord(hiZ+Padding);
                if((long)x1-x0>128||(long)z1-z0>128){movingList.Add(i);continue;}
                minCellX=Math.Min(minCellX,x0);minCellZ=Math.Min(minCellZ,z0);maxCellX=Math.Max(maxCellX,x1);maxCellZ=Math.Max(maxCellZ,z1);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){
                    long key=Key(x,z);if(!buckets.TryGetValue(key,out var list)){list=new List<int>();buckets.Add(key,list);}
                    list.Add(i);
                }
            }
            foreach(var pair in buckets)cells.Add(pair.Key,pair.Value.ToArray());
            moving=movingList.ToArray();
        }
        public int[] At(float x,float z){
            if(!Finite(x)||!Finite(z))return Empty;
            return cells.TryGetValue(Key(Coord(x),Coord(z)),out var result)?result:Empty;
        }
        void Add(int i){
            if(marks[i]==stamp)return;marks[i]=stamp;scratch.Add(i);
        }
        public void Collect(float x,float z,float radius,List<TerrainTile> output){
            output.Clear();
            if(!Finite(x)||!Finite(z)||!Finite(radius)||radius<0){output.AddRange(tiles);return;}
            if(stamp==int.MaxValue){Array.Clear(marks,0,marks.Length);stamp=0;}
            stamp++;scratch.Clear();
            foreach(int i in moving)Add(i);
            if(cells.Count>0){
                int x0=Math.Max(minCellX,Coord(x-radius-Padding)),x1=Math.Min(maxCellX,Coord(x+radius+Padding));
                int z0=Math.Max(minCellZ,Coord(z-radius-Padding)),z1=Math.Min(maxCellZ,Coord(z+radius+Padding));
                for(int cx=x0;cx<=x1;cx++)for(int cz=z0;cz<=z1;cz++)
                    if(cells.TryGetValue(Key(cx,cz),out var list))foreach(int i in list)Add(i);
            }
            scratch.Sort();foreach(int i in scratch)output.Add(tiles[i]);
        }
    }
}
