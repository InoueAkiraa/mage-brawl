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
    public sealed class TrainingHud:MonoBehaviour {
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
        public bool Paused=>pause&&pause.gameObject.activeSelf;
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
            if(battle&&(parent==battle||parent.IsChildOf(battle)))InkEdge(t,1.12f);
            return t;
        }
        void InkEdge(Graphic graphic,float size){
            var edge=graphic.gameObject.AddComponent<Outline>();
            edge.effectColor=new Color(.045f,.025f,.075f,.94f);
            edge.effectDistance=new Vector2(size,-size);edge.useGraphicAlpha=true;
        }
        Image ButtonAt(Transform parent,string title,Vector2 dim,Vector2 pos,Action action,Sprite sprite=null){
            var i=ImageAt(parent,title,dim,pos,sprite?Color.white:ink,sprite);i.raycastTarget=true;
            var b=i.gameObject.AddComponent<Button>();b.targetGraphic=i;b.onClick.AddListener(()=>action());
            if(!string.IsNullOrEmpty(title))Label(i.transform,"Label",title,17,paper,dim-Vector2.one*8,Vector2.zero);
            return i;
        }
        void GraphicsSelector(Transform parent,Vector2 center,float width){
            // Engraved dark backing keeps the selector readable on sunny skies.
            ImageAt(parent,"Quality plate bevel",new Vector2(width+22,108),center+Vector2.up*3,new Color(.40f,.28f,.14f,.89f));
            ImageAt(parent,"Quality plate ink",new Vector2(width+18,104),center+Vector2.up*3,new Color(.035f,.025f,.055f,.96f));
            Label(parent,"Graphics caption","QUALIDADE GRÁFICA",14,gold,new Vector2(width,23),center+Vector2.up*38,title:true);
            var buttons=new Image[3];float buttonWidth=(width-12)/3;
            for(int i=0;i<3;i++){
                var tier=(GraphicsTier)i;
                buttons[i]=ButtonAt(parent,GraphicsQuality.Label(tier),new Vector2(buttonWidth,38),center+Vector2.right*((i-1)*(buttonWidth+6)),()=>session.graphics.Apply(tier));
            }
            qualitySelectors.Add(buttons);
            qualityDescriptions.Add(Label(parent,"Graphics description","",13,paper,new Vector2(width+32,25),center-Vector2.up*34));
        }
        void ChaosSelector(Transform parent,Vector2 center,float width){
            // A counterpart to the graphics setting on the opposite side
            // of the logo, above the book and away from spell choices.
            ImageAt(parent,"Anomaly plate bevel",new Vector2(width+22,108),center+Vector2.up*3,new Color(.40f,.28f,.14f,.89f));
            ImageAt(parent,"Anomaly plate ink",new Vector2(width+18,104),center+Vector2.up*3,new Color(.035f,.025f,.055f,.96f));
            Label(parent,"Anomaly caption","ANOMALIAS DE CAOS",14,gold,new Vector2(width,23),center+Vector2.up*38,title:true);
            float buttonWidth=(width-6)*.5f;
            anomaliesOffButton=ButtonAt(parent,"DESATIVADAS",new Vector2(buttonWidth,38),
                center-Vector2.right*((buttonWidth+6)*.5f),()=>{session.SetChaosEnabled(false);RefreshChaos();});
            anomaliesOnButton=ButtonAt(parent,"ATIVADAS",new Vector2(buttonWidth,38),
                center+Vector2.right*((buttonWidth+6)*.5f),()=>{session.SetChaosEnabled(true);RefreshChaos();});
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
        }
        void RefreshGraphics(GraphicsTier tier){
            foreach(var row in qualitySelectors)for(int i=0;i<row.Length;i++){
                row[i].color=i==(int)tier?new Color(.47f,.31f,.13f,.98f):ink;
                var button=row[i].GetComponent<Button>();var colors=button.colors;
                colors.disabledColor=Color.white;button.colors=colors;button.interactable=i!=(int)tier;
            }
            string detail=tier==GraphicsTier.Potato?"Leve · resolução e sombras reduzidas":tier==GraphicsTier.Medium?"Equilíbrio · iluminação e fluidez":"Detalhe completo · resolução nativa";
            foreach(var label in qualityDescriptions)label.text=detail;
        }
        void OnDestroy(){if(session&&session.graphics)session.graphics.Changed-=RefreshGraphics;if(plainSprite)Destroy(plainSprite);}
        public static string ArenaTitle(ArenaSpec spec)=>spec.id=="island"?"Cidadela Astral":spec.name;
        void ChangeArena(int offset){
            int current=Array.FindIndex(data.arenas,a=>a.spec.id==session.ArenaId);
            int index=(current+offset+data.arenas.Length)%data.arenas.Length;
            if(session.SelectArena(data.arenas[index].spec.id))RefreshArena();
        }
        void RefreshArena(){if(arenaName)arenaName.text=ArenaTitle(session.Arena.Spec);}
        void BuildLobby(){
            lobby=Full(root,"Grimoire • preparação");
            var curtain=lobby.gameObject.AddComponent<Image>();curtain.color=new Color(.02f,.015f,.045f,.40f);curtain.raycastTarget=true;
            ImageAt(lobby,"Brawl Arcano",new Vector2(360,136),new Vector2(0,360),Color.white,art.logo);
            ImageAt(lobby,"Livro aberto",new Vector2(1520,666),new Vector2(0,-25),Color.white,art.grimoire);
            Label(lobby,"Edition","TREINO ARCANO  •  UNITY",20,gold,new Vector2(540,34),new Vector2(0,273),title:true);
            ChaosSelector(lobby,new Vector2(-565,370),338);
            GraphicsSelector(lobby,new Vector2(565,370),338);
            Label(lobby,"Prepare","PREPARAR\nO DUELO",29,gold,new Vector2(280,100),new Vector2(-530,174),title:true);
            Label(lobby,"Arena title","ESCOLHA A ARENA",15,gold,new Vector2(270,24),new Vector2(-530,111),title:true);
            ImageAt(lobby,"Arena panel",new Vector2(282,48),new Vector2(-530,70),ink);
            ButtonAt(lobby,"‹",new Vector2(33,42),new Vector2(-651,70),()=>ChangeArena(-1));
            ButtonAt(lobby,"›",new Vector2(33,42),new Vector2(-409,70),()=>ChangeArena(1));
            arenaName=Label(lobby,"Arena escolhida","",16,paper,new Vector2(198,42),new Vector2(-530,70),title:true);
            RefreshArena();
            for(int i=0;i<data.presets.Length;i++){
                int k=i;ButtonAt(lobby,data.presets[i].name.ToUpperInvariant(),new Vector2(230,42),new Vector2(-530,9-i*52),()=>ApplyPreset(k));
            }
            Label(lobby,"Ritual","ESCOLHA SEU RITUAL",16,gold,new Vector2(270,27),new Vector2(-530,-159),title:true);
            for(int i=0;i<data.ultimates.Length;i++){
                int k=i;
                ritualFrames[i]=ButtonAt(lobby,data.ultimates[i].name,new Vector2(242,32),new Vector2(-530,-194-i*38),()=>{selectedRitual=data.ultimates[k].id;RefreshChoices();});
            }
            var start=ButtonAt(lobby,"ENTRAR NA ARENA",new Vector2(286,58),new Vector2(-530,-325),()=>session.Begin((string[])loadout.Clone(),selectedRitual),art.goldPlate);
            start.GetComponentInChildren<Text>().color=new Color(.16f,.085f,.035f);
            // Eight families, three choices each, with illustrated buttons.
            for(int row=0;row<GameData.Elements.Length;row++){
                var family=GameData.Elements[row];int slot=row;
                Label(lobby,"Family "+family,(row+1).ToString("00"),19,gold,new Vector2(44,40),new Vector2(-326,199-row*57),title:true);
                int index=0;
                foreach(var spell in data.spells)if(spell.spec.element==family){
                    var chosen=spell;int id=Array.IndexOf(data.spells,spell);
                    var p=new Vector2(-236+index*165,199-row*57);
                    var frame=ButtonAt(lobby,"",new Vector2(156,49),p,()=>{loadout[slot]=chosen.spec.id;Inspect(chosen);RefreshChoices();});
                    choices[id]=frame;
                    ImageAt(frame.transform,"Painting",new Vector2(46,44),new Vector2(-51,0),Color.white,spell.illustration);
                    Label(frame.transform,"Name",spell.spec.name,14,paper,new Vector2(102,43),new Vector2(20,0),TextAnchor.MiddleLeft);
                    index++;
                }
            }
            largeArt=ImageAt(lobby,"Selected art",new Vector2(290,290),new Vector2(503,105),Color.white);
            itemName=Label(lobby,"Selected", "",26,gold,new Vector2(320,72),new Vector2(503,-62),title:true);
            itemMetrics=Label(lobby,"Cost", "",17,paper,new Vector2(320,56),new Vector2(503,-123));
            itemDescription=Label(lobby,"Description","",17,paper,new Vector2(312,82),new Vector2(503,-193));
            itemCounter=Label(lobby,"Counter","",16,new Color(.63f,.87f,.82f),new Vector2(312,80),new Vector2(503,-276));
            Label(lobby,"Help","WASD · Espaço · Shift · 1–8 · Mouse · R · G",16,paper,new Vector2(1000,40),new Vector2(0,-415));
        }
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
        }
        ArcaneDialGraphic Dial(Transform parent,string name,ArcaneDialKind kind,Vector2 dim,Vector2 pos,Vector2 anchor){
            var r=Rect(parent,name,dim,pos,anchor);var g=r.gameObject.AddComponent<ArcaneDialGraphic>();
            g.kind=kind;g.raycastTarget=false;return g;
        }
        void BuildBattle(){
            battle=Full(root,"HUD • keeper instruments");var low=new Vector2(.5f,0);var left=Vector2.zero;var top=new Vector2(.5f,1);
            healthDial=Dial(battle,"Vitality • engraved dial",ArcaneDialKind.Vital,new Vector2(85,85),new Vector2(69,65),left);
            manaDial=Dial(battle,"Essence • engraved dial",ArcaneDialKind.Vital,new Vector2(85,85),new Vector2(163,65),left);
            healthText=Label(battle,"Vitality value","100",25,paper,new Vector2(69,40),new Vector2(69,67),title:true,anchor:left);
            manaText=Label(battle,"Essence value","100",25,paper,new Vector2(69,40),new Vector2(163,67),title:true,anchor:left);
            Label(battle,"Vitality label","VIDA",12,new Color(.88f,.73f,.57f),new Vector2(72,19),new Vector2(69,43),anchor:left);
            Label(battle,"Essence label","MANA",12,new Color(.88f,.73f,.57f),new Vector2(72,19),new Vector2(163,43),anchor:left);
            statusText=Label(battle,"Physical and elemental status","",16,paper,new Vector2(530,55),new Vector2(276,135),TextAnchor.LowerLeft,anchor:left);
            statusText.supportRichText=true;statusText.gameObject.SetActive(false);
            for(int i=0;i<8;i++){
                float x=(i-3.5f)*61f-33f;
                var slot=Rect(battle,"Grimoire seal "+(i+1),new Vector2(59,59),new Vector2(x,59),low);slotRoots[i]=slot;
                var mask=Dial(slot,"Octagonal painted well",ArcaneDialKind.SlotMask,new Vector2(59,59),Vector2.zero,new Vector2(.5f,.5f));
                mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
                slotPaint[i]=ImageAt(mask.transform,"Original spell painting",new Vector2(53,53),Vector2.zero,Color.white);
                cooldown[i]=ImageAt(mask.transform,"Time left • radial ink",new Vector2(53,53),Vector2.zero,new Color(.018f,.013f,.021f,.82f));
                cooldown[i].type=Image.Type.Filled;cooldown[i].fillMethod=Image.FillMethod.Radial360;cooldown[i].fillOrigin=(int)Image.Origin360.Top;
                slotFrame[i]=Dial(slot,"Forged seal rim",ArcaneDialKind.SlotRim,new Vector2(61,61),Vector2.zero,new Vector2(.5f,.5f));
                slotKeys[i]=Label(slot,"Key "+i,(i+1).ToString(),13,paper,new Vector2(48,18),new Vector2(0,-37),title:true);
                slotCooldown[i]=Label(slot,"Cooldown seconds","",20,paper,new Vector2(48,30),Vector2.zero,title:true);
                slotCooldown[i].gameObject.SetActive(false);
            }
            spellCaptionGround=Dial(battle,"Tonal ground for selected spell",ArcaneDialKind.CaptionGround,new Vector2(300,67),new Vector2(-33,113),low).rectTransform;
            spellText=Label(battle,"Selected spell","",22,new Color(.98f,.87f,.66f),new Vector2(520,34),new Vector2(-33,123),title:true,anchor:low);
            spellMeta=Label(battle,"Selected spell state","",15,paper,new Vector2(460,24),new Vector2(-33,101),anchor:low);
            crossHair=Dial(battle,"Arcane aim reticle",ArcaneDialKind.Reticle,new Vector2(18,18),Vector2.zero,new Vector2(.5f,.5f));
            Dial(battle,"Tonal ground for clock",ArcaneDialKind.CaptionGround,new Vector2(152,49),new Vector2(0,-27),top);
            Dial(battle,"Etched time compass",ArcaneDialKind.ClockFiligree,new Vector2(224,19),new Vector2(0,-27),top);
            clockText=Label(battle,"Clock","03:00",27,paper,new Vector2(110,39),new Vector2(0,-26),title:true,anchor:top);
            Dial(battle,"Tonal ground for ritual",ArcaneDialKind.CaptionGround,new Vector2(200,39),new Vector2(0,-78),top);
            ritualText=Label(battle,"Ritual charge","",16,new Color(.94f,.85f,.72f),new Vector2(540,27),new Vector2(0,-78),anchor:top);
            ritualMarks=new ArcaneDialGraphic[Mathf.Max(1,data.combat.ultimateKills)];
            for(int i=0;i<ritualMarks.Length;i++)
                ritualMarks[i]=Dial(battle,"Ritual engraving "+i,ArcaneDialKind.RitualMark,new Vector2(20,16),new Vector2((i-(ritualMarks.Length-1)*.5f)*23,-54),top);
            // Compact engraved world-event notice beneath the match clock:
            // no generic overlay and no obstruction in the aiming quadrant.
            worldEvent=Rect(battle,"Live world event",new Vector2(496,93),new Vector2(0,-144),top);
            Dial(worldEvent,"World engraving ground",ArcaneDialKind.CaptionGround,new Vector2(486,86),Vector2.zero,new Vector2(.5f,.5f));
            worldSeal=Dial(worldEvent,"World event seal",ArcaneDialKind.RitualMark,new Vector2(29,24),new Vector2(-210,12),new Vector2(.5f,.5f));
            worldTitle=Label(worldEvent,"World event title","",24,gold,new Vector2(420,34),new Vector2(0,23),title:true);
            worldNotice=Label(worldEvent,"World event rule","",17,paper,new Vector2(450,26),new Vector2(0,-6));
            worldSeconds=Label(worldEvent,"World event phase","",14,paper,new Vector2(420,21),new Vector2(0,-30),title:true);
            var bar=ImageAt(worldEvent,"World progress dark",new Vector2(224,2.8f),new Vector2(0,-44),new Color(.13f,.10f,.15f,.81f));
            worldProgress=ImageAt(bar.transform,"World progress gold",new Vector2(224,2.8f),Vector2.zero,gold);
            worldProgress.type=Image.Type.Filled;worldProgress.fillMethod=Image.FillMethod.Horizontal;
            worldEvent.gameObject.SetActive(false);
            scoreText=Label(battle,"Scores","",18,paper,new Vector2(310,210),new Vector2(171,-148),TextAnchor.UpperLeft,anchor:new Vector2(0,1));
            battleModeText=Label(battle,"Mode","TREINO OFFLINE  ·  G  GRIMÓRIO",13,new Color(.93f,.86f,.74f,.88f),new Vector2(400,25),new Vector2(-214,-21),TextAnchor.MiddleRight,anchor:new Vector2(1,1));
        }
        void BuildPause(){
            pause=Full(root,"Pause");var i=pause.gameObject.AddComponent<Image>();i.color=new Color(.03f,.02f,.05f,.72f);
            Label(pause,"Title","GRIMÓRIO",42,gold,new Vector2(520,80),new Vector2(0,185),title:true);
            Label(pause,"Text","No duelo, o grimório permanece equipado.\nO treino continua enquanto este painel está aberto.",20,paper,new Vector2(540,74),new Vector2(0,108));
            GraphicsSelector(pause,new Vector2(0,13),360);
            ButtonAt(pause,"VOLTAR",new Vector2(260,50),new Vector2(0,-82),()=>{ShowPause(false);Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;});
            ButtonAt(pause,"RECOMEÇAR TREINO",new Vector2(260,50),new Vector2(0,-144),()=>session.BackToLobby());
            pause.gameObject.SetActive(false);
        }
        void BuildResult(){
            result=Full(root,"Result");result.gameObject.AddComponent<Image>().color=new Color(.03f,.02f,.05f,.78f);
            Label(result,"Heading","FIM DO DUELO",46,gold,new Vector2(700,80),new Vector2(0,150),title:true);
            resultText=Label(result,"Winner","",32,paper,new Vector2(680,100),new Vector2(0,42),title:true);
            ButtonAt(result,"NOVA PARTIDA",new Vector2(290,65),new Vector2(0,-85),()=>session.BackToLobby(),art.goldPlate);
            result.gameObject.SetActive(false);
        }
        public void ShowLobby(){RefreshArena();RefreshChaos();lobby.gameObject.SetActive(true);battle.gameObject.SetActive(false);pause.gameObject.SetActive(false);result.gameObject.SetActive(false);}
        public void ShowGame(){RefreshChaos();lobby.gameObject.SetActive(false);battle.gameObject.SetActive(true);pause.gameObject.SetActive(false);result.gameObject.SetActive(false);
            hpTrail=1;shownHp=shownMana=shownSecond=shownMetaTime=int.MinValue;shownMetaSpell=null;hasScoreHash=false;
            // A match may have ended before the anomaly's presentation
            // recovered. Never keep its collapsed spell row into a new duel.
            PresentAnomaly(false,true);
            for(int i=0;i<8;i++){shownSlotIds[i]=null;BindEffectiveSlot(session.Local,i);}
            for(int i=0;i<shownStatus.Length;i++)shownStatus[i]=int.MinValue;
            Refresh(false);}
        public void ShowPause(bool show)=>pause.gameObject.SetActive(show);
        public void ShowResult(string winner){pause.gameObject.SetActive(false);resultText.text=winner=="Empate"?"Empate":"Vitória: "+winner;result.gameObject.SetActive(true);}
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
                worldTitle.color=color;worldProgress.color=color;worldSeal.State(1,1,color,true);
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
            spellCaptionGround.sizeDelta=active?new Vector2(470,67):new Vector2(300,67);
            spellCaptionGround.anchoredPosition=new Vector2(-33,active?76:113);
            spellText.rectTransform.anchoredPosition=new Vector2(-33,active?86:123);
            spellMeta.rectTransform.anchoredPosition=new Vector2(-33,active?64:101);
            // Force metadata and remaining cooldown labels to reflect actual
            // timers after the anomaly, even if the selected spell is unchanged.
            shownMetaSpell=null;shownMetaTime=int.MinValue;
            shownChaosEquipment=null;shownChaosAttackTime=shownChaosCharge=int.MinValue;shownChaosStun=false;
        }
        public void Refresh(bool score){
            if(!isActiveAndEnabled||!session.Local||!battle.gameObject.activeSelf)return;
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
                    slotRoots[i].anchoredPosition=new Vector2((i-3.5f)*61f-33f,active?64:59);
                    slotRoots[i].localScale=Vector3.one*(active?1.09f:1);
                    slotKeys[i].color=active?Color.Lerp(gold,equipped.Color,.27f):new Color(.82f,.76f,.65f);
                    slotCooldown[i].gameObject.SetActive(until>.12f);
                    int ticks=until<=.12f?-1:until>=1?1000+Mathf.CeilToInt(until):Mathf.RoundToInt(until*10);
                    if(shownCooldown[i]!=ticks){shownCooldown[i]=ticks;if(ticks>=0)slotCooldown[i].text=until>=1?Mathf.CeilToInt(until).ToString():until.ToString("0.0");}
                }
            }
            string activeRitual=session.ActiveRitual;bool ready=st.RitualCharge>=data.combat.ultimateKills&&!st.RitualUsed;
            string ritualId=!string.IsNullOrEmpty(activeRitual)?activeRitual:a.RitualId;
            var ritualSpec=data.Ritual(ritualId);
            ritualText.text=!string.IsNullOrEmpty(activeRitual)?ritualSpec.name:
                st.RitualUsed?"RITUAL ESGOTADO":ready?"R  ·  RITUAL PRONTO":ritualSpec.name;
            Color ritualColor=ColorUtility.TryParseHtmlString(ritualSpec.color,out var rc)?rc:gold;
            for(int i=0;i<ritualMarks.Length;i++)ritualMarks[i].State(1,1,ritualColor,!st.RitualUsed&&i<st.RitualCharge||!string.IsNullOrEmpty(activeRitual));
            ritualText.color=ready?Color.Lerp(ritualColor,Color.white,.35f):paper;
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
            statusText.gameObject.SetActive(st.Alive&&statusBuilder.Length>0);
            if(score||!st.Alive){
                int hash=17;foreach(var p in session.Actors)unchecked{hash=31*hash+p.State.Kills;hash=31*hash+p.State.Deaths;}
                if(!hasScoreHash||shownScoreHash!=hash){
                    hasScoreHash=true;shownScoreHash=hash;scoreBuilder.Clear();scoreBuilder.Append("PLACAR\n");
                    foreach(var p in session.Actors)scoreBuilder.Append(p.DisplayName).Append("  ").Append(p.State.Kills).Append(" / ").Append(p.State.Deaths).AppendLine();
                    scoreText.text=scoreBuilder.ToString();
                }
                scoreText.gameObject.SetActive(true);
            }else scoreText.gameObject.SetActive(false);
        }
    }
}
