using UnityEngine;
namespace BrawlArcano.VFX {
    /// <summary>Presentation-only growth, lift and ballistic fragments. Do not use a
    /// Rigidbody or collider for cosmetically conjured ice, foam or dust.</summary>
    public sealed class FxPartMotion:MonoBehaviour {
        public Vector3 velocity,rotationRate;
        public float gravity,life=1f,grow=.20f,delay;
        public bool growFromBase,shrink=true;
        Vector3 pos,size;Quaternion initial;float age;
        void Start(){pos=transform.localPosition;size=transform.localScale;initial=transform.localRotation;if(grow>0)transform.localScale=size*.04f;}
        void Update(){
            age+=Time.deltaTime;float t=Mathf.Max(0,age-delay);
            float scale=grow<=0?1:Mathf.SmoothStep(.035f,1,Mathf.Clamp01(t/grow));
            if(shrink)scale*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(life*.72f,life,t));
            transform.localScale=size*Mathf.Max(.025f,scale);
            transform.localPosition=pos+velocity*t+Vector3.down*(gravity*t*t*.5f);
            if(growFromBase)transform.localPosition+=Vector3.down*(size.y*.16f*(1-scale));
            transform.localRotation=initial*Quaternion.Euler(rotationRate*t);
        }
    }
}
