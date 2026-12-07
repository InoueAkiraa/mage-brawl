"""Export destructible masonry as stage empties with per-stone Block_* children.

Matches docs/reference/citadel-construction-sheet.png: dry-laid ashlar that can
lose individual blocks. Unity MasonryBreakaway prefers these authored pieces so
elemental magic throws real construction stones, not a sliced slab.
"""
from __future__ import annotations
import bpy
from pathlib import Path
from models import Mesh, make_materials

STAGES = ("RuinBase", "DamageLower", "DamageMiddle", "DamageTop")


class StagedMasonry:
    """Collect discrete ashlar Mesh parts under named damage stages."""

    def __init__(self):
        self.parts = {name: [] for name in STAGES}
        self._counts = {name: 0 for name in STAGES}

    def mesh(self, stage: str) -> Mesh:
        if stage not in self.parts:
            raise KeyError(stage)
        self._counts[stage] += 1
        m = Mesh(f"Block_{stage}_{self._counts[stage]:03d}")
        self.parts[stage].append(m)
        return m

    def block(self, stage, center, size, mat, bevel=0.025, angle=0):
        self.mesh(stage).block(center, size, mat, bevel, angle)

    def wedge(self, stage, *args, **kwargs):
        self.mesh(stage).wedge(*args, **kwargs)

    def profile(self, stage, *args, **kwargs):
        self.mesh(stage).profile(*args, **kwargs)

    def tube(self, stage, *args, **kwargs):
        self.mesh(stage).tube(*args, **kwargs)

    def gem(self, stage, *args, **kwargs):
        self.mesh(stage).gem(*args, **kwargs)

    def circle(self, stage, *args, **kwargs):
        self.mesh(stage).circle(*args, **kwargs)

    def add(self, stage, vs, fs, mat, smooth=False):
        self.mesh(stage).add(vs, fs, mat, smooth)

    def counts(self):
        return {k: len(v) for k, v in self.parts.items()}


def export_staged(staged: StagedMasonry, dest: Path, materials=None, material_aliases=None, budget=None):
    """Write an FBX whose Damage* objects are empties parenting Block_* meshes.

    `materials` is ignored after a factory reset — pass `material_aliases` as
    {alias: base_palette_name} so aliases are rebuilt on a fresh scene.
    """
    from convert_models import stats

    bpy.ops.wm.read_factory_settings(use_empty=True)
    mats = make_materials()
    if material_aliases:
        for key, src in material_aliases.items():
            mats[key] = mats[src].copy()
            mats[key].name = key
    roots = {}
    for name in STAGES:
        empty = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(empty)
        roots[name] = empty
    block_total = 0
    for stage, meshes in staged.parts.items():
        parent = roots[stage]
        for m in meshes:
            if not m.v:
                continue
            ob = m.obj(mats)
            # Vertices are already authored in stage space; keep world = local.
            ob.parent = parent
            ob.matrix_parent_inverse.identity()
            block_total += 1
    before = stats()
    dest = Path(dest)
    dest.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(dest),
        object_types={"MESH", "EMPTY"},
        use_selection=False,
        axis_forward="-Z",
        axis_up="Y",
        apply_unit_scale=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(dest))
    after = stats()
    assert before["triangles"] == after["triangles"], (dest.name, before["triangles"], after["triangles"])
    assert after["degenerate_triangles"] == 0
    assert after["uv"] and after["normals_finite"]
    if budget is not None and after["triangles"] > budget:
        raise ValueError(f"{dest.name} triangles {after['triangles']} > budget {budget}")
    # Hierarchy check: stage empties/meshes present; Block_* children exist for damage bands.
    names = {o.name for o in bpy.context.scene.objects}
    for stage in STAGES:
        assert stage in names, f"missing stage {stage} in {dest.name}"
    blocks = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith("Block_")]
    assert len(blocks) >= 4, f"{dest.name} needs authored Block_* children, got {len(blocks)}"
    return {
        "output": dest.name,
        "groups": list(STAGES),
        "blocks": len(blocks),
        "block_counts": staged.counts(),
        "triangles": after["triangles"],
        "degenerate_triangles": 0,
        "uv": after["uv"],
        "normals_finite": after["normals_finite"],
        "materials": after["materials"],
        "roundtrip": "pass",
        "authored_blocks": True,
    }
