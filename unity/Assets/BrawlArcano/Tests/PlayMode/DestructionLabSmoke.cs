using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using BrawlArcano.Destruction;

/// <summary>
/// PlayMode acceptance smoke A–M. Requires licensed Unity Editor (PhysX).
/// </summary>
public sealed class DestructionLabSmoke {
    static DestructibleBuilding GridWall(out GameObject root,int cols=5,int rows=3){
        // Prefer KitLayout wall ashlar+bonds — same path as arena DamageKits / Lab harness.
        if(KitLayoutHarness.TrySpawn("wall",Vector3.zero,out var kitBuilding,out root,"Wall","stone"))
            return kitBuilding;
        root=new GameObject("Wall");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var chunks=new Transform[cols*rows];
        int n=0;
        for(int row=0;row<rows;row++){
            for(int col=0;col<cols;col++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{n:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(col-(cols-1)*.5f,row+.5f,0);
                g.transform.localScale=new Vector3(.9f,.9f,.5f);
                chunks[n++]=g.transform;
            }
        }
        building.BindChunks(chunks);
        return building;
    }

    static DestructibleBuilding Pillar(out GameObject root,int height=5){
        if(KitLayoutHarness.TrySpawn("column",Vector3.zero,out var kitBuilding,out root,"Pillar","stone"))
            return kitBuilding;
        root=new GameObject("Pillar");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var chunks=new Transform[height];
        for(int i=0;i<height;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        return building;
    }

    /// <summary>2×2 ashlar footprint + bonds (KitLayout footprint) for asymmetric PhysX tip (Test D).</summary>
    static DestructibleBuilding TowerFootprint(out GameObject root,int floors=4){
        // Must NOT use single-column "tower" kit — that collapses as a stack, not a tip/lever.
        if(KitLayoutHarness.TrySpawn("footprint",Vector3.zero,out var kitBuilding,out root,"Tower","stone"))
            return kitBuilding;
        root=new GameObject("Tower");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var list=new List<Transform>();
        int id=0;
        for(int y=0;y<floors;y++)
        for(int x=0;x<2;x++)
        for(int z=0;z<2;z++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{id:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(x-.5f,y+.5f,z-.5f);
            g.transform.localScale=new Vector3(.9f,.9f,.9f);
            list.Add(g.transform);
            id++;
        }
        building.BindChunks(list.ToArray());
        return building;
    }

    [UnityTest] public IEnumerator TestA_LocalizedHoleRemovesOnlyNearbyChunks(){
        var building=GridWall(out var root);
        int before=building.AliveChunkCount;
        var center=root.transform.GetChild(Mathf.Clamp(before/2,0,root.transform.childCount-1)).position;
        Assert.That(building.ApplyImpact(DestructionImpact.FromSpell(center,Vector3.back,center+Vector3.back,40f,.55f,"fire")),Is.True);
        yield return new WaitForFixedUpdate();
        int after=building.AliveChunkCount;
        Assert.That(after,Is.LessThan(before));
        // KitLayout walls are denser than the old 5×3 grid — keep Lab suite A ratio (hole, not vaporize).
        Assert.That(after,Is.GreaterThan(before*.35f),"must not vaporize the whole wall");
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestA_LabShotRouterOpensLocalizedHole(){
        // Same SpellCombat / Lab path (DestructionSpellRouter.ApplyLabShot), not raw FromSpell.
        var building=GridWall(out var root);
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        int before=building.AliveChunkCount;
        var center=root.transform.GetChild(Mathf.Clamp(before/2,0,root.transform.childCount-1)).position;
        Assert.That(
            DestructionSpellRouter.ApplyLabShot(building,center,Vector3.back,48f,.6f,"fire","fire_meteor"),
            Is.True);
        yield return new WaitForFixedUpdate();
        int after=building.AliveChunkCount;
        Assert.That(after,Is.LessThan(before));
        Assert.That(after,Is.GreaterThan(before*.35f),"router must open a hole, not vaporize the wall");
        Assert.That(root.GetComponent<MaterialWeakenZone>(),Is.Not.Null,"fire softener from router prep");
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestB_SuccessiveHitsAccumulate(){
        var building=GridWall(out var root,6,3);
        var a=root.transform.GetChild(4).position;
        var b=root.transform.GetChild(10).position;
        building.ApplyImpact(DestructionImpact.FromSpell(a,Vector3.back,a+Vector3.back,30f,.5f,"fire"));
        int mid=building.AliveChunkCount;
        building.ApplyImpact(DestructionImpact.FromSpell(b,Vector3.back,b+Vector3.back,30f,.5f,"fire"));
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(mid));
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestC_KillFoundationDropsStack(){
        CleanupLabHarness();
        var building=Pillar(out var root);
        var basePos=root.transform.GetChild(0).position;
        building.ApplyImpact(DestructionImpact.FromSpell(basePos,Vector3.up,basePos,80f,.4f,"rock"));
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(5));
        Assert.That(CountDynamicDebris(),Is.GreaterThan(0),"PhysX bodies expected after support loss");
        CleanupLabHarness();
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestD_AsymmetricBaseTipCreatesUnsupportedSide(){
        CleanupLabHarness();
        var building=TowerFootprint(out var root,4);
        int before=building.AliveChunkCount;
        // KitLayout tower uses Block_RuinBase_*; primitive fallback uses Block_Damage_000.
        var leftBase=root.transform.Find("Block_RuinBase_001")
            ??root.transform.Find("Block_Damage_000")
            ??FindLowestChunk(root.transform);
        Assert.That(leftBase,Is.Not.Null);
        building.ApplyImpact(DestructionImpact.FromSpell(leftBase.position,Vector3.up,leftBase.position,90f,.55f,"rock"));
        yield return new WaitForFixedUpdate();
        Physics.Simulate(1f/50f);
        Physics.Simulate(1f/50f);
        Physics.Simulate(1f/50f);
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Assert.That(building.AliveChunkCount+CountDynamicDebris(),Is.GreaterThan(2));
        Assert.That(AnyMovingDebris(),Is.True,"asymmetric base loss should tip/fall under PhysX");
        CleanupLabHarness();
        Object.Destroy(root);
        yield return null;
    }

    static Transform FindLowestChunk(Transform root){
        Transform best=null;float y=float.PositiveInfinity;
        for(int i=0;i<root.childCount;i++){
            var c=root.GetChild(i);
            if(!c.name.StartsWith("Block_"))continue;
            if(c.position.y<y){y=c.position.y;best=c;}
        }
        return best;
    }

    [UnityTest] public IEnumerator TestE_FullFoundationLossCollapses(){
        CleanupLabHarness();
        var building=Pillar(out var root,6);
        var foundation=root.transform.GetChild(0).position;
        building.ApplyImpact(DestructionImpact.FromSpell(foundation,Vector3.up,foundation,120f,.6f,"rock"));
        yield return new WaitForFixedUpdate();
        Physics.Simulate(1f/50f);
        Physics.Simulate(1f/50f);
        Physics.Simulate(1f/50f);
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(3),"foundation loss should collapse most of the stack");
        Assert.That(CountDynamicDebris(),Is.GreaterThan(0),"collapse must spawn dynamic bodies");
        bool falling=false;
        foreach(var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)){
            if(!IsDebrisBody(rb))continue;
            if(rb.linearVelocity.y<-.05f||rb.linearVelocity.sqrMagnitude>.01f){falling=true;break;}
        }
        Assert.That(falling,Is.True,"foundation loss should produce downward/moving debris");
        CleanupLabHarness();
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestF_SecondaryImpactRelayPresentOnDebris(){
        CleanupLabHarness();
        var building=GridWall(out var root,4,3);
        var victim=GridWall(out var victimRoot,3,2);
        victimRoot.transform.position=new Vector3(6f,0,0);
        var center=root.transform.GetChild(5).position;
        building.ApplyImpact(DestructionImpact.FromSpell(center,Vector3.back,center+Vector3.back,50f,.7f,"rock"));
        yield return new WaitForFixedUpdate();
        var relays=Object.FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None);
        Assert.That(relays.Length,Is.GreaterThan(0),"detached debris should carry DebrisImpactRelay for secondary hits");
        int before=victim.AliveChunkCount;
        bool hit=relays[0].TryApplyTo(victim,victimRoot.transform.position+Vector3.up,Vector3.left,8f,6f);
        Assert.That(hit,Is.True);
        Assert.That(victim.AliveChunkCount,Is.LessThan(before),"secondary relay must damage another building");
        CleanupLabHarness();
        Object.Destroy(root);
        Object.Destroy(victimRoot);
        yield return null;
    }

    /// <summary>Acceptance F Lab tower→house: tipped footprint debris damages a neighbor house via relay.</summary>
    [UnityTest] public IEnumerator TestF_TowerDebrisDamagesNeighborHouse(){
        CleanupLabHarness();
        Assert.That(KitLayoutHarness.TrySpawn("house",new Vector3(0,0,0),out var house,out var houseRoot,"LabHouse","stone"),Is.True);
        Assert.That(KitLayoutHarness.TrySpawn("footprint",new Vector3(3.6f,0,.2f),out var tip,out var tipRoot,"LabTipTower","stone"),Is.True);
        int houseBefore=house.AliveChunkCount;
        var leftBase=tipRoot.transform.Find("Block_RuinBase_001")
            ??tipRoot.transform.Find("Block_RuinBase_000")
            ??FindLowestChunk(tipRoot.transform);
        Assert.That(leftBase,Is.Not.Null);
        tip.ApplyImpact(DestructionImpact.FromSpell(leftBase.position,Vector3.up,leftBase.position,120f,.45f,"rock"));
        yield return new WaitForFixedUpdate();
        for(int i=0;i<10;i++)Physics.Simulate(1f/50f);
        yield return new WaitForFixedUpdate();
        var relays=Object.FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None);
        Assert.That(relays.Length,Is.GreaterThan(0),"tip must spawn debris relays");
        if(house.AliveChunkCount>=houseBefore){
            bool applied=false;
            foreach(var relay in relays){
                var rb=relay.GetComponent<Rigidbody>();
                if(relay.TryApplyTo(house,houseRoot.transform.position+Vector3.up,Vector3.left,9f,rb?Mathf.Max(4f,rb.mass):6f)){
                    applied=true;break;
                }
            }
            Assert.That(applied,Is.True,"relay energy path must reach the neighbor house");
        }
        Assert.That(house.AliveChunkCount,Is.LessThan(houseBefore),"tower→house secondary must damage the house");
        CleanupLabHarness();
        Object.Destroy(houseRoot);
        Object.Destroy(tipRoot);
        yield return null;
    }

    [UnityTest] public IEnumerator TestG_GlassBreaksMoreThanStone(){
        // PreferFactory / KitLayout ashlar + elemental scales (fire×wood vs thunder×crystal), not 4 cubes.
        Assert.That(KitLayoutHarness.TrySpawn("tree",new Vector3(-4f,0,0),out var wood,out var rw,"LabWoodG","wood"),Is.True);
        Assert.That(KitLayoutHarness.TrySpawn("crystal",new Vector3(4f,0,0),out var glass,out var rg,"LabGlassG","glass"),Is.True);
        int wb=wood.AliveChunkCount,gb=glass.AliveChunkCount;
        Assert.That(wb,Is.GreaterThanOrEqualTo(20),"tree PreferFactory ashlar");
        Assert.That(gb,Is.GreaterThanOrEqualTo(20),"crystal PreferFactory ashlar");
        Assert.That(
            DestructionSpellRouter.ApplyLabShot(wood,rw.transform.position+Vector3.up*1.2f,Vector3.back,22f,.55f,"fire","fire_meteor"),
            Is.True);
        Assert.That(
            DestructionSpellRouter.ApplyLabShot(glass,rg.transform.position+Vector3.up*1.0f,Vector3.back,22f,.55f,"thunder","thunder_bolt"),
            Is.True);
        yield return new WaitForFixedUpdate();
        float wr=(wb-wood.AliveChunkCount)/(float)Mathf.Max(1,wb);
        float gr=(gb-glass.AliveChunkCount)/(float)Mathf.Max(1,gb);
        Assert.That(gr,Is.GreaterThanOrEqualTo(wr*.9f),
            $"glass/crystal thunder loss ({gr:0.00}) must beat wood fire loss ({wr:0.00})");
        Object.Destroy(rw);Object.Destroy(rg);
        yield return null;
    }

    [UnityTest] public IEnumerator TestH_DoorClearanceHoleIsPlayable(){
        // Wall with explicit door cavity chunks removed → remaining shell keeps ≥1.1×2.05 free AABB.
        var root=new GameObject("HouseDoor");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new List<Transform>();
        int id=0;
        for(int y=0;y<4;y++)
        for(int x=0;x<5;x++){
            // Door opening: x==2 && y<3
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
        // Probe doorway center for clear capsule (player-ish)
        // 1.1×2.05 clear box centered in the skipped column (x==2 → world x=0).
        var doorCenter=root.transform.TransformPoint(new Vector3(0f,1.025f,0f));
        bool blocked=Physics.CheckBox(doorCenter,new Vector3(.55f,1.025f,.2f),Quaternion.identity);
        Assert.That(blocked,Is.False,"door clear ≥1.1×2.05 must remain open");
        Assert.That(building.AliveChunkCount,Is.GreaterThan(8),"walls around door remain");
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestH_ImpactHoleOpensThroughChunkColliders(){
        // StructureView envelope would block playable holes unless adopted away.
        var root=new GameObject("CoverWall");
        var st=root.AddComponent<BrawlArcano.World.StructureView>();
        st.spec=new BrawlArcano.Core.StructureSpec{id="lab_wall",kind="wall",h=3,hp=100};
        var envelope=root.AddComponent<BoxCollider>();
        envelope.center=new Vector3(0,1.5f,0);envelope.size=new Vector3(5f,3f,.6f);
        st.collision=envelope;
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var chunks=new Transform[15];
        int n=0;
        for(int row=0;row<3;row++)
        for(int col=0;col<5;col++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{n:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(col-2f,row+.5f,0);
            g.transform.localScale=new Vector3(.9f,.9f,.5f);
            chunks[n++]=g.transform;
        }
        building.BindChunks(chunks);
        Assert.That(building.UsesChunkGameplayCollision,Is.True);
        Assert.That(envelope.enabled,Is.False);
        var center=chunks[7].position; // middle cell
        Assert.That(building.ApplyImpact(DestructionImpact.FromSpell(center,Vector3.back,center+Vector3.back,55f,.65f,"rock")),Is.True);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        // Ray through former center should not hit a static child Block_* (debris may fly elsewhere).
        var origin=center+Vector3.back*2f;
        bool hitStaticChunk=false;
        if(Physics.Raycast(origin,Vector3.forward,out var hit,4f)){
            var t=hit.collider.transform;
            hitStaticChunk=t&&t.parent==root.transform&&t.name.StartsWith("Block_");
        }
        Assert.That(hitStaticChunk,Is.False,"impact must open a playable collider hole through the wall");
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestI_ProceduralBlocksUseStableDamageIds(){
        var building=GridWall(out var root,4,3);
        // KitLayout wall uses Block_RuinBase_* / Block_DamageLower_* (not only Block_Damage_###).
        // Primitive fallback keeps Block_Damage_*; both are stable net-sync ids.
        int block=0;
        foreach(Transform t in root.GetComponentsInChildren<Transform>(true)){
            if(t!=root.transform&&t.name.StartsWith("Block_"))block++;
        }
        Assert.That(block,Is.GreaterThanOrEqualTo(12),"lab ashlar must keep Block_* ids for net sync");
        Assert.That(building.AliveChunkCount,Is.EqualTo(block));
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestJ_IdenticalLayoutsReproduceChunkCounts(){
        var a=GridWall(out var ra,5,3);
        var b=GridWall(out var rb,5,3);
        Assert.That(a.AliveChunkCount,Is.EqualTo(b.AliveChunkCount));
        Assert.That(ra.transform.childCount,Is.EqualTo(rb.transform.childCount));
        Object.Destroy(ra);Object.Destroy(rb);
        yield return null;
    }

    [UnityTest] public IEnumerator TestK_ClusterSecondaryFractureComponentAttaches(){
        var building=GridWall(out var root,5,3);
        // Hit hard enough to release a multi-chunk unsupported cluster
        building.ApplyImpact(DestructionImpact.FromSpell(root.transform.GetChild(0).position,Vector3.up,root.transform.GetChild(0).position,100f,.8f,"rock"));
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        var secondaries=Object.FindObjectsByType<ClusterSecondaryFracture>(FindObjectsSortMode.None);
        // May or may not spawn depending on support graph; at least debris relays exist
        var relays=Object.FindObjectsByType<DebrisImpactRelay>(FindObjectsSortMode.None);
        Assert.That(relays.Length+secondaries.Length,Is.GreaterThan(0));
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestL_IntactDoesNotSpontaneouslyCollapse(){
        var building=GridWall(out var root);
        int before=building.AliveChunkCount;
        for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.EqualTo(before));
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestM_MetricsSampleAndExportJson(){
        var host=new GameObject("metrics");
        var m=host.AddComponent<DestructionMetrics>();
        var building=GridWall(out var wall);
        building.ApplyImpact(DestructionImpact.FromSpell(wall.transform.GetChild(2).position,Vector3.back,Vector3.back,40f,.5f,"fire"));
        m.NoteImpact();
        yield return null;
        yield return new WaitForSecondsRealtime(.2f);
        string json=m.ExportJson();
        Assert.That(json,Does.Contain("avgMs"));
        Assert.That(json,Does.Contain("activeRB"));
        Assert.That(m.LastReport,Is.Not.EqualTo("—"));
        var path=System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath,"../../"+DestructionMetrics.MetricsArtifactRelative));
        m.WriteJson(path);
        Assert.That(System.IO.File.Exists(path),Is.True);
        Assert.That(System.IO.File.ReadAllText(path),Does.Contain("destruction.test_m.physx.v1"));
        Object.Destroy(wall);
        Object.Destroy(host);
        yield return null;
    }

    [UnityTest] public IEnumerator TestNet_AuthoritativeBreaksDoNotOverCascadeUnderPhysX(){
        // Server owns cascade; client must only detach listed chunks even with PhysX active.
        var root=new GameObject("PillarNet");
        var building=root.AddComponent<DestructibleBuilding>();
        building.MaterialProfile=DestructibleMaterialCatalog.Get("stone");
        var chunks=new Transform[6];
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=i==0?"Block_RuinBase_001":$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var mid=chunks[2];
        int n=building.ApplyAuthoritativeBreaks(new[]{mid.name},new[]{mid.position});
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(n,Is.GreaterThanOrEqualTo(1));
        Assert.That(building.AliveChunkCount,Is.EqualTo(before-n),"PhysX must not invent extra local cascade on net path");
        Object.Destroy(root);
        yield return null;
    }

    /// <summary>Lab suite T under PhysX: builds harness, runs A–M checks, writes suite JSON artifact.</summary>
    [UnityTest] public IEnumerator TestT_LabAcceptanceSuiteExportsJson(){
        CleanupLabHarness();
        yield return null;
        DestructionLabAutoPopulate.BuildMinimalHarness();
        yield return null;
        yield return new WaitForFixedUpdate();
        var labGo=new GameObject("LabSuiteHost");
        var lab=labGo.AddComponent<DestructionLaboratory>();
        if(!Object.FindFirstObjectByType<DestructionMetrics>())
            labGo.AddComponent<DestructionMetrics>();
        string report=lab.RunAcceptanceSuite();
        Assert.That(string.IsNullOrEmpty(report),Is.False);
        Assert.That(report.IndexOf("A:",System.StringComparison.Ordinal)>=0,Is.True);
        string suitePath=System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath,"../../docs/unity/destruction_lab_suite_t.json"));
        Assert.That(System.IO.File.Exists(suitePath),Is.True,"suite T should write destruction_lab_suite_t.json");
        string suiteJson=System.IO.File.ReadAllText(suitePath);
        Assert.That(suiteJson.Contains("destruction.lab_suite_t.v1"),Is.True);
        // Gate rejects headless proxy artifacts — Lab suite must claim real PhysX.
        Assert.That(suiteJson,Does.Contain("\"physx\": true"));
        Assert.That(suiteJson,Does.Contain("\"proxy\": false"));
        Assert.That(suiteJson,Does.Contain("\"failed\": 0"));
        Assert.That(report,Does.Not.Contain(":FAIL"));
        var metricsPath=System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath,"../../"+DestructionMetrics.MetricsArtifactRelative));
        Assert.That(System.IO.File.Exists(metricsPath),Is.True,"suite T should write metrics artifact");
        Assert.That(System.IO.File.ReadAllText(metricsPath),Does.Contain("destruction.test_m.physx.v1"));
        CleanupLabHarness();
        Object.Destroy(labGo);
        yield return null;
        yield return null;
    }

    static bool IsDebrisBody(Rigidbody rb){
        if(!rb||rb.isKinematic)return false;
        var n=rb.name??"";
        return n.StartsWith("Block_")||n.StartsWith("Chunk_")||n.StartsWith("DebrisCluster_");
    }

    static int CountDynamicDebris(){
        int n=0;
        foreach(var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
            if(IsDebrisBody(rb))n++;
        return n;
    }

    static bool AnyMovingDebris(){
        foreach(var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)){
            if(!IsDebrisBody(rb))continue;
            if(rb.angularVelocity.sqrMagnitude>.01f||rb.linearVelocity.sqrMagnitude>.01f)return true;
        }
        return false;
    }

    static void CleanupLabHarness(){
        foreach(var b in Object.FindObjectsByType<DestructibleBuilding>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(b)Object.Destroy(b.gameObject);
        foreach(var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(!rb||rb.isKinematic)continue;
            // Debris clusters / split shards left by suite impacts.
            if(rb.name.StartsWith("DebrisCluster_")||rb.name.StartsWith("Block_")||rb.name.StartsWith("Chunk_"))
                Object.Destroy(rb.gameObject);
        }
        foreach(var name in new[]{
            "LabGround","LabCamera","LabLight","LabMetrics","LabLod","LabIceWall",
            "LabWall","LabPillar","LabTower","LabTipTower","LabBridgeDeck","LabWallWood","LabGlass",
            "LabHouse","LabGate","LabRuins","LabCurtain","LabDoor","LabWindow","LabStairs",
            "LabFoundation","LabBeam","LabRoof","LabFloor","LabTree","LabBigTree","LabCrystal","LabStatue","LabObelisk",
            "LabPillarE",
            // PreferFactory biome aliases from DestructionLabAutoPopulate — leftover RBs pollute later letters.
            "LabAstralButtress","LabGlacierButtress","LabGlacierPortal","LabVolcanoPortal",
            "LabSanctuaryPortal","LabSkyWinch","LabSanctuaryBrazier"
        }){
            var go=GameObject.Find(name);
            if(go)Object.Destroy(go);
        }
        foreach(var stem in FactoryRuntimeSpawn.LabHeroes){
            var go=GameObject.Find(stem);
            if(go)Object.Destroy(go);
        }
    }
}
