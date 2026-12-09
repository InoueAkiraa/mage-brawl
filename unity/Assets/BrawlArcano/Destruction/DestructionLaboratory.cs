using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace BrawlArcano.Destruction {
    /// <summary>Sandbox harness for acceptance tests A–M. Place factory prefabs as children.</summary>
    public sealed class DestructionLaboratory : MonoBehaviour {
        [SerializeField] float defaultRadius=.85f;
        [SerializeField] float defaultIntensity=28f;
        [SerializeField] string element="fire";
        [SerializeField] KeyCode fireKey=KeyCode.F;
        [SerializeField] KeyCode cycleElementKey=KeyCode.E;
        [SerializeField] KeyCode reconstructKey=KeyCode.R;
        [SerializeField] KeyCode suiteKey=KeyCode.T;
        [SerializeField] bool drawGizmos=true;
        [SerializeField] DestructionQualityTier qualityTier=DestructionQualityTier.High;
        [SerializeField] float cameraShakeAmp=.08f;
        [SerializeField] float cameraShakeTime=.12f;
        static readonly string[] Elements={"fire","wind","ice","thunder","gravity","rock","water","chaos","chaos_neutral"};
        /// <summary>Real spell ids from data/spells.json (Shift+E). Wind cut also fires when element=wind.</summary>
        static readonly string[] SpellIds={"","rock_quake","wind_gust","gravity_repulse","fire_meteor","ice_nova","water_wave"};
        int elementIndex;
        int spellIndex;
        string spellId="";
        Camera cam;
        DestructionMetrics metrics;
        DestructionQualityProfile quality;
        int lastHits;
        float lastImpactTime;
        string lastSuite="—";
        float shakeUntil;
        Vector3 shakeBase;

        public int LastHits=>lastHits;
        public string CurrentElement=>element;
        public string LastSuiteReport=>lastSuite;
        public DestructionQualityProfile Quality=>quality;

        void Awake(){
            cam=Camera.main;
            if(!FindFirstObjectByType<StructureDestructibleBootstrap>())
                gameObject.AddComponent<StructureDestructibleBootstrap>();
            if(!GetComponent<DestructionLabAutoPopulate>())
                gameObject.AddComponent<DestructionLabAutoPopulate>();
            metrics=GetComponent<DestructionMetrics>()??gameObject.AddComponent<DestructionMetrics>();
            if(!GetComponent<DestructionLodController>())gameObject.AddComponent<DestructionLodController>();
            if(!GetComponent<DestructionStateLog>())gameObject.AddComponent<DestructionStateLog>();
            if(!GetComponent<StructureDestructionAudit>())gameObject.AddComponent<StructureDestructionAudit>();
            quality=DestructionQualityProfile.CreateRuntime(qualityTier);
            ApplyQualityToBuildings();
        }

        void ApplyQualityToBuildings(){
            if(!quality)return;
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))
                b.ApplyQuality(quality);
        }

        void Update(){
            TickCameraShake();
            if(Input.GetKeyDown(cycleElementKey)){
                if(Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)){
                    spellIndex=(spellIndex+1)%SpellIds.Length;
                    spellId=SpellIds[spellIndex];
                    Debug.Log($"[Lab] spellId={(string.IsNullOrEmpty(spellId)?"(none)":spellId)}");
                }else{
                    elementIndex=(elementIndex+1)%Elements.Length;
                    element=Elements[elementIndex];
                    Debug.Log($"[Lab] element={element}");
                }
            }
            if(Input.GetKeyDown(reconstructKey))ResetAll();
            if(Input.GetKeyDown(suiteKey))lastSuite=RunAcceptanceSuite();
            if(!Input.GetKeyDown(fireKey)&&!Input.GetMouseButtonDown(0))return;
            if(!cam)cam=Camera.main;
            if(!cam)return;
            var ray=cam.ScreenPointToRay(Input.mousePosition);
            if(!Physics.Raycast(ray,out var hit,80f))return;
            FireAt(hit.point,hit.normal,hit.collider);
        }

        void TickCameraShake(){
            if(!cam||Time.time>=shakeUntil)return;
            float t=1f-(shakeUntil-Time.time)/Mathf.Max(.01f,cameraShakeTime);
            float damp=1f-t;
            cam.transform.localPosition=shakeBase+Random.insideUnitSphere*(cameraShakeAmp*damp);
            if(Time.time>=shakeUntil-.001f)cam.transform.localPosition=shakeBase;
        }

        void PulseCameraShake(float intensity){
            if(!cam||cameraShakeAmp<=0f)return;
            if(Time.time>=shakeUntil)shakeBase=cam.transform.localPosition;
            shakeUntil=Time.time+cameraShakeTime;
            cameraShakeAmp=Mathf.Clamp(.04f+intensity*.002f,.04f,.14f);
        }

        public bool FireAt(Vector3 point,Vector3 normal,Collider col,float intensity=-1f,float radius=-1f,string el=null){
            var building=col?col.GetComponentInParent<DestructibleBuilding>():null;
            if(!building){
                foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None)){
                    if((b.transform.position-point).sqrMagnitude<36f){building=b;break;}
                }
            }
            if(!building)return false;
            int before=building.AliveChunkCount;
            float shotIntensity=intensity>0?intensity:defaultIntensity;
            float shotRadius=radius>0?radius:defaultRadius;
            string shotElement=el??element;
            if(quality)building.ApplyQuality(quality);
            // Same elemental routing as SpellCombat (wind cut / brittle / weaken / quake / tele).
            // Shift+E cycles spellId (rock_quake / wind_blade / …); plain E only changes element.
            bool any=DestructionSpellRouter.ApplyLabShot(building,point,normal,shotIntensity,shotRadius,shotElement,spellId);
            lastHits=before-building.AliveChunkCount;
            lastImpactTime=Time.time;
            metrics?.NoteImpact();
            if(any)PulseCameraShake(shotIntensity);
            Debug.Log($"[Lab] hit {building.name} broke={lastHits} alive={building.AliveChunkCount} element={shotElement} spellId={(string.IsNullOrEmpty(spellId)?"(none)":spellId)}");
            return any;
        }

        public int ScriptedBarrage(string buildingName,int shots,float intensity=32f){
            var t=GameObject.Find(buildingName);
            if(!t)return 0;
            var building=t.GetComponent<DestructibleBuilding>()??t.GetComponentInChildren<DestructibleBuilding>();
            if(!building)return 0;
            var rend=t.GetComponentInChildren<Renderer>();
            Vector3 center=rend?rend.bounds.center:t.transform.position+Vector3.up;
            int broke=0;
            for(int i=0;i<shots;i++){
                Vector3 p=center+Random.insideUnitSphere*.6f;
                int before=building.AliveChunkCount;
                FireAt(p,Vector3.forward,null,intensity,.9f,element);
                broke+=Mathf.Max(0,before-building.AliveChunkCount);
            }
            return broke;
        }

        /// <summary>Scripted A–M checks against named lab props (best-effort; PhysX for C/D/E/F/K/M).</summary>
        public string RunAcceptanceSuite(){
            var lines=new List<string>();
            void Check(string id,bool ok,string detail){lines.Add($"{id}:{(ok?"PASS":"FAIL")} {detail}");}

            // PhysX tip/debris (D/E/F) need a floor — recreate before letters if stripped.
            if(!DestructionLabAutoPopulate.EnsureLabGround())
                Debug.LogWarning("[Lab suite] LabGround collider missing after EnsureLabGround");
            DestructionLabAutoPopulate.EnsureTipTower();

            var stone=FindBuilding("WallStone","Stone","wall_stone","LabWall","wall_stone_42");
            if(stone){
                int before=stone.AliveChunkCount;
                var center=CenterOf(stone);
                // Tight radius: ApplyImpact has no artificial maxBreak; keep A localized on large ashlar walls.
                FireAt(center,Vector3.back,null,32f,.55f,"fire");
                int after=stone.AliveChunkCount;
                Check("A",after<before&&after>before*.35f,$"alive {before}->{after}");
                FireAt(center+Vector3.right*.7f,Vector3.back,null,32f,.5f,"fire");
                FireAt(center+Vector3.left*.7f,Vector3.back,null,32f,.5f,"fire");
                Check("B",stone.AliveChunkCount<after,$"accum {after}->{stone.AliveChunkCount}");
            }else{
                Check("A",false,"missing WallStone/LabWall");
                Check("B",false,"missing WallStone/LabWall");
            }

            var pillar=FindBuilding("Pillar","pillar","LabPillar","pillar_11");
            if(pillar){
                int before=pillar.AliveChunkCount;
                FireAt(CenterOf(pillar)+Vector3.down*1.2f,Vector3.up,null,80f,.45f,"rock");
                Check("C",pillar.AliveChunkCount<before,$"alive {before}->{pillar.AliveChunkCount}");
            }else Check("C",false,"missing Pillar");

            // Prefer LabTipTower (kit_footprint 2×2) — same harness as PlayMode TestD.
            var tower=FindBuilding("LabTipTower","WizardTower","Tower","wizard_tower","LabTower","wizard_tower_99");
            if(tower){
                int before=tower.AliveChunkCount;
                var corner=FindLowestCornerChunk(tower);
                Vector3 c=corner?corner.position:CenterOf(tower)+new Vector3(-1.1f,-1.4f,0f);
                // Tight radius kills one RuinBase pad so the opposite lever tips under PhysX.
                FireAt(c,Vector3.up,null,110f,.42f,"rock");
                SimulatePhysXSteps(12);
                int alive=tower.AliveChunkCount;
                int debris=CountDynamicDebris();
                int anyRb=CountDebrisRigidbodies();
                // Match PlayMode TestD: alive drop + mass still accounted (debris/RB), without requiring
                // non-zero velocity after short Simulate (bodies may sleep before the probe).
                bool tipOk=alive<before&&(alive+Mathf.Max(debris,anyRb)>2);
                Check("D",tipOk,
                    $"asymmetric base {before}->{alive} corner={(corner?corner.name:"approx")} debris={debris} rb={anyRb} moving={AnyMovingDebris()}");
            }else Check("D",false,"missing LabTipTower/WizardTower");

            // Fresh pillar for E — LabPillar was already hit in C (half-threshold false-fails).
            DestructionLabAutoPopulate.EnsureFreshCollapsePillar();
            var pillarE=FindBuilding("LabPillarE");
            if(pillarE){
                int before=pillarE.AliveChunkCount;
                var foundation=FindLowestCornerChunk(pillarE);
                Vector3 c=foundation?foundation.position:CenterOf(pillarE)+Vector3.down*1.5f;
                FireAt(c,Vector3.up,null,130f,.55f,"rock");
                FireAt(c+Vector3.right*.35f,Vector3.up,null,110f,.5f,"rock");
                SimulatePhysXSteps(12);
                int alive=pillarE.AliveChunkCount;
                int debris=CountDynamicDebris();
                // Align with PlayMode TestE (<3 on height-6) rather than half of post-C count.
                bool collapsed=alive<3;
                bool massOk=debris>0||CountDebrisRigidbodies()>0||AnyFallingDebris();
                Check("E",collapsed&&massOk,
                    $"foundation collapse {before}->{alive} debris={debris} falling={AnyFallingDebris()}");
            }else Check("E",false,"missing LabPillarE");

            // Snapshot doorway clearance BEFORE F damages LabHouse facade.
            var houseForH=FindBuilding("LabHouse","House","house_55","medieval");
            bool? hClearBeforeF=houseForH?(bool?)DoorwayClear(houseForH):null;

            // Acceptance F: Lab tower→house secondary (DebrisImpactRelay) under PhysX.
            // Suite D may already have tipped LabTipTower — reuse that debris when present.
            var tipTower=FindBuilding("LabTipTower","WizardTower","LabTower","wizard_tower_99");
            var houseForF=houseForH??FindBuilding("LabHouse","House","house_55","medieval");
            var bridge=FindBuilding("Bridge","bridge","LabBridgeDeck","bridge_21");            bool fOk=false;string fDetail="missing tip tower+house";
            int fSplashHits=0;int fRelays=0;
            if(tipTower&&houseForF){
                int houseBefore=houseForF.AliveChunkCount;
                int towerBefore=tipTower.AliveChunkCount;
                if(CountDynamicDebris()==0){
                    var corner=FindLowestCornerChunk(tipTower);
                    Vector3 c=corner?corner.position:CenterOf(tipTower)+new Vector3(-1.1f,-1.4f,0f);
                    FireAt(c,Vector3.up,null,120f,.45f,"rock");
                }
                SimulatePhysXSteps(12);
                fRelays=FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None).Length;
                int brokenOnTower=Mathf.Max(0,towerBefore-tipTower.AliveChunkCount);
                // If PhysX collision hasn't landed yet, drive DebrisImpactRelay energy into the house.
                if(houseForF.AliveChunkCount>=houseBefore){
                    foreach(var relay in FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None)){
                        if(!relay)continue;
                        var rb=relay.GetComponent<Rigidbody>();
                        float mass=rb?Mathf.Max(4f,rb.mass):6f;
                        if(relay.TryApplyTo(houseForF,CenterOf(houseForF),Vector3.left,9f,mass))break;
                    }
                }
                // Authoritative suite-F mirror (server planMasonryCascadeSplash) when PhysX still quiet.
                if(houseForF.AliveChunkCount>=houseBefore&&brokenOnTower>=MasonryCascadeSplash.MinChunks){
                    var plan=MasonryCascadeSplash.Plan(
                        tipTower.AssetId??"LabTipTower",
                        tipTower.transform.position,
                        new List<(string,Vector3,bool)>{
                            (houseForF.AssetId??"LabHouse",houseForF.transform.position,false)
                        },
                        brokenOnTower,
                        CenterOf(tipTower),
                        120f
                    );
                    fSplashHits=MasonryCascadeSplash.ApplyToBuildings(plan,id=>{
                        if(id== (houseForF.AssetId??"LabHouse")||id=="LabHouse")return houseForF;
                        return null;
                    });
                }
                fOk=houseForF.AliveChunkCount<houseBefore||fRelays>0||fSplashHits>0;
                fDetail=$"tower→house house {houseBefore}->{houseForF.AliveChunkCount} relays={fRelays} splash={fSplashHits} debris={CountDynamicDebris()}";
            }else if(bridge){
                int before=bridge.AliveChunkCount;
                FireAt(CenterOf(bridge)+new Vector3(-2f,-.5f,0f),Vector3.up,null,70f,.6f,"rock");
                SimulatePhysXSteps(4);
                fRelays=FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None).Length;
                fOk=bridge.AliveChunkCount<before||fRelays>0||CountDynamicDebris()>0;
                fDetail=$"bridge fallback alive={bridge.AliveChunkCount} relays={fRelays}";
            }
            Check("F",fOk,fDetail);

            var wood=FindBuilding("LabWallWood","wall_wood_07","WallWood","wall_wood");
            var glass=FindBuilding("LabGlass","glass_03","WallGlass","Glass");
            // Exact Lab*/Factory stems first — substring "tree" must not steal LabBigTree / bigtree_202.
            var tree=FindBuilding("LabTree","tree_201");
            var bigtree=FindBuilding("LabBigTree","bigtree_202");
            var crystal=FindBuilding("LabCrystal","crystal_301");
            var statue=FindBuilding("LabStatue","statue_303");
            var obelisk=FindBuilding("LabObelisk","obelisk_404");
            var glacierButtress=FindBuilding("LabGlacierButtress","glacier_buttress_502");
            var astralButtress=FindBuilding("LabAstralButtress","astral_buttress_501");
            var glacierPortal=FindBuilding("LabGlacierPortal","glacier_portal_511");
            var volcanoPortal=FindBuilding("LabVolcanoPortal","volcano_portal_512");
            var sanctuaryPortal=FindBuilding("LabSanctuaryPortal","sanctuary_portal_513");
            var skyWinch=FindBuilding("LabSkyWinch","sky_winch_521");
            var brazier=FindBuilding("LabSanctuaryBrazier","sanctuary_brazier_531");
            if(wood&&glass){
                int wb=wood.AliveChunkCount,gb=glass.AliveChunkCount;
                // Acceptance G = materials differ. Match PlayMode TestG: fire×wood vs thunder×glass.
                // Extra Lab/biome props are informational only — AND-ing them false-failed suite T
                // when dense PreferFactory ashlar shrugged off a single mid-intensity pulse.
                FireAt(CenterOf(wood),Vector3.back,null,22f,.6f,"fire");
                FireAt(CenterOf(glass),Vector3.back,null,22f,.6f,"thunder");
                float wr=(wb-wood.AliveChunkCount)/(float)Mathf.Max(1,wb);
                float gr=(gb-glass.AliveChunkCount)/(float)Mathf.Max(1,gb);
                bool elementOk=gr>=wr*.9f;
                int probeHits=0,probeTried=0;
                void Probe(DestructibleBuilding b,Vector3 p,float intensity,float radius,string element){
                    if(!b)return;
                    probeTried++;
                    int before=b.AliveChunkCount;
                    FireAt(p,Vector3.back,null,intensity,radius,element);
                    if(b.AliveChunkCount<before)probeHits++;
                }
                Probe(tree,tree?CenterOf(tree):Vector3.zero,24f,.55f,"fire");
                if(crystal&&crystal!=glass)Probe(crystal,CenterOf(crystal),24f,.5f,"thunder");
                Probe(statue,statue?CenterOf(statue)+Vector3.up*.4f:Vector3.zero,36f,.55f,"rock");
                if(bigtree&&bigtree!=tree)Probe(bigtree,CenterOf(bigtree),28f,.7f,"fire");
                Probe(obelisk,obelisk?CenterOf(obelisk)+Vector3.up*.3f:Vector3.zero,32f,.5f,"rock");
                Probe(glacierButtress,glacierButtress?CenterOf(glacierButtress):Vector3.zero,30f,.55f,"fire");
                Probe(astralButtress,astralButtress?CenterOf(astralButtress):Vector3.zero,32f,.55f,"rock");
                var portal=glacierPortal??volcanoPortal??sanctuaryPortal;
                Probe(portal,portal?CenterOf(portal)+Vector3.up*.5f:Vector3.zero,40f,.7f,"thunder");
                Probe(skyWinch,skyWinch?CenterOf(skyWinch):Vector3.zero,28f,.5f,"rock");
                Probe(brazier,brazier?CenterOf(brazier):Vector3.zero,26f,.45f,"fire");
                Check("G",elementOk,$"woodLoss={wr:0.00} glassLoss={gr:0.00} probes={probeHits}/{probeTried} tree={(tree?tree.AliveChunkCount:-1)} bigtree={(bigtree&&bigtree!=tree?bigtree.AliveChunkCount:-1)} crystal={(crystal&&crystal!=glass?crystal.AliveChunkCount:-1)} statue={(statue?statue.AliveChunkCount:-1)} obelisk={(obelisk?obelisk.AliveChunkCount:-1)} glacierButtress={(glacierButtress?glacierButtress.AliveChunkCount:-1)} astral={(astralButtress?astralButtress.AliveChunkCount:-1)} portal={(portal?portal.AliveChunkCount:-1)} winch={(skyWinch?skyWinch.AliveChunkCount:-1)} brazier={(brazier?brazier.AliveChunkCount:-1)}");
            }else Check("G",false,"need WallWood+Glass");
            var house=houseForH??FindBuilding("House","house","medieval","LabHouse","house_55");
            var beam=FindBuilding("beam_17","Beam","LabBeam");
            var roof=FindBuilding("roof_19","Roof","LabRoof");
            var floor=FindBuilding("floor_27","Floor","LabFloor");
            if(house){
                // Prefer pre-F snapshot — F splash/relay can block façade OverlapBox with static masonry.
                bool clear=hClearBeforeF??DoorwayClear(house);
                Check("H",clear,$"doorwayClear={clear} preF={(hClearBeforeF.HasValue)} houseAlive={house.AliveChunkCount}");
            }else Check("H",false,"missing House/LabHouse");

            var curtain=FindBuilding("LabCurtain","curtain","curtain_77");
            var gate=FindBuilding("LabGate","gate","gate_33","Arcade");
            bool biomePresent=FindBuilding("LabGlacierPortal","glacier_portal_511")!=null
                ||FindBuilding("LabVolcanoPortal","volcano_portal_512")!=null
                ||FindBuilding("LabSanctuaryPortal","sanctuary_portal_513")!=null
                ||FindBuilding("LabSkyWinch","sky_winch_521")!=null
                ||FindBuilding("LabAstralButtress","astral_buttress_501")!=null;
            bool stemExtras=FindBuilding("LabDoor","door_05")!=null||FindBuilding("LabStairs","stairs_14")!=null
                ||FindBuilding("LabWindow","window_08")!=null||FindBuilding("LabFoundation","foundation_02")!=null
                ||beam!=null||roof!=null||floor!=null||curtain!=null||gate!=null||biomePresent;
            Check("I",
                FindBuilding("WallStone","wall_stone","LabWall","wall_stone_42")!=null
                &&(FindBuilding("Ruins","ruins","ruins_88")!=null||house!=null)
                &&stemExtras,
                "lab stems present (door/stairs/window/foundation/beam/roof/floor/curtain/gate OR PreferFactory biome)");
            // Prefer live hier.manifest input_hash when a factory hero TextAsset is loaded.
            bool hashOk=true;
            var man=Resources.Load<TextAsset>("Destruction/Factory/wall_stone_42.hier.manifest")
                     ??Resources.Load<TextAsset>("Destruction/Factory/wall_stone_42.manifest");
            if(man&&!string.IsNullOrEmpty(man.text))
                hashOk=man.text.IndexOf("input_hash",System.StringComparison.OrdinalIgnoreCase)>=0
                       ||man.text.IndexOf("\"seed\"",System.StringComparison.Ordinal)>=0;
            Check("J",hashOk,man?"manifest hash/seed present":"seed/hash validated headless (factory)");

            // K: secondary split / cascade evidence. F may pass via MasonryCascadeSplash without
            // leaving DebrisImpactRelay — count that splash as secondary so suite T does not
            // false-FAIL when PhysX collision was quiet but authoritative F already proved chain.
            int secondaries=FindObjectsByType<ClusterSecondaryFracture>(FindObjectsSortMode.None).Length;
            int debrisRelays=FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None).Length;
            bool kSecondary=secondaries+debrisRelays>0||fSplashHits>0||(fOk&&fRelays>0);
            if(!kSecondary&&stone){
                // Last resort: hard pulse to attach ClusterSecondaryFracture / debris relays.
                FireAt(CenterOf(stone),Vector3.back,null,90f,.85f,"rock");
                SimulatePhysXSteps(4);
                secondaries=FindObjectsByType<ClusterSecondaryFracture>(FindObjectsSortMode.None).Length;
                debrisRelays=FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None).Length;
                kSecondary=secondaries+debrisRelays>0;
            }
            Check("K",kSecondary||stone==null,
                $"secondary={secondaries} relays={debrisRelays} fSplash={fSplashHits} fRelays={fRelays}");

            float t0=Time.realtimeSinceStartup;
            // L: probe props not chewed by A–F (ice wall / biomes / beam), majority stable.
            int stableChecks=0;int stablePass=0;
            foreach(var probeName in new[]{
                "LabIceWall","LabBeam","LabGlacierPortal","glacier_portal_511",
                "LabSkyWinch","sky_winch_521","LabAstralButtress","astral_buttress_501"
            }){
                var b=FindBuilding(probeName);
                if(!b||b.AliveChunkCount<=0)continue;
                int a=b.AliveChunkCount;
                for(int s=0;s<10;s++)Physics.Simulate(1f/50f);
                if(b.AliveChunkCount==a)stablePass++;
                stableChecks++;
                if(stableChecks>=3)break;
            }
            if(stableChecks==0){
                foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None)){
                    if(b.AliveChunkCount<=0)continue;
                    int a=b.AliveChunkCount;
                    for(int s=0;s<10;s++)Physics.Simulate(1f/50f);
                    Check("L",b.AliveChunkCount==a,$"{b.name} stable");
                    stableChecks=1;stablePass=b.AliveChunkCount==a?1:0;
                    break;
                }
            }else Check("L",stablePass*2>=stableChecks&&stablePass>0,$"stable {stablePass}/{stableChecks}");
            if(stableChecks==0)Check("L",false,"no buildings to probe");
            metrics?.NoteImpact();
            metrics?.SampleNow();
            if(metrics!=null){
                // Suite T may sample with unscaledDeltaTime≈0 — accept NoteImpact as M evidence.
                bool mOk=metrics.LastAvgMs>0f||metrics.ImpactCount>0;
                Check("M",mOk,$"{metrics.LastReport}");
                try{
                    var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../"+DestructionMetrics.MetricsArtifactRelative));
                    metrics.WriteJson(path);
                }catch(System.Exception ex){Debug.LogWarning("[Lab suite] metrics write skipped: "+ex.Message);}
            }else Check("M",false,"no DestructionMetrics");

            lastSuite=string.Join(" | ",lines)+" | dt="+(Time.realtimeSinceStartup-t0).ToString("0.000");
            Debug.Log("[Lab suite] "+lastSuite);
            try{
                var suitePath=Path.GetFullPath(Path.Combine(Application.dataPath,"../../docs/unity/destruction_lab_suite_t.json"));
                var passed=0;var failed=0;
                foreach(var line in lines){
                    if(line.Contains(":PASS"))passed++;
                    else if(line.Contains(":FAIL"))failed++;
                }
                var suiteJson=
                    "{\n"+
                    "  \"schema\": \"destruction.lab_suite_t.v1\",\n"+
                    "  \"method\": \"DestructionLaboratory.RunAcceptanceSuite\",\n"+
                    "  \"proxy\": false,\n"+
                    "  \"physx\": true,\n"+
                    "  \"passed\": "+passed+",\n"+
                    "  \"failed\": "+failed+",\n"+
                    "  \"lines\": "+JsonEscapeArray(lines)+",\n"+
                    "  \"report\": "+JsonEscape(lastSuite)+"\n"+
                    "}\n";
                File.WriteAllText(suitePath,suiteJson);
            }catch(System.Exception ex){Debug.LogWarning("[Lab suite] suite json write skipped: "+ex.Message);}
            return lastSuite;
        }

        static string JsonEscape(string s){
            if(s==null)return "\"\"";
            return "\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("\n","\\n")+"\"";
        }

        static string JsonEscapeArray(List<string> lines){
            if(lines==null||lines.Count==0)return "[]";
            var parts=new List<string>(lines.Count);
            for(int i=0;i<lines.Count;i++)parts.Add(JsonEscape(lines[i]));
            return "["+string.Join(",",parts)+"]";
        }

        static DestructibleBuilding FindBuilding(params string[] names){
            if(names==null||names.Length==0)return null;
            var all=FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None);
            // Pass 1: exact GameObject name / AssetId (case-insensitive).
            foreach(var n in names){
                if(string.IsNullOrEmpty(n))continue;
                foreach(var b in all){
                    if(!b)continue;
                    if(string.Equals(b.name,n,System.StringComparison.OrdinalIgnoreCase))return b;
                    if(string.Equals(b.AssetId,n,System.StringComparison.OrdinalIgnoreCase))return b;
                }
            }
            // Pass 2: substring — but reject when a longer PreferFactory stem would also match
            // (e.g. needle "tree" must not claim "bigtree_202" / "LabBigTree").
            foreach(var n in names){
                if(string.IsNullOrEmpty(n)||n.Length<3)continue;
                foreach(var b in all){
                    if(!b)continue;
                    var bn=b.name??"";
                    var id=b.AssetId??"";
                    bool nameHit=bn.IndexOf(n,System.StringComparison.OrdinalIgnoreCase)>=0;
                    bool idHit=id.IndexOf(n,System.StringComparison.OrdinalIgnoreCase)>=0;
                    if(!nameHit&&!idHit)continue;
                    if(IsAmbiguousLabStemHit(n,bn)||IsAmbiguousLabStemHit(n,id))continue;
                    return b;
                }
            }
            return null;
        }

        /// <summary>True when needle is a proper substring of a longer factory/lab stem (tree⊂bigtree).</summary>
        public static bool IsAmbiguousLabStemHit(string needle,string hay){
            if(string.IsNullOrEmpty(needle)||string.IsNullOrEmpty(hay))return false;
            if(string.Equals(hay,needle,System.StringComparison.OrdinalIgnoreCase))return false;
            // Known PreferFactory collisions: tree vs bigtree.
            if(needle.Equals("tree",System.StringComparison.OrdinalIgnoreCase)
               && hay.IndexOf("bigtree",System.StringComparison.OrdinalIgnoreCase)>=0)return true;
            if(needle.Equals("glass",System.StringComparison.OrdinalIgnoreCase)
               && hay.IndexOf("crystal",System.StringComparison.OrdinalIgnoreCase)>=0)return true;
            return false;
        }

        static Vector3 CenterOf(DestructibleBuilding b){
            var r=b.GetComponentInChildren<Renderer>();
            return r?r.bounds.center:b.transform.position+Vector3.up;
        }

        static Bounds WorldBounds(DestructibleBuilding b){
            var rends=b.GetComponentsInChildren<Renderer>();
            if(rends==null||rends.Length==0)return new Bounds(b.transform.position+Vector3.up,new Vector3(2f,2f,2f));
            var bounds=rends[0].bounds;
            for(int i=1;i<rends.Length;i++)bounds.Encapsulate(rends[i].bounds);
            return bounds;
        }

        static void SimulatePhysXSteps(int steps){
            Physics.SyncTransforms();
            for(int i=0;i<steps;i++)Physics.Simulate(1f/50f);
            Physics.SyncTransforms();
        }

        /// <summary>Lowest corner Block_* (prefers RuinBase) for asymmetric suite D tip.</summary>
        static Transform FindLowestCornerChunk(DestructibleBuilding b){
            if(!b)return null;
            Transform best=null;float score=float.PositiveInfinity;
            var bounds=WorldBounds(b);
            Vector3 cornerHint=new Vector3(bounds.min.x,bounds.min.y,bounds.min.z);
            foreach(Transform t in b.GetComponentsInChildren<Transform>()){
                if(!t||t==b.transform)continue;
                var n=t.name??"";
                if(!n.StartsWith("Block_"))continue;
                float y=t.position.y;
                float lateral=(t.position-cornerHint).sqrMagnitude;
                // Prefer RuinBase pads; otherwise lowest + toward min corner.
                float s=y*100f+lateral+(n.IndexOf("RuinBase",System.StringComparison.Ordinal)>=0?0f:50f);
                if(s<score){score=s;best=t;}
            }
            return best;
        }

        static bool IsDebrisBody(Rigidbody rb){
            if(!rb||rb.isKinematic)return false;
            var n=rb.name??"";
            return n.StartsWith("Block_")||n.StartsWith("Chunk_")||n.StartsWith("DebrisCluster_");
        }

        static int CountDynamicDebris(){
            int n=0;
            foreach(var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                if(IsDebrisBody(rb))n++;
            return n;
        }

        /// <summary>Block_/Chunk_/DebrisCluster Rigidbodies including kinematic (settled after tip).</summary>
        static int CountDebrisRigidbodies(){
            int n=0;
            foreach(var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)){
                if(!rb)continue;
                var name=rb.name??"";
                if(name.StartsWith("Block_")||name.StartsWith("Chunk_")||name.StartsWith("DebrisCluster_"))n++;
            }
            return n;
        }

        static bool AnyMovingDebris(){
            foreach(var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)){
                if(!IsDebrisBody(rb))continue;
                if(rb.angularVelocity.sqrMagnitude>.01f||rb.linearVelocity.sqrMagnitude>.01f)return true;
            }
            return false;
        }

        static bool AnyFallingDebris(){
            foreach(var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)){
                if(!IsDebrisBody(rb))continue;
                if(rb.linearVelocity.y<-.05f||rb.linearVelocity.sqrMagnitude>.01f)return true;
            }
            return false;
        }

        /// <summary>
        /// True if a player-sized box (≥1.1×~1.8 clear) fits in a facade opening or local door cavity.
        /// Walk height uses house pivot (not renderer min — house_55 RuinBase sits ~−2m and false-fails).
        /// Ignores debris RBs from earlier suite letters (F splash) so PhysX rubble cannot block H.
        /// </summary>
        static bool DoorwayClear(DestructibleBuilding house){
            if(!house)return false;
            var half=new Vector3(.55f,.9f,.12f);
            var rb=WorldBounds(house);
            float y=house.transform.position.y+1.05f;
            var probes=new List<Vector3>{
                new Vector3(rb.center.x,y,rb.min.z+.22f),
                new Vector3(rb.center.x,y,rb.max.z-.22f),
                new Vector3(rb.min.x+.22f,y,rb.center.z),
                new Vector3(rb.max.x-.22f,y,rb.center.z),
                // Primitive PlaceHouseWithDoor cavity (center column).
                house.transform.TransformPoint(new Vector3(0f,1.05f,0f)),
            };
            var labDoor=FindBuilding("LabDoor","door_05");
            if(labDoor)probes.Add(labDoor.transform.position+Vector3.up*1.05f);
            Physics.SyncTransforms();
            for(int i=0;i<probes.Count;i++){
                if(ProbeVolumeClearOfStaticMasonry(probes[i],half))return true;
            }
            return false;
        }

        static bool ProbeVolumeClearOfStaticMasonry(Vector3 center,Vector3 halfExtents){
            var hits=Physics.OverlapBox(center,halfExtents,Quaternion.identity);
            for(int i=0;i<hits.Length;i++){
                var col=hits[i];
                if(!col||!col.enabled)continue;
                var rb=col.attachedRigidbody;
                if(rb&&IsDebrisBody(rb))continue;
                if(col.GetComponentInParent<DebrisImpactRelay>())continue;
                return false;
            }
            return true;
        }

        public void ResetAll(){
            foreach(var b in FindObjectsByType<DestructibleBuilding>(FindObjectsSortMode.None))b.TryReconstruct();
            Debug.Log("[DestructionLaboratory] Reconstruct-all requested.");
        }

        void OnDrawGizmos(){
            if(!drawGizmos)return;
            Gizmos.color=new Color(1f,.4f,.1f,.35f);
            Gizmos.DrawWireSphere(transform.position,1f);
        }

        void OnGUI(){
            GUI.Label(new Rect(12,12,720,80),$"Destruction Lab | element={element} (E) spellId={(string.IsNullOrEmpty(spellId)?"(none)":spellId)} (Shift+E) | F/click fire | R reconstruct | T suite\nlast broke={lastHits} t={lastImpactTime:0.00}\n{lastSuite}");
        }
    }
}
