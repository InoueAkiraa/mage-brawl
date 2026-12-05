using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.World;
using UnityEngine;

namespace BrawlArcano.Gameplay {
    /// <summary>Phase-controlled rendering of real ritual authority, including
    /// charged invocation, marked impacts and natural expiry. All pixels come
    /// from the actual desktop player, not a composited preview.</summary>
    public static class RitualReviewCapture {
        [Serializable] sealed class Phase {
            public string phase,screenshot,weather;
            public float strength,gravity,friction;public bool running;
            public int incoming,marks,confirmed,weatherObjects,weatherTriangles,frostSlots;
            public Vector4 sky,source;
        }
        [Serializable] sealed class Report {
            public string mode,arena,ritualId,renderer,device,screenshot,quality;
            public int width,height,frames,collidersBefore,collidersAfter,initialMarks,confirmedImpacts;
            public bool restored,damagePreserved,sourcePreserved;
            public float damageHp,terrainHp,actorHp,medianMs,p90Ms,p99Ms,baselineMs;
            public Phase[] phases;public NativeProfile.Report beforePerformance,performance;
        }
        static string Other(string path,string suffix)=>Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+suffix+".png");
        static IEnumerator Save(string path){
            if(File.Exists(path))File.Delete(path);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&(!File.Exists(path)||new FileInfo(path).Length<1024);i++)yield return null;
            if(!File.Exists(path)||new FileInfo(path).Length<1024)throw new IOException("Native ritual screenshot missing "+path);
        }
        static float P(List<float> f,float p){f.Sort();return f[Mathf.Clamp(Mathf.CeilToInt(f.Count*p)-1,0,f.Count-1)];}
        static Phase Snapshot(TrainingSession s,string label,string file,int confirmed){
            return new Phase{phase=label,screenshot=Path.GetFileName(file),weather=s.atmosphere.ActiveWeather,
                strength=s.atmosphere.WeatherStrength,running=s.Ritual.running,gravity=s.Ritual.Gravity,friction=s.Ritual.Friction,
                incoming=s.Ritual.IncomingMeteors,marks=s.Ritual.PendingMarks,confirmed=confirmed,
                weatherObjects=s.atmosphere.WeatherObjects,weatherTriangles=s.atmosphere.WeatherTriangles,
                frostSlots=s.atmosphere.FrostedSlots,sky=Shader.GetGlobalVector("_ArcaneRitualSky"),source=Shader.GetGlobalVector("_ArcaneRitualSourceDir")};
        }
        static void CameraPose(TrainingSession s,Vector3 target,Vector3 offset,float fov,bool cinematic){
            var rig=s.cameraRig;rig.view.fieldOfView=fov;
            rig.StaffMount.gameObject.SetActive(!cinematic);s.hud.gameObject.SetActive(!cinematic);
            rig.transform.position=target+offset;rig.transform.LookAt(target);
        }
        public static IEnumerator Run(TrainingSession s,string mode,string path,string[] args){
            string id=mode.Substring("ritual-review-".Length);
            if(s.catalog.Ritual(id)==null){Debug.LogError("Unknown ritual review "+id);Application.Quit(4);yield break;}
            int frames=30;
            var arg=args.FirstOrDefault(a=>a.StartsWith("--review-frames=",StringComparison.Ordinal));
            if(arg!=null&&int.TryParse(arg.Substring(16),out var count))frames=Mathf.Clamp(count,8,120);
            s.ReviewControlled=true;s.Begin(GameData.Elements,id,401);yield return new WaitForFixedUpdate();
            // Keep the actual camera and viewmodel attached, then prevent
            // unrelated bots/combat from obscuring the controlled timeline.
            var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;var baseDensity=RenderSettings.fogDensity;
            var baseSun=s.atmosphere.sun.intensity;var baseSource=-s.atmosphere.sun.transform.forward;
            var baseAmbient=RenderSettings.ambientSkyColor;var baseReflection=RenderSettings.customReflectionTexture;
            var baseCloud=Shader.GetGlobalVector("_ArcaneCloudParams");int colliders=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            float StructHp()=>s.Arena.structures.Sum(x=>x.Hp);
            float TileHp()=>s.Arena.terrain.Sum(x=>x.Hp);
            float ActorHp()=>s.Actors.Sum(a=>a.State.Hp);
            float hp0=StructHp(),tile0=TileHp(),actor0=ActorHp();
            // Position first person from the actual map's level and toward
            // its central encounter rather than a synthetic background.
            Vector3 feet=s.ArenaId switch{
                "island"=>new Vector3(12.15f,0,8.35f),"sky"=>new Vector3(5.3f,0,1.2f),
                "forest"=>new Vector3(13.3f,0,13.5f),"glacier"=>new Vector3(6,0,3),
                "volcano"=>new Vector3(13.6f,0,6),"traps"=>new Vector3(13.1f,0,10),_=>s.Local.transform.position};
            if(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var floor))feet.y=floor+.16f;else feet=s.Local.transform.position;
            s.Local.Respawn(feet);s.cameraRig.LookAt(new Vector3(0,4.6f,0));yield return null;yield return null;
            s.enabled=false;s.cameraRig.Present(.033f);s.hud.Refresh(false);yield return null;yield return null;
            var fp=s.cameraRig.transform.position;var fr=s.cameraRig.transform.rotation;float fov0=s.cameraRig.view.fieldOfView;
            var phases=new List<Phase>();var beforeTimes=new List<float>();var activeTimes=new List<float>();string quality=GraphicsQuality.Key(s.graphics.Current);
            NativeProfile.Report baseline;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){yield return null;beforeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();}
                baseline=prof.Finish(s,quality);
            }
            int confirmed=0;Vector3 firstImpact=Vector3.zero;
            s.Magic.ImpactConfirmed+=(a,p,spell)=>{if(a==s.Local){if(confirmed==0)firstImpact=p;confirmed++;}};
            var before=Other(path,"before");yield return Save(before);phases.Add(Snapshot(s,"before",before,confirmed));
            for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
            float announce=s.Clock;
            if(!s.Ritual.TryStart(s.Local,announce,s.Remaining)){Debug.LogError("Ritual rejected");Application.Quit(5);yield break;}
            float start=s.Ritual.ImpactStartsAt,end=s.Ritual.EndsAt;int marks=s.Ritual.PendingMarks;var first=s.Ritual.FirstMark;
            // Actual announcement weather and approach before any damage.
            s.Ritual.Tick(Mathf.Lerp(announce,start,.78f));s.hud.Refresh(false);yield return null;yield return null;
            var warning=Other(path,"warning");yield return Save(warning);phases.Add(Snapshot(s,"warning",warning,confirmed));
            var approach=Other(path,"approach");
            CameraPose(s,first+Vector3.up*(id=="meteorfall"?22f:7f),new Vector3(24,-3,26),72,true);
            yield return null;yield return null;yield return Save(approach);phases.Add(Snapshot(s,"approach",approach,confirmed));
            // Frame the actual first impact before advancing the same mark.
            CameraPose(s,first+Vector3.up*2.8f,new Vector3(9,5,11),68,true);
            s.Ritual.Tick(start+.02f);yield return null;yield return null;
            var hit=Other(path,"impact");yield return Save(hit);phases.Add(Snapshot(s,"impact",hit,confirmed));
            if(confirmed==0||Vector3.Distance(firstImpact,first)>.1f){Debug.LogError("No authoritative first ritual impact");Application.Quit(6);yield break;}
            s.cameraRig.transform.position=fp;s.cameraRig.transform.rotation=fr;s.cameraRig.view.fieldOfView=fov0;
            s.cameraRig.StaffMount.gameObject.SetActive(true);s.hud.gameObject.SetActive(true);
            float mid=start+1.45f;
            NativeProfile.Report active;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){s.Ritual.Tick(mid+i/30f);s.hud.Refresh(false);yield return null;activeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();}
                active=prof.Finish(s,quality);
            }
            yield return Save(path);phases.Add(Snapshot(s,"active",path,confirmed));
            // Large-scale horizon with real geometry and atmosphere.
            if(id=="meteorfall"||id=="astral_shift"){
                var pos=new Vector3(17,9,19);
                var target=pos+(baseSource+Vector3.up*.10f).normalized*60;
                CameraPose(s,target,pos-target,80,true);
            }else CameraPose(s,new Vector3(0,4,0),new Vector3(22,4,23),76,true);
            var wide=Other(path,"wide");yield return null;yield return null;yield return Save(wide);phases.Add(Snapshot(s,"wide",wide,confirmed));
            s.cameraRig.transform.position=fp;s.cameraRig.transform.rotation=fr;s.cameraRig.view.fieldOfView=fov0;
            s.cameraRig.StaffMount.gameObject.SetActive(true);s.hud.gameObject.SetActive(true);
            // Visit the remaining marks in order without inventing damage
            // or restoring HP afterward. End envelope is sampled naturally.
            for(float t=mid+frames/30f;t<end-.75f;t+=.20f)s.Ritual.Tick(t);
            s.Ritual.Tick(end-.75f);float hp1=StructHp(),tile1=TileHp(),actor1=ActorHp();s.hud.Refresh(false);
            var recovery=Other(path,"recovery");yield return null;yield return null;yield return Save(recovery);phases.Add(Snapshot(s,"recovery",recovery,confirmed));
            s.Ritual.Tick(end+.02f);s.hud.Refresh(false);yield return null;yield return null;
            var after=Other(path,"after");yield return Save(after);phases.Add(Snapshot(s,"after",after,confirmed));
            bool sourcePreserved=Vector3.Angle(-s.atmosphere.sun.transform.forward,baseSource)<.01f;
            int afterColliders=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            bool damagePreserved=Mathf.Abs(StructHp()-hp1)<.01f&&Mathf.Abs(TileHp()-tile1)<.01f&&Mathf.Abs(ActorHp()-actor1)<.01f;
            bool restored=s.Ritual.ActiveId==""&&!s.Ritual.running&&s.Ritual.PendingMarks==0&&s.Ritual.IncomingMeteors==0&&s.atmosphere.ActiveWeather==""&&
                s.atmosphere.WeatherStrength==0&&s.atmosphere.FrostedSlots==0&&RenderSettings.skybox==baseSky&&RenderSettings.fogColor==baseFog&&
                RenderSettings.fogDensity==baseDensity&&Mathf.Abs(s.atmosphere.sun.intensity-baseSun)<.001f&&RenderSettings.ambientSkyColor==baseAmbient&&
                RenderSettings.customReflectionTexture==baseReflection&&Shader.GetGlobalVector("_ArcaneCloudParams")==baseCloud&&
                Shader.GetGlobalVector("_ArcaneRitualSky")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneRitualSourceDir")==Vector4.zero&&
                sourcePreserved&&damagePreserved&&afterColliders==colliders;
            var report=new Report{mode=mode,arena=s.ArenaId,ritualId=id,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,
                screenshot=path,quality=quality,width=Screen.width,height=Screen.height,frames=frames,collidersBefore=colliders,collidersAfter=afterColliders,
                initialMarks=marks,confirmedImpacts=confirmed,restored=restored,damagePreserved=damagePreserved,sourcePreserved=sourcePreserved,
                damageHp=hp0-hp1,terrainHp=tile0-tile1,actorHp=actor0-actor1,baselineMs=P(beforeTimes,.5f),medianMs=P(activeTimes,.5f),
                p90Ms=P(activeTimes,.9f),p99Ms=P(activeTimes,.99f),phases=phases.ToArray(),beforePerformance=baseline,performance=active};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("RITUAL REVIEW "+id+" "+quality+" hits="+confirmed+" restored="+restored);
            s.BackToLobby();Application.Quit(restored&&confirmed==marks?0:7);
        }
    }
}
