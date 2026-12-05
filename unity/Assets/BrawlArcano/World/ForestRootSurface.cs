using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Low exposed woodland root. Its collider is the visible
    /// geometry; the underlying terrain authority owns damage and restoration.</summary>
    public sealed class ForestRootSurface:MonoBehaviour {
        public TerrainTile owner;
        public Mesh intact,fractured;
        public MeshFilter surface;
        public MeshCollider collision;
        public Renderer appearance;
        int previous=-1;
        void OnEnable(){previous=-1;Refresh();}
        void LateUpdate()=>Refresh();
        public void Refresh(){
            if(!owner||!surface||!collision||!appearance)return;
            int stage=owner.DamageStage;if(stage==previous)return;previous=stage;
            bool visible=stage<2;appearance.enabled=visible;collision.enabled=visible;
            if(visible){var m=stage==0?intact:fractured;surface.sharedMesh=m;collision.sharedMesh=null;collision.sharedMesh=m;}
        }
    }
}
