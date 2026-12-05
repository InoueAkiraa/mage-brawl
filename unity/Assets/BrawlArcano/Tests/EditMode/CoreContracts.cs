using NUnit.Framework;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.World;
using BrawlArcano.EditorTools;
using UnityEditor;
using UnityEngine;
public sealed class CoreContracts {
    GameCatalog Load()=>AssetDatabase.LoadAssetAtPath<GameCatalog>(ProjectBuilder.Baked+"Data/GameCatalog.asset");
    [Test] public void CatalogContainsOriginalContracts(){
        var c=Load();Assert.That(c,Is.Not.Null,"Run Build Foundation first");
        GameData.Validate(c.Book);Assert.That(c.spells.Length,Is.EqualTo(24));Assert.That(c.arenas.Length,Is.EqualTo(6));
        var citadel=c.Arena("island").prefab.GetComponent<ArenaRuntime>();
        Assert.That(citadel.structures.Count(st=>st.spec.id.StartsWith("s")),Is.EqualTo(37),"Keep the canonical cover set");
        Assert.That(citadel.structures.Count(st=>st.spec.id.StartsWith("observatory_")),Is.EqualTo(12),"Unity-specific architectural expansion");
        Assert.That(citadel.structures.Length,Is.EqualTo(53));
        Assert.That(citadel.terrain.Length,Is.GreaterThan(100));
        Assert.That(citadel.terraces.Length,Is.EqualTo(4));
        Assert.That(citadel.libraryPlacements,Is.GreaterThan(100));
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        Assert.That(art.models.Count(m=>m.key.StartsWith("lib_")),Is.EqualTo(88));
        Assert.That(art.Model("hero_observatory"),Is.Not.Null);
        Assert.That(art.Model("hero_orrery"),Is.Not.Null);
        Assert.That(art.Model("hero_buttress"),Is.Not.Null);
        Assert.That(art.Model("hero_guardian_astrolabe"),Is.Not.Null);
        Assert.That(art.Model("hero_guardian_crystal"),Is.Not.Null);
        Assert.That(art.Model("hero_staff_fp"),Is.Not.Null);
        Assert.That(art.Model("citadel_cliff_strata"),Is.Not.Null);
        Assert.That(art.Model("citadel_cliff_glyph"),Is.Not.Null);
        var strata=citadel.GetComponentsInChildren<Transform>(true).Where(x=>x.name.StartsWith("Geology · citadel_cliff_")).ToArray();
        Assert.That(strata.Length,Is.EqualTo(20));
        foreach(var stratum in strata){
            Assert.That(stratum.GetComponentInParent<TerrainTile>(true),Is.Not.Null,stratum.name+" must follow a physical sector");
            Assert.That(stratum.GetComponentsInChildren<Collider>(true).Length,Is.Zero,stratum.name+" is visual only");
        }
        Assert.That(art.Material("AstralCrystal").shader.name,Is.EqualTo("BrawlArcano/AstralGem"));
        Assert.That(art.skyPanorama.wrapModeU,Is.EqualTo(TextureWrapMode.Repeat));
        Assert.That(art.skyPanorama.wrapModeV,Is.EqualTo(TextureWrapMode.Clamp));
        Assert.That(art.skyPanorama.mipmapCount,Is.EqualTo(1));
        Assert.That(citadel.structures.Count(st=>st.spec.id.StartsWith("citadel_buttress_")),Is.EqualTo(4));
        var distant=citadel.GetComponentsInChildren<Transform>(true).Where(x=>x.name.StartsWith("Distant monumental island")).ToArray();
        Assert.That(distant.Length,Is.EqualTo(10));
        foreach(var island in distant){
            Assert.That(island.GetComponentsInChildren<Collider>(true).Length,Is.Zero);
            Assert.That(new Vector2(island.position.x,island.position.z).magnitude,Is.GreaterThan(55));
        }
        Assert.That(citadel.terrain.Sum(t=>(long)t.stages[0].GetIndexCount(10)),Is.GreaterThan(150),"Actual clustered grass geometry");

        var hero=citadel.structures.First(s=>s.spec.kind=="tower");
        Assert.That(hero.instrument.GetComponent<CrownAmbience>(),Is.Not.Null);
        Assert.That(hero.HasStages,Is.True);
        Assert.That(citadel.terrain.Count(t=>t.stages[0].subMeshCount==11&&t.stages[0].GetIndexCount(5)>0),Is.GreaterThanOrEqualTo(4),"Brass inlays are actual sector geometry");
        foreach(var obj in citadel.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Library · ")))
            Assert.That(obj.GetComponentsInChildren<Collider>(true).Length,Is.EqualTo(0),"Dressing must not hide collision");
        Assert.That(citadel.terrain.Count(t=>t.reinforced),Is.GreaterThanOrEqualTo(16));
        foreach(var spawn in c.Arena("island").spec.spawns)Assert.That(citadel.terrain.Any(t=>t.reinforced&&t.Contains(spawn.x,spawn.z)),Is.True);
        foreach(var a in c.arenas){GameData.Validate(a.spec);foreach(var st in a.prefab.GetComponent<ArenaRuntime>().structures){Assert.That(st.collision,Is.Not.Null);Assert.That(st.visual,Is.Not.Null);}}
    }
    [Test] public void BiomePrefabContracts(){
        var c=Load();var forest=c.Arena("forest").prefab.GetComponent<ArenaRuntime>();var sky=c.Arena("sky").prefab.GetComponent<ArenaRuntime>();
        Assert.That(forest.structures.Count(s=>s.spec.id.StartsWith("s")),Is.EqualTo(88));
        Assert.That(forest.structures.Length,Is.EqualTo(93));
        Assert.That(forest.terrain.Length,Is.GreaterThan(150));
        Assert.That(forest.structures.Where(s=>s.spec.kind=="tree"||s.spec.kind=="bigtree").All(s=>s.HasStages&&s.ruin),Is.True);
        Assert.That(forest.GetComponentsInChildren<LinkedArch>().Length,Is.EqualTo(1));
        Assert.That(sky.structures.Count(s=>s.spec.id.StartsWith("s")&&!s.spec.id.StartsWith("sky_")),Is.EqualTo(17));
        Assert.That(sky.platforms.Length,Is.EqualTo(4));
        Assert.That(sky.terrain.All(t=>t.localCoordinates),Is.True);
        Assert.That(sky.platforms.All(p=>p.GetComponentsInChildren<TerrainTile>().Length>0),Is.True);
        Assert.That(sky.GetComponentsInChildren<LinkedArch>().Length,Is.EqualTo(5));
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        Assert.That(art.skyDay&&art.skyForest&&art.skyNight&&art.skyStorm,Is.True);
    }
    [Test] public void ExtremeBiomePrefabContracts(){
        var c=Load();var glacier=c.Arena("glacier").prefab.GetComponent<ArenaRuntime>();var volcano=c.Arena("volcano").prefab.GetComponent<ArenaRuntime>();var traps=c.Arena("traps").prefab.GetComponent<ArenaRuntime>();
        Assert.That(glacier.structures.Count(s=>s.spec.id.StartsWith("s")),Is.EqualTo(12));Assert.That(glacier.terrain.Length,Is.GreaterThan(30));
        Assert.That(glacier.terrain.All(t=>t.localCoordinates),Is.True);
        Assert.That(glacier.structures.Single(s=>s.spec.id=="glacier_sanctuary").HasStages,Is.True);
        Assert.That(glacier.structures.Length,Is.EqualTo(15));
        Assert.That(glacier.structures.Count(s=>s.spec.kind=="glacier_buttress"),Is.EqualTo(2));
        Assert.That(glacier.terrain.All(t=>t.stages[0].subMeshCount==9),Is.True);
        Assert.That(glacier.terrain.Sum(t=>(long)t.stages[0].GetIndexCount(4)),Is.GreaterThan(300),"Actual accumulated snow geometry");
        Assert.That(glacier.terrain.Sum(t=>(long)t.stages[0].GetIndexCount(7)),Is.GreaterThan(300),"Deep ice strata");
        var massifs=glacier.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · glacier_massif_")).ToArray();
        Assert.That(massifs.Length,Is.EqualTo(10));
        Assert.That(massifs.Count(t=>t.name.StartsWith("Biome · glacier_massif_low_")),Is.EqualTo(5));
        Assert.That(massifs.All(t=>t.GetComponentsInChildren<Collider>(true).Length==0),Is.True);
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        Assert.That(art.Model("hero_glacier_gateway"),Is.Not.Null);
        Assert.That(art.Model("glacier_massif_low_1"),Is.Not.Null);
        Assert.That(art.Material("GlacierStratifiedIce").shader.name,Is.EqualTo("BrawlArcano/GlacierStrata"));

        Assert.That(volcano.structures.Count(s=>s.spec.id.StartsWith("s")),Is.EqualTo(18));Assert.That(volcano.terrain.Any(t=>t.stages[0].subMeshCount==8&&t.stages[0].GetIndexCount(7)>0),Is.True);
        Assert.That(volcano.structures.Single(s=>s.spec.id=="volcano_sanctuary").HasStages,Is.True);
        Assert.That(traps.structures.Count(s=>s.spec.id.StartsWith("s")),Is.EqualTo(18));Assert.That(traps.GetComponentsInChildren<TrapObeliskView>().Length,Is.EqualTo(8));
        Assert.That(traps.structures.Single(s=>s.spec.id=="traps_sanctuary").HasStages,Is.True);
        foreach(var st in traps.structures.Where(s=>s.spec.@fixed))Assert.That(traps.terrain.Any(t=>t.reinforced&&t.Contains(st.spec.x,st.spec.z)),Is.True);
    }
    [Test] public void ReactionsAndGlobalRecovery(){
        var c=Load();Assert.That(c,Is.Not.Null);var p=new CombatState("a",1,c.player,c.combat,c.presets[0].spells);
        var q=new CombatState("b",2,c.player,c.combat,c.presets[0].spells);
        Assert.That(p.TryCast(c.Spell("fire").spec,1),Is.True);
        Assert.That(p.CanCast(c.Spell("water").spec,1.1f),Is.EqualTo(CastRejection.Recovery));
        q.Hit(c.Spell("fire").spec,12,"a",1);Assert.That(q.Burn,Is.GreaterThan(0));
        q.Hit(c.Spell("water").spec,7,"a",2);Assert.That(q.Burn,Is.Zero);
        var hit=q.Hit(c.Spell("thunder").spec,10,"a",3);
        Assert.That(hit.Reaction,Is.EqualTo(Reaction.Conduct));Assert.That(hit.Damage,Is.EqualTo(15).Within(.001));
    }
    [Test] public void UrpFeatureAndFamiliarImport(){
        var a=AssetDatabase.LoadAssetAtPath<GameObject>(ProjectBuilder.Baked+"Prefabs/ArcaneFamiliar.prefab");
        Assert.That(a.GetComponentInChildren<SkinnedMeshRenderer>().bones.Length,Is.GreaterThanOrEqualTo(17));
        Assert.That(a.GetComponent<CharacterController>().height,Is.EqualTo(1.8f));
        Assert.That(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline,Is.Not.Null);
    }
}
