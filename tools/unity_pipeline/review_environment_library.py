"""One Blender contact sheet of real adapted FBXs. Not a Unity gameplay screenshot."""
from pathlib import Path
import bpy,json,sys,math
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/"tools/unity_pipeline/third_party/environment-library"
# Twelve representative shapes: modular architecture, scan assets, props and foliage.
PICKS=[
 ("lib_kay_wall_arched","ARCADA"),("lib_kay_pillar_decorated","PILAR"),("lib_kay_wall_broken","RUINA"),("lib_kay_stairs_wide","ESCADARIA"),
 ("lib_gothic_statue","GUARDIAO"),("lib_rock_face_02","ESCARPA"),("lib_rock_moss_set_01_02","ROCHA"),("lib_root_cluster_02_02","RAIZ"),
 ("lib_fern_02_02","SAMAMBAIA"),("lib_kay_banner_patternC_blue","ESTANDARTE"),("lib_kay_torch_mounted","TOCHA"),("lib_planter_pot_clay","VASO")]
KEYS={"LibraryRock01":"library_rock01","LibraryRock02":"library_rock02","LibraryRoot01":"library_root01","LibraryRoot02":"library_root02","LibraryStatue":"library_statue","LibraryEscarpment":"library_escarpment","LibraryCliff":"library_cliff","LibraryStone":"library_stone","LibraryFern":"library_fern","LibraryPlanter":"library_planter","LibraryMasonry":"library_masonry","LibraryMossWall":"library_mosswall","LibraryKayAtlas":"library_kayatlas"}
def run(out):
 out=Path(out);out.parent.mkdir(parents=True,exist_ok=True)
 bpy.ops.wm.read_factory_settings(use_empty=True)
 scene=bpy.context.scene
 records={r["key"]:r for r in json.loads((LIB/"model-manifest.json").read_text())}
 made={}
 centers=[]
 for i,(key,label) in enumerate(PICKS):
  before=set(bpy.context.scene.objects)
  bpy.ops.import_scene.fbx(filepath=str(LIB/records[key]["file"]))
  objects=[x for x in bpy.context.scene.objects if x not in before and x.type=="MESH"]
  # Arrange normalized assets in the same fixed grid without hiding their shape.
  center=Vector(((i%4-1.5)*3.45,(1-i//4)*3.8,0))
  centers.append((center,label))
  vertices=[o.matrix_world@v.co for o in objects for v in o.data.vertices]
  mins=Vector(tuple(min(v[k] for v in vertices) for k in range(3)));maxs=Vector(tuple(max(v[k] for v in vertices) for k in range(3)))
  factor=2.40/max(maxs-mins);base=Vector(((mins.x+maxs.x)/2,(mins.y+maxs.y)/2,mins.z))
  matname=records[key]["material"]
  if matname not in made:
   m=bpy.data.materials.new("Review "+matname);m.use_nodes=True;n=m.node_tree.nodes;shader=n.get("Principled BSDF")
   tex=n.new("ShaderNodeTexImage");tex.image=bpy.data.images.load(str(LIB/"Textures"/(KEYS[matname]+"_albedo.png")),check_existing=True)
   m.node_tree.links.new(tex.outputs["Color"],shader.inputs["Base Color"]);shader.inputs["Roughness"].default_value=.78
   n.active=tex;made[matname]=m
  for ob in objects:
   world=ob.matrix_world.copy();ob.parent=None;ob.matrix_world.identity()
   for v in ob.data.vertices:v.co=(world@v.co-base)*factor+center
   ob.data.materials.clear();ob.data.materials.append(made[matname]);ob.data.update()
 # Backplate, orthographic camera and broad studio lamps: actual 3-D mesh render.
 bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.025));floor=bpy.context.object
 m=bpy.data.materials.new("Slate presentation");m.use_nodes=True;m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(.055,.045,.065,1)
 m.node_tree.nodes.get("Principled BSDF").inputs["Roughness"].default_value=.95;floor.data.materials.append(m)
 bpy.ops.object.camera_add(location=(0,-14,16));cam=bpy.context.object;cam.rotation_euler=(Vector((0,0,.7))-cam.location).to_track_quat("-Z","Y").to_euler();cam.data.type="ORTHO";cam.data.ortho_scale=15.7;scene.camera=cam
 for pos,power,size in [((1,-6,10),1500,10),((-6,5,9),1200,8)]:
  bpy.ops.object.light_add(type="AREA",location=pos);o=bpy.context.object;o.data.energy=power;o.data.shape="DISK";o.data.size=size;o.rotation_euler=(Vector((0,0,0))-o.location).to_track_quat("-Z","Y").to_euler()
 scene.world=bpy.data.worlds.new("Studio");scene.world.use_nodes=True;scene.world.node_tree.nodes.get("Background").inputs[0].default_value=(.2,.19,.24,1);scene.world.node_tree.nodes.get("Background").inputs[1].default_value=.55
 scene.render.engine="CYCLES";scene.cycles.samples=16;scene.cycles.use_denoising=False
 scene.render.resolution_x=1280;scene.render.resolution_y=900;scene.render.resolution_percentage=100
 scene.render.filepath=str(out);scene.render.image_settings.file_format="PNG";bpy.ops.render.render(write_still=True)
 labels=[]
 for center,label in centers:
  p=world_to_camera_view(scene,cam,center+Vector((0,-1.34,0)))
  labels.append({"label":label,"x":float(p.x),"y":float(1-p.y)})
 out.with_suffix(".json").write_text(json.dumps(labels))
if __name__=="__main__":run(sys.argv[sys.argv.index("--")+1])
