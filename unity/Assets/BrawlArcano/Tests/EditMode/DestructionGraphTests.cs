using NUnit.Framework;
using UnityEngine;
using BrawlArcano.Destruction;

public sealed class DestructionGraphTests {
    [Test] public void AnchoredNodesSupportConnectedNeighbors(){
        var g=new StructuralGraph();
        g.AddNode("a",Vector3.zero,1f,1f,true,true);
        g.AddNode("b",new Vector3(0,1,0),1f,1f,true,false);
        g.AddNode("c",new Vector3(0,2,0),1f,1f,true,false);
        g.AddBond("a","b",1f,.2f);
        g.AddBond("b","c",1f,.2f);
        var supported=new bool[3];
        g.ComputeSupport(supported);
        Assert.That(supported[0],Is.True);
        Assert.That(supported[1],Is.True);
        Assert.That(supported[2],Is.True);
    }

    [Test] public void BrokenBondDropsUnsupportedComponent(){
        var g=new StructuralGraph();
        g.AddNode("base",Vector3.zero,1f,2f,true,true);
        g.AddNode("mid",new Vector3(0,1,0),1f,1f,true,false);
        g.AddNode("top",new Vector3(0,2,0),1f,1f,true,false);
        g.AddBond("base","mid",1f,.2f);
        g.AddBond("mid","top",1f,.2f);
        g.DamageBond(0,2f); // break base-mid
        var supported=new bool[3];
        g.ComputeSupport(supported);
        Assert.That(supported[0],Is.True);
        Assert.That(supported[1],Is.False);
        Assert.That(supported[2],Is.False);
        var comps=g.ConnectedComponents(true,supported);
        Assert.That(comps.Count,Is.EqualTo(1));
        Assert.That(comps[0].Count,Is.EqualTo(2));
    }

    [Test] public void KillNodeRemovesSupportPath(){
        var g=new StructuralGraph();
        g.AddNode("a",Vector3.zero,1f,1f,true,true);
        g.AddNode("b",new Vector3(0,1,0),1f,1f,true,false);
        g.AddNode("c",new Vector3(0,2,0),1f,1f,true,false);
        g.AddBond("a","b",1f,.1f);
        g.AddBond("b","c",1f,.1f);
        g.Kill(1);
        var supported=new bool[3];
        g.ComputeSupport(supported);
        Assert.That(supported[0],Is.True);
        Assert.That(supported[2],Is.False);
    }

    [Test] public void SpatialHashFindsOnlyNearbyChunks(){
        var hash=new ChunkSpatialHash(.5f);
        var centers=new[]{
            new Vector3(0,0,0),
            new Vector3(10,0,0),
            new Vector3(.2f,0,.1f)
        };
        hash.Rebuild(centers,3);
        var hits=new System.Collections.Generic.List<int>();
        hash.QuerySphere(Vector3.zero,.6f,hits);
        Assert.That(hits,Does.Contain(0));
        Assert.That(hits,Does.Contain(2));
        Assert.That(hits.Contains(1),Is.False);
    }

    [Test] public void ImpactContractScalesRadiusAndImpulse(){
        var i=DestructionImpact.FromSpell(Vector3.one,Vector3.forward,Vector3.zero,40f,1.5f,"fire");
        Assert.That(i.intensity,Is.EqualTo(40f));
        Assert.That(i.radius,Is.GreaterThan(.5f));
        Assert.That(i.impulse,Is.GreaterThan(1f));
        Assert.That(i.element,Is.EqualTo("fire"));
    }

    [Test] public void ImpactRadiusMatchesServerStructureFormula(){
        // Server damageStructure: clamp(amount*0.035+0.35, 0.35, 1.8). spellRadius must not widen past that.
        var rock=DestructionImpact.FromSpell(Vector3.zero,Vector3.back,Vector3.forward,58f,.7f,"rock");
        Assert.That(rock.radius,Is.EqualTo(1.8f).Within(.001f));
        var tiny=DestructionImpact.FromSpell(Vector3.zero,Vector3.back,Vector3.forward,5f,0f,"ice");
        Assert.That(tiny.radius,Is.EqualTo(.35f+5f*.035f).Within(.001f));
        var wide=DestructionImpact.FromSpell(Vector3.zero,Vector3.back,Vector3.forward,10f,2.5f,"water");
        Assert.That(wide.radius,Is.EqualTo(.35f+10f*.035f).Within(.001f),"spellRadius 2.5 must not bypass server clamp");
    }

    [Test] public void ApproximateLoadBreaksTinyResidualUnderHeavyOverhang(){
        var g=new StructuralGraph();
        // Single thin residual support under a heavy laterally offset mass (tombamento / Test D-ish).
        g.AddNode("foot",new Vector3(0,0,0),1f,2f,true,true);
        g.AddNode("heavy",new Vector3(2.5f,3f,0),1f,40f,true,false);
        g.AddBond("foot","heavy",.4f,.05f);
        int broken=g.ApplyApproximateLoad();
        Assert.That(broken,Is.GreaterThan(0),"overhang torque must fail a tiny residual bond");
        var supported=new bool[2];
        g.ComputeSupport(supported);
        Assert.That(supported[1],Is.False,"unsupported after residual bond fails");
    }

    [Test] public void ApproximateLoadKeepsIntactColumnStable(){
        var g=new StructuralGraph();
        g.AddNode("a",new Vector3(0,0,0),1.4f,2f,true,true);
        g.AddNode("b",new Vector3(0,1,0),1f,1.5f,true,false);
        g.AddNode("c",new Vector3(0,2,0),1f,1.5f,true,false);
        g.AddBond("a","b",1.2f,.25f);
        g.AddBond("b","c",1.1f,.22f);
        int broken=g.ApplyApproximateLoad();
        Assert.That(broken,Is.EqualTo(0),"intact centered stack must not spontaneously overload");
        var supported=new bool[3];
        g.ComputeSupport(supported);
        Assert.That(supported[2],Is.True);
    }

    [Test] public void WaterSoftenerContractDamagesBondsAccumulatively(){
        // MaterialWeakenZone.Configure calls Graph.DamageBond — mortar must weaken before nodes.
        var g=new StructuralGraph();
        g.AddNode("a",Vector3.zero,1f,1f,true,true);
        g.AddNode("b",new Vector3(0,1,0),1f,1f,true,false);
        g.AddBond("a","b",1f,.2f);
        g.DamageBond(0,.35f);
        g.DamageBond(0,.35f);
        Assert.That(g.Bonds[0].damage,Is.GreaterThan(.6f));
        var supported=new bool[2];
        g.ComputeSupport(supported);
        // Still intact until damage ≥ strength; verify accumulation path used by water softener.
        Assert.That(g.Bonds[0].damage,Is.EqualTo(.7f).Within(.001f));
    }

    [Test] public void ButtressPlanKeysAreDedicatedNotColumnAlias(){
        Assert.That(RuntimeMeshChunker.PlanKeyFor("astral_buttress"),Is.EqualTo("astral_buttress"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("glacier_buttress"),Is.EqualTo("glacier_buttress"));
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("astral_buttress"),
            Is.EqualTo("Destruction/DamageKits/damage_astral_buttress"));
        Assert.That(RuntimeMeshChunker.DamageKitResourcePath("glacier_buttress"),
            Is.EqualTo("Destruction/DamageKits/damage_glacier_buttress"));
    }

    [Test] public void TowerPrefersFactoryHeroOverThinDamageKit(){
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("tower"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("tower"),Is.EqualTo("wizard_tower_99"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("curtain"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("curtain"),Is.EqualTo("curtain_77"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("bridge"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("bridge"),Is.EqualTo("bridge_21"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("column"),Is.True);
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("basalt"),Is.True);
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("icepillar"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("column"),Is.EqualTo("pillar_11"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("curtain"),Is.EqualTo("curtain"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("bridge"),Is.EqualTo("bridge"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("arcade"),Is.False);
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("wall"),Is.False);
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("tree"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("tree"),Is.EqualTo("tree_201"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("bigtree"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("bigtree"),Is.EqualTo("bigtree_202"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("statue"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("statue"),Is.EqualTo("statue_303"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("obelisk"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("obelisk"),Is.EqualTo("obelisk_404"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("crystal"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("crystal"),Is.EqualTo("crystal_301"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("glacier_portal"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("glacier_portal"),Is.EqualTo("glacier_portal_511"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("sky_winch"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("astral_buttress"),Is.EqualTo("astral_buttress_501"));
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("beam"),Is.True);
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("floor"),Is.True);
        Assert.That(RuntimeMeshChunker.PreferFactoryOverDamageKit("roof"),Is.True);
        Assert.That(RuntimeMeshChunker.FactoryStemFor("beam"),Is.EqualTo("beam_17"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("floor"),Is.EqualTo("floor_27"));
        Assert.That(RuntimeMeshChunker.FactoryStemFor("roof"),Is.EqualTo("roof_19"));
        Assert.That(StructureDestructionPolicy.BudgetForKind("beam"),Is.EqualTo(48));
        Assert.That(StructureDestructionPolicy.BudgetForKind("floor"),Is.EqualTo(96));
        Assert.That(StructureDestructionPolicy.BudgetForKind("roof"),Is.EqualTo(48));
    }

    [Test] public void BiomePortalAndWinchPlanKeysAreDedicated(){
        Assert.That(RuntimeMeshChunker.PlanKeyFor("glacier_portal"),Is.EqualTo("glacier_portal"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("volcano_portal"),Is.EqualTo("volcano_portal"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("sanctuary_portal"),Is.EqualTo("sanctuary_portal"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("sky_winch"),Is.EqualTo("sky_winch"));
        Assert.That(RuntimeMeshChunker.PlanKeyFor("sanctuary_brazier"),Is.EqualTo("sanctuary_brazier"));
    }
}
