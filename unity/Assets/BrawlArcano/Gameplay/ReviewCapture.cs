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
        [Serializable] sealed class Report{public string mode,arena,renderer,device;public int width,height,frames;public float medianMs,p90Ms,p99Ms;public string screenshot;}
        [Serializable] sealed class ElementReview{public string renderer;public string[] confirmed;public string[] screenshots;}
        [Serializable] sealed class TrapReview{public string arena,renderer,spell;public bool charged,neutralImpact;public string[] screenshots;}
        IEnumerator CaptureTrap(TrainingSession s,string path){
            s.ReviewControlled=true;s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);s.hud.gameObject.SetActive(false);
            s.cameraRig.ClearActor();yield return new WaitForFixedUpdate();
            var trap=s.Arena.structures.First(t=>t.spec.id=="s4");var view=trap.GetComponent<BrawlArcano.World.TrapObeliskView>();
            var p=trap.transform.position+Vector3.right*2.7f;
            if(!s.Arena.TryFloor(p.x,p.z,s.Clock,out var y)){Application.Quit(4);yield break;}
            s.Local.Respawn(new Vector3(p.x,y+.12f,p.z));Physics.SyncTransforms();
            s.cameraRig.transform.position=trap.transform.position+new Vector3(5.9f,3.2f,4.2f);
            s.cameraRig.transform.LookAt(trap.transform.position+Vector3.up*1.35f);
            bool neutral=false;s.Magic.ImpactConfirmed+=(a,point,id)=>{if(!a&&id=="ice_nova")neutral=true;};
            float deadline=Time.realtimeSinceStartup+25;
            while((!view.Armed||view.Charge<.18f)&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!view.Armed){Debug.LogError("Trap review never armed");Application.Quit(5);yield break;}
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<120&&!File.Exists(path);i++)yield return null;
            while(!neutral&&Time.realtimeSinceStartup<deadline)yield return null;
            if(!neutral){Debug.LogError("Trap review never confirmed neutral ice nova");Application.Quit(6);yield break;}
            string impact=Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-impact.png");
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(impact);
            for(int i=0;i<120&&!File.Exists(impact);i++)yield return null;
            var report=new TrapReview{arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceName,spell="ice_nova",charged=true,neutralImpact=neutral,screenshots=new[]{path,impact}};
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
            if(mode=="lobby")s.hud.ShowLobby();
            // Element and destruction technical captures use the established Citadel target geometry.
            if(s.ArenaId!="island"&&(mode=="elements"||mode=="destruction"||mode.StartsWith("impact-",StringComparison.Ordinal))){Debug.LogError("This review requires --arena=island");Application.Quit(6);yield break;}
            if(mode=="trap"){
                if(s.ArenaId!="traps"){Debug.LogError("Trap review requires --arena=traps");Application.Quit(6);yield break;}
                yield return CaptureTrap(s,path);yield break;
            }
            if(mode=="elements"){yield return CaptureElements(s,path);yield break;}
            bool impactMode=mode.StartsWith("impact-",StringComparison.Ordinal);
            bool arenaMode=mode=="overview"||mode=="destruction";
            if(mode=="combat"||mode=="reference"||impactMode||mode=="destruction"){
                s.ReviewControlled=true;s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate);
                s.cameraRig.LookAt(new Vector3(0,1.9f,0));
                if(mode=="reference"){
                    var feet=s.ArenaId=="island"?new Vector3(12.15f,0,8.35f):s.ArenaId=="forest"?new Vector3(4,0,9.4f):
                        s.ArenaId=="sky"?new Vector3(5.3f,0,1.2f):s.ArenaId=="glacier"?new Vector3(7.0f,0,4.5f):
                        s.ArenaId=="volcano"?new Vector3(0,0,4.8f):s.ArenaId=="traps"?new Vector3(0,0,-4.0f):s.Arena.Spawn(0);
                    if(s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y))feet.y=y+.16f;
                    s.Local.Respawn(feet);
                    s.cameraRig.LookAt(s.ArenaId=="forest"?new Vector3(2.0f,3.3f,-12):s.ArenaId=="sky"?new Vector3(-16,2.7f,0):
                        s.ArenaId=="glacier"?new Vector3(-6.2f,3.6f,0):s.ArenaId=="volcano"?new Vector3(0,4.3f,-19.5f):
                        s.ArenaId=="traps"?new Vector3(0,4.1f,-23.0f):new Vector3(0,s.ArenaId=="island"?4.2f:2.5f,0));
                    s.hud.gameObject.SetActive(false);
                }
            }
            if(arenaMode){
                s.enabled=false;s.hud.gameObject.SetActive(false);s.cameraRig.ClearActor();
                s.cameraRig.transform.position=s.ArenaId=="island"?new Vector3(31,26,32):new Vector3(s.Arena.Spec.radius*1.16f,s.Arena.Spec.radius*1.15f,s.Arena.Spec.radius*1.2f);
                s.cameraRig.transform.LookAt(new Vector3(0,-.5f,0));
            }
            yield return new WaitForSecondsRealtime(3);
            var frameArg=args.FirstOrDefault(a=>a.StartsWith("--review-frames=",StringComparison.Ordinal));
            int frameCount=90;if(frameArg!=null&&int.TryParse(frameArg.Substring(16),out int samples))frameCount=Mathf.Clamp(samples,20,300);
            var frames=new List<float>(frameCount);
            for(int i=0;i<frameCount;i++){yield return null;frames.Add(Time.unscaledDeltaTime*1000);}
            if(mode=="destruction"){
                var tile=s.Arena.terrain.Where(t=>!t.reinforced).OrderBy(t=>Vector2.Distance((t.min+t.max)*.5f,new Vector2(15,9))).First();
                var center=(tile.min+tile.max)*.5f;var fire=s.catalog.Spell("fire");
                s.Magic.DamageTerrain(tile,180,fire,s.Local,s.Clock,new Vector3(center.x,0,center.y));
                var target=s.Arena.structures[0];s.Magic.DamageStructure(target,target.Hp*.65f,fire,s.Local,s.Clock);
                s.cameraRig.transform.position=new Vector3(26,17,25);s.cameraRig.transform.LookAt(new Vector3(8,-.7f,5));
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
            var report=new Report{mode=mode,arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,frames=frames.Count,medianMs=Percentile(.5f),p90Ms=Percentile(.9f),p99Ms=Percentile(.99f),screenshot=File.Exists(path)?path:"MISSING"};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("BRAWL REVIEW "+JsonUtility.ToJson(report));
            Application.Quit(File.Exists(path)?0:3);
        }
    }
}
