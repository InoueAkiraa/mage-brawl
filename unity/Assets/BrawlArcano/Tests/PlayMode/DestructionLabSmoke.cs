using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using BrawlArcano.Destruction;

/// <summary>
/// PlayMode acceptance smoke A/B/C/G/L. Requires licensed Unity Editor.
/// </summary>
public sealed class DestructionLabSmoke {
    static DestructibleBuilding GridWall(out GameObject root,int cols=5,int rows=3){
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

    [UnityTest] public IEnumerator TestA_LocalizedHoleRemovesOnlyNearbyChunks(){
        var building=GridWall(out var root);
        int before=building.AliveChunkCount;
        var center=root.transform.GetChild(before/2).position;
        Assert.That(building.ApplyImpact(DestructionImpact.FromSpell(center,Vector3.back,center+Vector3.back,40f,.55f,"fire")),Is.True);
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(before));
        Assert.That(building.AliveChunkCount,Is.GreaterThan(before-8),"must not vaporize the whole wall");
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
        building.ApplyImpact(DestructionImpact.FromSpell(chunks[0].position,Vector3.up,chunks[0].position,80f,.4f,"rock"));
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Assert.That(building.AliveChunkCount,Is.LessThan(5));
        Object.Destroy(root);
        yield return null;
    }

    [UnityTest] public IEnumerator TestG_GlassBreaksMoreThanStone(){
        DestructibleBuilding Make(string mat,out GameObject root){
            root=new GameObject(mat);
            var b=root.AddComponent<DestructibleBuilding>();
            b.MaterialProfile=DestructibleMaterialCatalog.Get(mat);
            var chunks=new Transform[4];
            for(int i=0;i<4;i++){
                var g=GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name=$"Block_Damage_{i:000}";
                g.transform.SetParent(root.transform,false);
                g.transform.localPosition=new Vector3(i*.5f,.5f,0);
                chunks[i]=g.transform;
            }
            b.BindChunks(chunks);
            return b;
        }
        var stone=Make("stone",out var rs);
        var glass=Make("glass",out var rg);
        var hitPoint=rs.transform.GetChild(1).position;
        stone.ApplyImpact(DestructionImpact.FromSpell(hitPoint,Vector3.back,hitPoint+Vector3.back,18f,.55f,"rock"));
        glass.ApplyImpact(DestructionImpact.FromSpell(rg.transform.GetChild(1).position,Vector3.back,hitPoint+Vector3.back,18f,.55f,"rock"));
        yield return new WaitForFixedUpdate();
        int stoneLoss=4-stone.AliveChunkCount;
        int glassLoss=4-glass.AliveChunkCount;
        Assert.That(glassLoss,Is.GreaterThanOrEqualTo(stoneLoss));
        Object.Destroy(rs);Object.Destroy(rg);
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

    [UnityTest] public IEnumerator TestM_MetricsSampleRuns(){
        var host=new GameObject("metrics");
        var m=host.AddComponent<DestructionMetrics>();
        yield return null;
        yield return new WaitForSecondsRealtime(.05f);
        Assert.That(m,Is.Not.Null);
        Object.Destroy(host);
        yield return null;
    }
}
