using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Player;
using UnityEngine;

namespace BrawlArcano.Gameplay {
    /// <summary>Same physical avatar, combat authority and camera in comparative captures.
    /// This is a desktop diagnostic, not a character-selection rendering scene.</summary>
    public static class FamiliarReviewCapture {
        [Serializable] class Result {
            public string arena,renderer;public string[] screenshots;
            public float travelled;public bool castConfirmed,firstPersonCast,deathPresented,ragdollFound,staffMechanism;public int ragdollBodies,ragdollJoints;
        }
        static IEnumerator Save(string path,List<string> paths) {
            if(File.Exists(path))File.Delete(path);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(path);
            for(int i=0;i<60&&!File.Exists(path);i++)yield return null;
            if(!File.Exists(path))throw new IOException("Missing familiar capture "+path);
            paths.Add(path);
        }
        public static IEnumerator Run(TrainingSession s,string output) {
            Time.captureFramerate=30;s.ReviewControlled=true;
            s.Begin(GameData.Elements,s.catalog.presets[0].ultimate);
            s.hud.gameObject.SetActive(false);
            var files=new List<string>();string FileFor(string name)=>Path.Combine(Path.GetDirectoryName(output),Path.GetFileNameWithoutExtension(output)+"-"+name+".png");
            var a=s.Actors[2];var feet=new Vector3(12.15f,0,8.35f);
            var forward=new Vector3(.65f,0,.76f).normalized;float bestPath=-1;
            // Search the real floor and collision envelopes for a clear
            // 5m lane. This avoids framing a walk into a decorative wall.
            foreach(float radius in new[]{12f,16f,20f,23f})
                for(int j=0;j<24;j++){
                    var radial=Quaternion.Euler(0,j*15,0)*Vector3.forward;
                    var p=radial*radius;
                    foreach(var dir in new[]{Vector3.Cross(Vector3.up,radial),-Vector3.Cross(Vector3.up,radial),-radial}){
                        float clearance=99;bool valid=true;
                        for(int step=0;step<=5;step++){
                            var q=p+dir*step;
                            if(!s.Arena.TryFloor(q.x,q.z,s.Clock,out _)){valid=false;break;}
                            foreach(var st in s.Arena.structures)if(st.IsAlive)clearance=Mathf.Min(clearance,ArenaMath.SurfaceDistance(st.spec,q.x,q.z));
                            foreach(var other in s.Actors)if(other!=a)clearance=Mathf.Min(clearance,Vector3.Distance(q,other.transform.position));
                        }
                        if(valid&&clearance>bestPath){bestPath=clearance;feet=p;forward=dir;}
                    }
                }
            if(bestPath<1.7f||!s.Arena.TryFloor(feet.x,feet.z,s.Clock,out float y)){Application.Quit(4);yield break;}
            feet.y=y+.10f;s.cameraRig.ClearActor();
            a.Respawn(feet);a.transform.rotation=Quaternion.LookRotation(forward);
            // Other actors stay at their original spawns, no manual model clone.
            for(int i=0;i<5;i++){yield return new WaitForFixedUpdate();a.Step(Vector3.zero,false,false,Time.fixedDeltaTime,s.Clock,1,1,s.Arena);}
            var c=s.cameraRig.view;c.fieldOfView=39;
            // Face the real directional light for the material/face review,
            // then restore the chosen walk direction. No extra studio light.
            var sunward=-s.atmosphere.sun.transform.forward;sunward.y=0;
            if(sunward.sqrMagnitude>.01f)a.transform.rotation=Quaternion.LookRotation(sunward);
            void Frame(Vector3 offset,float height=.94f) {
                var target=a.transform.position+Vector3.up*height;
                var best=a.transform.position+a.transform.TransformDirection(offset);float score=-1;
                foreach(var angle in new[]{0f,-28f,28f,-55f,55f}){
                    var candidate=a.transform.position+a.transform.TransformDirection(Quaternion.Euler(0,angle,0)*offset);
                    if(Physics.CheckSphere(candidate,.20f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    var ray=target-candidate;var hits=Physics.RaycastAll(candidate,ray.normalized,ray.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                    float clear=hits.Where(h=>!h.collider.GetComponentInParent<ArcaneActor>()).Select(h=>h.distance/ray.magnitude).DefaultIfEmpty(1).Min();
                    if(clear>score){score=clear;best=candidate;}if(clear>.97f)break;
                }
                c.transform.position=best;c.transform.LookAt(target);
            }
            Frame(new Vector3(1.5f,1.53f,2.65f),1.04f);
            yield return Save(FileFor("front"),files);
            Frame(new Vector3(-1.5f,1.53f,-2.65f),1.0f);
            yield return Save(FileFor("back"),files);
            Frame(new Vector3(1.1f,1.47f,2.15f),1.39f);c.fieldOfView=30;
            yield return Save(FileFor("face"),files);
            c.fieldOfView=48;a.transform.rotation=Quaternion.LookRotation(forward);
            var start=a.transform.position;
            for(int i=0;i<18;i++){
                yield return new WaitForFixedUpdate();a.Step(a.transform.forward,false,false,Time.fixedDeltaTime,s.Clock,1,1,s.Arena);
            }
            float travelled=Vector3.Distance(start,a.transform.position);
            Frame(new Vector3(2.8f,1.45f,1.8f));
            yield return Save(FileFor("run"),files);
            Frame(new Vector3(3.0f,1.6f,-2.9f),1.02f);
            var target=a.transform.position+a.transform.forward*8;
            if(s.Arena.TryFloor(target.x,target.z,s.Clock,out float ty))target.y=ty+1;
            bool cast=false;
            s.Magic.CastConfirmed+=(actor,spell)=>{if(actor==a)cast=true;};
            var attack=s.catalog.Spell(a.Loadout[0]);s.Magic.TryCast(a,attack,target,s.Clock);
            for(int i=0;i<4;i++)yield return null;
            yield return Save(FileFor("cast"),files);
            s.Magic.Reset();s.effects.ResetEffects();
            a.Impulse(-a.transform.forward*4+Vector3.up*3,s.Clock,false);
            a.State.Eliminate();yield return new WaitForFixedUpdate();yield return null;
            var rag=GameObject.Find("Familiar • ragdoll");
            bool found=rag;int bodies=0,joints=0;
            if(rag){
                bodies=rag.GetComponentsInChildren<Rigidbody>().Length;joints=rag.GetComponentsInChildren<CharacterJoint>().Length;
                for(int i=0;i<19;i++)yield return new WaitForFixedUpdate();
                var head=rag.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="Torso");
                if(head){
                    c.transform.position=head.position+a.transform.TransformDirection(new Vector3(2.3f,1.25f,2.9f));
                    c.transform.LookAt(head.position+Vector3.up*.06f);
                }
                yield return Save(FileFor("ragdoll"),files);
                for(int i=0;i<14;i++)yield return new WaitForFixedUpdate();
                if(head){
                    c.transform.position=head.position+a.transform.TransformDirection(new Vector3(2.8f,1.65f,3f));
                    c.transform.LookAt(head.position);
                }
                yield return Save(FileFor("ragdoll-landed"),files);
            }
            // Actual local staff in the native first-person camera.
            s.cameraRig.Initialize(s.Local,s.art);
            var fpFeet=new Vector3(12.15f,0,8.35f);
            if(s.Arena.TryFloor(fpFeet.x,fpFeet.z,s.Clock,out var floor))fpFeet.y=floor+.13f;
            s.Local.Respawn(fpFeet);s.cameraRig.LookAt(new Vector3(0,3.8f,0));
            s.cameraRig.SelectStaff(s.catalog.Spell("thunder").Color);
            for(int i=0;i<10;i++)yield return null;
            bool fpCast=s.Magic.TryCast(s.Local,s.catalog.Spell("thunder"),s.Local.transform.position+s.cameraRig.FlatForward*12,s.Clock);
            for(int i=0;i<3;i++)yield return null;
            yield return Save(FileFor("first-person"),files);
            var r=new Result{arena=s.ArenaId,renderer=SystemInfo.graphicsDeviceName,screenshots=files.ToArray(),travelled=travelled,castConfirmed=cast,firstPersonCast=fpCast,deathPresented=a.DeathPresented,ragdollFound=found,staffMechanism=s.cameraRig.Relic.HasMechanism,ragdollBodies=bodies,ragdollJoints=joints};
            System.IO.File.WriteAllText(Path.ChangeExtension(output,"json"),JsonUtility.ToJson(r,true));
            Application.Quit(travelled>.5f&&cast&&fpCast&&r.deathPresented&&found&&r.staffMechanism&&bodies==10&&joints==9&&files.Count==8?0:6);
        }
    }
}
