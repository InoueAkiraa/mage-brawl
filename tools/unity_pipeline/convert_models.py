"""Blender background conversion. Keeps source GLBs, writes FBX for Unity's native importer."""
import bpy
import json
import math
import sys
from pathlib import Path
from mathutils import Vector

def stats():
    deps = bpy.context.evaluated_depsgraph_get()
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    if not meshes: raise ValueError("No meshes")
    verts=[]; tris=0; uv=True; mats=set(); bones=[]; degenerates=0; weights=0; unweighted=0; normals_finite=True; uv_finite=True; pivots=[]
    for obj in meshes:
        ev=obj.evaluated_get(deps); mesh=ev.to_mesh()
        mesh.calc_loop_triangles(); tris+=len(mesh.loop_triangles)
        uv=uv and bool(mesh.uv_layers)
        degenerates+=sum(1 for t in mesh.loop_triangles if t.area<=1e-10)
        normals_finite=normals_finite and all(math.isfinite(float(c)) for v in mesh.vertices for c in v.normal)
        uv_finite=uv_finite and all(math.isfinite(float(c)) for layer in mesh.uv_layers for loop in layer.data for c in loop.uv)
        pivots.append([round(float(x),6) for x in obj.matrix_world.translation])
        if any(mod.type=="ARMATURE" for mod in obj.modifiers):
            weights+=len(obj.data.vertices)
            unweighted+=sum(1 for v in obj.data.vertices if not any(g.weight>1e-6 for g in v.groups))
        mats.update(m.name for m in obj.data.materials if m)
        verts.extend(obj.matrix_world @ Vector(v) for v in obj.bound_box)
        ev.to_mesh_clear()
    for obj in bpy.context.scene.objects:
        if obj.type=="ARMATURE": bones.extend(b.name for b in obj.data.bones)
    mins=[min(float(v[i]) for v in verts) for i in range(3)]
    maxs=[max(float(v[i]) for v in verts) for i in range(3)]
    assert tris>0 and all(math.isfinite(x) for x in mins+maxs) and uv and mats and normals_finite and uv_finite and unweighted==0
    # Blender uses Z up and meters. BBox records this convention.
    return {"triangles":tris,"meshes":len(meshes),"uv":uv,"materials":sorted(mats),
            "bones":sorted(bones),"degenerate_triangles":degenerates,"normals_finite":normals_finite,"uv_finite":uv_finite,"skin_vertices_checked":weights,"unweighted_vertices":unweighted,"pivots_blender_m":pivots,"bounds_blender_m":{"min":mins,"max":maxs}}

def main(source, target, report):
    source,target,report=map(Path,(source,target,report)); target.mkdir(parents=True,exist_ok=True)
    rows=[]
    for path in sorted(source.glob("*.glb")):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.context.scene.unit_settings.system="METRIC"
        bpy.context.scene.unit_settings.scale_length=1
        bpy.ops.import_scene.gltf(filepath=str(path))
        # The glTF importer creates a hidden Icosphere custom bone display shape.
        # It is not source geometry; explicitly remove it before FBX export.
        for obj in list(bpy.context.scene.objects):
            if any(c.name=="glTF_not_exported" for c in obj.users_collection):
                bpy.data.objects.remove(obj,do_unlink=True)
        before=stats()
        out=target/(path.stem+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(out),use_selection=False,
            object_types={"MESH","ARMATURE","EMPTY"}, axis_forward="-Z",axis_up="Y",
            apply_unit_scale=True, add_leaf_bones=False,bake_anim=False,
            use_mesh_modifiers=True,path_mode="AUTO")
        # Reimport every exported model to verify geometry, UV, material names, scale and rig.
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(out))
        after=stats()
        assert before["triangles"]==after["triangles"], (path,before,after)
        assert before["bones"]==after["bones"], (path,before["bones"],after["bones"])
        assert set(before["materials"])==set(after["materials"]), (path,before["materials"],after["materials"])
        dims=lambda s:[b-a for a,b in zip(s["bounds_blender_m"]["min"],s["bounds_blender_m"]["max"])]
        assert all(abs(x-y)<max(.02,abs(x)*.025) for x,y in zip(dims(before),dims(after))), (path,dims(before),dims(after))
        rows.append({"source":path.name,"output":out.name,**before,"roundtrip":"pass"})
        print("BRIDGE",path.stem,before["triangles"],"tri",len(before["bones"]),"bones",flush=True)
    report.write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":
    main(*sys.argv[sys.argv.index("--")+1:])
