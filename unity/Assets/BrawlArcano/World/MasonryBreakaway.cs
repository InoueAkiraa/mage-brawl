using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.World {
    /// <summary>
    /// Concept-led masonry breakaway: when a staged layer is lost, clone its
    /// surviving mesh pieces and fling them as short-lived cosmetic debris.
    /// Matches the Citadel construction sheet language (chips → missing blocks → stump)
    /// without paid fracture middleware. Debris never collides with gameplay.
    /// </summary>
    public static class MasonryBreakaway {
        const int MaxActive=72;
        const int MaxPerBurst=14;
        static readonly List<GameObject> live=new List<GameObject>(MaxActive);

        public static void Purge(){
            live.RemoveAll(g=>!g);
            foreach(var g in live)if(g)Object.Destroy(g);
            live.Clear();
        }

        public static void DetachLayers(Transform root,IEnumerable<Transform> layers,Vector3 outwardHint,Color tint){
            if(!root)return;
            live.RemoveAll(g=>!g);
            int budget=MaxPerBurst;
            foreach(var layer in layers){
                if(!layer||!layer.gameObject.activeInHierarchy)continue;
                foreach(var filter in layer.GetComponentsInChildren<MeshFilter>()){
                    if(budget<=0||live.Count>=MaxActive)return;
                    if(!filter||!filter.sharedMesh||filter.sharedMesh.vertexCount<3)continue;
                    var src=filter.GetComponent<MeshRenderer>();
                    if(!src||!src.enabled||!src.gameObject.activeInHierarchy)continue;
                    SpawnPiece(filter,src,root.position,outwardHint,tint);
                    budget--;
                }
            }
        }

        static void SpawnPiece(MeshFilter filter,MeshRenderer src,Vector3 structureOrigin,Vector3 outwardHint,Color tint){
            var g=new GameObject("Masonry debris");
            g.transform.SetPositionAndRotation(filter.transform.position,filter.transform.rotation);
            g.transform.localScale=filter.transform.lossyScale;
            var mf=g.AddComponent<MeshFilter>();mf.sharedMesh=filter.sharedMesh;
            var mr=g.AddComponent<MeshRenderer>();
            mr.sharedMaterials=src.sharedMaterials;
            mr.shadowCastingMode=ShadowCastingMode.Off;
            if(tint.a>0){
                var block=new MaterialPropertyBlock();
                for(int i=0;i<mr.sharedMaterials.Length;i++){
                    var mat=mr.sharedMaterials[i];
                    if(!mat||!mat.HasProperty("_BaseColor"))continue;
                    mr.GetPropertyBlock(block,i);
                    block.SetColor("_BaseColor",Color.Lerp(mat.GetColor("_BaseColor"),tint,.22f));
                    mr.SetPropertyBlock(block,i);
                }
            }
            var body=g.AddComponent<Rigidbody>();
            body.mass=Mathf.Clamp(filter.sharedMesh.bounds.size.magnitude*.18f,.18f,.9f);
            body.interpolation=RigidbodyInterpolation.Interpolate;
            Vector3 away=(filter.transform.position-structureOrigin);
            if(away.sqrMagnitude<.04f)away=outwardHint.sqrMagnitude>.01f?outwardHint:Random.onUnitSphere;
            away.y=Mathf.Abs(away.y)*.35f;away.Normalize();
            body.AddForce((away+Vector3.up*Random.Range(.55f,1.15f))*Random.Range(3.2f,6.4f),ForceMode.Impulse);
            body.AddTorque(Random.onUnitSphere*Random.Range(1.4f,3.6f),ForceMode.Impulse);
            live.Add(g);
            Object.Destroy(g,Random.Range(2.4f,3.6f));
        }

        public static IEnumerable<Transform> LostLayers(StructureView st,int previous,int next){
            if(!st||!st.HasStages)yield break;
            if(previous==0&&next>=1&&st.top)yield return st.top;
            if(previous<=1&&next>=2&&st.middle)yield return st.middle;
            if(previous<=2&&next>=3&&st.lower)yield return st.lower;
        }
    }
}
