using UnityEngine;
namespace BrawlArcano.VFX{
    public sealed class FxSpin:MonoBehaviour{
        public Vector3 degrees=new Vector3(0,120,0);
        void Update(){transform.Rotate(degrees*Time.deltaTime,Space.Self);}
    }
}
