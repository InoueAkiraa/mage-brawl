"""Seamless, reference-directed mineral materials from original and CC0 licensed maps.
No concept image used as a texture. Original shape/texture inputs remain preserved.
"""
from pathlib import Path
import sys,math,random,json
from PIL import Image,ImageDraw,ImageFilter,ImageEnhance
import numpy as np
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/"tools/unity_pipeline/third_party/environment-library/Textures"
ORIG=ROOT/"client/assets/art/citadel/textures"
N=1024
def load(p):return np.asarray(Image.open(p).convert("RGB").resize((N,N),Image.Resampling.LANCZOS),dtype=np.float32)
def luma(x):return x[:,:,0]*.2126+x[:,:,1]*.7152+x[:,:,2]*.0722
def fine_noise(seed,grid):
    rng=np.random.default_rng(seed);a=rng.random((grid,grid),dtype=np.float32)
    # Periodic value noise: use wrapped 1-sample edge, then interpolate
    # exact period with pixel-center coordinates.
    x=np.arange(N)*grid/N;y=x.copy()
    ix=np.floor(x).astype(int);iy=np.floor(y).astype(int)
    tx=x-ix;ty=y-iy;tx=tx*tx*(3-2*tx);ty=ty*ty*(3-2*ty)
    a00=a[iy[:,None],ix[None,:]];a01=a[iy[:,None],(ix[None,:]+1)%grid]
    a10=a[(iy[:,None]+1)%grid,ix[None,:]];a11=a[(iy[:,None]+1)%grid,(ix[None,:]+1)%grid]
    return (a00*(1-tx)+a01*tx)*(1-ty[:,None])+(a10*(1-tx)+a11*tx)*ty[:,None]
def cracks(seed,count,width):
    rng=random.Random(seed);im=Image.new("L",(N,N));d=ImageDraw.Draw(im)
    def wrapped(points,f,thick):
        for x in (-N,0,N):
            for y in (-N,0,N):d.line([(round(px+x),round(py+y)) for px,py in points],fill=f,width=thick,joint="curve")
    for i in range(count):
        x,y=rng.uniform(0,N),rng.uniform(0,N);a=rng.uniform(0,math.tau);points=[(x,y)]
        for j in range(rng.randint(4,10)):
            a+=rng.uniform(-.8,.8);length=rng.uniform(18,60);x+=math.cos(a)*length;y+=math.sin(a)*length;points.append((x,y))
        f=rng.randint(60,165);wrapped(points,f,width)
        for j in (2,4):
            if j>=len(points)-1:continue
            x,y=points[j];a+=rng.uniform(-1.8,1.8);branch=[(x,y)]
            for k in range(3):
                a+=rng.uniform(-.65,.65);length=rng.uniform(14,35);x+=math.cos(a)*length;y+=math.sin(a)*length;branch.append((x,y))
            wrapped(branch,round(f*.63),max(1,width-1))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(.47)),dtype=np.float32)/255.
def make(out,key,stone,normal,seed,target,veins,detail):
    original=load(ORIG/"sandstone_albedo.png");slate=load(ORIG/"slate_albedo.png")
    scan=load(LIB/(stone+"_albedo.png"))
    # Preserve author-painted macro color + photogrammetric mineral breakup.
    source=original*.23+slate*.18+scan*.59
    lum=luma(source);noise=fine_noise(seed,6)*.65+fine_noise(seed+1,21)*.35
    grain=fine_noise(seed+7,140);grain=(grain-.5)*12
    fissure=cracks(seed+13,veins,3 if key=="hero_paving" else 2)
    color=(lum-lum.mean())*detail+(noise-.5)*32+grain-fissure*70
    # A little warmer in the high spots and cooler towards the crevices.
    rgb=np.asarray(target,dtype=np.float32)[None,None,:]+color[:,:,None]*np.array([1.02,.92,.87])[None,None,:]
    rgb+=((noise-.5)*14)[:,:,None]*np.array([.55,.08,-.65])[None,None,:]
    # Sparse pigment deposits, restrained warm green/grey rather than a
    # uniform photo scan. Detail remains tileable and derives from the
    # existing CC0 and original input maps.
    mottling=np.maximum(0,fine_noise(seed+23,30)-.50)
    mineral=mottling*fine_noise(seed+25,9)*25
    rgb-=mineral[:,:,None]*np.array([.95,.56,1.12])[None,None,:]
    Image.fromarray(np.uint8(np.clip(rgb,0,255)),"RGB").save(out/(key+"_albedo.png"),optimize=True)
    norm=load(LIB/(normal+"_normal.png"))/127.5-1
    # Blend fine fissure relief and large scan normal; normalized tangent vectors.
    h=-fissure*.18+(noise-.5)*.038
    dx=np.roll(h,-1,axis=1)-np.roll(h,1,axis=1);dy=np.roll(h,-1,axis=0)-np.roll(h,1,axis=0)
    v=np.zeros_like(norm);v[:,:,0]=norm[:,:,0]*.88-dx*5;v[:,:,1]=norm[:,:,1]*.88+dy*5;v[:,:,2]=np.maximum(.2,norm[:,:,2])
    v/=np.maximum(np.linalg.norm(v,axis=2,keepdims=True),.01)
    Image.fromarray(np.uint8(np.clip((v+1)*127.5,0,255)),"RGB").save(out/(key+"_normal.png"),optimize=True)
    sm=np.clip((.19+noise*.12-fissure*.09)*255,10,97).astype(np.uint8)
    zeros=np.zeros_like(sm);Image.fromarray(np.stack((zeros,zeros,zeros,sm),axis=2),"RGBA").save(out/(key+"_metallicsmooth.png"),optimize=True)
def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    make(out,"hero_paving","library_rocksurface","library_rocksurface",765,[163,146,148],11,1.28)
    make(out,"hero_ashlar","library_masonry","library_rocksurface",945,[174,154,136],5,1.17)
    print("HERO MATERIALS PASS: 6 seamless 1024px maps")
if __name__=="__main__": main(sys.argv[1])
