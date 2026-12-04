"""Original masonry: split original model into authored height-ordered masonry groups.
No new proprietary assets. Keep intact geometry/UV/materials; reimport verifies FBX.
"""
from pathlib import Path
import bpy,sys,json
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent))
from convert_models import stats
KINDS=("tower","column","arcade","shrine","parapet","ruin","statue","reliquary")
def main(source,out,report):
    source,out,report=map(Path,(source,out,report))
    rows=[]
    for kind in KINDS:
        path=source/(kind+".glb")
        if not path.exists():continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=str(path))
        before=stats()
        lo=before["bounds_blender_m"]["min"][2];hi=before["bounds_blender_m"]["max"][2]
        parts=[]
        # Importer's mesh primitives are separate loose shells. Split only at existing seams.
        objects=[obj for obj in bpy.context.scene.objects if obj.type=="MESH"]
        for obj in objects:
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True);bpy.context.view_layer.objects.active=obj
            bpy.ops.object.mode_set(mode="EDIT");bpy.ops.mesh.select_all(action="SELECT");bpy.ops.mesh.separate(type="LOOSE");bpy.ops.object.mode_set(mode="OBJECT")
            parts.extend(o for o in bpy.context.selected_objects if o.type=="MESH")
        parts=list(dict.fromkeys(parts))
        groups={n:[] for n in ("RuinBase","DamageLower","DamageMiddle","DamageTop")}
        for obj in parts:
            points=[obj.matrix_world @ v.co for v in obj.data.vertices]
            if not points:continue
            low=min(p.z for p in points);high=max(p.z for p in points)
            height=((low+high)*.5-lo)/max(.001,hi-lo)
            # A tall continuous support belongs to a lower stage, not floating with roof debris.
            group="RuinBase" if height<.17 else "DamageLower" if height<.44 else "DamageMiddle" if height<.70 else "DamageTop"
            groups[group].append(obj)
        names=[]
        for name,objs in groups.items():
            if not objs:continue
            bpy.ops.object.select_all(action="DESELECT")
            for o in objs:o.select_set(True)
            bpy.context.view_layer.objects.active=objs[0]
            if len(objs)>1:bpy.ops.object.join()
            obj=bpy.context.view_layer.objects.active
            obj.name=name
            matrix=obj.matrix_world.copy();obj.parent=None;obj.matrix_world=matrix
            names.append(name)
        for o in list(bpy.context.scene.objects):
            if o.type!="MESH":bpy.data.objects.remove(o,do_unlink=True)
        after=stats()
        assert before["triangles"]==after["triangles"],(kind,before["triangles"],after["triangles"])
        dest=out/("damage_"+kind+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(dest),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
        bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest))
        check=stats();assert after["triangles"]==check["triangles"];assert check["degenerate_triangles"]==0
        assert set(before["materials"])==set(check["materials"])
        rows.append({"source":path.name,"output":dest.name,"groups":names,"triangles":check["triangles"],"degenerate_triangles":check["degenerate_triangles"],"uv":check["uv"],"normals_finite":check["normals_finite"],"roundtrip":"pass"})
    report.write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":
    sys.path.insert(0,str(Path(__file__).parent))
    main(*sys.argv[sys.argv.index("--")+1:])
