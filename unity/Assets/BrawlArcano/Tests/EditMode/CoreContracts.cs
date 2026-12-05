using System.Collections.Generic;
using NUnit.Framework;
using System.Linq;
using BrawlArcano.Core;
using BrawlArcano.Data;
using BrawlArcano.World;
using BrawlArcano.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public sealed class CoreContracts {
    GameCatalog Load()=>AssetDatabase.LoadAssetAtPath<GameCatalog>(ProjectBuilder.Baked+"Data/GameCatalog.asset");
    [Test] public void CitadelCrownAndRuinedDistrictsAreScopedPresentation(){
        var c=Load();var entry=c.Arena("island");var arena=entry.prefab.GetComponent<ArenaRuntime>();
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        foreach(var key in new[]{"ObservatoryGold","ObservatoryPatina","ObservatoryDoor","ObservatoryTeal","ObservatoryRockStrata"})
            Assert.That(art.Material(key),Is.Not.Null,key);
        var hero=arena.structures.Single(t=>t.spec.kind=="tower");
        var metals=hero.instrument.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r=>r.sharedMaterials).ToArray();
        Assert.That(metals.Any(m=>m&&m.name=="ObservatoryGold"),Is.True);
        Assert.That(metals.Any(m=>m&&m.name=="AstralCrystal"),Is.True);
        var lights=hero.instrument.GetComponentsInChildren<Light>(true);
        Assert.That(lights.Length,Is.EqualTo(2));Assert.That(lights.All(l=>l.shadows==LightShadows.None),Is.True);
        Assert.That(hero.instrument.GetComponentsInChildren<Collider>(true),Is.Empty);
        foreach(string key in new[]{"Crystal","AstralCrystal","ForestRelicCrystal","SanctuaryPortalCrystal"})
            Assert.That(art.Material(key).GetFloat("_ArcaneRadiance"),Is.EqualTo(0),key+" keeps its normal optics");
        var galleries=arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Perimeter gallery")).ToArray();
        Assert.That(galleries.Length,Is.EqualTo(12));
        Assert.That(galleries.Select(t=>t.name).Distinct().Count(),Is.EqualTo(3));
        foreach(var gallery in galleries){
            Assert.That(gallery.GetComponentInParent<TerrainTile>(true),Is.Not.Null,"Visible ruin must have a real sector owner");
            Assert.That(gallery.GetComponentsInChildren<Collider>(true),Is.Empty);
        }
        var districts=arena.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Distant monumental island")).ToArray();
        foreach(var district in districts){
            var renderers=district.GetComponentsInChildren<MeshRenderer>(true);
            var bounds=renderers[0].bounds;
            foreach(var renderer in renderers){bounds.Encapsulate(renderer.bounds);Assert.That(renderer.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));}
            var minX=Mathf.Max(0,Mathf.Abs(bounds.center.x)-bounds.extents.x);
            var minZ=Mathf.Max(0,Mathf.Abs(bounds.center.z)-bounds.extents.z);
            Assert.That(new Vector2(minX,minZ).magnitude,Is.GreaterThan(entry.spec.radius),district.name+" stays clearly beyond the arena");
        }
    }
    [Test] public void IntactTerrainShadowBatchContainsExactlyTheOriginalOpaqueCasterFaces(){
        var c=Load();
        var arena=c.Arena("island").prefab.GetComponent<ArenaRuntime>();
        var tiles=arena.terrain.Where(t=>t.shadowBatch).ToArray();
        Assert.That(tiles.Length,Is.GreaterThan(70));
        foreach(var t in tiles){
            var source=t.stages[0];var srcPositions=source.vertices;var srcNormals=source.normals;
            var material=t.shadowBatch.source.sharedMaterials;
            var proxy=t.shadowBatch.proxy.sharedMesh;var p=proxy.vertices;var n=proxy.normals;var ix=proxy.GetTriangles(0);
            int cursor=0;
            for(int slot=0;slot<material.Length;slot++){
                if(!material[slot].GetShaderPassEnabled("ShadowCaster")||material[slot].FindPass("ShadowCaster")<0)continue;
                foreach(int original in source.GetTriangles(slot)){
                    if(cursor>=ix.Length||!p[ix[cursor]].Equals(srcPositions[original])||!n[ix[cursor]].Equals(srcNormals[original]))
                        Assert.Fail(t.name+" shadow face differs from the original caster");
                    cursor++;
                }
            }
            Assert.That(cursor,Is.EqualTo(ix.Length));
            Assert.That(t.shadowBatch.shadow.shadowCastingMode,Is.EqualTo(ShadowCastingMode.ShadowsOnly));
            Assert.That(t.shadowBatch.source.shadowCastingMode,Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(t.collision.sharedMesh,Is.Not.SameAs(proxy));
        }
    }
    [Test] public void ArenaVisualBudgetIsPrebakedAndContainsRealGlacialLods(){
        var c=Load();
        foreach(var entry in c.arenas){
            var budget=entry.prefab.GetComponent<BrawlArcano.Gameplay.ArenaVisualBudget>();
            Assert.That(budget,Is.Not.Null,entry.spec.id);Assert.That(budget.Baked,Is.True);
        }
        Assert.That(c.Arena("forest").prefab.GetComponent<BrawlArcano.Gameplay.ArenaVisualBudget>().EligibleDetails,Is.GreaterThan(200));
        Assert.That(c.Arena("glacier").prefab.GetComponent<BrawlArcano.Gameplay.ArenaVisualBudget>().LodCandidates,Is.EqualTo(5));
    }
    [Test] public void GraphicsPresetsRetainIdentityAndUseIndependentBudgets(){
        var names=new[]{"ArcaneURPPotato","ArcaneURPMedium","ArcaneURP"};
        UniversalRendererData overlay=null;
        for(int i=0;i<names.Length;i++){
            var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ProjectBuilder.Baked+"Settings/"+names[i]+".asset");
            Assert.That(asset,Is.Not.Null);
            Assert.That(asset.renderScale,Is.EqualTo(new[]{.65f,.83f,1f}[i]).Within(.001f));
            Assert.That(asset.mainLightShadowmapResolution,Is.EqualTo(new[]{512,1024,2048}[i]));
            var list=new SerializedObject(asset).FindProperty("m_RendererDataList");
            Assert.That(list.arraySize,Is.EqualTo(2));
            var world=(UniversalRendererData)list.GetArrayElementAtIndex(0).objectReferenceValue;
            var view=(UniversalRendererData)list.GetArrayElementAtIndex(1).objectReferenceValue;
            if(i==0)overlay=view;else Assert.That(view,Is.SameAs(overlay));
            Assert.That(world.rendererFeatures.OfType<BrawlArcano.Art.FinalPigmentFeature>().Single().isActive,Is.True);
            Assert.That(view.rendererFeatures.OfType<BrawlArcano.Art.FinalPigmentFeature>().Single().isActive,Is.True);
            Assert.That(world.rendererFeatures.OfType<FullScreenPassRendererFeature>().Single(x=>x.name=="Biome aerial perspective").isActive,Is.True);
            Assert.That(world.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().Single().isActive,Is.EqualTo(i!=0));
        }
    }
    [Test] public void BatchedPavingKeepsPerTrianglePigmentAndSpecialSlots(){
        var catalog=Load();
        foreach(var id in new[]{"island","traps"}){
            var arena=catalog.Arena(id).prefab.GetComponent<ArenaRuntime>();
            int seen=0;
            foreach(var tile in arena.terrain)foreach(var mesh in tile.stages){
                int[] empty=id=="island"?new[]{1,7,8,9}:new[]{1,4};
                foreach(int slot in empty)Assert.That(mesh.GetIndexCount(slot),Is.EqualTo(0),mesh.name);
                var color=mesh.colors;var indices=mesh.GetTriangles(0);
                for(int i=0;i<indices.Length;i+=3){
                    float a=color[indices[i]].a;
                    if(a>.01f)seen++;
                    if(color[indices[i+1]].a!=a||color[indices[i+2]].a!=a)
                        Assert.Fail(mesh.name+" has a blended palette index within a triangle");
                }
            }
            Assert.That(seen,Is.GreaterThan(0),id+" still contains varied paving pigments");
        }
    }
    [Test] public void ExactStagePackingPreservesAttributeSeamsAndTriangles(){
        var mesh=new Mesh();
        try{
            mesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.zero,Vector3.right,Vector3.up};
            mesh.normals=Enumerable.Repeat(Vector3.forward,6).ToArray();
            mesh.tangents=Enumerable.Repeat(new Vector4(1,0,0,1),6).ToArray();
            mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.zero,Vector2.right,Vector2.up};
            mesh.colors=new[]{Color.white,Color.white,Color.white,Color.red,Color.white,Color.white};
            mesh.subMeshCount=2;mesh.SetTriangles(new[]{0,1,2},0);mesh.SetTriangles(new[]{3,4,5},1);
            var b=mesh.bounds;
            Assert.That(ExactMeshPacking.Pack(mesh),Is.EqualTo(2));
            Assert.That(mesh.vertexCount,Is.EqualTo(4));
            Assert.That(mesh.GetIndexCount(0),Is.EqualTo(3));Assert.That(mesh.GetIndexCount(1),Is.EqualTo(3));
            Assert.That(mesh.bounds,Is.EqualTo(b));
            Assert.That(mesh.colors[mesh.GetTriangles(1)[0]],Is.EqualTo(Color.red));
            Assert.That(mesh.colors[mesh.GetTriangles(0)[0]],Is.EqualTo(Color.white));
        }finally{Object.DestroyImmediate(mesh);}
    }
    [Test] public void SanctuaryCoursesAndScannedFootingsBelongToSectors(){
        var c=Load();var a=c.Arena("traps").prefab.GetComponent<ArenaRuntime>();
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        var middle=a.terrain.Where(t=>t.WorldCenter.magnitude<21).ToArray();
        Assert.That(middle.Average(t=>t.visualSlabCount),Is.GreaterThan(20),"Staggered stone courses preserve the full-sized physical sector");
        var tile=middle.First(t=>!t.reinforced&&t.visualSlabCount>20);
        var mesh=tile.stages[0];
        Assert.That(mesh.colors.Length,Is.EqualTo(mesh.vertexCount));
        Assert.That(mesh.colors.Any(x=>x.r>.9f),Is.True);
        Assert.That(a.terrain.Sum(t=>(long)t.stages[0].GetIndexCount(5)),Is.GreaterThan(200)); // real gold engravings remain owner mesh
        Assert.That(tile.collision.sharedMesh,Is.Not.SameAs(mesh));
        Assert.That(art.Material("SanctuaryPaving").shader.name,Is.EqualTo("BrawlArcano/CitadelPaving"));
        foreach(var key in new[]{"_BaseMap","_BumpMap","_StoneSurface","_MossMap","_MossNormal","_MossSurface"})Assert.That(art.Material("SanctuaryPaving").GetTexture(key),Is.Not.Null);
        var cuts=a.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · lib_volcanic_cliff_cut_")).ToArray();
        Assert.That(cuts.Length,Is.EqualTo(12));
        foreach(var cut in cuts){
            var mf=cut.GetComponentInChildren<MeshFilter>(true);var mean=Vector3.zero;var normals=mf.sharedMesh.normals;
            foreach(var normal in normals)mean+=mf.transform.TransformDirection(normal);
            var radial=new Vector3(cut.position.x,0,cut.position.z).normalized;
            Assert.That(Vector3.Dot(radial,mean/normals.Length),Is.GreaterThan(0));
            Assert.That(mf.GetComponent<MeshRenderer>().sharedMaterial.name,Is.EqualTo("SanctuaryBedrockScan"));
            Assert.That(cut.GetComponentInParent<TerrainTile>(true),Is.Not.Null);
            Assert.That(cut.GetComponentsInChildren<Collider>(true),Is.Empty);
        }
        var lanterns=a.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Pier wall lantern"||r.name=="Ritual wall brazier").ToArray();
        Assert.That(lanterns.Length,Is.EqualTo(6));
        foreach(var lantern in lanterns){
            Assert.That(lantern.bounds.size.magnitude,Is.LessThan(1.3f),"Wall-mounted bowl must be metric even under FBX stage scale");
            Assert.That(lantern.GetComponentInParent<StructureView>(true),Is.Not.Null);
            Assert.That(lantern.GetComponent<Collider>(),Is.Null);
        }
        Assert.That(a.terrain.Length,Is.EqualTo(87));Assert.That(a.structures.Length,Is.EqualTo(27));
    }
    [Test] public void VolcanicMatterHasActualReliefAndClearHazardMaterials(){
        var c=Load();
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        var volcano=c.Arena("volcano").prefab.GetComponent<ArenaRuntime>();
        for(int i=1;i<=3;i++)Assert.That(art.Model("lib_volcanic_cliff_cut_"+i),Is.Not.Null);
        var lava=art.Material("MoltenLava");
        Assert.That(lava.GetFloat("_Cooling"),Is.InRange(.55f,.85f));
        Assert.That(lava.GetTexture("_RockNormal"),Is.Not.Null);
        Assert.That(lava.GetTexture("_RockSurface"),Is.Not.Null);
        var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(lava.GetTexture("_FlowMap")));
        Assert.That(importer.sRGBTexture,Is.False);
        Assert.That(art.Material("MoltenCaldera").GetFloat("_Basin"),Is.EqualTo(1));
        Assert.That(art.Material("MoltenFissure").GetFloat("_Rim"),Is.EqualTo(1));
        var basin=volcano.GetComponentsInChildren<MeshFilter>(true).Single(m=>m.name.StartsWith("Caldera drainage"));
        Assert.That(basin.sharedMesh.bounds.size.y,Is.GreaterThan(1.5f));
        Assert.That(basin.GetComponent<Collider>(),Is.Null);
        var cuts=volcano.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · lib_volcanic_cliff_cut_")).ToArray();
        Assert.That(cuts.Length,Is.EqualTo(18));
        foreach(var cut in cuts){
            Assert.That(cut.GetComponentInParent<TerrainTile>(true),Is.Not.Null);
            Assert.That(cut.GetComponentsInChildren<Collider>(true),Is.Empty);
            var ren=cut.GetComponentsInChildren<MeshRenderer>(true).Single();
            Assert.That(ren.sharedMaterial.name,Is.EqualTo("VolcanicCliffScan"));
            var mf=ren.GetComponent<MeshFilter>();
            var mean=Vector3.zero;var normals=mf.sharedMesh.normals;
            foreach(var n in normals)mean+=mf.transform.TransformDirection(n);
            var radial=new Vector3(cut.position.x,0,cut.position.z).normalized;
            Assert.That(Vector3.Dot(radial,mean/normals.Length),Is.GreaterThan(0),"Scanned face must point out of its backing geology");
            Assert.That(ren.bounds.max.y,Is.LessThan(.3f),"Relief stays below the walking lip");
        }
        foreach(var a in c.arenas)foreach(var mf in a.prefab.GetComponentsInChildren<MeshFilter>(true)){
            if(!mf.name.StartsWith("Open bronze-capped volcanic vault")&&!mf.name.StartsWith("Ancient outer vault")&&!mf.name.StartsWith("Open voussoir vault"))continue;
            Assert.That(mf.GetComponent<MeshRenderer>().sharedMaterials.Length,Is.EqualTo(mf.sharedMesh.subMeshCount),a.spec.id+" shared vault material slots");
        }
        var cascades=volcano.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Incandescent cascade")).ToArray();
        Assert.That(cascades.Length,Is.EqualTo(6));
        foreach(var g in cascades){
            Assert.That(g.GetComponentInParent<TerrainTile>(true),Is.Not.Null);
            Assert.That(g.GetComponent<Collider>(),Is.Null);
            Assert.That(g.GetComponent<MeshRenderer>().bounds.max.y,Is.LessThan(1f));
        }
    }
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
        Assert.That(art.models.Count(m=>m.key.StartsWith("lib_")),Is.EqualTo(91));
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
    [Test] public void CelestialKeysMatchAuthoredSkyAndVisibleLandmarks(){
        var c=Load();
        foreach(var id in new[]{"island","forest","sky","glacier"}){
            var look=BiomeLook.For(id);
            Assert.That(look.LightOrigin,Is.EqualTo("panorama"));
            Assert.That(Vector3.Angle(look.KeySource,BiomeLook.PanoramaDirection(look.PanoramaEmitter,look.PanoramaRotation)),Is.LessThan(.1f),id);
        }
        var volcano=BiomeLook.For("volcano");
        Assert.That(Vector3.Angle(volcano.KeySource,BiomeLook.VolcanoCrater.normalized),Is.LessThan(.1f));
        var moon=c.Arena("traps").prefab.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Crater-textured moon above sanctuary");
        Assert.That(Vector3.Distance(moon.position,BiomeLook.SanctuaryMoonPosition),Is.LessThan(.01f));
        Assert.That(Vector3.Angle(BiomeLook.For("traps").KeySource,moon.position.normalized),Is.LessThan(.1f));
    }
    [Test] public void SkyDistrictsAreLayeredAndWaterBelongsToCarvedDrains(){
        var c=Load();var asset=c.Arena("sky");var sky=asset.prefab.GetComponent<ArenaRuntime>();
        var districts=sky.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · sky_scenic_island_")).ToArray();
        Assert.That(districts.Length,Is.EqualTo(18));
        Assert.That(districts.GroupBy(t=>t.name).Select(g=>g.Count()),Is.All.EqualTo(6));
        var altitudes=new List<float>();int waterfalls=0;
        foreach(var district in districts){
            var renderers=district.GetComponentsInChildren<Renderer>(true);
            var mouth=renderers.Single(r=>r.name=="SkySpillwayMouth");
            altitudes.Add(mouth.bounds.center.y);
            Assert.That(renderers.Any(r=>r.sharedMaterials.Any(m=>m&&m.name=="SkyStratum")),Is.True);
            Assert.That(district.GetComponentsInChildren<Collider>(true),Is.Empty);
            Assert.That(renderers.All(r=>r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off),Is.True);
            foreach(var r in renderers){
                var b=r.bounds;
                var nearest=new Vector2(Mathf.Max(0,Mathf.Abs(b.center.x)-b.extents.x),Mathf.Max(0,Mathf.Abs(b.center.z)-b.extents.z));
                Assert.That(nearest.magnitude,Is.GreaterThan(asset.spec.radius+4),r.name+" intrudes on the play area");
            }
            foreach(var stream in district.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Scenic waterfall"))){
                waterfalls++;
                Assert.That(Vector3.Distance(stream.position,mouth.bounds.center),Is.LessThan(.6f));
                Assert.That(stream.GetComponent<MeshRenderer>().sharedMaterial.name,Is.EqualTo("SkyCascade"));
            }
        }
        Assert.That(waterfalls,Is.EqualTo(6));
        Assert.That(altitudes.Count(y=>y<14),Is.EqualTo(6));
        Assert.That(altitudes.Count(y=>y>30),Is.GreaterThanOrEqualTo(6));
        foreach(var arena in c.arenas.Where(a=>a.spec.id!="sky")){
            Assert.That(arena.prefab.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="SkySpillwayMouth"),Is.False);
        }
    }
    [Test] public void BiomePrefabContracts(){
        var c=Load();var forest=c.Arena("forest").prefab.GetComponent<ArenaRuntime>();var sky=c.Arena("sky").prefab.GetComponent<ArenaRuntime>();
        Assert.That(forest.structures.Count(s=>s.spec.id.StartsWith("s")),Is.EqualTo(88));
        Assert.That(forest.structures.Length,Is.EqualTo(98));
        Assert.That(forest.terrain.Length,Is.GreaterThan(150));
        Assert.That(forest.structures.Where(s=>s.spec.kind=="tree"||s.spec.kind=="bigtree").All(s=>s.HasStages&&s.ruin),Is.True);
        Assert.That(forest.GetComponentsInChildren<LinkedArch>().Length,Is.EqualTo(3));
        Assert.That(forest.structures.Count(x=>x.spec.id.StartsWith("forest_ancient_tree")),Is.EqualTo(2));
        var oak=forest.structures.Single(x=>x.spec.id=="forest_ancient_tree");
        Assert.That(oak.top.GetComponentsInChildren<Renderer>(true).Length,Is.GreaterThanOrEqualTo(2),"Real wood and leaf crown share top stage");
        Assert.That(forest.terrain.Sum(t=>(long)t.stages[0].GetIndexCount(4)),Is.GreaterThan(200),"Moss patches and leaf litter are part of the actual floor");
        var groves=forest.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · forest_grove_")).ToArray();
        Assert.That(groves.Length,Is.EqualTo(18));Assert.That(groves.All(g=>g.GetComponentsInChildren<Collider>(true).Length==0&&g.GetComponentsInChildren<MeshFilter>(true).Length==1),Is.True);
        long tris=0;foreach(var f in forest.GetComponentsInChildren<MeshFilter>(true)){var mesh=f.sharedMesh;if(mesh)for(int k=0;k<mesh.subMeshCount;k++)tris+=(long)mesh.GetIndexCount(k)/3;}
        Assert.That(tris,Is.LessThan(1350000),"Keep forest geometry below previous 1.96M triangle scene budget");
        Assert.That(sky.structures.Count(s=>s.spec.id.StartsWith("s")&&!s.spec.id.StartsWith("sky_")),Is.EqualTo(17));
        Assert.That(sky.platforms.Length,Is.EqualTo(4));
        Assert.That(sky.terrain.All(t=>t.localCoordinates),Is.True);
        Assert.That(sky.platforms.All(p=>p.GetComponentsInChildren<TerrainTile>().Length>0),Is.True);
        Assert.That(sky.GetComponentsInChildren<LinkedArch>().Length,Is.EqualTo(5));
        Assert.That(sky.structures.Length,Is.EqualTo(29));
        Assert.That(sky.terraces.Count(c=>c.GetComponentInParent<TerrainTile>(true)==null),Is.EqualTo(3));
        Assert.That(sky.terraces.Length,Is.GreaterThan(20));Assert.That(sky.terraces.All(c=>c is MeshCollider&&((MeshCollider)c).sharedMesh==c.GetComponent<MeshFilter>().sharedMesh),Is.True);
        Assert.That(sky.terrain.All(t=>t.stages[0].subMeshCount==9),Is.True);
        Assert.That(sky.terrain.Sum(t=>(long)t.stages[0].GetIndexCount(7)),Is.GreaterThan(200),"Continuous geological strata");
        var vapor=sky.GetComponentsInChildren<SkyCloudSea>(true);
        Assert.That(vapor.Length,Is.EqualTo(1));Assert.That(vapor[0].GetComponentsInChildren<Collider>(true),Is.Empty);
        Assert.That(vapor[0].GetComponentsInChildren<Renderer>(true),Is.Empty,"No opaque proxy cloud meshes");
        Assert.That(sky.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Biome · sky_scenic_island_")),Is.EqualTo(18));
        Assert.That(sky.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Scenic waterfall")),Is.EqualTo(6));
        var systems=sky.GetComponentsInChildren<SkyWinchMotion>(true);Assert.That(systems.Length,Is.EqualTo(4));
        foreach(var system in systems){
            Assert.That(system.owner.HasStages&&system.owner.collision,Is.True);
            Assert.That(system.anchor.GetComponentInParent<FloorMover>(true),Is.SameAs(system.carrier));
            Assert.That(system.wheel.IsChildOf(system.owner.top),Is.True);
            Assert.That(system.cable.GetComponentsInChildren<Collider>(true),Is.Empty);
        }
        var ivy=sky.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · sky_hanging_ivy_")).ToArray();
        Assert.That(ivy.Length,Is.GreaterThanOrEqualTo(20));
        Assert.That(ivy.All(t=>t.GetComponentInParent<TerrainTile>(true)),Is.True);
        Assert.That(sky.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Falling spring")),Is.EqualTo(5));
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        Assert.That(art.skyDay&&art.skyForest&&art.skyNight&&art.skyStorm&&art.skyRuins,Is.True);
        Assert.That(art.skyRuins,Is.Not.SameAs(art.skyDay));
        Assert.That(art.Model("sky_cloud_bank_1"),Is.Null,"Retired solid cloud assets");
        Assert.That(art.skyCloudVolume,Is.SameAs(vapor[0].density));
        Assert.That(art.skyCloudVolume.width==64&&art.skyCloudVolume.height==64&&art.skyCloudVolume.depth==64,Is.True);
        Assert.That(art.skyCloudVolume.mipmapCount,Is.GreaterThan(1));
        Assert.That(art.skyCloudVolume.wrapMode,Is.EqualTo(TextureWrapMode.Repeat));
        Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsSRGBFormat(art.skyCloudVolume.graphicsFormat),Is.False);
        var voxels=art.skyCloudVolume.GetPixels32();Assert.That(voxels.Select(p=>p.r).Distinct().Count(),Is.GreaterThan(100));
        var limestone=AssetImporter.GetAtPath(ProjectBuilder.Generated+"Textures/sky_limestone_albedo.png") as TextureImporter;
        Assert.That(limestone,Is.Not.Null);Assert.That(limestone.wrapModeU,Is.EqualTo(TextureWrapMode.Repeat));Assert.That(limestone.wrapModeV,Is.EqualTo(TextureWrapMode.Repeat));Assert.That(limestone.mipmapEnabled,Is.True);
        var panorama=AssetImporter.GetAtPath(ProjectBuilder.Generated+"Textures/sky_ruins_clouds.png") as TextureImporter;
        Assert.That(panorama.wrapModeV,Is.EqualTo(TextureWrapMode.Clamp));Assert.That(panorama.mipmapEnabled,Is.False);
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
        Assert.That(glacier.terrain.All(t=>t.stages[0].colors.Length==t.stages[0].vertexCount),Is.True);
        var weights=glacier.terrain.SelectMany(t=>t.stages[0].colors).Select(c=>c.r).ToArray();
        Assert.That(weights.Max()-weights.Min(),Is.GreaterThan(.5f));
        Assert.That(massifs.All(t=>t.GetComponentsInChildren<MeshFilter>(true).Any(m=>m.sharedMesh.HasVertexAttribute(VertexAttribute.Color))),Is.True);
        var seracs=glacier.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Biome · glacier_serac_")).ToArray();
        Assert.That(seracs.Length,Is.EqualTo(12));
        Assert.That(seracs.All(t=>t.GetComponentsInChildren<Collider>(true).Length==0&&new Vector2(t.position.x,t.position.z).magnitude>35),Is.True);
        Assert.That(glacier.terraces.Length,Is.GreaterThan(0));
        Assert.That(glacier.terraces.All(t=>t.GetComponentInParent<TerrainTile>(true)&&t is MeshCollider m&&m.sharedMesh==t.GetComponent<MeshFilter>().sharedMesh),Is.True);
        Assert.That(art.Material("GlacierRitualStone").GetFloat("_Seal"),Is.GreaterThan(.5f));

        Assert.That(volcano.structures.Count(s=>s.spec.id.StartsWith("s")),Is.EqualTo(18));Assert.That(volcano.terrain.Any(t=>t.stages[0].subMeshCount==9&&t.stages[0].GetIndexCount(7)>0),Is.True);
        Assert.That(volcano.structures.Single(s=>s.spec.id=="volcano_sanctuary").HasStages,Is.True);
        Assert.That(volcano.structures.Length,Is.EqualTo(23));
        Assert.That(volcano.GetComponentsInChildren<LinkedArch>().Length,Is.EqualTo(2));
        Assert.That(art.Model("hero_volcano_gateway"),Is.Not.Null);
        Assert.That(art.Model("volcano_active_caldera"),Is.Not.Null);
        Assert.That(art.Material("MoltenLava").GetTexture("_FlowMap"),Is.Not.Null);
        Assert.That(art.Material("MoltenRim").GetFloat("_Rim"),Is.EqualTo(1));
        Assert.That(volcano.terrain.Sum(t=>(long)t.stages[0].GetIndexCount(8)),Is.GreaterThan(200));
        // Confirm all nine canonical lava pools have visual coverage equal to
        // their authoritative area, and neither pavement nor hot rim leaks.
        double lavaArea=0;
        var hazards=c.Arena("volcano").spec.hazards;
        Assert.That(hazards.Length,Is.EqualTo(9));
        foreach(var tile in volcano.terrain){
            var mesh=tile.stages[0];var vertices=mesh.vertices;
            for(int m=0;m<9;m++){
                if(m!=0&&m!=1&&m!=7&&m!=8)continue;
                var triangles=mesh.GetTriangles(m);
                for(int j=0;j<triangles.Length;j+=3){
                    var v=vertices[triangles[j]];var w=vertices[triangles[j+1]];var u=vertices[triangles[j+2]];
                    var center=(v+w+u)/3;var point=new Vector2(center.x,center.z);
                    bool inside=hazards.Any(h=>Vector2.Distance(point,new Vector2(h.x,h.z))<h.r-.025f);
                    if(m<2){Assert.That(inside,Is.False,"No visually safe stone in a lava pool");continue;}
                    Assert.That(hazards.Any(h=>Vector2.Distance(point,new Vector2(h.x,h.z))<=h.r+.001f),Is.True,"No dangerous magma drawn outside the pool");
                    if(m==7)lavaArea+=Mathf.Abs((w.x-v.x)*(u.z-v.z)-(w.z-v.z)*(u.x-v.x))*.5f;
                }
            }
        }
        Assert.That(lavaArea,Is.EqualTo(hazards.Sum(h=>Mathf.PI*h.r*h.r)).Within(1.2),"Lava mesh area versus nine canonical circles");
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
    [Test] public void SelectedWizardRigAndArticulatedSceptrePreserveCapsule(){
        var a=AssetDatabase.LoadAssetAtPath<GameObject>(ProjectBuilder.Baked+"Prefabs/ArcaneFamiliar.prefab");
        var actor=a.GetComponent<BrawlArcano.Player.ArcaneActor>();
        Assert.That(actor.visual.GetComponentsInChildren<Collider>(true).Length,Is.Zero);
        var ts=actor.visual.GetComponentsInChildren<Transform>(true);
        foreach(var name in new[]{"hero_mineral_familiar","BrowL","BrowR","FootL","FootR","CapeTip","StaffCore","StaffOrbitA","StaffOrbitB"})
            Assert.That(ts.Any(t=>t.name==name),Is.True,name);
        var head=ts.Single(t=>t.name=="Head");
        var face=(ts.Single(t=>t.name=="EyeL").position+ts.Single(t=>t.name=="EyeR").position)*.5f-head.position;
        face.y=0;Assert.That(Vector3.Dot(face.normalized,a.transform.forward),Is.GreaterThan(.98f),"Visible gaze aligned to actual actor forward");
        Assert.That(a.GetComponent<CharacterController>().radius,Is.EqualTo(.45f));
        Assert.That(actor.staffRelic,Is.Not.Null);
        var staffScale=actor.staffRelic.transform.lossyScale;
        Assert.That(staffScale.x,Is.EqualTo(.90f).Within(.015f));
        Assert.That(staffScale.y,Is.EqualTo(.90f).Within(.015f));
        Assert.That(staffScale.z,Is.EqualTo(.90f).Within(.015f));
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        Assert.That(art.Model("hero_mineral_familiar"),Is.Not.Null);Assert.That(art.Model("hero_staff_world"),Is.Not.Null);
        Assert.That(art.models.Any(m=>m.key.Contains("Goblin")||m.key.Contains("goblin")),Is.False,"Reserved goblin source is not a player asset");
        Assert.That(art.Material("MineralTeamWool").GetTexture("_BumpMap"),Is.Not.Null);
        Assert.That(art.Material("MineralSkin").GetTexture("_BaseMap"),Is.Not.Null);
    }
    [Test] public void KeeperStaffMaterialsPivotsAndSixGestures(){
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        var fp=art.Model("hero_staff_fp");var world=art.Model("hero_staff_world");
        foreach(var n in new[]{"StaffCore","StaffOrbitA","StaffOrbitB","StaffPendant","StaffGripPalm","StaffFinger0","StaffFinger1","StaffFinger2","StaffThumb","StaffSleeve"})
            Assert.That(fp.GetComponentsInChildren<Transform>(true).Count(t=>t.name==n),Is.EqualTo(1),n);
        Assert.That(world.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="StaffGripPalm"),Is.False);
        foreach(var key in new[]{"StaffWood","StaffBronze","StaffGoldEdge","StaffPatina","StaffLeather"}){
            var m=art.Material(key);Assert.That(m,Is.Not.Null,key);
            Assert.That(m.GetTexture("_BaseMap"),Is.Not.Null);Assert.That(m.GetTexture("_BumpMap"),Is.Not.Null);Assert.That(m.GetTexture("_MetallicGlossMap"),Is.Not.Null);
        }
        Assert.That(art.Material("StaffCrystal").HasProperty("_Pulse"),Is.True);
        var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ProjectBuilder.Baked+"Settings/ArcaneURP.asset");
        Assert.That(urp.rendererDataList.Length,Is.EqualTo(2));
        var overlay=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ProjectBuilder.Baked+"Settings/ArcaneViewmodelRenderer.asset");
        Assert.That(overlay.rendererFeatures.Count,Is.EqualTo(1));
        Assert.That(overlay.rendererFeatures[0],Is.TypeOf<BrawlArcano.Art.FinalPigmentFeature>(),"Only resolving camera applies the pigment; no duplicate atmosphere or SSAO");
        Assert.That(BrawlArcano.VFX.ElementalArt.ProjectilePresentationScale(1.5f,0),Is.LessThan(.15f));
        Assert.That(BrawlArcano.VFX.ElementalArt.ProjectilePresentationScale(1.5f,10),Is.EqualTo(1));
        var gestures=new System.Collections.Generic.HashSet<BrawlArcano.Player.StaffGesture>();
        foreach(var s in Load().spells){
            var m=new BrawlArcano.Player.ViewmodelMotion();m.Cast(s.spec);m.Input(new Vector2(1000,-800));
            gestures.Add(m.Gesture);float pulse=0;
            for(int i=0;i<52;i++){
                var f=m.Step(1f/120,new Vector3(7,-5,4),i<10||i>20,i>32);
                pulse=Mathf.Max(pulse,f.CastPulse);
                Assert.That(f.Offset.x,Is.InRange(-.074f,.111f));Assert.That(f.Offset.y,Is.InRange(-.141f,.121f));Assert.That(f.Offset.z,Is.InRange(-.211f,.091f));
                Assert.That(f.Euler.x,Is.InRange(-24.1f,23.1f));Assert.That(f.Grip,Is.InRange(0f,1f));
            }
            Assert.That(pulse,Is.GreaterThan(.5f));
        }
        Assert.That(gestures.Count,Is.EqualTo(6));
        var a=new BrawlArcano.Player.ViewmodelMotion();var b=new BrawlArcano.Player.ViewmodelMotion();
        a.Input(new Vector2(20,10));b.Input(new Vector2(20,10));
        for(int i=0;i<30;i++)a.Step(1f/60,Vector3.zero,true,false);
        for(int i=0;i<60;i++)b.Step(1f/120,Vector3.zero,true,false);
        Assert.That(Vector3.Distance(a.Current.Offset,b.Current.Offset),Is.LessThan(.001f));
    }
    [Test] public void BiomeLookHasOnePermanentFinishAndSixPrefilteredEnvironments(){
        var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ProjectBuilder.Baked+"Settings/ArcaneRenderer.asset");
        Assert.That(renderer.rendererFeatures.Count(x=>x is ScreenSpaceAmbientOcclusion&&x.isActive),Is.EqualTo(1));
        var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ProjectBuilder.Baked+"Settings/ArcaneURP.asset");
        Assert.That(urp.supportsSoftShadows,Is.True);Assert.That(urp.shadowCascadeCount,Is.EqualTo(3));
        var passes=renderer.rendererFeatures.OfType<FullScreenPassRendererFeature>().ToArray();
        Assert.That(passes.Count(x=>x.name=="Permanent pigment finish"&&x.isActive),Is.EqualTo(1));
        var haze=passes.Single(x=>x.name=="Biome aerial perspective");
        Assert.That(haze.isActive,Is.True);Assert.That(haze.requirements,Is.EqualTo(ScriptableRenderPassInput.Depth));
        Assert.That(haze.injectionPoint,Is.EqualTo(FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingTransparents));
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        Assert.That(art.reflections.Length,Is.EqualTo(6));
        Assert.That(art.reflections.Select(r=>r.cube).Distinct().Count(),Is.EqualTo(6));
        foreach(var arena in Load().arenas){
            var look=BiomeLook.For(arena.spec.id);var cube=art.Reflection(arena.spec.id);
            Assert.That(look.Id,Is.EqualTo(arena.spec.id));Assert.That(look.KeyEnergy,Is.GreaterThan(look.FillEnergy*2));
            Assert.That(look.Mist.w,Is.LessThan(.5f));Assert.That(cube,Is.Not.Null);
            Assert.That(cube.mipmapCount,Is.GreaterThan(1));Assert.That(cube.width,Is.LessThanOrEqualTo(128));
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(cube));
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);
            Assert.That(settings.cubemapConvolution,Is.EqualTo(TextureImporterCubemapConvolution.Specular));
        }
    }
    [Test] public void ForestSurfaceContainsRealCurvedPathsRootCollidersAndFourTextureWeights(){
        var forest=Load().Arena("forest").prefab.GetComponent<ArenaRuntime>();
        Assert.That(forest.structures.Count(s=>s.spec.id.StartsWith("forest_ward_")),Is.EqualTo(2));
        Assert.That(forest.structures.Where(s=>s.spec.id.StartsWith("forest_ward_")).All(s=>s.spec.kind=="crystal"&&s.HasStages&&s.collision),Is.True);
        var art=AssetDatabase.LoadAssetAtPath<BrawlArcano.Art.ArtCatalog>(ProjectBuilder.Baked+"Data/ArtCatalog.asset");
        Assert.That(art.Material("ForestGroundBlend").shader.name,Is.EqualTo("BrawlArcano/ForestGroundBlend"));
        Assert.That(art.Model("hero_forest_crystal"),Is.Not.Null);
        var roots=forest.GetComponentsInChildren<ForestRootSurface>(true);
        Assert.That(roots.Length,Is.GreaterThanOrEqualTo(7));
        Assert.That(roots.Any(r=>!r.owner.reinforced),Is.True);
        foreach(var root in roots){
            Assert.That(root.GetComponentInParent<TerrainTile>(true),Is.SameAs(root.owner));
            Assert.That(root.surface.sharedMesh,Is.SameAs(root.intact));
            Assert.That(root.collision.sharedMesh,Is.SameAs(root.intact));
            Assert.That(root.fractured.GetIndexCount(0),Is.LessThan(root.intact.GetIndexCount(0)));
            Assert.That(forest.terraces.Contains(root.collision),Is.True);
        }
        double Area(Mesh mesh,int index,float min,float max){
            var v=mesh.vertices;var ids=mesh.GetTriangles(index);double sum=0;
            for(int i=0;i<ids.Length;i+=3){
                var a=v[ids[i]];var b=v[ids[i+1]];var c=v[ids[i+2]];var mid=(a+b+c)/3;
                float r=new Vector2(mid.x,mid.z).magnitude;
                if(r>=min&&r<max)sum+=Mathf.Abs(Vector3.Cross(b-a,c-a).y)*.5;
            }
            return sum;
        }
        var meshes=forest.terrain.Select(t=>t.stages[0]).ToArray();
        Assert.That(meshes.All(m=>m.subMeshCount==9&&m.colors.Length==m.vertexCount),Is.True);
        double inside=meshes.Sum(m=>Area(m,0,0,4.5f)+Area(m,1,0,4.5f))/meshes.Sum(m=>Area(m,2,0,4.5f));
        double outside=meshes.Sum(m=>Area(m,0,7,12)+Area(m,1,7,12))/meshes.Sum(m=>Area(m,2,7,12));
        Assert.That(inside,Is.GreaterThan(.70),"Retain engraved ritual court");
        Assert.That(outside,Is.LessThan(.48),"No wall-to-wall paving in woodland banks");
        Assert.That(meshes.Sum(m=>(long)m.GetIndexCount(7)),Is.GreaterThan(3000),"Stage-owned grass");
        Assert.That(meshes.Sum(m=>(long)m.GetIndexCount(8)),Is.GreaterThan(100),"Actual low flowers");
    }
}
