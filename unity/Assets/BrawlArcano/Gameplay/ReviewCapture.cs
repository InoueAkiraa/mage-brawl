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
            bool impactMode=mode.StartsWith("impact-",StringComparison.Ordinal);
            bool arenaMode=mode=="overview"||mode=="destruction";
            if(mode=="combat"||mode=="reference"||impactMode||mode=="destruction"){
                s.ReviewControlled=true;s.Begin(s.catalog.presets[0].spells,s.catalog.presets[0].ultimate);
                s.cameraRig.LookAt(new Vector3(0,1.9f,0));
                if(mode=="reference"){
                    var feet=new Vector3(10.8f,0,9.1f);
                    s.Arena.TryFloor(feet.x,feet.z,s.Clock,out var y);feet.y=y+.16f;
                    s.Local.Respawn(feet);s.cameraRig.LookAt(new Vector3(0,3.8f,0));s.hud.gameObject.SetActive(false);
                }
            }
            if(arenaMode){
                s.enabled=false;s.hud.gameObject.SetActive(false);s.cameraRig.ClearActor();
                s.cameraRig.transform.position=new Vector3(31,26,32);
                s.cameraRig.transform.LookAt(new Vector3(0,-.5f,0));
            }
            yield return new WaitForSecondsRealtime(3);
            var frames=new List<float>(90);
            for(int i=0;i<90;i++){yield return null;frames.Add(Time.unscaledDeltaTime*1000);}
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
            var report=new Report{mode=mode,renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,width=Screen.width,height=Screen.height,frames=frames.Count,medianMs=Percentile(.5f),p90Ms=Percentile(.9f),p99Ms=Percentile(.99f),screenshot=File.Exists(path)?path:"MISSING"};
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("BRAWL REVIEW "+JsonUtility.ToJson(report));
            Application.Quit(File.Exists(path)?0:3);
        }
    }
}
