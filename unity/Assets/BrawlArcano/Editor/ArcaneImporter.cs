#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace BrawlArcano.EditorTools {
    public sealed class ArcaneImporter:AssetPostprocessor {
        const string Prefix="Assets/BrawlArcano/Generated/";
        bool Relevant=>assetPath.StartsWith(Prefix,System.StringComparison.Ordinal);
        void OnPreprocessTexture(){
            if(!Relevant)return;
            var t=(TextureImporter)assetImporter;
            bool ui=assetPath.Contains("/SpellArt/")||assetPath.Contains("/HudArt/")||assetPath.Contains("/Grimoire/")||assetPath.Contains("/Brand/");
            if(ui){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=2048;t.wrapMode=TextureWrapMode.Clamp;}
            else{
                t.textureType=assetPath.EndsWith("_normal.png")?TextureImporterType.NormalMap:TextureImporterType.Default;
                t.sRGBTexture=!assetPath.EndsWith("_normal.png")&&!assetPath.EndsWith("_roughness.png")&&!assetPath.EndsWith("_metallicsmooth.png")&&!assetPath.EndsWith("_occlusion.png");
                bool panorama=assetPath.Contains("/Textures/sky_");
                t.mipmapEnabled=true;t.maxTextureSize=panorama?2048:1024;t.wrapMode=panorama?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            }
            t.filterMode=FilterMode.Trilinear;t.textureCompression=TextureImporterCompression.Compressed;
        }
        void OnPreprocessModel(){
            if(!Relevant)return;var m=(ModelImporter)assetImporter;
            m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;
            m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            m.materialLocation=ModelImporterMaterialLocation.InPrefab;m.addCollider=false;m.isReadable=false;
            m.globalScale=1;m.useFileScale=true;m.bakeAxisConversion=true;
            m.importAnimation=false;m.animationType=assetPath.EndsWith("arcane_familiar.fbx")?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;
            m.optimizeGameObjects=false;
        }
        void OnPreprocessAudio(){
            if(!Relevant)return;var a=(AudioImporter)assetImporter;var s=a.defaultSampleSettings;
            s.loadType=AudioClipLoadType.DecompressOnLoad;s.compressionFormat=AudioCompressionFormat.Vorbis;s.quality=.80f;
            a.defaultSampleSettings=s;a.forceToMono=true;
        }
    }
}
#endif
