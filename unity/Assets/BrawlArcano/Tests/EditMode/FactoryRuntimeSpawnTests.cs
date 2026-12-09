using System.IO;
using NUnit.Framework;
using UnityEngine;
using BrawlArcano.Destruction;

public sealed class FactoryRuntimeSpawnTests {
    [Test] public void LabHeroListCoversAcceptanceAssets(){
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("wall_stone_42"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("wizard_tower_99"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("bridge_21"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("glass_03"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("beam_17"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("roof_19"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("floor_27"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("tree_201"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("crystal_301"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("glacier_portal_511"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Does.Contain("sky_winch_521"));
        Assert.That(FactoryRuntimeSpawn.LabHeroes.Length,Is.GreaterThanOrEqualTo(29));
    }

    [Test] public void DestructionJsonParsesFactoryNumberArrays(){
        const string json="{\"chunks\":[{\"name\":\"Block_Damage_000\",\"center\":[1.25,-0.5,2.0],\"size\":[0.9,0.4,0.35]}]}";
        string norm=DestructionJson.NormalizeVec3Arrays(json);
        Assert.That(norm,Does.Contain("\"x\":1.25"));
        Assert.That(norm,Does.Contain("\"y\":-0.5"));
        Assert.That(norm,Does.Contain("\"z\":2.0"));
    }

    [Test] public void DestructionJsonDefaultsMissingStructuralTrueButKeepsFalse(){
        const string missing="{\"chunks\":[{\"name\":\"Block_Damage_000\",\"center\":[0,0,1],\"size\":[1,1,1]}]}";
        string filled=DestructionJson.DefaultMissingStructuralTrue(missing);
        Assert.That(filled,Does.Contain("\"structural\":true"));
        const string explicitFalse=
            "{\"chunks\":[{\"name\":\"Block_Frag_000\",\"structural\":false,\"center\":[0,0,1],\"size\":[1,1,1]}]}";
        Assert.That(DestructionJson.DefaultMissingStructuralTrue(explicitFalse),Does.Contain("\"structural\":false"));
        Assert.That(DestructionJson.DefaultMissingStructuralTrue(explicitFalse),Does.Not.Contain("\"structural\":true"));
    }

    [Test] public void TryParseReadsRealWallStoneManifestFromDisk(){
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"BrawlArcano/Art/Generated/Buildings/wall_stone_42.manifest.json"));
        Assert.That(File.Exists(path),Is.True,path);
        var json=File.ReadAllText(path);
        Assert.That(DestructibleManifest.TryParse(json,out var man),Is.True);
        Assert.That(man.chunks.Count,Is.GreaterThan(8));
        Assert.That(man.chunks[0].center,Is.Not.Null);
        Assert.That(man.chunks[0].center.Length,Is.EqualTo(3));
        Assert.That(man.chunks[0].size[0],Is.GreaterThan(0.05f));
        Assert.That(string.IsNullOrEmpty(man.input_hash),Is.False);
    }

    [Test] public void HierarchyManifestBinderBindsInlineFactoryManifest(){
        var root=new GameObject("inline_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        // Minimal destruction.manifest.v1 shape with two ashlar blocks.
        string json=@"{
  ""schema_version"":1,
  ""schema"":""destruction.manifest.v1"",
  ""chunks"":[
    {""id"":""Block_Damage_000"",""name"":""Block_Damage_000"",""center"":[0,0,0.5],""size"":[0.9,0.5,0.9],""strength"":1,""anchored"":true},
    {""id"":""Block_Damage_001"",""name"":""Block_Damage_001"",""center"":[0,0,1.5],""size"":[0.9,0.5,0.9],""strength"":1,""parent"":""Block_Damage_000""}
  ],
  ""bonds"":[{""a"":""Block_Damage_000"",""b"":""Block_Damage_001"",""strength"":1}],
  ""anchors"":[""Block_Damage_000""]
}";
        Assert.That(HierarchyManifestBinder.TryBind(root,json,building,out var spawned),Is.True);
        Assert.That(spawned,Is.GreaterThanOrEqualTo(2));
        Assert.That(building.AliveChunkCount,Is.GreaterThanOrEqualTo(2));
        Object.DestroyImmediate(root);
    }

    [Test] public void HierarchyManifestBinderSkipsNonStructuralTowerFragments(){
        var path=Path.GetFullPath(Path.Combine(
            Application.dataPath,"BrawlArcano/Resources/Destruction/Factory/wizard_tower_99.hier.manifest.json"));
        Assert.That(File.Exists(path),Is.True,path);
        var json=File.ReadAllText(path);
        Assert.That(DestructibleManifest.TryParse(json,out var man),Is.True);
        int structural=0,nonStructural=0;
        for(int i=0;i<man.chunks.Count;i++){
            if(man.chunks[i].structural)structural++;
            else nonStructural++;
        }
        Assert.That(structural,Is.EqualTo(183),"server layoutFromFactory keeps 183 structural");
        Assert.That(nonStructural,Is.GreaterThan(100),"hier lists L4 fragments to skip");
        int structuralShells=0;
        for(int i=0;i<man.chunks.Count;i++){
            var c=man.chunks[i];
            if(c.structural&&(c.shell||c.expanded))structuralShells++;
        }
        Assert.That(structuralShells,Is.GreaterThan(0),"tower hier keeps structural shells in predict set");
        var root=new GameObject("tower_struct_parity");
        var building=root.AddComponent<DestructibleBuilding>();
        Assert.That(HierarchyManifestBinder.TryBind(root,json,building,out _),Is.True);
        Assert.That(building.AliveChunkCount,Is.EqualTo(structural),
            "client bind must match server structural count (incl. structural shells, no L4 inflation)");
        Object.DestroyImmediate(root);
    }

    [Test] public void LoadFactoryStructuralNamesMatchesServerStructuralCounts(){
        // PreferFactory adopt filter must match server layoutFromSource (structural===false only).
        // roof_19 is the canary: 143 hier entries, 39 structural — must not adopt shells/infill.
        void AssertStem(string stem,int expectedStructural){
            var path=Path.GetFullPath(Path.Combine(
                Application.dataPath,$"BrawlArcano/Resources/Destruction/Factory/{stem}.hier.manifest.json"));
            Assert.That(File.Exists(path),Is.True,path);
            Assert.That(DestructibleManifest.TryParse(File.ReadAllText(path),out var man),Is.True);
            int structural=0,total=man.chunks.Count;
            for(int i=0;i<man.chunks.Count;i++)if(man.chunks[i].structural)structural++;
            Assert.That(structural,Is.EqualTo(expectedStructural),$"{stem} structural count");
            var names=RuntimeMeshChunker.LoadFactoryStructuralNames(stem);
            Assert.That(names,Is.Not.Null,$"{stem} structural name set");
            Assert.That(names.Count,Is.EqualTo(expectedStructural),
                $"{stem}: adopt set {names.Count} must equal server structural {expectedStructural} (hier total {total})");
        }
        AssertStem("roof_19",39);
        AssertStem("wizard_tower_99",183);
        AssertStem("house_55",144);
        AssertStem("beam_17",30);
        AssertStem("floor_27",81);
    }

    [Test] public void DebrisImpactRelayResolvesStructureViewViaBootstrap(){
        var root=new GameObject("relay_target");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="relay_wall",kind="wall",h=2,w=2,d=.5f,hp=40};
        var envelope=root.AddComponent<BoxCollider>();
        envelope.center=new Vector3(0,1,0);envelope.size=new Vector3(2,2,.5f);
        st.collision=envelope;
        // Authored blocks so bootstrap binds without Resources plans.
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i%3-1,i/3+.5f,0);
        }
        var debris=GameObject.CreatePrimitive(PrimitiveType.Cube);
        debris.name="Debris";
        var rb=debris.AddComponent<Rigidbody>();
        rb.mass=5f;
        var relay=debris.AddComponent<DebrisImpactRelay>();
        Assert.That(relay,Is.Not.Null);
        var bound=StructureDestructibleBootstrap.TryBind(st);
        Assert.That(bound,Is.Not.Null);
        Assert.That(bound.AliveChunkCount,Is.GreaterThanOrEqualTo(4));
        int before=bound.AliveChunkCount;
        Assert.That(relay.TryApplyTo(bound,root.transform.position+Vector3.up,Vector3.back,9f,6f),Is.True,
            "StructureView-bound cover must take debris TryApplyTo damage");
        Assert.That(bound.AliveChunkCount,Is.LessThan(before));
        Object.DestroyImmediate(debris);
        Object.DestroyImmediate(root);
    }

    [Test] public void DamageKitResourcePathMapsKinds(){
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("column"),Is.EqualTo("Destruction/DamageKits/damage_column"));
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("wall"),Is.EqualTo("Destruction/DamageKits/damage_wall"));
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("icewall"),Is.EqualTo("Destruction/DamageKits/damage_icepillar"));
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("glass"),Is.EqualTo("Destruction/DamageKits/damage_crystal"));
        // Citadel Fit: dedicated FBX, KitLayout bonds via PlanKey wall/arcade.
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("wing_wall"),Is.EqualTo("Destruction/DamageKits/damage_wing_wall"));
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("observatory_gate"),Is.EqualTo("Destruction/DamageKits/damage_observatory_gate"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("wing_wall"),Is.EqualTo("wall"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("observatory_gate"),Is.EqualTo("arcade"));
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("nope"),Is.Null);
    }

    [Test] public void KitLayoutManifestParsesContactBondsFromDisk(){
        var path=Path.GetFullPath(Path.Combine(Application.dataPath,"BrawlArcano/Resources/Destruction/KitLayouts/column.json"));
        Assert.That(File.Exists(path),Is.True,path);
        var json=File.ReadAllText(path);
        Assert.That(DestructibleManifest.TryParse(json,out var man),Is.True);
        Assert.That(man.bonds,Is.Not.Null);
        Assert.That(man.bonds.Count,Is.GreaterThanOrEqualTo(man.chunks.Count-1));
        Assert.That(man.chunks.Exists(c=>c.anchored),Is.True);
    }

    [Test] public void KitLayoutHarnessSpawnsColumnWithBonds(){
        Assert.That(KitLayoutHarness.TrySpawn("column",Vector3.zero,out var building,out var root,"HarnessCol"),Is.True);
        Assert.That(building.AliveChunkCount,Is.GreaterThanOrEqualTo(4));
        Assert.That(building.Graph.Bonds.Count,Is.GreaterThanOrEqualTo(building.AliveChunkCount-1));
        Assert.That(building.Graph.TryGet("Block_RuinBase_001",out var baseNode),Is.True);
        Assert.That(baseNode.anchored,Is.True);
        Object.DestroyImmediate(root);
    }

    [Test] public void KitLayoutFootprintAsymmetricBaseLeavesUnsupportedMass(){
        Assert.That(KitLayoutHarness.TrySpawn("footprint",Vector3.zero,out var building,out var root,"HarnessTip"),Is.True);
        int before=building.AliveChunkCount;
        Assert.That(before,Is.GreaterThanOrEqualTo(12));
        // Kill one corner base — graph should still have alive upper mass (tip path), not full vaporize.
        var impact=DestructionImpact.FromSpell(
            root.transform.Find("Block_RuinBase_001").position,Vector3.up,
            root.transform.Find("Block_RuinBase_001").position,90f,.55f,"rock");
        Assert.That(building.ApplyImpact(impact),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Assert.That(building.AliveChunkCount,Is.GreaterThan(before/4),"asymmetric hit must leave a tippable mass");
        Object.DestroyImmediate(root);
    }

    [Test] public void BootstrapBindsKitLayoutBondsWhenBlockNamesMatch(){
        var root=new GameObject("kit_column");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="col_test",kind="column",h=4,w=1,d=1,hp=80};
        st.visual=root.transform;
        // Names mirror KitLayouts/column.json stages (RuinBase + drums).
        string[] names={
            "Block_RuinBase_001","Block_DamageLower_001","Block_DamageLower_002",
            "Block_DamageMiddle_001","Block_DamageMiddle_002","Block_DamageMiddle_003",
            "Block_DamageTop_001","Block_DamageTop_002","Block_DamageTop_003"
        };
        for(int i=0;i<names.Length;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=names[i];
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i*.45f,0);
        }
        var building=StructureDestructibleBootstrap.TryBind(st);
        Assert.That(building,Is.Not.Null);
        Assert.That(building.AssetId,Is.EqualTo("col_test"));
        Assert.That(building.Graph,Is.Not.Null);
        Assert.That(building.Graph.Bonds.Count,Is.GreaterThanOrEqualTo(names.Length-1));
        // KitLayout strengths: tip drums weaker than anchored base (proximity-only would leave both at 1).
        Assert.That(building.Graph.TryGet("Block_RuinBase_001",out var baseNode),Is.True);
        Assert.That(building.Graph.TryGet("Block_DamageTop_001",out var tipNode),Is.True);
        Assert.That(tipNode.strength,Is.LessThan(baseNode.strength));
        Object.DestroyImmediate(root);
    }

    [Test] public void IceKindsMapToIcepillarPlanAndTint(){
        Assert.That(RuntimeMeshChunker.IsIceKind("icewall"),Is.True);
        Assert.That(RuntimeMeshChunker.IsIceKind("icepillar"),Is.True);
        Assert.That(RuntimeMeshChunker.IsIceKind("wall"),Is.False);
        Assert.That(RuntimeMeshChunker.PlanKeyFor("icewall"),Is.EqualTo("icepillar"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("ice"),Is.EqualTo("icepillar"));
    }

    [Test] public void FactoryStemForMapsCommonKinds(){
        Assert.That(RuntimeMeshChunker.FactoryStemFor("wall"),Is.EqualTo("wall_stone_42"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("tower"),Is.EqualTo("wizard_tower_99"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("bridge"),Is.EqualTo("bridge_21"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("door"),Is.EqualTo("door_05"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("tree"),Is.EqualTo("tree_201"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("bigtree"),Is.EqualTo("bigtree_202"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("statue"),Is.EqualTo("statue_303"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("obelisk"),Is.EqualTo("obelisk_404"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("crystal"),Is.EqualTo("crystal_301"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("glacier_portal"),Is.EqualTo("glacier_portal_511"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("nope"),Is.Null);
    }

    [Test] public void AdoptDamageKitBlocksFitsStageNamedAshlarIntoEnvelope(){
        var visual=new GameObject("Visual");
        var kit=new GameObject("damage_wall_tmp");
        // Synthetic ashlar matching kit naming (server KitLayouts).
        string[] names={
            "Block_RuinBase_001","Block_DamageLower_001","Block_DamageLower_002",
            "Block_DamageMiddle_001","Block_DamageTop_001","Block_DamageTop_002"
        };
        for(int i=0;i<names.Length;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=names[i];
            g.transform.SetParent(kit.transform,false);
            g.transform.localPosition=new Vector3((i%3)-1,i*.4f,0);
            g.transform.localScale=new Vector3(.8f,.35f,.5f);
        }
        var env=new Bounds(new Vector3(10,2,3),new Vector3(4,3,.6f));
        int n=RuntimeMeshChunker.AdoptDamageKitBlocks(visual.transform,kit.transform,env,64);
        Assert.That(n,Is.EqualTo(6));
        var host=visual.transform.Find("RuntimeChunks_KitFbx");
        Assert.That(host,Is.Not.Null);
        Assert.That(host.childCount,Is.EqualTo(6));
        Assert.That(host.GetChild(0).name,Does.StartWith("Block_"));
        // Fitted ashlar should sit inside/near the envelope center band.
        Assert.That(Vector3.Distance(host.position,env.center),Is.LessThan(.05f));
        Object.DestroyImmediate(kit);
        Object.DestroyImmediate(visual);
    }

    [Test] public void AdoptDamageKitBlocksKeepsRuinBaseUnderTightBudget(){
        var visual=new GameObject("VisualBudget");
        var kit=new GameObject("kit_budget");
        // Name order would prefer DamageTop_* before RuinBase_008 if only ordinal sort + chop.
        for(int i=1;i<=8;i++){
            var baseGo=GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseGo.name=$"Block_RuinBase_{i:000}";
            baseGo.transform.SetParent(kit.transform,false);
            baseGo.transform.localPosition=new Vector3(i*.5f,0,0);
        }
        for(int i=1;i<=20;i++){
            var top=GameObject.CreatePrimitive(PrimitiveType.Cube);
            top.name=$"Block_DamageTop_{i:000}";
            top.transform.SetParent(kit.transform,false);
            top.transform.localPosition=new Vector3(i*.2f,2,0);
        }
        var env=new Bounds(Vector3.zero,new Vector3(6,3,2));
        int n=RuntimeMeshChunker.AdoptDamageKitBlocks(visual.transform,kit.transform,env,10);
        Assert.That(n,Is.EqualTo(10));
        var host=visual.transform.Find("RuntimeChunks_KitFbx");
        int bases=0;
        for(int i=0;i<host.childCount;i++)
            if(host.GetChild(i).name.StartsWith("Block_RuinBase_"))bases++;
        Assert.That(bases,Is.EqualTo(8),"all RuinBase pads must win over crowns under budget");
        Object.DestroyImmediate(kit);
        Object.DestroyImmediate(visual);
    }

    [Test] public void MaterialWeakenZonesExistForElementMagic(){
        var root=new GameObject("magic_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("wood");
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name="Block_Damage_000";
        g.transform.SetParent(root.transform,false);
        building.BindChunks(new[]{g.transform});
        building.ApplyIceBrittle(g.transform.position,.8f,.4f,2f);
        building.ApplyFireWeaken(g.transform.position,.8f,.3f,2f);
        building.ApplyWaterSoak(g.transform.position,.8f,.25f,2f);
        building.ApplyThunderShock(g.transform.position,.8f,.4f,2f);
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Not.Null);
        Object.DestroyImmediate(root);
    }

    [Test] public void FireWeakenAppliesMildHeatShockOnStone(){
        var root=new GameObject("stone_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name="Block_Damage_000";
        g.transform.SetParent(root.transform,false);
        building.BindChunks(new[]{g.transform});
        float before=building.Graph.Nodes[0].strength;
        building.ApplyFireWeaken(g.transform.position,.8f,.4f,2f);
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Not.Null);
        Assert.That(building.Graph.Nodes[0].strength,Is.LessThan(before));
        Object.DestroyImmediate(root);
    }

    [Test] public void SpellRouterFirePathWeakensThenImpacts(){
        var root=new GameObject("router_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i%3,i/3,.0f);
        }
        building.BindFromChildren("router_wall",1);
        int before=building.AliveChunkCount;
        bool any=DestructionSpellRouter.ApplyLabShot(
            building,root.transform.GetChild(2).position,Vector3.back,40f,.7f,"fire");
        Assert.That(any||building.AliveChunkCount<before||root.GetComponent<MaterialWeakenZone>(),Is.True);
        Object.DestroyImmediate(root);
    }

    [Test] public void TelekinesisThrowMovesDynamicDebris(){
        var go=new GameObject("debris");
        var rb=go.AddComponent<Rigidbody>();
        rb.isKinematic=false;
        rb.useGravity=false;
        Assert.That(DestructionMagicExtensions.TryTelekinesisThrow(rb,new Vector3(0,5,0)),Is.True);
        Assert.That(rb.linearVelocity.y,Is.GreaterThan(1f));
        Object.DestroyImmediate(go);
    }

    [Test] public void MaterialForStemMapsWoodGlassIce(){
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("wall_wood_07"),Is.EqualTo("wood"));
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("glass_03"),Is.EqualTo("glass"));
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("curtain_77"),Is.EqualTo("wood"));
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("beam_17"),Is.EqualTo("wood"));
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("roof_19"),Is.EqualTo("wood"));
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("floor_27"),Is.EqualTo("wood"));
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("icepillar_01"),Is.EqualTo("ice"));
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("wall_stone_42"),Is.EqualTo("stone"));
    }

    [Test] public void SpellRouterWindCutUsesDirectionalPath(){
        var root=new GameObject("wind_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        for(int i=0;i<8;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i%4,i/4,0);
        }
        building.BindFromChildren("wind_wall",1);
        int before=building.AliveChunkCount;
        bool any=DestructionSpellRouter.ApplyLabShot(
            building,root.transform.GetChild(2).position,Vector3.forward,55f,.8f,"wind","wind_blade");
        Assert.That(any||building.AliveChunkCount<before,Is.True);
        Object.DestroyImmediate(root);
    }

    [Test] public void SpellRouterRockQuakeHitsFoundations(){
        var root=new GameObject("quake_tower");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        for(int i=0;i<9;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i%3,(i/3)*.9f,0);
        }
        building.BindFromChildren("quake_tower",2);
        int before=building.AliveChunkCount;
        bool any=DestructionSpellRouter.ApplyLabShot(
            building,root.transform.position,Vector3.up,70f,1.2f,"rock","rock_quake");
        Assert.That(any||building.AliveChunkCount<before,Is.True);
        Object.DestroyImmediate(root);
    }

    [Test] public void SpellRouterGravityTeleRipsOrFlings(){
        var root=new GameObject("tele_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i%3,i/3,0);
        }
        building.BindFromChildren("tele_wall",3);
        int before=building.AliveChunkCount;
        bool any=DestructionSpellRouter.ApplyLabShot(
            building,root.transform.GetChild(1).position,Vector3.back,50f,.7f,"gravity","tele_pull");
        Assert.That(any,Is.True,"tele_pull must localize via TryTelekinesisRip or ApplyImpact");
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Object.DestroyImmediate(root);
    }

    [Test] public void SpellRouterChaosLabShotAppliesRattleZone(){
        var root=new GameObject("chaos_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        for(int i=0;i<5;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
        }
        building.BindFromChildren("chaos_wall",2);
        int before=building.AliveChunkCount;
        float strengthBefore=building.Graph.Nodes[1].strength;
        Assert.That(
            DestructionSpellRouter.ApplyLabShot(building,root.transform.GetChild(1).position,Vector3.back,40f,.7f,"chaos","chaos_burst"),
            Is.True);
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Not.Null);
        Assert.That(
            building.AliveChunkCount<before||building.Graph.Nodes[1].strength<strengthBefore,
            Is.True,
            "chaos LabShot must break chunks or rattle bond strength");
        Object.DestroyImmediate(root);
    }
}
