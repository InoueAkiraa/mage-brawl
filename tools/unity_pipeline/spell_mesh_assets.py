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
 m=Mesh("Avalanche glacial bulwark");rng=random.Random(408)
 # Three overlapping ranks of facets create a continuous defensive silhouette;
 # no horizontal rectangular back plate, no luminous ornamental strips.
 # The canonical solid gameplay envelope remains fitted by ArenaFactory.
 for row in range(3):
  n=8 if row==1 else 9
  for i in range(n):
   x=-2.10+i*4.20/(n-1);y=(row-1)*.14
   h=(2.78 if row==1 else 2.38)+rng.uniform(-.18,.12)
   if row==1 and i in (3,5):h=2.9
   width=(.40 if row==1 else .33)*rng.uniform(.97,1.12)
   # Turn upper crystal facets toward unequal tilted peaks.
   angle=rng.uniform(-.30,.30);rings=[]
   profiles=[(0,.80),(.13,1.0),(.50,.98),(h*.62,.94),(h*.86,.91),(h*.96,.51),(h,.07)]
   for z,rr in profiles:
    ring=[]
    for j in range(6):
     a=j*pi/3+angle
     r=width*rr*(1+.08*sin(j*2.9+i*.81+row))
     ring.append((x+r*cos(a)+rng.uniform(-.021,.021)*z/h,y+r*sin(a)*.53+.035*sin(z*2+i),z))
    rings.append(ring)
   m.rows(rings,("ConjuredIce","ConjuredIceDeep","ConjuredIceFrost")[(i+row*2)%3])
 # Thin overlapping crystalline toes give weight at the junction with masonry.
 for i in range(12):
  x=-2.18+i*.395;y=(-1 if i%2 else 1)*.23
  m.profile((x,y,0),[(0,.19),(.09,.25),(.35+rng.uniform(0,.16),.13),(.61+rng.uniform(0,.32),.015)],
            "ConjuredIceFrost",5,rng.uniform(0,pi),ell=(1,.55),ridge=.12)
 return m
def main(out,report):
 out=Path(out);out.mkdir(parents=True,exist_ok=True);bpy.ops.wm.read_factory_settings(use_empty=True)
 mats=make_materials()
 for k,source in [("ConjuredIce","Ice"),("ConjuredIceFrost","IceLight"),("ConjuredIceDeep","Ice")]:
  mats[k]=mats[source].copy();mats[k].name=k
 ice_wall().obj(mats);before=stats();dest=out/"fx_ice_wall.fbx"
 bpy.ops.export_scene.fbx(filepath=str(dest),object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(dest));s=stats()
 assert s["degenerate_triangles"]==0 and s["uv"] and s["normals_finite"] and s["triangles"]==before["triangles"] and s["triangles"]<4000,s
 Path(report).write_text(json.dumps([{"output":dest.name,"triangles":s["triangles"],"uv":s["uv"],"normals_finite":s["normals_finite"],"degenerate_triangles":0,"materials":s["materials"],"roundtrip":"pass"}],indent=2)+"\n")
 print("SPELL MESH PASS",s["triangles"],flush=True)
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
