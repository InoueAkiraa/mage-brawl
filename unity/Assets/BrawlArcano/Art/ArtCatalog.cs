using System;
using UnityEngine;
namespace BrawlArcano.Art {
    [Serializable] public struct ModelEntry {public string key;public GameObject model;}
    [Serializable] public struct MaterialEntry {public string key;public Material material;}
    [Serializable] public struct AudioEntry {public string key;public AudioClip clip;}
    [Serializable] public struct ReflectionEntry {public string arena;public Cubemap cube;}
    [CreateAssetMenu(menuName="Brawl Arcano/Arte")]
    public sealed class ArtCatalog : ScriptableObject {
        public ModelEntry[] models;
        public MaterialEntry[] materials;
        public AudioEntry[] audio;
        public Font titleFont, bodyFont;
        public Sprite lifeRelic,manaRelic,spellSeal,astralCrest,grimoire,goldPlate,logo;
        public Mesh diskMesh;
        public Texture2D skyPanorama,skyDay,skyForest,skyNight,skyStorm,skyVolcano,skySanctuary,skyRuins;
        public Texture3D skyCloudVolume;
        public ReflectionEntry[] reflections;
        public Cubemap Reflection(string arena){if(reflections!=null)foreach(var r in reflections)if(r.arena==arena)return r.cube;return null;}
        public Texture2D Panorama(string arena)=>arena=="island"?skyPanorama:arena=="forest"?skyForest:arena=="sky"?skyRuins:arena=="glacier"?skyDay:arena=="traps"?skySanctuary:arena=="volcano"?skyVolcano:null;
        public GameObject Model(string key){
            if(models!=null)foreach(var a in models)if(a.key==key)return a.model;
            // Ashlar kits ship under Resources so damage_* resolves without a licensed ProjectBuilder rebuild.
            if(!string.IsNullOrEmpty(key)&&key.StartsWith("damage_",System.StringComparison.Ordinal)){
                var fromResources=Resources.Load<GameObject>("Destruction/DamageKits/"+key);
                if(fromResources)return fromResources;
            }
            return null;
        }
        public Material Material(string key){foreach(var a in materials)if(a.key==key)return a.material;return null;}
        public AudioClip Audio(string key){foreach(var a in audio)if(a.key==key)return a.clip;return null;}
        public GameObject InstantiateModel(string key,Transform parent)
        {
            var asset=Model(key);
            if(!asset)throw new InvalidOperationException("Asset não preparado: "+key);
            var model=Instantiate(asset,parent,false);model.name=key;
            foreach(var r in model.GetComponentsInChildren<Renderer>(true)){
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++){
                    if(!mats[i])continue;
                    var replacement=Material(mats[i].name.Replace(" (Instance)",""));
                    if(replacement)mats[i]=replacement;
                }
                r.sharedMaterials=mats;
            }
            return model;
        }
    }
}
