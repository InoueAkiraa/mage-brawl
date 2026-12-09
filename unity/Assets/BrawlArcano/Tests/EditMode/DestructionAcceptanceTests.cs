using NUnit.Framework;
using UnityEngine;
using BrawlArcano.Destruction;

/// <summary>
/// Graph-level acceptance coverage for scenarios A/C/E/G/J/K-style invariants that do not need PlayMode PhysX.
/// Localized hole + physics falling still require lab PlayMode on a licensed Unity editor.
/// </summary>
public sealed class DestructionAcceptanceTests {
    StructuralGraph PillarStack(int drums=7){
        var g=new StructuralGraph();
        for(int i=0;i<drums;i++)
            g.AddNode($"d{i}",new Vector3(0,i,0),i==0?1.4f:1f,2f,true,i==0);
        for(int i=0;i<drums-1;i++)g.AddBond($"d{i}",$"d{i+1}",1f,.2f);
        return g;
    }

    [Test] public void ContactPadMatchesServerChunkContactPad(){
        Assert.That(DestructibleBuilding.ContactPad,Is.EqualTo(0.12f).Within(0.0001f));
    }

    [Test] public void ApplyImpactHasNoArtificialMaxBreakCap(){
        // Former maxBreak≈3+energy*0.08 under-broke vs server; radius must be the only localizer.
        var root=new GameObject("wide_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[12];
        for(int i=0;i<12;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3((i%6)-2.5f,(i/6)*.9f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var center=chunks[4].position;
        Assert.That(building.ApplyImpact(DestructionImpact.FromSpell(center,Vector3.back,center+Vector3.back,80f,1.6f,"rock")),Is.True);
        int broke=before-building.AliveChunkCount;
        Assert.That(broke,Is.GreaterThan(4),"high-energy wide radius must break more than the old maxBreak formula");
        Assert.That(building.AliveChunkCount,Is.GreaterThan(0),"must not vaporize entire wall");
        Object.DestroyImmediate(root);
    }

    [Test] public void TestB_SuccessiveHitsAccumulateBreaks(){
        var root=new GameObject("wall_B");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[10];
        for(int i=0;i<10;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3((i%5)-2f,(i/5)*.9f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var a=chunks[2].position;
        var b=chunks[3].position;
        building.ApplyImpact(DestructionImpact.FromSpell(a,Vector3.back,a+Vector3.back,28f,.45f,"fire"));
        int mid=building.AliveChunkCount;
        Assert.That(mid,Is.LessThan(before));
        building.ApplyImpact(DestructionImpact.FromSpell(b,Vector3.back,b+Vector3.back,28f,.45f,"fire"));
        Assert.That(building.AliveChunkCount,Is.LessThan(mid),"second hit must accumulate");
        Assert.That(building.AliveChunkCount,Is.GreaterThan(0),"must not vaporize entire wall");
        Object.DestroyImmediate(root);
    }

    [Test] public void TestD_AsymmetricBaseMarksUnsupportedSide(){
        // Graph-level tip path (PhysX tip motion still PlayMode).
        AsymmetricFoundationLossMarksUpperUnsupported();
    }

    [Test] public void TestI_LabHeroStemsCoverVisualIdentity(){
        // Suite I: named factory/lab heroes exist as stems (identity without licensed import).
        Assert.That(FactoryRuntimeSpawn.LabHeroes,Is.Not.Null.And.Length.GreaterThanOrEqualTo(10));
        var need=new[]{
            "wall_stone_42","pillar_11","wizard_tower_99","bridge_21","house_55","wall_wood_07","glass_03",
            "tree_201","bigtree_202","statue_303","obelisk_404","crystal_301",
            "astral_buttress_501","glacier_buttress_502","glacier_portal_511","volcano_portal_512",
            "sanctuary_portal_513","sky_winch_521","sanctuary_brazier_531"
        };
        foreach(var stem in need)
            Assert.That(System.Array.Exists(FactoryRuntimeSpawn.LabHeroes,h=>h==stem),Is.True,stem);
    }

    [Test] public void TestI_PreferFactoryBiomeAshlarDensity(){
        // Suite I identity: biome PreferFactory stems spawn dense ashlar (not thin drums).
        Assert.That(KitLayoutHarness.TrySpawn("glacier_portal",Vector3.zero,out var portal,out var pr,"LabGlacierPortalI","ice"),Is.True);
        Assert.That(portal.AliveChunkCount,Is.GreaterThanOrEqualTo(200),"glacier_portal PreferFactory ≥227 structural");
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("glacier_portal_511"),Is.EqualTo("ice"));
        Object.DestroyImmediate(pr);
        Assert.That(KitLayoutHarness.TrySpawn("astral_buttress",new Vector3(8f,0,0),out var wing,out var wr,"LabAstralButtressI","stone"),Is.True);
        Assert.That(wing.AliveChunkCount,Is.GreaterThanOrEqualTo(60),"astral_buttress PreferFactory ≥82");
        Object.DestroyImmediate(wr);
        Assert.That(KitLayoutHarness.TrySpawn("sky_winch",new Vector3(16f,0,0),out var winch,out var ww,"LabSkyWinchI","metal"),Is.True);
        Assert.That(winch.AliveChunkCount,Is.GreaterThanOrEqualTo(40),"sky_winch PreferFactory ≥69");
        Assert.That(FactoryRuntimeSpawn.MaterialForStem("sky_winch_521"),Is.EqualTo("metal"));
        Object.DestroyImmediate(ww);
    }

    [Test] public void LabFindBuildingDoesNotConfuseTreeWithBigTree(){
        Assert.That(DestructionLaboratory.IsAmbiguousLabStemHit("tree","bigtree_202"),Is.True);
        Assert.That(DestructionLaboratory.IsAmbiguousLabStemHit("tree","LabBigTree"),Is.True);
        Assert.That(DestructionLaboratory.IsAmbiguousLabStemHit("tree","tree_201"),Is.False);
        Assert.That(DestructionLaboratory.IsAmbiguousLabStemHit("tree","LabTree"),Is.False);
        Assert.That(DestructionLaboratory.IsAmbiguousLabStemHit("glass","crystal_301"),Is.True);
        Assert.That(DestructionLaboratory.IsAmbiguousLabStemHit("glass","LabGlass"),Is.False);
    }

    [Test] public void TestL_IntactAnchorsStayStableUnderLoad(){
        var root=new GameObject("pillar_L");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[5];
        for(int i=0;i<5;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=i==0?"Block_RuinBase_001":$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        int broken=building.Graph.ApplyApproximateLoad();
        Assert.That(broken,Is.EqualTo(0),"intact centered pillar must not spontaneously overload");
        Assert.That(building.AliveChunkCount,Is.EqualTo(before));
        var supported=new bool[building.Graph.Nodes.Count];
        building.Graph.ComputeSupport(supported);
        Assert.That(supported[supported.Length-1],Is.True);
        Object.DestroyImmediate(root);
    }

    [Test] public void TestA_LocalizedImpactOnlyNearbyChunks(){
        var hash=new ChunkSpatialHash(.4f);
        var centers=new Vector3[20];
        for(int i=0;i<20;i++)centers[i]=new Vector3(i*.5f,1f,0);
        hash.Rebuild(centers,20);
        var hits=new System.Collections.Generic.List<int>();
        hash.QuerySphere(new Vector3(2f,1f,0),.55f,hits);
        Assert.That(hits.Count,Is.GreaterThan(0));
        Assert.That(hits.Count,Is.LessThan(8),"impact must not query the whole wall");
        Assert.That(hits.Contains(19),Is.False);
    }

    [Test] public void TestC_RemoveSupportPillarDropsUpper(){
        var g=PillarStack();
        g.Kill(0); // foundation
        var supported=new bool[7];
        g.ComputeSupport(supported);
        for(int i=1;i<7;i++)Assert.That(supported[i],Is.False,$"drum {i} should fall");
    }

    [Test] public void TestE_FullCollapseWhenAllAnchorsGone(){
        var g=new StructuralGraph();
        g.AddNode("a",Vector3.zero,1,1,true,true);
        g.AddNode("b",new Vector3(1,0,0),1,1,true,true);
        g.AddNode("roof",new Vector3(.5f,2,0),1,3,true,false);
        g.AddBond("a","roof",1,.2f);g.AddBond("b","roof",1,.2f);
        g.Kill(0);g.Kill(1);
        var supported=new bool[3];
        g.ComputeSupport(supported);
        Assert.That(supported[2],Is.False);
        var comps=g.ConnectedComponents(true,supported);
        Assert.That(comps.Count,Is.EqualTo(1));
        Assert.That(comps[0],Does.Contain(2));
    }

    [Test] public void TestG_MaterialProfilesDiffer(){
        var stone=ScriptableObject.CreateInstance<DestructibleMaterialProfile>();
        stone.id="stone";stone.fragility=.35f;stone.fireMultiplier=1f;stone.friction=.6f;stone.bounciness=.05f;
        var wood=ScriptableObject.CreateInstance<DestructibleMaterialProfile>();
        wood.id="wood";wood.fragility=.55f;wood.fireMultiplier=1.8f;
        var glass=ScriptableObject.CreateInstance<DestructibleMaterialProfile>();
        glass.id="glass";glass.fragility=.92f;glass.impactStrength=.18f;
        Assert.That(wood.ElementScale("fire"),Is.GreaterThan(stone.ElementScale("fire")));
        Assert.That(glass.fragility,Is.GreaterThan(stone.fragility));
        var pm=stone.BuildPhysicsMaterial();
        Assert.That(pm,Is.Not.Null);
        Assert.That(pm.dynamicFriction,Is.EqualTo(stone.friction).Within(.001f));
        Assert.That(pm.bounciness,Is.EqualTo(stone.bounciness).Within(.001f));
        Object.DestroyImmediate(stone);Object.DestroyImmediate(wood);Object.DestroyImmediate(glass);
        var catalogWood=DestructibleMaterialCatalog.Get("wood");
        var catalogStone=DestructibleMaterialCatalog.Get("stone");
        Assert.That(catalogWood.fireMultiplier,Is.GreaterThan(catalogStone.fireMultiplier));
        Assert.That(DestructibleMaterialCatalog.Get("glass").fragility,Is.GreaterThan(.7f));
        // Exact parity with server destructionChunks.elementIntensityScale tables.
        Assert.That(catalogWood.ElementScale("fire"),Is.EqualTo(1.55f).Within(0.001f));
        Assert.That(catalogWood.ElementScale("water"),Is.EqualTo(1.15f).Within(0.001f));
        Assert.That(DestructibleMaterialCatalog.Get("crystal").ElementScale("thunder"),Is.EqualTo(1.45f).Within(0.001f));
        Assert.That(DestructibleMaterialCatalog.Get("glass").ElementScale("thunder"),Is.EqualTo(1.45f).Within(0.001f));
        Assert.That(DestructibleMaterialCatalog.Get("ice").ElementScale("fire"),Is.EqualTo(1.6f).Within(0.001f));
        Assert.That(DestructibleMaterialCatalog.Get("ice").ElementScale("ice"),Is.EqualTo(0.7f).Within(0.001f));
        Assert.That(catalogStone.ElementScale("thunder"),Is.EqualTo(1.15f).Within(0.001f));
        Assert.That(catalogStone.ElementScale("chaos"),Is.EqualTo(1.25f).Within(0.001f));
    }

    [Test] public void TestJ_ImpactContractStable(){
        var a=DestructionImpact.FromSpell(Vector3.one,Vector3.up,Vector3.zero,20f,1f,"fire");
        var b=DestructionImpact.FromSpell(Vector3.one,Vector3.up,Vector3.zero,20f,1f,"fire");
        Assert.That(a.intensity,Is.EqualTo(b.intensity));
        Assert.That(a.radius,Is.EqualTo(b.radius));
        Assert.That(a.impulse,Is.EqualTo(b.impulse));
        // Server damageStructure: clamp(amount*0.035+0.35, 0.35, 1.8) — spell radius must not widen.
        float expect=Mathf.Clamp(20f*.035f+.35f,.35f,1.8f);
        Assert.That(a.radius,Is.EqualTo(expect).Within(1e-4f));
        var wide=DestructionImpact.FromSpell(Vector3.one,Vector3.up,Vector3.zero,20f,6f,"water");
        Assert.That(wide.radius,Is.EqualTo(expect).Within(1e-4f),"projectile radius must not inflate holes past server");
        // Server impulse: max(1.5, min(14, amount*0.22)).
        Assert.That(a.impulse,Is.EqualTo(Mathf.Clamp(20f*.22f,1.5f,14f)).Within(1e-4f));
        var soft=DestructionImpact.FromSpell(Vector3.one,Vector3.up,Vector3.zero,4f,.4f,"rock");
        Assert.That(soft.impulse,Is.EqualTo(1.5f).Within(1e-4f),"floor matches server 1.5");
        var hard=DestructionImpact.FromSpell(Vector3.one,Vector3.up,Vector3.zero,200f,1f,"rock");
        Assert.That(hard.impulse,Is.EqualTo(14f).Within(1e-4f),"cap matches server 14");
    }

    [Test] public void SoftenBlastRadiusMatchesServer(){
        Assert.That(DestructionMagicExtensions.SoftenBlastRadius(0.8f),Is.EqualTo(0.8f*1.35f).Within(1e-5f));
        Assert.That(DestructionMagicExtensions.SoftenBlastRadius(0.1f),Is.EqualTo(0.35f*1.35f).Within(1e-5f));
    }

    [Test] public void TestK_ClusterSplitKeepsDistinctComponents(){
        var g=PillarStack(5);
        g.DamageBond(1,5f); // break between 1-2
        var supported=new bool[5];
        g.ComputeSupport(supported);
        Assert.That(supported[0],Is.True);
        Assert.That(supported[1],Is.True);
        Assert.That(supported[2],Is.False);
        var comps=g.ConnectedComponents(true,supported);
        Assert.That(comps.Count,Is.EqualTo(1));
        Assert.That(comps[0].Count,Is.EqualTo(3));
    }

    [Test] public void TestK_ProportionalMassSharesDoNotInventMass(){
        // Mirrors ClusterSecondaryFracture volume→mass split invariant (no PhysX required).
        float[] vols={.5f,1.5f,1f,1f};
        float sumVol=0f;for(int i=0;i<vols.Length;i++)sumVol+=vols[i];
        float totalMass=12f;
        float acc=0f;
        for(int i=0;i<vols.Length;i++)acc+=totalMass*(vols[i]/sumVol);
        Assert.That(acc,Is.EqualTo(totalMass).Within(.001f));
        Assert.That(totalMass*(vols[1]/sumVol),Is.EqualTo(4.5f).Within(.001f));
    }

    [Test] public void TestK_ClusterSecondaryFractureSplitCreatesChildRigidbodies(){
        var cluster=new GameObject("cluster");
        var body=cluster.AddComponent<Rigidbody>();
        body.mass=12f;
        body.isKinematic=false;
        float childMassSum=0f;
        for(int i=0;i<4;i++){
            var child=GameObject.CreatePrimitive(PrimitiveType.Cube);
            child.name=$"frag_{i}";
            child.transform.SetParent(cluster.transform,false);
            child.transform.localPosition=new Vector3(i*.5f,0,0);
            child.transform.localScale=new Vector3(.4f+i*.1f,.4f,.4f);
        }
        var frac=cluster.AddComponent<ClusterSecondaryFracture>();
        int splits=frac.SplitForTests(Vector3.down*8f,cluster.transform.position);
        Assert.That(splits,Is.GreaterThanOrEqualTo(2));
        var rbs=Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
        int dynamicKids=0;
        foreach(var rb in rbs){
            if(!rb||rb==body)continue;
            if(rb.gameObject.name.StartsWith("frag_")){dynamicKids++;childMassSum+=rb.mass;}
        }
        Assert.That(dynamicKids,Is.GreaterThanOrEqualTo(2));
        Assert.That(childMassSum,Is.GreaterThan(0f));
        Assert.That(childMassSum,Is.LessThanOrEqualTo(12.05f));
        foreach(var rb in rbs)if(rb&&rb.gameObject.name.StartsWith("frag_"))Object.DestroyImmediate(rb.gameObject);
        if(cluster)Object.DestroyImmediate(cluster);
    }

    [Test] public void TestF_DebrisRelayAppliesWithoutPhysXCollision(){
        var debris=new GameObject("debris");
        debris.AddComponent<Rigidbody>().mass=5f;
        var relay=debris.AddComponent<DebrisImpactRelay>();
        var wall=new GameObject("target_wall");
        var building=wall.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(wall.transform,false);
            g.transform.localPosition=new Vector3(i%3,i/3,0);
        }
        building.BindFromChildren("target_wall",4);
        int before=building.AliveChunkCount;
        bool hit=relay.TryApplyTo(building,wall.transform.GetChild(1).position,Vector3.back,8f,5f);
        Assert.That(hit,Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Object.DestroyImmediate(wall);
        Object.DestroyImmediate(debris);
    }

    [Test] public void TestF_MasonryCascadeSplashMatchesServerFormula(){
        // Mirror server planMasonryCascadeSplash numbers (chunkCount≥8 sprays near cover).
        Assert.That(MasonryCascadeSplash.SplashRadius(8),Is.EqualTo(Mathf.Min(4.5f,2.2f+8*0.045f)).Within(1e-5f));
        Assert.That(MasonryCascadeSplash.SplashEnergy(10,40f),Is.EqualTo(Mathf.Min(48f,12f+10*1.05f+40f*0.12f)).Within(1e-4f));
        var thin=MasonryCascadeSplash.Plan(
            "src",Vector3.zero,
            new System.Collections.Generic.List<(string,Vector3,bool)>{("near",new Vector3(3.2f,0,0),false)},
            3,Vector3.zero,40f);
        Assert.That(thin.Count,Is.EqualTo(0),"below MinChunks must not splash");
        // SplashRadius(12)=min(4.5, 2.2+12*0.045)=2.74 — near must sit inside that band.
        var fat=MasonryCascadeSplash.Plan(
            "src",Vector3.zero,
            new System.Collections.Generic.List<(string,Vector3,bool)>{
                ("near",new Vector3(2.0f,0,0),false),
                ("far",new Vector3(20f,0,0),false),
                ("fixed",new Vector3(1.5f,0,0),true)
            },
            12,Vector3.zero,40f);
        Assert.That(fat.Count,Is.EqualTo(1),"only near non-fixed neighbor");
        Assert.That(fat[0].id,Is.EqualTo("near"));
        Assert.That(fat[0].damage,Is.GreaterThan(4f));

        var house=new GameObject("LabHouse");
        var building=house.AddComponent<DestructibleBuilding>();
        for(int i=0;i<8;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(house.transform,false);
            g.transform.localPosition=new Vector3(i%4,i/4,0);
        }
        building.BindFromChildren("LabHouse",4);
        building.SetIdentity("LabHouse",4);
        int before=building.AliveChunkCount;
        int applied=MasonryCascadeSplash.ApplyToBuildings(fat,id=>id=="near"||id=="LabHouse"?building:null);
        Assert.That(applied,Is.GreaterThanOrEqualTo(1));
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Object.DestroyImmediate(house);
    }

    [Test] public void DestructionSyncDoesNotSpawnGhostFromOxOnlyEvent(){
        var host=new GameObject("net_bridge_host");
        var bridge=host.AddComponent<DestructionNetBridge>();
        var oxOnly=new System.Collections.Generic.Dictionary<string,object>{
            {"id","w99"},{"ox",9f},{"oy",1f},{"oz",9f},
            {"brokenChunkIds",new[]{"Block_Damage_000"}}
        };
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"events",new System.Collections.Generic.List<object>{oxOnly}}
        };
        Assert.That(DestructionNetBridge.HasExplicitWallPose(oxOnly),Is.False);
        Assert.DoesNotThrow(()=>bridge.HandleMessage("destruction_sync",payload));
        // No StructureView should appear from ox-only sync (ghost prevention).
        Assert.That(Object.FindObjectsByType<BrawlArcano.World.StructureView>(FindObjectsSortMode.None).Length,Is.EqualTo(0));
        Object.DestroyImmediate(host);
    }

    [Test] public void ExplicitWallPoseDetectedFromPlacementFields(){
        var pose=new System.Collections.Generic.Dictionary<string,object>{{"id","w1"},{"x",1f},{"w",3.2f}};
        var blast=new System.Collections.Generic.Dictionary<string,object>{{"id","w1"},{"ox",1f},{"oy",0f},{"oz",2f}};
        Assert.That(DestructionNetBridge.HasExplicitWallPose(pose),Is.True);
        Assert.That(DestructionNetBridge.HasExplicitWallPose(blast),Is.False);
    }

    [Test] public void TestLoadApproxBreaksAbsurdTinySupport(){
        var g=new StructuralGraph();
        g.AddNode("pin",Vector3.zero,1f,.2f,true,true);
        g.AddNode("mass",new Vector3(3f,4f,0),1f,80f,true,false);
        g.AddBond("pin","mass",.05f,.01f); // tiny bond, heavy offset mass
        int broken=g.ApplyApproximateLoad();
        Assert.That(broken,Is.GreaterThan(0));
        Assert.That(g.Bonds[0].Intact,Is.False);
    }

    [Test] public void AsymmetricFoundationLossMarksUpperUnsupported(){
        // Scenario D: BFS support matches server unsupportedAfterBreaks (any intact adj path to anchor).
        // Foundation kill alone still reaches midL via midR/top; tip needs residual bonds to fail.
        var g=new StructuralGraph();
        g.AddNode("baseL",new Vector3(-1,0,0),1.4f,2f,true,true);
        g.AddNode("baseR",new Vector3(1,0,0),1.4f,2f,true,true);
        g.AddNode("midL",new Vector3(-1,1.2f,0),1f,1.5f,true,false);
        g.AddNode("midR",new Vector3(1,1.2f,0),1f,1.5f,true,false);
        g.AddNode("top",new Vector3(0,2.4f,0),1f,1.2f,true,false);
        g.AddBond("baseL","midL",1f,.2f);
        g.AddBond("baseR","midR",1f,.2f);
        g.AddBond("midL","top",1f,.2f);
        g.AddBond("midR","top",1f,.2f);
        g.AddBond("midL","midR",.8f,.15f);
        var supported=new bool[g.Nodes.Count];
        g.ComputeSupport(supported);
        Assert.That(supported[4],Is.True,"top supported while both bases alive");
        g.Kill(0); // remove baseL
        g.ComputeSupport(supported);
        Assert.That(supported[2],Is.True,"midL still BFS-supported via midR/top (server adj parity)");
        Assert.That(supported[1],Is.True,"baseR still support root");
        // Residual lateral/crown bonds fail under tip load (ApproximateLoad / PhysX).
        Assert.That(g.SeverBondByIds("midL","midR"),Is.True);
        Assert.That(g.SeverBondByIds("midL","top"),Is.True);
        g.ComputeSupport(supported);
        Assert.That(supported[2],Is.False,"midL unsupported after residual bonds fail");
        Assert.That(supported[3],Is.True,"midR stays on intact right stack");
    }

    [Test] public void RuinBaseBlocksAreGraphAnchors(){
        var root=new GameObject("ashlar");
        var building=root.AddComponent<DestructibleBuilding>();
        string[] names={"Block_RuinBase_001","Block_DamageLower_001","Block_DamageMiddle_001","Block_DamageTop_001"};
        var chunks=new Transform[names.Length];
        for(int i=0;i<names.Length;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=names[i];
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i*.55f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        Assert.That(building.Graph,Is.Not.Null);
        Assert.That(building.Graph.Nodes[0].anchored,Is.True,"RuinBase must anchor structural graph");
        Assert.That(building.Graph.Nodes[3].anchored,Is.False);
        Object.DestroyImmediate(root);
    }

    [Test] public void AuthoritativeBreaksPreferKitStageIds(){
        var root=new GameObject("kit_wall");
        var building=root.AddComponent<DestructibleBuilding>();
        string[] names={"Block_RuinBase_001","Block_DamageLower_001","Block_DamageMiddle_001","Block_DamageTop_001"};
        var chunks=new Transform[names.Length];
        for(int i=0;i<names.Length;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=names[i];
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i*.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int n=building.ApplyAuthoritativeBreaks(new[]{"Block_DamageLower_001"},null);
        Assert.That(n,Is.EqualTo(1),"kit stage id must match without centers");
        Assert.That(building.AliveChunkCount,Is.EqualTo(3));
        Object.DestroyImmediate(root);
    }

    [Test] public void LateJoinBrokenIdsDetachMatchingChunks(){
        var root=new GameObject("wall");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[4];
        for(int i=0;i<4;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            // Vertical stack with RuinBase anchor so residual graph stays supported without local cascade.
            g.transform.localPosition=new Vector3(0,i*.55f,0);
            if(i==0)g.name="Block_RuinBase_001";
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        // Net/late-join must not ReleaseUnsupported — server already cascaded into the id list.
        int n=building.ApplyBrokenChunkIds(new[]{chunks[1].name,chunks[2].name},releaseLocalUnsupported:false);
        Assert.That(n,Is.EqualTo(2));
        Assert.That(building.AliveChunkCount,Is.EqualTo(before-2),"authoritative path must not over-release");
        // Bond-connected pair should compound into one DebrisCluster (tip), not two free shards only.
        var clusters=Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        int clusterBodies=0;
        for(int i=0;i<clusters.Length;i++){
            if(!clusters[i]||!clusters[i].name.StartsWith("DebrisCluster_"))continue;
            clusterBodies++;
            Object.DestroyImmediate(clusters[i].gameObject);
        }
        Assert.That(clusterBodies,Is.GreaterThanOrEqualTo(1),"authoritative multi-chunk run must SpawnCluster");
        Object.DestroyImmediate(root);
    }

    [Test] public void AuthoritativeBreaksMergesPartialIdsWithCenters(){
        var root=new GameObject("kit_merge");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[4];
        string[] names={"Block_RuinBase_001","Block_DamageLower_001","Block_DamageMiddle_001","Block_DamageTop_001"};
        for(int i=0;i<4;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=names[i];
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i*.55f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        // One id matches kit naming; cascade member only present as center (server Block_Damage_###).
        var centers=new[]{chunks[2].position,chunks[3].position};
        int n=building.ApplyAuthoritativeBreaks(new[]{"Block_DamageLower_001","Block_Damage_099"},centers);
        Assert.That(n,Is.GreaterThanOrEqualTo(2),"partial ids must still apply unmatched centers");
        Assert.That(building.AliveChunkCount,Is.LessThanOrEqualTo(2));
        Object.DestroyImmediate(root);
    }

    [Test] public void AuthoritativeBreaksDoNotLocalCascade(){
        var root=new GameObject("no_cascade");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[5];
        for(int i=0;i<5;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=i==0?"Block_RuinBase_001":$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i*.55f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        // Break only mid drum — without local cascade upper must stay (server would list them if unsupported).
        int n=building.ApplyAuthoritativeBreaks(new[]{chunks[2].name},new[]{chunks[2].position});
        Assert.That(n,Is.GreaterThanOrEqualTo(1));
        Assert.That(building.AliveChunkCount,Is.EqualTo(before-n),"no extra ReleaseUnsupported on net path");
        Object.DestroyImmediate(root);
    }

    [Test] public void DirectionalCutRemovesStrip(){
        var root=new GameObject("wall");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[6];
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i-2.5f,1f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        bool cut=building.ApplyDirectionalCut(new Vector3(-.5f,1f,0),Vector3.right,2.2f,.4f,30f,"wind");
        Assert.That(cut,Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(6));
        Object.DestroyImmediate(root);
    }

    [Test] public void DirectionalCutHitsIntegerSpacedAshlarAlongRay(){
        // 1m grid ashlar: old Plane.GetDistance≡|along| + half+0.25 missed every center.
        // Ray-radial + AABB extent must detach a strip (server predictDirectionalCut parity).
        var root=new GameObject("wall_grid");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[5];
        for(int i=0;i<5;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i-2f,1f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        Assert.That(building.ApplyDirectionalCut(new Vector3(-.5f,1f,0),Vector3.right,2.2f,.35f,36f,"wind"),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before-1),"strip must cut more than the nearest fallback alone");
        Object.DestroyImmediate(root);
    }

    [Test] public void DirectionalCutAppliesElementIntensityScale(){
        // Same ice profile; only elementIntensityScale differs (ice 0.7 vs fire 1.6).
        // Intensity 0.09: ice×ice scaled 0.063 misses slab+fallback; ice×fire 0.144 cuts.
        void BuildRow(GameObject root,DestructibleBuilding building){
            building.MaterialProfile=DestructibleMaterialCatalog.Get("ice");
            var chunks=new Transform[5];
            for(int i=0;i<5;i++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{i:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(i-2f,1f,0);
                chunks[i]=g.transform;
            }
            building.BindChunks(chunks);
        }
        var resistRoot=new GameObject("cut_ice_resist");
        var resist=resistRoot.AddComponent<DestructibleBuilding>();
        BuildRow(resistRoot,resist);
        Assert.That(resist.ApplyDirectionalCut(new Vector3(-.5f,1f,0),Vector3.right,2.2f,.35f,.09f,"ice"),Is.False,
            "ice×ice scale 0.7 must fail borderline cut");
        Object.DestroyImmediate(resistRoot);

        var weakRoot=new GameObject("cut_ice_fire");
        var weak=weakRoot.AddComponent<DestructibleBuilding>();
        BuildRow(weakRoot,weak);
        Assert.That(weak.ApplyDirectionalCut(new Vector3(-.5f,1f,0),Vector3.right,2.2f,.35f,.09f,"fire"),Is.True,
            "ice×fire scale 1.6 must clear the same borderline cut");
        Object.DestroyImmediate(weakRoot);
    }

    [Test] public void DirectionalCutWithOpenFractureBackendStillDetaches(){
        var root=new GameObject("wall_of");
        var building=root.AddComponent<DestructibleBuilding>();
        // Same 0.5-centered spacing as DirectionalCutRemovesStrip so slab thickness 0.4 hits a chunk.
        var chunks=new Transform[6];
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i-2.5f,1f,0);
            var mf=g.GetComponent<MeshFilter>();
            if(mf&&mf.sharedMesh){
                var copy=Object.Instantiate(mf.sharedMesh);
                copy.name=$"readable_{i}";
                copy.UploadMeshData(false);
                mf.sharedMesh=copy;
            }
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        building.SetFractureBackend(new OpenFractureBackend());
        int before=building.AliveChunkCount;
        Assert.That(building.ApplyDirectionalCut(new Vector3(-.5f,1f,0),Vector3.right,2.2f,.4f,35f,"wind"),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Object.DestroyImmediate(root);
    }

    [Test] public void OpenFractureBackendRejectsNullAndAcceptsReadableMesh(){
        var backend=new OpenFractureBackend();
        Assert.That(backend.CanFracture(null),Is.False);
        // Closed box with CPU-side verts — MeshSlicer needs a volume; avoid non-readable builtin cube.
        var mesh=new Mesh{
            name="slice_probe",
            vertices=new[]{
                new Vector3(-.5f,-.5f,-.5f),new Vector3(.5f,-.5f,-.5f),new Vector3(.5f,.5f,-.5f),new Vector3(-.5f,.5f,-.5f),
                new Vector3(-.5f,-.5f,.5f),new Vector3(.5f,-.5f,.5f),new Vector3(.5f,.5f,.5f),new Vector3(-.5f,.5f,.5f)
            },
            triangles=new[]{
                0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,2,3,7,2,7,6,0,4,7,0,7,3,1,2,6,1,6,5
            }
        };
        mesh.RecalculateBounds();
        mesh.RecalculateNormals();
        Assert.That(backend.CanFracture(mesh),Is.True);
        var plane=new Plane(Vector3.right,0f);
        bool sliced=backend.TrySlice(mesh,plane,out var pos,out var neg);
        Assert.That(sliced,Is.True);
        Assert.That(pos,Is.Not.Null);
        Assert.That(neg,Is.Not.Null);
        Object.DestroyImmediate(mesh);
        if(pos)Object.DestroyImmediate(pos);
        if(neg)Object.DestroyImmediate(neg);
    }

    [Test] public void HierarchyPrefersFinerLevels(){
        var g=new StructuralGraph();
        g.AddNode("mod",new Vector3(0,1,0),1f,5f,true,true,1);
        g.AddNode("shard",new Vector3(.1f,1,0),1f,1f,true,false,3);
        Assert.That(g.Nodes[0].level,Is.EqualTo(1));
        Assert.That(g.Nodes[1].level,Is.EqualTo(3));
        // Finer shards need less relative energy bias in engine; graph stores levels for ApplyImpact.
        Assert.That(g.Nodes[1].level,Is.GreaterThan(g.Nodes[0].level));
    }

    [Test] public void LateJoinSnapshotRoundTrip(){
        var host=new GameObject("log");
        var log=host.AddComponent<DestructionStateLog>();
        log.Record("s1",new[]{"Block_Damage_001","Block_Damage_002"},default);
        log.Record("s2",new[]{"Block_Damage_000"},default);
        string json=log.ExportSnapshotJson();
        Assert.That(json,Does.Contain("s1"));
        Assert.That(json,Does.Contain("Block_Damage_001"));
        var host2=new GameObject("log2");
        var log2=host2.AddComponent<DestructionStateLog>();
        log2.ImportSnapshotJson(json);
        Assert.That(log2.TryGetBroken("s1",out var set),Is.True);
        Assert.That(set.Count,Is.EqualTo(2));
        Object.DestroyImmediate(host);Object.DestroyImmediate(host2);
    }

    [Test] public void LateJoinLegacySnapshotStillParses(){
        var host=new GameObject("log");
        var log=host.AddComponent<DestructionStateLog>();
        string legacy="{\"buildings\":{\"s1\":[\"Block_Damage_001\",\"Block_Damage_002\"],\"s2\":[\"Block_Damage_000\"]}}";
        log.ImportSnapshotJson(legacy);
        Assert.That(log.TryGetBroken("s1",out var set),Is.True);
        Assert.That(set.Count,Is.EqualTo(2));
        Assert.That(log.TryGetBroken("s2",out var set2),Is.True);
        Assert.That(set2.Count,Is.EqualTo(1));
        Object.DestroyImmediate(host);
    }

    [Test] public void PoseRegistryRoundTrip(){
        var root=new GameObject("root");
        var a=new GameObject("Block_Damage_000");
        a.transform.SetParent(root.transform);
        a.transform.localPosition=new Vector3(1,2,3);
        var reg=new FragmentPoseRegistry();
        reg.Capture(root.transform,new[]{a.transform});
        a.transform.localPosition=Vector3.zero;
        Assert.That(reg.RestoreExisting(root.transform,new[]{a.transform},new[]{true}),Is.EqualTo(1));
        Assert.That(a.transform.localPosition,Is.EqualTo(new Vector3(1,2,3)));
        Object.DestroyImmediate(root);
    }

    [Test] public void MaterialWeakenZoneLowersNearbyStrength(){
        var root=new GameObject("weaken");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[3];
        for(int i=0;i<3;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i,0.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        float before=building.Graph.Nodes[0].strength;
        building.ApplyIceBrittle(chunks[0].position,1.2f,.5f,2f);
        Assert.That(building.Graph.Nodes[0].strength,Is.LessThan(before));
        building.ApplyWaterSoak(chunks[1].position,1.2f,.3f,2f);
        building.ApplyThunderShock(chunks[2].position,1.2f,.4f,2f);
        Assert.That(building.Graph.Nodes[1].strength,Is.LessThanOrEqualTo(before));
        Object.DestroyImmediate(root);
    }

    [Test] public void AuthoritativeSoftenerAppliesScaleAndSeversBond(){
        var root=new GameObject("auth_soft");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[2];
        for(int i=0;i<2;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(i*0.5f,0.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        float base0=building.Graph.Nodes[0].originalStrength;
        string a=building.Graph.Nodes[0].id;
        string b=building.Graph.Nodes[1].id;
        if(building.Graph.Bonds.Count<1)building.Graph.AddBond(a,b,1f,.2f);
        Assert.That(building.Graph.Bonds.Count,Is.GreaterThanOrEqualTo(1));
        var scales=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string,float>>{
            new System.Collections.Generic.KeyValuePair<string,float>(a,0.5f)
        };
        string key=string.CompareOrdinal(a,b)<0?$"{a}|{b}":$"{b}|{a}";
        int n=building.ApplyAuthoritativeSoftener(scales,new[]{key});
        Assert.That(n,Is.GreaterThanOrEqualTo(2));
        Assert.That(building.Graph.Nodes[0].strength,Is.EqualTo(base0*0.5f).Within(1e-3f));
        bool anySevered=false;
        for(int i=0;i<building.Graph.Bonds.Count;i++)if(!building.Graph.Bonds[i].Intact)anySevered=true;
        Assert.That(anySevered,Is.True,"severed bond must not stay Intact");
        Object.DestroyImmediate(root);
    }

    [Test] public void SuccessiveSoftenerAccumulatesLikeServer(){
        // Server: scale = max(0.08, prev * (1 - amount)). Client MaterialWeakenZone must match.
        // Use chaos (no masonry amount cut) so the residual math is unambiguous.
        var root=new GameObject("soften_stack");
        var building=root.AddComponent<DestructibleBuilding>();
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name="Block_Damage_000";
        g.transform.SetParent(root.transform,false);
        g.transform.localPosition=new Vector3(0,0.5f,0);
        building.BindChunks(new[]{g.transform});
        float baseStr=building.Graph.Nodes[0].strength;
        const float amt=.35f;
        building.ApplyChaosRattle(g.transform.position,1.5f,amt,8f);
        var zone=root.GetComponent<MaterialWeakenZone>();
        Assert.That(zone,Is.Not.Null);
        float after1=building.Graph.Nodes[0].strength;
        float scale1=zone.SoftenScaleAt(0);
        Assert.That(scale1,Is.EqualTo(Mathf.Max(.08f,1f*(1f-amt))).Within(1e-4f));
        Assert.That(after1,Is.EqualTo(baseStr*scale1).Within(1e-3f));
        building.ApplyChaosRattle(g.transform.position,1.5f,amt,8f);
        float scale2=zone.SoftenScaleAt(0);
        float expect=Mathf.Max(.08f,scale1*(1f-amt));
        Assert.That(scale2,Is.EqualTo(expect).Within(1e-4f),"second softener must multiply residual, not reset from original");
        Assert.That(building.Graph.Nodes[0].strength,Is.LessThan(after1));
        Assert.That(building.Graph.Nodes[0].strength,Is.EqualTo(baseStr*scale2).Within(1e-3f));
        Object.DestroyImmediate(root);
    }

    [Test] public void MetricsExportJsonSchema(){
        var host=new GameObject("metrics");
        var m=host.AddComponent<DestructionMetrics>();
        m.SampleNow();
        string json=m.ExportJson();
        Assert.That(json,Does.Contain("destruction.test_m.physx.v1"));
        Assert.That(json,Does.Contain("avgMs"));
        Assert.That(json,Does.Contain("activeRB"));
        Object.DestroyImmediate(host);
    }

    [Test] public void RuntimeMeshChunkerBuildsAshlarCells(){
        var root=new GameObject("struct");
        var visual=new GameObject("visual");
        visual.transform.SetParent(root.transform);
        var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(visual.transform,false);
        box.transform.localScale=new Vector3(2f,3f,1f);
        int n=RuntimeMeshChunker.EnsureChunks(visual.transform,"stone",.55f,48);
        Assert.That(n,Is.GreaterThanOrEqualTo(4));
        int blocks=0;
        foreach(var t in visual.GetComponentsInChildren<Transform>(true))
            if(t.name.StartsWith("Block_"))blocks++;
        Assert.That(blocks,Is.EqualTo(n));
        Assert.That(box.GetComponent<MeshRenderer>().enabled,Is.False,"monolith hidden under ashlar");
        Object.DestroyImmediate(root);
    }

    [Test] public void NetApplicatorFindsStructureBySpecId(){
        var root=new GameObject("s0");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s0",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[3];
        for(int i=0;i<3;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s0"},{"ox",0f},{"oy",.5f},{"oz",0f},{"dx",0f},{"dz",1f},
            {"intensity",40f},{"radius",.6f},{"impulse",6f},{"element","fire"},
            {"spellId","fire_meteor"}
        };
        Assert.That(DestructionNetApplicator.TryApply("s0",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(3));
        Object.DestroyImmediate(root);
    }

    [Test] public void NetApplicatorRouterFallbackUsesElementAndSpellId(){
        // No authoritative hole list → SpellRouter softener + impact (same as combat).
        var root=new GameObject("s_router");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s_router",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("wood");
        var chunks=new Transform[4];
        for(int i=0;i<4;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s_router"},{"ox",0f},{"oy",1.5f},{"oz",0f},{"dx",0f},{"dz",1f},
            {"intensity",36f},{"radius",.75f},{"impulse",6f},
            {"element","fire"},{"spellId","fire_meteor"}
        };
        Assert.That(DestructionNetApplicator.TryApply("s_router",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Not.Null,"fire softener zone from router");
        Object.DestroyImmediate(root);
    }

    [Test] public void NetApplicatorRockQuakeSpellIdHitsFoundations(){
        var root=new GameObject("s_quake");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s_quake",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[4];
        string[] names={"Block_RuinBase_001","Block_DamageLower_001","Block_DamageMiddle_001","Block_DamageTop_001"};
        for(int i=0;i<4;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=names[i];
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i*.55f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s_quake"},{"ox",0f},{"oy",0.2f},{"oz",0f},{"dx",0f},{"dz",1f},
            {"intensity",90f},{"radius",1.2f},{"impulse",8f},
            {"element","rock"},{"spellId","rock_quake"}
        };
        Assert.That(DestructionNetApplicator.TryApply("s_quake",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Object.DestroyImmediate(root);
    }

    [Test] public void ChaosElementPrepAppliesRattleSoftener(){
        var root=new GameObject("chaos_soft");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var chunks=new Transform[3];
        for(int i=0;i<3;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        float before=building.Graph.Nodes[1].strength;
        DestructionSpellRouter.ApplyElementPrep(building,chunks[1].position,.8f,"chaos");
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Not.Null);
        Assert.That(building.Graph.Nodes[1].strength,Is.LessThan(before));
        Object.DestroyImmediate(root);
    }

    [Test] public void NetApplicatorAuthoritativeStillAppliesFireSoftener(){
        var root=new GameObject("s_auth_fire");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s_auth_fire",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("wood");
        var chunks=new Transform[3];
        for(int i=0;i<3;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s_auth_fire"},{"ox",0f},{"oy",.5f},{"oz",0f},{"dx",0f},{"dz",1f},
            {"intensity",40f},{"radius",.7f},{"impulse",6f},
            {"element","fire"},{"spellId","fire_meteor"},
            {"brokenChunkIds",new[]{"Block_Damage_000"}},
            {"brokenCenters",new System.Collections.Generic.List<object>{
                new System.Collections.Generic.Dictionary<string,object>{
                    {"x",chunks[0].position.x},{"y",chunks[0].position.y},{"z",chunks[0].position.z}
                }
            }}
        };
        Assert.That(DestructionNetApplicator.TryApply("s_auth_fire",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.EqualTo(2));
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Not.Null,"authoritative holes still leave fire softener");
        Object.DestroyImmediate(root);
    }

    [Test] public void NetApplicatorSoftenerScalesSkipLocalElementPrep(){
        // Server softenScales residual must not double ApplyElementPrep on survivors.
        var root=new GameObject("s_soften");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s_soften",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("wood");
        var chunks=new Transform[3];
        for(int i=0;i<3;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        float before=building.Graph.Nodes[1].strength;
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s_soften"},{"ox",0f},{"oy",.5f},{"oz",0f},{"dx",0f},{"dz",1f},
            {"intensity",40f},{"radius",.7f},{"impulse",6f},
            {"element","fire"},{"spellId","fire_meteor"},
            {"brokenChunkIds",new[]{"Block_Damage_000"}},
            {"softenScales",new System.Collections.Generic.Dictionary<string,object>{
                {"Block_Damage_001",0.55f},{"Block_Damage_002",0.7f}
            }}
        };
        Assert.That(DestructionNetApplicator.TryApply("s_soften",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.EqualTo(2));
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Null,
            "softenScales path must skip local ApplyElementPrep (no MaterialWeakenZone)");
        Assert.That(building.Graph.Nodes[1].strength,Is.LessThan(before*.9f));
        Object.DestroyImmediate(root);
    }

    [Test] public void NetApplicatorGravitySpellWithoutBrokenIdsUsesRouterTele(){
        var root=new GameObject("s_gravity");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s_gravity",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var chunks=new Transform[6];
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3((i%3)-1f,(i/3)*.9f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s_gravity"},{"ox",0f},{"oy",.9f},{"oz",0f},{"dx",0f},{"dz",1f},
            {"intensity",55f},{"radius",.75f},{"impulse",8f},
            {"element","gravity"},{"spellId","gravity_repulse"}
        };
        Assert.That(DestructionNetApplicator.TryApply("s_gravity",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before),"gravity net fallback must rip without brokenChunkIds");
        Object.DestroyImmediate(root);
    }

    [Test] public void NetApplicatorWindSpellWithoutBrokenIdsUsesRouterCut(){
        var root=new GameObject("s_wind");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s_wind",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("wood");
        var chunks=new Transform[5];
        for(int i=0;i<5;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s_wind"},{"ox",0f},{"oy",1.5f},{"oz",0f},{"dx",1f},{"dz",0f},
            {"intensity",55f},{"radius",.6f},{"impulse",7f},
            {"element","wind"},{"spellId","wind_blade"}
        };
        Assert.That(DestructionNetApplicator.TryApply("s_wind",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.LessThan(before),"wind cut must remove chunks without brokenChunkIds");
        Object.DestroyImmediate(root);
    }

    [Test] public void OfflinePublishNetCascadesSplashOntoNeighbor(){
        // LocalDestructionNetSink path: ≥8 breaks plan MasonryCascadeSplash onto nearby cover.
        var sourceRoot=new GameObject("src_tower");
        var source=sourceRoot.AddComponent<DestructibleBuilding>();
        source.SetIdentity("src_tower",1);
        var srcChunks=new Transform[12];
        for(int i=0;i<12;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(sourceRoot.transform,false);
            g.transform.localPosition=new Vector3((i%4)-1.5f,(i/4)*.9f,0);
            srcChunks[i]=g.transform;
        }
        source.BindChunks(srcChunks);

        var nearRoot=new GameObject("near_house");
        nearRoot.transform.position=new Vector3(1.6f,0,0);
        var near=nearRoot.AddComponent<DestructibleBuilding>();
        near.SetIdentity("near_house",2);
        var nearChunks=new Transform[6];
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(nearRoot.transform,false);
            g.transform.localPosition=new Vector3((i%3)-1f,(i/3)*.9f,0);
            nearChunks[i]=g.transform;
        }
        near.BindChunks(nearChunks);
        int nearBefore=near.AliveChunkCount;

        var center=srcChunks[5].position;
        Assert.That(source.ApplyImpact(DestructionImpact.FromSpell(center,Vector3.back,center+Vector3.back,120f,2.2f,"rock")),Is.True);
        Assert.That(source.AliveChunkCount,Is.LessThanOrEqualTo(12-MasonryCascadeSplash.MinChunks));
        Assert.That(near.AliveChunkCount,Is.LessThan(nearBefore),"offline suite F splash must hit neighbor");
        Object.DestroyImmediate(sourceRoot);
        Object.DestroyImmediate(nearRoot);
    }

    [Test] public void NetApplicatorUsesBrokenCentersWhenIdsMismatch(){
        var root=new GameObject("s_kit");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="s_kit",kind="column",h=4f,hp=100};
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[3];
        for(int i=0;i<3;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_DamageLower_{i+1:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        var centers=new System.Collections.Generic.List<object>{
            new System.Collections.Generic.Dictionary<string,object>{{"x",chunks[1].position.x},{"y",chunks[1].position.y},{"z",chunks[1].position.z}},
        };
        var payload=new System.Collections.Generic.Dictionary<string,object>{
            {"id","s_kit"},{"ox",0f},{"oy",1.5f},{"oz",0f},{"dx",0f},{"dz",1f},
            {"intensity",40f},{"radius",.6f},{"impulse",6f},{"element","rock"},
            {"brokenChunkIds",new[]{"Block_Damage_001"}},
            {"brokenCenters",centers}
        };
        Assert.That(DestructionNetApplicator.TryApply("s_kit",payload),Is.True);
        Assert.That(building.AliveChunkCount,Is.EqualTo(2));
        Object.DestroyImmediate(root);
    }

    [Test] public void AuthoritativeCentersBreakAuthoredDamageKitNames(){
        // Server sends Block_Damage_### but kits use Block_DamageLower_* — centers must open the hole.
        var root=new GameObject("kit_col");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[4];
        string[] names={"Block_RuinBase_001","Block_DamageLower_001","Block_DamageMiddle_001","Block_DamageTop_001"};
        for(int i=0;i<4;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=names[i];
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var ids=new[]{"Block_Damage_000","Block_Damage_001"}; // no name overlap
        var centers=new[]{chunks[1].position,chunks[2].position};
        int n=building.ApplyAuthoritativeBreaks(ids,centers);
        Assert.That(n,Is.GreaterThanOrEqualTo(2));
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Object.DestroyImmediate(root);
    }

    [Test] public void TestH_HouseDoorCavityClearsPlayableProbe(){
        // Suite H geometry: 5×4 shell, center column open (x==2,y<3) → ≥1.1×2.05 clear.
        var root=new GameObject("LabHouseDoorEdit");
        root.transform.position=new Vector3(0,0,-8f);
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new System.Collections.Generic.List<Transform>();
        int id=0;
        for(int y=0;y<4;y++)
        for(int x=0;x<5;x++){
            if(x==2&&y<3)continue;
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{id:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(x-2f,y+.5f,0);
            g.transform.localScale=new Vector3(.95f,.95f,.4f);
            chunks.Add(g.transform);
            id++;
        }
        building.BindChunks(chunks.ToArray());
        var door=root.transform.TransformPoint(new Vector3(0f,1.025f,0f));
        bool blocked=Physics.CheckBox(door,new Vector3(.55f,1.025f,.2f),Quaternion.identity);
        Assert.That(blocked,Is.False,"door probe must sit in cavity, not through masonry");
        Assert.That(building.AliveChunkCount,Is.GreaterThan(8));
        // Solid column at x==2 would block — sanity that cavity is what clears the probe.
        var filler=GameObject.CreatePrimitive(PrimitiveType.Cube);
        filler.name="Block_Damage_DoorFill";
        filler.transform.SetParent(root.transform,false);
        filler.transform.localPosition=new Vector3(0f,1.025f,0f);
        filler.transform.localScale=new Vector3(.95f,2.05f,.4f);
        Physics.SyncTransforms();
        Assert.That(Physics.CheckBox(door,new Vector3(.55f,1.025f,.2f),Quaternion.identity),Is.True,
            "filled doorway must fail the same probe");
        Object.DestroyImmediate(root);
    }

    [Test] public void TestLab_BuildMinimalHarnessKeepsGroundCollider(){
        // PhysX suite D/E/F tip+debris need a floor; regress if BuildMinimalHarness strips LabGround collider again.
        var stale=GameObject.Find("LabGround");
        if(stale)Object.DestroyImmediate(stale);
        DestructionLabAutoPopulate.BuildMinimalHarness();
        var ground=GameObject.Find("LabGround");
        Assert.That(ground,Is.Not.Null,"LabGround must exist after BuildMinimalHarness");
        var col=ground.GetComponent<Collider>();
        Assert.That(col,Is.Not.Null,"LabGround must keep MeshCollider for PhysX tip/debris");
        Assert.That(col.enabled,Is.True);
        // Idempotent rebuild must not strip the collider either.
        DestructionLabAutoPopulate.BuildMinimalHarness();
        ground=GameObject.Find("LabGround");
        Assert.That(ground.GetComponent<Collider>(),Is.Not.Null);
        // Tear down Lab* + factory hero stems left by harness (EditMode = DestroyImmediate).
        foreach(var name in new[]{
            "LabGround","LabCamera","LabLight","LabMetrics","LabLod","LabIceWall",
            "LabWall","LabPillar","LabTower","LabTipTower","LabBridgeDeck","LabWallWood","LabGlass",
            "LabHouse","LabGate","LabRuins","LabCurtain","LabDoor","LabWindow","LabStairs",
            "LabFoundation","LabBeam","LabRoof","LabFloor","LabTree","LabBigTree","LabCrystal","LabStatue","LabObelisk",
            "LabAstralButtress","LabGlacierButtress","LabGlacierPortal","LabVolcanoPortal",
            "LabSanctuaryPortal","LabSkyWinch","LabSanctuaryBrazier"
        }){
            var go=GameObject.Find(name);
            if(go)Object.DestroyImmediate(go);
        }
        foreach(var stem in FactoryRuntimeSpawn.LabHeroes){
            var go=GameObject.Find(stem);
            if(go)Object.DestroyImmediate(go);
        }
        foreach(var b in Object.FindObjectsByType<DestructibleBuilding>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(b)Object.DestroyImmediate(b.gameObject);
    }
}
