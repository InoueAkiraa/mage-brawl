using NUnit.Framework;
using UnityEngine;
using BrawlArcano.Core;
using BrawlArcano.World;
using BrawlArcano.Destruction;

public sealed class StructureDestructionPolicyTests {
    static StructureView Make(string kind,bool fixedFlag=false,bool temporary=false){
        var go=new GameObject("s_"+kind);
        var st=go.AddComponent<StructureView>();
        st.spec=new StructureSpec{id="id_"+kind,kind=kind,h=4,hp=100,@fixed=fixedFlag};
        st.temporary=temporary;
        return st;
    }

    [Test] public void Policy_RespectsFixedAndTemporary(){
        var p=ScriptableObject.CreateInstance<StructureDestructionPolicy>();
        p.bindTemporary=false;
        var fixedSt=Make("tower",fixedFlag:true);
        var tmp=Make("wall",temporary:true);
        var normal=Make("wall");
        Assert.That(p.ShouldBind(fixedSt),Is.False);
        Assert.That(p.ShouldBind(tmp),Is.False);
        Assert.That(p.ShouldBind(normal),Is.True);
        Object.DestroyImmediate(fixedSt.gameObject);
        Object.DestroyImmediate(tmp.gameObject);
        Object.DestroyImmediate(normal.gameObject);
        Object.DestroyImmediate(p);
    }

    [Test] public void Policy_ExcludesKindsAndUsesFullAshlarBudgets(){
        var p=ScriptableObject.CreateInstance<StructureDestructionPolicy>();
        p.excludeKinds=new[]{"sanctuary_portal"};
        p.defaultCell=.6f;p.towerCell=.5f;
        var portal=Make("sanctuary_portal");
        var tower=Make("tower");
        var wall=Make("wall");
        var house=Make("house");
        Assert.That(p.ShouldBind(portal),Is.False);
        Assert.That(p.CellFor(tower),Is.EqualTo(.5f));
        // Parity with server chunkBudgetFor — full structural PreferFactory ashlar (not 64-clip).
        Assert.That(p.BudgetFor(tower),Is.EqualTo(200));
        Assert.That(p.BudgetFor(house),Is.EqualTo(160));
        Assert.That(p.CellFor(wall),Is.EqualTo(.6f));
        Assert.That(p.BudgetFor(wall),Is.EqualTo(80));
        Assert.That(StructureDestructionPolicy.BudgetForKind("curtain"),Is.EqualTo(180));
        Assert.That(StructureDestructionPolicy.BudgetForKind("ruin"),Is.EqualTo(120));
        Assert.That(StructureDestructionPolicy.BudgetForKind("gate"),Is.EqualTo(96));
        Assert.That(StructureDestructionPolicy.BudgetForKind("foundation"),Is.EqualTo(160));
        Assert.That(StructureDestructionPolicy.BudgetForKind("door"),Is.EqualTo(32));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("gate"),Is.True);
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("stairs"),Is.True);
        Assert.That(StructureDestructionPolicy.BudgetForKind("tree"),Is.EqualTo(100));
        Assert.That(StructureDestructionPolicy.BudgetForKind("bigtree"),Is.EqualTo(100));
        Assert.That(StructureDestructionPolicy.BudgetForKind("statue"),Is.EqualTo(80));
        Assert.That(StructureDestructionPolicy.BudgetForKind("obelisk"),Is.EqualTo(80));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("obelisk"),Is.True);
        Object.DestroyImmediate(portal.gameObject);
        Object.DestroyImmediate(tower.gameObject);
        Object.DestroyImmediate(wall.gameObject);
        Object.DestroyImmediate(house.gameObject);
        Object.DestroyImmediate(p);
    }

    [Test] public void Bootstrap_BindAllProducesCoverageReport(){
        var p=ScriptableObject.CreateInstance<StructureDestructionPolicy>();
        p.bindTemporary=false;
        var a=Make("wall");          // eligible
        var b=Make("tower");         // eligible
        var c=Make("wall",fixedFlag:true); // skipped
        var d=Make("wall",temporary:true); // skipped by policy
        var r=StructureDestructibleBootstrap.BindAll(p);
        Assert.That(r.total,Is.GreaterThanOrEqualTo(4));
        Assert.That(r.eligible,Is.GreaterThanOrEqualTo(2));
        Assert.That(r.bound+r.alreadyBound,Is.GreaterThanOrEqualTo(2));
        Assert.That(r.skippedByPolicy,Is.GreaterThanOrEqualTo(2));
        Object.DestroyImmediate(a.gameObject);
        Object.DestroyImmediate(b.gameObject);
        Object.DestroyImmediate(c.gameObject);
        Object.DestroyImmediate(d.gameObject);
        Object.DestroyImmediate(p);
    }

    [Test] public void Bootstrap_DefaultPolicyBindsTemporaryIceWall(){
        var ice=Make("icewall",temporary:true);
        // Need a visual mesh so RuntimeMeshChunker can spawn Block_* cells.
        var visual=new GameObject("Visual");
        visual.transform.SetParent(ice.transform,false);
        ice.visual=visual.transform;
        var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(visual.transform,false);
        box.transform.localScale=new Vector3(2f,2.2f,.4f);
        var bound=StructureDestructibleBootstrap.TryBind(ice);
        Assert.That(bound,Is.Not.Null);
        Assert.That(bound.MaterialProfile,Is.Not.Null);
        Assert.That(bound.MaterialProfile.id,Is.EqualTo("ice"));
        Assert.That(bound.AliveChunkCount,Is.GreaterThanOrEqualTo(4));
        Object.DestroyImmediate(ice.gameObject);
    }

    [Test] public void Bootstrap_AdoptsEnvelopeSoChunkCollidersOwnHoles(){
        var wall=Make("wall");
        var envelope=wall.gameObject.AddComponent<BoxCollider>();
        envelope.center=Vector3.up;envelope.size=new Vector3(3f,2.5f,.6f);
        wall.collision=envelope;
        var visual=new GameObject("Visual");
        visual.transform.SetParent(wall.transform,false);
        wall.visual=visual.transform;
        var box=GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(visual.transform,false);
        box.transform.localScale=new Vector3(3f,2.2f,.5f);
        wall.Initialize();
        var bound=StructureDestructibleBootstrap.TryBind(wall);
        Assert.That(bound,Is.Not.Null);
        Assert.That(bound.AliveChunkCount,Is.GreaterThanOrEqualTo(4));
        Assert.That(bound.UsesChunkGameplayCollision,Is.True);
        Assert.That(envelope.enabled,Is.False,"monolithic envelope must yield to Block_* colliders");
        int before=bound.AliveChunkCount;
        Assert.That(bound.ApplyImpact(DestructionImpact.FromSpell(wall.transform.position+Vector3.up,Vector3.back,wall.transform.position,40f,.7f,"rock")),Is.True);
        Assert.That(bound.AliveChunkCount,Is.LessThan(before));
        Assert.That(envelope.enabled,Is.False);
        wall.ApplyHp(wall.Hp*.5f,0f,Color.white,Vector3.forward,"rock",wall.transform.position+Vector3.up);
        Assert.That(envelope.enabled,Is.False,"PresentStage must not revive envelope while chunks own collision");
        Object.DestroyImmediate(wall.gameObject);
    }

    [Test] public void PresentStageKeepsDamageBandsWhenChunkCollisionOwnsAshlar(){
        var root=new GameObject("staged_wall");
        var st=root.AddComponent<StructureView>();
        st.spec=new StructureSpec{id="sw",kind="wall",h=3,w=4,d=.6f,hp=100};
        var envelope=root.AddComponent<BoxCollider>();
        envelope.center=Vector3.up*1.5f;envelope.size=new Vector3(4,3,.6f);
        st.collision=envelope;
        var visual=new GameObject("Visual");
        visual.transform.SetParent(root.transform,false);
        st.visual=visual.transform;
        var top=new GameObject("DamageTop");
        top.transform.SetParent(visual.transform,false);
        var mid=new GameObject("DamageMiddle");
        mid.transform.SetParent(visual.transform,false);
        var low=new GameObject("DamageLower");
        low.transform.SetParent(visual.transform,false);
        st.top=top.transform;st.middle=mid.transform;st.lower=low.transform;
        for(int i=0;i<6;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_DamageLower_{i:000}";
            g.transform.SetParent(i<2?top.transform:i<4?mid.transform:low.transform,false);
            g.transform.localPosition=new Vector3(i%2,0,0);
        }
        st.Initialize();
        var bound=StructureDestructibleBootstrap.TryBind(st);
        Assert.That(bound,Is.Not.Null);
        Assert.That(bound.UsesChunkGameplayCollision,Is.True);
        // Drop HP into mid stage — legacy path would SetActive(false) on DamageTop and wipe ashlar courses.
        st.ApplyHp(st.spec.hp*.5f,0f,Color.white,Vector3.forward,"rock",root.transform.position+Vector3.up);
        Assert.That(top.activeSelf,Is.True,"DamageTop must stay on so localized Block_* holes remain");
        Assert.That(mid.activeSelf,Is.True);
        Assert.That(low.activeSelf,Is.True);
        Assert.That(envelope.enabled,Is.False);
        Object.DestroyImmediate(root);
    }
}
