using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Gameplay;
using BrawlArcano.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BrawlArcano.UI {
    /// <summary>Native uGUI over original Brawl Arcano paintings, with a data-driven grimoire.</summary>
    public sealed partial class TrainingHud:MonoBehaviour {
        readonly Color gold=new Color(.90f,.71f,.38f),paper=new Color(.91f,.87f,.78f),ink=new Color(.06f,.047f,.10f,.94f);
        TrainingSession session;GameCatalog data;ArtCatalog art;Canvas canvas;RectTransform root,lobby,battle,pause,result;
        string[] loadout;string selectedRitual;SpellAsset inspection;
        Image[] slotPaint=new Image[8],cooldown=new Image[8];
        ArcaneDialGraphic[] slotFrame=new ArcaneDialGraphic[8],ritualMarks;
        RectTransform[] slotRoots=new RectTransform[8];
        Text[] slotKeys=new Text[8],slotCooldown=new Text[8];
        Image[] choices=new Image[24],ritualFrames=new Image[3];
        Text arenaName,itemName,itemDescription,itemMetrics,itemCounter,healthText,manaText,spellText,ritualText,clockText,scoreText,resultText;
        Image largeArt;ArcaneDialGraphic healthDial,manaDial,crossHair;
        Text spellMeta,statusText,worldTitle,worldNotice,worldSeconds;
        RectTransform worldEvent;ArcaneDialGraphic worldSeal;Image worldProgress;
        string shownEvent="";LiveEventPhase shownEventPhase;int shownEventSecond=-1;float hpTrail=1;
        int shownHp=int.MinValue,shownMana=int.MinValue,shownSecond=int.MinValue,shownMetaTime=int.MinValue;
        readonly int[] shownCooldown=new int[8],shownStatus=new int[6];
        readonly string[] shownSlotIds=new string[8];
        readonly System.Text.StringBuilder statusBuilder=new System.Text.StringBuilder(180),scoreBuilder=new System.Text.StringBuilder(120);
        SpellAsset shownMetaSpell;CastRejection shownRejection;bool shownAlive;
        int shownScoreHash;bool hasScoreHash;
        readonly Color vitality=new Color(.80f,.24f,.23f),essence=new Color(.24f,.70f,.90f);
        Sprite plainSprite;
        readonly List<Image[]> qualitySelectors=new List<Image[]>();
        readonly List<Text> qualityDescriptions=new List<Text>();
        Image anomaliesOffButton,anomaliesOnButton;
        Text chaosExplanation,battleModeText;
        RectTransform spellCaptionGround;
        bool shownChaosActive,shownChaosStun;
        string shownChaosEquipment;
        int shownChaosAttackTime=int.MinValue,shownChaosCharge=int.MinValue;
        string flashNotice;float flashUntil;
        public bool Paused=>pause&&pause.gameObject.activeSelf;
        public void Notify(string message){
            if(string.IsNullOrEmpty(message))return;
            flashNotice=message;flashUntil=Time.unscaledTime+2.6f;
            if(ritualText){ritualText.text=message;ritualText.color=gold;}
        }
        public void Initialize(TrainingSession s,GameCatalog d,ArtCatalog a){
            session=s;data=d;art=a;
            plainSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(.5f,.5f));
            var cv=new GameObject("Arcane interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            cv.transform.SetParent(transform,false);canvas=cv.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=50;
            var scaler=cv.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            root=cv.GetComponent<RectTransform>();
            if(!FindAnyObjectByType<EventSystem>()){
                var ev=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));ev.transform.SetParent(transform);
            }
            loadout=GameData.ResolveLoadout(data.Book,data.presets[0].spells);selectedRitual=data.presets[0].ultimate;
            BuildLobby();BuildBattle();BuildPause();BuildResult();
            session.graphics.Changed+=RefreshGraphics;RefreshGraphics(session.graphics.Current);
            RefreshChaos();
            Inspect(data.Spell(loadout[0]));RefreshChoices();
        }
        RectTransform Rect(Transform parent,string name,Vector2 size,Vector2 pos,Vector2 anchor){
            var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var r=g.GetComponent<RectTransform>();
            r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(.5f,.5f);r.sizeDelta=size;r.anchoredPosition=pos;return r;
        }
        RectTransform Full(Transform parent,string name){
            var r=Rect(parent,name,Vector2.zero,Vector2.zero,new Vector2(.5f,.5f));r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        Image ImageAt(Transform parent,string name,Vector2 size,Vector2 pos,Color color,Sprite sprite=null,Vector2? anchor=null){
            var r=Rect(parent,name,size,pos,anchor??new Vector2(.5f,.5f));var i=r.gameObject.AddComponent<Image>();i.color=color;i.sprite=sprite?sprite:plainSprite;i.raycastTarget=false;return i;
        }
        Text Label(Transform parent,string name,string text,int size,Color color,Vector2 dim,Vector2 pos,TextAnchor align=TextAnchor.MiddleCenter,bool title=false,Vector2? anchor=null){
            var r=Rect(parent,name,dim,pos,anchor??new Vector2(.5f,.5f));var t=r.gameObject.AddComponent<Text>();t.font=title?art.titleFont:art.bodyFont;
            t.text=text;t.fontSize=size;t.color=color;t.alignment=align;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.raycastTarget=false;
            // Diegetic ornaments remain unobstructed; only the combat glyphs
            // get a thin ink edge so pale skies, snow and lava cannot erase text.
            if(battle&&(parent==battle||parent.IsChildOf(battle)))InkEdge(t,1.42f);
            return t;
        }
        void InkEdge(Graphic graphic,float size){
            var edge=graphic.gameObject.AddComponent<Outline>();
            edge.effectColor=new Color(.045f,.025f,.075f,.94f);
            edge.effectDistance=new Vector2(size,-size);edge.useGraphicAlpha=true;
        }
        Image PlateAt(Transform parent,string name,Vector2 dim,Vector2 pos,Color tint){
            var r=Rect(parent,name,dim,pos,new Vector2(.5f,.5f));
            var image=r.gameObject.AddComponent<GrimoirePlateImage>();image.sprite=plainSprite;image.color=tint;image.raycastTarget=false;
            return image;
        }
        Image ButtonAt(Transform parent,string title,Vector2 dim,Vector2 pos,Action action,Sprite sprite=null,bool engraved=false){
            var i=engraved&&!sprite?PlateAt(parent,title,dim,pos,ink):ImageAt(parent,title,dim,pos,sprite?Color.white:ink,sprite);
            i.raycastTarget=true;
            var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;b.onClick.AddListener(()=>action());
            if(engraved)GrimoirePlateImage.Style(b);
            if(!string.IsNullOrEmpty(title)){
                var label=Label(i.transform,"Label",title,engraved?18:17,paper,dim-Vector2.one*8,Vector2.zero);
                if(title=="‹"||title=="›")label.fontSize=24;
            }
            return i;
        }
        void GraphicsSelector(Transform parent,Vector2 center,float width){
            // Engraved dark backing keeps the selector readable on sunny skies.
            PlateAt(parent,"Quality plate engraving",new Vector2(width+22,108),center+Vector2.up*3,new Color(.035f,.025f,.055f,.96f));
            Label(parent,"Graphics caption","QUALIDADE GRÁFICA",16,gold,new Vector2(width,23),center+Vector2.up*38,title:true);
            var buttons=new Image[3];float buttonWidth=(width-12)/3;
            for(int i=0;i<3;i++){
                var tier=(GraphicsTier)i;
                buttons[i]=ButtonAt(parent,GraphicsQuality.Label(tier),new Vector2(buttonWidth,38),center+Vector2.right*((i-1)*(buttonWidth+6)),()=>session.graphics.Apply(tier),engraved:true);
            }
            qualitySelectors.Add(buttons);
            qualityDescriptions.Add(Label(parent,"Graphics description","",13,paper,new Vector2(width+32,25),center-Vector2.up*34));
        }
        void ChaosSelector(Transform parent,Vector2 center,float width){
            // A counterpart to the graphics setting on the opposite side
            // of the logo, above the book and away from spell choices.
            PlateAt(parent,"Anomaly plate engraving",new Vector2(width+22,108),center+Vector2.up*3,new Color(.035f,.025f,.055f,.96f));
            Label(parent,"Anomaly caption","ANOMALIAS DE CAOS",16,gold,new Vector2(width,23),center+Vector2.up*38,title:true);
            float buttonWidth=(width-6)*.5f;
            anomaliesOffButton=ButtonAt(parent,"DESATIVADAS",new Vector2(buttonWidth,38),
                center-Vector2.right*((buttonWidth+6)*.5f),()=>{session.SetChaosEnabled(false);RefreshChaos();},engraved:true);
            anomaliesOnButton=ButtonAt(parent,"ATIVADAS",new Vector2(buttonWidth,38),
                center+Vector2.right*((buttonWidth+6)*.5f),()=>{session.SetChaosEnabled(true);RefreshChaos();},engraved:true);
            chaosExplanation=Label(parent,"Anomaly explanation","",13,paper,new Vector2(width+4,25),center-Vector2.up*34);
        }
        void RefreshChaos(){
            bool chaos=session.ChaosEnabled;
            Color chaosAccent=new Color(.75f,.91f,.98f);
            if(anomaliesOffButton&&anomaliesOnButton){
                for(int i=0;i<2;i++){
                    var image=i==0?anomaliesOffButton:anomaliesOnButton;
                    bool selected=i==(chaos?1:0);
                    image.color=selected?(i==0?new Color(.47f,.31f,.13f,.98f):new Color(.31f,.23f,.53f,.98f)):ink;
                    var button=image.GetComponent<Button>();var colors=button.colors;
                    colors.disabledColor=Color.white;button.colors=colors;button.interactable=!selected;
                    var title=image.GetComponentInChildren<Text>();
                    title.text=i==0?"DESATIVADAS":"ATIVADAS";
                    title.color=selected?(i==0?new Color(1,.86f,.54f):chaosAccent):paper;
                }
            }
            if(chaosExplanation){
                chaosExplanation.text="Duelo normal · anomalias aleatórias temporárias";
                chaosExplanation.color=chaos?chaosAccent:paper;
            }
            if(battleModeText){
                battleModeText.text=chaos?"TREINO OFFLINE  ·  CAOS HABILITADO  ·  G  GRIMÓRIO":"TREINO OFFLINE  ·  G  GRIMÓRIO";
                battleModeText.color=chaos?chaosAccent:new Color(.93f,.86f,.74f,.88f);
            }
            RefreshPanelFocus();
        }
        void RefreshGraphics(GraphicsTier tier){
            foreach(var row in qualitySelectors)for(int i=0;i<row.Length;i++){
                row[i].color=i==(int)tier?new Color(.47f,.31f,.13f,.98f):ink;
                var button=row[i].GetComponent<Button>();var colors=button.colors;
                colors.disabledColor=Color.white;button.colors=colors;button.interactable=i!=(int)tier;
            }
            string detail=tier==GraphicsTier.Potato?"Leve · resolução e sombras reduzidas":tier==GraphicsTier.Medium?"Equilíbrio · iluminação e fluidez":"Detalhe completo · resolução nativa";
            foreach(var label in qualityDescriptions)label.text=detail;
            RefreshBookGraphics();
        }
        void OnDestroy(){DisposeGrimoireLobby();if(session&&session.graphics)session.graphics.Changed-=RefreshGraphics;if(plainSprite)Destroy(plainSprite);}
        public static string ArenaTitle(ArenaSpec spec)=>spec.id=="island"?"Cidadela Astral":spec.name;
        void ChangeArena(int offset){
            int current=Array.FindIndex(data.arenas,a=>a.spec.id==session.ArenaId);
            int index=(current+offset+data.arenas.Length)%data.arenas.Length;
            if(session.SelectArena(data.arenas[index].spec.id)){RefreshArena();bookAudio?.PlayConfirm();}
        }
        void RefreshArena(){if(arenaName)arenaName.text=ArenaTitle(session.Arena.Spec);RefreshBookSummary();}
        void BuildLobby()=>BuildGrimoireLobby();
        void ApplyPreset(int i){var p=data.presets[i];loadout=GameData.ResolveLoadout(data.Book,p.spells);selectedRitual=p.ultimate;Inspect(data.Spell(loadout[0]));RefreshChoices();}
        void Inspect(SpellAsset s){
            inspection=s;largeArt.sprite=s.illustration;itemName.text=s.spec.name;
            itemMetrics.text=$"{s.spec.role}  ·  {s.spec.cost:0} mana\nRecarga {s.spec.cooldown:0.0}s  ·  Dano {s.spec.damage:0}";
            itemDescription.text=s.spec.desc;itemCounter.text="CONTRAJOGO\n"+s.spec.counter;
        }
        void RefreshChoices(){
            for(int i=0;i<data.spells.Length;i++)if(choices[i]){
                var sp=data.spells[i];choices[i].color=Array.IndexOf(loadout,sp.spec.id)>=0?Color.Lerp(ink,sp.Color,.40f):ink;
            }
            for(int i=0;i<ritualFrames.Length;i++)ritualFrames[i].color=data.ultimates[i].id==selectedRitual?new Color(.35f,.21f,.38f):ink;
            RefreshBookSummary();
        }
        ArcaneDialGraphic Dial(Transform parent,string name,ArcaneDialKind kind,Vector2 dim,Vector2 pos,Vector2 anchor){
            var r=Rect(parent,name,dim,pos,anchor);var g=r.gameObject.AddComponent<ArcaneDialGraphic>();
            g.kind=kind;g.raycastTarget=false;return g;
        }
        void BuildBattle()=>BuildBattleLayout();
        void CodexPanel(RectTransform panel,Vector2 size){
            ImageAt(panel,"Bronze codex outer binding",size+new Vector2(8,8),Vector2.zero,new Color(.41f,.26f,.12f,.99f));
            ImageAt(panel,"Aged dark leather",size,Vector2.zero,new Color(.068f,.037f,.086f,.99f));
            ImageAt(panel,"Inner gilt border",size-new Vector2(22,22),Vector2.zero,new Color(.58f,.36f,.16f,.92f));
            ImageAt(panel,"Inner vellum ink",size-new Vector2(25,25),Vector2.zero,new Color(.082f,.052f,.105f,.99f));
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2){
                var corner=ImageAt(panel,"Brass corner engraving",new Vector2(15,15),new Vector2(x*(size.x*.5f-19),y*(size.y*.5f-19)),gold);
                corner.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
        }
        void BuildPause(){
            pause=Full(root,"Pause");var i=pause.gameObject.AddComponent<Image>();i.color=new Color(.03f,.02f,.05f,.72f);
            CodexPanel(pause,new Vector2(610,488));
            Label(pause,"Title","GRIMÓRIO",38,gold,new Vector2(520,66),new Vector2(0,179),title:true);
            ImageAt(pause,"Incised folio rule",new Vector2(400,1.5f),new Vector2(0,139),new Color(.60f,.39f,.19f));
            Label(pause,"Text","No duelo, o grimório permanece equipado.\nO treino continua enquanto este painel está aberto.",20,paper,new Vector2(540,70),new Vector2(0,100));
            GraphicsSelector(pause,new Vector2(0,12),360);
            var resume=ButtonAt(pause,"VOLTAR",new Vector2(260,50),new Vector2(0,-82),()=>{ShowPause(false);Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;},engraved:true);
            var restart=ButtonAt(pause,"RECOMEÇAR TREINO",new Vector2(260,50),new Vector2(0,-144),()=>session.BackToLobby(),engraved:true);
            RegisterBookControl("pause-resume",resume.GetComponent<Button>());
            RegisterBookControl("pause-restart",restart.GetComponent<Button>());
            RegisterExistingBookSettings(pause,"pause-");
            Label(pause,"Folio","REGISTRO DO DUELO  ·  I",14,gold,new Vector2(340,23),new Vector2(0,-206),title:true);
            pause.gameObject.SetActive(false);
        }
        void BuildResult(){
            result=Full(root,"Result");result.gameObject.AddComponent<Image>().color=new Color(.03f,.02f,.05f,.78f);
            CodexPanel(result,new Vector2(690,420));
            Label(result,"Heading","FIM DO DUELO",42,gold,new Vector2(620,70),new Vector2(0,143),title:true);
            ImageAt(result,"Incised folio rule",new Vector2(450,1.5f),new Vector2(0,100),new Color(.60f,.39f,.19f));
            resultText=Label(result,"Winner","",32,paper,new Vector2(600,100),new Vector2(0,42),title:true);
            var again=ButtonAt(result,"NOVA PARTIDA",new Vector2(290,65),new Vector2(0,-85),()=>session.BackToLobby(),art.goldPlate);
            again.GetComponentInChildren<Text>().color=bookInk;
            RegisterBookControl("result-new",again.GetComponent<Button>());
            Label(result,"Folio","REGISTRO ARCANO  ·  II",14,gold,new Vector2(350,23),new Vector2(0,-171),title:true);
            result.gameObject.SetActive(false);
        }
        public void ShowLobby(){RefreshArena();RefreshChaos();lobby.gameObject.SetActive(true);battle.gameObject.SetActive(false);pause.gameObject.SetActive(false);result.gameObject.SetActive(false);ShowGrimoireLobby();}
        public void ShowGame(){HideGrimoireLobby();RefreshChaos();lobby.gameObject.SetActive(false);battle.gameObject.SetActive(true);pause.gameObject.SetActive(false);result.gameObject.SetActive(false);
            hpTrail=1;shownHp=shownMana=shownSecond=shownMetaTime=int.MinValue;shownMetaSpell=null;hasScoreHash=false;
            // A match may have ended before the anomaly's presentation
            // recovered. Never keep its collapsed spell row into a new duel.
            PresentAnomaly(false,true);
            for(int i=0;i<8;i++){shownSlotIds[i]=null;BindEffectiveSlot(session.Local,i);}
            for(int i=0;i<shownStatus.Length;i++)shownStatus[i]=int.MinValue;
            Refresh(false);}
        public void ShowPause(bool show){
            pause.gameObject.SetActive(show);
            if(show)FocusFirst(pause);
            else if(EventSystem.current&&EventSystem.current.currentSelectedGameObject&&EventSystem.current.currentSelectedGameObject.transform.IsChildOf(pause))
                EventSystem.current.SetSelectedGameObject(null);
        }
        public void ShowResult(string winner){HideGrimoireLobby();pause.gameObject.SetActive(false);resultText.text=winner=="Empate"?"Empate":"Vitória: "+winner;result.gameObject.SetActive(true);FocusFirst(result);}
        void RefreshWorldEvent(){
            var frame=session.LiveEvent;
            bool active=frame.IsActive;
            if(worldEvent.gameObject.activeSelf!=active)worldEvent.gameObject.SetActive(active);
            if(!active){shownEvent="";shownEventSecond=-1;return;}
            int seconds=Mathf.CeilToInt(frame.SecondsLeft);
            if(shownEvent!=frame.Spec.Id||shownEventPhase!=frame.Phase||shownEventSecond!=seconds){
                shownEvent=frame.Spec.Id;shownEventPhase=frame.Phase;shownEventSecond=seconds;
                bool warning=frame.Phase==LiveEventPhase.Warning;
                worldTitle.text=frame.Spec.Title;
                worldNotice.text=warning?frame.Spec.WarningText:frame.Phase==LiveEventPhase.Recovery?"O fenômeno está se dissipando":frame.Spec.ActiveText;
                worldSeconds.text=(warning?"AVISO":frame.Phase==LiveEventPhase.Active?"EVENTO ATIVO":"RETORNO")+"  ·  "+seconds+"s";
                var color=warning?gold:new Color(.71f,.88f,.96f);
                worldTitle.color=warning?GlyphGold:GlyphCool;worldProgress.color=color;worldSeal.State(1,1,color,true);
            }
            worldProgress.fillAmount=1-frame.Progress;
        }
        SpellAsset BindEffectiveSlot(ArcaneActor actor,int slot){
            string id=session.SpellIdAtSlot(actor,slot);
            var equipped=data.Spell(id);
            // A remapped key keeps its number, but uses the real spell's
            // painting and invalidates only its cached cooldown label.
            // Normal mana/selection/color updates read the returned asset.
            if(shownSlotIds[slot]!=id){
                shownSlotIds[slot]=id;
                slotPaint[slot].sprite=equipped.illustration;
                shownCooldown[slot]=int.MinValue;
            }
            return equipped;
        }
        void PresentAnomaly(bool active,bool force=false){
            if(!force&&shownChaosActive==active)return;
            shownChaosActive=active;
            // Roots own the entire painted well, radial ink, key and rim.
            // Hiding only the paints would leave stale spell information.
            for(int i=0;i<slotRoots.Length;i++){
                if(slotRoots[i])slotRoots[i].gameObject.SetActive(!active);
                shownCooldown[i]=int.MinValue;
            }
            ArrangeSpellReadouts(active);
            // Force metadata and remaining cooldown labels to reflect actual
            // timers after the anomaly, even if the selected spell is unchanged.
            shownMetaSpell=null;shownMetaTime=int.MinValue;
            shownChaosEquipment=null;shownChaosAttackTime=shownChaosCharge=int.MinValue;shownChaosStun=false;
        }
        public void Refresh(bool score){
            if(!isActiveAndEnabled||!session.Local||!battle.gameObject.activeSelf)return;
            ApplyBattleLayout();
            RefreshWorldEvent();
            var a=session.Local;var st=a.State;
            float hp=Mathf.Clamp01(st.Hp/data.player.maxHp),mana=Mathf.Clamp01(st.Mana/data.player.maxMana);
            hpTrail=Mathf.Max(hp,Mathf.MoveTowards(hpTrail,hp,Time.unscaledDeltaTime*.40f));
            healthDial.State(hp,hpTrail,vitality);manaDial.State(mana,mana,essence);
            int displayHp=Mathf.CeilToInt(st.Hp),displayMana=Mathf.FloorToInt(st.Mana);
            if(shownHp!=displayHp){shownHp=displayHp;healthText.text=displayHp.ToString();}
            if(shownMana!=displayMana){shownMana=displayMana;manaText.text=displayMana.ToString();}
            int sec=Mathf.CeilToInt(session.Remaining);
            if(shownSecond!=sec){shownSecond=sec;clockText.text=$"{sec/60:00}:{sec%60:00}";}
            bool anomaly=session.ChaosActive;
            PresentAnomaly(anomaly);
            if(anomaly){
                string equipment=session.ChaosEquipmentName;
                if(string.IsNullOrEmpty(equipment))equipment="EQUIPAMENTO TEMPORÁRIO";
                float remaining=Mathf.Max(0,session.ChaosAttackRemaining);
                int ticks=Mathf.CeilToInt(remaining*10),charge=Mathf.FloorToInt(session.ChaosCharge);
                bool stunned=st.Stun>0,readyAttack=st.Alive&&!stunned&&remaining<=0;
                if(shownChaosEquipment!=equipment||shownAlive!=st.Alive||shownChaosAttackTime!=ticks||shownChaosCharge!=charge||shownChaosStun!=stunned){
                    shownChaosEquipment=equipment;shownAlive=st.Alive;shownChaosAttackTime=ticks;shownChaosCharge=charge;shownChaosStun=stunned;
                    var accent=new Color(.76f,.92f,.99f);
                    spellText.text=st.Alive?equipment:"RESPAWN EM BREVE";
                    spellText.color=st.Alive?accent:paper;
                    spellMeta.text=!st.Alive?"":stunned?$"CARGA {charge}/100  ·  AÇÃO INTERROMPIDA":
                        ticks>0?$"CARGA {charge}/100  ·  RECARGA {ticks*.1f:0.0}s":$"CARGA {charge}/100  ·  1/2 TROCAR  ·  I INSPECIONAR";
                }
                chaosChargeGraphic.State(session.ChaosCharge*.01f,session.ChaosCharge*.01f,new Color(.48f,.91f,1),readyAttack);
                crossHair.State(1,1,new Color(.72f,.88f,.98f),readyAttack);
                crossHair.gameObject.SetActive(st.Alive);
            }else{
                var s=session.SelectedSpell;float rem=st.Remaining(s.spec.id,session.Clock);
                var rejection=st.CanCast(s.spec,session.Clock);
                spellText.text=st.Alive?s.spec.name:"RESPAWN EM BREVE";
                spellText.color=st.Alive?Color.Lerp(new Color(.98f,.90f,.73f),s.Color,.21f):paper;
                int metaTime=rem>.06f?Mathf.RoundToInt(rem*10):-1;
                if(shownMetaSpell!=s||shownAlive!=st.Alive||shownRejection!=rejection||shownMetaTime!=metaTime){
                    shownMetaSpell=s;shownAlive=st.Alive;shownRejection=rejection;shownMetaTime=metaTime;
                    spellMeta.text=!st.Alive?"":rejection==CastRejection.Mana?$"{s.spec.cost:0} MANA  ·  INSUFICIENTE":
                        rem>.06f?$"{s.spec.cost:0} MANA  ·  {rem:0.0}s":rejection==CastRejection.Stunned?"CONJURAÇÃO INTERROMPIDA":
                        rejection==CastRejection.Recovery?$"{s.spec.cost:0} MANA  ·  RECUPERAÇÃO":$"{s.spec.cost:0} MANA  ·  PRONTO";
                }
                crossHair.State(1,1,s.Color,rejection==CastRejection.None);crossHair.gameObject.SetActive(st.Alive);
                for(int i=0;i<8;i++){
                    var equipped=BindEffectiveSlot(a,i);float until=st.Remaining(equipped.spec.id,session.Clock);
                    cooldown[i].fillAmount=Mathf.Clamp01(until/equipped.spec.cooldown);
                    bool active=i==session.Selected;
                    slotFrame[i].State(1,1,equipped.Color,active);
                    slotPaint[i].color=st.Mana>=equipped.spec.cost?Color.white:new Color(.44f,.43f,.42f);
                    PlaceBattleSlot(i,active);
                    slotKeys[i].color=active?Color.Lerp(gold,equipped.Color,.27f):new Color(.82f,.76f,.65f);
                    slotCooldown[i].gameObject.SetActive(until>.12f);
                    int ticks=until<=.12f?-1:until>=1?1000+Mathf.CeilToInt(until):Mathf.RoundToInt(until*10);
                    if(shownCooldown[i]!=ticks){shownCooldown[i]=ticks;if(ticks>=0)slotCooldown[i].text=until>=1?Mathf.CeilToInt(until).ToString():until.ToString("0.0");}
                }
            }
            string activeRitual=session.ActiveRitual;bool ready=st.RitualCharge>=data.combat.ultimateKills&&!st.RitualUsed;
            string ritualId=!string.IsNullOrEmpty(activeRitual)?activeRitual:a.RitualId;
            var ritualSpec=data.Ritual(ritualId);
            Color ritualColor=ColorUtility.TryParseHtmlString(ritualSpec.color,out var rc)?rc:gold;
            for(int i=0;i<ritualMarks.Length;i++)ritualMarks[i].State(1,1,ritualColor,!st.RitualUsed&&i<st.RitualCharge||!string.IsNullOrEmpty(activeRitual));
            if(!string.IsNullOrEmpty(flashNotice)&&Time.unscaledTime<flashUntil){
                ritualText.text=flashNotice;ritualText.color=gold;
            }else{
                flashNotice=null;
                ritualText.text=!string.IsNullOrEmpty(activeRitual)?ritualSpec.name:
                    st.RitualUsed?"RITUAL ESGOTADO":ready?"R  ·  RITUAL PRONTO":ritualSpec.name;
                ritualText.color=ready?Color.Lerp(ritualColor,Color.white,.35f):paper;
            }
            bool statusDirty=false;
            void Check(int index,float value){
                int ticks=value<=.05f?-1:Mathf.RoundToInt(value*10);
                if(shownStatus[index]!=ticks){shownStatus[index]=ticks;statusDirty=true;}
            }
            Check(0,st.Burn);Check(1,st.Wet);Check(2,st.Frozen);Check(3,st.Stun);Check(4,st.Frozen<=.05f?st.Slow:0);Check(5,st.Shield);
            if(statusDirty){
                statusBuilder.Clear();
                void Status(float value,string name,string color){
                    if(value<=.05f)return;if(statusBuilder.Length>0)statusBuilder.Append("  ·  ");
                    statusBuilder.Append($"<color={color}>{name} {value:0.0}s</color>");
                }
                Status(st.Burn,"QUEIMANDO","#ffb46e");Status(st.Wet,"MOLHADO","#9dd8f6");Status(st.Frozen,"CONGELADO","#b3eeff");
                Status(st.Stun,"ATORDOADO","#e2d196");if(st.Frozen<=.05f)Status(st.Slow,"LENTO","#a6c7de");Status(st.Shield,"ESCUDO","#fff0a8");
                statusText.text=statusBuilder.ToString();
            }
            bool showStatus=st.Alive&&statusBuilder.Length>0;
            if(statusText.gameObject.activeSelf!=showStatus)statusText.gameObject.SetActive(showStatus);
            if(battleStatusGround.gameObject.activeSelf!=showStatus)battleStatusGround.gameObject.SetActive(showStatus);
            if(score||!st.Alive){
                int hash=17;foreach(var p in session.Actors)unchecked{hash=31*hash+p.State.Kills;hash=31*hash+p.State.Deaths;}
                if(!hasScoreHash||shownScoreHash!=hash){
                    hasScoreHash=true;shownScoreHash=hash;scoreBuilder.Clear();scoreBuilder.Append("PLACAR\n");
                    foreach(var p in session.Actors)scoreBuilder.Append(p.DisplayName).Append("  ").Append(p.State.Kills).Append(" / ").Append(p.State.Deaths).AppendLine();
                    scoreText.text=scoreBuilder.ToString();
                }
                if(!scoreText.gameObject.activeSelf)scoreText.gameObject.SetActive(true);
                if(!battleScoreGround.gameObject.activeSelf)battleScoreGround.gameObject.SetActive(true);
            }else{
                if(scoreText.gameObject.activeSelf)scoreText.gameObject.SetActive(false);
                if(battleScoreGround.gameObject.activeSelf)battleScoreGround.gameObject.SetActive(false);
            }
        }
    }
}
