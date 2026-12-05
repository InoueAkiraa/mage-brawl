using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.Gameplay {
    /// <summary>Native, phase-controlled review of the very same event
    /// director used by the match. No offline compositing. Frame timing
    /// is real wall time while the review controls simulation timestamps.</summary>
    public static class LiveEventReviewCapture {
        [Serializable] sealed class Phase {
            public string phase,screenshot;public float elapsed,intensity,gravity,friction;
            public int objects,uniqueTriangles;public Vector4 cloud,gust;
        }
        [Serializable] sealed class Report {
            public string mode,arena,eventId,renderer,device,screenshot,quality;public int width,height,frames,matchSeed,collidersBefore,collidersAfter;
            public float medianMs,p90Ms,p99Ms,baselineMs;public bool restored;
            public Phase[] phases;public NativeProfile.Report beforePerformance,performance;
        }
        static string Other(string path,string suffix)=>Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+suffix+".png");
        static IEnumerator Save(string path){
            if(File.Exists(path))File.Delete(path);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&(!File.Exists(path)||new FileInfo(path).Length<1024);i++)yield return null;
            if(!File.Exists(path)||new FileInfo(path).Length<1024)throw new IOException("Native event capture missing: "+path);
        }
        static Phase Snapshot(TrainingSession s,string phase,string file){
            var f=s.LiveEvent;
            return new Phase{phase=phase,screenshot=Path.GetFileName(file),elapsed=f.Elapsed,intensity=f.Intensity,
                gravity=s.MatchGravity,friction=s.LiveEvents.Friction,objects=s.LiveEvents.VisibleObjects,uniqueTriangles=s.LiveEvents.MeshTriangles,
                cloud=Shader.GetGlobalVector("_ArcaneLiveCloud"),gust=Shader.GetGlobalVector("_ArcaneSkyGust")};
        }
        static float P(List<float> f,float p){f.Sort();return f[Mathf.Clamp(Mathf.CeilToInt(f.Count*p)-1,0,f.Count-1)];}
        public static IEnumerator Run(TrainingSession s,string mode,string path,string[] args){
            string id=mode=="sky-event-tide"?"sky_tide":mode=="sky-event-leviathans"?"sky_leviathans":mode=="sky-event-windturn"?"sky_windturn":"";
            var spec=LiveEventCatalog.Find(id);
            if(spec==null||s.ArenaId!=spec.Arena){Debug.LogError("Unknown event review: "+mode);Application.Quit(4);yield break;}
            int frames=30;
            var arg=args.FirstOrDefault(a=>a.StartsWith("--review-frames=",StringComparison.Ordinal));
            if(arg!=null&&int.TryParse(arg.Substring(16),out var count))frames=Mathf.Clamp(count,8,120);
            s.ReviewControlled=true;s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate,401);
            yield return new WaitForFixedUpdate();
            var feet=new Vector3(5.3f,0,1.2f);
            if(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var floor))feet.y=floor+.16f;
            s.Local.Respawn(feet);s.cameraRig.LookAt(new Vector3(-16,3.5f,0));
            yield return null;yield return null;
            s.enabled=false; // controlled camera; timeline comes from the real authority
            s.cameraRig.Present(.033f);s.hud.Refresh(false);
            yield return null;yield return null;
            var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;var baseDensity=RenderSettings.fogDensity;
            var baseSun=s.atmosphere.sun.intensity;var baseCloud=Shader.GetGlobalVector("_ArcaneCloudParams");
            int colliderCount=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            var phaseRows=new List<Phase>();var beforeTimes=new List<float>();var activeTimes=new List<float>();
            string quality=GraphicsQuality.Key(s.graphics.Current);
            NativeProfile.Report baseline;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){yield return null;beforeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();}
                baseline=prof.Finish(s,quality);
            }
            var before=Other(path,"before");yield return Save(before);phaseRows.Add(Snapshot(s,"before",before));
            float start=s.Clock;
            if(!s.TryReviewLiveEvent(id)){Debug.LogError("Director rejected review event");Application.Quit(5);yield break;}
            s.SampleLiveEventForReview(start+spec.Warning*.86f);s.hud.Refresh(false);
            yield return null;yield return null;
            var warning=Other(path,"warning");yield return Save(warning);phaseRows.Add(Snapshot(s,"warning",warning));
            float middle=start+spec.Warning+spec.Duration*.48f;
            s.SampleLiveEventForReview(middle);s.hud.Refresh(false);yield return null;yield return null;
            NativeProfile.Report activeProfile;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){
                    s.SampleLiveEventForReview(middle+i/30f);s.hud.Refresh(false);
                    yield return null;activeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();
                }
                activeProfile=prof.Finish(s,quality);
            }
            yield return Save(path);phaseRows.Add(Snapshot(s,"active",path));
            // Separate cinematic angle at the same active phase, with no
            // HUD/staff hiding the actual horizon or scenery interaction.
            var cam=s.cameraRig.transform;var pos=cam.position;var rot=cam.rotation;
            cam.position=mode=="sky-event-windturn"?new Vector3(19,9,18):new Vector3(18,9,20);
            cam.LookAt(mode=="sky-event-leviathans"?new Vector3(-83,42,-8):(mode=="sky-event-windturn"?new Vector3(-50,20,-8):new Vector3(-24,1,-8)));
            var staff=s.cameraRig.StaffMount;if(staff)staff.gameObject.SetActive(false);s.hud.gameObject.SetActive(false);
            yield return null;yield return null;var wide=Other(path,"wide");yield return Save(wide);phaseRows.Add(Snapshot(s,"wide",wide));
            cam.position=pos;cam.rotation=rot;if(staff)staff.gameObject.SetActive(true);s.hud.gameObject.SetActive(true);
            s.SampleLiveEventForReview(start+spec.Warning+spec.Duration+spec.Recovery*.55f);s.hud.Refresh(false);
            yield return null;yield return null;var recovery=Other(path,"recovery");yield return Save(recovery);phaseRows.Add(Snapshot(s,"recovery",recovery));
            s.SampleLiveEventForReview(start+spec.Total+.05f);s.hud.Refresh(false);yield return null;yield return null;
            var after=Other(path,"after");yield return Save(after);phaseRows.Add(Snapshot(s,"after",after));
            int afterCount=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            bool restored=!s.LiveEvent.IsActive&&s.atmosphere.ActiveLiveEvent==""&&s.atmosphere.ActiveWeather==""&&s.MatchGravity==1
                &&RenderSettings.skybox==baseSky&&RenderSettings.fogColor==baseFog&&RenderSettings.fogDensity==baseDensity
                &&Mathf.Abs(s.atmosphere.sun.intensity-baseSun)<.001f&&Shader.GetGlobalVector("_ArcaneCloudParams")==baseCloud
                &&Shader.GetGlobalVector("_ArcaneLiveCloud")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneSkyGust")==Vector4.zero
                &&colliderCount==afterCount&&!s.Arena.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Live event presentation"));
            var report=new Report{mode=mode,arena=s.ArenaId,eventId=id,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,
                screenshot=path,quality=quality,width=Screen.width,height=Screen.height,frames=frames,matchSeed=s.MatchSeed,
                baselineMs=P(beforeTimes,.5f),medianMs=P(activeTimes,.5f),p90Ms=P(activeTimes,.9f),p99Ms=P(activeTimes,.99f),
                restored=restored,collidersBefore=colliderCount,collidersAfter=afterCount,phases=phaseRows.ToArray(),beforePerformance=baseline,performance=activeProfile};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("LIVE_EVENT_REVIEW "+id+" "+quality+" restored="+restored);
            s.BackToLobby();Application.Quit(restored?0:6);
        }
    }
}
