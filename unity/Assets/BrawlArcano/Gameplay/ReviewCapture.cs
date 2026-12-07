using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using BrawlArcano.Core;
namespace BrawlArcano.Gameplay {
    /// <summary>Desktop-player review harness. Never claims a headless rendering as a screenshot.</summary>
    public sealed class ReviewCapture:MonoBehaviour {
        [Serializable] sealed class Report{public string mode,arena,renderer,device;public int width,height,frames;public float medianMs,p90Ms,p99Ms;public string screenshot;public int rootStage=-1,winchStage=-1;public string rootTile;public bool cloudVolume;public NativeProfile.Report performance;public int stressCasts,stressImpacts,stressTicks,stressDamagedSectors;public float simulationSeconds;public string lightOrigin;public Vector3 keySource;public float panoramaRotation,keyElevation,keyAzimuth,keyAlignment;}
        [Serializable] sealed class ElementReview{public string renderer;public string[] confirmed;public string[] screenshots;public SpellPhase[] phases;}
        [Serializable] sealed class SpellPhase{public string id,flight,impact,aftermath;public int marks,vertices,draws,structureStage;public float flightVisibility;public bool accepted,confirmed;}

        [Serializable] sealed class TrapReview{public string arena,renderer,spell,trapId;public bool charged,neutralImpact;public string[] screenshots;}
        [Serializable] sealed class CameraThreat{public string name,shader;public float distance,extent,overlap;public bool cameraInside;}
        [Serializable] sealed class CameraThreatFrame{public string phase,screenshot;public float clock;public int threatCount;public CameraThreat[] nearest;}
        [Serializable] sealed class CameraTrapReport{public string arena,renderer;public bool neutralFire;public float contactDistance;public CameraThreatFrame[] frames;}
        static CameraThreatFrame CameraThreats(Camera cam,string phase,string path,float clock){
            var threats=new List<CameraThreat>();
            foreach(var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
                if(!r.enabled||!r.gameObject.activeInHierarchy||!r.sharedMaterial||r.sharedMaterial.renderQueue<3000)continue;
                var b=r.bounds;float extent=b.extents.magnitude,dist=Vector3.Distance(b.center,cam.transform.position);
                if(dist>extent+5.5f)continue;
                float minX=1,minY=1,maxX=0,maxY=0;bool ahead=false;
                for(int i=0;i<8;i++){
                    var v=cam.WorldToViewportPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                    if(v.z<=cam.nearClipPlane)continue;
                    ahead=true;minX=Mathf.Min(minX,v.x);minY=Mathf.Min(minY,v.y);maxX=Mathf.Max(maxX,v.x);maxY=Mathf.Max(maxY,v.y);
                }
                float overlap=b.Contains(cam.transform.position)?1:ahead?Mathf.Max(0,Mathf.Clamp01(maxX)-Mathf.Clamp01(minX))*Mathf.Max(0,Mathf.Clamp01(maxY)-Mathf.Clamp01(minY)):0;
                if(overlap<.005f)continue;
                threats.Add(new CameraThreat{name=r.name,shader=r.sharedMaterial.shader.name,distance=dist,extent=extent,overlap=overlap,cameraInside=b.Contains(cam.transform.position)});
            }
            return new CameraThreatFrame{phase=phase,screenshot=Path.GetFileName(path),clock=clock,threatCount=threats.Count,nearest=threats.OrderByDescending(t=>t.overlap).ThenBy(t=>t.distance).Take(14).ToArray()};
        }
        IEnumerator CaptureTrapCamera(TrainingSession s,string path){
            s.ReviewControlled=true;s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);s.hud.gameObject.SetActive(false);
            var feet=new Vector3(0,0,-4f);
            if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
            feet.y=y+.16f;s.Local.Respawn(feet);s.cameraRig.LookAt(new Vector3(0,5,-23));
            Physics.SyncTransforms();bool hit=false;float distance=0;var frames=new List<CameraThreatFrame>();var cam=s.cameraRig.view;
            s.Magic.ImpactConfirmed+=(actor,point,id)=>{if(!actor&&id=="fire"&&Vector3.Distance(s.Local.Center,point)<3.2f){hit=true;distance=Vector3.Distance(cam.transform.position,point);}};
            float deadline=Time.realtimeSinceStartup+40;
            bool flight=false;
            while(!hit&&Time.realtimeSinceStartup<deadline){
                var projectile=s.Magic.ActiveFlightVisual("fire");
                if(!flight&&projectile&&Vector3.Distance(cam.transform.position,projectile.position)<5.5f){
                    var file=Path.Combine(Path.GetDirectoryName(path),"flight.png");
                    yield return new WaitForEndOfFrame();frames.Add(CameraThreats(cam,"flight",file,s.Clock));ScreenCapture.CaptureScreenshot(file);flight=true;
                }
                yield return null;
            }
            if(!hit){Debug.LogError("Camera review: no confirmed neutral fire impact near the player");Application.Quit(6);yield break;}
            for(int i=0;i<3;i++){
                var file=i==0?path:Path.Combine(Path.GetDirectoryName(path),"after-"+i+".png");
                yield return new WaitForEndOfFrame();frames.Add(CameraThreats(cam,i==0?"impact":"aftermath-"+i,file,s.Clock));ScreenCapture.CaptureScreenshot(file);
                // Capture the same physical contact over successive real frames,
                // including the wavefront rather than selecting a flattering shot.
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.35f);
            var report=new CameraTrapReport{arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceName,neutralFire=hit,contactDistance=distance,frames=frames.ToArray()};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));Debug.Log("BRAWL CAMERA TRAP "+JsonUtility.ToJson(report));
            Application.Quit(frames.All(f=>File.Exists(Path.Combine(Path.GetDirectoryName(path),f.screenshot)))?0:3);
        }
        IEnumerator CaptureTrap(TrainingSession s,string path,string trapId){
            s.ReviewControlled=true;s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);s.hud.gameObject.SetActive(false);
            s.cameraRig.ClearActor();yield return new WaitForFixedUpdate();
            var def=s.Arena.Spec.traps.FirstOrDefault(t=>t.id==trapId);
            if(def==null){Debug.LogError("Unknown trap review "+trapId);Application.Quit(4);yield break;}
            var trap=s.Arena.structures.First(t=>t.spec.id==trapId);var view=trap.GetComponent<BrawlArcano.World.TrapObeliskView>();
            var p=trap.transform.position+Vector3.right*2.7f;
            if(!s.Arena.TryFloor(p.x,p.z,s.Clock,out var y)){Application.Quit(4);yield break;}
            s.Local.Respawn(new Vector3(p.x,y+.12f,p.z));Physics.SyncTransforms();
            s.cameraRig.transform.position=trap.transform.position+new Vector3(5.9f,3.2f,4.2f);
            s.cameraRig.transform.LookAt(trap.transform.position+Vector3.up*1.35f);
            bool neutral=false;s.Magic.ImpactConfirmed+=(a,point,id)=>{if(!a&&id==def.spell)neutral=true;};
            float deadline=Time.realtimeSinceStartup+25;
            while((!view.Armed||view.Charge<.18f)&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!view.Armed){Debug.LogError("Trap review never armed");Application.Quit(5);yield break;}
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&!File.Exists(path);i++)yield return null;
            while(!neutral&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!neutral){Debug.LogError("Trap review never confirmed neutral spell");Application.Quit(6);yield break;}
            string impact=Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-impact.png");
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(impact);
            for(int i=0;i<120&&!File.Exists(impact);i++)yield return null;
            var report=new TrapReview{arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceName,spell=def.spell,trapId=trapId,charged=true,neutralImpact=neutral,screenshots=new[]{path,impact}};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));Debug.Log("BRAWL TRAP REVIEW "+JsonUtility.ToJson(report));Application.Quit(File.Exists(path)&&File.Exists(impact)?0:3);
        }
        IEnumerator CaptureElements(TrainingSession s,string path){
            s.ReviewControlled=true;s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);s.hud.gameObject.SetActive(false);
            s.cameraRig.ClearActor();yield return new WaitForFixedUpdate();
            var names=new List<string>();var impacts=new List<string>();string current=null;
            s.Magic.ImpactConfirmed+=(actor,where,spellId)=>{if(actor==s.Local)current=spellId;};
            foreach(string id in GameData.Elements){
                s.Magic.Reset();s.effects.ResetEffects();
                foreach(var st in s.Arena.structures)st.ApplyHp(st.spec.hp,s.Clock,Color.clear);
                Vector3 feet=new Vector3(18,0,0);if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Debug.LogError("Invalid element review floor");Application.Quit(4);yield break;}
                feet.y=y+.18f;s.Local.Respawn(feet);
                var point=s.Arena.structures[1].transform.position+Vector3.up*1.3f;
                var center=id=="light"?feet+Vector3.up*.8f:new Vector3(13.9f,1.2f,0);
                s.cameraRig.transform.position=center+new Vector3(6.3f,2.5f,5.8f);
                s.cameraRig.transform.LookAt(center);
                current=null;if(!s.Magic.TryCast(s.Local,s.catalog.Spell(id),point,s.Clock)){Debug.LogError("Element review cast rejected "+id);Application.Quit(4);yield break;}
                float deadline=Time.realtimeSinceStartup+10;
                while(current!=id&&Time.realtimeSinceStartup<deadline)yield return null;
                if(current!=id){Debug.LogError("Element review missing impact "+id);Application.Quit(5);yield break;}
                impacts.Add(id);
                yield return new WaitForSecondsRealtime(.10f);
                string file=Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+id+".png");
                yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(file);
                for(int i=0;i<120&&!File.Exists(file);i++)yield return null;
                if(!File.Exists(file)){Application.Quit(3);yield break;}names.Add(file);
                yield return new WaitForSecondsRealtime(.25f);
            }
            var report=new ElementReview{renderer=SystemInfo.graphicsDeviceName,confirmed=impacts.ToArray(),screenshots=names.ToArray()};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("BRAWL ELEMENT REVIEW "+JsonUtility.ToJson(report));Application.Quit(0);
        }
        string ReviewFile(string path,string suffix)=>Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+suffix+".png");
        IEnumerator SaveFrame(string file){
            if(File.Exists(file))File.Delete(file);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(file);
            for(int i=0;i<120&&!File.Exists(file);i++)yield return null;
        }
        void FrameImpact(TrainingSession s,Vector3 point,Vector3 feet,float radius,bool thunder){
            var direction=feet-point;direction.y=0;if(direction.sqrMagnitude<1)direction=new Vector3(.8f,0,.6f);
            direction.Normalize();
            float distance=Mathf.Max(3.6f,radius*1.55f);
            Vector3 center=point+Vector3.up*(thunder?1.55f:Mathf.Max(.42f,radius*.19f));
            Vector3 chosen=point+direction*distance+Vector3.Cross(Vector3.up,direction)*distance*.55f+Vector3.up*(distance*.62f+.65f);
            float score=-1;
            for(int i=0;i<8;i++){
                var side=Quaternion.Euler(0,30+i*45,0)*direction;
                var candidate=point+side*distance*1.12f+Vector3.up*(distance*.62f+.65f);
                if(Physics.CheckSphere(candidate,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                var ray=center-candidate;
                float sight=Physics.Raycast(candidate,ray.normalized,out var obstruction,ray.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?obstruction.distance/ray.magnitude:1;
                if(sight>score){chosen=candidate;score=sight;}
                if(sight>=.96f)break;
            }
            s.cameraRig.transform.position=chosen;s.cameraRig.transform.LookAt(center);
        }
        Vector3 ClearProjectileApproach(TrainingSession s,BrawlArcano.Data.SpellAsset spell,Vector3 target,Vector3 fallback){
            // Find a real clear approach to the column, not an exhibition mesh
            // or a shot frozen at its tiny first-person muzzle scale.
            float best=-1;Vector3 result=fallback;
            for(int k=0;k<24;k++){
                var side=Quaternion.Euler(0,k*15,0)*Vector3.forward;
                var probe=target+side*9.8f;
                if(!s.Arena.TryFloor(probe.x,probe.z,s.Clock,out var y))continue;
                probe.y=y+.10f;
                if(Physics.OverlapCapsule(probe+Vector3.up*.45f,probe+Vector3.up*1.38f,.36f).Any(c=>c.GetComponentInParent<BrawlArcano.World.StructureView>()))continue;
                var flat=target-probe;flat.y=0;flat.Normalize();
                var origin=probe+Vector3.up*Mathf.Max(1.3f,spell.spec.radius+.09f)+flat*.8f;
                var delta=target-origin;float max=delta.magnitude;
                var hits=Physics.SphereCastAll(origin,Mathf.Max(.03f,spell.spec.radius),delta.normalized,max,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                float clear=max;
                foreach(var h in hits)if(!h.collider.GetComponentInParent<BrawlArcano.Player.ArcaneActor>())clear=Mathf.Min(clear,h.distance);
                if(clear>best){best=clear;result=probe;}
            }
            return result;
        }
        float FrameProjectile(TrainingSession s,Transform shot,float radius){
            var center=shot.position;var forward=shot.forward;var horizontal=Vector3.ProjectOnPlane(forward,Vector3.up).normalized;
            if(horizontal.sqrMagnitude<.01f)horizontal=Vector3.forward;
            float size=Mathf.Max(.88f,radius*1.9f)*Mathf.Max(.72f,shot.localScale.x);
            var target=center-forward*size*.35f;
            var candidates=s.Arena.GetComponentsInChildren<MeshRenderer>();
            float best=-1,visibility=0;Vector3 chosen=center+Vector3.Cross(Vector3.up,horizontal)*size*2.6f+Vector3.up*size;
            // Test the actual visible arena bounds as well as physical proxies.
            // The camera must not sit inside a non-colliding crystal, foliage,
            // trim or a partially destroyed decorative renderer.
            var angles=new[]{85f,-85f,110f,-110f,60f,-60f,135f,-135f,35f,-35f,155f,-155f,180f,0f};
            foreach(float angle in angles)for(int height=0;height<3;height++){
                var offset=Quaternion.Euler(0,angle,0)*horizontal;
                var pos=center+offset*size*(2.65f+height*.20f)+Vector3.up*size*(.60f+height*.55f);
                if(Physics.CheckSphere(pos,.28f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                var delta=target-pos;float len=delta.magnitude;var ray=new Ray(pos,delta.normalized);
                float clear=Physics.Raycast(ray,out var obstruction,len,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?obstruction.distance/len:1;
                bool inside=false;
                foreach(var renderer in candidates){
                    if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                    var b=renderer.bounds;
                    if(b.size.sqrMagnitude>2500)continue;
                    b.Expand(.13f);
                    if(b.Contains(pos)){inside=true;break;}
                    if(b.IntersectRay(ray,out var dist)&&dist<len*.90f)clear=Mathf.Min(clear,dist/len);
                }
                if(inside)continue;
                float side=Mathf.Abs(Mathf.Sin(angle*Mathf.Deg2Rad));
                float score=clear+.06f*side-.01f*height;
                if(score>best){best=score;chosen=pos;visibility=clear;}
            }
            s.cameraRig.transform.position=chosen;s.cameraRig.transform.LookAt(target);
            return visibility;
        }
        IEnumerator CaptureSpellbook(TrainingSession s,string path,bool refined=false,bool flightOnly=false){
            // Fixed presentation clock lets CPU rasterizers capture an equivalent
            // animation phase rather than skipping effects on slow machines.
            Time.captureFramerate=15;s.ReviewControlled=true;
            var names=new List<string>();var impacts=new List<string>();var phases=new List<SpellPhase>();
            string selection=Environment.GetCommandLineArgs().FirstOrDefault(x=>x.StartsWith("--review-spells=",StringComparison.Ordinal));
            var selected=selection==null?null:new HashSet<string>(selection.Substring("--review-spells=".Length).Split(','));
            foreach(var spell in s.catalog.spells){
                string id=spell.spec.id;
                if(selected!=null&&!selected.Contains(id))continue;
                if(flightOnly&&spell.spec.type!="projectile"&&spell.spec.type!="lob")continue;
                s.BackToLobby();yield return null;
                s.Begin(new[]{id},s.catalog.presets[0].ultimate);s.hud.gameObject.SetActive(false);
                s.cameraRig.ClearActor();yield return new WaitForFixedUpdate();
                var target=s.Arena.structures[1].transform.position+Vector3.up*Mathf.Max(1.3f,spell.spec.radius+.22f);
                var feet=new Vector3(18,0,0);
                if(refined&&(spell.spec.type=="projectile"||spell.spec.type=="lob"))feet=ClearProjectileApproach(s,spell,target,feet);
                if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
                feet.y=y+.10f;s.Local.Respawn(feet);Physics.SyncTransforms();
                for(int i=0;i<14&&!s.Local.Controller.isGrounded;i++)yield return new WaitForFixedUpdate();
                bool confirmed=false;Vector3 point=target;
                s.Magic.ImpactConfirmed+=(actor,where,spellId)=>{if(actor==s.Local&&spellId==id&&!confirmed){confirmed=true;point=where;}};
                var phase=new SpellPhase{id=id};bool accepted=false;
                if(spell.spec.type=="wall"){
                    for(int i=0;i<16&&!accepted;i++){
                        var aim=feet+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*5.5f;
                        accepted=s.Magic.TryCast(s.Local,spell,aim,s.Clock);
                    }
                }else accepted=s.Magic.TryCast(s.Local,spell,target,s.Clock);
                if(!accepted){Debug.LogError("Spellbook cast rejected "+id);Application.Quit(4);yield break;}
                phase.accepted=accepted;
                if(refined&&(spell.spec.type=="projectile"||spell.spec.type=="lob")){
                    // Real shot from the simulation, after one physics tick.
                    Transform shot=null;
                    for(int tick=0;tick<20;tick++){
                        yield return new WaitForFixedUpdate();
                        shot=s.Magic.ActiveFlightVisual(id);
                        if(shot&&(shot.localScale.x>=.70f||confirmed))break;
                        if(!shot&&confirmed)break;
                    }
                    if(shot){
                        Time.timeScale=0;phase.flightVisibility=FrameProjectile(s,shot,spell.spec.radius);
                        phase.flight=ReviewFile(path,id+"-flight");yield return SaveFrame(phase.flight);
                        if(File.Exists(phase.flight))names.Add(phase.flight);Time.timeScale=1;
                    }
                }
                if(flightOnly){
                    if(string.IsNullOrEmpty(phase.flight)||!File.Exists(phase.flight)){Debug.LogError("Actual flight missing "+id);Application.Quit(4);yield break;}
                    phases.Add(phase);Debug.Log("BRAWL FLIGHT CONFIRMED "+id+" visibility "+phase.flightVisibility);continue;
                }
                float deadline=Time.realtimeSinceStartup+45;
                while(!confirmed&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!confirmed){Debug.LogError("Spellbook impact missing "+id);Application.Quit(5);yield break;}
                float radius=Mathf.Max(1.05f,spell.spec.radius,spell.spec.aoe,spell.spec.zone?.radius??0,spell.spec.wall?.width*.5f??0);
                FrameImpact(s,point,feet,radius,spell.spec.element=="thunder");
                yield return null;yield return null;yield return null;
                string file=ReviewFile(path,id);yield return SaveFrame(file);
                if(!File.Exists(file)){Application.Quit(3);yield break;}
                names.Add(file);impacts.Add(id);phase.impact=file;phase.confirmed=true;
                if(refined){
                    yield return new WaitForSeconds(1.43f);
                    phase.aftermath=ReviewFile(path,id+"-aftermath");yield return SaveFrame(phase.aftermath);
                    if(!File.Exists(phase.aftermath)){Application.Quit(3);yield break;}
                    names.Add(phase.aftermath);phase.marks=s.effects.Residue.Count;phase.vertices=s.effects.Residue.VertexBudget;phase.draws=s.effects.Residue.DrawBudget;
                    phase.structureStage=s.Arena.structures[1].DamageStage;
                }
                phases.Add(phase);
                Debug.Log("BRAWL SPELLBOOK CONFIRMED "+id+" point "+point);
            }
            var report=new ElementReview{renderer=SystemInfo.graphicsDeviceName,confirmed=impacts.ToArray(),screenshots=names.ToArray(),phases=phases.ToArray()};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));Application.Quit(0);
        }
        [Serializable] sealed class RitualReview {public string renderer,arena;public string[] confirmed,screenshots;public bool restored;}
        IEnumerator CaptureRituals(TrainingSession s,string path){
            Time.captureFramerate=15;s.ReviewControlled=true;
            var names=new List<string>();var confirmed=new List<string>();
            bool restored=true;
            foreach(var ritual in s.catalog.ultimates){
                s.BackToLobby();yield return null;
                s.Begin(GameData.Elements,ritual.id);s.hud.gameObject.SetActive(false);s.cameraRig.ClearActor();yield return new WaitForFixedUpdate();
                var baseSky=RenderSettings.skybox;var baseFog=RenderSettings.fogColor;
                for(int i=0;i<s.catalog.combat.ultimateKills;i++)s.Local.State.CreditKill(false);
                bool hit=false;Vector3 point=Vector3.zero;
                s.Magic.ImpactConfirmed+=(a,p,id)=>{if(a==s.Local&&!hit){point=p;hit=true;}};
                if(!s.Ritual.TryStart(s.Local,s.Clock,s.Remaining)){Debug.LogError("Ritual gate rejected "+ritual.id);Application.Quit(4);yield break;}
                s.cameraRig.transform.position=new Vector3(22,13,25);s.cameraRig.transform.LookAt(new Vector3(0,4,0));
                yield return null;yield return null;
                string warning=ReviewFile(path,ritual.id+"-warning");yield return SaveFrame(warning);names.Add(warning);
                float deadline=Time.realtimeSinceStartup+70;
                while((!s.Ritual.running||!hit)&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!hit||s.atmosphere.ActiveWeather!=ritual.id){Debug.LogError("Ritual weather/impact missing "+ritual.id);Application.Quit(5);yield break;}
                // Framing a real marked impact from inside the arena; then a
                // separate wide view of the same running match's sky.
                FrameImpact(s,point,new Vector3(10,0,5),6.5f,false);
                yield return null;yield return null;yield return null;
                string actual=ReviewFile(path,ritual.id+"-impact");yield return SaveFrame(actual);names.Add(actual);
                if(s.ArenaId=="sky"){
                    s.cameraRig.transform.position=new Vector3(18,10,22);
                    s.cameraRig.transform.LookAt(new Vector3(0,1.5f,-6));
                }else{
                    s.cameraRig.transform.position=new Vector3(23,6.8f,25);
                    s.cameraRig.transform.LookAt(ritual.id=="astral_shift"?new Vector3(2,15,-18):new Vector3(0,8,-5));
                }
                yield return null;
                string weather=ReviewFile(path,ritual.id+"-weather");yield return SaveFrame(weather);names.Add(weather);
                if(ritual.id=="frost_age"&&s.atmosphere.FrostedSlots<=0){Debug.LogError("No frost coating");Application.Quit(5);yield break;}
                s.Ritual.Clear();
                restored&=s.atmosphere.ActiveWeather==""&&RenderSettings.skybox==baseSky&&RenderSettings.fogColor==baseFog&&!s.Ritual.running;
                if(s.ArenaId=="sky"){var cloud=Shader.GetGlobalVector("_ArcaneCloudParams");restored&=cloud.x>.5f&&Mathf.Abs(cloud.z-1)<.001f;}
                confirmed.Add(ritual.id);Debug.Log("BRAWL RITUAL CONFIRMED "+ritual.id);
            }
            var report=new RitualReview{renderer=SystemInfo.graphicsDeviceName,arena=s.ArenaId,confirmed=confirmed.ToArray(),screenshots=names.ToArray(),restored=restored};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));Application.Quit(restored&&names.All(File.Exists)?0:3);
        }
        [Serializable] sealed class MineralReview{public string arena,renderer,material,shader,screenshot,owner;}
        IEnumerator CaptureMineral(TrainingSession s,string path){
            s.ReviewControlled=true;s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);s.hud.gameObject.SetActive(false);
            s.cameraRig.ClearActor();yield return new WaitForFixedUpdate();
            var st=s.Arena.structures.Where(x=>x.spec.kind=="crystal"&&x.IsAlive)
                .OrderBy(x=>Vector3.Distance(x.transform.position,s.Local.transform.position)).FirstOrDefault();
            if(!st){Debug.LogError("No mineral owner on "+s.ArenaId);Application.Quit(4);yield break;}
            var material=st.visual.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials)
                .FirstOrDefault(m=>m&&(m.shader.name=="BrawlArcano/AstralGem"||m.name.Contains("Crystal")||m.name.Contains("GlacierFrostEdge")));
            if(!material){Debug.LogError("No crystalline material on "+st.name);Application.Quit(4);yield break;}
            var center=st.transform.position+Vector3.up*st.spec.h*.57f;
            FrameImpact(s,center,s.Local.transform.position,Mathf.Max(1,st.spec.r),false);
            yield return null;yield return null;yield return SaveFrame(path);
            var report=new MineralReview{arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceName,material=material.name,shader=material.shader.name,screenshot=Path.GetFileName(path),owner=st.spec.id};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));Application.Quit(File.Exists(path)?0:3);
        }
        IEnumerator CaptureStress(TrainingSession s,string path,string[] args){
            // Actual fixed-tick authority, real mana/cooldowns/projectiles,
            // native wall clock. No fixed presentation clock or forced impacts.
            s.ReviewControlled=true;s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);
            var feet=s.ArenaId=="island"?new Vector3(18,0,0):s.Arena.Spawn(0);
            if(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var floor))feet.y=floor+.16f;
            s.Local.Respawn(feet);Physics.SyncTransforms();
            var target=s.Arena.structures.OrderBy(t=>Mathf.Abs(Vector3.Distance(t.transform.position,feet)-13)).First();
            var targetPoint=target.transform.position+Vector3.up*1.4f;s.cameraRig.LookAt(targetPoint);
            int count=s.Actors.Count,casts=0,impacts=0,ticks=0;
            var next=new float[count];var slot=new int[count];
            for(int i=0;i<count;i++)next[i]=.45f+i*.19f;
            s.Magic.CastConfirmed+=(actor,spell)=>casts++;
            s.Magic.ImpactConfirmed+=(actor,point,id)=>impacts++;
            s.ReviewFixedStep=now=>{
                ticks++;
                for(int i=0;i<count;i++){
                    if(now+.001f<next[i])continue;
                    next[i]+=.92f+i*.07f;
                    var actor=s.Actors[i];if(!actor.State.Alive)continue;
                    // Traverse the real equipped grimoire; rejection is not
                    // bypassed and no mana, health or cooldown is fabricated.
                    var spell=s.catalog.Spell(actor.Loadout[slot[i]++%actor.Loadout.Length]);
                    var point=i==0?targetPoint:s.Local.Center;
                    s.Magic.TryCast(actor,spell,point,now);
                }
            };
            float duration=8;
            var arg=args.FirstOrDefault(x=>x.StartsWith("--stress-seconds=",StringComparison.Ordinal));
            if(arg!=null&&float.TryParse(arg.Substring(17),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var parsed))duration=Mathf.Clamp(parsed,4,30);
            float deadline=Time.realtimeSinceStartup+180;
            while(s.Clock<2&&Time.realtimeSinceStartup<deadline)yield return null;
            float start=s.Clock;int startCasts=casts,startImpacts=impacts,startTicks=ticks;
            var frames=new List<float>(600);var profiler=new NativeProfile(s);
            while(s.Clock<start+duration&&Time.realtimeSinceStartup<deadline&&s.Playing){
                yield return null;frames.Add(Time.unscaledDeltaTime*1000);profiler.Sample();
            }
            s.ReviewFixedStep=null;
            int sampledCasts=casts-startCasts,sampledImpacts=impacts-startImpacts,sampledTicks=ticks-startTicks;
            float sampledSeconds=s.Clock-start;
            var performance=profiler.Finish(s,GraphicsQuality.Key(s.graphics.Current));profiler.Dispose();
            if(frames.Count<10||casts-startCasts<3||impacts-startImpacts<1||s.Clock-start<duration-.08f){
                Debug.LogError($"Stress workload incomplete: {frames.Count} frames / {casts-startCasts} casts / {impacts-startImpacts} impacts");Application.Quit(7);yield break;
            }
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&!File.Exists(path);i++)yield return null;
            frames.Sort();float P(float p)=>frames[Mathf.Clamp(Mathf.CeilToInt(frames.Count*p)-1,0,frames.Count-1)];
            var report=new Report{mode="stress",arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,
                frames=frames.Count,medianMs=P(.5f),p90Ms=P(.9f),p99Ms=P(.99f),screenshot=File.Exists(path)?path:"MISSING",performance=performance,
                stressCasts=sampledCasts,stressImpacts=sampledImpacts,stressTicks=sampledTicks,simulationSeconds=sampledSeconds,
                stressDamagedSectors=s.Arena.terrain.Count(t=>t.DamageStage>0)};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("BRAWL STRESS "+JsonUtility.ToJson(report));Application.Quit(File.Exists(path)?0:3);
        }

        IEnumerator Start(){
            var args=Environment.GetCommandLineArgs();
            var capture=args.FirstOrDefault(a=>a.StartsWith("--capture=",StringComparison.Ordinal));
            if(string.IsNullOrEmpty(capture))yield break;
            string path=Path.GetFullPath(capture.Substring("--capture=".Length));Directory.CreateDirectory(Path.GetDirectoryName(path));
            string mode=(args.FirstOrDefault(a=>a.StartsWith("--review=",StringComparison.Ordinal))??"--review=lobby").Substring(9);
            if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null){Debug.LogError("Review requires a real graphics output (do not use -nographics).");Application.Quit(2);yield break;}
            yield return null; // wait until the scene's regular Start has initialized
            var s=GetComponent<TrainingSession>();
            var arenaArg=args.FirstOrDefault(a=>a.StartsWith("--arena=",StringComparison.Ordinal));
            if(arenaArg!=null&&!s.SelectArena(arenaArg.Substring(8))){Debug.LogError("Unknown review arena: "+arenaArg);Application.Quit(6);yield break;}
            if(mode=="menu-book-flow"){yield return GrimoireReviewCapture.Run(s,path,args);yield break;}
            if(mode=="stress"){yield return CaptureStress(s,path,args);yield break;}
            if(mode=="lobby"||mode=="lobby-chaos"){s.SetChaosEnabled(mode=="lobby-chaos");s.hud.ShowLobby();}
            // Element and destruction technical captures use the established Citadel target geometry.
            if(s.ArenaId!="island"&&(mode=="elements"||mode=="spellbook"||mode=="destruction"||mode.StartsWith("impact-",StringComparison.Ordinal))){Debug.LogError("This review requires --arena=island");Application.Quit(6);yield break;}
            if(mode=="trap"){
                if(s.ArenaId!="traps"){Debug.LogError("Trap review requires --arena=traps");Application.Quit(6);yield break;}
                var trapArg=args.FirstOrDefault(a=>a.StartsWith("--trap-id=",StringComparison.Ordinal));
                yield return CaptureTrap(s,path,trapArg==null?"s4":trapArg.Substring(10));yield break;
            }
            if(mode=="traps-camera"){
                if(s.ArenaId!="traps"){Application.Quit(6);yield break;}
                yield return CaptureTrapCamera(s,path);yield break;
            }
            if(mode=="mineral-study"){yield return CaptureMineral(s,path);yield break;}
            if(mode=="familiar"){yield return FamiliarReviewCapture.Run(s,path);yield break;}
            if(mode=="first-person"||mode=="first-person-hud"){yield return FirstPersonReviewCapture.Run(s,path,mode=="first-person-hud");yield break;}

            if(mode=="spellbook"||mode=="spellbook-refined"||mode=="spell-flights"){yield return CaptureSpellbook(s,path,mode!="spellbook",mode=="spell-flights");yield break;}
            if(mode.Contains("-event-",StringComparison.Ordinal)){yield return LiveEventReviewCapture.Run(s,mode,path,args);yield break;}
            if(mode.StartsWith("ritual-review-",StringComparison.Ordinal)){yield return RitualReviewCapture.Run(s,mode,path,args);yield break;}
            if(mode=="rituals"){yield return CaptureRituals(s,path);yield break;}
            if(mode=="elements"){yield return CaptureElements(s,path);yield break;}
            bool impactMode=mode.StartsWith("impact-",StringComparison.Ordinal);int rootStage=-1,winchStage=-1;string rootTile="";
            bool composition=mode=="composition"||mode=="ground-detail";
            bool sanctuaryReview=mode.StartsWith("traps-",StringComparison.Ordinal);
            if(sanctuaryReview&&s.ArenaId!="traps"){Debug.LogError("Sanctuary review requires --arena=traps");Application.Quit(6);yield break;}
            bool skyReview=mode=="sky-crossing"||mode=="sky-edge"||mode=="sky-break"||mode=="sky-clouds"||mode=="sky-clouds-clear"||mode=="sky-horizon"||mode=="sky-winch"||mode=="sky-winch-break"||mode=="sky-approach"||mode=="sky-district"||mode=="sky-drain";
            if(skyReview&&s.ArenaId!="sky"){Debug.LogError("Sky review requires --arena=sky");Application.Quit(6);yield break;}
            bool forestReview=mode=="forest-court"||mode=="forest-oak"||mode=="forest-break"||mode=="forest-path"||mode=="forest-roots"||mode=="forest-root-break"||mode=="forest-approach";
            if(forestReview&&s.ArenaId!="forest"){Debug.LogError("Forest review requires --arena=forest");Application.Quit(6);yield break;}
            bool volcanoReview=mode.StartsWith("volcano-",StringComparison.Ordinal);
            if(volcanoReview&&s.ArenaId!="volcano"){Debug.LogError("Volcano review requires --arena=volcano");Application.Quit(6);yield break;}
            bool glacierReview=mode.StartsWith("glacier-",StringComparison.Ordinal);
            if(glacierReview&&s.ArenaId!="glacier"){Debug.LogError("Glacier review requires --arena=glacier");Application.Quit(6);yield break;}
            bool citadelArt=mode=="citadel-crown"||mode=="citadel-district";
            if((composition||citadelArt||mode=="edge"||mode=="edge-glyph")&&s.ArenaId!="island"){Debug.LogError("Citadel composition review requires --arena=island");Application.Quit(6);yield break;}
            bool arenaMode=citadelArt||mode=="light-study"||mode=="overview"||mode=="destruction"||mode=="edge"||mode=="edge-glyph"||mode=="glacier-edge"||mode=="glacier-break"||mode=="glacier-dais"||mode=="glacier-alpine"||mode=="glacier-snow"||mode=="volcano-edge"||mode=="volcano-break"||mode=="volcano-lava"||mode=="volcano-eruption"||mode=="forest-break"||mode=="sky-edge"||mode=="sky-break"||mode=="sky-clouds"||mode=="sky-clouds-clear"||mode=="sky-horizon"||mode=="sky-winch"||mode=="sky-winch-break"||mode=="sky-approach"||mode=="sky-district"||mode=="sky-drain"||mode=="traps-break"||mode=="traps-ground"||mode=="traps-edge";
            if(mode=="combat"||mode=="reference"||composition||glacierReview||volcanoReview||forestReview||skyReview||sanctuaryReview||impactMode||mode=="destruction"||mode=="edge"||mode=="edge-glyph"){
                s.ReviewControlled=true;s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate);
                s.cameraRig.LookAt(new Vector3(0,1.9f,0));
                if(mode=="reference"){
                    var feet=s.ArenaId=="island"?new Vector3(12.15f,0,8.35f):s.ArenaId=="forest"?new Vector3(4,0,9.4f):
                        s.ArenaId=="sky"?new Vector3(5.3f,0,1.2f):s.ArenaId=="glacier"?new Vector3(7.0f,0,4.5f):
                        s.ArenaId=="volcano"?new Vector3(0,0,4.8f):s.ArenaId=="traps"?new Vector3(0,0,-4.0f):s.Arena.Spawn(0);
                    if(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y))feet.y=y+.16f;
                    s.Local.Respawn(feet);
                    s.cameraRig.LookAt(s.ArenaId=="forest"?new Vector3(0f,4.1f,-12):s.ArenaId=="sky"?new Vector3(-16,3.5f,0):
                        s.ArenaId=="glacier"?new Vector3(-6.2f,3.6f,0):s.ArenaId=="volcano"?new Vector3(0,5.2f,-19.5f):
                        s.ArenaId=="traps"?new Vector3(0,5.0f,-23.0f):new Vector3(0,s.ArenaId=="island"?4.2f:2.5f,0));
                    s.hud.gameObject.SetActive(false);
                }
                if(mode=="traps-approach"||mode=="traps-obelisk"){
                    var feet=mode=="traps-approach"?new Vector3(2.9f,0,-15.1f):new Vector3(-11.5f,0,-6.12f);
                    if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
                    feet.y=y+.15f;s.Local.Respawn(feet);
                    s.cameraRig.LookAt(mode=="traps-approach"?new Vector3(0,5.1f,-24.9f):new Vector3(-14.78f,1.48f,-6.12f));s.hud.gameObject.SetActive(false);
                }
                if(mode=="sky-crossing"){
                    var feet=new Vector3(23.0f,0,2.1f);
                    if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
                    feet.y=y+.15f;s.Local.Respawn(feet);s.cameraRig.LookAt(new Vector3(0,2.4f,0));s.hud.gameObject.SetActive(false);
                }
                if(mode=="forest-court"||mode=="forest-oak"){
                    var feet=mode=="forest-court"?new Vector3(0,0,11.4f):new Vector3(5.1f,0,10.7f);
                    if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
                    feet.y=y+.15f;s.Local.Respawn(feet);
                    s.cameraRig.LookAt(mode=="forest-court"?new Vector3(0,2.3f,-13):new Vector3(12,6.8f,2));
                    s.hud.gameObject.SetActive(false);
                }
                if(mode=="forest-path"||mode=="forest-roots"||mode=="forest-root-break"||mode=="forest-approach"){
                    bool rootMode=mode=="forest-roots"||mode=="forest-root-break";
                    var feet=mode=="forest-path"?new Vector3(3.55f,0,13.8f):new Vector3(.2f,0,-8.0f);
                    var look=mode=="forest-path"?new Vector3(0,2.9f,-10):new Vector3(0,3.35f,-13.8f);
                    if(rootMode){
                        var root=s.Arena.GetComponentsInChildren<BrawlArcano.World.ForestRootSurface>().Where(r=>!r.owner.reinforced)
                            .OrderBy(r=>Vector2.Distance(r.owner.WorldCenter,new Vector2(5.9f,7.8f))).FirstOrDefault();
                        if(!root){Application.Quit(4);yield break;}
                        var center=root.intact.bounds.center;
                        feet=center+new Vector3(-1.25f,0,2.8f);look=center+Vector3.up*.12f;
                        if(mode=="forest-root-break"){
                            s.Magic.DamageTerrain(root.owner,60,s.catalog.Spell("fire"),s.Local,s.Clock,center);yield return null;
                            if(root.owner.DamageStage!=1||root.collision.sharedMesh!=root.fractured){Application.Quit(6);yield break;}
                        }
                        rootStage=root.owner.DamageStage;rootTile=root.owner.name;
                        // Asset inspection in live terrain: same camera for
                        // intact and fractured root, not a Blender substitute.
                        s.enabled=false;s.cameraRig.ClearActor();
                        s.cameraRig.transform.position=center+new Vector3(-1.35f,2.45f,2.55f);
                        s.cameraRig.transform.LookAt(center);
                    }else{
                        if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var h)){Application.Quit(4);yield break;}
                        feet.y=h+.16f;s.Local.Respawn(feet);s.cameraRig.LookAt(look);
                    }
                    s.hud.gameObject.SetActive(false);
                }
                if(mode=="volcano-approach"){
                    var feet=new Vector3(3.8f,0,-12.0f);
                    if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
                    feet.y=y+.15f;s.Local.Respawn(feet);
                    s.cameraRig.LookAt(new Vector3(0,5.6f,-20.8f));s.hud.gameObject.SetActive(false);
                }
                if(mode=="glacier-bridge"){
                    var feet=new Vector3(0,0,13.2f);
                    if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
                    feet.y=y+.15f;s.Local.Respawn(feet);s.cameraRig.LookAt(new Vector3(-5.8f,3.0f,0));s.hud.gameObject.SetActive(false);
                }
                if(composition){
                    var feet=mode=="composition"?new Vector3(16.9f,0,8.9f):new Vector3(11.2f,0,7.4f);
                    if(!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y)){Application.Quit(4);yield break;}
                    feet.y=y+.16f;s.Local.Respawn(feet);
                    s.cameraRig.LookAt(mode=="composition"?new Vector3(0,4.0f,0):new Vector3(2.4f,1.45f,1.8f));
                    s.hud.gameObject.SetActive(false);
                }
            }
            if(arenaMode){
                s.enabled=false;s.hud.gameObject.SetActive(false);s.cameraRig.ClearActor();
                s.cameraRig.transform.position=s.ArenaId=="island"?new Vector3(31,26,32):new Vector3(s.Arena.Spec.radius*1.16f,s.Arena.Spec.radius*1.15f,s.Arena.Spec.radius*1.2f);
                s.cameraRig.transform.LookAt(new Vector3(0,-.5f,0));
                if(mode=="light-study"){
                    // A native camera observes the actual source and the
                    // shadows from the opposite side, not a rendered diagram.
                    var source=s.atmosphere.Look.KeySource;
                    var flat=new Vector3(source.x,0,source.z).normalized;
                    var tangent=Vector3.Cross(Vector3.up,flat);
                    float radius=s.Arena.Spec.radius;
                    s.cameraRig.transform.position=-flat*(radius*.45f)+tangent*(radius*.19f)+Vector3.up*3.6f;
                    float elevation=Mathf.Asin(source.y)*Mathf.Rad2Deg;
                    float pitch=Mathf.Max(0,elevation*.45f-7)*Mathf.Deg2Rad;
                    s.cameraRig.transform.rotation=Quaternion.LookRotation(flat*Mathf.Cos(pitch)+Vector3.up*Mathf.Sin(pitch));
                }
                if(mode=="citadel-crown"){
                    var tower=s.Arena.structures.Single(t=>t.spec.kind=="tower");
                    var target=tower.instrument.position+Vector3.up*2.08f;
                    s.cameraRig.transform.position=target+new Vector3(6.6f,1.4f,6.6f);
                    s.cameraRig.transform.LookAt(target);
                }
                if(mode=="citadel-district"){
                    var district=s.Arena.GetComponentsInChildren<Transform>(true)
                        .Where(t=>t.name.StartsWith("Distant monumental island")&&t.GetComponentsInChildren<Transform>(true).Any(x=>x.name.Contains("citadel_far_monument_2")))
                        .OrderBy(t=>t.position.sqrMagnitude).First();
                    var bounds=district.GetComponentsInChildren<Renderer>(true).First().bounds;
                    foreach(var renderer in district.GetComponentsInChildren<Renderer>(true))bounds.Encapsulate(renderer.bounds);
                    var inward=-new Vector3(bounds.center.x,0,bounds.center.z).normalized;
                    s.cameraRig.transform.position=bounds.center+inward*(bounds.size.magnitude*1.05f)+Vector3.up*5f;
                    s.cameraRig.transform.LookAt(bounds.center+Vector3.up*.5f);
                }
                if(mode=="edge"){
                    s.cameraRig.transform.position=new Vector3(43,5.1f,22);
                    s.cameraRig.transform.LookAt(new Vector3(25,-1.3f,10));
                }
                if(mode=="traps-ground"){
                    s.cameraRig.transform.position=new Vector3(4.4f,2.6f,-11.2f);
                    s.cameraRig.transform.LookAt(new Vector3(.5f,.4f,-17.5f));
                }
                if(mode=="traps-edge"){
                    s.cameraRig.transform.position=new Vector3(42.8f,5.5f,14.8f);
                    s.cameraRig.transform.LookAt(new Vector3(26.1f,-2.5f,9.0f));
                }
                if(mode=="traps-break"){
                    s.cameraRig.transform.position=new Vector3(21,16,-1);
                    s.cameraRig.transform.LookAt(new Vector3(4,-.9f,-18));
                }
                if(mode=="sky-edge"){
                    s.cameraRig.transform.position=new Vector3(14.5f,4.8f,15.5f);
                    s.cameraRig.transform.LookAt(new Vector3(0,-3.2f,0));
                }
                if(mode=="sky-clouds"||mode=="sky-clouds-clear"){
                    s.cameraRig.transform.position=new Vector3(19,13.5f,21);
                    s.cameraRig.transform.LookAt(new Vector3(1,-12,-2));
                    if(mode=="sky-clouds-clear"){
                        // Diagnostic-only A/B, not a user-facing art toggle.
                        var data=Shader.GetGlobalVector("_ArcaneCloudParams");data.x=0;Shader.SetGlobalVector("_ArcaneCloudParams",data);
                    }
                }
                if(mode=="sky-district"||mode=="sky-drain"){
                    var districts=s.Arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · sky_scenic_island_")).ToArray();
                    var target=districts.Where(t=>mode=="sky-district"?t.name.EndsWith("_2"):t.GetComponentsInChildren<Transform>(true).Any(c=>c.name.StartsWith("Scenic waterfall")))
                        .OrderBy(t=>Vector2.Distance(new Vector2(t.position.x,t.position.z),new Vector2(43,45))).First();
                    var lip=target.GetComponentsInChildren<Renderer>(true).Single(r=>r.name=="SkySpillwayMouth").bounds.center;
                    var outward=lip-target.position;outward.y=0;outward.Normalize();
                    var side=Vector3.Cross(Vector3.up,outward);
                    bool detail=mode=="sky-drain";
                    s.cameraRig.transform.position=lip+outward*(detail?12:23)+side*(detail?5:6)+Vector3.up*(detail?2.7f:6.5f);
                    s.cameraRig.transform.LookAt(detail?lip-Vector3.up*3.0f:target.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="Sky district geology and architecture").bounds.center);
                }
                if(mode=="sky-horizon"){
                    s.cameraRig.transform.position=new Vector3(13,7,12);
                    s.cameraRig.transform.LookAt(new Vector3(52,-1,53));
                }
                if(mode=="sky-approach"){
                    s.cameraRig.transform.position=new Vector3(24.5f,2.7f,4.8f);
                    s.cameraRig.transform.LookAt(new Vector3(32.4f,3.9f,0));
                }
                if(mode=="sky-winch"||mode=="sky-winch-break"){
                    var mechanism=s.Arena.GetComponentsInChildren<BrawlArcano.World.SkyWinchMotion>().First(w=>w.owner.spec.id=="sky_winch_0");
                    mechanism.carrier.Sample(2.5f);Physics.SyncTransforms();mechanism.Refresh();
                    var p=mechanism.owner.transform.position;
                    s.cameraRig.transform.position=p+new Vector3(3.2f,2.85f,-2.7f);
                    s.cameraRig.transform.LookAt(p+new Vector3(-1.7f,.83f,.25f));
                    if(mode=="sky-winch-break"){
                        s.Magic.DamageStructure(mechanism.owner,mechanism.owner.Hp*.35f,s.catalog.Spell("fire"),s.Local,s.Clock);mechanism.Refresh();
                        if(mechanism.owner.DamageStage!=1||mechanism.cable.enabled){Application.Quit(6);yield break;}
                    }
                    winchStage=mechanism.owner.DamageStage;
                }
                if(mode=="sky-break"){
                    s.cameraRig.transform.position=new Vector3(31,18,27);
                    s.cameraRig.transform.LookAt(new Vector3(12,-1.5f,2));
                }
                if(mode=="forest-break"){
                    s.cameraRig.transform.position=new Vector3(23,13,13);
                    s.cameraRig.transform.LookAt(new Vector3(2,2.0f,-6));
                }
                if(mode=="volcano-lava"){
                    s.cameraRig.transform.position=new Vector3(4.4f,3.6f,5.2f);
                    s.cameraRig.transform.LookAt(new Vector3(0,-.05f,0));
                }
                if(mode=="volcano-eruption"){
                    s.cameraRig.transform.position=new Vector3(9.4f,7.5f,8.5f);
                    s.cameraRig.transform.LookAt(new Vector3(-13,21.5f,-63));
                }
                if(mode=="volcano-edge"){
                    s.cameraRig.transform.position=new Vector3(31,5.2f,12);
                    s.cameraRig.transform.LookAt(new Vector3(18,-2.2f,6));
                }
                if(mode=="volcano-break"){
                    s.cameraRig.transform.position=new Vector3(25,18,2);
                    s.cameraRig.transform.LookAt(new Vector3(13,-.8f,-6));
                }
                if(mode=="glacier-edge"){
                    s.cameraRig.transform.position=new Vector3(10.4f,5.3f,18.2f);
                    s.cameraRig.transform.LookAt(new Vector3(1.3f,-1.0f,6.8f));
                }
                if(mode=="glacier-dais"){
                    s.cameraRig.transform.position=new Vector3(7.0f,5.1f,4.7f);
                    s.cameraRig.transform.LookAt(new Vector3(-.7f,.7f,-.5f));
                }
                if(mode=="glacier-alpine"){
                    s.cameraRig.transform.position=new Vector3(7.5f,7.8f,4.0f);
                    s.cameraRig.transform.LookAt(new Vector3(-46,15,-7));
                }
                if(mode=="glacier-snow"){
                    s.cameraRig.transform.position=new Vector3(1.5f,5.1f,22);
                    s.cameraRig.transform.LookAt(new Vector3(0,.1f,14.5f));
                }
                if(mode=="glacier-break"){
                    s.cameraRig.transform.position=new Vector3(23,17,19);
                    s.cameraRig.transform.LookAt(new Vector3(0,-1.2f,0));
                }
                if(mode=="edge-glyph"){
                    float a=(1+.28f)*Mathf.PI*2/20;
                    var radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                    s.cameraRig.transform.position=radial*43+Vector3.up*2.4f;
                    s.cameraRig.transform.LookAt(radial*34.8f+Vector3.down*2.7f);
                }
            }
            yield return new WaitForSecondsRealtime(3);
            var frameArg=args.FirstOrDefault(a=>a.StartsWith("--review-frames=",StringComparison.Ordinal));
            int frameCount=90;if(frameArg!=null&&int.TryParse(frameArg.Substring(16),out int samples))frameCount=Mathf.Clamp(samples,20,300);
            var frames=new List<float>(frameCount);var profiler=args.Contains("--profile")?new NativeProfile(s):null;
            for(int i=0;i<frameCount;i++){yield return null;frames.Add(Time.unscaledDeltaTime*1000);profiler?.Sample();}
            NativeProfile.Report performance=null;
            if(profiler!=null){performance=profiler.Finish(s,GraphicsQuality.Key(s.graphics.Current));profiler.Dispose();}
            if(mode=="destruction"){
                var tile=s.Arena.terrain.Where(t=>!t.reinforced).OrderBy(t=>Vector2.Distance((t.min+t.max)*.5f,new Vector2(15,9))).First();
                var center=(tile.min+tile.max)*.5f;var fire=s.catalog.Spell("fire");
                s.Magic.DamageTerrain(tile,180,fire,s.Local,s.Clock,new Vector3(center.x,0,center.y));
                // Prefer a staged column near the observatory so fire demolition is readable on camera.
                var target=s.Arena.structures.FirstOrDefault(st=>st.HasStages&&st.spec.kind=="column")??s.Arena.structures[0];
                var hit=target.transform.position+Vector3.up*target.spec.h*.55f;
                var origin=hit+Vector3.right*2.4f+Vector3.forward*1.2f;
                int before=BrawlArcano.World.MasonryBreakaway.LiveCount;
                s.Magic.DamageStructure(target,target.Hp*.75f,fire,s.Local,s.Clock,origin,Vector3.left);
                // Let explode impulses advance before the screenshot.
                for(int i=0;i<20;i++)yield return new WaitForFixedUpdate();
                int after=BrawlArcano.World.MasonryBreakaway.LiveCount;
                Debug.Log($"BRAWL DEBRIS before={before} after={after} stage={target.DamageStage} hp={target.Hp}");
                if(after<=before){Debug.LogError("Destruction review spawned no masonry debris");Application.Quit(7);yield break;}
                s.cameraRig.transform.position=hit+new Vector3(4.8f,2.6f,3.6f);
                s.cameraRig.transform.LookAt(hit);
            }
            if(mode=="traps-break"){
                var fire=s.catalog.Spell("fire");var pier=s.Arena.structures.Single(st=>st.spec.id=="traps_outer_r");
                var brazier=s.Arena.structures.Single(st=>st.spec.id=="traps_brazier_1");
                s.Magic.DamageStructure(pier,pier.Hp*.65f,fire,s.Local,s.Clock);
                s.Magic.DamageStructure(brazier,brazier.Hp*.66f,fire,s.Local,s.Clock);
                var tile=s.Arena.terrain.Where(t=>!t.reinforced).OrderBy(t=>Vector2.Distance(t.WorldCenter,new Vector2(9.4f,-17.4f))).First();
                var p=tile.WorldCenter;s.Magic.DamageTerrain(tile,200,fire,s.Local,s.Clock,new Vector3(p.x,0,p.y));
            }
            if(mode=="sky-break"){
                var mover=s.Arena.platforms[0];mover.Sample(3.0f);Physics.SyncTransforms();
                var tile=mover.GetComponentsInChildren<BrawlArcano.World.TerrainTile>().First(t=>!t.reinforced&&t.surface.GetComponentsInChildren<Transform>().Any(p=>p.name.StartsWith("Biome · sky_limestone_cliff_")));
                var p=tile.WorldCenter;var spell=s.catalog.Spell("fire");
                s.Magic.DamageTerrain(tile,200,spell,s.Local,s.Clock,new Vector3(p.x,0,p.y));
                var gate=s.Arena.structures.Single(st=>st.spec.id=="sky_gate_0_l");
                s.Magic.DamageStructure(gate,gate.Hp*.60f,spell,s.Local,s.Clock);
            }
            if(mode=="forest-break"){
                var hero=s.Arena.structures.Single(st=>st.spec.id=="forest_ancient_tree");
                var gate=s.Arena.structures.Single(st=>st.spec.id=="forest_gate_l");var fire=s.catalog.Spell("fire");
                s.Magic.DamageStructure(hero,hero.Hp*.65f,fire,s.Local,s.Clock);
                s.Magic.DamageStructure(gate,gate.Hp*.42f,fire,s.Local,s.Clock);
                var tile=s.Arena.terrain.Where(t=>!t.reinforced&&t.Distance(hero.spec.x,hero.spec.z)>.2f).OrderBy(t=>Vector2.Distance(t.WorldCenter,new Vector2(8.0f,4.0f))).First();
                var p=tile.WorldCenter;s.Magic.DamageTerrain(tile,200,fire,s.Local,s.Clock,new Vector3(p.x,0,p.y));
            }
            if(mode=="volcano-break"){
                var tile=s.Arena.terrain.Where(t=>!t.reinforced&&t.stages[0].GetIndexCount(7)>0).OrderBy(t=>Vector2.Distance(t.WorldCenter,new Vector2(18.5f,0))).First();
                var p=tile.WorldCenter;var spell=s.catalog.Spell("fire");
                s.Magic.DamageTerrain(tile,200,spell,s.Local,s.Clock,new Vector3(p.x,0,p.y));
                var pier=s.Arena.structures.Single(st=>st.spec.id=="volcano_arch_r");
                s.Magic.DamageStructure(pier,pier.Hp*.65f,spell,s.Local,s.Clock);
            }
            if(mode=="glacier-break"){
                var tile=s.Arena.terrain.Where(t=>!t.reinforced).OrderBy(t=>Vector2.Distance(t.WorldCenter,new Vector2(5.4f,3.8f))).First();
                var p=tile.WorldCenter;var spell=s.catalog.Spell("fire");
                s.Magic.DamageTerrain(tile,200,spell,s.Local,s.Clock,new Vector3(p.x,0,p.y));
                var pier=s.Arena.structures.Single(st=>st.spec.id=="s10");
                s.Magic.DamageStructure(pier,pier.Hp*.65f,spell,s.Local,s.Clock);
            }
            if(impactMode){
                var id=mode.Substring("impact-".Length);var spell=s.catalog.Spell(id);
                var target=s.Arena.structures[1];var point=target.transform.position+Vector3.up*1.4f;
                Vector3 feet=new Vector3(18,0,0);s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y);feet.y=y+.16f;
                s.Local.Respawn(feet);s.cameraRig.LookAt(point);
                bool hit=false;s.Magic.ImpactConfirmed+=(actor,where,spellId)=>{if(actor==s.Local&&spellId==id)hit=true;};
                if(!s.Magic.TryCast(s.Local,spell,point,s.Clock)){Debug.LogError("Review cast rejected "+id);Application.Quit(4);yield break;}
                float deadline=Time.realtimeSinceStartup+5;
                while(!hit&&Time.realtimeSinceStartup<deadline)yield return null;
                if(!hit){Debug.LogError("Review impact missing "+id);Application.Quit(5);yield break;}
                yield return new WaitForSecondsRealtime(.10f);
            }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&!File.Exists(path);i++)yield return null;
            frames.Sort();float Percentile(float p)=>frames[Mathf.Clamp(Mathf.CeilToInt(frames.Count*p)-1,0,frames.Count-1)];
            var report=new Report{mode=mode,arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,frames=frames.Count,medianMs=Percentile(.5f),p90Ms=Percentile(.9f),p99Ms=Percentile(.99f),screenshot=File.Exists(path)?path:"MISSING",rootStage=rootStage,rootTile=rootTile,winchStage=winchStage,cloudVolume=Shader.GetGlobalVector("_ArcaneCloudParams").x>.5f,performance=performance};
            var lightingLook=s.atmosphere.Look;report.lightOrigin=lightingLook.LightOrigin;report.keySource=-s.atmosphere.sun.transform.forward;
            report.panoramaRotation=lightingLook.PanoramaRotation;report.keyElevation=Mathf.Asin(report.keySource.y)*Mathf.Rad2Deg;
            report.keyAzimuth=Mathf.Repeat(Mathf.Atan2(report.keySource.x,report.keySource.z)*Mathf.Rad2Deg,360);
            report.keyAlignment=Vector3.Angle(report.keySource,lightingLook.KeySource);
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("BRAWL REVIEW "+JsonUtility.ToJson(report));
            Application.Quit(File.Exists(path)?0:3);
        }
    }
}
