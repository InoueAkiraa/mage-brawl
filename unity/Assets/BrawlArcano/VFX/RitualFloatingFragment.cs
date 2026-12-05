using UnityEngine;
namespace BrawlArcano.VFX{
    public sealed class RitualFloatingFragment:MonoBehaviour{
        public float phase,height=2.5f,drift=.7f;
        Vector3 origin;float age;
        void Start(){origin=transform.localPosition;}
        void Update(){
            age+=Time.deltaTime;float rise=Mathf.SmoothStep(0,1,Mathf.Min(1,age*1.3f));
            transform.localPosition=origin+new Vector3(Mathf.Sin(age*.8f+phase)*drift, (height+.36f*Mathf.Sin(age*1.7f+phase))*rise, Mathf.Cos(age*.65f+phase)*drift)*rise;
            transform.Rotate(new Vector3(22+phase,39+phase*3,14)*Time.deltaTime,Space.Self);
        }
    }
}
