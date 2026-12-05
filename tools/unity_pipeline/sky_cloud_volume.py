"""Tileable, deterministic 64³ cloud density data (not a painted sky).
RGBA atlas contains low-frequency cellular billow, finer fBm, broad coverage
and cellular erosion. Unity reconstructs the actual Texture3D during build.
"""
from pathlib import Path
import sys,numpy as np
from PIL import Image
N=64

def value_noise(seed,cells):
    rng=np.random.default_rng(seed);g=rng.random((cells,cells,cells),dtype=np.float32)
    p=np.arange(N,dtype=np.float32)*cells/N
    a=p.astype(int);t=p-a;t=t*t*(3-2*t)
    out=np.zeros((N,N,N),np.float32)
    for z in (0,1):
        for y in (0,1):
            for x in (0,1):
                wz=(t if z else 1-t)[:,None,None];wy=(t if y else 1-t)[None,:,None];wx=(t if x else 1-t)[None,None,:]
                out+=g[(a[:,None,None]+z)%cells,(a[None,:,None]+y)%cells,(a[None,None,:]+x)%cells]*wz*wy*wx
    return out

def worley(seed,cells):
    rng=np.random.default_rng(seed);points=rng.uniform(.07,.93,(cells,cells,cells,3)).astype(np.float32)
    p=np.arange(N,dtype=np.float32)*cells/N;a=np.floor(p).astype(int);f=p-a
    out=np.full((N,N,N),20,dtype=np.float32)
    for dz in (-1,0,1):
      for dy in (-1,0,1):
        for dx in (-1,0,1):
            q=points[(a[:,None,None]+dz)%cells,(a[None,:,None]+dy)%cells,(a[None,None,:]+dx)%cells]
            d=(q[...,0]+dx-f[None,None,:])**2+(q[...,1]+dy-f[None,:,None])**2+(q[...,2]+dz-f[:,None,None])**2
            out=np.minimum(out,d)
    return 1-np.clip(np.sqrt(out)*.87,0,1)

def main(output):
    out=Path(output);out.mkdir(parents=True,exist_ok=True)
    b=worley(882,5);v=value_noise(196,5);fine=worley(813,13)
    billow=np.clip(b*.66+v*.34,0,1)
    detail=value_noise(281,11)*.44+value_noise(2813,23)*.31+fine*.25
    coverage=value_noise(723,3)*.70+value_noise(7230,7)*.30
    erosion=worley(2711,20)
    field=np.stack((billow,detail,coverage,erosion),axis=-1)
    atlas=np.zeros((512,512,4),dtype=np.uint8)
    for z in range(N):
        # Row zero in the atlas represents volume y=0; the Editor flips
        # the image-space rows when converting Unity's bottom-left origin.
        x=z%8;y=z//8
        atlas[y*N:(y+1)*N,x*N:(x+1)*N]=np.uint8(np.clip(field[z],0,1)*255+.5)
    Image.fromarray(atlas,"RGBA").save(out/"sky_cloud_density_atlas.png",optimize=True)
    assert field.shape==(N,N,N,4) and np.isfinite(field).all()
    print("SKY CLOUD DATA PASS",field.shape,[(round(float(field[...,i].min()),3),round(float(field[...,i].max()),3),round(float(field[...,i].mean()),3)) for i in range(4)])
if __name__=="__main__":main(sys.argv[1])
