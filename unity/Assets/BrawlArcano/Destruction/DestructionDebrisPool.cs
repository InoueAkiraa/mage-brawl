using System.Collections.Generic;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>
    /// Shared pool for cosmetic debris chips/dust (not gameplay chunks).
    /// Avoids per-impact CreatePrimitive allocation storms.
    /// </summary>
    public static class DestructionDebrisPool {
        static readonly Stack<GameObject> chips=new Stack<GameObject>(64);
        static readonly Stack<GameObject> dust=new Stack<GameObject>(32);
        static Transform host;
        static int live;

        public static int LiveCount=>live;

        static Transform Host{
            get{
                if(host)return host;
                var go=new GameObject("DestructionDebrisPool");
                // EditMode tests hit Burst → Rent; DontDestroyOnLoad is invalid outside play mode.
                if(Application.isPlaying)Object.DontDestroyOnLoad(go);
                host=go.transform;
                return host;
            }
        }

        public static GameObject RentChip(){
            var go=chips.Count>0?chips.Pop():CreatePrimitive(PrimitiveType.Cube,"DebrisChip_FX");
            go.SetActive(true);
            live++;
            return go;
        }

        public static GameObject RentDust(){
            var go=dust.Count>0?dust.Pop():CreatePrimitive(PrimitiveType.Quad,"DustPuff_FX");
            go.SetActive(true);
            live++;
            return go;
        }

        public static void Return(GameObject go,bool isDust){
            if(!go)return;
            go.SetActive(false);
            go.transform.SetParent(Host,false);
            var rb=go.GetComponent<Rigidbody>();
            if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;rb.isKinematic=true;}
            if(isDust)dust.Push(go);else chips.Push(go);
            live=Mathf.Max(0,live-1);
        }

        public static void ScheduleReturn(GameObject go,bool isDust,float delay){
            if(!go)return;
            var marker=go.GetComponent<PooledDebrisLifetime>()??go.AddComponent<PooledDebrisLifetime>();
            marker.Begin(isDust,delay);
        }

        static GameObject CreatePrimitive(PrimitiveType type,string name){
            var go=GameObject.CreatePrimitive(type);
            var col=go.GetComponent<Collider>();
            if(col){
                if(Application.isPlaying)Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.name=name;
            go.transform.SetParent(Host,false);
            var rb=go.AddComponent<Rigidbody>();
            rb.mass=.02f;
            rb.linearDamping=1.2f;
            rb.isKinematic=true;
            return go;
        }

        sealed class PooledDebrisLifetime : MonoBehaviour {
            bool dust;
            float until;
            public void Begin(bool isDust,float delay){
                dust=isDust;
                until=Time.time+Mathf.Max(.05f,delay);
                enabled=true;
            }
            void Update(){
                if(Time.time<until)return;
                enabled=false;
                Return(gameObject,dust);
            }
        }
    }
}
