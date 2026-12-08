using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Blast-inspired support/bond graph: chunks, bonds, anchors, connected components.</summary>
    public sealed class StructuralGraph {
        public sealed class Node {
            public string id;
            public int index;
            public bool structural=true;
            public bool anchored;
            public bool alive=true;
            public float strength=1f;
            public float mass=1f;
            public Vector3 center;
            public readonly List<int> bonds=new List<int>(8);
        }
        public sealed class Bond {
            public int a,b;
            public float strength;
            public float area;
            public float damage;
            public bool Intact=>damage<strength;
        }

        readonly List<Node> nodes=new List<Node>();
        readonly List<Bond> bonds=new List<Bond>();
        readonly Dictionary<string,int> byId=new Dictionary<string,int>();

        public IReadOnlyList<Node> Nodes=>nodes;
        public IReadOnlyList<Bond> Bonds=>bonds;
        public int AliveCount{get{int n=0;for(int i=0;i<nodes.Count;i++)if(nodes[i].alive)n++;return n;}}

        public int AddNode(string id,Vector3 center,float strength,float mass,bool structural,bool anchored){
            int i=nodes.Count;
            var n=new Node{id=id,index=i,center=center,strength=strength,mass=mass,structural=structural,anchored=anchored};
            nodes.Add(n);byId[id]=i;return i;
        }

        public void AddBond(string a,string b,float strength,float area){
            if(!byId.TryGetValue(a,out int ia)||!byId.TryGetValue(b,out int ib)||ia==ib)return;
            int bi=bonds.Count;
            bonds.Add(new Bond{a=ia,b=ib,strength=Mathf.Max(.05f,strength),area=Mathf.Max(.01f,area)});
            nodes[ia].bonds.Add(bi);nodes[ib].bonds.Add(bi);
        }

        public bool TryGet(string id,out Node node){
            if(byId.TryGetValue(id,out int i)){node=nodes[i];return true;}
            node=null;return false;
        }

        public void Kill(int index){
            if(index<0||index>=nodes.Count)return;
            nodes[index].alive=false;
        }

        public void DamageBond(int bondIndex,float amount){
            if(bondIndex<0||bondIndex>=bonds.Count)return;
            bonds[bondIndex].damage+=amount;
        }

        /// <summary>Mark nodes that still have a path through intact bonds to any anchored alive node.</summary>
        public void ComputeSupport(bool[] supported){
            System.Array.Clear(supported,0,supported.Length);
            var q=new Queue<int>();
            for(int i=0;i<nodes.Count;i++){
                if(!nodes[i].alive)continue;
                if(nodes[i].anchored){supported[i]=true;q.Enqueue(i);}
            }
            while(q.Count>0){
                int i=q.Dequeue();
                var n=nodes[i];
                for(int b=0;b<n.bonds.Count;b++){
                    var bond=bonds[n.bonds[b]];
                    if(!bond.Intact)continue;
                    int j=bond.a==i?bond.b:bond.a;
                    if(!nodes[j].alive||supported[j])continue;
                    supported[j]=true;q.Enqueue(j);
                }
            }
        }

        /// <summary>Flood-fill connected alive components (optionally only unsupported).</summary>
        public List<List<int>> ConnectedComponents(bool onlyUnsupported,bool[] supported){
            var seen=new bool[nodes.Count];
            var result=new List<List<int>>();
            for(int i=0;i<nodes.Count;i++){
                if(!nodes[i].alive||seen[i])continue;
                if(onlyUnsupported&&supported!=null&&supported[i])continue;
                var comp=new List<int>();
                var q=new Queue<int>();q.Enqueue(i);seen[i]=true;
                while(q.Count>0){
                    int u=q.Dequeue();comp.Add(u);
                    var n=nodes[u];
                    for(int b=0;b<n.bonds.Count;b++){
                        var bond=bonds[n.bonds[b]];
                        if(!bond.Intact)continue;
                        int v=bond.a==u?bond.b:bond.a;
                        if(!nodes[v].alive||seen[v])continue;
                        if(onlyUnsupported&&supported!=null&&supported[v])continue;
                        seen[v]=true;q.Enqueue(v);
                    }
                }
                result.Add(comp);
            }
            return result;
        }
    }
}
