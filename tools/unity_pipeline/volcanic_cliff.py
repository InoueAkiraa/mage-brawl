"""Blender: three curated cuts from the original Poly Haven CC0 cliff.
Close cropping seams against the existing solid basalt foundation at placement.
Preserve atlas UVs and verify actual FBX round trips."""
from pathlib import Path
import bpy,bmesh,sys,json,hashlib
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent))
from adapt_environment_library import reset,meshes,join,normalize,simplify,clean,assign,export
from convert_models import stats

def main(src,out,report):
    src,out=Path(src),Path(out);rows=[]
    for n,(lo,hi) in enumerate(((-39,-17),(-12,10),(14,36)),1):
        reset();bpy.ops.import_scene.gltf(filepath=str(src/'coastal_cliff_01_1k.gltf'))
        obj=join(meshes())
        # Actual scan remains at metric source scale. Use planes so cropped
        # edge vertices and their UVs interpolate instead of leaving jagged holes.
        bm=bmesh.new();bm.from_mesh(obj.data)
        for x,norm in ((lo,Vector((1,0,0))),(hi,Vector((-1,0,0)))):
            bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),
                dist=.0001,plane_co=Vector((x,0,0)),plane_no=norm,clear_inner=True)
        bm.to_mesh(obj.data);bm.free();obj.data.update()
        dims=normalize(obj);before=simplify(obj,4300);clean(obj);assign(obj,"VolcanicCliffScan")
        row=export(obj,"lib_volcanic_cliff_cut_"+str(n),out,"https://polyhaven.com/a/coastal_cliff_01","Poly Haven","VolcanicCliffScan",before,dims)
        reset();bpy.ops.import_scene.fbx(filepath=str(out/row["file"]));s=stats()
        assert s["triangles"]<=4300 and s["triangles"]>1000 and s["uv"] and s["normals_finite"] and not s["degenerate_triangles"],s
        row.update({k:s[k] for k in ("triangles","uv","normals_finite","degenerate_triangles")})
        rows.append(row);print("VOLCANIC CLIFF PASS",row["key"],row["triangles"],flush=True)
    Path(report).write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
