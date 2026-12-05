using UnityEngine;
namespace BrawlArcano.World {
    /// <summary>Slow scenic wind. Never participates in collision or authority.</summary>
    public sealed class SkyCloudDrift : MonoBehaviour {
        public float phase,amplitude=1.8f,speed=.042f;
        Vector3 origin;
        void Awake(){origin=transform.localPosition;}
        void LateUpdate(){
            float t=Time.time*speed+phase;
            transform.localPosition=origin+new Vector3(Mathf.Sin(t)*amplitude,.25f*Mathf.Sin(t*.72f),Mathf.Cos(t*.83f)*amplitude*.52f);
        }
    }
}
