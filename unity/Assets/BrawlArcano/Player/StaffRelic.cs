using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace BrawlArcano.Player {
    /// <summary>Actual, named FBX pivots for the floating crystal, forged orbits,
    /// grip, sleeve and pendant. Accepted casts feed only the visual mechanism.</summary>
    public enum ArtifactPresentation { Classic, Modern, Emitter, Blade }
    public sealed class StaffRelic:MonoBehaviour {
        Transform core,orbitA,orbitB,pendant,palm,sleeve,thumb;
        Transform[] digits;
        readonly Dictionary<Transform,Quaternion> rest=new Dictionary<Transform,Quaternion>();
        readonly List<(Renderer renderer,int slot,Vector3 center,Vector3 invSize)> gems=new List<(Renderer,int,Vector3,Vector3)>();
        Vector3 coreRest,coreScale;Light glow;
        MaterialPropertyBlock block;
        Color desired=new Color(.36f,.8f,.73f),current,castColor;
        float angle,pulse,clock,grip;
        Vector2 pendantMotion;
        public float Pulse=>pulse;
        public Transform CrystalPivot=>core;
        public string FestivalArtifact{get;private set;}="";
        public ArtifactPresentation Presentation{get;private set;}
        // Null for a regular sceptre, festival objects or a light shard.
        // Visualization only; gameplay origin is still the actor authority.
        public Transform OpticalEmitterAnchor{get;private set;}
        public void SetFestivalArtifact(string name,ArtifactPresentation presentation=ArtifactPresentation.Classic,Transform opticalEmitterAnchor=null){
            FestivalArtifact=name??"";Presentation=presentation;
            OpticalEmitterAnchor=FestivalArtifact!=""&&presentation==ArtifactPresentation.Emitter?opticalEmitterAnchor:null;
        }
        public float GripWeight=>grip;
        public Color ElementColor=>current;
        public bool HasMechanism=>core&&orbitA&&orbitB&&pendant;
        public bool HasGrip=>palm&&sleeve&&thumb&&digits!=null&&digits.All(d=>d);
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
            Transform Find(string n)=>all.FirstOrDefault(x=>x.name==n);
            core=Find("StaffCore");orbitA=Find("StaffOrbitA");orbitB=Find("StaffOrbitB");pendant=Find("StaffPendant");
            palm=Find("StaffGripPalm");sleeve=Find("StaffSleeve");thumb=Find("StaffThumb");
            digits=new[]{Find("StaffFinger0"),Find("StaffFinger1"),Find("StaffFinger2")};
            foreach(var t in new[]{core,orbitA,orbitB,pendant,palm,sleeve,thumb}.Concat(digits))if(t)rest[t]=t.localRotation;
            if(core){coreRest=core.localPosition;coreScale=core.localScale;}
            foreach(var r in GetComponentsInChildren<Renderer>(true)){
                var mats=r.sharedMaterials;var b=r.localBounds;var s=b.size;var inv=new Vector3(1/Mathf.Max(.0001f,s.x),1/Mathf.Max(.0001f,s.y),1/Mathf.Max(.0001f,s.z));
                for(int i=0;i<mats.Length;i++)if(mats[i]&&mats[i].name=="StaffCrystal")gems.Add((r,i,b.center,inv));
            }
            block=new MaterialPropertyBlock();current=desired;
        }
        public void SetViewModel(int layer){
            if(!core||glow)return;
            var g=new GameObject("Crystal • local reflected light");g.layer=layer;g.transform.SetParent(core,false);g.transform.localPosition=Vector3.zero;
            glow=g.AddComponent<Light>();glow.type=LightType.Point;glow.shadows=LightShadows.None;
            glow.range=1.05f;glow.intensity=.33f;glow.color=current;glow.cullingMask=1<<layer;
        }
        public void Select(Color color){desired=color;}
        public void Cast(Color color){desired=color;current=color;castColor=color;pulse=1;}
        Quaternion Pose(Transform t,Vector3 euler)=>rest[t]*Quaternion.Euler(euler);
        public void ResetGrip(){
            grip=0;pendantMotion=Vector2.zero;pulse=0;
            foreach(var t in new[]{palm,sleeve,thumb,pendant}.Concat(digits??System.Array.Empty<Transform>()))if(t&&rest.ContainsKey(t))t.localRotation=rest[t];
        }
        public void PresentGrip(float squeeze,Vector2 swing,float dt){
            if(!HasGrip||dt<=0)return;
            grip=Mathf.Lerp(grip,Mathf.Clamp01(squeeze),1-Mathf.Exp(-29*dt));
            pendantMotion=Vector2.Lerp(pendantMotion,swing,1-Mathf.Exp(-14*dt));
            // Parent-space rotation about the shaft axis, regardless of the
            // source FBX bone/mesh axis. Small excursions keep contact with the grip.
            var shaft=(core.position-palm.position).normalized;
            for(int i=0;i<digits.Length;i++){
                var digit=digits[i];var axis=digit.parent.InverseTransformDirection(shaft);
                digit.localRotation=Quaternion.AngleAxis(grip*(2.0f+i*.6f),axis)*rest[digit];
            }
            var thumbAxis=thumb.parent.InverseTransformDirection(shaft);
            thumb.localRotation=Quaternion.AngleAxis(-grip*2.5f,thumbAxis)*rest[thumb];
            sleeve.localRotation=Pose(sleeve,new Vector3(pendantMotion.x*.035f,pendantMotion.y*.025f,grip*.8f));
        }
        public void Sample(float dt){
            if(!(dt>0))return;clock+=dt;
            pulse=Mathf.MoveTowards(pulse,0,dt*2.9f);
            angle=Mathf.Repeat(angle+dt*(23+255*pulse),360);
            current=Color.Lerp(current,pulse>.04f?castColor:desired,1-Mathf.Exp(-dt*13));
            if(core){
                core.localRotation=Pose(core,new Vector3(2.5f*Mathf.Sin(clock*2.1f),angle*.72f,3+2*Mathf.Cos(clock*1.5f)));
                // Compact optical suspension, never leaving the metal aperture.
                core.localPosition=coreRest+Vector3.up*(Mathf.Sin(clock*2.65f)*.0045f+pulse*.007f);
                core.localScale=coreScale*(1+pulse*.027f);
            }
            if(orbitA)orbitA.localRotation=Pose(orbitA,new Vector3(17+10*pulse,angle,0));
            if(orbitB)orbitB.localRotation=Pose(orbitB,new Vector3(-22,-angle*.69f,22+pulse*17));
            if(pendant)pendant.localRotation=Pose(pendant,new Vector3(pendantMotion.x+Mathf.Sin(clock*4.6f)*2+pulse*14,0,pendantMotion.y+Mathf.Sin(clock*5.5f)*3));
            if(glow){glow.color=current;glow.intensity=.35f+pulse*1.75f;glow.range=1.05f+pulse*.38f;}
            foreach(var e in gems)if(e.renderer){
                e.renderer.GetPropertyBlock(block,e.slot);
                block.SetColor("_BaseColor",Color.Lerp(current,Color.white,.055f));
                block.SetColor("_EmissionColor",current*(.09f+pulse*1.10f));
                block.SetFloat("_Pulse",pulse);block.SetVector("_GemCenter",e.center);block.SetVector("_GemInvSize",e.invSize);
                e.renderer.SetPropertyBlock(block,e.slot);
            }
        }
        void LateUpdate(){Sample(Time.deltaTime);}
    }
}
