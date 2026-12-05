"""Derived seamless glacial paving from already-audited CC0 rock and snow maps.
No external service, reference paintings or embedded proprietary material."""
from pathlib import Path
import sys
import numpy as np
from PIL import Image
from hero_materials import fine_noise,cracks
ROOT=Path(__file__).resolve().parents[2]
SOURCE=ROOT/"tools/unity_pipeline/third_party/extreme-biomes/Textures"
N=1024
def load(key):
    return np.asarray(Image.open(SOURCE/(key+".png")).convert("RGB").resize((N,N),Image.Resampling.LANCZOS),dtype=np.float32)
def save(im,path):Image.fromarray(np.uint8(np.clip(im,0,255))).save(path,optimize=True)
def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    rock=load("glacier_strata_albedo");snow=load("glacier_snow_albedo")
    lum=rock[...,0]*.2126+rock[...,1]*.7152+rock[...,2]*.0722
    fissures=cracks(2807,7,3)
    coarse=fine_noise(1217,8)*.60+fine_noise(1218,21)*.40
    frost=np.clip((fine_noise(882,19)*.67+fine_noise(883,57)*.33-.55)*.96,0,.32)
    frost=np.clip(frost+fissures*.16,0,.45)
    tone=(lum-lum.mean())*.93+(coarse-.5)*22-fissures*42
    base=np.array([155.,175.,191.])[None,None,:]+tone[...,None]*np.array([.95,1.0,1.04])[None,None,:]
    snow_lum=snow.mean(axis=2);snow_tint=np.array([213.,228.,241.])[None,None,:]+(snow_lum-snow_lum.mean())[...,None]*.58
    rgb=base*(1-frost[...,None])+snow_tint*frost[...,None]
    save(rgb,out/"glacier_frosted_paving_albedo.png")
    norm=load("glacier_strata_normal")/127.5-1;sn=load("glacier_snow_normal")/127.5-1
    v=norm*(1-frost[...,None]*.7)+sn*(frost[...,None]*.7)
    height=-fissures*.12+coarse*.031
    v[...,0]-=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*4
    v[...,1]+=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*4
    v/=np.maximum(np.linalg.norm(v,axis=2,keepdims=True),.0001)
    save((v+1)*127.5,out/"glacier_frosted_paving_normal.png")
    sm=np.uint8(np.clip((.26+.12*coarse-frost*.12-fissures*.08)*255,8,105))
    zero=np.zeros_like(sm);save(np.stack([zero,zero,zero,sm],axis=2),out/"glacier_frosted_paving_metallicsmooth.png")
    ao=load("glacier_strata_occlusion").mean(axis=2);ao=np.clip(ao*.68+80-fissures*32,75,255)
    save(np.stack([ao,ao,ao],axis=2),out/"glacier_frosted_paving_occlusion.png")
    print("GLACIER MATERIAL PASS: 4 tileable 1024px maps")
if __name__=="__main__":main(sys.argv[1])
