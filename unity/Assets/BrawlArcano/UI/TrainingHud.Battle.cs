using UnityEngine;
using UnityEngine.UI;

namespace BrawlArcano.UI {
    public sealed partial class TrainingHud {
        // Combat owns a safe-edge assembly only. The true reticle remains
        // at screen centre, even with asymmetric display insets. No runtime
        // render texture, scene camera or second interactive Canvas.
        RectTransform battleSafe,battleVitals,battleStatus,battleSpells,battleSky,battleScore,battleMode;
        RectTransform battleStatusGround,battleScoreGround;
        ArcaneDialGraphic chaosChargeGraphic;
        int hudWidth=-1,hudHeight=-1;
        Rect hudSafeArea;
        float hudCanvasScale=-1,hudAvailable,hudUnit=1;
        bool compactBattle;
        static readonly Color GlyphIvory=new Color(.98f,.95f,.86f),
            GlyphGold=new Color(1f,.86f,.53f),GlyphCool=new Color(.91f,.98f,1);
        static readonly Vector2 Bottom=new Vector2(.5f,0),Top=new Vector2(.5f,1),
            UpperLeft=new Vector2(0,1),UpperRight=Vector2.one;
        RectTransform BattleAssembly(string name,Vector2 dim,Vector2 anchor,Vector2 pivot){
            var r=Rect(battleSafe,name,dim,Vector2.zero,anchor);
            r.pivot=pivot;r.anchoredPosition=Vector2.zero;return r;
        }
        void BuildBattleLayout(){
            battle=Full(root,"HUD • keeper instruments");
            battleSafe=Full(battle,"Battle safe edge");

            // Paired engraved relics, matching the materials and proportions
            // of the in-world staff. Numbers/labels remain independent of
            // the elemental colours and the health trail.
            battleVitals=BattleAssembly("Vital twin relics",new Vector2(200,100),Vector2.zero,Vector2.zero);
            healthDial=Dial(battleVitals,"Vitality • engraved dial",ArcaneDialKind.Vital,new Vector2(91,91),new Vector2(49,49),Vector2.zero);
            manaDial=Dial(battleVitals,"Essence • engraved dial",ArcaneDialKind.Vital,new Vector2(91,91),new Vector2(150,49),Vector2.zero);
            healthText=Label(battleVitals,"Vitality value","100",28,GlyphIvory,new Vector2(74,38),new Vector2(49,53),title:true,anchor:Vector2.zero);
            manaText=Label(battleVitals,"Essence value","100",28,GlyphIvory,new Vector2(74,38),new Vector2(150,53),title:true,anchor:Vector2.zero);
            Label(battleVitals,"Vitality label","VIDA",15,GlyphIvory,new Vector2(76,21),new Vector2(49,30),anchor:Vector2.zero);
            Label(battleVitals,"Essence label","MANA",15,GlyphIvory,new Vector2(76,21),new Vector2(150,30),anchor:Vector2.zero);

            battleStatus=BattleAssembly("Status • pigments and durations",new Vector2(360,96),Vector2.zero,Vector2.zero);
            battleStatusGround=Dial(battleStatus,"Tonal ground for statuses",ArcaneDialKind.CaptionGround,new Vector2(360,96),Vector2.zero,new Vector2(.5f,.5f)).rectTransform;
            statusText=Label(battleStatus,"Physical and elemental status","",18,GlyphIvory,new Vector2(326,74),Vector2.zero,TextAnchor.MiddleLeft);
            statusText.supportRichText=true;statusText.gameObject.SetActive(false);battleStatusGround.gameObject.SetActive(false);

            // The eight numbered seals always exist. For the shuffle rule
            // BindEffectiveSlot changes only the painting/id binding. A
            // narrow viewport wraps the same slots to two rows.
            battleSpells=BattleAssembly("Equipped grimoire • engraved seals",new Vector2(560,180),Bottom,Bottom);
            for(int i=0;i<8;i++){
                var slot=Rect(battleSpells,"Grimoire seal "+(i+1),new Vector2(63,63),Vector2.zero,Bottom);slotRoots[i]=slot;
                var mask=Dial(slot,"Octagonal painted well",ArcaneDialKind.SlotMask,new Vector2(63,63),Vector2.zero,new Vector2(.5f,.5f));
                mask.gameObject.AddComponent<Mask>().showMaskGraphic=false;
                slotPaint[i]=ImageAt(mask.transform,"Original spell painting",new Vector2(57,57),Vector2.zero,Color.white);
                cooldown[i]=ImageAt(mask.transform,"Time left • radial ink",new Vector2(57,57),Vector2.zero,new Color(.012f,.008f,.019f,.86f));
                cooldown[i].type=Image.Type.Filled;cooldown[i].fillMethod=Image.FillMethod.Radial360;cooldown[i].fillOrigin=(int)Image.Origin360.Top;
                slotFrame[i]=Dial(slot,"Forged seal rim",ArcaneDialKind.SlotRim,new Vector2(65,65),Vector2.zero,new Vector2(.5f,.5f));
                slotKeys[i]=Label(slot,"Key "+i,(i+1).ToString(),16,GlyphIvory,new Vector2(50,23),new Vector2(0,-40),title:true);
                slotCooldown[i]=Label(slot,"Cooldown seconds","",23,GlyphIvory,new Vector2(53,32),Vector2.zero,title:true);
                slotCooldown[i].gameObject.SetActive(false);
            }
            spellCaptionGround=Dial(battleSpells,"Tonal ground for selected spell",ArcaneDialKind.CaptionGround,new Vector2(500,83),Vector2.zero,Bottom).rectTransform;
            spellText=Label(battleSpells,"Selected spell","",25,GlyphIvory,new Vector2(500,36),Vector2.zero,title:true,anchor:Bottom);
            spellMeta=Label(battleSpells,"Selected spell state","",18,GlyphIvory,new Vector2(480,32),Vector2.zero,anchor:Bottom);
            // Physical charge segment gauge supplements, never replaces the
            // authoritative CARGA / RECARGA / switch and inspect labels.
            chaosChargeGraphic=Dial(battleSpells,"Anomaly charge • ten engraved channels",ArcaneDialKind.ChargeRibbon,new Vector2(252,14),Vector2.zero,Bottom);
            chaosChargeGraphic.gameObject.SetActive(false);

            // Geometry remains direct under the full battle root: actual
            // screen centre, not the centre of a notched safe rectangle.
            crossHair=Dial(battle,"Arcane aim reticle",ArcaneDialKind.Reticle,new Vector2(18,18),Vector2.zero,new Vector2(.5f,.5f));

            battleSky=BattleAssembly("Celestial chronometer and ritual",new Vector2(670,224),Top,Top);
            Dial(battleSky,"Tonal ground for clock",ArcaneDialKind.CaptionGround,new Vector2(166,52),new Vector2(0,-26),Top);
            Dial(battleSky,"Etched time compass",ArcaneDialKind.ClockFiligree,new Vector2(245,24),new Vector2(0,-26),Top);
            clockText=Label(battleSky,"Clock","03:00",31,GlyphIvory,new Vector2(145,44),new Vector2(0,-27),title:true,anchor:Top);
            Dial(battleSky,"Tonal ground for ritual",ArcaneDialKind.CaptionGround,new Vector2(390,46),new Vector2(0,-77),Top);
            ritualText=Label(battleSky,"Ritual charge","",18,GlyphIvory,new Vector2(350,28),new Vector2(0,-79),anchor:Top);
            ritualMarks=new ArcaneDialGraphic[Mathf.Max(1,data.combat.ultimateKills)];
            for(int i=0;i<ritualMarks.Length;i++)
                ritualMarks[i]=Dial(battleSky,"Ritual engraving "+i,ArcaneDialKind.RitualMark,new Vector2(21,18),new Vector2((i-(ritualMarks.Length-1)*.5f)*27,-55),Top);

            // An illuminated inscription, not a flat generic modal. Text
            // lies well inside the feathered ink, readable over snow/lava.
            worldEvent=Rect(battleSky,"Live world event",new Vector2(650,112),new Vector2(0,-151),Top);
            Dial(worldEvent,"World engraving ground",ArcaneDialKind.CaptionGround,new Vector2(650,114),Vector2.zero,new Vector2(.5f,.5f));
            worldSeal=Dial(worldEvent,"World event seal",ArcaneDialKind.RitualMark,new Vector2(29,24),new Vector2(-286,25),new Vector2(.5f,.5f));
            worldTitle=Label(worldEvent,"World event title","",25,GlyphGold,new Vector2(548,34),new Vector2(0,27),title:true);
            worldNotice=Label(worldEvent,"World event rule","",18,GlyphIvory,new Vector2(574,30),new Vector2(0,-4));
            worldSeconds=Label(worldEvent,"World event phase","",16,GlyphIvory,new Vector2(512,22),new Vector2(0,-31),title:true);
            Dial(worldEvent,"World progress engravings",ArcaneDialKind.ClockFiligree,new Vector2(366,16),new Vector2(0,-47),new Vector2(.5f,.5f));
            var bar=ImageAt(worldEvent,"World progress dark",new Vector2(246,4),new Vector2(0,-47),new Color(.10f,.07f,.10f,.94f));
            worldProgress=ImageAt(bar.transform,"World progress gold",new Vector2(246,4),Vector2.zero,GlyphGold);
            worldProgress.type=Image.Type.Filled;worldProgress.fillMethod=Image.FillMethod.Horizontal;
            worldEvent.gameObject.SetActive(false);

            battleScore=BattleAssembly("Score • compact ledger",new Vector2(302,206),UpperLeft,UpperLeft);
            battleScoreGround=Dial(battleScore,"Tonal ground for score",ArcaneDialKind.CaptionGround,new Vector2(302,206),Vector2.zero,new Vector2(.5f,.5f)).rectTransform;
            scoreText=Label(battleScore,"Scores","",19,GlyphIvory,new Vector2(264,180),Vector2.zero,TextAnchor.UpperLeft);
            scoreText.gameObject.SetActive(false);battleScoreGround.gameObject.SetActive(false);
            battleMode=BattleAssembly("Mode • quiet upper engraving",new Vector2(354,42),UpperRight,UpperRight);
            Dial(battleMode,"Tonal ground for mode",ArcaneDialKind.CaptionGround,new Vector2(354,42),Vector2.zero,new Vector2(.5f,.5f));
            battleModeText=Label(battleMode,"Mode","TREINO OFFLINE  ·  G  GRIMÓRIO",15,GlyphIvory,new Vector2(326,40),Vector2.zero,TextAnchor.MiddleRight);
            ApplyBattleLayout(true);
        }
        void PlaceBattleSlot(int i,bool active){
            // The active frame lifts a little; keys retain identity and
            // all eight paintings stay in the same hierarchy for QA.
            float x=compactBattle?(i%4-1.5f)*69f:(i-3.5f)*66f;
            float y=compactBattle?(i<4?117:52):58;
            var position=new Vector2(x,y+(active?4:0));
            var scale=Vector3.one*(active?1.07f:1);
            if(slotRoots[i].anchoredPosition!=position)slotRoots[i].anchoredPosition=position;
            if(slotRoots[i].localScale!=scale)slotRoots[i].localScale=scale;
            // In two rows the lower seals cover the old external indices
            // of the upper row. Give those four an inset corner legend,
            // away from the central cooldown numeral; bottom indices
            // and the wide single row retain their external placement.
            var key=slotKeys[i].rectTransform;
            bool inset=compactBattle&&i<4;
            var keyPosition=inset?new Vector2(-18,18):new Vector2(0,-40);
            var keySize=inset?new Vector2(25,20):new Vector2(50,23);
            if(key.anchoredPosition!=keyPosition)key.anchoredPosition=keyPosition;
            if(key.sizeDelta!=keySize)key.sizeDelta=keySize;
        }
        void ArrangeSpellReadouts(bool anomaly){
            float width=anomaly?Mathf.Clamp(hudAvailable-400,300,580):compactBattle?380:510;
            float titleY=anomaly?(compactBattle?139:96):(compactBattle?193:130);
            float metaY=anomaly?titleY-31:titleY-26;
            spellText.rectTransform.sizeDelta=new Vector2(width-38,38);
            spellMeta.rectTransform.sizeDelta=new Vector2(width-32,anomaly?38:32);
            spellCaptionGround.sizeDelta=new Vector2(width,anomaly?114:82);
            spellCaptionGround.anchoredPosition=new Vector2(0,anomaly?titleY-30:titleY-13);
            spellText.rectTransform.anchoredPosition=new Vector2(0,titleY);
            spellMeta.rectTransform.anchoredPosition=new Vector2(0,metaY);
            chaosChargeGraphic.rectTransform.anchoredPosition=new Vector2(0,titleY-69);
            if(chaosChargeGraphic.gameObject.activeSelf!=anomaly)chaosChargeGraphic.gameObject.SetActive(anomaly);
        }
        void ApplyBattleLayout(bool force=false){
            // Called from Refresh (also after opening the battle). Screen
            // dimensions and safe rect are cached; no per-frame layout
            // traversals or text/geometry recreation.
            if(!battleSafe||!canvas||Screen.width<1||Screen.height<1)return;
            var safe=Screen.safeArea;float scale=Mathf.Max(.001f,canvas.scaleFactor);
            if(!force&&hudWidth==Screen.width&&hudHeight==Screen.height&&hudSafeArea==safe&&Mathf.Abs(hudCanvasScale-scale)<.001f)return;
            hudWidth=Screen.width;hudHeight=Screen.height;hudSafeArea=safe;hudCanvasScale=scale;
            if(safe.width<1||safe.height<1)safe=new Rect(0,0,hudWidth,hudHeight);
            float margin=Mathf.Min(Mathf.Max(12,Mathf.Min(safe.width,safe.height)*.018f),Mathf.Min(safe.width,safe.height)*.12f);
            battleSafe.anchorMin=new Vector2(Mathf.Clamp01((safe.xMin+margin)/hudWidth),Mathf.Clamp01((safe.yMin+margin)/hudHeight));
            battleSafe.anchorMax=new Vector2(Mathf.Clamp01((safe.xMax-margin)/hudWidth),Mathf.Clamp01((safe.yMax-margin)/hudHeight));
            battleSafe.offsetMin=battleSafe.offsetMax=Vector2.zero;
            float width=(safe.width-margin*2)/scale,height=(safe.height-margin*2)/scale;
            // Keep actual glyphs large at 960×540/1280×720. Exceptionally
            // small windows shrink only to fit; narrow screens wrap slots.
            hudUnit=Mathf.Min(Mathf.Clamp(1f/scale,.82f,1.34f),Mathf.Min(width/690f,height/570f));
            hudUnit=Mathf.Max(.1f,hudUnit);
            hudAvailable=width/hudUnit;
            compactBattle=hudAvailable<1020||safe.width/safe.height<1.30f;
            var unit=Vector3.one*hudUnit;
            battleVitals.localScale=battleStatus.localScale=battleSpells.localScale=battleSky.localScale=battleScore.localScale=battleMode.localScale=unit;
            battleVitals.anchoredPosition=Vector2.zero;battleSpells.anchoredPosition=Vector2.zero;battleSky.anchoredPosition=Vector2.zero;
            float slotWidth=compactBattle?300f:570f;
            float statusWidth=Mathf.Clamp((hudAvailable-slotWidth)*.5f-14,190,404);
            float statusHeight=statusWidth<290?126:100;
            battleStatus.sizeDelta=new Vector2(statusWidth,statusHeight);battleStatus.anchoredPosition=new Vector2(0,105*hudUnit);
            battleStatusGround.sizeDelta=battleStatus.sizeDelta;statusText.rectTransform.sizeDelta=new Vector2(statusWidth-27,statusHeight-18);
            battleScore.anchoredPosition=new Vector2(0,(hudAvailable<1280?-222:-95)*hudUnit);
            float scoreWidth=Mathf.Clamp((hudAvailable-96)*.5f,240,302);
            battleScore.sizeDelta=new Vector2(scoreWidth,206);battleScoreGround.sizeDelta=battleScore.sizeDelta;scoreText.rectTransform.sizeDelta=new Vector2(scoreWidth-28,180);
            float modeWidth=Mathf.Clamp((hudAvailable-260)*.5f-10,184,370);
            battleMode.sizeDelta=new Vector2(modeWidth,48);battleModeText.rectTransform.sizeDelta=new Vector2(modeWidth-16,46);
            // A layout resize updates the local ground as well, without
            // scanning other hierarchy branches or control canvases.
            battleMode.Find("Tonal ground for mode").GetComponent<RectTransform>().sizeDelta=battleMode.sizeDelta;
            for(int i=0;i<slotRoots.Length;i++)PlaceBattleSlot(i,session&&session.Local&&i==session.Selected);
            ArrangeSpellReadouts(shownChaosActive);
        }
    }
}
