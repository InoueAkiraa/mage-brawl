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
        Assert.That(hits,Does.Not.Contain(1));
    }

    [Test] public void ImpactContractScalesRadiusAndImpulse(){
        var i=DestructionImpact.FromSpell(Vector3.one,Vector3.forward,Vector3.zero,40f,1.5f,"fire");
        Assert.That(i.intensity,Is.EqualTo(40f));
        Assert.That(i.radius,Is.GreaterThan(.5f));
        Assert.That(i.impulse,Is.GreaterThan(1f));
        Assert.That(i.element,Is.EqualTo("fire"));
    }
}
