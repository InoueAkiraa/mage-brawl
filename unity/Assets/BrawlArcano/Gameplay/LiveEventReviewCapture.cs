using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.VFX;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace BrawlArcano.Gameplay {
    /// <summary>Native, phase-controlled review of the very same event
    /// director used by the match. No offline compositing. Frame timing
    /// is real wall time while the review controls simulation timestamps.</summary>
    public static class LiveEventReviewCapture {
        [Serializable] sealed class Phase {
            public string phase,screenshot;public float elapsed,intensity,gravity,friction;
            public int objects,uniqueTriangles,festivalRelics,carnivalHats,carnivalCharms;public Vector4 cloud,gust,eventSky;
            public float districtDisplacement,crownAlignment,volcanicPulse;
            public string firstPersonArtifact;public string[] worldArtifacts;
        }
        [Serializable] sealed class ArtifactShot {public string artifact,screenshot;}
        [Serializable] sealed class Report {
            public string mode,arena,eventId,renderer,device,screenshot,quality;public int width,height,frames,matchSeed,collidersBefore,collidersAfter;
            public float medianMs,p90Ms,p99Ms,baselineMs;public bool restored;
            public Phase[] phases;public NativeProfile.Report beforePerformance,performance;
            public bool inspectionStarted;public float inspectionDisplacement;public string inspectionScreenshot;
            public ArtifactShot[] artifactScreenshots;
        }
        static string Other(string path,string suffix)=>Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+suffix+".png");
        static IEnumerator Save(string path){
            if(File.Exists(path))File.Delete(path);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&(!File.Exists(path)||new FileInfo(path).Length<1024);i++)yield return null;
            if(!File.Exists(path)||new FileInfo(path).Length<1024)throw new IOException("Native event capture missing: "+path);
        }
        static Phase Snapshot(TrainingSession s,string phase,string file,Dictionary<Transform,(Vector3 position,Quaternion rotation,Vector3 scale)> districts){
            var f=s.LiveEvent;
            float displacement=0;foreach(var d in districts)if(d.Key)displacement=Mathf.Max(displacement,Vector3.Distance(d.Key.localPosition,d.Value.position));
            var artifacts=s.Actors.Select(a=>a.staffRelic?a.staffRelic.FestivalArtifact:"").ToArray();
            var fp=s.cameraRig.Relic?s.cameraRig.Relic.FestivalArtifact:"";
            float alignment=s.Arena.GetComponentsInChildren<CrownAmbience>(true).Select(c=>c.EventAlignment).DefaultIfEmpty(0).Max();
            return new Phase{phase=phase,screenshot=Path.GetFileName(file),elapsed=f.Elapsed,intensity=f.Intensity,
                gravity=s.MatchGravity,friction=s.LiveEvents.Friction,objects=s.LiveEvents.VisibleObjects,uniqueTriangles=s.LiveEvents.MeshTriangles,
                cloud=Shader.GetGlobalVector("_ArcaneLiveCloud"),gust=Shader.GetGlobalVector("_ArcaneSkyGust"),eventSky=Shader.GetGlobalVector("_ArcaneEventSky"),
                districtDisplacement=displacement,crownAlignment=alignment,volcanicPulse=Shader.GetGlobalFloat("_ArcaneVolcanicPulse"),firstPersonArtifact=fp,worldArtifacts=artifacts,
                festivalRelics=artifacts.Count(n=>!string.IsNullOrEmpty(n))+(string.IsNullOrEmpty(fp)?0:1),
                carnivalHats=s.Arena.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith(ForestLiveEventVisual.HatPrefix)),
                carnivalCharms=s.Arena.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith(ForestLiveEventVisual.CharmPrefix))};
        }
        static float P(List<float> f,float p){f.Sort();return f[Mathf.Clamp(Mathf.CeilToInt(f.Count*p)-1,0,f.Count-1)];}
        public static IEnumerator Run(TrainingSession s,string mode,string path,string[] args){
            string id=mode switch {
                "sky-event-tide"=>"sky_tide","sky-event-leviathans"=>"sky_leviathans","sky-event-windturn"=>"sky_windturn",
                "citadel-event-alignment"=>"citadel_alignment","citadel-event-parade"=>"citadel_parade","citadel-event-festival"=>"citadel_festival","citadel-event-festival-classic"=>"citadel_festival",
                "glacier-event-aurora"=>"glacier_aurora","glacier-event-fracture"=>"glacier_fracture","glacier-event-giant"=>"glacier_giant",
                "volcano-event-caldera"=>"volcano_caldera","volcano-event-ash"=>"volcano_ash","volcano-event-inversion"=>"volcano_inversion",
                "forest-event-bloom"=>"forest_bloom","forest-event-walking"=>"forest_walking","forest-event-carnival"=>"forest_carnival",
                "traps-event-ghostbells"=>"sanctuary_ghostbells","traps-event-resonance"=>"sanctuary_resonance","traps-event-mirror-moon"=>"sanctuary_mirror_moon",_=>""};
            var spec=LiveEventCatalog.Find(id);
            if(spec==null||s.ArenaId!=spec.Arena){Debug.LogError("Unknown event review: "+mode);Application.Quit(4);yield break;}
            int frames=30;
            var arg=args.FirstOrDefault(a=>a.StartsWith("--review-frames=",StringComparison.Ordinal));
            if(arg!=null&&int.TryParse(arg.Substring(16),out var count))frames=Mathf.Clamp(count,8,120);
            s.ReviewControlled=true;s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate,mode=="citadel-event-festival-classic"?400:401);
            yield return new WaitForFixedUpdate();
            bool citadel=s.ArenaId=="island";var feet=s.ArenaId switch{
                "island"=>new Vector3(12.15f,0,8.35f),"sky"=>new Vector3(5.3f,0,1.2f),
                "forest"=>id=="forest_bloom"?new Vector3(3,0,-5):id=="forest_walking"?new Vector3(0,0,-8):new Vector3(4,0,9.4f),"glacier"=>new Vector3(7,0,4.5f),
                "volcano"=>new Vector3(0,0,4.8f),"traps"=>new Vector3(0,0,-4),_=>s.Arena.Spawn(0)};
            if(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var floor))feet.y=floor+.16f;else feet=s.Arena.Spawn(0);
            s.Local.Respawn(feet);s.cameraRig.LookAt(s.ArenaId switch{
                "island"=>new Vector3(0,4.2f,0),"sky"=>new Vector3(-16,3.5f,0),"forest"=>id=="forest_bloom"?new Vector3(12,3,2):id=="forest_walking"?new Vector3(0,14,55):new Vector3(0,4.1f,-12),
                "glacier"=>id=="glacier_giant"?new Vector3(-55,22,12):new Vector3(-6.2f,3.6f,0),"volcano"=>id=="volcano_inversion"?new Vector3(0,5.2f,-19.5f):new Vector3(-16,22,-68),"traps"=>id=="sanctuary_mirror_moon"?new Vector3(0,10,-33):new Vector3(0,7,-27),_=>Vector3.zero});
            yield return null;yield return null;
            s.enabled=false; // controlled camera; timeline comes from the real authority
            s.cameraRig.Present(.033f);s.hud.Refresh(false);
            yield return null;yield return null;
            var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;var baseDensity=RenderSettings.fogDensity;
            var baseSun=s.atmosphere.sun.intensity;var baseCloud=Shader.GetGlobalVector("_ArcaneCloudParams");
            var existingColliders=s.Arena.GetComponentsInChildren<Collider>(true);
            int colliderCount=existingColliders.Length;
            var colliderState=existingColliders.ToDictionary(c=>c,c=>(enabled:c.enabled,position:c.transform.position,rotation:c.transform.rotation,scale:c.transform.lossyScale));
            float structureHp=s.Arena.structures.Sum(t=>t.Hp),terrainHp=s.Arena.terrain.Sum(t=>t.Hp);
            var baseSource=-s.atmosphere.sun.transform.forward;
            var actorRendererCounts=s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).ToArray();
            int fpRendererCount=s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length;
            var districts=s.Arena.GetComponentsInChildren<Transform>(true).Where(v=>v.name.StartsWith(CitadelLiveEventVisual.DistrictPrefix,StringComparison.Ordinal))
                .ToDictionary(v=>v,v=>(position:v.localPosition,rotation:v.localRotation,scale:v.localScale));
            var artifactShots=new List<ArtifactShot>();string inspectFile="";bool inspectStarted=false;float inspectOffset=0;
            var phaseRows=new List<Phase>();var beforeTimes=new List<float>();var activeTimes=new List<float>();
            string quality=GraphicsQuality.Key(s.graphics.Current);
            NativeProfile.Report baseline;
            using(var prof=new NativeProfile(s)){
                for(int i=0;i<frames;i++){yield return null;beforeTimes.Add(Time.unscaledDeltaTime*1000);prof.Sample();}
                baseline=prof.Finish(s,quality);
            }
            var before=Other(path,"before");yield return Save(before);phaseRows.Add(Snapshot(s,"before",before,districts));
            float start=s.Clock;
            if(!s.TryReviewLiveEvent(id)){Debug.LogError("Director rejected review event");Application.Quit(5);yield break;}
            s.SampleLiveEventForReview(start+spec.Warning*.86f);s.hud.Refresh(false);
            yield return null;yield return null;
            var warning=Other(path,"warning");yield return Save(warning);phaseRows.Add(Snapshot(s,"warning",warning,districts));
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
            yield return Save(path);phaseRows.Add(Snapshot(s,"active",path,districts));
            if(id=="citadel_festival"){
                var initial=s.cameraRig.StaffMount.localPosition;inspectStarted=s.cameraRig.TryInspectArtifact();
                if(!inspectStarted){Debug.LogError("Festival inspection missing");Application.Quit(7);yield break;}
                for(int i=0;i<(mode=="citadel-event-festival-classic"?20:30);i++)s.cameraRig.Present(.035f);
                inspectOffset=Vector3.Distance(initial,s.cameraRig.StaffMount.localPosition);
                var inspect=Other(path,"inspect");yield return Save(inspect);inspectFile=Path.GetFileName(inspect);
                s.cameraRig.CancelInspect();for(int i=0;i<20;i++)s.cameraRig.Present(.035f);
            }
            // Separate cinematic angle at the same active phase, with no
            // HUD/staff hiding the actual horizon or scenery interaction.
            var cam=s.cameraRig.transform;var pos=cam.position;var rot=cam.rotation;float fov=s.cameraRig.view.fieldOfView;
            var staff=s.cameraRig.StaffMount;if(staff)staff.gameObject.SetActive(false);s.hud.gameObject.SetActive(false);
            var wide=Other(path,"wide");
            if(id=="citadel_festival"||id=="forest_carnival"){
                // Actual three remote/world magos in the match, not a
                // preview mannequin and not an isolated Blender render.
                s.cameraRig.view.fieldOfView=48;
                for(int i=1;i<s.Actors.Count;i++){
                    var a=s.Actors[i];cam.position=a.Center+a.transform.forward*(id=="forest_carnival"?3.5f:2.85f)+a.transform.right*.65f+Vector3.up*.28f;
                    cam.LookAt(a.Center+Vector3.up*(id=="forest_carnival"?.46f:.24f));
                    yield return null;yield return null;
                    var file=i==1?wide:Other(path,"artifact-"+i);
                    yield return Save(file);artifactShots.Add(new ArtifactShot{artifact=id=="forest_carnival"?"Familiar "+(i+1):a.staffRelic.FestivalArtifact,screenshot=Path.GetFileName(file)});
                }
            }else{
                if(citadel){
                    cam.position=new Vector3(31,18,28);cam.LookAt(id=="citadel_alignment"?new Vector3(-24,18,-12):new Vector3(-13,2,-8));
                }else if(s.ArenaId=="sky"){
                    cam.position=mode=="sky-event-windturn"?new Vector3(19,9,18):new Vector3(18,9,20);
                    cam.LookAt(mode=="sky-event-leviathans"?new Vector3(-83,42,-8):(mode=="sky-event-windturn"?new Vector3(-50,20,-8):new Vector3(-24,1,-8)));
                }else if(s.ArenaId=="volcano"){
                    cam.position=id=="volcano_inversion"?new Vector3(21,19,21):new Vector3(17,15,19);
                    cam.LookAt(id=="volcano_caldera"?new Vector3(-16,48,-68):id=="volcano_ash"?new Vector3(-16,31,-68):new Vector3(-10,13,-24));
                }else if(s.ArenaId=="glacier"){
                    cam.position=id=="glacier_giant"?new Vector3(20,10,5):new Vector3(21,12,24);cam.LookAt(id=="glacier_giant"?new Vector3(-50,27,13):id=="glacier_aurora"?new Vector3(-50,35,-10):new Vector3(-7,-2,0));
                }else if(s.ArenaId=="forest"){
                    cam.position=id=="forest_walking"?new Vector3(12,20,-22):new Vector3(15,10,18);cam.LookAt(id=="forest_walking"?new Vector3(0,12,65):new Vector3(12,3,2));
                }else{
                    cam.position=id=="sanctuary_resonance"?new Vector3(20,17,20):id=="sanctuary_mirror_moon"?new Vector3(5,11,20):new Vector3(10,13,15);
                    cam.LookAt(id=="sanctuary_mirror_moon"?new Vector3(0,21,-62):id=="sanctuary_resonance"?new Vector3(0,7,-7):new Vector3(0,13,-40));
                }
                yield return null;yield return null;yield return Save(wide);
            }
            phaseRows.Add(Snapshot(s,"wide",wide,districts));
            cam.position=pos;cam.rotation=rot;s.cameraRig.view.fieldOfView=fov;if(staff)staff.gameObject.SetActive(true);s.hud.gameObject.SetActive(true);
            s.SampleLiveEventForReview(start+spec.Warning+spec.Duration+spec.Recovery*.55f);s.hud.Refresh(false);
            yield return null;yield return null;var recovery=Other(path,"recovery");yield return Save(recovery);phaseRows.Add(Snapshot(s,"recovery",recovery,districts));
            s.SampleLiveEventForReview(start+spec.Total+.05f);s.hud.Refresh(false);yield return null;yield return null;
            var after=Other(path,"after");yield return Save(after);phaseRows.Add(Snapshot(s,"after",after,districts));
            int afterCount=s.Arena.GetComponentsInChildren<Collider>(true).Length;
            bool restored=!s.LiveEvent.IsActive&&s.atmosphere.ActiveLiveEvent==""&&s.atmosphere.ActiveWeather==""&&s.MatchGravity==1
                &&RenderSettings.skybox==baseSky&&RenderSettings.fogColor==baseFog&&RenderSettings.fogDensity==baseDensity
                &&Mathf.Abs(s.atmosphere.sun.intensity-baseSun)<.001f&&Shader.GetGlobalVector("_ArcaneCloudParams")==baseCloud
                &&Shader.GetGlobalVector("_ArcaneLiveCloud")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneSkyGust")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneEventSky")==Vector4.zero&&Shader.GetGlobalVector("_ArcaneEventSourceDir")==Vector4.zero
                &&colliderCount==afterCount&&colliderState.All(c=>c.Key&&c.Key.enabled==c.Value.enabled&&c.Key.transform.position==c.Value.position&&c.Key.transform.rotation==c.Value.rotation&&c.Key.transform.lossyScale==c.Value.scale)
                &&Mathf.Abs(s.Arena.structures.Sum(t=>t.Hp)-structureHp)<.01f&&Mathf.Abs(s.Arena.terrain.Sum(t=>t.Hp)-terrainHp)<.01f
                &&Vector3.Angle(-s.atmosphere.sun.transform.forward,baseSource)<.01f&&Shader.GetGlobalFloat("_ArcaneVolcanicPulse")==0
                &&s.Actors.Select(a=>a.GetComponentsInChildren<Renderer>(true).Length).SequenceEqual(actorRendererCounts)
                &&s.cameraRig.Relic.GetComponentsInChildren<Renderer>(true).Length==fpRendererCount
                &&!s.Arena.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Live event presentation"))
                &&districts.All(d=>d.Key&&d.Key.localPosition==d.Value.position&&d.Key.localRotation==d.Value.rotation&&d.Key.localScale==d.Value.scale)
                &&s.Arena.GetComponentsInChildren<CrownAmbience>(true).All(c=>c.EventAlignment==0)
                &&s.Actors.All(a=>a.staffRelic.FestivalArtifact=="")&&s.cameraRig.Relic.FestivalArtifact==""&&!s.cameraRig.Inspecting;
            var report=new Report{mode=mode,arena=s.ArenaId,eventId=id,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,
                screenshot=path,quality=quality,width=Screen.width,height=Screen.height,frames=frames,matchSeed=s.MatchSeed,
                baselineMs=P(beforeTimes,.5f),medianMs=P(activeTimes,.5f),p90Ms=P(activeTimes,.9f),p99Ms=P(activeTimes,.99f),
                restored=restored,collidersBefore=colliderCount,collidersAfter=afterCount,phases=phaseRows.ToArray(),beforePerformance=baseline,performance=activeProfile,
                inspectionStarted=inspectStarted,inspectionDisplacement=inspectOffset,inspectionScreenshot=inspectFile,artifactScreenshots=artifactShots.ToArray()};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("LIVE_EVENT_REVIEW "+id+" "+quality+" restored="+restored);
            s.BackToLobby();Application.Quit(restored?0:6);
        }
    }
}
