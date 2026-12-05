"""Twilight slate, a crater-textured moon and a layered nocturnal panorama.
Original weathering maps combine existing audited CC0 scans."""
from pathlib import Path
import sys,math
import numpy as np
from PIL import Image
from hero_materials import fine_noise,cracks,luma
from citadel_surface_material import scan,write,grade
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/"tools/unity_pipeline/third_party/extreme-biomes/Textures"
CITADEL=ROOT/"client/assets/art/citadel/textures/sky_citadel.png"
N=1024
def load(key):return np.asarray(Image.open(SRC/(key+".png")).convert("RGB").resize((N,N)),dtype=np.float32)
def save(x,p):Image.fromarray(np.uint8(np.clip(x,0,255))).save(p,optimize=True)
def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    slate=load("sanctuary_paving_albedo");wall=load("sanctuary_ashlar_albedo");face=load("extreme_face_albedo")
    lum=luma(slate*.51+wall*.31+face*.18);n=fine_noise(7191,7)*.65+fine_noise(7192,27)*.35
    grain=fine_noise(7193,142);fracture=cracks(881,13,3)
    tone=(lum-lum.mean())*1.25+(n-.5)*28+(grain-.5)*12-fracture*58
    rgb=np.array([136,131,147])[None,None,:]+tone[...,None]*np.array([.96,.92,1.02])
    rgb+=(fine_noise(522,18)-.5)[...,None]*np.array([13,4,-7])
    save(rgb,out/"sanctuary_weathered_albedo.png")
    normal=load("sanctuary_paving_normal")/127.5-1;n2=load("extreme_face_normal")/127.5-1
    v=normal*.64+n2*.36;h=-fracture*.15+(n-.5)*.026
    v[...,0]-=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*4
    v[...,1]+=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*4
    v/=np.maximum(np.linalg.norm(v,axis=2,keepdims=True),.001)
    save((v+1)*127.5,out/"sanctuary_weathered_normal.png")
    sm=np.uint8(np.clip((.19+.13*n-fracture*.08)*255,9,100));zero=np.zeros_like(sm)
    save(np.stack([zero,zero,zero,sm],axis=2),out/"sanctuary_weathered_metallicsmooth.png")
    ao=np.clip(load("sanctuary_paving_occlusion").mean(axis=2)*.75+57-fracture*39,45,255)
    save(np.repeat(ao[...,None],3,axis=2),out/"sanctuary_weathered_occlusion.png")
    # Real tileable mineral scans chosen by the art direction, instead of
    # multiplying a photograph of an entire mosaic into each physical tile.
    c,no,rough,occ=scan('rock_boulder_cracked')
    rgb=grade(c,(132,130,149),1.47,6171)
    fine=fine_noise(561,38);grain=fine_noise(562,111)
    swirls=(fine-.5)*15+(grain-.5)*5
    rgb+=swirls[...,None]*np.array([1,.94,1.02])
    write(out,'sanctuary_flagstone',rgb,no,np.clip(rough*.86+.08,.64,.99),np.clip(occ*.85+20,0,255))
    c,no,rough,occ=scan('rock_pitted_mossy')
    # Muted cold lichen on sheltered joints, not lush forest-green carpet.
    rgb=grade(c,(103,101,96),1.26,8172)
    rgb+=(fine_noise(8173,11)-.5)[...,None]*np.array([8,11,-4])
    write(out,'sanctuary_lichen',rgb,no,np.clip(rough*.92+.06,.72,.99),occ)
    # Equirectangular mineral/crater albedo for the actual moon sphere.
    w,h=1024,512;lon=np.arange(w,dtype=np.float32)[None,:]/w*math.tau;lat=(np.arange(h,dtype=np.float32)[:,None]/h-.5)*math.pi
    xx=np.cos(lat)*np.cos(lon);yy=np.cos(lat)*np.sin(lon);zz=np.broadcast_to(np.sin(lat),(h,w))
    rng=np.random.default_rng(5172);field=np.zeros((h,w),dtype=np.float32)
    for k in range(48):
        a=rng.uniform(0,math.tau);z=rng.uniform(-1,1);r=math.sqrt(1-z*z);cx,cy,cz=r*math.cos(a),r*math.sin(a),z
        rad=rng.uniform(.035,.16) if k>12 else rng.uniform(.14,.31)
        d=np.sqrt(np.maximum(0,2-2*(xx*cx+yy*cy+zz*cz)))/rad
        # Dark basalt basin, lit raised rim, fine secondary ejecta.
        bowl=-rng.uniform(.07,.22)*np.exp(-(d/.68)**2)
        rim=np.exp(-((d-.91)/.14)**2)*rng.uniform(.07,.14)
        asymmetric=rim*(.56+.44*(xx-cx)*4)
        field+=bowl+asymmetric
    rock=np.asarray(Image.open(SRC/"extreme_crust_albedo.png").convert("RGB").resize((w,h)),dtype=np.float32)
    mineral=luma(rock);mineral=(mineral-mineral.mean())/255
    maria=np.asarray(Image.fromarray(np.uint8(fine_noise(712,9)*255)).resize((w,h)),dtype=np.float32)/255
    moon=np.clip(.66+field+mineral*.40-(maria-.43)*.28,.18,.96)
    save(moon[...,None]*np.array([239,232,246])[None,None,:],out/"sanctuary_moon.png")
    # Rich night cloud contours from the project's existing sky, with CC0
    # photographic atmosphere as an independent layer.
    photo=np.asarray(Image.open(SRC/"sky_extreme_sanctuary.png").convert("RGB").resize((2048,1024)),dtype=np.float32)/255
    paint=np.asarray(Image.open(CITADEL).convert("RGB").resize((2048,1024)),dtype=np.float32)/255
    paint=np.roll(paint,481,axis=1)
    h,w,_=paint.shape;y=np.arange(h)[:,None,None]/h;a=np.arange(w)[None,:,None]/w*math.tau
    L=paint[...,0:1]*.22+paint[...,1:2]*.64+paint[...,2:3]*.14
    bright=np.clip((L-.16)*1.42,0,1)
    cool=np.array([.062,.057,.136])+bright*np.array([.34,.31,.51])
    pale=np.array([.11,.10,.24])+bright*np.array([.50,.43,.68])
    glow=(.24+.24*np.cos(a-2.5))*np.exp(-((y-.30)/.31)**2)
    clouds=cool*(1-glow)+pale*glow
    color=clouds*.84+photo*.16
    down=np.clip((y-.62)*2.8,0,.94);color=color*(1-down)+np.array([.083,.055,.14])*down
    save(color*255,out/"sky_sanctuary_moonlight.png")
    print("SANCTUARY MATERIAL PASS: twilight slate, lunar craters, nocturnal panorama")
if __name__=="__main__":main(sys.argv[1])
