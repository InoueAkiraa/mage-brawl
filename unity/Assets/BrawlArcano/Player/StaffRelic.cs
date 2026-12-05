using System.Linq;
using UnityEngine;
namespace BrawlArcano.Player {
    /// <summary>Presentation of the actual FBX artifact. The three named parts
    /// rotate around their exported pivots; color follows the accepted spell.</summary>
    public sealed class StaffRelic:MonoBehaviour {
        Transform core,orbitA,orbitB;
        Quaternion restCore,restA,restB;
        Renderer[] gems;
        MaterialPropertyBlock block;
        Color desired=new Color(.36f,.8f,.73f),current,castColor;
        float angle,pulse;
        public float Pulse=>pulse;
        public Color ElementColor=>current;
        public bool HasMechanism=>core&&orbitA&&orbitB;
        // The source FBX uses a world crystal slot for preview. Replace it
        // only for actual staffs; static arena relics keep their original teal.
        public static void UseElementalMaterial(GameObject model,Material material){
            if(!material)throw new System.InvalidOperationException("Missing StaffCrystal material");
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                var mats=r.sharedMaterials;bool changed=false;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i].name=="AstralCrystal"){mats[i]=material;changed=true;}
                if(changed)r.sharedMaterials=mats;
            }
        }
        void Awake(){
            var all=GetComponentsInChildren<Transform>(true);
            core=all.FirstOrDefault(x=>x.name=="StaffCore");
            orbitA=all.FirstOrDefault(x=>x.name=="StaffOrbitA");
            orbitB=all.FirstOrDefault(x=>x.name=="StaffOrbitB");
            if(core)restCore=core.localRotation;if(orbitA)restA=orbitA.localRotation;if(orbitB)restB=orbitB.localRotation;
            gems=GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterials.Any(m=>m&&m.name=="StaffCrystal")).ToArray();
            block=new MaterialPropertyBlock();current=desired;
        }
        public void Select(Color color){desired=color;}
        public void Cast(Color color){desired=color;current=color;castColor=color;pulse=1;}
        public void Sample(float dt){
            pulse=Mathf.MoveTowards(pulse,0,dt*2.9f);
            angle=Mathf.Repeat(angle+dt*(27+225*pulse),360);
            current=Color.Lerp(current,pulse>.04f?castColor:desired,1-Mathf.Exp(-dt*11));
            if(core)core.localRotation=restCore*Quaternion.Euler(0,angle*.72f,0);
            if(orbitA)orbitA.localRotation=restA*Quaternion.Euler(17,angle,0);
            if(orbitB)orbitB.localRotation=restB*Quaternion.Euler(-22,-angle*.69f,22);
            if(gems==null)return;
            foreach(var renderer in gems){
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i].name=="StaffCrystal"){
                    renderer.GetPropertyBlock(block,i);block.SetColor("_BaseColor",Color.Lerp(current,Color.white,.12f));
                    block.SetColor("_EmissionColor",current*(.16f+pulse*1.25f));renderer.SetPropertyBlock(block,i);
                }
            }
        }
        void LateUpdate(){Sample(Time.deltaTime);}
    }
}
