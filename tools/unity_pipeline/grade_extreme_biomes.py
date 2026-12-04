"""Grade source scans to glacial/volcanic/sanctuary palettes and pack URP PBR textures."""
from pathlib import Path
from PIL import Image,ImageEnhance,ImageOps
import hashlib,json,sys
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/"art-review/asset-library/extreme-biomes"
OUT=ROOT/"tools/unity_pipeline/third_party/extreme-biomes"
MAPS={
 "namaqualand_cliff_01":("extreme_cliff",1024,.48,1.03),"rock_face_01":("extreme_face",1024,.46,1.05),
 "rock_09":("extreme_boulder",512,.44,1.0),"moon_rock_01":("extreme_crust",512,.73,.92),
 "snow_02":("glacier_snow",1024,.58,1.10),"snow_03":("glacier_crust",1024,.55,1.02),
 "rock_wall_02":("glacier_strata",1024,.45,1.03),"volcanic_rock_tiles":("volcanic_paving",1024,.48,1.04),
 "volcanic_herringbone_01":("volcanic_ashlar",1024,.48,1.08),"medieval_blocks_06":("sanctuary_ashlar",1024,.47,1.05),
 "castle_brick_broken_06":("sanctuary_recess",1024,.42,1.09),"slate_floor_03":("sanctuary_paving",1024,.48,1.08)}
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def main():
 out=OUT/"Textures";out.mkdir(parents=True,exist_ok=True)
 skies_only="--skies-only" in sys.argv
 rows=[r for r in json.loads((OUT/"texture-manifest.json").read_text()) if not Path(r["file"]).name.startswith("sky_extreme_")] if skies_only else []
 def write(img,key,source,original):
  p=out/(key+".png");img.save(p,optimize=True);rows.append({"file":"Textures/"+p.name,"source":"https://polyhaven.com/a/"+source,"provider":"Poly Haven","license":"CC0-1.0","sha256":sha(p),"original_sha256":sha(original)})
 for asset,(key,size,saturation,brightness) in ([] if skies_only else MAPS.items()):
  base=SRC/asset
  def find(suffix):
   files=list(base.rglob("*"+suffix+"_1k.jpg"))
   return files[0] if files else None
  diffuse,normal,arm,rough=map(find,("_diff","_nor_gl","_arm","_rough"))
  if not (diffuse and normal and (arm or rough)):raise FileNotFoundError(asset)
  im=Image.open(diffuse).convert("RGB").resize((size,size),Image.Resampling.LANCZOS)
  im=ImageEnhance.Color(im).enhance(saturation);im=ImageEnhance.Contrast(im).enhance(.88);im=ImageEnhance.Brightness(im).enhance(brightness)
  # Frosted masonry has a restrained pale mineral value, never solid blue plastic.
  if key=="glacier_strata":im=Image.blend(im,Image.new("RGB",(size,size),(165,185,195)),.28)
  if key.startswith("sanctuary"):im=Image.blend(im,Image.new("RGB",(size,size),(116,113,136)),.15)
  write(im,key+"_albedo",asset,diffuse)
  write(Image.open(normal).convert("RGB").resize((size,size),Image.Resampling.LANCZOS),key+"_normal",asset,normal)
  src=arm or rough
  if arm:ao,r,metal=Image.open(arm).convert("RGB").resize((size,size),Image.Resampling.LANCZOS).split()
  else:ao=Image.new("L",(size,size),238);r=Image.open(rough).convert("L").resize((size,size),Image.Resampling.LANCZOS);metal=Image.new("L",(size,size),0)
  sm=ImageOps.invert(r).point(lambda x:round(x*.67));zero=Image.new("L",(size,size),0)
  write(Image.merge("RGBA",(metal,zero,zero,sm)),key+"_metallicsmooth",asset,src)
  write(Image.merge("RGB",(ao,ao,ao)),key+"_occlusion",asset,src)
 # Actual cloudy CC0 sky source, carefully graded rather than a solid orange/purple sky.
 source="wasteland_clouds_puresky"
 original=SRC.parent/"biomes"/source/(source+".jpg")
 w,h=2048,1024
 img=Image.open(original).convert("RGB").resize((w,h),Image.Resampling.LANCZOS)
 a=np.asarray(img,dtype=np.float32)/255
 lum=(a[...,0:1]*.2126+a[...,1:2]*.7152+a[...,2:3]*.0722)
 y=np.linspace(0,1,h,dtype=np.float32)[:,None,None]
 cloud=np.clip((lum-.10)*1.08,0,1)
 warm=np.exp(-((y-.48)/.19)**2)*.81
 cold=(np.array([.105,.115,.17])+cloud*np.array([.42,.43,.47]))
 amber=(np.array([.23,.075,.052])+cloud*np.array([.56,.31,.21]))
 volcanic=cold*(1-warm)+amber*warm
 fade=np.clip((y-.52)*2.6,0,.94)
 volcanic=volcanic*(1-fade)+np.array([.14,.051,.045])*fade
 night=(np.array([.055,.041,.13])+cloud*np.array([.30,.29,.43]))
 violet=np.array([.20,.105,.31])+cloud*np.array([.30,.22,.39])
 blend=np.exp(-((y-.48)/.14)**2)*.65
 night=night*(1-blend)+violet*blend
 night=night*(1-fade)+np.array([.095,.063,.16])*fade
 write(Image.fromarray(np.uint8(np.clip(volcanic,0,1)*255),"RGB"),"sky_extreme_volcano",source,original)
 write(Image.fromarray(np.uint8(np.clip(night,0,1)*255),"RGB"),"sky_extreme_sanctuary",source,original)
 (OUT/"texture-manifest.json").write_text(json.dumps(rows,indent=2)+"\n")
 (OUT/"source-lock.json").write_bytes((SRC/"source-lock.json").read_bytes())
 print("EXTREME TEXTURE PASS",len(rows),flush=True)
if __name__=="__main__":main()
