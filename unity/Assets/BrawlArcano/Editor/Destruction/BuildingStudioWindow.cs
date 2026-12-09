using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using BrawlArcano.Destruction;

namespace BrawlArcano.EditorTools {
    /// <summary>UI Toolkit Building Studio — all actions also available via DestructibleBuildingStudio.RunFactory.</summary>
    public sealed class BuildingStudioWindow : EditorWindow {
        string assetType="stone_wall";
        int seed=42;
        float width=4f,height=2.8f,thickness=.55f;
        int floors=3;
        string nlRequest="torre de mago antiga, três andares, pedra irregular";
        Label log;
        DestructionDebugDraw.Mode debugMode=DestructionDebugDraw.Mode.All;

        [MenuItem("Brawl Arcano/Destruction/Building Studio")]
        public static void Open()=>GetWindow<BuildingStudioWindow>("Destructible Building Studio");

        void CreateGUI(){
            var root=rootVisualElement;
            root.style.paddingLeft=root.style.paddingRight=root.style.paddingTop=root.style.paddingBottom=10;

            root.Add(new Label("Destructible Asset Factory"){style={unityFontStyleAndWeight=FontStyle.Bold,fontSize=16,marginBottom=8}});
            root.Add(new HelpBox("Geração via Blender headless. Mesmas operações existem em scripts/menu para agentes de IA.",HelpBoxMessageType.Info));

            var typeField=new DropdownField("Tipo",new System.Collections.Generic.List<string>{
                "stone_wall","wood_wall","pillar","wizard_tower","bridge","glass_panel","medieval_house","curtain_wall","ruins","gate","stairs","door","window","foundation","beam","roof","floor"
            },0);
            typeField.RegisterValueChangedCallback(e=>assetType=e.newValue);
            root.Add(typeField);

            var seedField=new IntegerField("Seed"){value=seed};
            seedField.RegisterValueChangedCallback(e=>seed=e.newValue);
            root.Add(seedField);

            var widthField=new FloatField("Width / length"){value=width};
            widthField.RegisterValueChangedCallback(e=>width=e.newValue);
            root.Add(widthField);

            var heightField=new FloatField("Height"){value=height};
            heightField.RegisterValueChangedCallback(e=>height=e.newValue);
            root.Add(heightField);

            var thickField=new FloatField("Thickness"){value=thickness};
            thickField.RegisterValueChangedCallback(e=>thickness=e.newValue);
            root.Add(thickField);

            var floorsField=new IntegerField("Floors (tower/house)"){value=floors};
            floorsField.RegisterValueChangedCallback(e=>floors=Mathf.Max(1,e.newValue));
            root.Add(floorsField);

            var nlField=new TextField("Pedido NL"){value=nlRequest,multiline=true};
            nlField.style.minHeight=48;
            nlField.RegisterValueChangedCallback(e=>nlRequest=e.newValue);
            root.Add(nlField);

            var row=new VisualElement{style={flexDirection=FlexDirection.Row,marginTop=8}};
            var gen=new Button(Generate){text="Gerar (Blender)"};gen.style.flexGrow=1;
            var nl=new Button(GenerateFromNl){text="Gerar via NL"};nl.style.flexGrow=1;
            var bind=new Button(BindSelection){text="Bind seleção"};bind.style.flexGrow=1;
            var prefabs=new Button(()=>DestructiblePrefabBuilder.BuildAll()){text="Build prefabs"};prefabs.style.flexGrow=1;
            row.Add(gen);row.Add(nl);row.Add(bind);row.Add(prefabs);
            root.Add(row);

            var batchRow=new VisualElement{style={flexDirection=FlexDirection.Row,marginTop=6}};
            batchRow.Add(new Button(BatchPlan){text="Batch plan (cache)",style={flexGrow=1}});
            batchRow.Add(new Button(BakeHierarchy){text="Bake hierarchy L→L+1",style={flexGrow=1}});
            batchRow.Add(new Button(()=>DestructionLabBuilder.Build()){text="Refresh Lab",style={flexGrow=1}});
            root.Add(batchRow);

            var syncRow=new VisualElement{style={flexDirection=FlexDirection.Row,marginTop=6}};
            syncRow.Add(new Button(()=>{
                DestructibleBuildingStudio.SyncRuntimeResources();
                log.text="Resources sync (Factory + DamageKits + KitLayouts) OK.";
            }){text="Sync → Resources",style={flexGrow=1}});
            syncRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuCoverageReport();
                log.text="Coverage report refreshed (docs/unity/destruction_structure_coverage.json).";
            }){text="Coverage",style={flexGrow=1}});
            syncRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuGoalAudit();
                log.text="Goal audit refreshed (docs/unity/destruction_goal_audit.*).";
            }){text="Goal audit",style={flexGrow=1}});
            syncRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuHeadlessSuiteT();
                log.text="Headless Suite T proxy refreshed (docs/unity/destruction_lab_suite_t.json, physx:false).";
            }){text="Suite T proxy",style={flexGrow=1}});
            root.Add(syncRow);

            var validateRow=new VisualElement{style={flexDirection=FlexDirection.Row,marginTop=6}};
            validateRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuFactoryStructuralParity();
                log.text="Factory structural parity (server layoutChunks ≡ hier structural ids).";
            }){text="Structural parity",style={flexGrow=1}});
            validateRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuAcceptanceAM();
                log.text="Headless acceptance A–M finished (see Console).";
            }){text="Accept A–M",style={flexGrow=1}});
            validateRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuExportPreferFactoryFactoryStems();
                log.text="PreferFactory KitLayouts → Factory stems (tree/crystal/portals/…) + Resources sync.";
            }){text="Export PF Factory",style={flexGrow=1}});
            validateRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuExportPreferFactoryDamageKits();
                log.text="PreferFactory KitLayouts → DamageKits FBX (gate/obelisk/bigtree/…) + Resources sync.";
            }){text="Export PF kits",style={flexGrow=1}});
            validateRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuPhysxGate();
                log.text="PhysX gate (needs licensed Hub Personal on this machine).";
            }){text="PhysX gate",style={flexGrow=1}});
            root.Add(validateRow);

            var kitRow=new VisualElement{style={flexDirection=FlexDirection.Row,marginTop=6}};
            kitRow.Add(new Button(()=>{
                DestructionCoverageReportBuilder.Generate();
                log.text="Structure bind audit → docs/unity/destruction_structure_bind_audit.json (Editor).";
            }){text="Bind audit",style={flexGrow=1}});
            kitRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuExportDamageKits();
                log.text="Arena DamageKits export (Blender) + Resources sync.";
            }){text="Export arena kits",style={flexGrow=1}});
            kitRow.Add(new Button(()=>{
                DestructibleBuildingStudio.MenuExportBiomeDamageKits();
                log.text="Biome DamageKits export (Blender) + Resources sync.";
            }){text="Export biome kits",style={flexGrow=1}});
            root.Add(kitRow);

            var debug=new EnumField("Debug overlay",debugMode);
            debug.RegisterValueChangedCallback(e=>{
                debugMode=(DestructionDebugDraw.Mode)e.newValue;
                ApplyDebugMode();
            });
            root.Add(debug);

            var debugRow=new VisualElement{style={flexDirection=FlexDirection.Row,marginTop=6}};
            debugRow.Add(new Button(()=>{ApplyDebugMode();SceneView.RepaintAll();}){text="Apply debug",style={flexGrow=1}});
            debugRow.Add(new Button(OpenDocs){text="Abrir docs",style={flexGrow=1}});
            debugRow.Add(new Button(OpenAcceptance){text="Matriz A–M",style={flexGrow=1}});
            root.Add(debugRow);

            log=new Label("Pronto."){style={whiteSpace=WhiteSpace.Normal,marginTop=10}};
            root.Add(log);
        }

        void Generate(){
            var stemName=DestructibleBuildingStudio.StemFor(assetType,seed);
            var stem=$"Assets/BrawlArcano/Art/Generated/Buildings/{stemName}";
            log.text=$"Gerando {assetType} seed={seed}…";
            int code=DestructibleBuildingStudio.RunFactory(assetType,seed,stem,width,height,floors,thickness);
            log.text=code==0?$"OK → {stem}.fbx + manifest":$"Falhou exit={code}. Verifique Blender / BRAWL_BLENDER.";
        }

        void GenerateFromNl(){
            log.text="NL → fábrica…";
            int code=DestructibleBuildingStudio.RunFromNaturalLanguage(nlRequest,true);
            log.text=code==0?"NL generate OK (ver Console / Generated/Buildings).":$"NL generate falhou exit={code}";
        }

        void BatchPlan(){
            log.text="Batch plan…";
            int code=DestructibleBuildingStudio.RunBatchPlanOnly();
            log.text=code==0?"Batch plan OK (cache incremental).":$"Batch falhou exit={code}";
        }

        void BakeHierarchy(){
            var stemName=DestructibleBuildingStudio.StemFor(assetType,seed);
            var stem=$"Assets/BrawlArcano/Art/Generated/Buildings/{stemName}.manifest.json";
            log.text="Bake hierarchy…";
            int code=DestructibleBuildingStudio.RunHierarchyBake(stem);
            log.text=code==0?$"Hierarchy bake OK for {stem}":$"Hierarchy bake falhou exit={code}";
        }

        void BindSelection(){
            DestructibleBuildingStudio.BindSelected();
            foreach(var go in Selection.gameObjects){
                if(!go.GetComponent<DestructionDebugDraw>())go.AddComponent<DestructionDebugDraw>();
            }
            ApplyDebugMode();
            log.text="Bind + debug draw na seleção.";
        }

        void ApplyDebugMode(){
            foreach(var d in Object.FindObjectsByType<DestructionDebugDraw>(FindObjectsSortMode.None))
                d.DrawMode=debugMode;
            foreach(var go in Selection.gameObjects){
                var d=go.GetComponent<DestructionDebugDraw>()??go.AddComponent<DestructionDebugDraw>();
                d.DrawMode=debugMode;
            }
        }

        void OpenDocs(){
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../docs/DESTRUCTIBLE_ASSET_FACTORY.md"));
            if(File.Exists(path))EditorUtility.OpenWithDefaultApp(path);
            else log.text="docs/DESTRUCTIBLE_ASSET_FACTORY.md não encontrado.";
        }

        void OpenAcceptance(){
            var path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../docs/unity/DESTRUCTION_ACCEPTANCE.md"));
            if(File.Exists(path))EditorUtility.OpenWithDefaultApp(path);
            else log.text="acceptance doc missing";
        }
    }
}
