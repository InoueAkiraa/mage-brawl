"""Warm white limestone and cloud/cascade fields from original and audited CC0
sources. The concept art is never baked as a geometry texture."""
from pathlib import Path
import sys,math
import numpy as np
from PIL import Image
from hero_materials import fine_noise,cracks,luma
ROOT=Path(__file__).resolve().parents[2]
ENV=ROOT/"tools/unity_pipeline/third_party/environment-library/Textures"
BIOME=ROOT/"tools/unity_pipeline/third_party/biome-library/Textures"
CITADEL=ROOT/"client/assets/art/citadel/textures/sky_citadel.png"
N=1024
def load(name):return np.asarray(Image.open(ENV/(name+".png")).convert("RGB").resize((N,N)),dtype=np.float32)
def save(x,p):Image.fromarray(np.uint8(np.clip(x,0,255))).save(p,optimize=True)
def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    mason=load("library_masonry_albedo");stone=load("library_rocksurface_albedo");rock=load("library_escarpment_albedo")
    lum=luma(mason*.35+stone*.43+rock*.22)
    n=fine_noise(5101,8)*.72+fine_noise(5102,28)*.28;grain=fine_noise(5103,142)
    f=cracks(7121,10,3);pigment=np.clip(fine_noise(8723,13)-.44,0,.36)
    tone=(lum-lum.mean())*1.18+(n-.5)*27+(grain-.5)*15-f*52
    rgb=np.array([164,151,134])[None,None,:]+tone[...,None]*np.array([1,.96,.91])+pigment[...,None]*np.array([9,1,-10])
    save(rgb,out/"sky_limestone_albedo.png")
    norm=load("library_rocksurface_normal")/127.5-1;n2=load("library_escarpment_normal")/127.5-1
    v=norm*.66+n2*.34;h=-f*.17+(n-.5)*.03
    v[...,0]-=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*4
    v[...,1]+=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*4
    v/=np.maximum(np.linalg.norm(v,axis=2,keepdims=True),.001)
    save((v+1)*127.5,out/"sky_limestone_normal.png")
    sm=np.uint8(np.clip((.22+.13*n-f*.09)*255,9,100));zero=np.zeros_like(sm)
    save(np.stack([zero,zero,zero,sm],axis=2),out/"sky_limestone_metallicsmooth.png")
    ao=np.clip(load("library_rocksurface_occlusion").mean(axis=2)*.73+60-f*32,45,255)
    save(np.repeat(ao[...,None],3,axis=2),out/"sky_limestone_occlusion.png")
    # Periodic 3-channel noise for soft cloud tonal texture and moving streams.
    a=fine_noise(1902,8)*.72+fine_noise(1903,23)*.28
    b=fine_noise(281,13)*.61+fine_noise(282,49)*.39
    c=fine_noise(791,77)*.64+fine_noise(792,143)*.36
    field=np.stack((a,b,c),axis=2)
    save(np.asarray(Image.fromarray(np.uint8(field*255)).resize((512,512),Image.Resampling.LANCZOS)),out/"sky_cloud_flow_field.png")
    sky=np.asarray(Image.open(BIOME/"sky_day.png").convert("RGB").resize((2048,1024)),dtype=np.float32)/255
    paint=np.asarray(Image.open(CITADEL).convert("RGB").resize((2048,1024)),dtype=np.float32)/255
    paint=np.roll(paint,291,axis=1);h,w,_=sky.shape;y=np.arange(h)[:,None,None]/h
    light=paint[...,0:1]*.22+paint[...,1:2]*.65+paint[...,2:3]*.13
    coverage=np.clip((light-.18)*1.52,0,1)
    cloud=np.array([.12,.28,.60])+coverage*np.array([.83,.65,.38])
    warmth=np.clip((paint[...,0:1]-paint[...,2:3])*.70+.15,0,.65)
    cloud=cloud*(1-warmth*.34)+np.array([1.0,.83,.69])*warmth*.34
    amount=np.clip(.33+(.48-y)*.20,0,.46)
    color=sky*(1-amount)+cloud*amount
    # Keep the authentic blue opening, with pale golden cloud edges.
    save(color*255,out/"sky_ruins_clouds.png")
    print("SKY MATERIAL PASS: limestone PBR, flowing cloud field and sunlit panorama")
if __name__=="__main__":main(sys.argv[1])
