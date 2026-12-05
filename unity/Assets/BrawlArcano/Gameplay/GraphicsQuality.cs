using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BrawlArcano.Player;

namespace BrawlArcano.Gameplay {
    public enum GraphicsTier { Potato=0, Medium=1, High=2 }

    /// <summary>Presentation only. Changes render assets and cosmetic budgets,
    /// never match authority, ground/cover, telegraph or input. Review overrides
    /// do not rewrite the player's saved preference.</summary>
    public sealed class GraphicsQuality:MonoBehaviour {
        public const string PreferenceKey="BrawlArcano.GraphicsTier.v1";
        public UniversalRenderPipelineAsset potato,medium,high;
        public ArcaneCamera cameraRig;
        public GraphicsTier Current{get;private set;}=GraphicsTier.High;
        public static GraphicsTier Active{get;private set;}=GraphicsTier.High;
        public event Action<GraphicsTier> Changed;
        public static string Label(GraphicsTier q)=>q==GraphicsTier.Potato?"BATATA":q==GraphicsTier.Medium?"MÉDIO":"ALTO";
        public static string Key(GraphicsTier q)=>q==GraphicsTier.Potato?"potato":q==GraphicsTier.Medium?"medium":"high";
        public static float CosmeticDensity=>Active==GraphicsTier.Potato?.48f:Active==GraphicsTier.Medium?.76f:1;
        public static int CosmeticCount(int n,int minimum=1)=>Mathf.Min(n,Mathf.Max(minimum,Mathf.RoundToInt(n*CosmeticDensity)));
        public static AntialiasingMode CameraAA=>Active==GraphicsTier.Potato?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        public static bool TryParse(string text,out GraphicsTier q){
            q=GraphicsTier.High;
            switch(text.ToLowerInvariant()){
                case "potato":case "batata":q=GraphicsTier.Potato;return true;
                case "medium":case "medio":case "médio":q=GraphicsTier.Medium;return true;
                case "high":case "alto":q=GraphicsTier.High;return true;
                default:return false;
            }
        }
        public UniversalRenderPipelineAsset Asset(GraphicsTier q)=>q==GraphicsTier.Potato?potato:q==GraphicsTier.Medium?medium:high;
        public void Initialize(){
            var q=(GraphicsTier)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey,(int)GraphicsTier.High),0,2);
            foreach(var arg in Environment.GetCommandLineArgs())if(arg.StartsWith("--graphics=",StringComparison.Ordinal)&&TryParse(arg.Substring(11),out var parsed))q=parsed;
            Apply(q,false);
        }
        public void Apply(GraphicsTier q,bool persist=true){
            var asset=Asset(q);
            if(!asset)throw new InvalidOperationException("Build Foundation: graphic profile is missing");
            Current=Active=q;
            if(QualitySettings.renderPipeline!=asset)QualitySettings.renderPipeline=asset;
            QualitySettings.globalTextureMipmapLimit=q==GraphicsTier.Potato?2:q==GraphicsTier.Medium?1:0;
            QualitySettings.lodBias=q==GraphicsTier.Potato?.55f:q==GraphicsTier.Medium?.78f:1;
            Shader.SetGlobalFloat("_ArcaneCloudQuality",q==GraphicsTier.Potato?.42f:q==GraphicsTier.Medium?.70f:1);
            if(cameraRig){
                if(cameraRig.view)cameraRig.view.GetUniversalAdditionalCameraData().antialiasing=CameraAA;
                if(cameraRig.WeaponCamera)cameraRig.WeaponCamera.GetUniversalAdditionalCameraData().antialiasing=CameraAA;
            }
            if(persist){PlayerPrefs.SetInt(PreferenceKey,(int)q);PlayerPrefs.Save();}
            Changed?.Invoke(q);
        }
        void OnDestroy(){
            // PlayMode scene reloads must not leak a previous test's profile.
            if(high)QualitySettings.renderPipeline=high;
            QualitySettings.globalTextureMipmapLimit=0;QualitySettings.lodBias=1;
            Shader.SetGlobalFloat("_ArcaneCloudQuality",1);Active=GraphicsTier.High;
        }
    }
}
