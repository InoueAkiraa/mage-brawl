using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Uniform grid for impact → nearby chunk queries (avoids O(n) full scans).</summary>
    public sealed class ChunkSpatialHash {
        readonly float cell;
        readonly Dictionary<long,List<int>> buckets=new Dictionary<long,List<int>>(256);
        Vector3[] centers;
        int count;

        public ChunkSpatialHash(float cellSize=.45f){cell=Mathf.Max(.15f,cellSize);}

        public void Rebuild(Vector3[] worldCenters,int n){
            buckets.Clear();centers=worldCenters;count=n;
            for(int i=0;i<n;i++)Insert(i,worldCenters[i]);
        }

        public void Remove(int index){
            if(centers==null||index<0||index>=count)return;
            var key=Key(centers[index]);
            if(!buckets.TryGetValue(key,out var list))return;
            list.Remove(index);
        }

        public void QuerySphere(Vector3 point,float radius,List<int> results){
            results.Clear();
            if(centers==null)return;
            int r=Mathf.CeilToInt(radius/cell)+1;
            int cx=Cell(point.x),cy=Cell(point.y),cz=Cell(point.z);
            float r2=radius*radius;
            for(int x=cx-r;x<=cx+r;x++)
            for(int y=cy-r;y<=cy+r;y++)
            for(int z=cz-r;z<=cz+r;z++){
                if(!buckets.TryGetValue(Pack(x,y,z),out var list))continue;
                for(int i=0;i<list.Count;i++){
                    int idx=list[i];
                    if((centers[idx]-point).sqrMagnitude<=r2)results.Add(idx);
                }
            }
        }

        void Insert(int index,Vector3 p){
            var key=Key(p);
            if(!buckets.TryGetValue(key,out var list)){list=new List<int>(4);buckets[key]=list;}
            list.Add(index);
        }

        int Cell(float v)=>Mathf.FloorToInt(v/cell);
        long Key(Vector3 p)=>Pack(Cell(p.x),Cell(p.y),Cell(p.z));
        static long Pack(int x,int y,int z)=>(long)(x&0x1FFFFF)|((long)(y&0x1FFFFF)<<21)|((long)(z&0x1FFFFF)<<42);
    }
}
