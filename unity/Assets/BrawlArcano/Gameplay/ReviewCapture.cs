using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
namespace BrawlArcano.Gameplay {
    /// <summary>Desktop-player review harness. Never claims a headless rendering as a screenshot.</summary>
    public sealed class ReviewCapture:MonoBehaviour {
        [Serializable] sealed class Report{public string mode,renderer,device;public int width,height,frames;public float medianMs,p90Ms,p99Ms;public string screenshot;}
        IEnumerator Start(){
            var args=Environment.GetCommandLineArgs();
            var capture=args.FirstOrDefault(a=>a.StartsWith("--capture=",StringComparison.Ordinal));
            if(string.IsNullOrEmpty(capture))yield break;
            string path=Path.GetFullPath(capture.Substring("--capture=".Length));Directory.CreateDirectory(Path.GetDirectoryName(path));
            string mode=(args.FirstOrDefault(a=>a.StartsWith("--review=",StringComparison.Ordinal))??"--review=lobby").Substring(9);
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null){Debug.LogError("Review requires a real graphics output (do not use -nographics).");Application.Quit(2);yield break;}
            yield return null; // wait until the scene's regular Start has initialized
            var s=GetComponent<TrainingSession>();
            if(mode=="combat")s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate);
            yield return new WaitForSecondsRealtime(3);
            var frames=new List<float>(90);
            for(int i=0;i<90;i++){yield return null;frames.Add(Time.unscaledDeltaTime*1000);}
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&!File.Exists(path);i++)yield return null;
            frames.Sort();float Percentile(float p)=>frames[Mathf.Clamp(Mathf.CeilToInt(frames.Count*p)-1,0,frames.Count-1)];
            var report=new Report{mode=mode,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,frames=frames.Count,medianMs=Percentile(.5f),p90Ms=Percentile(.9f),p99Ms=Percentile(.99f),screenshot=File.Exists(path)?path:"MISSING"};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("BRAWL REVIEW "+JsonUtility.ToJson(report));
            Application.Quit(File.Exists(path)?0:3);
        }
    }
}
