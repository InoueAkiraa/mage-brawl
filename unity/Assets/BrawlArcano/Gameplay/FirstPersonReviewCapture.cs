using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace BrawlArcano.Gameplay {
    /// <summary>Native desktop review of the actual controller, cast authority,
    /// weapon camera, grip pivots and HUD; no cloned prop or mock UI.</summary>
    public static class FirstPersonReviewCapture {
        [Serializable] class Frame {
            public string name,file,gesture;public float pulse,grip,gait,land,dash,crystalX,crystalY,hp,mana;public bool confirmed;public string focusSpell;public int sparks;
        }
        [Serializable] class Report {
            public string arena,renderer,device,quality;public int width,height;public bool isolatedCamera,allGestures,allScreens;
            public float walked,lookLag,maxLookLag;public Frame[] frames;public HudProof[] hudProofs;
        }
        [Serializable] class HudProof {
            public string phase,health,mana,selected,metadata,status,ritual,clock;
            public bool stateMatches,paintingsMatch,safeText,centeredReticle,scoreMatches;
            public int slots,visibleTexts;public float minCriticalTextPx,selectedCooldown;
            public float medianMs,p90Ms,p99Ms;public NativeProfile.Report performance;
        }
        static HudProof InspectHud(TrainingSession s,string phase){
            var state=s.Local.State;
            // Read the actual visible widgets after a rendered frame, not a separate mock.
            Text[] labels=s.hud.GetComponentsInChildren<Text>(false);
            Text Find(string id)=>labels.SingleOrDefault(t=>t.name==id);
            string Value(string id)=>Find(id)?.text??"";
            var r=new HudProof{phase=phase,health=Value("Vitality value"),mana=Value("Essence value"),
                selected=Value("Selected spell"),metadata=Value("Selected spell state"),
                status=Value("Physical and elemental status"),ritual=Value("Ritual charge"),clock=Value("Clock")};
            int sec=Mathf.CeilToInt(s.Remaining);
            r.stateMatches=r.health==Mathf.CeilToInt(state.Hp).ToString()&&r.mana==Mathf.FloorToInt(state.Mana).ToString()
                &&r.selected==s.SelectedSpell.spec.name&&r.clock==$"{sec/60:00}:{sec%60:00}"
                &&!string.IsNullOrEmpty(r.metadata)&&!string.IsNullOrEmpty(r.ritual)
                &&(phase!="status"||(state.Burn>.05f&&r.status.Contains("QUEIMANDO")));
            r.paintingsMatch=true;r.safeText=true;r.minCriticalTextPx=float.MaxValue;
            var corners=new Vector3[4];var safe=Screen.safeArea;
            bool Inside(RectTransform rect){rect.GetWorldCorners(corners);return corners.All(c=>{
                var p=RectTransformUtility.WorldToScreenPoint(null,c);
                return p.x>=safe.xMin-.5f&&p.x<=safe.xMax+.5f&&p.y>=safe.yMin-.5f&&p.y<=safe.yMax+.5f;
            });}
            foreach(var t in labels){
                if(string.IsNullOrEmpty(t.text))continue;
                r.visibleTexts++;r.safeText&=Inside(t.rectTransform);
                if(t.name=="Vitality value"||t.name=="Essence value"||t.name=="Selected spell"||
                    t.name=="Selected spell state"||t.name=="Ritual charge"||t.name=="Clock")
                    r.minCriticalTextPx=Mathf.Min(r.minCriticalTextPx,t.fontSize*t.rectTransform.lossyScale.y);
            }
            for(int i=0;i<8;i++){
                var slot=s.hud.GetComponentsInChildren<RectTransform>(false).SingleOrDefault(t=>t.name=="Grimoire seal "+(i+1));
                if(!slot){r.paintingsMatch=false;continue;}
                r.slots++;r.safeText&=Inside(slot);
                var images=slot.GetComponentsInChildren<Image>(false);
                var paint=images.SingleOrDefault(x=>x.name=="Original spell painting");
                var mask=images.SingleOrDefault(x=>x.name=="Time left • radial ink");
                var spell=s.catalog.Spell(s.SpellIdAtSlot(s.Local,i));
                float rem=Mathf.Clamp01(state.Remaining(spell.spec.id,s.Clock)/spell.spec.cooldown);
                r.paintingsMatch&=paint&&paint.sprite==spell.illustration&&mask&&Mathf.Abs(mask.fillAmount-rem)<.02f
                    &&Value("Key "+i)==(i+1).ToString();
                if(i==s.Selected&&mask)r.selectedCooldown=mask.fillAmount;
            }
            var aim=s.hud.GetComponentsInChildren<RectTransform>(false).SingleOrDefault(t=>t.name=="Arcane aim reticle");
            if(aim){var p=RectTransformUtility.WorldToScreenPoint(null,aim.position);
                r.centeredReticle=Vector2.Distance(p,new Vector2(Screen.width*.5f,Screen.height*.5f))<1.1f;}
            // The score tab is exercised separately by the grimoire lifecycle
            // route. Here ordinary play must not leak the scoreboard.
            r.scoreMatches=Find("Scores")==null;
            return r;
        }
        static IEnumerator MeasureHud(TrainingSession s,HudProof r){
            var times=new List<float>(8);using(var profile=new NativeProfile(s)){
                for(int i=0;i<8;i++){
                    double start=Time.realtimeSinceStartupAsDouble;
                    yield return new WaitForEndOfFrame();yield return null;
                    times.Add((float)((Time.realtimeSinceStartupAsDouble-start)*1000));
                    profile.Sample();
                }
                r.performance=profile.Finish(s,GraphicsQuality.Key(s.graphics.Current));
            }
            times.Sort();r.medianMs=times[3];r.p90Ms=times[7];r.p99Ms=times[7];
        }
        static IEnumerator Save(TrainingSession s,string output,string name,List<Frame> frames,bool confirmed=false,Action onCapture=null){
            string file=Path.Combine(Path.GetDirectoryName(output),Path.GetFileNameWithoutExtension(output)+"-"+name+".png");
            if(File.Exists(file))File.Delete(file);
            yield return new WaitForEndOfFrame();
            var cam=s.cameraRig;var core=cam.StaffMount.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="StaffCore");
            var p=cam.WeaponCamera.WorldToViewportPoint(core.position);
            frames.Add(new Frame{name=name,file=file,gesture=cam.Gesture.ToString(),confirmed=confirmed,pulse=cam.Pose.CastPulse,
                grip=cam.Relic.GripWeight,gait=cam.Pose.Gait,land=cam.Pose.Land,dash=cam.Pose.Dash,crystalX=p.x,crystalY=p.y,
                hp=s.Local.State.Hp,mana=s.Local.State.Mana,focusSpell=cam.Focus.LastSpell,sparks=cam.Focus.ParticleCount});
            onCapture?.Invoke();
            ScreenCapture.CaptureScreenshot(file);
            for(int i=0;i<60&&!File.Exists(file);i++)yield return null;
            if(!File.Exists(file))throw new IOException("Missing viewmodel review "+file);
        }
        static bool Lane(TrainingSession s,out Vector3 start,out Vector3 direction){
            start=Vector3.zero;direction=Vector3.forward;float best=-1;
            foreach(float radius in new[]{12f,16f,20f,23f})for(int j=0;j<24;j++){
                var radial=Quaternion.Euler(0,j*15,0)*Vector3.forward;
                var p=radial*radius;
                foreach(var dir in new[]{Vector3.Cross(Vector3.up,radial),-Vector3.Cross(Vector3.up,radial),-radial}){
                    float clearance=99;bool valid=true;
                    for(int step=0;step<=5;step++){
                        var q=p+dir*step;
                        if(!s.Arena.TryFloor(q.x,q.z,s.Clock,out _)){valid=false;break;}
                        foreach(var st in s.Arena.structures)if(st.IsAlive)clearance=Mathf.Min(clearance,ArenaMath.SurfaceDistance(st.spec,q.x,q.z));
                        foreach(var other in s.Actors)if(other!=s.Local)clearance=Mathf.Min(clearance,Vector3.Distance(q,other.transform.position));
                    }
                    if(valid&&clearance>best){best=clearance;start=p;direction=dir;}
                }
            }
            if(best<1.6f||!s.Arena.TryFloor(start.x,start.z,s.Clock,out float y))return false;
            start.y=y+.10f;return true;
        }
        public static IEnumerator Run(TrainingSession s,string output,bool compact=false){
            Time.captureFramerate=30;s.ReviewControlled=true;
            string[] loadout={"fire_meteor","water","thunder","rock_quake","ice_freeze","gravity","wind_leap","light"};
            s.Begin(loadout,s.catalog.presets[0].ultimate);yield return null;
            var cam=s.cameraRig;var a=s.Local;var frames=new List<Frame>();var gestures=new HashSet<StaffGesture>();var hudProofs=new List<HudProof>();
            var feet=s.ArenaId=="island"?new Vector3(12.15f,0,8.35f):s.ArenaId=="forest"?new Vector3(4,0,9.4f):s.ArenaId=="glacier"?new Vector3(7,0,4.5f):s.Arena.Spawn(0);
            if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var floor)){Application.Quit(4);yield break;}
            feet.y=floor+.13f;
            Vector3 aim=s.ArenaId=="forest"?new Vector3(0,3.2f,-10):new Vector3(0,3.8f,0);
            IEnumerator Reset(int slot,Vector3 p,Vector3 look){
                // Isolated diagnostic cases: use the actual match reset paths
                // so an earlier meteor, wall or debris never contaminates the
                // next gesture. Ordinary gameplay keeps all those effects.
                s.Magic.Reset();s.effects.ResetEffects();
                foreach(var tile in s.Arena.terrain)tile.Restore();
                foreach(var st in s.Arena.structures)st.ApplyHp(st.spec.hp,s.Clock,Color.clear);
                a.Respawn(p);cam.ResetLook();cam.LookAt(look);s.SelectSpellSlot(slot);
                for(int i=0;i<6;i++)yield return new WaitForFixedUpdate();
            }
            yield return Reset(0,feet,aim);HudProof idleProof=null;
            yield return Save(s,output,"idle",frames,false,compact?()=>idleProof=InspectHud(s,"idle"):null);
            if(compact){hudProofs.Add(idleProof);yield return MeasureHud(s,idleProof);}
            bool isolated=cam.WeaponCamera&&cam.WeaponCamera.GetUniversalAdditionalCameraData().clearDepth&&
                cam.WeaponCamera.cullingMask==(1<<ArcaneCamera.ViewmodelLayer)&&
                (cam.view.cullingMask&(1<<ArcaneCamera.ViewmodelLayer))==0&&cam.Relic.HasGrip;
            float walked=0,lag=0,maxLag=0;
            if(!compact){
                if(!Lane(s,out var lane,out var forward)){Debug.LogError("No clear first-person review lane");Application.Quit(5);yield break;}
                yield return Reset(1,lane,lane+forward*12+Vector3.up*1.5f);
                var initial=a.transform.position;
                for(int i=0;i<19;i++){
                    yield return new WaitForFixedUpdate();a.Step(forward,false,false,Time.fixedDeltaTime,s.Clock,1,1,s.Arena);
                }
                walked=Vector3.Distance(initial,a.transform.position);yield return Save(s,output,"stride",frames);
                cam.Look(new Vector2(410,-95));yield return null;
                lag=Mathf.Abs(LookDynamics.Delta(cam.LookState.Yaw,cam.LookState.TargetYaw));maxLag=Mathf.Max(lag,maxLag);
                yield return Save(s,output,"turn",frames);
                yield return Reset(1,lane,lane+forward*12+Vector3.up*1.5f);
                a.Step(forward,false,true,Time.fixedDeltaTime,s.Clock,1,1,s.Arena);
                yield return null;yield return Save(s,output,"dash",frames);
                yield return Reset(1,lane,lane+forward*12+Vector3.up*1.5f);
                a.Impulse(Vector3.up*4.4f,s.Clock,false);
                bool airborne=false;for(int i=0;i<48;i++){yield return new WaitForFixedUpdate();if(!a.Controller.isGrounded)airborne=true;else if(airborne)break;}
                yield return null;yield return Save(s,output,"landing",frames);
                // Each of the six gestures is triggered by a real equipped
                // spell; no synthetic cast animations are rendered.
                var checks=new[]{(1,"thrust"),(0,"heave"),(3,"sweep"),(4,"brace"),(7,"invocation"),(6,"leap")};
                foreach(var entry in checks){
                    yield return Reset(entry.Item1,lane,lane+forward*13+Vector3.up*1.4f);
                    var spell=s.SelectedSpell;bool ok=false;
                    // The real wall placement has narrow clearance rules.
                    // Search candidate points if the canonical target is blocked.
                    for(int j=0;j<12&&!ok;j++){
                        var dir=Quaternion.Euler(0,j*30,0)*forward;var point=a.transform.position+dir*(spell.spec.type=="wall"?5.4f:9.5f);
                        if(s.Arena.TryFloor(point.x,point.z,s.Clock,out var y))point.y=y+1.15f;
                        cam.LookAt(point);ok=s.Magic.TryCast(a,spell,point,s.Clock);
                    }
                    if(!ok){Debug.LogError("First-person cast rejected "+spell.spec.id);Application.Quit(6);yield break;}
                    gestures.Add(cam.Gesture);
                    yield return null;yield return Save(s,output,entry.Item2,frames,true);
                    if(entry.Item1==1){
                        for(int i=0;i<6;i++)yield return null;
                        yield return Save(s,output,"recovery",frames,true);
                    }
                }
            }
            // Real HP, mana, status and cooldown fields. A controlled test
            // hit makes the HUD's changing values directly visible.
            yield return Reset(1,feet,aim);
            var water=s.SelectedSpell;bool cast=s.Magic.TryCast(a,water,a.transform.position+cam.FlatForward*9+Vector3.up*1.3f,s.Clock);
            a.State.Hit(s.catalog.Spell("fire").spec,22,"review-hit",s.Clock);a.State.CreditKill(false);
            yield return null;HudProof statusProof=null;
            yield return Save(s,output,"status",frames,cast,compact?()=>statusProof=InspectHud(s,"status"):null);
            if(compact){hudProofs.Add(statusProof);yield return MeasureHud(s,statusProof);}
            var report=new Report{arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,
                width=Screen.width,height=Screen.height,quality=GraphicsQuality.Key(s.graphics.Current),isolatedCamera=isolated,allGestures=compact||gestures.Count==6,allScreens=frames.All(f=>File.Exists(f.file)),
                walked=walked,lookLag=lag,maxLookLag=maxLag,frames=frames.ToArray(),hudProofs=hudProofs.ToArray()};
            File.WriteAllText(Path.ChangeExtension(output,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("BRAWL FIRST PERSON REVIEW "+JsonUtility.ToJson(report));
            bool actualHud=!compact||hudProofs.Count==2&&hudProofs.All(x=>x.stateMatches&&x.paintingsMatch&&x.safeText&&x.centeredReticle&&x.scoreMatches&&x.slots==8&&x.minCriticalTextPx>=9)&&hudProofs[1].selectedCooldown>0;
            Application.Quit(isolated&&report.allGestures&&report.allScreens&&(compact||walked>.5f)&&cast&&actualHud?0:7);
        }
    }
}
