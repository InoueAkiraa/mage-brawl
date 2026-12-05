"""Seamless weathered woodland paving, soil and botanical leaf veins.
Uses existing recorded CC0 scans; no concept art pasted onto the floor."""
from pathlib import Path
import math,sys,random
import numpy as np
from PIL import Image,ImageDraw
from hero_materials import fine_noise,cracks,luma
ROOT=Path(__file__).resolve().parents[2]
ENV=ROOT/"tools/unity_pipeline/third_party/environment-library/Textures"
ORIGINAL=ROOT/"client/assets/art/citadel/textures"
BIOME=ROOT/"tools/unity_pipeline/third_party/biome-library/Textures"
N=1024
def load(p):return np.asarray(Image.open(p).convert("RGB").resize((N,N),Image.Resampling.LANCZOS),dtype=np.float32)
def save(x,p):Image.fromarray(np.uint8(np.clip(x,0,255))).save(p,optimize=True)
def pbr(out,name,color,normal,occlusion,roughness):
    save(color,out/(name+"_albedo.png"))
    normal/=np.maximum(np.linalg.norm(normal,axis=2,keepdims=True),.001)
    save((normal+1)*127.5,out/(name+"_normal.png"))
    sm=np.uint8(np.clip(roughness*255,6,105));zero=np.zeros_like(sm)
    save(np.stack([zero,zero,zero,sm],axis=2),out/(name+"_metallicsmooth.png"))
    save(np.repeat(occlusion[...,None],3,axis=2),out/(name+"_occlusion.png"))
def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    stone=load(ENV/"library_rocksurface_albedo.png");wall=load(ENV/"library_mosswall_albedo.png");moss=load(ORIGINAL/"moss_albedo.png")
    n=fine_noise(113,8)*.68+fine_noise(114,23)*.32;grain=fine_noise(998,147)
    fissures=cracks(913,11,3)
    rock=luma(stone*.74+wall*.26);m=luma(moss)
    mineral=(rock-rock.mean())*1.25+(n-.5)*31+(grain-.5)*11-fissures*51
    clay=np.array([143,139,127])[None,None,:]+mineral[...,None]*np.array([1,.96,.92])
    growth=np.clip((fine_noise(511,12)*.74+fine_noise(521,28)*.26-.57)*1.65+fissures*.21,0,.62)
    green=np.array([86,101,57])[None,None,:]+(m-m.mean())[...,None]*.65
    rgb=clay*(1-growth[...,None])+green*growth[...,None]
    nr=load(ENV/"library_rocksurface_normal.png")/127.5-1;nm=load(ORIGINAL/"moss_normal.png")/127.5-1
    normal=nr*(1-growth[...,None]*.75)+nm*growth[...,None]*.75
    he=-fissures*.13+(n-.5)*.025
    normal[...,0]-=(np.roll(he,-1,axis=1)-np.roll(he,1,axis=1))*4
    normal[...,1]+=(np.roll(he,-1,axis=0)-np.roll(he,1,axis=0))*4
    ao=np.clip(load(ENV/"library_rocksurface_occlusion.png").mean(axis=2)*.68+70-fissures*33,50,255)
    pbr(out,"forest_weathered_paving",rgb,normal,ao,.19+n*.12-growth*.08)
    # Natural visible soil patches with leaf litter integrated in the texture.
    terrain=(rock-rock.mean())*.72+(m-m.mean())*.53+(n-.5)*30+(grain-.5)*14
    growth=np.clip((fine_noise(990,8)*.71+fine_noise(991,24)*.29-.29)*1.25,0,.84)
    earth=np.array([77,64,46])[None,None,:]+terrain[...,None]*np.array([1,.89,.76])
    green=np.array([89,110,57])[None,None,:]+(m-m.mean())[...,None]*.83
    soil=earth*(1-growth[...,None])+green*growth[...,None]
    img=Image.fromarray(np.uint8(np.clip(soil,0,255)));d=ImageDraw.Draw(img);rng=random.Random(270)
    for k in range(230):
        x,y=rng.uniform(0,N),rng.uniform(0,N);a=rng.uniform(0,math.tau);l=rng.uniform(5,21);r=l*.32
        pts=[(-l,0),(-l*.18,r),(l*.55,r*.70),(l,0),(l*.55,-r*.70),(-l*.18,-r)]
        col=rng.choice([(107,88,48),(118,94,51),(80,91,43),(79,62,39)])
        for sx in (-N,0,N):
            for sy in (-N,0,N):
                d.polygon([(x+sx+u*math.cos(a)-v*math.sin(a),y+sy+u*math.sin(a)+v*math.cos(a)) for u,v in pts],fill=col)
    norm=nr*.30+nm*.70
    pbr(out,"forest_leaf_litter",np.asarray(img,dtype=float),norm,np.clip(ao*.7+35,35,255),.12+n*.09)
    # Leaf UV material for sculpted actual leaf geometry. A subtle central rib
    # and branch veins use the same original UV layout for every broadleaf.
    size=512;y,x=np.mgrid[0:size,0:size]/(size-1)
    edge=np.abs(x-.5)*2;center=np.exp(-((x-.5)/.009)**2)
    lines=np.exp(-((np.sin((y+edge*.22)*math.pi*6))/.15)**2)*np.clip(edge*2,0,1)
    vein=np.clip(center*.63+lines*.23,0,.8)
    value=1-.15*edge+.085*np.sin(y*9)+.035*np.sin(x*84)*np.sin(y*64)
    rgb=np.array([133,162,73])[None,None,:]*value[...,None]+vein[...,None]*np.array([65,53,20])
    save(rgb,out/"forest_leaf_vein_albedo.png")
    shade=np.clip(235-35*edge+vein*14,140,255)
    save(np.repeat(shade[...,None],3,axis=2),out/"forest_leaf_vein_occlusion.png")
    sky=np.asarray(Image.open(BIOME/"sky_day.png").convert("RGB").resize((2048,1024)),dtype=np.float32)/255
    forest=np.asarray(Image.open(BIOME/"sky_forest.png").convert("RGB").resize((2048,1024)),dtype=np.float32)/255
    h,w,_=sky.shape;y=np.arange(h)[:,None,None]/h;angle=np.arange(w)[None,:,None]/w*math.tau
    light=(sky[...,0:1]*.21+sky[...,1:2]*.72+sky[...,2:3]*.07)
    sky_cool=np.array([.15,.31,.37])+light*np.array([.46,.48,.48])
    sunGlow=(.32+.30*np.cos(angle-2.35))*np.exp(-((y-.32)/.25)**2)
    sky_warm=np.array([.24,.31,.30])+light*np.array([.65,.61,.39])
    sky=sky_cool*(1-sunGlow)+sky_warm*sunGlow
    horizon=np.clip((y-.38)*2.5,0,.72)
    sky=sky*(1-horizon)+forest*horizon
    save(sky*255,out/"sky_forest_canopy.png")
    print("FOREST MATERIAL PASS: two PBR sets, leaf UV maps and canopy sky")
if __name__=="__main__":main(sys.argv[1])
