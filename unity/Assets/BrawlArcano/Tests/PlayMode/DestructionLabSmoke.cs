using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using BrawlArcano.Destruction;

/// <summary>
/// PlayMode smoke for localized holes + support collapse. Requires licensed Unity + lab scene assets imported.
/// </summary>
public sealed class DestructionLabSmoke {
    [UnityTest] public IEnumerator TestA_LocalizedHoleRemovesOnlyNearbyChunks(){
        var root=new GameObject("Wall");
        var building=root.AddComponent<DestructibleBuilding>();
        // Synthetic 3x3 grid of chunk proxies
        var chunks=new Transform[9];
        int n=0;
        for(int row=0;row<3;row++){
            for(int col=0;col<3;col++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{n:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(col-1,row+.5f,0);
                g.transform.localScale=new Vector3(.9f,.9f,.5f);
                chunks[n++]=g.transform;
            }
        }
        building.BindChunks(chunks);
        int before=building.AliveChunkCount;
        var impact=DestructionImpact.FromSpell(chunks[4].position,Vector3.back,chunks[4].position+Vector3.back,40f,.55f,"fire");
        Assert.That(building.ApplyImpact(impact),Is.True);
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Assert.That(building.AliveChunkCount,Is.GreaterThan(before-6),"must not vaporize the whole wall");
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestC_KillFoundationDropsStack(){
        var root=new GameObject("Pillar");
        var building=root.AddComponent<DestructibleBuilding>();
        var chunks=new Transform[5];
        for(int i=0;i<5;i++){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name=$"Block_Damage_{i:000}";
            g.transform.SetParent(root.transform,false);
            g.transform.localPosition=new Vector3(0,i+.5f,0);
            chunks[i]=g.transform;
        }
        building.BindChunks(chunks);
        // Detach foundation
        var hit=DestructionImpact.FromSpell(chunks[0].position,Vector3.up,chunks[0].position,80f,.4f,"rock");
        building.ApplyImpact(hit);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(5));
        Object.Destroy(root);
        yield return null;
    }
}
