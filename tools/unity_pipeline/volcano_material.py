"""Weathered basalt, nonrepeating flow channels and volcanic atmosphere.
Original tileable derivatives of existing audited CC0 scans (no concept paint)."""
from pathlib import Path
import sys
import numpy as np
from PIL import Image, ImageOps
from hero_materials import fine_noise,cracks,luma
ROOT=Path(__file__).resolve().parents[2]
SOURCE=ROOT/"tools/unity_pipeline/third_party/extreme-biomes/Textures"
AUTHORED_SKY=ROOT/"client/assets/art/citadel/textures/sky_citadel.png"
N=1024
CLIFF=ROOT/"tools/unity_pipeline/third_party/volcanic-cliff/coastal_cliff_01/textures"
DEPS=("volcanic_paving_albedo","volcanic_paving_normal","volcanic_paving_occlusion","extreme_face_albedo","extreme_face_normal","extreme_crust_albedo","sky_extreme_volcano")
def load(key):
    return np.asarray(Image.open(SOURCE/(key+".png")).convert("RGB").resize((N,N),Image.Resampling.LANCZOS),dtype=np.float32)
def save(x,path):Image.fromarray(np.uint8(np.clip(x,0,255))).save(path,optimize=True)
def lava_field(size=512):
    """Metric-free periodic cooled sheets. Uneven, elongated polygonal
    islands are warped before the distance calculation; RGB stores seam
    distance, directional temperature and persistent plate pigment.
    This is numerical material data, not a baked emission image."""
    rng=np.random.default_rng(628107)
    n=size
    x,y=np.meshgrid(np.arange(n,dtype=np.float32)/n,np.arange(n,dtype=np.float32)/n)
    def noise(seed,scale):
        return np.asarray(Image.fromarray(np.float32(fine_noise(seed,scale)),mode="F").resize((n,n),Image.Resampling.BILINEAR))
    warp1=noise(8188,6)*.68+noise(8189,19)*.32
    warp2=noise(9131,7)*.70+noise(9132,23)*.30
    x=(x+(warp1-.5)*.115+.022*np.sin(2*np.pi*(y*3+x)))%1
    y=(y+(warp2-.5)*.13+.024*np.sin(2*np.pi*(x*2-y)))%1
    first=np.full((n,n),100.,dtype=np.float32)
    second=first.copy();pigment=np.zeros_like(first)
    for row in range(7):
        for col in range(5):
            sx=(col+.5+rng.uniform(-.48,.48))/5
            sy=(row+.5+rng.uniform(-.48,.48))/7
            dx=np.abs(x-sx);dy=np.abs(y-sy)
            d=np.sqrt((np.minimum(dx,1-dx)*5)**2+(np.minimum(dy,1-dy)*7)**2)
            replace=d<first;second=np.where(replace,first,np.minimum(second,d))
            first=np.minimum(first,d);pigment=np.where(replace,rng.uniform(.25,.95),pigment)
    border=np.clip((second-first)*1.55,0,1)
    # Small asymmetry and corrugation on the melt, not animated plate IDs.
    phase=np.arange(n,dtype=np.float32)*2*np.pi/n
    ripple=np.sin(phase[None,:]*13+phase[:,None]*5+warp1*12+warp2*7)*.5+.5
    temperature=np.clip(ripple*.42+warp2*.38+noise(6173,62)*.20,0,1)
    return np.stack([border,temperature,pigment],axis=2)

def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    rock=load("volcanic_paving_albedo");face=load("extreme_face_albedo");crust=load("extreme_crust_albedo")
    a=luma(rock*.48+face*.37+crust*.15)
    n=fine_noise(791,8)*.75+fine_noise(792,21)*.25
    cracks_map=cracks(901,12,4)
    fine=fine_noise(1722,144)
    pigment=np.maximum(0,fine_noise(2112,18)-.43)*2
    color=(a-a.mean())*1.35+(n-.5)*29+(fine-.5)*14-cracks_map*57
    base=np.array([119,112,122])[None,None,:]+color[...,None]*np.array([1,.94,.96])
    base+=pigment[...,None]*np.array([13,2,-12])
    save(base,out/"volcanic_weathered_albedo.png")
    norm=load("volcanic_paving_normal")/127.5-1;other=load("extreme_face_normal")/127.5-1
    v=norm*.6+other*.4;h=-cracks_map*.19+(n-.5)*.027
    v[...,0]-=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*4
    v[...,1]+=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*4
    v/=np.maximum(np.linalg.norm(v,axis=2,keepdims=True),.001)
    save((v+1)*127.5,out/"volcanic_weathered_normal.png")
    sm=np.uint8(np.clip((.17+.14*n-cracks_map*.09)*255,9,90));zero=np.zeros_like(sm)
    save(np.stack([zero,zero,zero,sm],axis=2),out/"volcanic_weathered_metallicsmooth.png")
    ao=np.clip(load("volcanic_paving_occlusion").mean(axis=2)*.73+64-cracks_map*36,40,255);save(np.stack([ao,ao,ao],axis=2),out/"volcanic_weathered_occlusion.png")
    field=lava_field()
    save(field*255,out/"volcanic_flow_field.png")
    print("Fraction of cooled field, pool / basin:",
          round(float((field[...,0]>.20).mean()),3),
          round(float((field[...,0]>.105).mean()),3))
    # Atlas is retained intact across the three cliff crops; no reprojecting
    # approximate UVs. Grade sandstone into charcoal and ash-purple basalt.
    scan=np.asarray(Image.open(CLIFF/"coastal_cliff_01_diff_1k.jpg").convert("RGB"),dtype=np.float32)
    lum=luma(scan);tone=np.clip((lum-lum.mean())*.93+99,22,184)
    cliff=np.stack([tone*.99+5,tone*.95+2,tone*1.02+4],axis=2)
    save(cliff,out/"volcanic_cliffscan_albedo.png")
    Image.open(CLIFF/"coastal_cliff_01_nor_gl_1k.jpg").convert("RGB").save(out/"volcanic_cliffscan_normal.png")
    ao,rough,_=Image.open(CLIFF/"coastal_cliff_01_arm_1k.jpg").convert("RGB").split()
    blank=Image.new("L",ao.size)
    Image.merge("RGBA",(blank,blank,blank,ImageOps.invert(rough).point(lambda x:round(x*.72)))).save(out/"volcanic_cliffscan_metallicsmooth.png")
    Image.merge("RGB",(ao,ao,ao)).save(out/"volcanic_cliffscan_occlusion.png")
    # The existing CC0-derived cloudy panorama already has correct projection.
    # Preserve its photographic cloud density while adding cool upper ash and
    # a low warm haze. Longitude wraps: no painted scenery in a sky image.
    sky=np.asarray(Image.open(SOURCE/"sky_extreme_volcano.png").convert("RGB"),dtype=np.float32)/255
    h,w,_=sky.shape;y=np.arange(h,dtype=np.float32)[:,None,None]/h
    angle=np.arange(w,dtype=np.float32)[None,:,None]*2*np.pi/w
    lum=sky[...,0:1]*.2126+sky[...,1:2]*.7152+sky[...,2:3]*.0722
    cool=np.array([.13,.105,.19])+lum*np.array([.85,.83,1.08])
    warm=np.array([.21,.066,.041])+lum*np.array([1.05,.57,.36])
    light=(.48+.33*np.cos(angle-2.1))*np.exp(-((y-.48)/.21)**2)
    photo=cool*(1-light)+warm*light
    # Retain the distinctive authored cloud contours from our own existing
    # panorama; regrade and rotate to achieve a completely different ash sky.
    # Mixing the CC0 photographic horizon avoids uniform synthetic gradients.
    paint=np.asarray(Image.open(AUTHORED_SKY).convert("RGB").resize((w,h),Image.Resampling.LANCZOS),dtype=np.float32)/255
    paint=np.roll(paint,327,axis=1)
    l=paint[...,0:1]*.24+paint[...,1:2]*.64+paint[...,2:3]*.12
    hot=np.clip((paint[...,0:1]-paint[...,2:3])*.95+.34,0,1)
    contour=np.clip((l-.14)*1.65,0,1)
    coal=np.array([.10,.095,.145])+contour*np.array([.35,.32,.40])
    amber=np.array([.20,.070,.045])+contour*np.array([.70,.39,.24])
    illum=(.46+.30*np.cos(angle-2.2))*np.exp(-((y-.50)/.23)**2)
    clouds=coal*(1-hot*.66)+amber*hot*.66
    clouds=clouds*(1-illum*.25)+amber*illum*.25
    result=clouds*.90+photo*.10
    fade=np.clip((y-.57)*2.8,0,.94)
    result=result*(1-fade)+np.array([.19,.065,.061])*fade
    save(result*255,out/"sky_volcanic_caldera.png")
    print("VOLCANO MATERIAL PASS: basalt PBR, flow field, ash panorama")
if __name__=="__main__":main(sys.argv[1])
