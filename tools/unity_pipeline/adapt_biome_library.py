"""Reduce Poly Haven vegetation into stylized, UV-mapped game meshes.
The two forest canopy variants retain the real CC0 trunk and branch silhouettes;
rebuild expensive 1M+ triangle leaf clouds from sampled source positions and UVs.
Run Blender background --python ... -- <cache>/biomes <out>.
"""
import bpy, numpy as np, random, math, json, sys, bmesh
from pathlib import Path
from mathutils import Vector
sys.path.insert(0,str(Path(__file__).parent))
from adapt_environment_library import reset, only, meshes, apply_world, normalize, simplify, clean, assign, export, sha
from convert_models import stats
class Gltf:
 def __init__(self,folder):
  self.folder=folder;self.doc=json.loads(next(folder.glob("*.gltf")).read_text())
  self.buffers=[(folder/x["uri"]).read_bytes() for x in self.doc["buffers"]]
 def accessor(self,index):
  a=self.doc["accessors"][index];v=self.doc["bufferViews"][a["bufferView"]]
  n={"SCALAR":1,"VEC2":2,"VEC3":3,"VEC4":4}[a["type"]]
  dt={5121:np.uint8,5123:np.uint16,5125:np.uint32,5126:np.float32}[a["componentType"]]
  arr=np.frombuffer(self.buffers[v["buffer"]],dtype=dt,count=a["count"]*n,offset=v.get("byteOffset",0)+a.get("byteOffset",0))
  return arr.reshape(-1,n)
 def geom(self,p):
  coords=self.accessor(p["attributes"]["POSITION"]);uv=self.accessor(p["attributes"]["TEXCOORD_0"])
  return coords,uv,self.accessor(p["indices"]).reshape(-1,3)
def object_mesh(name,coords,faces,uv,key):
 data=bpy.data.meshes.new(name);data.from_pydata(coords.tolist(),[],faces.tolist());data.update()
 layer=data.uv_layers.new(name="UVMap")
 lookup=np.empty(len(data.loops),dtype=np.int32);data.loops.foreach_get("vertex_index",lookup)
 uvs=uv[lookup].copy();uvs[:,1]=1-uvs[:,1]
 layer.data.foreach_set("uv",uvs.ravel())
 obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj);assign(obj,key)
 for poly in obj.data.polygons:poly.use_smooth=True
 return obj
def export_tree(src,out,index):
 reset()
 doc=Gltf(src);parts={p["material"]:doc.geom(p) for p in doc.doc["meshes"][0]["primitives"]}
 trunk,_,_=parts[0];leaves,leafuv,_=parts[1];branches,_,_=parts[2]
 height=float(leaves[:,1].max()-trunk[:,1].min());base=float(trunk[:,1].min())
 near=trunk[trunk[:,1]<base+height*.09];cx,cz=np.median(near[:,[0,2]],axis=0)
 top=leaves[:,1].max();width=max(np.ptp(leaves[:,0]),np.ptp(leaves[:,2]))
 radius=max(.1,np.percentile(np.linalg.norm(near[:,[0,2]]-[cx,cz],axis=1),93))
 # Broader, gnarled roots and heavy trunks match the visual mass of the concept.
 # Normalize from the same root pivot, not independent crown bounding boxes.
 def transform(c):
  q=c.copy();q[:,0]-=cx;q[:,2]-=cz;q[:,1]-=base
  h=q[:,1]/height;weight=np.clip((.32-h)/.32,0,1)**2
  # Enlarge the basal profile without inflating the canopy or disconnecting branches.
  boost=1+weight*(min(width*.18/radius,3.5)-1)
  q[:,0]*=boost;q[:,2]*=boost
  return q[:,[0,2,1]]*np.array([1,-1,1],dtype=np.float32)
 # Source trunk and branch geometry retains curvature, UVs and actual wood surface.
 for mat,n,budget in [(0,"Trunk",2900),(2,"Branches",1800)]:
  c,uv,faces=parts[mat];pos=transform(c)
  ob=object_mesh(n,pos,faces,uv,"Biome"+n+str(index))
  # Join exact vertex positions along UV seams before reduction, keeping loop UVs.
  only(ob);bpy.ops.object.mode_set(mode="EDIT");bpy.ops.mesh.select_all(action="SELECT");bpy.ops.mesh.remove_doubles(threshold=.00001);bpy.ops.object.mode_set(mode="OBJECT")
  simplify(ob,budget);clean(ob)
 # Canopy is reconstructed from actual leaf-cloud distribution (not a sphere).
 # Small leaves are grouped into broader, sculpted diamond forms for game-scale readability.
 rng=np.random.default_rng(73521+index)
 positions=transform(leaves)
 pick=rng.choice(len(positions),size=1600,replace=False)
 centers=positions[pick];colors=leafuv[pick]
 verts=[];uvs=[];faces=[]
 for j,(c,uv) in enumerate(zip(centers,colors)):
  a=rng.uniform(0,math.tau);tilt=rng.uniform(-.8,.8)
  u=np.array([math.cos(a),math.sin(a),tilt]);u/=np.linalg.norm(u)
  v=np.cross(u,np.array([-.3,.2,1.]));v/=np.linalg.norm(v)
  size=height*rng.uniform(.025,.050)
  start=len(verts);tip=c+u*size;tail=c-u*size*.78
  verts += [tail,c+v*size*.58,tip,c-v*size*.58,c+np.array([0,0,size*.19])]
  # UV samples from the authored leaf-texture atlas, preserving natural color variation.
  uvs += [uv+[-.015,0],uv+[0,.015],uv+[.015,0],uv+[0,-.015],uv]
  faces += [[start,start+1,start+4],[start+1,start+2,start+4],[start+2,start+3,start+4],[start+3,start,start+4]]
 canopy=object_mesh("Canopy",np.asarray(verts),np.asarray(faces),np.asarray(uvs,dtype=np.float32),"BiomeLeaf"+str(index))
 clean(canopy)
 # Hierarchy: tree trunk becomes a lower-stage assembly; branch crown is the upper stage.
 # Split trunk precisely at its lower third using a geometric cut (caps at break planes).
 trunkobj=bpy.data.objects["Trunk"]
 lower=trunkobj.copy();lower.data=trunkobj.data.copy();bpy.context.collection.objects.link(lower);lower.name="DamageLower"
 mid=trunkobj;mid.name="DamageMiddle"
 cut=height*.31
 for obj,cutabove in [(lower,True),(mid,False)]:
  bm=bmesh.new();bm.from_mesh(obj.data)
  result=bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=.000001,plane_co=(0,0,cut),plane_no=(0,0,1),clear_outer=cutabove,clear_inner=not cutabove)
  edges=[e for e in result["geom_cut"] if isinstance(e,bmesh.types.BMEdge) and e.is_valid and e.is_boundary]
  if edges:
   try:bmesh.ops.holes_fill(bm,edges=edges,sides=0)
   except RuntimeError:pass
  bm.to_mesh(obj.data);bm.free();clean(obj)
 crown=bpy.data.objects.new("DamageTop",None);bpy.context.collection.objects.link(crown)
 bpy.data.objects["Branches"].parent=crown;canopy.parent=crown
 key="lib_forest_tree_"+str(index)
 path=out/"Models"/(key+".fbx");path.parent.mkdir(parents=True,exist_ok=True)
 bpy.ops.export_scene.fbx(filepath=str(path),use_selection=False,object_types={"MESH","EMPTY"},axis_forward="-Z",axis_up="Y",apply_unit_scale=True,add_leaf_bones=False,bake_anim=False)
 original=sum(len(p[2]) for p in parts.values());reset();bpy.ops.import_scene.fbx(filepath=str(path));s=stats()
 if s["degenerate_triangles"] or not s["uv"] or not s["normals_finite"]:raise ValueError((key,s))
 if not all(bpy.data.objects.get(k) for k in ("DamageTop","DamageLower","DamageMiddle")):raise ValueError("Lost destruction groups")
 return {"key":key,"file":"Models/"+path.name,"sha256":sha(path),"source":"https://polyhaven.com/a/"+src.name,"provider":"Poly Haven","license":"CC0-1.0","source_triangles":original,"triangles":s["triangles"],"materials":s["materials"],"uv":True,"degenerate_triangles":0,"normals_finite":True,"adaptation":"Real trunk and branch geometry + source-position sampled low-poly canopy and three destruction groups"}
def main(cache,out):
 cache,out=map(Path,(cache,out));rows=[]
 for i,k in enumerate(["island_tree_01","island_tree_02"],1):
  row=export_tree(cache/k,out,i);rows.append(row);print("TREE PASS",row["key"],row["triangles"],flush=True)
 for asset,mat,budget,split in [("grass_medium_01","BiomeGrass01",360,True),("grass_medium_02","BiomeGrass02",360,True),("tree_stump_02","BiomeStump",1400,False),("dead_tree_trunk_02","BiomeLog",1800,False)]:
  reset();bpy.ops.import_scene.gltf(filepath=str(cache/asset/(asset+"_1k.gltf")));objects=sorted(meshes(),key=lambda o:o.name)
  for i,obj in enumerate(objects):
   apply_world(obj);dims=normalize(obj);before=simplify(obj,budget);clean(obj);assign(obj,mat)
   # Very small grass source variants are combined with the existing fern kit.
   key="lib_"+asset+(f"_{i+1:02}" if split else "")
   rows.append(export(obj,key,out,"https://polyhaven.com/a/"+asset,"Poly Haven",mat,before,dims))
 for row in rows:
  reset();bpy.ops.import_scene.fbx(filepath=str(out/row["file"]));s=stats()
  if s["degenerate_triangles"] or not s["uv"] or not s["normals_finite"]:raise ValueError((row["key"],s))
  row["triangles"]=s["triangles"];row["uv"]=s["uv"];row["degenerate_triangles"]=s["degenerate_triangles"];row["normals_finite"]=s["normals_finite"]
  print("BIOME MODEL PASS",row["key"],row["triangles"],flush=True)
 (out/"model-manifest.json").write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":main(*sys.argv[sys.argv.index("--")+1:])
