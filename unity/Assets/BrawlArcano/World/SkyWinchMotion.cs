using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Visual mechanical linkage, driven by the canonical moving
    /// floor's actual offset, not an independent timer or new traversal rule.</summary>
    public sealed class SkyWinchMotion:MonoBehaviour {
        public StructureView owner;
        public FloorMover carrier;
        public TerrainTile anchor;
        public Transform wheel;
        public LineRenderer cable;
        public Quaternion rest;
        public Vector3 spinAxis=Vector3.forward;
        void LateUpdate()=>Refresh();
        public void Refresh(){
            if(!owner||!carrier||!wheel||!anchor||!cable)return;
            bool active=owner.DamageStage==0&&owner.IsAlive&&anchor.Alive&&anchor.gameObject.activeInHierarchy;
            cable.enabled=active;
            if(!active)return;
            var axis=new Vector3(carrier.floor.move.x,0,carrier.floor.move.z).normalized;
            var origin=new Vector3(carrier.floor.x,carrier.floor.y,carrier.floor.z);
            float offset=Vector3.Dot(carrier.transform.position-origin,axis);
            wheel.localRotation=rest*Quaternion.AngleAxis(offset*105f,spinAxis);
            var a=wheel.position-Vector3.up*.12f;var c=anchor.WorldCenter;
            var b=new Vector3(c.x,carrier.transform.position.y-1.28f,c.y);
            for(int i=0;i<cable.positionCount;i++){
                float t=i/(float)(cable.positionCount-1);
                cable.SetPosition(i,Vector3.Lerp(a,b,t)-Vector3.up*(Mathf.Sin(t*Mathf.PI)*1.24f));
            }
        }
    }
}
