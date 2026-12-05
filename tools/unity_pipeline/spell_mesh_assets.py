"""Original solid ice-wall mesh for the real temporary cover spell.
The authored collision envelope is still controlled exclusively by the spell JSON."""
from pathlib import Path
import sys,math,json,bpy,random
sys.path.insert(0,str(Path(__file__).parent))
sys.path.insert(0,str(Path(__file__).parent.parent/"art_pipeline"))
from models import Mesh,make_materials
from convert_models import stats
from math import sin,cos,pi
def ice_wall():
 m=Mesh("Ice wall crystal masonry");rng=random.Random(408)
 # Full solid core remains in the canonical rectangular cover envelope.
 m.block((0,0,1.35),(4.72,.61,2.70),"GlacialIce",.085)
 for i in range(7):
  x=(i-3)*.634;h=2.72+rng.uniform(-.08,.18)
  m.profile((x,0,0),[(0,.32),(.10,.37),(.69,.34),(h*.74,.30),(h-.18,.28),(h,.13)],"GlacialIce",6,pi/6,ell=(1,.91),ridge=.13)
  for sign in (-1,1):
   y=sign*.29
   m.gem((x+.05,y,.08),.095,1.38+rng.random()*.53,"GlacierTrim",pi/5,5)
   m.gem((x-.13,y,1.00),.077,.95+rng.random()*.45,"TempleRuneIce",pi/4,4)
   # Narrow mineral veins through the faceted ice, not a painted cube grid.
   pts=[(x-.18,y, .18),(x+.06,y*1.05,.85),(x-.04,y*1.02,1.56),(x+.16,y,2.13)]
   m.tube(pts,.018,"GlacierTrim",5)
 return m
def main(out,report):
 out=Path(out);out.mkdir(parents=True,exist_ok=True);bpy.ops.wm.read_factory_settings(use_empty=True)
 mats=make_materials()
 for k,source in [("GlacialIce","Ice"),("GlacierTrim","IceLight"),("TempleRuneIce","Crystal")]:
  mats[k]=mats[source].copy();mats[k].name=k
 ice_wall().obj(mats);before=stats();dest=out/"fx_ice_wall.fbx"
 bpy.ops.export_scene.fbx(filepath=str(dest),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest));s=stats()
 assert s["degenerate_triangles"]==0 and s["uv"] and s["normals_finite"] and s["triangles"]==before["triangles"] and s["triangles"]<4000,s
 Path(report).write_text(json.dumps([{"output":dest.name,"triangles":s["triangles"],"uv":s["uv"],"normals_finite":s["normals_finite"],"degenerate_triangles":0,"materials":s["materials"],"roundtrip":"pass"}],indent=2)+"\n")
 print("SPELL MESH PASS",s["triangles"],flush=True)
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
