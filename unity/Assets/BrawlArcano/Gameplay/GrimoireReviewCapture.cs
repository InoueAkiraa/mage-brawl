using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Player;
using BrawlArcano.UI;
using BrawlArcano.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace BrawlArcano.Gameplay {
    /// <summary>Actual Input System mouse/keyboard, EventSystem hit routing,
    /// mesh geometry and match authority review. No fake UI button invocation.</summary>
    public static class GrimoireReviewCapture {
        [Serializable] public sealed class InputProof {
            public string id,hit,focus;public Vector2 screen;public bool raycast,interactable;
        }
        [Serializable] public sealed class Shot {
            public string phase,screenshot,spread,arena,ritual,quality;public string[] spells;
            public bool turning,bookVisible,playing,paused,finished,chaos;
            public float turnProgress;
        }
        [Serializable] public sealed class Report {
            public string mode,arena,renderer,device,screenshot,quality;public int width,height,frames;
            public float medianMs,p90Ms,p99Ms,bookThickness,turnDepth,turnNonplanarity,turnFreeEdgeTravel;
            public int bookVertices,bookTriangles,turnVertices,turnTriangles,realClicks,controlsChecked,spellsTested,presetsTested,ritualsTested,arenasTested,qualitiesTested;
            public bool fullRoute,passed,geometryProved,projectionProved,turnProved,turnGateProved,keyboardFocusProved,keyboardPauseProved,
                selectionsPreserved,arenaPreviewProved,qualityPersisted,chaosOptional,beginProved,battleHudProved,castByMouse,
                pauseNoCast,pauseClockContinues,pauseQualityProved,resumeProved,returnProved,resultProved,reentryProved,cleanupProved;
            public bool keyboardPageTurnProved,submitDuringTurnBlocked,turnCancelledOnHide,turnReentryProved,turnDisableReentryProved,inputDevicesRestored,bookCameraRestored;
            public InputProof[] inputs;public Shot[] shots;
            public NativeProfile.Report idlePerformance,turnPerformance;
        }

        sealed class Driver:IDisposable {
            readonly Mouse mouse,previousMouse;readonly Keyboard keyboard,previousKeyboard;readonly TrainingSession s;readonly List<InputProof> inputs;
            readonly InputSettings originalSettings,editorReviewSettings;
            Vector2 last;
            public bool Restored{get;private set;}
            public Driver(TrainingSession s,List<InputProof> inputs){
                this.s=s;this.inputs=inputs;previousMouse=Mouse.current;previousKeyboard=Keyboard.current;
                originalSettings=InputSystem.settings;
                // Editor batch PlayMode has no focused Game View. Default
                // package settings route mouse/keyboard events to the editor
                // instead of the running player. Scope a cloned settings
                // object strictly to this test driver, never a native player.
                if(Application.isEditor&&Application.isBatchMode){
                    editorReviewSettings=UnityEngine.Object.Instantiate(originalSettings);
                    editorReviewSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    editorReviewSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings=editorReviewSettings;
                }
                mouse=InputSystem.AddDevice<Mouse>("GrimoireReviewMouse");
                keyboard=InputSystem.AddDevice<Keyboard>("GrimoireReviewKeyboard");
            }
            public void Dispose(){
                if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
                if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);
                if(editorReviewSettings){InputSystem.settings=originalSettings;UnityEngine.Object.Destroy(editorReviewSettings);}
                // Restore current physical devices if they still exist; do
                // not alter the player's global InputSystem configuration.
                if(previousMouse!=null&&previousMouse.added)previousMouse.MakeCurrent();
                if(previousKeyboard!=null&&previousKeyboard.added)previousKeyboard.MakeCurrent();
                Restored=InputSystem.settings==originalSettings&&!mouse.added&&!keyboard.added
                    &&(previousMouse==null||!previousMouse.added||Mouse.current==previousMouse)
                    &&(previousKeyboard==null||!previousKeyboard.added||Keyboard.current==previousKeyboard);
            }
            public bool Point(string id,out Vector2 p)=>s.hud.TryGetGrimoireControlScreenPoint(id,out p);
            public Button VisibleButton(string id)=>s.hud.GetComponentsInChildren<Button>(false).FirstOrDefault(b=>b&&b.name=="Grimoire control · "+id);
            static Button TopButton(Vector2 p){
                var ev=EventSystem.current;if(!ev)return null;
                var hits=new List<RaycastResult>();ev.RaycastAll(new PointerEventData(ev){position=p},hits);
                if(hits.Count==0)return null;
                // Actual front graphic must resolve to the receiving button.
                return hits[0].gameObject.GetComponentInParent<Button>();
            }
            public InputProof Ray(Vector2 p,string id){
                var b=TopButton(p);return new InputProof{id=id,screen=p,raycast=b,hit=b?b.name:"",interactable=b&&b.IsInteractable(),
                    focus=EventSystem.current&&EventSystem.current.currentSelectedGameObject?EventSystem.current.currentSelectedGameObject.name:""};
            }
            public IEnumerator Click(string id){
                Canvas.ForceUpdateCanvases();
                Require(Point(id,out var p),"Visible control not found: "+id);
                var hit=Ray(p,id);Require(hit.raycast&&hit.interactable&&hit.hit=="Grimoire control · "+id,"Pointer ray did not reach active button: "+id+" hit="+hit.hit);
                inputs.Add(hit);yield return ClickRaw(p);
                hit.focus=EventSystem.current&&EventSystem.current.currentSelectedGameObject?EventSystem.current.currentSelectedGameObject.name:"";
            }
            public string InputDiagnostic()=>$"appFocus={Application.isFocused},eventFocus={(EventSystem.current&&EventSystem.current.isFocused)},deviceEnabled={mouse.enabled}/{keyboard.enabled},position={mouse.position.ReadValue()},mousePressed={mouse.leftButton.isPressed},spread={s.hud.CurrentGrimoireSpread},pending={s.hud.PendingGrimoireSpread},turn={s.hud.GrimoireTurnProgress}";
            public IEnumerator ClickRaw(Vector2 p){
                last=p;InputSystem.QueueStateEvent(mouse,new MouseState{position=p});yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left));yield return null;
                Require(mouse.leftButton.isPressed&&Vector2.Distance(mouse.position.ReadValue(),p)<2,"Queued mouse event was not delivered: "+InputDiagnostic());
                InputSystem.QueueStateEvent(mouse,new MouseState{position=p});yield return null;yield return null;
                Require(!mouse.leftButton.isPressed,"Queued mouse release not delivered: "+InputDiagnostic());
            }
            public IEnumerator KeyPress(params Key[] keys){
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));yield return null;yield return null;
                Require(keys.All(k=>keyboard[k].isPressed),"Queued keyboard event not delivered: "+InputDiagnostic());
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;yield return null;
                Require(keys.All(k=>!keyboard[k].isPressed),"Queued keyboard release not delivered: "+InputDiagnostic());
            }
            public IEnumerator CastHold(){
                // Actual gameplay action map receives the same left pointer.
                // Holding through FixedUpdate avoids a graphics-dependent tap.
                InputSystem.QueueStateEvent(mouse,new MouseState{position=last}.WithButton(MouseButton.Left));
                for(int i=0;i<6;i++)yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=last});yield return null;yield return null;
            }
            public int CheckVisible(List<InputProof> evidence){
                int count=0;Canvas.ForceUpdateCanvases();
                var book=s.hud.GrimoireBookRoot;var camera=s.hud.GrimoireCamera;var size=s.hud.GrimoireContentSize;
                Require(book&&camera,"Projected book missing");
                Rect Bounds(Transform anchor){
                    var a=camera.WorldToScreenPoint(anchor.TransformPoint(new Vector3(-size.x*.5f,-size.y*.5f,0)));
                    var b=camera.WorldToScreenPoint(anchor.TransformPoint(new Vector3(size.x*.5f,size.y*.5f,0)));
                    Require(a.z>0&&b.z>0,"Page lies behind its optical camera");
                    return Rect.MinMaxRect(Mathf.Min(a.x,b.x)-7,Mathf.Min(a.y,b.y)-7,Mathf.Max(a.x,b.x)+7,Mathf.Max(a.y,b.y)+7);
                }
                var left=Bounds(s.hud.GrimoireLeftAnchor);var right=Bounds(s.hud.GrimoireRightAnchor);
                Require(left.xMax<=right.xMin+10&&left.xMin>=-8&&right.xMax<=Screen.width+8
                    &&Mathf.Min(left.yMin,right.yMin)>=-8&&Mathf.Max(left.yMax,right.yMax)<=Screen.height+8,"Invalid projected page safe areas");
                foreach(string id in s.hud.VisibleGrimoireControlIds){
                    var button=VisibleButton(id);Require(button,"Registered visible button absent: "+id);
                    if(!button.IsInteractable())continue; // selected/disabled button is not interactable
                    Require(Point(id,out var p),"Projected button off-screen: "+id);
                    var ray=Ray(p,id);Require(ray.raycast&&ray.interactable&&ray.hit=="Grimoire control · "+id,"Unreachable visible control "+id+" hit="+ray.hit);
                    var actual=TopButton(p);var rect=(RectTransform)actual.transform;var corners=new Vector3[4];rect.GetWorldCorners(corners);
                    var canvas=actual.GetComponentInParent<Canvas>();
                    var eventCamera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
                    var screen=corners.Select(c=>RectTransformUtility.WorldToScreenPoint(eventCamera,c)).ToArray();
                    float minX=screen.Min(x=>x.x),maxX=screen.Max(x=>x.x),minY=screen.Min(x=>x.y),maxY=screen.Max(x=>x.y);
                    Require(minX>=-2&&maxX<=Screen.width+2&&minY>=-2&&maxY<=Screen.height+2
                        &&maxX-minX>=11&&maxY-minY>=11,"Control cut or unusably small: "+id);
                    bool navigation=id.StartsWith("chapter-",StringComparison.Ordinal)||id=="next-chapter"||id=="previous-chapter";
                    if(!navigation)Require(left.Contains(p)||right.Contains(p),"Ink control projected beyond its physical paper: "+id);
                    evidence.Add(ray);count++;
                }
                Require(count>=2,"No actual visible page controls to check");
                return count;
            }
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException("GRIMOIRE REVIEW: "+message);}
        static string Other(string path,string suffix)=>Path.Combine(Path.GetDirectoryName(path),Path.GetFileNameWithoutExtension(path)+"-"+suffix+".png");
        static IEnumerator Save(string file){
            if(File.Exists(file))File.Delete(file);
            yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(file);
            for(int i=0;i<180&&(!File.Exists(file)||new FileInfo(file).Length<1024);i++)yield return null;
            Require(File.Exists(file)&&new FileInfo(file).Length>=1024,"Missing screenshot "+file);
        }
        static IEnumerator Record(TrainingSession s,string path,string phase,List<Shot> shots,bool main=false){
            string file=string.IsNullOrEmpty(path)?"":main?path:Other(path,phase);
            if(file!="")yield return Save(file);
            shots.Add(new Shot{phase=phase,screenshot=Path.GetFileName(file),spread=s.hud.CurrentGrimoireSpread.ToString(),
                arena=s.ArenaId,ritual=s.hud.GrimoireSelectedRitual,quality=GraphicsQuality.Key(s.graphics.Current),
                spells=s.hud.GrimoireLoadoutSnapshot?.ToArray()??Array.Empty<string>(),turning=s.hud.GrimoireTurning,
                bookVisible=s.hud.GrimoireVisible,playing=s.Playing,paused=s.hud.Paused,finished=s.Finished,chaos=s.ChaosEnabled,
                turnProgress=s.hud.GrimoireTurnProgress});
        }
        static IEnumerator WaitFor(Func<bool> p,string message,float timeout=18){
            float deadline=Time.realtimeSinceStartup+timeout;
            while(!p()&&Time.realtimeSinceStartup<deadline)yield return null;
            Require(p(),message);
        }
        static float Percentile(List<float> values,float p){values.Sort();return values[Mathf.Clamp(Mathf.CeilToInt(values.Count*p)-1,0,values.Count-1)];}
        static void CheckBook(TrainingSession s,Report r){
            var root=s.hud.GrimoireBookRoot;var camera=s.hud.GrimoireCamera;
            Require(s.hud.GrimoireVisible&&root&&camera&&camera.enabled&&camera.orthographic,"No real optical grimoire");
            var mesh=root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f&&f.sharedMesh&&f.gameObject.activeInHierarchy).ToArray();
            Require(mesh.Length>0,"Book has no active MeshFilter");
            float thick=0;int vertices=0,triangles=0;bool volume=false;
            foreach(var f in mesh){
                var m=f.sharedMesh;vertices+=m.vertexCount;thick=Mathf.Max(thick,m.bounds.size.z);
                for(int i=0;i<m.subMeshCount;i++)triangles+=(int)m.GetIndexCount(i)/3;
                volume|=m.bounds.size.z>.02f&&m.vertexCount>50&&m.subMeshCount>=2;
            }
            Require(volume&&vertices>100&&triangles>80&&root.GetComponentsInChildren<Collider>(true).Length==0,"A flat or colliding substitute is not a real book");
            Require(camera.cullingMask==(1<<root.gameObject.layer)&&(s.cameraRig.view.cullingMask&(1<<root.gameObject.layer))==0,"Book optical layer is not isolated");
            var baseData=s.cameraRig.view.GetUniversalAdditionalCameraData();
            // URP explicitly sets an Overlay's legacy Camera.clearFlags to
            // Nothing at Start. Its real depth-clear contract is clearDepth.
            var bookData=camera.GetUniversalAdditionalCameraData();
            Require(camera.transform.parent==s.cameraRig.view.transform&&bookData.clearDepth
                &&bookData.renderType==CameraRenderType.Overlay
                &&baseData.cameraStack.Count(c=>c==camera)==1&&!s.cameraRig.WeaponCamera,
                "Book camera not uniquely attached to real URP stack");
            r.bookThickness=Mathf.Max(r.bookThickness,thick);r.bookVertices=Mathf.Max(r.bookVertices,vertices);r.bookTriangles=Mathf.Max(r.bookTriangles,triangles);
            r.geometryProved=true;
        }
        static bool BookDetached(TrainingSession s,Camera camera){
            return camera&&!camera.enabled&&!camera.gameObject.activeInHierarchy&&!s.hud.GrimoireVisible
                &&s.hud.GrimoireBookRoot&&!s.hud.GrimoireBookRoot.gameObject.activeInHierarchy
                &&!s.cameraRig.view.GetUniversalAdditionalCameraData().cameraStack.Contains(camera);
        }
        static IEnumerator ProbeKeyboardPageTurn(TrainingSession s,Driver driver){
            Require(s.hud.SetGrimoireManualSamplingForReview(false),"Cannot restore production leaf timing");
            Require(s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel,"Keyboard route must start on duel");
            yield return driver.KeyPress(Key.PageDown);
            yield return WaitFor(()=>!s.hud.GrimoireTurning&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Loadout,"Actual Page Down did not turn in production time");
            yield return driver.KeyPress(Key.PageUp);
            yield return WaitFor(()=>!s.hud.GrimoireTurning&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel,"Actual Page Up did not restore duel in production time");
            Require(!s.hud.GrimoireTurn.Leaf.gameObject.activeInHierarchy,"Timed keyboard page leaf leaked");
        }
        static IEnumerator ProbeInterruptedTurn(TrainingSession s,Driver driver,Report r){
            var book=s.hud.GrimoireBookRoot;var camera=s.hud.GrimoireCamera;var leaf=s.hud.GrimoireTurn;
            var spells=Loadout(s);string ritual=s.hud.GrimoireSelectedRitual;
            Require(s.hud.SetGrimoireManualSamplingForReview(true),"Cannot sample interrupted leaf");
            Require(driver.Point("begin",out var begin),"Cannot resolve begin before page turn");
            yield return driver.Click("chapter-loadout");
            Require(s.hud.GrimoireTurning&&s.hud.SampleGrimoireTurnForReview(.37f),"Cannot start interruption fixture");
            yield return driver.ClickRaw(begin);
            Require(!s.Playing&&s.hud.GrimoireTurning&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel,
                "Hidden begin control activated through page curl");
            r.submitDuringTurnBlocked=true;
            // Explicit session transition fixture (NOT credited as a click):
            // production ShowGame cancels any pending physical leaf callback.
            s.Begin(spells,ritual);yield return null;yield return null;
            Require(s.Playing&&BookDetached(s,camera)&&!s.hud.GrimoireTurning&&!leaf.Leaf.gameObject.activeInHierarchy
                &&!s.hud.SampleGrimoireTurnForReview(1)&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel,
                "Hiding a moving leaf allowed a stale commit/render");
            r.turnCancelledOnHide=true;
            s.BackToLobby();yield return null;yield return null;
            Require(s.hud.GrimoireBookRoot==book&&s.hud.GrimoireCamera==camera&&s.hud.GrimoireVisible
                &&s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel&&!s.hud.GrimoireTurning
                &&!leaf.Leaf.gameObject.activeInHierarchy&&s.Actors.Count==0&&Loadout(s).SequenceEqual(spells)&&s.hud.GrimoireSelectedRitual==ritual,
                "Interrupted reveal left duplicate book, stale callbacks or choices");
            CheckBook(s,r);r.turnReentryProved=true;
            // Also audit component/object disable after midpoint, where
            // the pending target is already committed but the leaf is live.
            Require(s.hud.SetGrimoireManualSamplingForReview(true),"Cannot sample disable fixture");
            yield return driver.Click("chapter-loadout");
            Require(s.hud.SampleGrimoireTurnForReview(.56f)&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Loadout,"Uncommitted disable fixture");
            try{
                s.hud.gameObject.SetActive(false);yield return null;
                Require(BookDetached(s,camera)&&!s.hud.GrimoireTurning&&!leaf.Leaf.gameObject.activeInHierarchy,"Disabled HUD leaked optical camera or leaf");
            }finally{s.hud.gameObject.SetActive(true);}
            yield return null;yield return null;
            Require(s.hud.GrimoireCamera==camera&&s.hud.GrimoireBookRoot==book&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Loadout
                &&!s.hud.GrimoireTurning&&!leaf.Leaf.gameObject.activeInHierarchy&&Loadout(s).SequenceEqual(spells),"Re-enabled HUD lost committed chapter or choices");
            CheckBook(s,r);
            Require(s.hud.SetGrimoireManualSamplingForReview(true),"Cannot resume input after disable");
            yield return driver.Click("chapter-duel");
            Require(s.hud.SampleGrimoireTurnForReview(1),"Re-enabled page controls did not turn");
            yield return null;yield return null;
            Require(s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel&&!s.hud.GrimoireTurning,"Re-enable roundtrip failed");
            r.turnDisableReentryProved=true;
        }
        static float NonPlanar(Vector3[] front,int count){
            if(count<4)return 0;
            Vector3 a=front[0];int far=1;
            for(int i=1;i<count;i++)if((front[i]-a).sqrMagnitude>(front[far]-a).sqrMagnitude)far=i;
            Vector3 b=front[far],ab=b-a;int side=0;float best=0;
            for(int i=0;i<count;i++){
                float v=Vector3.Cross(ab,front[i]-a).sqrMagnitude;
                if(v>best){best=v;side=i;}
            }
            if(best<.000001f)return 0;var normal=Vector3.Cross(ab,front[side]-a).normalized;
            float depth=0;for(int i=0;i<count;i++)depth=Mathf.Max(depth,Mathf.Abs(Vector3.Dot(normal,front[i]-a)));
            return depth;
        }
        static IEnumerator Navigate(TrainingSession s,Driver driver,GrimoireSpread spread,Report r,List<InputProof> controls,List<Shot> shots,
            string path,bool proveTurn,bool manual,int profileFrames=0,string via=null){
            if(s.hud.CurrentGrimoireSpread==spread&&!s.hud.GrimoireTurning)yield break;
            s.ReviewControlled=manual;
            Require(s.hud.SetGrimoireManualSamplingForReview(manual)||!manual,"Page sampling requires lobby review control");
            var previous=s.hud.CurrentGrimoireSpread;string id=via??"chapter-"+spread.ToString().ToLowerInvariant();
            Require(driver.Point(id,out var click),"Missing chapter "+id);
            yield return driver.Click(id);
            Require(s.hud.GrimoireTurning&&s.hud.PendingGrimoireSpread==spread,"Chapter click did not schedule actual leaf");
            var leaf=s.hud.GrimoireTurn;Require(leaf&&leaf.Leaf&&leaf.LeafMesh&&leaf.LeafMesh.isReadable&&leaf.Leaf.gameObject.activeInHierarchy,"Turning mesh is absent");
            if(manual){
                var mesh=leaf.LeafMesh;var first=mesh.vertices;Vector3 hinge=leaf.HingeCenter,edge=leaf.FreeEdgeCenter;
                Require(s.hud.SampleGrimoireTurnForReview(.37f),"Cannot sample real page turn");
                var middle=mesh.vertices;int count=Mathf.Min(leaf.FrontVertexCount,middle.Length);float depth=0;
                for(int i=0;i<count;i++)depth=Mathf.Max(depth,Mathf.Abs(middle[i].z-first[i].z));
                float bend=NonPlanar(middle,count),travel=Vector3.Distance(edge,leaf.FreeEdgeCenter);
                Require(s.hud.CurrentGrimoireSpread==previous&&s.hud.GrimoireTurning&&depth>.02f&&bend>.005f&&travel>.04f
                    &&Vector3.Distance(hinge,leaf.HingeCenter)<.002f&&mesh.subMeshCount>=3&&mesh.uv.Length==mesh.vertexCount&&mesh.normals.Length==mesh.vertexCount,
                    "No real double-faced page curl at mid-turn");
                r.turnDepth=Mathf.Max(depth,r.turnDepth);r.turnNonplanarity=Mathf.Max(bend,r.turnNonplanarity);
                r.turnFreeEdgeTravel=Mathf.Max(travel,r.turnFreeEdgeTravel);r.turnVertices=mesh.vertexCount;
                r.turnTriangles=Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(int)mesh.GetIndexCount(i)/3);r.turnProved=true;
                if(proveTurn){
                    // A real second click at the same point cannot commit or
                    // schedule another chapter while the leaf is turning.
                    yield return driver.ClickRaw(click);
                    Require(s.hud.GrimoireTurning&&s.hud.CurrentGrimoireSpread==previous&&s.hud.PendingGrimoireSpread==spread,"Input escaped page-turn gate");
                    r.turnGateProved=true;
                    if(profileFrames>0){
                        using(var prof=new NativeProfile(s)){
                            for(int i=0;i<profileFrames;i++){yield return null;prof.Sample();}
                            r.turnPerformance=prof.Finish(s,GraphicsQuality.Key(s.graphics.Current));
                        }
                    }
                    yield return Record(s,path,"turn-mid",shots);
                }
                Require(s.hud.SampleGrimoireTurnForReview(.56f)&&s.hud.CurrentGrimoireSpread==spread&&s.hud.GrimoireTurning,"Chapter was not committed exactly at turn midpoint");
                Require(s.hud.SampleGrimoireTurnForReview(1),"Could not settle page");
            }else{
                yield return WaitFor(()=>!s.hud.GrimoireTurning,"Production-time page turn did not settle");
                r.turnProved=true;
            }
            yield return null;yield return null;
            Require(!s.hud.GrimoireTurning&&s.hud.CurrentGrimoireSpread==spread&&!leaf.Leaf.gameObject.activeInHierarchy,"Page turn leak or wrong stationary page");
            CheckBook(s,r);r.controlsChecked+=driver.CheckVisible(controls);r.projectionProved=true;
            if(proveTurn)yield return Record(s,path,"turn-settled",shots);
        }
        static void CheckBattleKeys(TrainingSession s){
            Canvas.ForceUpdateCanvases();
            var rects=s.hud.GetComponentsInChildren<RectTransform>(false);
            Rect Bounds(RectTransform t){
                var corners=new Vector3[4];t.GetWorldCorners(corners);
                var points=corners.Select(c=>RectTransformUtility.WorldToScreenPoint(null,c)).ToArray();
                return Rect.MinMaxRect(points.Min(p=>p.x),points.Min(p=>p.y),points.Max(p=>p.x),points.Max(p=>p.y));
            }
            var slots=Enumerable.Range(1,8).Select(i=>rects.Single(t=>t.name=="Grimoire seal "+i)).ToArray();
            for(int i=0;i<slots.Length;i++){
                var key=slots[i].GetComponentsInChildren<Text>(false).Single(t=>t.name=="Key "+i);
                Require(key.text==(i+1).ToString(),"Battle slot key identity lost");
                var bounds=Bounds(key.rectTransform);
                Require(bounds.width>=9&&bounds.height>=9&&bounds.xMin>=0&&bounds.yMin>=0&&bounds.xMax<=Screen.width&&bounds.yMax<=Screen.height,"Battle key outside screen");
                for(int j=0;j<slots.Length;j++)if(i!=j)
                    Require(!bounds.Overlaps(Bounds(slots[j])),"Battle key covered by another seal: "+(i+1));
            }
        }
        static string[] Loadout(TrainingSession s)=>s.hud.GrimoireLoadoutSnapshot?.ToArray()??Array.Empty<string>();
        static bool Canonical(TrainingSession s,string[] ids)=>ids.Length==8&&GameData.ResolveLoadout(s.catalog.Book,ids).SequenceEqual(ids)
            &&ids.Distinct().Count()==8;
        static bool ArenaPreview(TrainingSession s,string previous){
            // Actual arena prefab + its own world-look rig, book stays optical
            // in camera-local space rather than replacing the selected map.
            var world=s.cameraRig.view;
            return s.ArenaId!=previous&&s.Arena&&s.Arena.Spec.id==s.ArenaId&&world&&world.enabled
                &&Vector3.Dot(world.transform.forward,(Vector3.up*2-world.transform.position).normalized)>.88f
                &&UnityEngine.Object.FindObjectsByType<ArenaRuntime>(FindObjectsSortMode.None).Count(a=>a.gameObject.activeInHierarchy)==1;
        }

        public static IEnumerator Exercise(TrainingSession s,string path,bool fullRoute,int frames,Action<Report> completed){
            bool native=!string.IsNullOrEmpty(path);
            var clicks=new List<InputProof>();var controls=new List<InputProof>();var shots=new List<Shot>();var times=new List<float>();
            var originalTier=s.graphics.Current;string originalArena=s.ArenaId;
            bool hadPreference=PlayerPrefs.HasKey(GraphicsQuality.PreferenceKey);
            int preference=PlayerPrefs.GetInt(GraphicsQuality.PreferenceKey,(int)originalTier);
            bool originalReview=s.ReviewControlled;bool originalChaos=s.ChaosEnabled;
            var r=new Report{mode="menu-book-flow",arena=originalArena,quality=GraphicsQuality.Key(originalTier),width=Screen.width,height=Screen.height,
                renderer=SystemInfo.graphicsDeviceType.ToString(),device=SystemInfo.graphicsDeviceName,frames=frames,fullRoute=fullRoute,screenshot=path??""};
            // Only lobby page time is sampled. Gameplay input is restored
            // before every real entry, unlike the frozen VFX reviews.
            s.ReviewControlled=true;
            var driver=new Driver(s,clicks);
            using(driver){
                try{
                    yield return null;yield return null;
                    CheckBook(s,r);
                    Require(!s.Playing&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel,"Duel preparation must open first");
                    yield return ProbeKeyboardPageTurn(s,driver);r.keyboardPageTurnProved=true;
                    // Audit cancellation through the real session state before
                    // the all-control route; preserve original preparation.
                    yield return ProbeInterruptedTurn(s,driver,r);
                    Require(s.hud.SetGrimoireManualSamplingForReview(true),"Cannot enable manual leaf sampling");
                    r.controlsChecked+=driver.CheckVisible(controls);r.projectionProved=true;
                    using(var prof=new NativeProfile(s)){
                        for(int i=0;i<frames;i++){yield return null;times.Add(Time.unscaledDeltaTime*1000);prof.Sample();}
                        r.idlePerformance=prof.Finish(s,r.quality);
                    }
                    r.medianMs=Percentile(times,.5f);r.p90Ms=Percentile(times,.9f);r.p99Ms=Percentile(times,.99f);
                    yield return Record(s,path,"duel",shots,true);
                    // Wrap through six actual prefabs using the projected controls.
                    int arenaSteps=fullRoute?s.catalog.arenas.Length:2;
                    for(int i=0;i<arenaSteps;i++){
                        string previous=s.ArenaId;
                        yield return driver.Click("arena-next");yield return null;yield return null;
                        Require(ArenaPreview(s,previous),"Arena selection did not change actual world/preview");
                        CheckBook(s,r);r.arenasTested++;
                    }
                    if(fullRoute)Require(s.ArenaId==originalArena,"Six arena arrows did not wrap");
                    string beforePrev=s.ArenaId;yield return driver.Click("arena-prev");yield return null;yield return null;
                    Require(ArenaPreview(s,beforePrev),"Previous arena did not change actual world");r.arenaPreviewProved=true;
                    // Return to the requested native pilot arena using the
                    // very same visible arrow (also in the short route).
                    for(int i=0;i<s.catalog.arenas.Length&&s.ArenaId!=originalArena;i++){
                        yield return driver.Click("arena-next");yield return null;
                    }
                    Require(s.ArenaId==originalArena,"Could not restore requested arena");
                    // Every real preset sets all spells and its ritual.
                    var presets=s.catalog.presets.Skip(1).Concat(s.catalog.presets.Take(1)).ToArray();
                    foreach(var preset in fullRoute?presets:presets.Take(1).ToArray()){
                        yield return driver.Click("preset-"+preset.id);
                        Require(Loadout(s).SequenceEqual(GameData.ResolveLoadout(s.catalog.Book,preset.spells))
                            &&s.hud.GrimoireSelectedRitual==preset.ultimate,"Preset is not bound to actual loadout "+preset.id);
                        r.presetsTested++;
                    }
                    yield return Record(s,path,"preset",shots);
                    yield return Navigate(s,driver,GrimoireSpread.Loadout,r,controls,shots,path,true,true,frames);
                    Require(Canonical(s,Loadout(s)),"Invalid initial spell loadout");
                    for(int slot=0;slot<GameData.Elements.Length;slot++){
                        int row=slot;var initial=Loadout(s);var family=GameData.Elements[row];
                        var spells=s.catalog.spells.Where(a=>a.spec.element==family).Select(a=>a.spec.id).ToList();
                        var order=spells.Where(id=>id!=initial[row]).Concat(new[]{initial[row]}).ToArray();
                        foreach(string spell in fullRoute?order:order.Take(1).ToArray()){
                            var old=Loadout(s);yield return driver.Click("spell-"+spell);var now=Loadout(s);
                            Require(Canonical(s,now)&&now[row]==spell&&now.Where((_,i)=>i!=row).SequenceEqual(old.Where((_,i)=>i!=row)),"Spell changed wrong family "+spell);
                            r.spellsTested++;
                        }
                    }
                    yield return Record(s,path,"loadout",shots);
                    // Page shortcuts use the same physical hinge and data.
                    // Exercise explicit routes too, not merely ray-test them.
                    if(fullRoute){
                        yield return Navigate(s,driver,GrimoireSpread.Duel,r,controls,shots,path,false,true,0,"loadout-duel");
                        yield return Navigate(s,driver,GrimoireSpread.Loadout,r,controls,shots,path,false,true,0,"duel-loadout");
                        yield return Navigate(s,driver,GrimoireSpread.Rituals,r,controls,shots,path,false,true,0,"next-chapter");
                        yield return Navigate(s,driver,GrimoireSpread.Loadout,r,controls,shots,path,false,true,0,"previous-chapter");
                    }
                    // Real keyboard navigation must keep focus on a live
                    // button, not a hidden page or disabled chapter.
                    var initialFocus=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
                    bool keyboardMoved=false;
                    foreach(var key in new[]{Key.DownArrow,Key.RightArrow,Key.UpArrow,Key.LeftArrow}){
                        yield return driver.KeyPress(key);
                        var focus=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
                        if(focus&&focus!=initialFocus&&focus.activeInHierarchy&&focus.GetComponent<Button>()&&focus.GetComponent<Button>().IsInteractable()){
                            keyboardMoved=true;break;
                        }
                    }
                    Require(keyboardMoved,"Actual arrow navigation did not move live UI focus");
                    var beforeTab=EventSystem.current.currentSelectedGameObject;
                    yield return driver.KeyPress(Key.Tab);
                    var afterTab=EventSystem.current.currentSelectedGameObject;
                    Require(afterTab&&afterTab!=beforeTab&&afterTab.GetComponent<Button>()&&afterTab.GetComponent<Button>().IsInteractable(),"Actual Tab did not reach a live control");
                    yield return driver.KeyPress(Key.LeftShift,Key.Tab);
                    Require(EventSystem.current.currentSelectedGameObject==beforeTab,"Shift+Tab did not reverse focus");r.keyboardFocusProved=true;
                    var custom=Loadout(s);
                    yield return Navigate(s,driver,GrimoireSpread.Rituals,r,controls,shots,path,false,true);
                    var ritualOrder=s.catalog.ultimates.Select(u=>u.id).Where(id=>id!=s.hud.GrimoireSelectedRitual).Concat(new[]{s.hud.GrimoireSelectedRitual});
                    foreach(string ritual in fullRoute?ritualOrder.ToArray():ritualOrder.Take(1).ToArray()){
                        yield return driver.Click("ritual-"+ritual);
                        Require(s.hud.GrimoireSelectedRitual==ritual&&Loadout(s).SequenceEqual(custom),"Ritual click changed spells or wrong ritual");
                        r.ritualsTested++;
                    }
                    string selectedRitual=s.hud.GrimoireSelectedRitual;
                    yield return Record(s,path,"rituals",shots);
                    if(fullRoute){
                        yield return Navigate(s,driver,GrimoireSpread.Duel,r,controls,shots,path,false,true,0,"rituals-duel");
                        yield return Navigate(s,driver,GrimoireSpread.Rituals,r,controls,shots,path,false,true,0,"duel-rituals");
                    }
                    yield return Navigate(s,driver,GrimoireSpread.Settings,r,controls,shots,path,false,true);
                    // Start with a different tier: CLI overrides intentionally
                    // do not persist, so the initial display may disagree with
                    // stored preferences until the first actual quality click.
                    foreach(var tier in new[]{GraphicsTier.Potato,GraphicsTier.Medium,GraphicsTier.High}.Where(t=>t!=originalTier).Concat(new[]{originalTier})){
                        yield return driver.Click("quality-"+GraphicsQuality.Key(tier));
                        Require(s.graphics.Current==tier&&PlayerPrefs.HasKey(GraphicsQuality.PreferenceKey)
                            &&PlayerPrefs.GetInt(GraphicsQuality.PreferenceKey)==(int)tier
                            &&QualitySettings.renderPipeline==s.graphics.Asset(tier)
                            &&QualitySettings.globalTextureMipmapLimit==(2-(int)tier)
                            &&s.hud.GrimoireCamera.GetUniversalAdditionalCameraData().antialiasing==GraphicsQuality.CameraAA,
                            "Quality setting not bound to actual renderer/persisted");
                        r.qualitiesTested++;yield return null;CheckBook(s,r);r.controlsChecked+=driver.CheckVisible(controls);
                    }
                    r.qualityPersisted=true;
                    if(s.ChaosEnabled)yield return driver.Click("chaos-off");
                    Require(!s.ChaosEnabled,"Chaos must be optionally disabled");
                    yield return driver.Click("chaos-on");Require(s.ChaosEnabled,"Chaos not toggled");
                    yield return driver.Click("chaos-off");Require(!s.ChaosEnabled,"Chaos off not toggled");
                    yield return driver.Click("chaos-on");Require(s.ChaosEnabled,"Chaos did not persist on");r.chaosOptional=true;
                    yield return Record(s,path,"settings",shots);
                    yield return Navigate(s,driver,GrimoireSpread.Duel,r,controls,shots,path,false,true,0,"settings-duel");
                    Require(Loadout(s).SequenceEqual(custom)&&s.hud.GrimoireSelectedRitual==selectedRitual,"Turning reset choices");
                    r.selectionsPreserved=true;
                    string matchArena=s.ArenaId;
                    Camera bookCamera=s.hud.GrimoireCamera;
                    int rootBefore=UnityEngine.Object.FindObjectsByType<ArenaRuntime>(FindObjectsSortMode.None).Count(x=>x.gameObject.activeInHierarchy);
                    s.ReviewControlled=false;
                    yield return driver.Click("begin");yield return WaitFor(()=>s.Playing&&s.Local,"Real begin click failed");
                    Require(s.Local.Loadout.SequenceEqual(custom)&&s.Local.RitualId==selectedRitual&&s.ChaosEnabled&&s.ArenaId==matchArena
                        &&s.graphics.Current==originalTier&&!s.hud.GrimoireVisible&&s.cameraRig.WeaponCamera&&s.cameraRig.WeaponCamera.enabled
                        &&BookDetached(s,bookCamera),"Match used wrong settings or book still in battle");
                    if(native)Require(Cursor.lockState==CursorLockMode.Locked,"Native match did not capture pointer");
                    r.beginProved=true;CheckBattleKeys(s);r.battleHudProved=true;
                    yield return Record(s,path,"battle",shots);
                    // Genuine input action (native). Editor may not have a
                    // focused game window, so its fallback is only a state
                    // fixture: never advertise a mouse cast from that path.
                    bool cast=false;Action<ArcaneActor,SpellAsset> callback=(a,spell)=>{if(a==s.Local)cast=true;};
                    s.Magic.CastConfirmed+=callback;
                    try{
                        yield return driver.KeyPress(Key.Digit1);
                        yield return driver.CastHold();
                    }finally{s.Magic.CastConfirmed-=callback;}
                    r.castByMouse=cast;
                    if(native)Require(cast,"Native left pointer did not conjure via gameplay action map");
                    yield return Record(s,path,"battle-cast",shots);
                    yield return driver.KeyPress(Key.Tab); // actual score action
                    // KeyPress releases Tab; scoreboard correctness remains
                    // covered by canonical HUD PlayMode test.
                    yield return driver.KeyPress(Key.G);
                    Require(s.hud.Paused&&s.Playing,"Actual G input did not open pause");
                    var pauseFocus=EventSystem.current.currentSelectedGameObject;
                    Require(pauseFocus&&pauseFocus.name.StartsWith("Grimoire control · pause-",StringComparison.Ordinal)&&pauseFocus.GetComponent<Button>().IsInteractable(),"Pause did not focus a live control");
                    yield return driver.KeyPress(Key.Tab);
                    Require(EventSystem.current.currentSelectedGameObject&&EventSystem.current.currentSelectedGameObject!=pauseFocus&&EventSystem.current.currentSelectedGameObject.name.StartsWith("Grimoire control · pause-",StringComparison.Ordinal),"Pause keyboard traversal escaped panel");r.keyboardPauseProved=true;
                    if(native)Require(Cursor.lockState!=CursorLockMode.Locked,"Pause kept pointer trapped");
                    float pauseClock=s.Clock;int pauseCasts=0;Action<ArcaneActor,SpellAsset> pausedCast=(a,spell)=>{if(a==s.Local)pauseCasts++;};
                    s.Magic.CastConfirmed+=pausedCast;
                    try{
                        var alternate=originalTier==GraphicsTier.Potato?GraphicsTier.Medium:GraphicsTier.Potato;
                        yield return driver.Click("pause-quality-"+GraphicsQuality.Key(alternate));
                        Require(s.graphics.Current==alternate&&s.hud.Paused&&s.Playing,"Pause quality restarted the match");
                        yield return Record(s,path,"pause-settings",shots);
                        yield return driver.Click("pause-quality-"+GraphicsQuality.Key(originalTier));
                        Require(s.graphics.Current==originalTier&&s.hud.Paused&&s.Playing,"Pause quality could not restore");
                        yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                    }finally{s.Magic.CastConfirmed-=pausedCast;}
                    r.pauseNoCast=pauseCasts==0;r.pauseClockContinues=s.Clock>pauseClock;r.pauseQualityProved=true;
                    Require(r.pauseNoCast&&r.pauseClockContinues,"Pause UI conjured a spell or froze the live duel incorrectly");
                    yield return driver.Click("pause-resume");
                    Require(!s.hud.Paused&&s.Playing,"Resume control did not restore duel");
                    if(native)Require(Cursor.lockState==CursorLockMode.Locked,"Resume did not recapture pointer");
                    r.resumeProved=true;yield return Record(s,path,"resumed",shots);
                    yield return driver.KeyPress(Key.G);Require(s.hud.Paused,"Second G could not reopen pause");
                    yield return driver.Click("pause-restart");yield return WaitFor(()=>!s.Playing&&s.hud.GrimoireVisible,"Return to lobby failed");
                    Require(s.cameraRig.WeaponCamera==null&&Loadout(s).SequenceEqual(custom)&&s.hud.GrimoireSelectedRitual==selectedRitual&&s.ChaosEnabled,"Returning lost selection or first person camera");
                    Require(s.hud.GrimoireCamera==bookCamera&&s.hud.GrimoireVisible,"Return allocated/replaced book camera");
                    CheckBook(s,r);r.returnProved=true;s.ReviewControlled=true;
                    yield return Navigate(s,driver,GrimoireSpread.Duel,r,controls,shots,path,false,true);
                    yield return Record(s,path,"returned-lobby",shots);
                    // Actual second start, then fixture credits real CombatState
                    // and FixedUpdate invokes Finish/result. No fake ShowResult.
                    s.ReviewControlled=false;
                    yield return driver.Click("begin");yield return WaitFor(()=>s.Playing&&s.Local,"Second real match start failed");
                    for(int i=s.Local.State.Kills;i<10;i++)s.Local.State.CreditKill(false);
                    yield return WaitFor(()=>s.Finished&&!s.Playing,"Authoritative win threshold did not show result");
                    Require(s.Winner==s.Local.DisplayName,"Wrong real result winner");
                    Require(EventSystem.current.currentSelectedGameObject&&EventSystem.current.currentSelectedGameObject.name=="Grimoire control · result-new","Result did not focus its real new-match control");
                    yield return Record(s,path,"result",shots);
                    r.resultProved=true;
                    yield return driver.Click("result-new");yield return WaitFor(()=>!s.Finished&&!s.Playing&&s.hud.GrimoireVisible,"Result new match did not return");
                    s.ReviewControlled=true;
                    yield return Navigate(s,driver,GrimoireSpread.Duel,r,controls,shots,path,false,true);
                    Require(Loadout(s).SequenceEqual(custom)&&s.hud.GrimoireSelectedRitual==selectedRitual&&s.ChaosEnabled&&s.graphics.Current==originalTier,"Result reset user's settings");
                    yield return Record(s,path,"result-return",shots);
                    s.ReviewControlled=false;
                    yield return driver.Click("begin");yield return WaitFor(()=>s.Playing&&s.Local,"Reentry real begin failed");
                    Require(s.Actors.Count==4&&s.Local.Loadout.SequenceEqual(custom)&&s.Local.RitualId==selectedRitual&&BookDetached(s,bookCamera)
                        &&s.cameraRig.WeaponCamera&&s.cameraRig.view.GetUniversalAdditionalCameraData().cameraStack.Count(c=>c==s.cameraRig.WeaponCamera)==1,
                        "Reentry duplicated player or camera");
                    yield return Record(s,path,"reentry",shots);r.reentryProved=true;
                    // Cleanup via actual user path.
                    yield return driver.KeyPress(Key.G);Require(s.hud.Paused,"Reentry pause failed");
                    yield return driver.Click("pause-restart");yield return WaitFor(()=>!s.Playing&&s.hud.GrimoireVisible,"Final cleanup failed");
                    yield return null;yield return null;
                    Require(s.cameraRig.WeaponCamera==null&&s.Actors.Count==0&&UnityEngine.Object.FindObjectsByType<ArenaRuntime>(FindObjectsSortMode.None).Count(a=>a.gameObject.activeInHierarchy)==rootBefore
                        &&s.cameraRig.view.GetUniversalAdditionalCameraData().cameraStack.Count(c=>c==s.hud.GrimoireCamera)==1,"Duplicate or leaked native scene/camera");
                    Require(s.hud.GrimoireCamera==bookCamera,"Final lobby allocated/replaced book camera");CheckBook(s,r);
                    r.bookCameraRestored=true;r.cleanupProved=true;
                    r.inputs=clicks.Concat(controls).ToArray();r.realClicks=clicks.Count;r.shots=shots.ToArray();
                    r.passed=r.geometryProved&&r.projectionProved&&r.turnProved&&r.turnGateProved&&r.keyboardFocusProved&&r.keyboardPauseProved
                        &&r.selectionsPreserved&&r.arenaPreviewProved&&r.qualityPersisted&&r.chaosOptional&&r.beginProved&&r.battleHudProved
                        &&(!native||r.castByMouse)&&r.pauseNoCast&&r.pauseClockContinues&&r.pauseQualityProved&&r.resumeProved&&r.returnProved&&r.resultProved&&r.reentryProved&&r.cleanupProved
                        &&r.keyboardPageTurnProved&&r.submitDuringTurnBlocked&&r.turnCancelledOnHide&&r.turnReentryProved&&r.turnDisableReentryProved&&r.bookCameraRestored;
                    Require(r.passed,"Book flow gate incomplete");
                }finally{
                    s.ReviewControlled=true;
                    s.hud.SetGrimoireManualSamplingForReview(false);
                    s.ReviewControlled=originalReview;
                    if(s.Playing||s.Finished)s.BackToLobby();
                    s.SetChaosEnabled(originalChaos);s.graphics.Apply(originalTier,false);
                    if(hadPreference)PlayerPrefs.SetInt(GraphicsQuality.PreferenceKey,preference);else PlayerPrefs.DeleteKey(GraphicsQuality.PreferenceKey);
                    PlayerPrefs.Save();
                }
            }
            // Dispose removes both review devices and restores the prior
            // current hardware. Report only after cleanup, not from finally.
            r.inputDevicesRestored=driver.Restored;r.passed&=r.inputDevicesRestored;
            Require(r.passed,"Review InputSystem devices leaked");
            completed?.Invoke(r);
        }
        // Independent production-time check: actual elapsed unscaled Update,
        // not review sampling. Useful in PlayMode before the larger route.
        public static IEnumerator ProbeAutomaticTurn(TrainingSession s){
            var old=s.ReviewControlled;s.ReviewControlled=true;
            using(var driver=new Driver(s,new List<InputProof>())){
                try{
                    Require(s.hud.SetGrimoireManualSamplingForReview(false),"Cannot enable production leaf timing");
                    yield return null;yield return driver.Click("chapter-loadout");
                    Require(s.hud.GrimoireTurning||s.hud.CurrentGrimoireSpread==GrimoireSpread.Loadout,"Actual click did not begin turn: "+driver.InputDiagnostic());
                    yield return WaitFor(()=>!s.hud.GrimoireTurning&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Loadout,"Automatic page turn did not settle");
                    Require(s.hud.GrimoireTurn&&s.hud.GrimoireTurn.Leaf&&!s.hud.GrimoireTurn.Leaf.gameObject.activeInHierarchy,"Automatic leaf leaked");
                    yield return driver.KeyPress(Key.PageUp);
                    yield return WaitFor(()=>!s.hud.GrimoireTurning&&s.hud.CurrentGrimoireSpread==GrimoireSpread.Duel,"Actual Page Up reverse production turn failed");
                }finally{s.ReviewControlled=old;}
            }
        }
        public static IEnumerator Run(TrainingSession s,string path,string[] args){
            int frames=8;var a=args.FirstOrDefault(x=>x.StartsWith("--review-frames=",StringComparison.Ordinal));
            if(a!=null&&int.TryParse(a.Substring(16),out var n))frames=Mathf.Clamp(n,8,30);
            bool full=!args.Contains("--book-short");Report report=null;
            var stack=new Stack<IEnumerator>();stack.Push(Exercise(s,path,full,frames,r=>report=r));
            // Flatten our nested review iterators to capture failures now,
            // rather than leaving a native player alive until CLI timeout.
            Exception error=null;
            while(stack.Count>0){
                var top=stack.Peek();bool moved=false;object item=null;
                try{moved=top.MoveNext();if(moved)item=top.Current;}
                catch(Exception e){error=e;break;}
                if(!moved){(stack.Pop() as IDisposable)?.Dispose();continue;}
                if(item is IEnumerator nested){stack.Push(nested);continue;}
                yield return item;
            }
            while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();
            if(error!=null||report==null||!report.passed){Debug.LogError("GRIMOIRE NATIVE FAIL "+(error!=null?error.ToString():"no report"));Application.Quit(6);yield break;}
            File.WriteAllText(Path.ChangeExtension(path,"json"),JsonUtility.ToJson(report,true));
            Debug.Log("GRIMOIRE NATIVE PASS "+report.realClicks+" real clicks "+report.width+"x"+report.height+" "+report.quality);
            Application.Quit(0);
        }
    }
}
