using System;
using System.Collections.Generic;
using BrawlArcano.Art;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.Gameplay;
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
        Image[] slotPaint=new Image[8],slotFrame=new Image[8],cooldown=new Image[8];
        Text[] slotKeys=new Text[8];
        Image[] choices=new Image[24],ritualFrames=new Image[3];
        Text arenaName,itemName,itemDescription,itemMetrics,itemCounter,healthText,manaText,spellText,ritualText,clockText,scoreText,resultText;
        Image largeArt,hpFill,manaFill,crossHair;
        Sprite plainSprite;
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
            if(parent==battle)InkEdge(t,1.65f);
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
        void BuildBattle(){
            battle=Full(root,"HUD");var low=new Vector2(.5f,0);
            var hpBack=ImageAt(battle,"Life • base",new Vector2(224,18),new Vector2(-530,52),ink,null,low);
            hpFill=ImageAt(hpBack.transform,"Life • fill",new Vector2(214,12),Vector2.zero,new Color(.78f,.22f,.26f));hpFill.type=Image.Type.Filled;hpFill.fillMethod=Image.FillMethod.Horizontal;
            ImageAt(battle,"Life relic",new Vector2(112,94),new Vector2(-659,55),Color.white,art.lifeRelic,low);
            healthText=Label(battle,"Life value","100",24,gold,new Vector2(100,40),new Vector2(-659,55),title:true,anchor:low);
            var mpBack=ImageAt(battle,"Mana • base",new Vector2(18,100),new Vector2(669,63),ink,null,low);
            manaFill=ImageAt(mpBack.transform,"Mana • fill",new Vector2(12,94),Vector2.zero,new Color(.31f,.65f,.90f));manaFill.type=Image.Type.Filled;manaFill.fillMethod=Image.FillMethod.Vertical;
            ImageAt(battle,"Mana relic",new Vector2(112,94),new Vector2(581,55),Color.white,art.manaRelic,low);
            manaText=Label(battle,"Mana value","100",24,gold,new Vector2(100,40),new Vector2(581,55),title:true,anchor:low);
            for(int i=0;i<8;i++){
                float x=(i-3.5f)*69;
                slotPaint[i]=ImageAt(battle,"Slot painting "+i,new Vector2(55,55),new Vector2(x,58),Color.white,null,low);
                cooldown[i]=ImageAt(slotPaint[i].transform,"Cooldown",new Vector2(55,55),Vector2.zero,new Color(.015f,.01f,.03f,.80f));cooldown[i].type=Image.Type.Filled;cooldown[i].fillMethod=Image.FillMethod.Radial360;
                slotFrame[i]=ImageAt(battle,"Arcane seal "+i,new Vector2(68,71),new Vector2(x,58),Color.white,art.spellSeal,low);
                slotKeys[i]=Label(battle,"Key "+i,(i+1).ToString(),16,gold,new Vector2(60,23),new Vector2(x,20),title:true,anchor:low);
            }
            spellText=Label(battle,"Selected spell","",25,new Color(.98f,.85f,.57f),new Vector2(590,39),new Vector2(0,111),title:true,anchor:low);
            crossHair=ImageAt(battle,"Aim",new Vector2(4,4),Vector2.zero,Color.white);InkEdge(crossHair,1.15f);
            ImageAt(battle,"Astral crest",new Vector2(250,125),new Vector2(0,-58),Color.white,art.astralCrest,new Vector2(.5f,1));
            clockText=Label(battle,"Clock","03:00",28,new Color(.99f,.88f,.64f),new Vector2(300,50),new Vector2(0,-27),title:true,anchor:new Vector2(.5f,1));
            ritualText=Label(battle,"Ritual charge","",21,paper,new Vector2(580,48),new Vector2(0,-103),anchor:new Vector2(.5f,1));
            scoreText=Label(battle,"Scores","",19,paper,new Vector2(270,190),new Vector2(-650,-140),TextAnchor.UpperLeft,anchor:new Vector2(.5f,1));
            Label(battle,"Mode","TREINO OFFLINE  ·  G GRIMÓRIO",14,paper,new Vector2(350,20),new Vector2(605,-22),anchor:new Vector2(.5f,1));
        }
        void BuildPause(){
            pause=Full(root,"Pause");var i=pause.gameObject.AddComponent<Image>();i.color=new Color(.03f,.02f,.05f,.72f);
            Label(pause,"Title","GRIMÓRIO",42,gold,new Vector2(520,80),new Vector2(0,105),title:true);
            Label(pause,"Text","No duelo, o grimório permanece equipado.\nO treino continua enquanto este painel está aberto.",20,paper,new Vector2(540,74),new Vector2(0,22));
            ButtonAt(pause,"VOLTAR",new Vector2(260,50),new Vector2(0,-62),()=>{ShowPause(false);Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;});
            ButtonAt(pause,"RECOMEÇAR TREINO",new Vector2(260,50),new Vector2(0,-126),()=>session.BackToLobby());
            pause.gameObject.SetActive(false);
        }
        void BuildResult(){
            result=Full(root,"Result");result.gameObject.AddComponent<Image>().color=new Color(.03f,.02f,.05f,.78f);
            Label(result,"Heading","FIM DO DUELO",46,gold,new Vector2(700,80),new Vector2(0,150),title:true);
            resultText=Label(result,"Winner","",32,paper,new Vector2(680,100),new Vector2(0,42),title:true);
            ButtonAt(result,"NOVA PARTIDA",new Vector2(290,65),new Vector2(0,-85),()=>session.BackToLobby(),art.goldPlate);
            result.gameObject.SetActive(false);
        }
        void OnDestroy(){if(plainSprite)Destroy(plainSprite);}
        public void ShowLobby(){RefreshArena();lobby.gameObject.SetActive(true);battle.gameObject.SetActive(false);pause.gameObject.SetActive(false);result.gameObject.SetActive(false);}
        public void ShowGame(){lobby.gameObject.SetActive(false);battle.gameObject.SetActive(true);pause.gameObject.SetActive(false);result.gameObject.SetActive(false);
            for(int i=0;i<8;i++)slotPaint[i].sprite=data.Spell(session.Local.Loadout[i]).illustration;}
        public void ShowPause(bool show)=>pause.gameObject.SetActive(show);
        public void ShowResult(string winner){pause.gameObject.SetActive(false);resultText.text=winner=="Empate"?"Empate":"Vitória: "+winner;result.gameObject.SetActive(true);}
        public void Refresh(bool score){
            if(!session.Local||!battle.gameObject.activeSelf)return;
            var a=session.Local;var st=a.State;hpFill.fillAmount=st.Hp/data.player.maxHp;manaFill.fillAmount=st.Mana/data.player.maxMana;
            healthText.text=Mathf.CeilToInt(st.Hp).ToString();manaText.text=Mathf.FloorToInt(st.Mana).ToString();
            int sec=Mathf.CeilToInt(session.Remaining);clockText.text=$"{sec/60:00}:{sec%60:00}";
            var s=session.SelectedSpell;spellText.text=st.Alive?s.spec.name+"  ·  "+s.spec.cost.ToString("0")+" mana":"RESPAWN EM BREVE";
            crossHair.color=s.Color;crossHair.gameObject.SetActive(st.Alive);
            for(int i=0;i<8;i++){
                var equipped=data.Spell(a.Loadout[i]);
                cooldown[i].fillAmount=Mathf.Clamp01(st.Remaining(equipped.spec.id,session.Clock)/equipped.spec.cooldown);
                slotFrame[i].color=i==session.Selected?Color.Lerp(equipped.Color,Color.white,.55f):new Color(.75f,.65f,.57f,.85f);
                slotPaint[i].color=st.Mana>=equipped.spec.cost?Color.white:new Color(.48f,.48f,.48f);
            }
            string active=session.ActiveRitual;
            ritualText.text=!string.IsNullOrEmpty(active)?data.Ritual(active).name:st.RitualUsed?"RITUAL ESGOTADO":st.RitualCharge>=data.combat.ultimateKills?"R   ·   RITUAL PRONTO":$"{data.Ritual(a.RitualId).name}  {st.RitualCharge}/{data.combat.ultimateKills}";
            if(score||!st.Alive){
                var sb=new System.Text.StringBuilder("PLACAR\n");
                foreach(var p in session.Actors)sb.AppendLine(p.DisplayName+"  "+p.State.Kills+" / "+p.State.Deaths);
                scoreText.text=sb.ToString();scoreText.gameObject.SetActive(true);
            }else scoreText.gameObject.SetActive(false);
        }
    }
}
