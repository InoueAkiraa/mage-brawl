using UnityEngine;
namespace BrawlArcano.World{
    public sealed class IdleOrbit:MonoBehaviour{
        public float degreesPerSecond=6;
        public float EventMultiplier{get;set;}=1;
        void Update()=>transform.Rotate(Vector3.up,degreesPerSecond*EventMultiplier*Time.deltaTime,Space.Self);
    }
}
