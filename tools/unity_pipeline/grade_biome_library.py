"""Color grade/licensed PBR derivatives and panoramas for independent arena moods."""
from pathlib import Path
from PIL import Image, ImageEnhance,ImageOps,ImageFilter
import hashlib,json,numpy as np
from fetch_biome_library import SKIES
from fetch_environment_library import CACHE
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/"tools/unity_pipeline/third_party/biome-library"
SRC=CACHE/"biomes"
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main():
 out=OUT/"Textures";out.mkdir(parents=True,exist_ok=True);rows=[]
 def write(img,key,source,p):
  dest=out/(key+".png");img.save(dest,optimize=True)
  rows.append({"file":"Textures/"+dest.name,"sha256":sha(dest),"source":"https://polyhaven.com/a/"+source,"provider":"Poly Haven","license":"CC0-1.0","original_sha256":sha(p)})
 def maps(asset,srcprefix,key,size,saturation,brightness):
  files=SRC/asset/"textures"
  diff=files/(srcprefix+"_diff_1k.jpg");nor=files/(srcprefix+"_nor_gl_1k.jpg");arm=files/(srcprefix+"_arm_1k.jpg")
  im=Image.open(diff).convert("RGB").resize((size,size),Image.Resampling.LANCZOS)
  im=ImageEnhance.Color(im).enhance(saturation);im=ImageEnhance.Contrast(im).enhance(.89);im=ImageEnhance.Brightness(im).enhance(brightness)
  write(im,key+"_albedo",asset,diff)
  write(Image.open(nor).convert("RGB").resize((size,size),Image.Resampling.LANCZOS),key+"_normal",asset,nor)
  ao,rough,metal=Image.open(arm).convert("RGB").resize((size,size),Image.Resampling.LANCZOS).split()
  zero=Image.new("L",(size,size),0);smooth=ImageOps.invert(rough).point(lambda v:round(v*.58))
  write(Image.merge("RGBA",(metal,zero,zero,smooth)),key+"_metallicsmooth",asset,arm)
  write(Image.merge("RGB",(ao,ao,ao)),key+"_occlusion",asset,arm)
 for i in (1,2):
  asset=f"island_tree_0{i}"
  for part,prefix,sat,bright in [("trunk",asset,.66,1.03),("branches",asset+"_branches",.62,1.04),("leaf",asset+"_leaves",.92,1.09)]:
   maps(asset,prefix,f"biome_{part}0{i}",512 if part!="trunk" else 1024,sat,bright)
 for i in (1,2):maps(f"grass_medium_0{i}",f"grass_medium_0{i}",f"biome_grass0{i}",512,.73,1.13)
 maps("tree_stump_02","tree_stump_02","biome_stump",512,.68,1.0);maps("dead_tree_trunk_02","dead_tree_trunk_02","biome_log",512,.64,1.05)
 # Cloud sea in the lower hemisphere of the daylight pure sky. Seamless periodic
 # noise is shaped and lit into changing cloud banks, replacing reflected ground.
 w,h=2048,1024
 rng=np.random.default_rng(202645)
 def noise(nx,ny):
  small=rng.random((ny,nx)).astype(np.float32);margin=np.concatenate([small[:,-1:],small,small[:,:1]],axis=1)
  im=Image.fromarray(margin,mode="F").resize((round(w*(nx+2)/nx),h),Image.Resampling.BICUBIC)
  arr=np.asarray(im);start=(arr.shape[1]-w)//2;return arr[:,start:start+w]
 f=sum(noise(30*2**i,15*2**i)*(.53**i) for i in range(5))/sum(.53**i for i in range(5))
 # Draw light-backed cloud banks and actual blue gaps, with darker curved undersides.
 cloudmask=np.clip((f-.32)*4.5,0,1)[...,None]
 shade=np.clip(.55+(f-.48)*1.5+(f-np.roll(f,10,axis=0))*1.65,0,1)[...,None]
 cloudy=np.array([.43,.57,.76])*(1-shade)+np.array([.99,.98,1.0])*shade
 clouds=np.array([.18,.38,.65])*(1-cloudmask)+cloudy*cloudmask
 for key,asset in SKIES.items():
  p=SRC/asset/(asset+".jpg")
  img=Image.open(p).convert("RGB").resize((w,h),Image.Resampling.LANCZOS)
  arr=np.asarray(img,dtype=np.float32)/255
  yy=np.linspace(0,1,h,dtype=np.float32)[:,None,None]
  if key=="sky_day":
   lum=arr.mean(axis=-1,keepdims=True)
   arr=np.clip(arr+(arr-lum)*.55,0,1)*np.array([.88,.96,1.03])
   alpha=np.clip((yy-.485)/.115,0,1);arr=arr*(1-alpha)+clouds*alpha
  elif key=="sky_forest":
   # Keep photographic tree silhouettes only as soft distant color; all
   # foreground trunks/canopy are real geometry, not a bright pasted photo.
   blur=np.asarray(img.filter(ImageFilter.GaussianBlur(8)),dtype=np.float32)/255
   lum=blur.mean(axis=-1,keepdims=True)
   arr=np.clip(blur*.65+lum*np.array([.03,.10,.035]),0,.72)
   mist=np.array([.22,.37,.29])+np.sin(yy*np.pi)*np.array([.07,.09,.075])
   arr=arr*.49+mist*.51
   haze=np.clip((yy-.50)*2.3,0,.72);arr=arr*(1-haze)+np.array([.15,.25,.19])*haze
  elif key=="sky_night":
   lum=arr.mean(axis=-1,keepdims=True);arr=arr*np.array([.60,.33,.84])*.62+lum*np.array([.22,.08,.26])+np.array([.045,.02,.095])
   arr=arr*(1-np.clip((yy-.53)*2,0,.9))+np.array([.13,.075,.24])*np.clip((yy-.53)*2,0,.9)
  else:
   lum=arr.mean(axis=-1,keepdims=True);arr=arr*np.array([.99,.33,.25])*.65+lum*np.array([.22,.1,.08])+np.array([.09,.014,.018])
   arr=arr*(1-np.clip((yy-.52)*3,0,.93))+np.array([.17,.025,.012])*np.clip((yy-.52)*3,0,.93)
  im=Image.fromarray(np.uint8(np.clip(arr,0,1)*255),"RGB")
  write(im,key,asset,p)
 (OUT/"texture-manifest.json").write_text(json.dumps(rows,indent=2)+"\n")
 (OUT/"source-lock.json").write_bytes((SRC/"source-lock.json").read_bytes())
 print("BIOME TEXTURES",len(rows),flush=True)
if __name__=="__main__":main()
