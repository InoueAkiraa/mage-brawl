"""Blender batch kitbash: adapt selected CC0 scanned and stylized models.
Run: blender -b --factory-startup --python tools/unity_pipeline/adapt_environment_library.py -- <cache> <out>
Only derivative assets and provenance are committed; original sources stay in the ignored cache.
"""
from pathlib import Path
import bpy,sys,math,json,random,hashlib
from mathutils import Vector,Matrix
sys.path.insert(0,str(Path(__file__).parent))
from convert_models import stats
KAY_STONE=("wall_arched","wall_broken","wall_cracked","wall_archedwindow_gated","wall_pillar","pillar","pillar_decorated","column","stairs_wide","stairs_narrow","floor_foundation_front","floor_foundation_corner","floor_foundation_front_and_sides","rubble_large","rubble_half","barrier","barrier_corner","floor_tile_small_broken_A","floor_tile_small_broken_B")
KAY_PROPS=("banner_patternC_blue","banner_patternA_blue","banner_thin_blue","torch_mounted","candle_triple","bottle_A_green","chest","barrel_small")
# Per single object / variant; deliberately bounded for repeated use in the arena.
PH={
 "rock_moss_set_01":("LibraryRock01",1100,True),"rock_moss_set_02":("LibraryRock02",1100,True),
 "root_cluster_01":("LibraryRoot01",3200,False),"root_cluster_02":("LibraryRoot02",850,True),
 "gothic_statue":("LibraryStatue",4500,False),"rock_face_02":("LibraryEscarpment",3800,False),
 "stone_01":("LibraryStone",900,False),"fern_02":("LibraryFern",650,True),
 "coastal_cliff_02":("LibraryCliff",4800,False),"planter_pot_clay":("LibraryPlanter",1100,False)
}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def reset():
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.context.scene.unit_settings.system="METRIC"
def meshes():return [o for o in bpy.context.scene.objects if o.type=="MESH"]
def apply_world(o):
 matrix=o.matrix_world.copy();o.parent=None;o.matrix_world=Matrix.Identity(4);o.data.transform(matrix);o.data.update()
def only(ob):
 bpy.ops.object.select_all(action="DESELECT");ob.select_set(True);bpy.context.view_layer.objects.active=ob
def join(objects):
 for o in objects:apply_world(o)
 bpy.ops.object.select_all(action="DESELECT")
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0]
 if len(objects)>1:bpy.ops.object.join()
 return bpy.context.view_layer.objects.active
def normalize(obj):
 verts=obj.data.vertices;lo=Vector(tuple(min(v.co[i] for v in verts) for i in range(3)));hi=Vector(tuple(max(v.co[i] for v in verts) for i in range(3)))
 shift=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
 for v in verts:v.co-=shift
 obj.data.update()
 return [round(d,5) for d in hi-lo]
def assign(obj,key):
 m=bpy.data.materials.get(key) or bpy.data.materials.new(key)
 obj.data.materials.clear();obj.data.materials.append(m)
 for p in obj.data.polygons:p.material_index=0
def simplify(obj,target):
 obj.data.calc_loop_triangles();n=len(obj.data.loop_triangles)
 if n>target:
  only(obj);m=obj.modifiers.new("Game-ready decimation","DECIMATE");m.ratio=target/n;m.use_collapse_triangulate=True
  bpy.ops.object.modifier_apply(modifier=m.name)
 return n
def uv_world(obj):
 uv=obj.data.uv_layers.active or obj.data.uv_layers.new(name="UVMap")
 for poly in obj.data.polygons:
  axis=max(range(3),key=lambda i:abs(poly.normal[i]))
  for li in poly.loop_indices:
   v=obj.data.vertices[obj.data.loops[li].vertex_index].co
   co=(v.x,v.y) if axis==2 else (v.y,v.z) if axis==0 else (v.x,v.z)
   uv.data[li].uv=(co[0]*.62,co[1]*.62)
def clean(obj):
 only(obj);bpy.ops.object.mode_set(mode="EDIT");bpy.ops.mesh.select_all(action="SELECT");bpy.ops.mesh.dissolve_degenerate(threshold=.000001);bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode="OBJECT")
 obj.data.update()
def export(obj,name,out,source,kind,material,original_tris,dimensions):
 only(obj);obj.name=name
 path=out/"Models"/(name+".fbx");path.parent.mkdir(parents=True,exist_ok=True)
 obj.data.calc_loop_triangles();count=len(obj.data.loop_triangles)
 bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
 return {"key":name,"file":"Models/"+path.name,"sha256":sha(path),"source":source,"provider":kind,"license":"CC0-1.0","material":material,"source_triangles":original_tris,"triangles":count,"dimensions_m":dimensions}
def main(cache,out):
 cache,out=Path(cache),Path(out);out.mkdir(parents=True,exist_ok=True);rows=[]
 # Real scan geometry, split source rock/root/fern sets into reusable individual props.
 for asset,(mat,budget,split) in PH.items():
  src=cache/"polyhaven"/asset/(asset+"_1k.gltf")
  if not src.exists():raise FileNotFoundError(src)
  reset();bpy.ops.import_scene.gltf(filepath=str(src));objects=sorted(meshes(),key=lambda o:o.name)
  if split:
   for o in objects:apply_world(o)
  else:objects=[join(objects)]
  for i,obj in enumerate(objects):
   dims=normalize(obj);before=simplify(obj,budget);clean(obj);assign(obj,mat)
   # Scans preserve authored UVs. Normals stay smooth where source has smooth polygons.
   obj.data.calc_loop_triangles()
   key="lib_"+asset+(f"_{i+1:02d}" if split else "")
   rows.append(export(obj,key,out,"https://polyhaven.com/a/"+asset,"Poly Haven",mat,before,dims))
 # Authored modular silhouette, retexture architecture using metre-based planar UVs.
 folder=cache/"kaykit-dungeon/addons/kaykit_dungeon_remastered/Assets/gltf"
 for asset in KAY_STONE+KAY_PROPS:
  file=folder/(asset+".gltf.glb")
  if not file.exists():file=folder/(asset+".glb")
  if not file.exists():raise FileNotFoundError(file)
  reset();bpy.ops.import_scene.gltf(filepath=str(file));obj=join(meshes());dims=normalize(obj)
  obj.data.calc_loop_triangles();before=len(obj.data.loop_triangles)
  if asset in KAY_STONE:
   # Fine bevels and sparse face variation retain the kit's familiar topology
   # while eliminating its toy-like atlas and strengthening stone material.
   only(obj);mod=obj.modifiers.new("Soft carved stone edges","BEVEL");mod.width=.013*max(.4,min(dims));mod.segments=1;mod.limit_method="ANGLE";mod.angle_limit=.62
   try:bpy.ops.object.modifier_apply(modifier=mod.name)
   except RuntimeError:obj.modifiers.remove(mod)
   mat="LibraryMasonry" if not asset.startswith("floor_foundation") else "LibraryMossWall"
   clean(obj);assign(obj,mat);uv_world(obj)
  else:
   mat="LibraryKayAtlas";clean(obj);assign(obj,mat)
  rows.append(export(obj,"lib_kay_"+asset,out,"https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0","KayKit",mat,before,dims))
 # Native FBX round trip: no empty meshes, valid UV/normals, non-degenerate triangles.
 for row in rows:
  reset();bpy.ops.import_scene.fbx(filepath=str(out/row["file"]));s=stats()
  if s["degenerate_triangles"]!=0:raise ValueError("degenerate triangles "+row["key"]+" "+str(s["degenerate_triangles"]))
  if not s["uv"] or not s["normals_finite"]:raise ValueError("invalid UV/normals "+row["key"])
  if row["material"] not in s["materials"]:raise ValueError("material not retained "+row["key"])
  row["triangles"]=s["triangles"];row["uv"]=s["uv"];row["degenerate_triangles"]=s["degenerate_triangles"];row["normals_finite"]=s["normals_finite"]
  print("LIB PASS",row["key"],row["triangles"],flush=True)
 (out/"model-manifest.json").write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
