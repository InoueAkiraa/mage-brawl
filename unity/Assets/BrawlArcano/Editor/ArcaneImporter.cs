#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace BrawlArcano.EditorTools {
    public sealed class ArcaneImporter:AssetPostprocessor {
        const string Prefix="Assets/BrawlArcano/Generated/";
        public override uint GetVersion()=>6;
        bool Relevant=>assetPath.StartsWith(Prefix,System.StringComparison.Ordinal);
        void OnPreprocessTexture(){
            if(!Relevant)return;
            var t=(TextureImporter)assetImporter;
            bool ui=assetPath.Contains("/SpellArt/")||assetPath.Contains("/HudArt/")||assetPath.Contains("/Grimoire/")||assetPath.Contains("/Brand/");
            if(ui){t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=2048;t.wrapMode=TextureWrapMode.Clamp;}
            else{
                t.textureType=assetPath.EndsWith("_normal.png")?TextureImporterType.NormalMap:TextureImporterType.Default;
                t.sRGBTexture=!assetPath.EndsWith("_normal.png")&&!assetPath.EndsWith("_roughness.png")&&!assetPath.EndsWith("_metallicsmooth.png")&&!assetPath.EndsWith("_occlusion.png")&&!assetPath.EndsWith("_flow_field.png");
                // Sky-prefixed material maps are tileable surfaces, not
                // panoramas. Clamping those caused smeared vertical stripes.
                bool surface=assetPath.EndsWith("_albedo.png")||assetPath.EndsWith("_normal.png")||assetPath.EndsWith("_roughness.png")||
                    assetPath.EndsWith("_metallicsmooth.png")||assetPath.EndsWith("_occlusion.png")||assetPath.EndsWith("_flow_field.png");
                bool panorama=assetPath.Contains("/Textures/sky_")&&!surface;
                t.mipmapEnabled=!panorama;t.maxTextureSize=panorama?2048:1024;t.wrapMode=TextureWrapMode.Repeat;
                if(panorama){
                    // Longitude is periodic; latitude must clamp at the poles.
                    // Equirectangular mip derivatives across U=0/1 otherwise
                    // produce a thin vertical discontinuity on the visible sky.
                    t.wrapModeU=TextureWrapMode.Repeat;t.wrapModeV=TextureWrapMode.Clamp;
                }
            }
            t.filterMode=FilterMode.Trilinear;t.textureCompression=TextureImporterCompression.Compressed;
            if(assetPath.EndsWith("sky_cloud_density_atlas.png")){
                t.sRGBTexture=false;t.mipmapEnabled=false;t.maxTextureSize=512; t.textureCompression=TextureImporterCompression.Uncompressed;
            }
        }
        void OnPreprocessModel(){
            if(!Relevant)return;var m=(ModelImporter)assetImporter;
            m.importNormals=ModelImporterNormals.Import;m.importTangents=ModelImporterTangents.CalculateMikk;
            m.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            m.materialLocation=ModelImporterMaterialLocation.InPrefab;m.addCollider=false;m.isReadable=false;
            m.globalScale=1;m.useFileScale=true;m.bakeAxisConversion=true;
            m.importAnimation=false;m.animationType=(assetPath.EndsWith("arcane_familiar.fbx")||assetPath.EndsWith("hero_mineral_familiar.fbx"))?ModelImporterAnimationType.Generic:ModelImporterAnimationType.None;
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
