#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Gameplay;
using BrawlArcano.Player;
using BrawlArcano.UI;
using BrawlArcano.VFX;
using BrawlArcano.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace BrawlArcano.EditorTools {
    /// <summary>Repeatable native scene/prefab authoring, callable in batch mode or the editor.</summary>
    public static class ProjectBuilder {
        public const string Root="Assets/BrawlArcano/";
        public const string Generated=Root+"Generated/";
        public const string Baked=Root+"Baked/";
        public const string ScenePath=Baked+"Scenes/Training.unity";
        static T Load<T>(string path) where T:Object{
            var a=AssetDatabase.LoadAssetAtPath<T>(path);
            if(!a)throw new FileNotFoundException("Missing Unity asset: "+path);return a;
        }
        static void Folder(string path){if(!Directory.Exists(path))Directory.CreateDirectory(path);}
        static T Asset<T>(string path) where T:ScriptableObject{
            var existing=AssetDatabase.LoadAssetAtPath<T>(path);if(existing)return existing;
            var value=ScriptableObject.CreateInstance<T>();AssetDatabase.CreateAsset(value,path);return value;
        }
        static Material MaterialAsset(string key,string shaderName){
            string path=Baked+"Materials/"+key+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);var shader=Shader.Find(shaderName);
            if(!shader)throw new InvalidOperationException("Shader not found: "+shaderName);
            if(!m){m=new Material(shader);m.name=key;AssetDatabase.CreateAsset(m,path);}else m.shader=shader;
            return m;
        }
        static Color C(string html)=>ArenaFactory.Parse(html,Color.white);
        static void ConfigureUrp(){
            var renderer=Asset<UniversalRendererData>(Baked+"Settings/ArcaneRenderer.asset");
            renderer.renderingMode=RenderingMode.Forward;
            renderer.postProcessData=Load<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            ResourceReloader.ReloadAllNullIn(renderer,"Packages/com.unity.render-pipelines.universal");
            var grain=MaterialAsset("PigmentFinish","Hidden/BrawlArcano/PigmentFinish");
            FinalPigmentFeature Finish(UniversalRendererData target){
                var stale=target.rendererFeatures.Where(x=>x.name=="Permanent pigment finish"&&!(x is FinalPigmentFeature)).ToArray();
                foreach(var old in stale){target.rendererFeatures.Remove(old);Object.DestroyImmediate(old,true);}
                var f=target.rendererFeatures.OfType<FinalPigmentFeature>().FirstOrDefault(x=>x.name=="Permanent pigment finish");
                if(!f){f=ScriptableObject.CreateInstance<FinalPigmentFeature>();f.name="Permanent pigment finish";AssetDatabase.AddObjectToAsset(f,target);target.rendererFeatures.Add(f);}
                f.passMaterial=grain;f.injectionPoint=FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
                f.fetchColorBuffer=true;f.requirements=ScriptableRenderPassInput.None;f.SetActive(true);EditorUtility.SetDirty(f);
                return f;
            }
            var feature=Finish(renderer);
            // Native URP SSAO, reconstructed from depth rather than requiring
            // every original VFX/foliage shader to have a DepthNormals pass.
            var ao=renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
            if(!ao){ao=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();ao.name="World contact shadows";
                AssetDatabase.AddObjectToAsset(ao,renderer);renderer.rendererFeatures.Insert(0,ao);}
            var aoData=new SerializedObject(ao);var aoSettings=aoData.FindProperty("m_Settings");
            if(aoSettings==null)throw new InvalidOperationException("Pinned URP SSAO settings missing");
            aoSettings.FindPropertyRelative("Downsample").boolValue=true;
            aoSettings.FindPropertyRelative("AfterOpaque").boolValue=false;
            aoSettings.FindPropertyRelative("Source").enumValueIndex=0;
            aoSettings.FindPropertyRelative("NormalSamples").enumValueIndex=1;
            aoSettings.FindPropertyRelative("AOMethod").enumValueIndex=1;
            aoSettings.FindPropertyRelative("Intensity").floatValue=1.35f;
            aoSettings.FindPropertyRelative("DirectLightingStrength").floatValue=.28f;
            aoSettings.FindPropertyRelative("Radius").floatValue=.38f;
            aoSettings.FindPropertyRelative("Samples").enumValueIndex=2;
            aoSettings.FindPropertyRelative("BlurQuality").enumValueIndex=0;
            aoSettings.FindPropertyRelative("Falloff").floatValue=48;
            aoSettings.FindPropertyRelative("SampleCount").intValue=-1;
            aoData.ApplyModifiedPropertiesWithoutUndo();ao.SetActive(true);EditorUtility.SetDirty(ao);
            var veil=renderer.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(x=>x.name=="Biome aerial perspective");
            if(!veil){veil=ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();veil.name="Biome aerial perspective";
                AssetDatabase.AddObjectToAsset(veil,renderer);renderer.rendererFeatures.Insert(0,veil);}
            veil.passMaterial=MaterialAsset("AtmosphericVeil","Hidden/BrawlArcano/AtmosphericVeil");
            veil.injectionPoint=FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents;
            veil.fetchColorBuffer=true;veil.requirements=ScriptableRenderPassInput.Depth;veil.SetActive(true);EditorUtility.SetDirty(veil);
            // URP needs the sub-asset local ID table when reloading a renderer asset.
            void FeatureIds(UniversalRendererData target){
                var serialized=new SerializedObject(target);var map=serialized.FindProperty("m_RendererFeatureMap");
                if(map!=null){
                    map.arraySize=target.rendererFeatures.Count;
                    for(int i=0;i<target.rendererFeatures.Count;i++){
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(target.rendererFeatures[i],out string _,out long id);
                        map.GetArrayElementAtIndex(i).longValue=id;
                    }
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                target.SetDirty();EditorUtility.SetDirty(target);
            }
            FeatureIds(renderer);
            string path=Baked+"Settings/ArcaneURP.asset";var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if(!urp){urp=UniversalRenderPipelineAsset.Create(renderer);urp.name="ArcaneURP";AssetDatabase.CreateAsset(urp,path);}
            var viewRenderer=Asset<UniversalRendererData>(Baked+"Settings/ArcaneViewmodelRenderer.asset");
            viewRenderer.renderingMode=RenderingMode.Forward;
            viewRenderer.postProcessData=Load<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            ResourceReloader.ReloadAllNullIn(viewRenderer,"Packages/com.unity.render-pipelines.universal");
            // Only the resolving camera applies color, SMAA and the pigment
            // finish to the complete composited scene. World SSAO/haze remain base-only.
            Finish(viewRenderer);FeatureIds(viewRenderer);
            var cameraRenderers=new SerializedObject(urp);var rendererList=cameraRenderers.FindProperty("m_RendererDataList");
            rendererList.arraySize=2;rendererList.GetArrayElementAtIndex(0).objectReferenceValue=renderer;
            rendererList.GetArrayElementAtIndex(1).objectReferenceValue=viewRenderer;
            cameraRenderers.FindProperty("m_DefaultRendererIndex").intValue=0;cameraRenderers.ApplyModifiedPropertiesWithoutUndo();
            urp.msaaSampleCount=2;urp.shadowDistance=64;urp.shadowCascadeCount=3;urp.cascade3Split=new Vector2(.16f,.43f);
            urp.mainLightShadowmapResolution=2048;urp.shadowDepthBias=.55f;urp.shadowNormalBias=.55f;urp.cascadeBorder=.16f;
            urp.supportsCameraDepthTexture=true;urp.maxAdditionalLightsCount=8;urp.renderScale=1;urp.supportsHDR=true;
            var urpData=new SerializedObject(urp);
            urpData.FindProperty("m_SoftShadowsSupported").boolValue=true;
            urpData.FindProperty("m_SoftShadowQuality").enumValueIndex=(int)SoftShadowQuality.Low;
            urpData.ApplyModifiedPropertiesWithoutUndo();
            // Build each quality asset once; never mutate a shared URP asset
            // while playing. The resolving viewmodel/pigment renderer is shared
            // on purpose and the renderer indices remain 0/1 in every tier.
            void Tier(string suffix,float scale,int msaa,int shadows,int cascades,float distance,int lights,bool contactShadows){
                var world=Asset<UniversalRendererData>(Baked+"Settings/ArcaneRenderer"+suffix+".asset");
                world.renderingMode=RenderingMode.Forward;
                world.postProcessData=renderer.postProcessData;
                ResourceReloader.ReloadAllNullIn(world,"Packages/com.unity.render-pipelines.universal");
                Finish(world);
                var atmosphere=world.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(x=>x.name=="Biome aerial perspective");
                if(!atmosphere){atmosphere=ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();atmosphere.name=veil.name;
                    AssetDatabase.AddObjectToAsset(atmosphere,world);world.rendererFeatures.Insert(0,atmosphere);}
                EditorUtility.CopySerialized(veil,atmosphere);atmosphere.SetActive(true);EditorUtility.SetDirty(atmosphere);
                var contact=world.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault();
                if(!contact){contact=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();contact.name=ao.name;
                    AssetDatabase.AddObjectToAsset(contact,world);world.rendererFeatures.Insert(1,contact);}
                EditorUtility.CopySerialized(ao,contact);contact.SetActive(contactShadows);EditorUtility.SetDirty(contact);
                FeatureIds(world);
                var assetPath=Baked+"Settings/ArcaneURP"+suffix+".asset";
                var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
                if(!asset){asset=UniversalRenderPipelineAsset.Create(world);asset.name="Arcane "+suffix;AssetDatabase.CreateAsset(asset,assetPath);}
                var data=new SerializedObject(asset);
                var list=data.FindProperty("m_RendererDataList");list.arraySize=2;list.GetArrayElementAtIndex(0).objectReferenceValue=world;
                list.GetArrayElementAtIndex(1).objectReferenceValue=viewRenderer;
                data.FindProperty("m_DefaultRendererIndex").intValue=0;
                data.FindProperty("m_SoftShadowsSupported").boolValue=contactShadows;
                data.FindProperty("m_SoftShadowQuality").enumValueIndex=(int)SoftShadowQuality.Low;
                data.ApplyModifiedPropertiesWithoutUndo();
                asset.renderScale=scale;asset.msaaSampleCount=msaa;asset.shadowDistance=distance;asset.shadowCascadeCount=cascades;
                if(cascades==2)asset.cascade2Split=.30f;
                asset.mainLightShadowmapResolution=shadows;asset.maxAdditionalLightsCount=lights;
                asset.shadowDepthBias=urp.shadowDepthBias;asset.shadowNormalBias=urp.shadowNormalBias;
                asset.supportsCameraDepthTexture=true;asset.supportsHDR=true;asset.useSRPBatcher=true;
                EditorUtility.SetDirty(asset);
            }
            Tier("Potato",.65f,1,512,1,24,2,false);
            Tier("Medium",.83f,2,1024,2,44,4,true);
            GraphicsSettings.defaultRenderPipeline=urp;
            // Unity's URP build-time stripping enumerates configured quality-level
            // pipelines; keep variants for the two alternate renderers in players.
            var qualityProject=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset").FirstOrDefault();
            if(qualityProject){
                var qualityData=new SerializedObject(qualityProject);
                var levels=qualityData.FindProperty("m_QualitySettings");
                var potato=Load<UniversalRenderPipelineAsset>(Baked+"Settings/ArcaneURPPotato.asset");
                var medium=Load<UniversalRenderPipelineAsset>(Baked+"Settings/ArcaneURPMedium.asset");
                for(int i=0;i<levels.arraySize;i++)
                    levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue=i<2?potato:i<4?medium:urp;
                qualityData.ApplyModifiedPropertiesWithoutUndo();
            }
            QualitySettings.renderPipeline=urp;EditorUtility.SetDirty(urp);
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.productName="Brawl Arcano — Unity Foundation";PlayerSettings.companyName="Brawl Arcano";
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.runInBackground=true;
            // Input System setup can require an editor restart. Never hide the need for that restart.
            var ps=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if(ps){
                var p=new SerializedObject(ps);var input=p.FindProperty("activeInputHandler");
                if(input!=null&&input.intValue!=1){input.intValue=1;p.ApplyModifiedPropertiesWithoutUndo();Debug.LogWarning("Input System enabled; restart the Editor before Play if prompted.");}
            }
        }
        static Mesh Disk(){
            const int n=48;
            var verts=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();
            // Separate cap and side vertices for correct normals and UV seams.
            void V(Vector3 p,Vector2 t){verts.Add(p);uv.Add(t);}
            for(int cap=0;cap<2;cap++){
                int offset=verts.Count;float y=cap==0?0:-1;
                V(new Vector3(0,y,0),new Vector2(.5f,.5f));
                for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n;V(new Vector3(Mathf.Cos(a),y,Mathf.Sin(a)),new Vector2(Mathf.Cos(a)*.5f+.5f,Mathf.Sin(a)*.5f+.5f));}
                for(int i=0;i<n;i++){int a=offset+i+1,b=offset+(i+1)%n+1;
                    if(cap==0){tris.Add(offset);tris.Add(b);tris.Add(a);}else{tris.Add(offset);tris.Add(a);tris.Add(b);}
                }
            }
            for(int i=0;i<n;i++){
                float a=i*Mathf.PI*2/n,b=(i+1)*Mathf.PI*2/n;
                var p=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var q=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                int k=verts.Count;V(p,new Vector2(i/(float)n,1));V(q,new Vector2((i+1)/(float)n,1));
                V(p+Vector3.down,new Vector2(i/(float)n,0));V(q+Vector3.down,new Vector2((i+1)/(float)n,0));
                tris.Add(k);tris.Add(k+1);tris.Add(k+2);tris.Add(k+1);tris.Add(k+3);tris.Add(k+2);
            }
            var path=Baked+"Art/CollisionDisk.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!mesh){mesh=new Mesh{name="48-sided radius-one disk"};AssetDatabase.CreateAsset(mesh,path);}
            mesh.Clear();mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);return mesh;
        }
        // Cubes use the exact authored panorama and longitude of the map,
        // prefiltered by Unity's specular importer. No runtime GI bake, extra
        // downloads or frame-by-frame reflection renders for a destructible scene.
        static ReflectionEntry[] BuildReflections(ArtCatalog art){
            var result=new List<ReflectionEntry>();
            foreach(var id in new[]{"island","forest","sky","glacier","volcano","traps"}){
                var look=BiomeLook.For(id);
                string source=AssetDatabase.GetAssetPath(art.Panorama(id));
                string path=Baked+"Settings/Reflections/"+id+".png";
                const int w=512,h=256;
                var src=new Texture2D(2,2,TextureFormat.RGBA32,false);
                var image=new Texture2D(w,h,TextureFormat.RGBA32,false);
                try{
                    if(!ImageConversion.LoadImage(src,File.ReadAllBytes(source)))throw new InvalidDataException("Unreadable sky: "+source);
                    var pixels=new Color32[w*h];
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                        float u=Mathf.Repeat((x+.5f)/w+look.PanoramaRotation/360f,1);
                        var c=src.GetPixelBilinear(u,(y+.5f)/h);
                        pixels[y*w+x]=c*look.SkyTint;
                    }
                    image.SetPixels32(pixels);image.Apply(false);
                    var bytes=ImageConversion.EncodeToPNG(image);
                    if(!File.Exists(path)||!File.ReadAllBytes(path).SequenceEqual(bytes))File.WriteAllBytes(path,bytes);
                }finally{Object.DestroyImmediate(src);Object.DestroyImmediate(image);}
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Default;importer.textureShape=TextureImporterShape.TextureCube;
                importer.generateCubemap=TextureImporterGenerateCubemap.AutoCubemap;
                var textureSettings=new TextureImporterSettings();importer.ReadTextureSettings(textureSettings);
                textureSettings.cubemapConvolution=TextureImporterCubemapConvolution.Specular;importer.SetTextureSettings(textureSettings);
                importer.mipmapEnabled=true;
                importer.maxTextureSize=128;importer.sRGBTexture=true;importer.textureCompression=TextureImporterCompression.Compressed;
                importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Trilinear;
                importer.SaveAndReimport();
                var cube=Load<Cubemap>(path);
                if(cube.mipmapCount<2)throw new InvalidOperationException("Reflection cube missing roughness mip chain: "+path);
                result.Add(new ReflectionEntry{arena=id,cube=cube});
            }
            return result.ToArray();
        }
        // The atlas is a reproducible source-data format, not the surface
        // of a quad. Decode CPU-side to native linear Texture3D mip data.
        static Texture3D BuildCloudVolume(){
            const int n=64,w=512;
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            try{
                if(!ImageConversion.LoadImage(source,File.ReadAllBytes(Generated+"Textures/sky_cloud_density_atlas.png"))||source.width!=w||source.height!=w)
                    throw new InvalidDataException("Invalid 64³ cloud atlas");
                var pixels=source.GetPixels32();var volume=new Color32[n*n*n];
                for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    int sx=z%8*n+x,sy=w-1-(z/8*n+y);
                    volume[x+n*(y+n*z)]=pixels[sx+sy*w];
                }
                string path=Baked+"Settings/SkyCloudDensity.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture3D>(path);
                if(!tex){
                    tex=new Texture3D(n,n,n,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain);
                    tex.name="64³ cellular cloud density";AssetDatabase.CreateAsset(tex,path);
                }
                if(tex.width!=n||tex.height!=n||tex.depth!=n)throw new InvalidOperationException("Recreate incompatible derived density asset");
                tex.SetPixels32(volume);tex.Apply(true,false);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;
                EditorUtility.SetDirty(tex);return tex;
            }finally{Object.DestroyImmediate(source);}
        }
        [Serializable] sealed class GeneratedItem {public string output;public int triangles;}
        [Serializable] sealed class GeneratedInventory {public GeneratedItem[] assets;}
        static ArtCatalog BuildArt(){
            var result=Asset<ArtCatalog>(Baked+"Data/ArtCatalog.asset");result.diskMesh=Disk();
            var generated=JsonUtility.FromJson<GeneratedInventory>(File.ReadAllText(Generated+"asset_catalog.json"));
            var paths=generated.assets.Select(x=>x.output).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
            var fromGenerated=paths.Where(x=>x.StartsWith("Models/")&&x.EndsWith(".fbx")).Select(p=>new ModelEntry{key=Path.GetFileNameWithoutExtension(p),model=Load<GameObject>(Generated+p)});
            // Tracked ashlar kits (Art/Generated/DamageKits) — survive gitignore of Generated/.
            const string kitDir="Assets/BrawlArcano/Art/Generated/DamageKits";
            var fromKits=Directory.Exists(kitDir)
                ?Directory.GetFiles(kitDir,"*.fbx").Select(p=>{
                    var key=Path.GetFileNameWithoutExtension(p);
                    return new ModelEntry{key=key,model=Load<GameObject>(kitDir+"/"+Path.GetFileName(p))};
                })
                :Enumerable.Empty<ModelEntry>();
            result.models=fromGenerated.Concat(fromKits)
                .GroupBy(m=>m.key,StringComparer.Ordinal)
                .Select(g=>g.First())
                .OrderBy(m=>m.key,StringComparer.Ordinal)
                .ToArray();
            // Explicit triangulation in Blender is only half of the contract.
            // Confirm the engine imported every face, rather than silently
            // discarding a twisted polygon at FBX import.
            foreach(var row in generated.assets.Where(x=>x.output.StartsWith("Models/sky_limestone_cliff_")||x.output.StartsWith("Models/sky_scenic_island_"))){
                var model=result.models.Single(m=>m.key==Path.GetFileNameWithoutExtension(row.output)).model;
                long triangles=0;
                foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true)){
                    var mesh=filter.sharedMesh;
                    if(!mesh)throw new InvalidDataException("Missing imported mesh: "+row.output);
                    for(int sub=0;sub<mesh.subMeshCount;sub++){
                        if(mesh.GetTopology(sub)!=MeshTopology.Triangles)throw new InvalidDataException("Non-triangular imported model: "+row.output);
                        triangles+=mesh.GetIndexCount(sub)/3;
                    }
                }
                if(row.triangles<=0||triangles!=row.triangles)throw new InvalidDataException($"FBX triangle mismatch: {row.output}: Blender {row.triangles}, Unity {triangles}");
                Debug.Log($"SKY_GEOMETRY_IMPORT_PASS {row.output} {triangles}");
            }

            result.audio=paths.Where(x=>x.StartsWith("Audio/")&&x.EndsWith(".wav")).Select(p=>new AudioEntry{key=Path.GetFileNameWithoutExtension(p),clip=Load<AudioClip>(Generated+p)}).ToArray();
            result.titleFont=Load<Font>(Generated+"Fonts/Marcellus-Regular.ttf");result.bodyFont=Load<Font>(Generated+"Fonts/AlegreyaSans-Medium.ttf");
            result.lifeRelic=Load<Sprite>(Generated+"HudArt/life_relic.png");result.manaRelic=Load<Sprite>(Generated+"HudArt/mana_relic.png");
            result.spellSeal=Load<Sprite>(Generated+"HudArt/spell_seal.png");result.astralCrest=Load<Sprite>(Generated+"HudArt/astral_crest.png");
            result.grimoire=Load<Sprite>(Generated+"Grimoire/open_grimoire.png");result.goldPlate=Load<Sprite>(Generated+"Grimoire/gold_plate.png");
            result.logo=Load<Sprite>(Generated+"Brand/logo.png");result.skyPanorama=Load<Texture2D>(Generated+"Textures/sky_citadel.png");
            result.skyDay=Load<Texture2D>(Generated+"Textures/sky_day.png");result.skyRuins=Load<Texture2D>(Generated+"Textures/sky_ruins_clouds.png");result.skyForest=Load<Texture2D>(Generated+"Textures/sky_forest_canopy.png");
            result.skyNight=Load<Texture2D>(Generated+"Textures/sky_night.png");result.skyStorm=Load<Texture2D>(Generated+"Textures/sky_storm.png");
            result.skyVolcano=Load<Texture2D>(Generated+"Textures/sky_volcanic_caldera.png");result.skySanctuary=Load<Texture2D>(Generated+"Textures/sky_sanctuary_moonlight.png");
            result.reflections=BuildReflections(result);result.skyCloudVolume=BuildCloudVolume();
            var materials=new List<MaterialEntry>();
            void Lit(string key,string tint,string map="",float metal=0,float smooth=.32f,float emission=0){
                var m=MaterialAsset(key,"Universal Render Pipeline/Lit");var color=C(tint);
                m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
                m.SetTexture("_BaseMap",null);m.SetTexture("_BumpMap",null);m.SetTexture("_MetallicGlossMap",null);m.DisableKeyword("_NORMALMAP");m.DisableKeyword("_METALLICSPECGLOSSMAP");
                if(map!=""){
                    m.SetTexture("_BaseMap",Load<Texture2D>(Generated+"Textures/"+map+"_albedo.png"));
                    m.SetTexture("_BumpMap",Load<Texture2D>(Generated+"Textures/"+map+"_normal.png"));m.SetFloat("_BumpScale",.43f);m.EnableKeyword("_NORMALMAP");
                    m.SetTexture("_MetallicGlossMap",Load<Texture2D>(Generated+"Textures/"+map+"_metallicsmooth.png"));m.SetFloat("_Smoothness",1);m.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                if(key=="Flagstone"){m.SetTextureScale("_BaseMap",new Vector2(18,18));m.SetTextureScale("_BumpMap",new Vector2(18,18));}
                if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*emission);m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
                else{m.DisableKeyword("_EMISSION");m.SetColor("_EmissionColor",Color.black);}
                m.enableInstancing=true;EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=key,material=m});
            }
            void LibraryLit(string key,string map,string tint,float bump=.55f){
                Lit(key,tint,map);
                var m=materials.Last().material;
                m.SetFloat("_BumpScale",bump);
                var ao=Load<Texture2D>(Generated+"Textures/"+map+"_occlusion.png");
                m.SetTexture("_OcclusionMap",ao);m.SetFloat("_OcclusionStrength",.68f);m.EnableKeyword("_OCCLUSIONMAP");
                EditorUtility.SetDirty(m);
            }
            LibraryLit("LibraryRock01","library_rock01","#eee2d5");
            LibraryLit("LibraryRock02","library_rock02","#e7dfd5");
            LibraryLit("LibraryRoot01","library_root01","#ebdcc8");
            LibraryLit("LibraryRoot02","library_root02","#e3d2b4");
            LibraryLit("LibraryStatue","library_statue","#e2cbb8",.62f);
            LibraryLit("LibraryEscarpment","library_escarpment","#d4c3bc");
            LibraryLit("LibraryCliff","library_cliff","#d8c4bd");
            LibraryLit("LibraryStone","library_stone","#d6c4b9");
            LibraryLit("LibraryFern","library_fern","#c9c789",.45f);
            LibraryLit("LibraryPlanter","library_planter","#e1c6a1");
            LibraryLit("LibraryMasonry","library_masonry","#e1d1c5",.64f);
            LibraryLit("LibraryMossWall","library_mosswall","#d6c9b6",.65f);
            LibraryLit("LibraryRockSurface","library_rocksurface","#c8b9ba",.70f);
            LibraryLit("LibraryKayAtlas","library_kayatlas","#e5d2b7",.0f);
            for(int i=1;i<=2;i++){
                LibraryLit("BiomeTrunk"+i,"biome_trunk0"+i,"#ded6bd",.70f);
                LibraryLit("BiomeBranches"+i,"biome_branches0"+i,"#d4c9a9",.48f);
                LibraryLit("BiomeLeaf"+i,"biome_leaf0"+i,"#aabc79",.22f);
                LibraryLit("BiomeGrass0"+i,"biome_grass0"+i,"#d0d7a1",.35f);
                foreach(var e in materials.Where(x=>x.key=="BiomeLeaf"+i||x.key=="BiomeGrass0"+i)){
                    e.material.shader=Shader.Find("BrawlArcano/ForestFoliage");e.material.doubleSidedGI=true;EditorUtility.SetDirty(e.material);
                }
            }
            LibraryLit("BiomeStump","biome_stump","#c1b296",.67f);LibraryLit("BiomeLog","biome_log","#b7ab92",.67f);
            LibraryLit("ForestMasonry","library_mosswall","#e8d8b8",.75f);
            LibraryLit("ForestCarvedStone","forest_weathered_paving","#ddd2b9",.90f);
            LibraryLit("ForestRuinRecess","library_mosswall","#9eaa89",.80f);
            LibraryLit("ForestMasonryMoss","forest_moss_carpet","#c5ce9b",.89f);
            LibraryLit("ForestEarth","forest_compacted_earth","#d0b99d",.86f);LibraryLit("ForestSoil","forest_rocky_track","#d9cbb0",.91f);
            LibraryLit("ForestLeafBed","forest_leaf_bank","#d5c5a3",.82f);
            LibraryLit("ForestMoss","forest_moss_carpet","#d4d5a4",.82f);
            var blend=MaterialAsset("ForestGroundBlend","BrawlArcano/ForestGroundBlend");
            foreach(var layer in new[]{("Base","Earth","forest_compacted_earth"),("Rock","Rock","forest_rocky_track"),("Moss","Moss","forest_moss_carpet"),("Leaf","Leaf","forest_leaf_bank")}){
                blend.SetTexture("_"+layer.Item1+"Map",Load<Texture2D>(Generated+"Textures/"+layer.Item3+"_albedo.png"));
                blend.SetTexture(layer.Item1=="Base"?"_BumpMap":"_"+layer.Item1+"Normal",Load<Texture2D>(Generated+"Textures/"+layer.Item3+"_normal.png"));
                blend.SetTexture("_"+layer.Item2+"Surface",Load<Texture2D>(Generated+"Textures/"+layer.Item3+"_metallicsmooth.png"));
            }
            blend.SetColor("_BaseColor",new Color(1.04f,1.04f,1.04f));EditorUtility.SetDirty(blend);materials.Add(new MaterialEntry{key="ForestGroundBlend",material=blend});
            Lit("ForestGrassTuft","#b9d083","moss",0,.22f);
            var grass=materials.Last().material;grass.SetFloat("_Cull",0);grass.doubleSidedGI=true;
            grass.SetShaderPassEnabled("ShadowCaster",false);EditorUtility.SetDirty(grass);
            Lit("ForestBlossom","#f3e4bd","",0,.28f,.08f);
            var petals=materials.Last().material;petals.SetFloat("_Cull",0);petals.doubleSidedGI=true;
            petals.SetShaderPassEnabled("ShadowCaster",false);EditorUtility.SetDirty(petals);
            LibraryLit("ForestBark","forest_ancient_bark","#e3c8af",1.04f);
            LibraryLit("ForestBarkDark","forest_ancient_bark","#aa9279",1.06f);
            LibraryLit("ForestBarkMoss","forest_ancient_bark","#b2c386",.86f);
            Lit("ForestBronze","#d0b279","bronze",.58f,.44f);
            Lit("ForestRune","#38c9d8","",.03f,.55f,1.2f);

            foreach(var leaf in new[]{("ForestLeafDeep","#829e63"),("ForestLeafGold","#dbc46e"),("ForestLeafSun","#c3db8e")}){
                var m=MaterialAsset(leaf.Item1,"BrawlArcano/ForestFoliage");m.SetColor("_BaseColor",C(leaf.Item2));
                m.SetTexture("_BaseMap",Load<Texture2D>(Generated+"Textures/forest_leaf_vein_albedo.png"));
                m.SetTexture("_OcclusionMap",Load<Texture2D>(Generated+"Textures/forest_leaf_vein_occlusion.png"));
                m.doubleSidedGI=true;EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=leaf.Item1,material=m});
            }
            Lit("MushroomStem","#e3d1aa","wood");Lit("MushroomCap","#df9844","bronze",0,.39f,.18f);Lit("MushroomGills","#c18b50","wood");
            LibraryLit("ForestPaving","forest_weathered_paving","#d8d1c8",.96f);LibraryLit("ForestPavingWarm","forest_weathered_paving","#e5c7ae",.86f);
            LibraryLit("SkyPaving","sky_limestone","#e0d6d1",.86f);LibraryLit("SkyPavingWarm","sky_sandstone_weathered","#ebd6bf",.93f);
            LibraryLit("SkyMasonry","sky_limestone","#e6d6c5",.85f);
            LibraryLit("SkyCarvedStone","sky_sandstone_weathered","#ecdbc6",.88f);
            LibraryLit("SkyCliff","sky_sandstone_weathered","#c9b8b1",1.04f);LibraryLit("SkyCliffDeep","sky_sandstone_weathered","#a6a9bb",.98f);
            LibraryLit("SkyMasonryMoss","sky_masonry_moss","#c8c99e",.88f);
            LibraryLit("SkyStratum","library_rocksurface","#c4ae91",.94f);
            Lit("SkyMoss","#a6b77a","moss");Lit("SkyRoot","#b6a187","wood");Lit("SkyBronze","#d0ad6f","bronze",.63f,.42f);
            foreach(var leaf in new[]{("SkyIvySun","#c8d37e"),("SkyIvyShade","#90ac67")}){
                var m=MaterialAsset(leaf.Item1,"BrawlArcano/ForestFoliage");m.SetColor("_BaseColor",C(leaf.Item2));
                m.SetTexture("_BaseMap",Load<Texture2D>(Generated+"Textures/forest_leaf_vein_albedo.png"));
                m.SetTexture("_OcclusionMap",Load<Texture2D>(Generated+"Textures/forest_leaf_vein_occlusion.png"));
                m.doubleSidedGI=true;EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=leaf.Item1,material=m});
            }
            Lit("SkyRune","#5bd5ec","",.07f,.57f,1.2f);
            Lit("SkyBanner","#c24f3d","robe",0,.28f);materials.Last().material.SetFloat("_Cull",0);materials.Last().material.doubleSidedGI=true;EditorUtility.SetDirty(materials.Last().material);
            var cascade=MaterialAsset("SkyCascade","BrawlArcano/SkyCascade");cascade.SetColor("_BaseColor",new Color(.41f,.76f,1f,.64f));cascade.SetTexture("_FlowMap",Load<Texture2D>(Generated+"Textures/sky_cloud_flow_field.png"));EditorUtility.SetDirty(cascade);materials.Add(new MaterialEntry{key="SkyCascade",material=cascade});
            foreach(var e in materials.Where(x=>x.key.StartsWith("ForestPaving")||x.key.StartsWith("SkyPaving"))){e.material.SetFloat("_BumpScale",.9f);EditorUtility.SetDirty(e.material);}
            var shaft=MaterialAsset("CanopyShaft","BrawlArcano/CanopyShaft");shaft.SetColor("_BaseColor",new Color(1f,.91f,.60f,.18f));materials.Add(new MaterialEntry{key="CanopyShaft",material=shaft});
            LibraryLit("ExtremeCliff","extreme_cliff","#ced0cc",.70f);LibraryLit("ExtremeFace","extreme_face","#d5d1ce",.73f);
            LibraryLit("ExtremeBoulder","extreme_boulder","#d8d4cf",.65f);LibraryLit("ExtremeCrust","extreme_crust","#b8aba0",.72f);
            LibraryLit("GlacierSnow","glacier_powder","#ffffff",.52f);LibraryLit("GlacierCrust","glacier_wind_crust","#f4f3fa",.72f);
            LibraryLit("GlacierMasonry","glacier_alpine_rock","#e4e9f3",.91f);LibraryLit("GlacierTrim","glacier_frosted_paving","#f3f5f9",.86f);
            LibraryLit("GlacierRecess","glacier_strata","#9bbacb",.82f);LibraryLit("GlacierPaving","glacier_frosted_paving","#a6b8ca",.92f);
            LibraryLit("GlacierPavingLight","glacier_frosted_paving","#c4d3e1",.86f);
            LibraryLit("GlacierMountainBlue","glacier_frosted_paving","#a9bfd3",.85f);LibraryLit("GlacierMountainDark","glacier_frosted_paving","#788fa8",.82f);
            foreach(var pair in new[]{("GlacierGroundBlend",false),("GlacierGroundBlendLight",false),("GlacierRitualStone",true)}){
                var ground=MaterialAsset(pair.Item1,"BrawlArcano/GlacierGroundBlend");
                foreach(var layer in new[]{("Base","Stone","glacier_alpine_rock"),("Snow","Snow","glacier_powder"),("Ice","Ice","glacier_glazed_ice")}){
                    ground.SetTexture("_"+layer.Item1+"Map",Load<Texture2D>(Generated+"Textures/"+layer.Item3+"_albedo.png"));
                    ground.SetTexture(layer.Item1=="Base"?"_BumpMap":"_"+layer.Item1+"Normal",Load<Texture2D>(Generated+"Textures/"+layer.Item3+"_normal.png"));
                    ground.SetTexture("_"+layer.Item2+"Surface",Load<Texture2D>(Generated+"Textures/"+layer.Item3+"_metallicsmooth.png"));
                }
                ground.SetColor("_BaseColor",pair.Item2?C("#a0acbc"):pair.Item1.EndsWith("Light")?C("#c3cedb"):C("#aab9c8"));
                ground.SetFloat("_Seal",pair.Item2?1:0);EditorUtility.SetDirty(ground);materials.Add(new MaterialEntry{key=pair.Item1,material=ground});
            }
            var alpine=MaterialAsset("GlacierAlpineRock","BrawlArcano/GlacierAlpineRock");
            alpine.SetTexture("_RockMap",Load<Texture2D>(Generated+"Textures/glacier_alpine_rock_albedo.png"));
            alpine.SetTexture("_SnowMap",Load<Texture2D>(Generated+"Textures/glacier_powder_albedo.png"));
            alpine.SetTexture("_RockNormal",Load<Texture2D>(Generated+"Textures/glacier_alpine_rock_normal.png"));
            alpine.SetTexture("_RockSurface",Load<Texture2D>(Generated+"Textures/glacier_alpine_rock_metallicsmooth.png"));
            alpine.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(alpine);materials.Add(new MaterialEntry{key="GlacierAlpineRock",material=alpine});
            Lit("GlacierGorge","#284a69","glacier_strata");
            var gorgeMist=MaterialAsset("GlacierGorgeMist","BrawlArcano/GlacierGorgeMist");gorgeMist.SetColor("_BaseColor",new Color(.48f,.76f,.94f,.24f));
            EditorUtility.SetDirty(gorgeMist);materials.Add(new MaterialEntry{key="GlacierGorgeMist",material=gorgeMist});Lit("GlacierInlay","#59caff","",.04f,.43f,.90f);
            foreach(var pair in new[]{("GlacierStratifiedIce",0,new Color(.57f,.86f,1)),("GlacierDeepIce",1,new Color(.47f,.73f,.96f)),("GlacierFrostEdge",2,new Color(.68f,.92f,1))}){
                var strata=MaterialAsset(pair.Item1,"BrawlArcano/GlacierStrata");strata.SetTexture("_BaseMap",Load<Texture2D>(Generated+"Textures/glacier_clear_ice_albedo.png"));
                strata.SetTexture("_FrostMap",Load<Texture2D>(Generated+"Textures/glacier_glazed_ice_albedo.png"));
                strata.SetTexture("_IceNormal",Load<Texture2D>(Generated+"Textures/glacier_clear_ice_normal.png"));
                strata.SetTexture("_IceSurface",Load<Texture2D>(Generated+"Textures/glacier_clear_ice_metallicsmooth.png"));strata.SetColor("_BaseColor",pair.Item3);
                strata.SetFloat("_Mode",pair.Item2);strata.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(strata);materials.Add(new MaterialEntry{key=pair.Item1,material=strata});
            }
            var ice=MaterialAsset("GlacialIce","BrawlArcano/GlacialIce");ice.SetTexture("_BaseMap",Load<Texture2D>(Generated+"Textures/glacier_strata_albedo.png"));ice.SetColor("_BaseColor",new Color(.72f,.95f,1f));EditorUtility.SetDirty(ice);materials.Add(new MaterialEntry{key="GlacialIce",material=ice});
            LibraryLit("VolcanicPaving","volcanic_weathered","#d6cbd6",.91f);LibraryLit("VolcanicPavingWarm","volcanic_weathered","#e0c8b7",.82f);
            LibraryLit("VolcanicRock","volcanic_weathered","#a6a2b5",.93f);LibraryLit("VolcanicMasonry","volcanic_weathered","#c3bac7",.84f);
            LibraryLit("VolcanicTrim","volcanic_weathered","#e6d4c5",.76f);LibraryLit("VolcanicRecess","volcanic_weathered","#74727f",.88f);
            LibraryLit("VolcanicCliffScan","volcanic_cliffscan","#ad9da7",.96f);
            LibraryLit("VolcanicMortar","volcanic_weathered","#82808e",.75f);LibraryLit("VolcanicAsh","volcanic_weathered","#aea0a2",.87f);
            Lit("VolcanicBronze","#d69c63","bronze",.61f,.43f);
            Lit("VolcanicBanner","#a84231","robe",0,.22f);materials.Last().material.SetFloat("_Cull",0);materials.Last().material.doubleSidedGI=true;EditorUtility.SetDirty(materials.Last().material);
            var moon=MaterialAsset("SanctuaryMoon","Universal Render Pipeline/Unlit");moon.SetTexture("_BaseMap",Load<Texture2D>(Generated+"Textures/sanctuary_moon.png"));moon.SetColor("_BaseColor",new Color(1.40f,1.32f,1.54f));EditorUtility.SetDirty(moon);materials.Add(new MaterialEntry{key="SanctuaryMoon",material=moon});
            var smoke=MaterialAsset("VolcanicSmoke","BrawlArcano/VolcanicSmoke");smoke.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(smoke);materials.Add(new MaterialEntry{key="VolcanicSmoke",material=smoke});
            var hotAsh=MaterialAsset("VolcanicEmberCloud","BrawlArcano/VolcanicSmoke");hotAsh.SetColor("_BaseColor",new Color(2.3f,1.22f,.64f,1));EditorUtility.SetDirty(hotAsh);materials.Add(new MaterialEntry{key="VolcanicEmberCloud",material=hotAsh});
            foreach(var v in new[]{("MoltenLava",1.0f,0f,.62f),("MoltenRim",1.42f,1f,0f),("MoltenCaldera",.40f,0f,.90f),("MoltenFissure",.84f,1f,0f)}){
                var lava=MaterialAsset(v.Item1,"BrawlArcano/MoltenLava");
                lava.SetColor("_BaseColor",new Color(1f,.91f,.73f));lava.SetColor("_Crust",new Color(.59f,.53f,.57f));
                lava.SetTexture("_FlowMap",Load<Texture2D>(Generated+"Textures/volcanic_flow_field.png"));
                lava.SetTexture("_RockMap",Load<Texture2D>(Generated+"Textures/citadel_relief_ashlar_albedo.png"));
                lava.SetTexture("_RockNormal",Load<Texture2D>(Generated+"Textures/citadel_relief_ashlar_normal.png"));
                lava.SetTexture("_RockSurface",Load<Texture2D>(Generated+"Textures/citadel_relief_ashlar_metallicsmooth.png"));
                lava.SetFloat("_Scale",v.Item2);lava.SetFloat("_Rim",v.Item3);lava.SetFloat("_Cooling",v.Item4);lava.SetFloat("_Basin",v.Item1=="MoltenCaldera"?1:0);EditorUtility.SetDirty(lava);materials.Add(new MaterialEntry{key=v.Item1,material=lava});
            }
            // Real slate scans and a sheltered mineral/lichen layer. The
            // previously global mosaic texture no longer repeats inside each block.
            foreach(var pair in new[]{("SanctuaryPaving","#dad3eb"),("SanctuaryPavingWarm","#e8d7ce")}){
                var m=MaterialAsset(pair.Item1,"BrawlArcano/CitadelPaving");m.SetColor("_BaseColor",C(pair.Item2));m.SetFloat("_BumpScale",1.12f);
                foreach(var map in new[]{("BaseMap","sanctuary_flagstone_albedo"),("BumpMap","sanctuary_flagstone_normal"),("StoneSurface","sanctuary_flagstone_metallicsmooth"),("MossMap","sanctuary_lichen_albedo"),("MossNormal","sanctuary_lichen_normal"),("MossSurface","sanctuary_lichen_metallicsmooth")})
                    m.SetTexture("_"+map.Item1,Load<Texture2D>(Generated+"Textures/"+map.Item2+".png"));
                m.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=pair.Item1,material=m});
            }
            var sanctuaryPalette=materials.First(x=>x.key=="SanctuaryPaving").material;
            sanctuaryPalette.SetFloat("_PavingPalette",1);sanctuaryPalette.SetColor("_Tint1",C("#e8d7ce"));EditorUtility.SetDirty(sanctuaryPalette);
            LibraryLit("SanctuaryMasonry","sanctuary_flagstone","#c4becf",1.02f);
            LibraryLit("SanctuaryTrim","sanctuary_flagstone","#ead3b9",1.08f);
            LibraryLit("SanctuaryRecess","sanctuary_lichen","#9b95ad",.88f);
            LibraryLit("SanctuaryRock","sanctuary_flagstone","#9291ad",1.12f);
            LibraryLit("SanctuaryBedrockScan","volcanic_cliffscan","#aaa4bd",.98f);
            LibraryLit("SanctuaryStairTread","sanctuary_flagstone","#dfcbd4",1.02f);
            Lit("SanctuaryBronze","#d7aa6a","bronze",.62f,.43f);
            Lit("SanctuaryBanner","#88354d","robe",0,.26f);materials.Last().material.SetFloat("_Cull",0);materials.Last().material.doubleSidedGI=true;EditorUtility.SetDirty(materials.Last().material);

            Lit("SanctuaryEmber","#ff982d","",.05f,.47f,1.4f);
            var mist=MaterialAsset("SanctuaryMist","BrawlArcano/VolcanicSmoke");mist.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(mist);materials.Add(new MaterialEntry{key="SanctuaryMist",material=mist});
            Lit("TempleRuneIce","#67d9ff","",.07f,.58f,2.6f);Lit("TempleRuneFire","#ff8b37","",.06f,.63f,2.8f);Lit("TempleRuneVoid","#bf6bff","",.08f,.63f,2.6f);
            Lit("TrapRune","#d19cff","",.13f,.62f,.85f);Lit("TrapCore","#d19cff","",.11f,.73f,1.15f);
            Lit("Sandstone","#dcd4d4","sandstone");Lit("StoneLight","#faefe3","sandstone");Lit("StoneDark","#abadb8","sandstone");
            foreach(var pair in new[]{("CitadelPaving","#e7d9e2"),("CitadelPavingWarm","#f3deca"),("CitadelPavingCool","#cdd5e0"),("CitadelPavingPale","#fff0df"),("CitadelPavingWeathered","#c7b9b3")}){
                var m=MaterialAsset(pair.Item1,"BrawlArcano/CitadelPaving");m.SetColor("_BaseColor",C(pair.Item2));m.SetFloat("_BumpScale",1.18f);
                foreach(var map in new[]{("BaseMap","citadel_relief_paving_albedo"),("BumpMap","citadel_relief_paving_normal"),("StoneSurface","citadel_relief_paving_metallicsmooth"),("MossMap","citadel_relief_moss_albedo"),("MossNormal","citadel_relief_moss_normal"),("MossSurface","citadel_relief_moss_metallicsmooth")})
                    m.SetTexture("_"+map.Item1,Load<Texture2D>(Generated+"Textures/"+map.Item2+".png"));
                m.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=pair.Item1,material=m});
            }
            var citadelPalette=materials.First(x=>x.key=="CitadelPaving").material;
            citadelPalette.SetFloat("_PavingPalette",1);
            citadelPalette.SetColor("_Tint1",C("#f3deca"));citadelPalette.SetColor("_Tint2",C("#cdd5e0"));
            citadelPalette.SetColor("_Tint3",C("#fff0df"));citadelPalette.SetColor("_Tint4",C("#c7b9b3"));EditorUtility.SetDirty(citadelPalette);
            LibraryLit("CitadelMortar","citadel_joint_earth","#d8c9b2",1.08f);
            Lit("CitadelGrass","#c0c67e","moss");
            var citadelGrass=materials.Last().material;citadelGrass.SetFloat("_Cull",0);citadelGrass.doubleSidedGI=true;citadelGrass.SetShaderPassEnabled("ShadowCaster",false);EditorUtility.SetDirty(citadelGrass);
            Lit("CitadelInlayRune","#54d8c9","",.05f,.42f,1.18f);
            LibraryLit("CitadelAshlar","citadel_relief_ashlar","#eadbcc",1.02f);LibraryLit("CitadelTrim","citadel_relief_ashlar","#ffecd1",1.08f);LibraryLit("CitadelRecess","citadel_relief_ashlar","#aeaabd",1.04f);
            Lit("Mortar","#92816e","sandstone");Lit("CitadelRock","#9290a0","slate");LibraryLit("CitadelMoss","citadel_relief_moss","#d0d1a1",.92f);
            LibraryLit("CitadelCliff","citadel_relief_ashlar","#b9adbf",1.20f);
            LibraryLit("ObservatoryRockStrata","library_rocksurface","#ded3dc",.92f);
            Lit("ObservatorySlate","#e4d9eb","slate",0,.42f);
            LibraryLit("ObservatoryStone","citadel_relief_ashlar","#fff2db",1.02f);
            Lit("Slate","#c4c7d6","slate");Lit("Flagstone","#e5d8d0","flagstone");Lit("Bronze","#ffffff","bronze",.65f);
            Lit("Patina","#85ccb8","bronze",.5f);Lit("ObservatoryPanel","#9a9888","bronze",.28f,.36f);
            // Hero-specific alloys: the same weathered bronze scan, with
            // a diffuse brass fraction so the gold rim stays legible against
            // the bright sunset instead of becoming a black silhouette.
            foreach(var alloy in new[]{("ObservatoryGold","#fff0c8",.46f,.48f),("ObservatoryPatina","#81c5b8",.30f,.42f),
                ("ObservatoryDoor","#b7a07e",.36f,.43f),("ObservatoryTeal","#67b6af",.25f,.39f)}){
                Lit(alloy.Item1,alloy.Item2,"bronze");
                var material=materials.Last().material;
                material.SetTexture("_MetallicGlossMap",null);material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Metallic",alloy.Item3);material.SetFloat("_Smoothness",alloy.Item4);
                if(alloy.Item1=="ObservatoryGold"){
                    material.SetColor("_BaseColor",new Color(1.28f,1.13f,.84f,1));
                    material.SetFloat("_Metallic",.25f);
                }
                EditorUtility.SetDirty(material);
            }
            Lit("Iron","#46505c","",.65f,.35f);Lit("Wood","#ffffff","wood");
            Lit("Cloth","#ffffff","cloth");Lit("TeamCloth","#a097a2","robe");Lit("TeamTrim","#d3c09e","robe");
            Lit("Leather","#8a7a70","wood");Lit("Hair","#d6cabc");Lit("FamiliarSkin","#507972");Lit("FamiliarSkinLight","#76968b");Lit("FamiliarSkinDark","#375b5e");
            LibraryLit("StaffWood","staff_heartwood","#fff6e7",.95f);
            LibraryLit("StaffBronze","staff_bronze","#fff6e9",.72f);
            LibraryLit("StaffGoldEdge","staff_goldedge","#fff3d2",.63f);
            LibraryLit("StaffPatina","staff_patina","#e3fff2",.78f);
            LibraryLit("StaffLeather","familiar_leather","#63433e",.85f);
            LibraryLit("StaffDarkLeather","familiar_leather","#392823",.74f);
            LibraryLit("MineralTeamWool","familiar_wool","#495f71",.66f);
            LibraryLit("MineralBurgundy","familiar_wool","#855553",.64f);
            LibraryLit("MineralWoolShadow","familiar_wool","#45464c",.57f);
            LibraryLit("MineralBinding","familiar_wool","#caa26b",.43f);
            LibraryLit("MineralLeather","familiar_leather","#ac8d6e",.74f);
            LibraryLit("MineralLeatherDark","familiar_leather","#746252",.73f);
            LibraryLit("MineralSkin","familiar_mineral","#bacdb7",.94f);
            LibraryLit("MineralSkinLight","familiar_mineral","#dfdfc3",.87f);
            LibraryLit("MineralSkinDark","familiar_mineral","#829b81",.88f);
            Lit("MineralSocket","#242320");Lit("MineralIris","#eba73d","",.05f,.60f,.10f);
            Lit("MineralPupil","#171a1b","",0,.66f);Lit("MineralGlint","#ffdfae","",0,.78f,.11f);
            Lit("MineralBronze","#cbb080","bronze",.68f,.40f);Lit("MineralIvory","#c3b48d");
            Lit("MineralAmulet","#73b5b6","",.17f,.55f,.33f);
            Lit("FamiliarLip","#26383e");Lit("FamiliarPupil","#17252d");Lit("FamiliarIris","#dba052","",0,.7f,.1f);
            Lit("FamiliarGlint","#ffeac0","",0,.64f,.12f);Lit("FamiliarIvory","#c8c6a0");Lit("Eye","#28262c");Lit("Sclera","#ded5bf");
            Lit("DarkTeal","#4d8f8c","bronze",.36f);Lit("Bark","#ab9e8c","wood");Lit("Leaf","#8cffaa","moss");Lit("LeafDark","#61ba7d","moss");
            Lit("Basalt","#877d78","slate");Lit("Ice","#98c4db","",.16f,.75f);Lit("IceLight","#d5eaf0","",.16f,.75f);
            Lit("LavaRune","#f58b42","",0,.5f,.75f);Lit("Moss","#ffffdb","moss");Lit("Skin","#b98c74");
            foreach(var gem in new[]{("AstralCrystal","#55c9c2",.68f),("Crystal","#55c9c2",.36f),("ForestRelicCrystal","#26bce8",.70f),("SanctuaryPortalCrystal","#a84aff",.66f)}){
                var m=MaterialAsset(gem.Item1,"BrawlArcano/AstralGem");m.SetColor("_BaseColor",C(gem.Item2));m.SetColor("_EmissionColor",Color.black);
                m.SetFloat("_InnerGlow",gem.Item3);EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=gem.Item1,material=m});
            }
            var staffGem=MaterialAsset("StaffCrystal","BrawlArcano/StaffGem");
            staffGem.SetColor("_BaseColor",new Color(.36f,.8f,.73f));staffGem.SetColor("_EmissionColor",Color.black);
            EditorUtility.SetDirty(staffGem);materials.Add(new MaterialEntry{key="StaffCrystal",material=staffGem});
            var focus=MaterialAsset("StaffFocus","BrawlArcano/StaffFocusFx");focus.SetFloat("_Age",1);EditorUtility.SetDirty(focus);
            materials.Add(new MaterialEntry{key="StaffFocus",material=focus});

            Lit("Rune","#55c9c2","",0,.55f,.45f);Lit("Amber","#ffbd6c","",0,.55f,.45f);
            // Persistent positive emission property also allows local hit pulses via property blocks.
            foreach(var key in new[]{"FxUnlit","FxParticle"}){
                var m=MaterialAsset(key,key=="FxParticle"?"BrawlArcano/ArcaneParticle":"BrawlArcano/ArcaneVfx");m.SetColor("_BaseColor",Color.white);m.enableInstancing=true;materials.Add(new MaterialEntry{key=key,material=m});
            }
            var droplet=MaterialAsset("FxWaterParticle","BrawlArcano/WaterDroplet");droplet.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(droplet);materials.Add(new MaterialEntry{key="FxWaterParticle",material=droplet});
            var flame=MaterialAsset("BiomeFlame","BrawlArcano/ArcaneParticle");flame.SetColor("_BaseColor",Color.white);flame.SetFloat("_Style",1);EditorUtility.SetDirty(flame);materials.Add(new MaterialEntry{key="BiomeFlame",material=flame});
            foreach(var pair in new[]{("FxField","BrawlArcano/SpellField"),("FxVolume","BrawlArcano/SpellVolume"),("FxResidue","BrawlArcano/ElementalResidue"),("FxTrail","BrawlArcano/SpellTrail")}){
                var m=MaterialAsset(pair.Item1,pair.Item2);m.SetColor("_BaseColor",Color.white);m.SetFloat("_Opacity",1);m.enableInstancing=true;EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=pair.Item1,material=m});
            }
            foreach(var key in new[]{"ConjuredIce","ConjuredIceFrost","ConjuredIceDeep"}){
                var m=MaterialAsset(key,"BrawlArcano/ConjuredIce");
                m.SetColor("_BaseColor",key=="ConjuredIceFrost"?new Color(.88f,.98f,1):key=="ConjuredIceDeep"?new Color(.42f,.70f,.84f):new Color(.69f,.92f,1));
                m.SetFloat("_Frost",key=="ConjuredIceFrost"?.54f:key=="ConjuredIceDeep"?.04f:.16f);m.SetFloat("_Integrity",1);
                m.SetColor("_EmissionColor",Color.clear);EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=key,material=m});
            }
            Lit("FestivalPorcelain","#e8dfc8","",.04f,.67f);
            Lit("FestivalEnamel","#2d7775","",.18f,.64f);
            Lit("FestivalInk","#342d57","",.12f,.54f);
            var celestial=MaterialAsset("LiveCelestialTrace","BrawlArcano/CelestialEvent");EditorUtility.SetDirty(celestial);materials.Add(new MaterialEntry{key="LiveCelestialTrace",material=celestial});
            var leviathan=MaterialAsset("LiveCloudLeviathan","BrawlArcano/CloudLeviathan");EditorUtility.SetDirty(leviathan);materials.Add(new MaterialEntry{key="LiveCloudLeviathan",material=leviathan});
            var windSilk=MaterialAsset("LiveSkyWind","BrawlArcano/SkyWind");EditorUtility.SetDirty(windSilk);materials.Add(new MaterialEntry{key="LiveSkyWind",material=windSilk});
            foreach(var pair in new[]{
                ("LiveGlacierRadiance","BrawlArcano/GlacierEventRadiance"),("LiveGlacierTitan","BrawlArcano/GlacierEventTitan"),
                ("LiveVolcanoPhenomenon","BrawlArcano/LiveVolcanoPhenomenon"),("ForestEventPaint","BrawlArcano/ForestEventPaint"),
                ("LiveSanctuarySpectral","BrawlArcano/LiveSanctuarySpectral"),("FxRitualWorld","BrawlArcano/RitualWorld")}){
                var m=MaterialAsset(pair.Item1,pair.Item2);EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=pair.Item1,material=m});
            }
            foreach(var row in new[]{
                ("FestivalRubber","#262b2e",0f,.28f,0f),("FestivalMachined","#afb9c2",.85f,.58f,1f),
                ("FestivalChrome","#e8f2fa",.94f,.90f,2f),("FestivalPolymer","#25323e",.04f,.48f,0f),
                ("FestivalOptic","#173d54",.34f,.96f,3f),("FestivalDisplay","#0b252c",.08f,.79f,4f),
                ("FestivalLabel","#d9efe9",.12f,.62f,4f),("FestivalOrange","#e77b2e",.05f,.61f,0f)}){
                var m=MaterialAsset(row.Item1,"BrawlArcano/FestivalPrecision");
                m.SetColor("_BaseColor",ArenaFactory.Parse(row.Item2,Color.white));
                m.SetFloat("_Metallic",row.Item3);m.SetFloat("_Smoothness",row.Item4);m.SetFloat("_Finish",row.Item5);
                m.SetColor("_EmissionColor",row.Item1=="FestivalLabel"?new Color(.035f,.085f,.067f,1):Color.clear);
                EditorUtility.SetDirty(m);materials.Add(new MaterialEntry{key=row.Item1,material=m});
            }
            var ritualSky=MaterialAsset("FxRitualSky","BrawlArcano/RitualSky");EditorUtility.SetDirty(ritualSky);materials.Add(new MaterialEntry{key="FxRitualSky",material=ritualSky});
            var solid=MaterialAsset("FxSolid","Universal Render Pipeline/Unlit");solid.SetColor("_BaseColor",Color.white);materials.Add(new MaterialEntry{key="FxSolid",material=solid});
            result.materials=materials.ToArray();EditorUtility.SetDirty(result);return result;
        }
        static long removedStageVertices;static int packedStageMeshes;
        static Mesh SaveTerrainMesh(string key,Mesh mesh){
            if(key.EndsWith("_stage0")||key.EndsWith("_stage1")||key.EndsWith("_stage2")){
                int removed=ExactMeshPacking.Pack(mesh);removedStageVertices+=removed;if(removed>0)packedStageMeshes++;
            }
            var path=Baked+"Art/Terrain/"+key+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(!old){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;
        }
        static GameCatalog BuildData(ArtCatalog art){
            var book=JsonUtility.FromJson<SpellBook>(Load<TextAsset>(Generated+"Data/spells.json").text);GameData.Validate(book);
            var c=Asset<GameCatalog>(Baked+"Data/GameCatalog.asset");c.player=book.player;c.combat=book.combat;c.crystalBurst=book.crystalBurst;c.structureRespawn=book.structureRespawn;c.ultimates=book.ultimates;c.presets=book.presets;
            c.spells=book.spells.Select(s=>{
                var a=Asset<SpellAsset>(Baked+"Data/Spells/"+s.id+".asset");a.spec=s;a.illustration=Load<Sprite>(Generated+"SpellArt/"+s.id+".png");EditorUtility.SetDirty(a);return a;
            }).ToArray();
            var arenas=new List<ArenaAsset>();
            var shadowMaterial=MaterialAsset("TerrainShadowOnly","Universal Render Pipeline/Lit");
            shadowMaterial.SetColor("_BaseColor",Color.white);shadowMaterial.SetFloat("_Cull",(float)CullMode.Back);
            shadowMaterial.SetFloat("_AlphaClip",0);shadowMaterial.SetFloat("_Surface",0);
            shadowMaterial.DisableKeyword("_ALPHATEST_ON");shadowMaterial.SetShaderPassEnabled("ShadowCaster",true);
            EditorUtility.SetDirty(shadowMaterial);
            foreach(var file in Directory.GetFiles(Generated+"Data/arenas","*.json").OrderBy(x=>x)){
                var a=JsonUtility.FromJson<ArenaSpec>(File.ReadAllText(file));GameData.Validate(a);CitadelLayout.AddObservatoryWings(a);BiomeLayout.Add(a);GameData.Validate(a);
                var catalog=Asset<ArenaAsset>(Baked+"Data/Arenas/"+a.id+".asset");catalog.spec=a;
                var instance=ArenaFactory.Create(a,art,SaveTerrainMesh);
                int shadowBatches=TerrainShadowPacking.Bake(instance,shadowMaterial,SaveTerrainMesh);
                Debug.Log("BRAWL SHADOW BATCH "+a.id+" "+shadowBatches);
                instance.gameObject.AddComponent<ArenaVisualBudget>().Bake(art);
                catalog.prefab=PrefabUtility.SaveAsPrefabAsset(instance.gameObject,Baked+"Prefabs/Arena_"+a.id+".prefab");
                Object.DestroyImmediate(instance.gameObject);EditorUtility.SetDirty(catalog);arenas.Add(catalog);
            }
            c.arenas=arenas.OrderBy(a=>a.spec.order).ToArray();EditorUtility.SetDirty(c);return c;
        }
        static ArcaneActor BuildActor(ArtCatalog art){
            var actor=new GameObject("Arcane familiar");
            var controller=actor.AddComponent<CharacterController>();controller.height=1.8f;controller.radius=.45f;controller.center=Vector3.up*.9f;controller.skinWidth=.035f;controller.stepOffset=.25f;controller.slopeLimit=45;
            var visual=new GameObject("Familiar visual");visual.transform.SetParent(actor.transform,false);
            var model=art.InstantiateModel("hero_mineral_familiar",visual.transform);
            // Align the actual sculpt's face rather than guessing the FBX handedness.
            // The authority forward and visible gaze coincide; no rotated collision.
            var transforms=model.GetComponentsInChildren<Transform>(true);
            var head=transforms.Single(t=>t.name=="Head");
            var eyes=(transforms.Single(t=>t.name=="EyeL").position+transforms.Single(t=>t.name=="EyeR").position)*.5f;
            var facing=eyes-head.position;facing.y=0;
            if(facing.sqrMagnitude<.01f)throw new InvalidOperationException("Familiar face basis is invalid");
            model.transform.rotation=Quaternion.FromToRotation(facing.normalized,actor.transform.forward)*model.transform.rotation;
            // Preserve the original meter scale; the ears/hood extend above the gameplay capsule.
            var hand=model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="HandR");
            if(!hand)throw new InvalidOperationException("Imported familiar lacks HandR bone");
            var staff=art.InstantiateModel("hero_staff_world",hand);
            staff.transform.position=hand.position+actor.transform.forward*.085f-Vector3.up*.025f;
            staff.transform.rotation=actor.transform.rotation*Quaternion.Euler(0,0,-5);
            // FBX generic bones can carry a centimetre-to-metre scale
            // (this source imports with 100 on the armature). Attach at
            // real-world scale, not at an arbitrary local scale.
            var hs=hand.lossyScale;
            staff.transform.localScale=new Vector3(.90f/Mathf.Abs(hs.x),.90f/Mathf.Abs(hs.y),.90f/Mathf.Abs(hs.z));
            StaffRelic.UseElementalMaterial(staff,art.Material("StaffCrystal"));
            var relic=staff.AddComponent<StaffRelic>();
            var a=actor.AddComponent<ArcaneActor>();a.visual=visual.transform;a.pose=actor.AddComponent<FamiliarPose>();a.staffRelic=relic;
            var saved=PrefabUtility.SaveAsPrefabAsset(actor,Baked+"Prefabs/ArcaneFamiliar.prefab").GetComponent<ArcaneActor>();
            Object.DestroyImmediate(actor);return saved;
        }
        [MenuItem("Brawl Arcano/Build Foundation (regenerate Baked)")]
        public static void Build(){
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode first");
            if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            if(!Directory.Exists(Generated+"Models"))throw new DirectoryNotFoundException("Execute python3 tools/unity_pipeline/pipeline.py prepare a partir da raiz");
            foreach(var dir in new[]{"Materials","Settings","Settings/Reflections","Art","Art/Terrain","Data","Data/Spells","Data/Arenas","Prefabs","Scenes"})Folder(Baked+dir);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ConfigureUrp();
            // Temporary working scene; do not modify an existing hand-authored scene.
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            removedStageVertices=0;packedStageMeshes=0;var art=BuildArt();var catalog=BuildData(art);var actor=BuildActor(art);
            Debug.Log("BRAWL PACKING "+packedStageMeshes+" visual stage meshes; removed "+removedStageVertices+" identical vertices");
            var root=new GameObject("Brawl Arcano • Training authority");var s=root.AddComponent<TrainingSession>();
            s.catalog=catalog;s.art=art;s.actorPrefab=actor;
            s.graphics=root.AddComponent<GraphicsQuality>();
            s.graphics.high=Load<UniversalRenderPipelineAsset>(Baked+"Settings/ArcaneURP.asset");
            s.graphics.medium=Load<UniversalRenderPipelineAsset>(Baked+"Settings/ArcaneURPMedium.asset");
            s.graphics.potato=Load<UniversalRenderPipelineAsset>(Baked+"Settings/ArcaneURPPotato.asset");
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(ArcaneCamera));camera.tag="MainCamera";
            s.cameraRig=camera.GetComponent<ArcaneCamera>();s.cameraRig.view=camera.GetComponent<Camera>();s.graphics.cameraRig=s.cameraRig;
            camera.transform.position=new Vector3(25,18,25);camera.transform.LookAt(new Vector3(0,2,0));s.cameraRig.view.fieldOfView=78;
            var cameraData=s.cameraRig.view.GetUniversalAdditionalCameraData();cameraData.renderPostProcessing=true;cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var sun=new GameObject("Citadel sun",typeof(Light));var light=sun.GetComponent<Light>();light.type=LightType.Directional;
            light.color=C("#ffc98c");light.intensity=1.8f;light.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(36,-29,0);
            s.atmosphere=new GameObject("Per-arena atmosphere",typeof(MapAtmosphere)).GetComponent<MapAtmosphere>();s.atmosphere.sun=light;
            s.effects=new GameObject("Arcane effects & pooled audio",typeof(ArcaneFx)).GetComponent<ArcaneFx>();
            s.hud=new GameObject("Original grimoire & HUD",typeof(TrainingHud)).GetComponent<TrainingHud>();
            var volume=new GameObject("Atmospheric color",typeof(Volume)).GetComponent<Volume>();volume.isGlobal=true;
            var profile=Asset<VolumeProfile>(Baked+"Settings/PostProfile.asset");
            if(!profile.TryGet<Bloom>(out var bloom)){bloom=profile.Add<Bloom>(true);AssetDatabase.AddObjectToAsset(bloom,profile);}
            bloom.intensity.Override(.43f);bloom.threshold.Override(1.05f);bloom.scatter.Override(.55f);
            if(!profile.TryGet<Tonemapping>(out var tone)){tone=profile.Add<Tonemapping>(true);AssetDatabase.AddObjectToAsset(tone,profile);}tone.mode.Override(TonemappingMode.ACES);
            if(!profile.TryGet<ColorAdjustments>(out var grade)){grade=profile.Add<ColorAdjustments>(true);AssetDatabase.AddObjectToAsset(grade,profile);}
            grade.postExposure.Override(.12f);grade.contrast.Override(8);grade.saturation.Override(2);
            volume.sharedProfile=profile;s.atmosphere.grading=volume;EditorUtility.SetDirty(profile);
            var sky=MaterialAsset("CitadelSky","BrawlArcano/SeamlessPanorama");sky.SetTexture("_MainTex",art.skyPanorama);RenderSettings.skybox=sky;
            s.gameObject.AddComponent<ReviewCapture>();
            // Lobby camera also sees the actual native arena in Play; no duplicate preview colliders.
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Inspect();Debug.Log("BRAWL UNITY FOUNDATION GENERATED — 24 spells / 6 arena prefabs / original familiar / Training scene");
        }
        [Serializable] sealed class ArenaInspection{public string id;public int renderers,meshFilters,structures,terrainSectors,stagedStructures,libraryPlacements,visualSlabs;public long triangles,meshVertices,stageVertices,nonEmptySubmeshes,shadowProxyVertices,shadowProxyTriangles;public int shadowBatches,shadowSlotsAvoided;public string terrainFingerprint;}
        [Serializable] sealed class Inspection{public ArenaInspection[] byArena;public int spells,arenas,models,structures,rigBones,terrainSectors,reinforcedSectors,stagedStructures,libraryModels,libraryPlacements,terraceColliders,citadelRenderers;public long citadelTriangles;public string scene;}
        [MenuItem("Brawl Arcano/Inspect Foundation")]
        // Hash exact baked floor/terrace collision buffers, independent of art.
        // This is a regression fingerprint, not a multiplayer/network hash.
        static string TerrainFingerprint(ArenaRuntime arena){
            ulong hash=14695981039346656037UL;
            void Add(int n){unchecked{hash^=(uint)n;hash*=1099511628211UL;}}
            void MeshData(MeshCollider c){
                var m=c.sharedMesh;var v=m.vertices;var t=m.triangles;Add(v.Length);Add(t.Length);
                foreach(var p in v){Add(BitConverter.SingleToInt32Bits(p.x));Add(BitConverter.SingleToInt32Bits(p.y));Add(BitConverter.SingleToInt32Bits(p.z));}
                foreach(var n in t)Add(n);
            }
            foreach(var t in arena.terrain.OrderBy(x=>x.name,StringComparer.Ordinal)){
                Add(t.reinforced?1:0);MeshData(t.collision);
            }
            foreach(var c in arena.terraces.OfType<MeshCollider>().OrderBy(x=>x.name,StringComparer.Ordinal))MeshData(c);
            return hash.ToString("x16");
        }
        public static void Inspect(){
            var data=Load<GameCatalog>(Baked+"Data/GameCatalog.asset");var art=Load<ArtCatalog>(Baked+"Data/ArtCatalog.asset");
            GameData.Validate(data.Book);
            int structures=0,terrainSectors=0,reinforcedSectors=0,stagedStructures=0,libraryPlacements=0,terraceColliders=0,citadelRenderers=0;long citadelTriangles=0;
            var arenaStats=new List<ArenaInspection>();
            foreach(var a in data.arenas){
                GameData.Validate(a.spec);var ar=a.prefab.GetComponent<ArenaRuntime>();
                if(!ar||ar.structures.Length!=a.spec.structures.Length)throw new InvalidOperationException("Invalid prefab "+a.spec.id);
                foreach(var st in ar.structures)if(!st.collision||!st.visual)throw new InvalidOperationException("Missing structure collision "+st.spec.id);
                structures+=ar.structures.Length;
                stagedStructures+=ar.structures.Count(st=>st.HasStages);
                terrainSectors+=ar.terrain.Length;reinforcedSectors+=ar.terrain.Count(t=>t.reinforced);
                var proxies=ar.terrain.Where(t=>t.shadowBatch).Select(t=>t.shadowBatch.proxy).ToArray();
                var proxySet=new HashSet<MeshFilter>(proxies);
                var filters=ar.GetComponentsInChildren<MeshFilter>(true).Where(f=>!proxySet.Contains(f)).ToArray();
                long tri=0;foreach(var mf in filters)if(mf.sharedMesh)for(int i=0;i<mf.sharedMesh.subMeshCount;i++)tri+=(long)mf.sharedMesh.GetIndexCount(i)/3;
                var metrics=new ArenaInspection{id=a.spec.id,renderers=ar.GetComponentsInChildren<Renderer>(true).Length-proxies.Length,meshFilters=filters.Length,
                    structures=ar.structures.Length,stagedStructures=ar.structures.Count(st=>st.HasStages),terrainSectors=ar.terrain.Length,libraryPlacements=ar.libraryPlacements,triangles=tri};
                metrics.shadowBatches=proxies.Length;metrics.shadowSlotsAvoided=ar.terrain.Where(t=>t.shadowBatch).Sum(t=>t.shadowBatch.mergedSlots-1);
                metrics.shadowProxyVertices=proxies.Sum(f=>(long)f.sharedMesh.vertexCount);
                metrics.shadowProxyTriangles=proxies.Sum(f=>(long)f.sharedMesh.GetIndexCount(0)/3);
                metrics.visualSlabs=ar.terrain.Sum(t=>t.visualSlabCount);metrics.terrainFingerprint=TerrainFingerprint(ar);
                metrics.meshVertices=filters.Where(x=>x.sharedMesh).Sum(x=>(long)x.sharedMesh.vertexCount);
                metrics.stageVertices=ar.terrain.Sum(t=>t.stages.Sum(m=>(long)m.vertexCount));
                metrics.nonEmptySubmeshes=filters.Where(x=>x.sharedMesh).Sum(x=>Enumerable.Range(0,x.sharedMesh.subMeshCount).Count(i=>x.sharedMesh.GetIndexCount(i)>0));
                arenaStats.Add(metrics);
                if(a.spec.id=="island"){
                    libraryPlacements=ar.libraryPlacements;terraceColliders=ar.terraces.Length;
                    citadelRenderers=metrics.renderers;citadelTriangles=metrics.triangles;
                }
                foreach(var t in ar.terrain)if(!t.collision||!t.surface||t.stages.Length!=3||t.stages.Any(m=>!m))throw new InvalidOperationException("Invalid terrain sector "+t.name);
            }
            var actor=Load<GameObject>(Baked+"Prefabs/ArcaneFamiliar.prefab");
            var skin=actor.GetComponentInChildren<SkinnedMeshRenderer>();if(!skin||skin.bones.Length<17)throw new InvalidOperationException("Familiar skin/rig missing");
            if(!File.Exists(ScenePath))throw new FileNotFoundException(ScenePath);
            var results=new Inspection{byArena=arenaStats.ToArray(),spells=data.spells.Length,arenas=data.arenas.Length,models=art.models.Length,structures=structures,rigBones=skin.bones.Length,terrainSectors=terrainSectors,reinforcedSectors=reinforcedSectors,stagedStructures=stagedStructures,libraryModels=art.models.Count(m=>m.key.StartsWith("lib_")),libraryPlacements=libraryPlacements,terraceColliders=terraceColliders,citadelRenderers=citadelRenderers,citadelTriangles=citadelTriangles,scene=ScenePath};
            var output=Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName,"art-review/unity-migration");Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"unity-inspection.json"),JsonUtility.ToJson(results,true));
            // Verify the visible front direction of the actual placed scan
            // after FBX axis conversion and the fitting hierarchy.
            var volcano=data.Arena("volcano").prefab;
            var cut=volcano.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name.StartsWith("Biome · lib_volcanic_cliff_cut_"));
            if(cut){
                var mf=cut.GetComponentInChildren<MeshFilter>(true);var normals=mf.sharedMesh.normals;var sum=Vector3.zero;
                foreach(var n in normals)sum+=mf.transform.TransformDirection(n);
                var radial=new Vector3(cut.position.x,0,cut.position.z).normalized;
                if(normals.Length>0){sum/=normals.Length;Debug.Log("BRAWL CLIFF FRONT "+sum.ToString("F3")+" radial dot "+Vector3.Dot(radial,sum));}
            }
            Debug.Log("BRAWL INSPECT "+JsonUtility.ToJson(results));
        }
        [Serializable] sealed class BuildFileRow{public string path,role;public long size;}
        [Serializable] sealed class NativeBuildSummary{public long bytes;public string compression;public bool development;public double seconds;public BuildFileRow[] files;}
        public static void BuildPlayer(){
            Inspect();var target=EditorUserBuildSettings.activeBuildTarget;
            var dir=Path.GetFullPath("Builds");Directory.CreateDirectory(dir);
            var path=Environment.GetEnvironmentVariable("BRAWL_BUILD_PATH")??Path.Combine(dir,target==BuildTarget.StandaloneOSX?"BrawlArcano.app":target==BuildTarget.StandaloneWindows64?"BrawlArcano.exe":"BrawlArcano.x86_64");
            if(target!=BuildTarget.StandaloneOSX&&target!=BuildTarget.StandaloneWindows64&&target!=BuildTarget.StandaloneLinux64)throw new InvalidOperationException("Select an installed desktop target in Build Profiles");
            PlayerSettings.enableFrameTimingStats=true;
            var compression=Environment.GetEnvironmentVariable("BRAWL_BUILD_COMPRESSION")??"lz4hc";
            if(compression!="lz4hc"&&compression!="lz4"&&compression!="none")throw new InvalidOperationException("BRAWL_BUILD_COMPRESSION must be lz4hc, lz4 or none");
            bool development=Environment.GetEnvironmentVariable("BRAWL_DEVELOPMENT_BUILD")=="1";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var options=compression=="lz4hc"?BuildOptions.CompressWithLz4HC:compression=="lz4"?BuildOptions.CompressWithLz4:BuildOptions.None;
            if(development)options|=BuildOptions.Development;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=path,target=target,options=options|BuildOptions.DetailedBuildReport});
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
            var files=report.GetFiles().Select(f=>new BuildFileRow{path=f.path,size=(long)f.size,role=f.role}).OrderByDescending(f=>f.size).ToArray();
            var summary=new NativeBuildSummary{bytes=(long)report.summary.totalSize,compression=compression,development=development,seconds=report.summary.totalTime.TotalSeconds,files=files};
            File.WriteAllText(Path.Combine(Directory.GetParent(Application.dataPath).Parent.FullName,"art-review/unity-migration/native-build-report.json"),JsonUtility.ToJson(summary,true));
            Debug.Log("BRAWL BUILD "+path+" / "+report.summary.totalSize+" bytes");
        }
    }
}
#endif
