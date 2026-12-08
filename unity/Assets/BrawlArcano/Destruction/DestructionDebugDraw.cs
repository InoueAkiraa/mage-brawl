using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Scene debug overlays for Building Studio / lab (chunks, bonds, anchors, COM).</summary>
    [DisallowMultipleComponent]
    public sealed class DestructionDebugDraw : MonoBehaviour {
        public enum Mode{Off,Intact,ChunksColored,Bonds,Anchors,All}
        [SerializeField] Mode mode=Mode.All;
        [SerializeField] DestructibleBuilding building;
        static readonly Color[] LevelColors={
            new Color(.5f,.5f,.5f),
            new Color(.2f,.6f,1f),
            new Color(.3f,.9f,.4f),
            new Color(1f,.75f,.2f),
            new Color(1f,.35f,.9f)
        };

        public Mode DrawMode{get=>mode;set=>mode=value;}

        void Awake(){if(!building)building=GetComponent<DestructibleBuilding>();}

        void OnDrawGizmos(){
            if(mode==Mode.Off||!building||building.Graph==null)return;
            var g=building.Graph;
            var alive=building.AliveFlags;
            if(alive==null)return;
            for(int i=0;i<g.Nodes.Count;i++){
                var n=g.Nodes[i];
                if(i>=alive.Length||!alive[i])continue;
                if(mode==Mode.ChunksColored||mode==Mode.All){
                    Gizmos.color=LevelColors[Mathf.Clamp(n.level,0,4)];
                    Gizmos.DrawWireCube(n.center,Vector3.one*.22f);
                }
                if((mode==Mode.Anchors||mode==Mode.All)&&n.anchored){
                    Gizmos.color=Color.cyan;
                    Gizmos.DrawSphere(n.center,.1f);
                }
            }
            if(mode==Mode.Bonds||mode==Mode.All){
                for(int b=0;b<g.Bonds.Count;b++){
                    var bond=g.Bonds[b];
                    if(!bond.Intact){Gizmos.color=new Color(1f,.2f,.1f,.5f);}
                    else Gizmos.color=new Color(1f,.9f,.2f,.35f);
                    if(bond.a<0||bond.b<0||bond.a>=g.Nodes.Count||bond.b>=g.Nodes.Count)continue;
                    if(bond.a>=alive.Length||bond.b>=alive.Length||!alive[bond.a]||!alive[bond.b])continue;
                    Gizmos.DrawLine(g.Nodes[bond.a].center,g.Nodes[bond.b].center);
                }
            }
            // Approximate COM of alive structural mass
            if(mode==Mode.All){
                Vector3 com=Vector3.zero;float m=0f;
                for(int i=0;i<g.Nodes.Count;i++){
                    if(i>=alive.Length||!alive[i]||!g.Nodes[i].structural)continue;
                    com+=g.Nodes[i].center*g.Nodes[i].mass;m+=g.Nodes[i].mass;
                }
                if(m>0.01f){
                    Gizmos.color=Color.magenta;
                    Gizmos.DrawWireSphere(com/m,.18f);
                }
            }
        }
    }
}
