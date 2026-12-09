using NUnit.Framework;
using UnityEngine;
using BrawlArcano.Art;

public sealed class ArtCatalogDamageKitTests {
    [Test] public void Model_NullSafeWhenModelsUnset(){
        var cat=ScriptableObject.CreateInstance<ArtCatalog>();
        Assert.That(cat.Model(null),Is.Null);
        Assert.That(cat.Model(""),Is.Null);
        Assert.That(cat.Model("missing_hero"),Is.Null);
        // damage_* may resolve from Resources when kits are imported; must not throw.
        Assert.DoesNotThrow(()=>cat.Model("damage_column"));
        Object.DestroyImmediate(cat);
    }

    [Test] public void Model_PrefersExplicitCatalogEntry(){
        var cat=ScriptableObject.CreateInstance<ArtCatalog>();
        var go=new GameObject("explicit_damage_column");
        cat.models=new[]{new ModelEntry{key="damage_column",model=go}};
        Assert.That(cat.Model("damage_column"),Is.SameAs(go));
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(cat);
    }
}
