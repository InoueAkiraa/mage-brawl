"""Game-ready CC0 geological scans, with verified Blender FBX round trips."""
from pathlib import Path
import bpy,sys,json
sys.path.insert(0,str(Path(__file__).parent))
from adapt_environment_library import reset,meshes,join,normalize,simplify,clean,assign,export
from convert_models import stats
ASSETS={"namaqualand_cliff_01":("ExtremeCliff",4300),"rock_face_01":("ExtremeFace",3600),"rock_09":("ExtremeBoulder",1800),"moon_rock_01":("ExtremeCrust",1600)}
def main(cache,out):
 cache,out=Path(cache),Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
 for key,(material,budget) in ASSETS.items():
  reset();bpy.ops.import_scene.gltf(filepath=str(cache/key/(key+"_1k.gltf")))
  ob=join(meshes());dims=normalize(ob);before=simplify(ob,budget);clean(ob);assign(ob,material)
  row=export(ob,"lib_extreme_"+key,out,"https://polyhaven.com/a/"+key,"Poly Haven",material,before,dims)
  reset();bpy.ops.import_scene.fbx(filepath=str(out/row["file"]));s=stats()
  if s["degenerate_triangles"] or not s["uv"] or not s["normals_finite"]:raise ValueError((key,s))
  row.update({k:s[k] for k in ("triangles","uv","normals_finite","degenerate_triangles")})
  rows.append(row);print("EXTREME MODEL PASS",row["key"],row["triangles"],flush=True)
 (out/"model-manifest.json").write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
