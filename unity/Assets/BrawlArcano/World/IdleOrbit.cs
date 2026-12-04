using UnityEngine;
namespace BrawlArcano.World{
    public sealed class IdleOrbit:MonoBehaviour{
        public float degreesPerSecond=6;
        void Update()=>transform.Rotate(Vector3.up,degreesPerSecond*Time.deltaTime,Space.Self);
    }
}
