using UnityEngine;
using BrawlArcano.Core;
namespace BrawlArcano.World {
    public sealed class FloorMover : MonoBehaviour {
        public FloorSpec floor;
        public Vector3 Delta {get;private set;}
        public void Sample(float clock){
            ArenaMath.Offset(floor,clock,out var x,out var z);
            var next=new Vector3(x,floor.y,z);
            Delta=next-transform.position;
            transform.position=next;
        }
    }
}
