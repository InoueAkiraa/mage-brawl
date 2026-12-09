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
            /// <summary>0 intact shell, 1 module, 2 large fragment, 3 physical shard, 4 cosmetic.</summary>
            public int level=3;
            public float strength=1f;
            /// <summary>Strength at bind — authoritative softener scales multiply this, not residual.</summary>
            public float originalStrength=1f;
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

        public int AddNode(string id,Vector3 center,float strength,float mass,bool structural,bool anchored,int level=3){
            int i=nodes.Count;
            float s=Mathf.Max(.08f,strength);
            var n=new Node{id=id,index=i,center=center,strength=s,originalStrength=s,mass=mass,structural=structural,anchored=anchored,level=Mathf.Clamp(level,0,4)};
            nodes.Add(n);byId[id]=i;return i;
        }

        public void AddBond(string a,string b,float strength,float area){
            if(!byId.TryGetValue(a,out int ia)||!byId.TryGetValue(b,out int ib)||ia==ib)return;
            // Skip duplicate undirected edges.
            for(int k=0;k<nodes[ia].bonds.Count;k++){
                var existing=bonds[nodes[ia].bonds[k]];
                if((existing.a==ia&&existing.b==ib)||(existing.a==ib&&existing.b==ia))return;
            }
            int bi=bonds.Count;
            bonds.Add(new Bond{a=ia,b=ib,strength=Mathf.Max(.05f,strength),area=Mathf.Max(.01f,area)});
            nodes[ia].bonds.Add(bi);nodes[ib].bonds.Add(bi);
        }

        public int Degree(int index){
            if(index<0||index>=nodes.Count)return 0;
            return nodes[index].bonds.Count;
        }

        public bool TryGet(string id,out Node node){
            if(byId.TryGetValue(id,out int i)){node=nodes[i];return true;}
            node=null;return false;
        }

        public void Kill(int index){
            if(index<0||index>=nodes.Count)return;
            nodes[index].alive=false;
        }

        public void Revive(int index){
            if(index<0||index>=nodes.Count)return;
            nodes[index].alive=true;
        }

        public void DamageBond(int bondIndex,float amount){
            if(bondIndex<0||bondIndex>=bonds.Count)return;
            bonds[bondIndex].damage+=amount;
        }

        /// <summary>Sever undirected bond by chunk ids (server bondEdgeKey "a|b" with a&lt;b).</summary>
        public bool SeverBondByIds(string a,string b){
            if(string.IsNullOrEmpty(a)||string.IsNullOrEmpty(b)||!byId.TryGetValue(a,out int ia)||!byId.TryGetValue(b,out int ib)||ia==ib)
                return false;
            for(int k=0;k<nodes[ia].bonds.Count;k++){
                int bi=nodes[ia].bonds[k];
                var bond=bonds[bi];
                if((bond.a==ia&&bond.b==ib)||(bond.a==ib&&bond.b==ia)){
                    bond.damage=Mathf.Max(bond.damage,bond.strength);
                    return true;
                }
            }
            return false;
        }

        public void ResetBondDamage(){
            for(int i=0;i<bonds.Count;i++)bonds[i].damage=0f;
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

        /// <summary>
        /// Approximate vertical load + overhang torque. Marks overloaded bonds by adding damage.
        /// Not FEM — gameplay-grade: tiny residual supports under heavy mass will fail.
        /// </summary>
        public int ApplyApproximateLoad(float gravity=9.81f,float torqueFailFactor=.55f){
            int broken=0;
            // O(bonds): carried ≈ upper mass + immediate higher neighbors (no full path flood).
            for(int bi=0;bi<bonds.Count;bi++){
                var bond=bonds[bi];
                if(!bond.Intact)continue;
                var na=nodes[bond.a];var nb=nodes[bond.b];
                if(!na.alive||!nb.alive)continue;
                Node lower=na.center.y<=nb.center.y?na:nb;
                Node upper=na.center.y<=nb.center.y?nb:na;
                float carried=upper.mass;
                for(int b=0;b<upper.bonds.Count;b++){
                    var ub=bonds[upper.bonds[b]];
                    if(!ub.Intact)continue;
                    int v=ub.a==upper.index?ub.b:ub.a;
                    if(nodes[v].alive&&nodes[v].center.y>upper.center.y)carried+=nodes[v].mass*.5f;
                }
                float compression=carried*gravity;
                float capacity=bond.strength*Mathf.Max(.05f,bond.area)*2200f;
                float lateral=Mathf.Abs(upper.center.x-lower.center.x)+Mathf.Abs(upper.center.z-lower.center.z);
                float torque=carried*gravity*lateral;
                float torqueCap=capacity*torqueFailFactor*Mathf.Max(.2f,bond.area);
                if(compression>capacity*4f||torque>torqueCap*3f){
                    bond.damage=bond.strength+1f;
                    broken++;
                }
            }
            return broken;
        }
    }
}
