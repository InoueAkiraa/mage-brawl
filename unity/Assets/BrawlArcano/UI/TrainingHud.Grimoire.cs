using System;
using System.Collections.Generic;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace BrawlArcano.UI {
    public enum GrimoireSpread { Duel,Loadout,Rituals,Settings }

    public sealed partial class TrainingHud {
        const int GrimoireLayer=11;
        static readonly Vector2 BookPageSize=new Vector2(420,600);
        static readonly string[] ChapterNames={"DUELO","MAGIAS","RITUAIS","AJUSTES"};
        static readonly string[] ChapterIds={"duel","loadout","rituals","settings"};
        static readonly string[] ElementNames={"FOGO","ÁGUA","TROVÃO","TERRA","GELO","GRAVIDADE","VENTO","LUZ"};
        readonly Color bookInk=new Color(.16f,.083f,.071f),bookAccent=new Color(.34f,.18f,.09f),bookLine=new Color(.40f,.25f,.13f,.65f);
        GrimoirePresentationMesh bookGeometry;
        GrimoirePageTurn grimoireTurn;
        GrimoireAudio bookAudio;
        Camera bookCamera;
        RectTransform bookChrome,bookNav;Image bookLogo;
        bool bookAttached,baseBookLayerVisible,basePostProcessing;
        int bookWidth,bookHeight,bookGeneration;
        float bookCanvasScale;Rect bookSafeArea;
        GrimoireSpread grimoireSpread,pendingSpread;
        readonly CanvasGroup[] bookSpreads=new CanvasGroup[4];
        readonly RectTransform[,] bookPages=new RectTransform[4,2];
        readonly Image[] chapterButtons=new Image[4],bookSummaryPaints=new Image[8];
        readonly List<Image> bookPresetButtons=new List<Image>();
        readonly Dictionary<string,Button> bookControls=new Dictionary<string,Button>(StringComparer.Ordinal);
        Button previousChapter,nextChapter;
        Text bookArenaDescription,bookArenaCount,bookRitualSummary,bookRitualName,bookRitualDescription,bookRitualCounter,bookRitualDuration;
        ArcaneDialGraphic bookRitualEmblem;

        // Read-only proof of actual presentation and UI hit geometry, plus
        // deterministic review sampling of the real page-turn component.
        public GrimoireSpread CurrentGrimoireSpread=>grimoireSpread;
        public GrimoireSpread PendingGrimoireSpread=>pendingSpread;
        public bool GrimoireTurning=>grimoireTurn&&grimoireTurn.Busy;
        public float GrimoireTurnProgress=>grimoireTurn?grimoireTurn.Progress:1;
        public Camera GrimoireCamera=>bookCamera;
        public Transform GrimoireBookRoot=>bookGeometry?.Root;
        public Transform GrimoireLeftAnchor=>bookGeometry?.LeftAnchor;
        public Transform GrimoireRightAnchor=>bookGeometry?.RightAnchor;
        public Vector2 GrimoireContentSize=>bookGeometry!=null?bookGeometry.ContentSize:Vector2.zero;
        public GrimoirePageTurn GrimoireTurn=>grimoireTurn;
        public bool GrimoireVisible=>bookAttached&&bookCamera&&bookCamera.gameObject.activeInHierarchy&&lobby&&lobby.gameObject.activeInHierarchy;
        public string[] GrimoireLoadoutSnapshot=>loadout==null?Array.Empty<string>():(string[])loadout.Clone();
        public string GrimoireSelectedRitual=>selectedRitual;
        public string[] VisibleGrimoireControlIds=>bookControls.Where(x=>x.Value&&x.Value.gameObject.activeInHierarchy).Select(x=>x.Key).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        public bool TryGetGrimoireControlScreenPoint(string id,out Vector2 screen){
            screen=Vector2.zero;
            if(!bookControls.TryGetValue(id,out var button)||!button||!button.gameObject.activeInHierarchy||GrimoireTurning)return false;
            var rect=button.transform as RectTransform;if(!rect)return false;
            screen=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            return screen.x>=0&&screen.y>=0&&screen.x<=Screen.width&&screen.y<=Screen.height;
        }
        public bool SetGrimoireManualSamplingForReview(bool manual){
            if(!session||!session.ReviewControlled||!grimoireTurn)return false;
            grimoireTurn.ManualSampling=manual;return true;
        }
        public bool SampleGrimoireTurnForReview(float progress){
            if(!session||!session.ReviewControlled||!GrimoireVisible||!GrimoireTurning)return false;
            bool sampled=grimoireTurn.SampleForReview(progress);UpdateBookInk();return sampled;
        }

        void CreateGrimoireBook(){
            var world=session.cameraRig.view;
            var go=new GameObject("Lobby optical camera • physical grimoire",typeof(Camera));
            go.transform.SetParent(world.transform,false);bookCamera=go.GetComponent<Camera>();
            bookCamera.enabled=false;bookCamera.orthographic=true;bookCamera.nearClipPlane=.05f;bookCamera.farClipPlane=12;
            bookCamera.clearFlags=CameraClearFlags.Depth;bookCamera.cullingMask=1<<GrimoireLayer;
            bookCamera.allowHDR=true;bookCamera.allowMSAA=true;
            var additional=bookCamera.GetUniversalAdditionalCameraData();additional.renderType=CameraRenderType.Overlay;
            additional.SetRenderer(1);additional.renderShadows=false;
            additional.renderPostProcessing=true;additional.antialiasing=GraphicsQuality.CameraAA;
            additional.requiresColorOption=CameraOverrideOption.Off;additional.requiresDepthOption=CameraOverrideOption.Off;
            bookGeometry=GrimoirePresentationMesh.Build(go.transform,art,GrimoireLayer);
            // Mild X-only pitch reveals paper edges and cover depth without a
            // perspective/UI mismatch. Orthographic ink rectangles remain axis-aligned.
            bookGeometry.Root.localRotation=Quaternion.Euler(16,0,0);
            bookGeometry.Root.localPosition=new Vector3(0,0,4);
            grimoireTurn=bookGeometry.Root.gameObject.AddComponent<GrimoirePageTurn>();
            grimoireTurn.Initialize(bookGeometry.Hinge,bookGeometry.LeafSize,bookGeometry.PaperMaterial,
                bookGeometry.PaperReverseMaterial,bookGeometry.PaperEdgeMaterial,GrimoireLayer);
            // A restrained book-only key/rim supplements (never mutates) the
            // arena's own sun. Both are shadowless and excluded from gameplay.
            BookLight("Book studio key",go.transform,new Vector3(-1.2f,1.4f,1.2f),new Color(1,.88f,.72f),2.35f);
            BookLight("Book soft bounce",go.transform,new Vector3(1.5f,-.6f,1.5f),new Color(.71f,.82f,1),1.35f);
            go.SetActive(false);
        }
        static void BookLight(string title,Transform parent,Vector3 position,Color color,float strength){
            var g=new GameObject(title,typeof(Light));g.layer=GrimoireLayer;g.transform.SetParent(parent,false);g.transform.localPosition=position;
            var light=g.GetComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=strength;light.range=6.5f;
            light.cullingMask=1<<GrimoireLayer;light.shadows=LightShadows.None;
        }
        void ShowGrimoireLobby(bool preservePage=false){
            if(!bookCamera||session.Playing||session.Finished)return;
            if(!bookAttached){
                var world=session.cameraRig.view;var data=world.GetUniversalAdditionalCameraData();
                basePostProcessing=data.renderPostProcessing;baseBookLayerVisible=(world.cullingMask&(1<<GrimoireLayer))!=0;
                world.cullingMask&=~(1<<GrimoireLayer);data.renderPostProcessing=false;
                bookCamera.gameObject.SetActive(true);bookCamera.enabled=true;
                if(!data.cameraStack.Contains(bookCamera))data.cameraStack.Add(bookCamera);
                bookAttached=true;grimoireTurn.ManualSampling=false;bookGeneration++;
                SetBookSpread(preservePage?grimoireSpread:GrimoireSpread.Duel,true);bookWidth=bookHeight=0;
            }
            RefreshBookSummary();ProjectBookPages(true);
            // ShowLobby also serves native review; focus begins at actual tab/arena, not a hidden previous page.
            FocusBookPage();
        }
        void HideGrimoireLobby(){
            if(!bookCamera)return;
            bookGeneration++;bookAudio?.Stop();
            if(grimoireTurn){grimoireTurn.Cancel(false);grimoireTurn.ManualSampling=false;}
            if(bookAttached&&session&&session.cameraRig&&session.cameraRig.view){
                var world=session.cameraRig.view;var data=world.GetUniversalAdditionalCameraData();
                data.cameraStack.Remove(bookCamera);
                // Never restore a stale full culling mask or postprocess state
                // after Begin has already added the first-person optical layer.
                if(baseBookLayerVisible)world.cullingMask|=1<<GrimoireLayer;else world.cullingMask&=~(1<<GrimoireLayer);
                data.renderPostProcessing=session.cameraRig.WeaponCamera?false:basePostProcessing;
            }
            bookAttached=false;bookCamera.enabled=false;bookCamera.gameObject.SetActive(false);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        }
        void OnDisable(){
            if(bookAttached)HideGrimoireLobby();
        }
        void OnEnable(){
            if(lobby&&lobby.gameObject.activeSelf&&session&&!session.Playing&&!session.Finished)
                ShowGrimoireLobby(true);
        }
        void DisposeGrimoireLobby(){
            HideGrimoireLobby();
            if(grimoireTurn)Destroy(grimoireTurn);
            bookGeometry?.Dispose();bookGeometry=null;
            if(bookCamera)Destroy(bookCamera.gameObject);
            bookControls.Clear();
        }
        void RefreshBookGraphics(){
            if(bookCamera)bookCamera.GetUniversalAdditionalCameraData().antialiasing=GraphicsQuality.CameraAA;
            if(GrimoireVisible)ProjectBookPages(true);
            RefreshPanelFocus();
        }
        void ProjectBookPages(bool force=false){
            if(!GrimoireVisible||bookGeometry==null)return;
            int w=Screen.width,h=Screen.height;if(w<1||h<1)return;
            var safe=Screen.safeArea;
            if(safe.width<1||safe.height<1)safe=new Rect(0,0,w,h);
            float canvasScale=Mathf.Max(.01f,canvas.scaleFactor);
            if(!force&&bookWidth==w&&bookHeight==h&&bookSafeArea==safe&&Mathf.Abs(bookCanvasScale-canvasScale)<.001f)return;
            bookWidth=w;bookHeight=h;bookSafeArea=safe;bookCanvasScale=canvasScale;
            float aspect=w/(float)h,sw=safe.width/w,sh=safe.height/h;
            // Project into the real display-safe region without changing the
            // URP overlay viewport (which must match the world base camera).
            bookCamera.aspect=aspect;
            float halfHeight=Mathf.Max(2.72f/(2*.80f*sh),3.52f/(2*.94f*aspect*sw));
            bookCamera.orthographicSize=halfHeight;
            var center=safe.center;
            float x=(center.x/w-.5f)*2*halfHeight*aspect,y=(center.y/h-.5f)*2*halfHeight;
            bookGeometry.Root.localPosition=new Vector3(x,y+.0675f-.04f*halfHeight*sh,4);
            // Chrome stays within the same safe area as the physical book,
            // including narrow windows and displays with asymmetric insets.
            bookChrome.anchorMin=new Vector2(safe.xMin/w,safe.yMin/h);
            bookChrome.anchorMax=new Vector2(safe.xMax/w,safe.yMax/h);
            bookChrome.offsetMin=bookChrome.offsetMax=Vector2.zero;
            float safeWidth=safe.width/canvasScale,safeHeight=safe.height/canvasScale;
            bookNav.localScale=Vector3.one*Mathf.Min(1,Mathf.Max(.1f,(safeWidth-12)/704),Mathf.Max(.1f,safeHeight/540));
            bookLogo.rectTransform.localScale=Vector3.one*Mathf.Min(1,Mathf.Max(.1f,(safeWidth-12)/270),Mathf.Max(.1f,safeHeight/540));
            for(int i=0;i<bookSpreads.Length;i++)for(int side=0;side<2;side++){
                var a=side==0?bookGeometry.LeftAnchor:bookGeometry.RightAnchor;var page=bookPages[i,side];
                var half=bookGeometry.ContentSize*.5f;
                Vector2 lo=bookCamera.WorldToScreenPoint(a.TransformPoint(new Vector3(-half.x,-half.y,0)));
                Vector2 hi=bookCamera.WorldToScreenPoint(a.TransformPoint(new Vector3(half.x,half.y,0)));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(lobby,lo,null,out Vector2 p0);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(lobby,hi,null,out Vector2 p1);
                page.anchoredPosition=(p0+p1)*.5f;
                float k=Mathf.Max(.01f,Mathf.Min(Mathf.Abs(p1.x-p0.x)/BookPageSize.x,Mathf.Abs(p1.y-p0.y)/BookPageSize.y));
                page.localScale=Vector3.one*k;
            }
        }

        bool BookIdle=>GrimoireVisible&&!GrimoireTurning&&!session.Playing&&!session.Finished;
        public bool RequestGrimoireSpread(GrimoireSpread target){
            if((int)target<0||(int)target>=bookSpreads.Length||!BookIdle||target==grimoireSpread)return false;
            pendingSpread=target;int generation=++bookGeneration;
            bool forward=(int)target>(int)grimoireSpread;
            var old=bookSpreads[(int)grimoireSpread];old.interactable=false;old.blocksRaycasts=false;
            SetBookNavigation(false);
            if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
            bool started=grimoireTurn.TryTurn(forward,
                ()=>{if(generation==bookGeneration&&GrimoireVisible){SetBookSpread(target,false);RefreshBookSummary();}},
                ()=>{if(generation==bookGeneration&&GrimoireVisible){SetBookSpread(target,true);FocusBookPage();}});
            if(started)bookAudio?.PlayTurn(forward);
            if(!started){pendingSpread=grimoireSpread;SetBookSpread(grimoireSpread,true);FocusBookPage();}
            return started;
        }
        void SetBookSpread(GrimoireSpread page,bool settled){
            grimoireSpread=page;pendingSpread=page;
            for(int i=0;i<bookSpreads.Length;i++){
                var group=bookSpreads[i];if(!group)continue;
                bool current=i==(int)page;
                group.gameObject.SetActive(current);group.alpha=current&&settled?1:0;
                group.interactable=current&&settled;group.blocksRaycasts=current&&settled;
            }
            SetBookNavigation(settled);
        }
        void SetBookNavigation(bool enabled){
            for(int i=0;i<chapterButtons.Length;i++){
                if(!chapterButtons[i])continue;
                bool current=i==(int)grimoireSpread;
                chapterButtons[i].color=current?new Color(.43f,.27f,.12f,.99f):ink;
                var b=chapterButtons[i].GetComponent<Button>();var colors=b.colors;colors.disabledColor=Color.white;b.colors=colors;
                b.interactable=enabled&&!current;
            }
            if(previousChapter)previousChapter.interactable=enabled&&(int)grimoireSpread>0;
            if(nextChapter)nextChapter.interactable=enabled&&(int)grimoireSpread<bookSpreads.Length-1;
        }
        void FocusBookPage(){
            if(!BookIdle||!EventSystem.current)return;
            FocusFirst(bookSpreads[(int)grimoireSpread].transform);
        }
        static void FocusFirst(Transform panel){
            if(!panel||!EventSystem.current)return;
            foreach(var control in panel.GetComponentsInChildren<Button>(false)){
                if(control.isActiveAndEnabled&&control.IsInteractable()){
                    EventSystem.current.SetSelectedGameObject(control.gameObject);return;
                }
            }
            EventSystem.current.SetSelectedGameObject(null);
        }
        Transform ActiveControlPanel(){
            if(BookIdle)return lobby;
            if(result&&result.gameObject.activeInHierarchy)return result;
            if(pause&&pause.gameObject.activeInHierarchy)return pause;
            return null;
        }
        void RefreshPanelFocus(){
            var panel=ActiveControlPanel();
            if(!panel||!EventSystem.current)return;
            var current=EventSystem.current.currentSelectedGameObject;
            // A selected quality/chaos toggle becomes disabled when applied;
            // move keyboard focus to the next live control rather than trap it.
            if(current&&current.transform.IsChildOf(panel)){
                var button=current.GetComponent<Button>();
                if(button&&(!button.isActiveAndEnabled||!button.IsInteractable()))CyclePanelFocus(panel,false);
            }
        }
        static void CyclePanelFocus(Transform panel,bool reverse){
            if(!panel||!EventSystem.current)return;
            var selected=EventSystem.current.currentSelectedGameObject;
            var controls=panel.GetComponentsInChildren<Button>(false);
            if(controls.Length==0)return;
            int at=Array.FindIndex(controls,b=>b&&b.gameObject==selected);
            if(at<0&&reverse)at=0;
            for(int n=0;n<controls.Length;n++){
                at=(at+(reverse?-1:1)+controls.Length)%controls.Length;
                var b=controls[at];
                if(b&&b.isActiveAndEnabled&&b.IsInteractable()){
                    EventSystem.current.SetSelectedGameObject(b.gameObject);return;
                }
            }
        }
        void UpdateBookInk(){
            if(!GrimoireVisible||!GrimoireTurning)return;
            // ScreenSpaceOverlay ink stays native-resolution. Fade old
            // writing before the physical leaf curls over it; keep clear
            // during the crossing; reveal new writing as the leaf settles.
            float p=grimoireTurn.Progress;
            var group=bookSpreads[(int)grimoireSpread];
            group.alpha=p<.5f?1-Mathf.SmoothStep(0,1,Mathf.Clamp01(p/.18f)):
                Mathf.SmoothStep(0,1,Mathf.Clamp01((p-.82f)/.18f));
        }
        void Update(){
            if(GrimoireVisible){ProjectBookPages();UpdateBookInk();}
            var panel=ActiveControlPanel();
            var keyboard=Keyboard.current;
            if(!panel||keyboard==null)return;
            // Unity's default UI action map handles arrows, not Tab.
            // Use the actual live Selectables, with Shift+Tab reversal;
            // Tab in normal combat remains the authoritative score action.
            if(keyboard.tabKey.wasPressedThisFrame){
                CyclePanelFocus(panel,keyboard.leftShiftKey.isPressed||keyboard.rightShiftKey.isPressed);return;
            }
            if(!BookIdle)return;
            if(keyboard.pageUpKey.wasPressedThisFrame&&(int)grimoireSpread>0)
                RequestGrimoireSpread((GrimoireSpread)((int)grimoireSpread-1));
            else if(keyboard.pageDownKey.wasPressedThisFrame&&(int)grimoireSpread<bookSpreads.Length-1)
                RequestGrimoireSpread((GrimoireSpread)((int)grimoireSpread+1));
        }

        void RegisterBookControl(string id,Button b){
            if(b){bookControls[id]=b;b.gameObject.name="Grimoire control · "+id;}
        }
        void RegisterExistingBookSettings(Transform parent,string prefix){
            foreach(var b in parent.GetComponentsInChildren<Button>(true)){
                string id=null,caption=b.name;
                foreach(var tier in new[]{GraphicsTier.Potato,GraphicsTier.Medium,GraphicsTier.High})
                    if(caption==GraphicsQuality.Label(tier))id=prefix+"quality-"+GraphicsQuality.Key(tier);
                if(caption=="DESATIVADAS")id=prefix+"chaos-off";
                if(caption=="ATIVADAS")id=prefix+"chaos-on";
                if(id!=null){RegisterBookControl(id,b);if(prefix=="")b.onClick.AddListener(()=>bookAudio?.PlayConfirm());}
            }
        }
        Image BookButton(Transform parent,string id,string caption,Vector2 size,Vector2 position,Action action,Sprite sprite=null,Vector2? anchor=null){
            var frame=ButtonAt(parent,caption,size,position,()=>{if(BookIdle)action();},sprite,true);
            frame.gameObject.name="Grimoire control · "+id;
            if(anchor.HasValue){
                frame.rectTransform.anchorMin=frame.rectTransform.anchorMax=anchor.Value;frame.rectTransform.anchoredPosition=position;
            }
            RegisterBookControl(id,frame.GetComponent<Button>());return frame;
        }
        Text BookWriting(Transform page,string name,string text,int size,Vector2 dim,Vector2 pos,bool title=false,TextAnchor alignment=TextAnchor.MiddleCenter){
            return Label(page,name,text,size,title?bookAccent:bookInk,dim,pos,alignment,title);
        }
        void BookRule(Transform page,float y){
            var r=Rect(page,"Incised chapter ornament",new Vector2(386,12),new Vector2(0,y),new Vector2(.5f,.5f));
            var rule=r.gameObject.AddComponent<GrimoireRuleGraphic>();rule.color=bookLine;rule.raycastTarget=false;
        }
        void BookHeading(Transform page,string title,string subtitle,int folio){
            BookWriting(page,"Chapter title",title,31,new Vector2(406,45),new Vector2(0,266),true);
            BookWriting(page,"Chapter subtitle",subtitle,16,new Vector2(410,24),new Vector2(0,234));
            BookRule(page,215);BookWriting(page,"Folio",folio.ToString("00"),14,new Vector2(32,18),new Vector2(folio%2==0?182:-182,-287),true);
        }
        void BuildGrimoireLobby(){
            lobby=Full(root,"Grimoire • preparação em livro 3D");
            bookAudio=lobby.gameObject.AddComponent<GrimoireAudio>();
            // There is no painted book image or dimming UI rectangle over
            // the 3D cover; actual camera-rendered geometry carries the art.
            CreateGrimoireBook();
            bookChrome=Full(lobby,"Grimoire safe chrome");
            bookLogo=ImageAt(bookChrome,"Brawl Arcano",new Vector2(270,92),new Vector2(0,-48),Color.white,art.logo,new Vector2(.5f,1));
            for(int i=0;i<bookSpreads.Length;i++){
                var spread=Full(lobby,"Grimoire spread · "+(GrimoireSpread)i);
                bookSpreads[i]=spread.gameObject.AddComponent<CanvasGroup>();
                for(int side=0;side<2;side++)
                    bookPages[i,side]=Rect(spread,side==0?"Left ink page":"Right ink page",BookPageSize,Vector2.zero,new Vector2(.5f,.5f));
            }
            BuildDuelSpread(bookPages[0,0],bookPages[0,1]);
            BuildLoadoutSpread(bookPages[1,0],bookPages[1,1]);
            BuildRitualSpread(bookPages[2,0],bookPages[2,1]);
            BuildSettingsSpread(bookPages[3,0],bookPages[3,1]);
            var bottom=new Vector2(.5f,0);
            bookNav=Rect(bookChrome,"Chapter bookmark controls",new Vector2(704,58),Vector2.zero,bottom);
            bookNav.pivot=bottom;bookNav.anchoredPosition=Vector2.zero;
            for(int i=0;i<chapterButtons.Length;i++){
                var page=(GrimoireSpread)i;
                chapterButtons[i]=BookButton(bookNav,"chapter-"+ChapterIds[i],ChapterNames[i],new Vector2(140,40),
                    new Vector2((i-1.5f)*148,29),()=>RequestGrimoireSpread(page),anchor:bottom);
            }
            previousChapter=BookButton(bookNav,"previous-chapter","‹",new Vector2(44,40),new Vector2(-330,29),
                ()=>{if((int)grimoireSpread>0)RequestGrimoireSpread((GrimoireSpread)((int)grimoireSpread-1));},anchor:bottom).GetComponent<Button>();
            nextChapter=BookButton(bookNav,"next-chapter","›",new Vector2(44,40),new Vector2(330,29),
                ()=>{if((int)grimoireSpread<bookSpreads.Length-1)RequestGrimoireSpread((GrimoireSpread)((int)grimoireSpread+1));},anchor:bottom).GetComponent<Button>();
            SetBookSpread(GrimoireSpread.Duel,true);
        }

        void BuildDuelSpread(Transform left,Transform right){
            BookHeading(left,"PREPARAR O DUELO","TREINO ARCANO  ·  OFFLINE",1);
            BookWriting(left,"Arena title","ESCOLHA A ARENA",18,new Vector2(396,25),new Vector2(0,183),true);
            PlateAt(left,"Selected arena tablet",new Vector2(396,54),new Vector2(0,139),ink);
            BookButton(left,"arena-prev","‹",new Vector2(44,46),new Vector2(-172,139),()=>ChangeArena(-1));
            BookButton(left,"arena-next","›",new Vector2(44,46),new Vector2(172,139),()=>ChangeArena(1));
            arenaName=Label(left,"Arena escolhida","",23,paper,new Vector2(280,50),new Vector2(0,139),title:true);
            bookArenaCount=BookWriting(left,"Arena number","",17,new Vector2(385,20),new Vector2(0,101));
            bookArenaDescription=BookWriting(left,"Arena description","",17,new Vector2(392,90),new Vector2(0,45));
            bookArenaDescription.resizeTextForBestFit=true;bookArenaDescription.resizeTextMinSize=16;bookArenaDescription.resizeTextMaxSize=17;
            BookRule(left,-3);BookWriting(left,"Preset heading","CÓDEX DE PREPARAÇÃO",18,new Vector2(396,28),new Vector2(0,-25),true);
            for(int i=0;i<data.presets.Length;i++){
                int k=i;var preset=data.presets[i];float y=-73-i*65;
                var b=BookButton(left,"preset-"+preset.id,preset.name.ToUpperInvariant(),new Vector2(382,43),new Vector2(0,y),()=>{ApplyPreset(k);bookAudio?.PlayConfirm();});
                bookPresetButtons.Add(b);b.GetComponentInChildren<Text>().fontSize=20;
                BookWriting(left,"Preset annotation "+i,preset.tip,15,new Vector2(389,21),new Vector2(0,y-34));
            }

            BookHeading(right,"SEU GRIMÓRIO","OITO ELEMENTOS  ·  UM RITUAL",2);
            for(int i=0;i<8;i++){
                var p=new Vector2((i%4-1.5f)*89,157-i/4*84);
                PlateAt(right,"Summary tablet "+i,new Vector2(72,72),p,bookAccent);
                bookSummaryPaints[i]=ImageAt(right,"Summary spell painting "+i,new Vector2(65,65),p,Color.white);
                BookWriting(right,"Summary key "+i,(i+1).ToString(),14,new Vector2(24,18),p+new Vector2(-29,-28),true);
            }
            BookWriting(right,"Equipped ritual","RITUAL EQUIPADO",18,new Vector2(396,25),new Vector2(0,17),true);
            bookRitualSummary=BookWriting(right,"Ritual summary","",23,new Vector2(388,50),new Vector2(0,-14),true);
            BookButton(right,"duel-loadout","EDITAR MAGIAS",new Vector2(356,46),new Vector2(0,-83),()=>RequestGrimoireSpread(GrimoireSpread.Loadout));
            BookButton(right,"duel-rituals","ESCOLHER RITUAL",new Vector2(356,46),new Vector2(0,-143),()=>RequestGrimoireSpread(GrimoireSpread.Rituals));
            var start=BookButton(right,"begin","ENTRAR NA ARENA",new Vector2(368,67),new Vector2(0,-228),
                ()=>session.Begin((string[])loadout.Clone(),selectedRitual),art.goldPlate);
            var title=start.GetComponentInChildren<Text>();title.color=new Color(.16f,.085f,.035f);title.fontSize=22;
        }

        void BuildLoadoutSpread(Transform left,Transform right){
            BookHeading(left,"GRIMÓRIO","ELEMENTOS 01–04",3);BookHeading(right,"GRIMÓRIO","ELEMENTOS 05–08",4);
            for(int row=0;row<GameData.Elements.Length;row++){
                var parent=row<4?left:right;string family=GameData.Elements[row];int slot=row;
                float y=185-(row%4)*85;
                BookWriting(parent,"Family "+family,(row+1).ToString("00")+"  ·  "+ElementNames[row],17,new Vector2(400,23),new Vector2(0,y),true,TextAnchor.MiddleLeft);
                int index=0;
                foreach(var spell in data.spells)if(spell.spec.element==family){
                    var chosen=spell;int id=Array.IndexOf(data.spells,spell);
                    var p=new Vector2(-136+index*136,y-35);
                    var frame=BookButton(parent,"spell-"+chosen.spec.id,"",new Vector2(130,55),p,
                        ()=>{bool changed=loadout[slot]!=chosen.spec.id;loadout[slot]=chosen.spec.id;Inspect(chosen);RefreshChoices();if(changed)bookAudio?.PlayConfirm();});
                    choices[id]=frame;
                    ImageAt(frame.transform,"Painting",new Vector2(37,43),new Vector2(-43,0),Color.white,spell.illustration);
                    Label(frame.transform,"Name",spell.spec.name,16,paper,new Vector2(82,50),new Vector2(19,0),TextAnchor.MiddleLeft);
                    index++;
                }
            }
            BookRule(left,-135);BookRule(right,-135);
            largeArt=ImageAt(left,"Selected art",new Vector2(94,94),new Vector2(-142,-204),Color.white);
            itemName=BookWriting(left,"Selected","",23,new Vector2(284,49),new Vector2(54,-167),true);
            itemMetrics=BookWriting(left,"Cost","",18,new Vector2(272,67),new Vector2(53,-221));
            itemDescription=BookWriting(right,"Description","",16,new Vector2(390,69),new Vector2(0,-174));
            itemCounter=BookWriting(right,"Counter","",16,new Vector2(390,65),new Vector2(0,-245));
            itemCounter.color=new Color(.12f,.30f,.26f);
            // The chapter tabs remain the primary navigation; a discreet
            // keyboard/click return on the left page occupies its lower folio.
            BookButton(left,"loadout-duel","VOLTAR AO DUELO",new Vector2(212,26),new Vector2(0,-269),()=>RequestGrimoireSpread(GrimoireSpread.Duel));
        }
        void BuildRitualSpread(Transform left,Transform right){
            BookHeading(left,"RITUAIS","ESCOLHA UMA CATÁSTROFE",5);BookHeading(right,"REGISTRO ARCANO","PODER  ·  CONTRAJOGO",6);
            for(int i=0;i<data.ultimates.Length;i++){
                var ritual=data.ultimates[i];int k=i;float y=142-i*112;
                var b=BookButton(left,"ritual-"+ritual.id,"",new Vector2(382,94),new Vector2(0,y),
                    ()=>{bool changed=selectedRitual!=data.ultimates[k].id;selectedRitual=data.ultimates[k].id;RefreshChoices();if(changed)bookAudio?.PlayConfirm();});
                ritualFrames[i]=b;
                Label(b.transform,"Ritual name",ritual.name,22,paper,new Vector2(364,39),new Vector2(0,18),title:true);
                Label(b.transform,"Ritual subtitle",ritual.subtitle,16,paper,new Vector2(360,47),new Vector2(0,-21));
            }
            BookWriting(left,"Ritual condition","Eliminações carregam seu ritual; uma conjuração por duelo.",17,new Vector2(385,72),new Vector2(0,-176));
            BookButton(left,"rituals-duel","VOLTAR AO DUELO",new Vector2(275,42),new Vector2(0,-245),()=>RequestGrimoireSpread(GrimoireSpread.Duel));
            bookRitualEmblem=Dial(right,"Ritual • engraved seal",ArcaneDialKind.RitualMark,new Vector2(82,76),new Vector2(0,160),new Vector2(.5f,.5f));
            bookRitualName=BookWriting(right,"Ritual picked name","",26,new Vector2(396,61),new Vector2(0,94),true);
            bookRitualDescription=BookWriting(right,"Ritual picked description","",18,new Vector2(388,104),new Vector2(0,3));
            BookRule(right,-65);
            bookRitualCounter=BookWriting(right,"Ritual counterplay","",17,new Vector2(388,109),new Vector2(0,-128));bookRitualCounter.color=new Color(.12f,.30f,.26f);
            bookRitualDuration=BookWriting(right,"Ritual duration","",18,new Vector2(388,57),new Vector2(0,-228),true);
        }
        void BuildSettingsSpread(Transform left,Transform right){
            BookHeading(left,"AJUSTES","DUELAR À SUA MANEIRA",7);BookHeading(right,"MANUAL ARCANO","CONTROLES DO TREINO",8);
            GraphicsSelector(left,new Vector2(0,141),358);
            ChaosSelector(left,new Vector2(0,-1),358);
            RegisterExistingBookSettings(left,"");
            BookWriting(left,"Settings explanation","A qualidade gráfica é persistida. As anomalias de caos são opcionais e temporárias dentro do duelo normal.",
                19,new Vector2(385,94),new Vector2(0,-113));
            BookWriting(left,"Settings note","As arenas, os feitiços e o contrajogo permanecem os mesmos.",17,new Vector2(386,57),new Vector2(0,-192));
            BookButton(left,"settings-duel","VOLTAR AO DUELO",new Vector2(285,42),new Vector2(0,-252),()=>RequestGrimoireSpread(GrimoireSpread.Duel));
            string[] commands={"WASD    ·    Movimento","ESPAÇO    ·    Salto","SHIFT    ·    Impulso","1–8    ·    Selecionar magia","MOUSE    ·    Conjurar","R    ·    Ritual","I    ·    Inspecionar artefato","G    ·    Grimório / pausa"};
            for(int i=0;i<commands.Length;i++){
                float y=177-i*46;
                BookWriting(right,"Command "+i,commands[i],20,new Vector2(382,39),new Vector2(0,y),false,TextAnchor.MiddleLeft);
                if(i<commands.Length-1)ImageAt(right,"Command underline "+i,new Vector2(386,1),new Vector2(0,y-21),bookLine);
            }
            BookWriting(right,"Navigation keys","PgUp / PgDn  ·  Virar capítulo\nTab / setas  ·  Navegar",17,new Vector2(382,58),new Vector2(0,-245));
        }
        void RefreshBookSummary(){
            if(session&&session.Arena){
                if(bookArenaDescription)bookArenaDescription.text=session.Arena.Spec.desc;
                if(bookArenaCount){int n=Array.FindIndex(data.arenas,x=>x.spec.id==session.ArenaId);bookArenaCount.text=$"{n+1:00}  /  {data.arenas.Length:00}";}
            }
            if(loadout!=null)for(int i=0;i<bookSummaryPaints.Length&&i<loadout.Length;i++){
                if(bookSummaryPaints[i])bookSummaryPaints[i].sprite=data.Spell(loadout[i]).illustration;
            }
            if(loadout!=null&&data)for(int i=0;i<bookPresetButtons.Count;i++){
                var preset=data.presets[i];bool active=preset.ultimate==selectedRitual&&GameData.ResolveLoadout(data.Book,preset.spells).SequenceEqual(loadout);
                bookPresetButtons[i].color=active?new Color(.41f,.24f,.10f,.98f):ink;
            }
            var ritual=data&&selectedRitual!=null?data.Ritual(selectedRitual):null;
            if(ritual!=null){
                if(bookRitualSummary)bookRitualSummary.text=ritual.name;
                if(bookRitualName)bookRitualName.text=ritual.name;
                if(bookRitualDescription)bookRitualDescription.text=ritual.desc;
                if(bookRitualCounter)bookRitualCounter.text="CONTRAJOGO\n"+ritual.counter;
                if(bookRitualDuration)bookRitualDuration.text=$"{ritual.duration:0.#} s  ·  {data.combat.ultimateKills} eliminações";
                if(bookRitualEmblem)bookRitualEmblem.State(1,1,ColorUtility.TryParseHtmlString(ritual.color,out var c)?c:gold,true);
            }
        }
    }
}
