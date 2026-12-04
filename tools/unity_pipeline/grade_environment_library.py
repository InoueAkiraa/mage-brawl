"""Art-directed, low-memory PBR maps from the licensed source cache."""
from pathlib import Path
from PIL import Image,ImageEnhance,ImageOps,ImageFilter
import hashlib,json,sys,math
ROOT=Path(__file__).resolve().parents[2]
CACHE=ROOT/"art-review/asset-library"
OUT=ROOT/"tools/unity_pipeline/third_party/environment-library"
MAPS={
"rock_moss_set_01":("library_rock01",512,.61,.94),
"rock_moss_set_02":("library_rock02",512,.59,.96),
"root_cluster_01":("library_root01",512,.73,1.08),
"root_cluster_02":("library_root02",512,.67,1.08),
"gothic_statue":("library_statue",1024,.48,1.08),
"rock_face_02":("library_escarpment",1024,.57,.88),
"stone_01":("library_stone",512,.48,.97),
"fern_02":("library_fern",512,.69,.88),
"coastal_cliff_02":("library_cliff",1024,.55,.88),
"planter_pot_clay":("library_planter",512,.71,.97),
"medieval_wall_02":("library_masonry",1024,.50,1.06),
"mossy_stone_wall":("library_mosswall",1024,.65,.94),
"mossy_rock":("library_rocksurface",1024,.48,.92),
}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 out=OUT/"Textures";out.mkdir(parents=True,exist_ok=True);rows=[]
 def record(p,source,original,dependency=None):
  rows.append({"file":"Textures/"+p.name,"sha256":sha(p),"source":source,"provider":"Poly Haven" if "polyhaven" in source else "KayKit","license":"CC0-1.0","original_sha256":sha(original),**({"original_project_dependency":dependency} if dependency else {})})
 def write(img,key,kind,source,original,dependency=None):
  p=out/(key+"_"+kind+".png");img.save(p,optimize=True);record(p,source,original,dependency)
 def find(root,suffix):
  matches=list(root.rglob("*"+suffix+"_1k.jpg"))
  return matches[0] if matches else None
 for asset,(key,size,sat,bright) in MAPS.items():
  root=CACHE/"polyhaven"/asset;source="https://polyhaven.com/a/"+asset
  diff=find(root,"_diff");nor=find(root,"_nor_gl");arm=find(root,"_arm");rough=find(root,"_rough")
  if not (diff and nor and (arm or rough)):raise FileNotFoundError(asset)
  with Image.open(diff) as a:
   img=a.convert("RGB").resize((size,size),Image.Resampling.LANCZOS)
   img=ImageEnhance.Color(img).enhance(sat);img=ImageEnhance.Contrast(img).enhance(.88);img=ImageEnhance.Brightness(img).enhance(bright)
   # Mineral palette, with underlying organic texture intact. Avoid photoreal black dirt.
   if asset=="medieval_wall_02":
    base=ROOT/"client/assets/art/citadel/textures/sandstone_albedo.png"
    with Image.open(base) as b:img=Image.blend(b.convert("RGB").resize((size,size)),img,.32)
    dep={"source":str(base.relative_to(ROOT)),"sha256":sha(base)}
   else:dep=None
   write(img,key,"albedo",source,diff,dep)
  with Image.open(nor) as n:write(n.convert("RGB").resize((size,size),Image.Resampling.LANCZOS),key,"normal",source,nor)
  src=arm or rough
  with Image.open(src) as m:
   if arm:
    r,g,b=m.convert("RGB").resize((size,size),Image.Resampling.LANCZOS).split()
    metal=b;sm=ImageOps.invert(g);ao=r
   else:
    sm=ImageOps.invert(m.convert("L").resize((size,size),Image.Resampling.LANCZOS));metal=Image.new("L",(size,size),0);ao=Image.new("L",(size,size),230)
   # Reduced shine on worn stone and fabric.
   sm=sm.point(lambda v:round(v*.72));zero=Image.new("L",(size,size),0)
   write(Image.merge("RGBA",(metal,zero,zero,sm)),key,"metallicsmooth",source,src)
   write(Image.merge("RGB",(ao,ao,ao)),key,"occlusion",source,src)
 # KayKit's UV atlas is retained for fabric and small props, with blue/purple shifted
 # to teal and gold muted. Geometry, original patterns and UVs remain authored.
 atlas=next((CACHE/"kaykit-dungeon").glob("**/obj/dungeon_texture.png"))
 source="https://github.com/KayKit-Game-Assets/KayKit-Dungeon-Remastered-1.0"
 with Image.open(atlas) as a:
  hsv=a.convert("RGB").convert("HSV");pixels=[]
  for h,s,v in hsv.getdata():
   if 132<h<205:h=118+int((h-132)*.13)
   s=int(s*.70);v=int(v*.90+12)
   pixels.append((h,s,min(255,v)))
  hsv.putdata(pixels);img=hsv.convert("RGB")
  write(img,"library_kayatlas","albedo",source,atlas)
  size=img.size;write(Image.new("RGB",size,(128,128,255)),"library_kayatlas","normal",source,atlas)
  write(Image.new("RGBA",size,(0,0,0,63)),"library_kayatlas","metallicsmooth",source,atlas)
  write(Image.new("RGB",size,(255,255,255)),"library_kayatlas","occlusion",source,atlas)
 (OUT/"texture-manifest.json").write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":main()
