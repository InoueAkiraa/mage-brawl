#!/usr/bin/env python3
"""Deterministic, tileable hand-painted PBR textures and a painted sky. No external assets."""
from pathlib import Path
import argparse
import numpy as np
from scipy.ndimage import gaussian_filter, map_coordinates
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
DEFAULT = ROOT / 'client/assets/art/citadel/textures'
PAINTED = ROOT / 'tools/art_pipeline/source/painted'

def rgb(hexstr):
    return np.array([int(hexstr[i:i+2],16) for i in (0,2,4)], dtype=np.float32)/255

def noise(n, seed, grids=(4, 11, 27, 67), amps=(.48,.27,.16,.09)):
    rng=np.random.default_rng(seed)
    yy,xx=np.mgrid[:n,:n].astype(np.float32)/n
    out=np.zeros((n,n),np.float32)
    for k,a in zip(grids,amps):
        cells=rng.random((k,k)).astype(np.float32)
        out+=a*map_coordinates(cells,[yy*k,xx*k],order=3,mode='grid-wrap')
    return np.clip(out,0,1)

def smooth(a,b,x):
    f=np.clip((x-a)/(b-a),0,1); return f*f*(3-2*f)

def save(out, name, arr):
    Image.fromarray(np.uint8(np.clip(arr,0,1)*255+.5)).save(out/(name+'.png'),optimize=True)

def maps(out,name,col,h,rough,strength=.8):
    n=h.shape[0]; dx=(np.roll(h,-1,1)-np.roll(h,1,1))*n*strength*.5
    dy=(np.roll(h,-1,0)-np.roll(h,1,0))*n*strength*.5
    norm=np.stack([-dx,dy,np.ones_like(dx)],-1)
    norm/=np.linalg.norm(norm,axis=-1,keepdims=True)
    save(out,name+'_albedo',col); save(out,name+'_normal',norm*.5+.5); save(out,name+'_roughness',rough)


def periodize(a, axes=(0,1), band=36):
    """Blend edge color discontinuities into narrow, symmetric bands; keep painted interior."""
    a=a.copy()
    for axis in axes:
        v=np.moveaxis(a,axis,0); b=min(band,len(v)//4)
        delta=(v[0]-v[-1])*.5
        for i in range(b):
            w=(1-i/max(b-1,1))**2
            v[i]-=delta*w;v[-1-i]+=delta*w
        a=np.moveaxis(v,0,axis)
    return np.clip(a,0,1)


def painted_surface(out,name,n=512,base_rough=.86):
    src=PAINTED/(name+'.png')
    if not src.exists(): return False
    a=np.asarray(Image.open(src).convert('RGB').resize((n,n),Image.Resampling.LANCZOS),dtype=np.float32)/255
    a=periodize(a,band=max(12,n//30))
    luminance=a@np.array([.2126,.7152,.0722],np.float32)
    # Derive bounded relief from painted crevices and surface microstructure. Color remains original.
    local=gaussian_filter(luminance,1.25,mode='wrap')
    broad=gaussian_filter(local,n/28,mode='wrap')
    detail=local-broad
    if name=='flagstone':
        # Painted color stays the source. Relief is deterministic numpy, not a Cycles bake:
        # a bake is not bit-stable across machines, and the art bible stays painted rather than photographic.
        stone=smooth(.18,.48,local)
        joint=1-stone
        grit=noise(n,718,(48,120,240,480))
        grain=noise(n,702,(24,59,101,211))
        plate=noise(n,640,(6,11,18),(.5,.3,.2))
        plate_q=np.round(plate*4)/4
        gx=(np.roll(local,-1,1)-np.roll(local,1,1))*.5
        gy=(np.roll(local,-1,0)-np.roll(local,1,0))*.5
        edge=np.clip(np.hypot(gx,gy)*22,0,1)
        chip=smooth(.72,.9,noise(n,733,(80,160,320)))*smooth(.35,.75,edge)*stone
        h=(.009+.007*plate_q)*stone+.0018*(grain-.5)*stone+.0006*(grit-.5)-.0052*joint-.0032*chip
        sand=np.array([.55,.46,.32],np.float32)
        color=a*(.82+.18*stone[...,None])
        color=color*(1-joint[...,None]*.18)+sand*(joint[...,None]*.30)
        color*=.95+.08*(grit[...,None]-.5)
        color*=(.93+.12*plate_q)[...,None]
        ao=gaussian_filter(h,1.8,mode='wrap')
        ao=(ao-ao.min())/(np.ptp(ao)+1e-6)
        color*=(.80+.20*ao)[...,None]
        rough=np.clip(.66+joint*.28-plate_q*stone*.10+chip*.12+(grit-.5)*.04,.46,.98)
        maps(out,name,np.clip(color,0,1),h,rough,1.15)
        return True
    else:
        # Stone faces are slightly muted so stone and bronze differentiate in sunset lighting.
        mono=luminance[...,None]
        a=(a*.87+mono*.13)*.94
        h=.008*detail+.0011*noise(n,709,(21,51,89,197))
        rough=np.clip(base_rough+detail*.24,.64,.98)
    maps(out,name,a,h,rough,.7)
    return True


def painted_sky(out):
    src=PAINTED/'sky.png'
    if not src.exists():return False
    im=Image.open(src).convert('RGB');w,h=2048,1024
    # Painted horizon at ~56%; place it exactly at the spherical equator.
    horizon=round(im.height*.562)
    top=im.crop((0,0,im.width,horizon)).resize((w,h//2),Image.Resampling.LANCZOS)
    bottom=im.crop((0,horizon,im.width,im.height)).resize((w,h//2),Image.Resampling.LANCZOS)
    panorama=Image.new('RGB',(w,h));panorama.paste(top,(0,0));panorama.paste(bottom,(0,h//2))
    a=np.asarray(panorama,dtype=np.float32)/255
    a=periodize(a,axes=(1,),band=65)
    # Align painted warm glow with actual shader sun, then soften pole singularities.
    a=np.roll(a,round(w*.30),axis=1)
    for i in range(38):
        blend=(1-i/38)**2*.95
        a[i]=a[i]*(1-blend)+a[i].mean(axis=0)*blend
        a[-1-i]=a[-1-i]*(1-blend)+a[-1-i].mean(axis=0)*blend
    save(out,'sky_citadel',a);return True

def floor(out):
    n=1024; y,x=np.mgrid[:n,:n].astype(np.float32)/n; rng=np.random.default_rng(700)
    broad=noise(n,12); small=noise(n,13,(18,43,97,211)); fine=noise(n,14,(70,170,350,512))
    # Four staggered rows of irregular-cut flagstones; warp is periodic at map edges.
    xx=(x+0.009*(broad-.5)+0.005*(small-.5))*4
    yy=(y+0.007*(noise(n,20)-.5)+0.004*(small-.5))*4
    row=np.floor(yy).astype(int)%4; xx+=.5*(row%2)
    col=np.floor(xx).astype(int)%4
    fx=xx%1; fy=yy%1
    edge=np.minimum(np.minimum(fx,1-fx),np.minimum(fy,1-fy))
    edge+=.015*(fine-.5)+.025*(small-.5)
    body=smooth(.012,.045,edge); bevel=smooth(.02,.105,edge)
    # Chips, scratches and hairline veins cut into the surface, not painted black.
    veins=np.abs(noise(n,30,(6,14,37,70))-.52)
    crack=(1-smooth(.005,.025,veins))*smooth(.48,.69,broad)*body
    hue=rng.random((4,4))[row,col]
    base=rgb('797168')[None,None,:]+(hue[...,None]-.5)*np.array([.16,.15,.16])
    base+=(broad[...,None]-.5)*.20+(small[...,None]-.5)*.19+(fine[...,None]-.5)*.08
    base+=((1-bevel)*body)[...,None]*np.array([.06,.055,.04])
    base-=crack[...,None]*.10
    moss=smooth(.56,.70,noise(n,62))*((1-bevel)*.5+.06)*body
    base=base*(1-moss[...,None])+(rgb('51543d')*moss[...,None])
    mortar=rgb('353633')+(small[...,None]-.5)*.13
    color=mortar*(1-body[...,None])+base*body[...,None]
    height=.006*body+.004*bevel+.0018*(small-.5)+.001*(fine-.5)-crack*.0015
    maps(out,'flagstone',color,height,np.clip(.83+.12*(small-.5)+.08*(1-body),.6,1),.9)


def surface(out,name,base_hex,seed,roughness,style='stone'):
    n=512; y,x=np.mgrid[:n,:n].astype(np.float32)/n
    a=noise(n,seed); b=noise(n,seed+1,(11,31,89,197)); c=noise(n,seed+2,(42,101,230,400));
    tint=(a-.5)*.23+(b-.5)*.15+(c-.5)*.065
    h=.004*a+.0018*b+.0007*c
    if style=='stone':
        vein=(1-smooth(.006,.024,np.abs(noise(n,seed+3,(8,19,36,89))-.49)))*smooth(.47,.64,a)
        tint-=vein*.10; h-=vein*.0012
        tint+=smooth(.52,.78,a)*.035
    elif style=='wood':
        grain=.5+.5*np.sin(2*np.pi*(x*13+1.7*(a-.5)+.25*np.sin(y*2*np.pi)))
        fibers=.5+.5*np.sin(2*np.pi*(x*59+3*(b-.5)))
        tint+=.12*(grain-.5)+.04*(fibers-.5);h+=.0017*grain+.0006*fibers
    elif style=='metal':
        patina=smooth(.53,.74,a)*smooth(.36,.60,b)
        color=rgb(base_hex)[None,None,:]+tint[...,None]
        color=color*(1-patina[...,None]*.55)+rgb('3e7770')*patina[...,None]*.55
        maps(out,name,color,h*.35,np.clip(roughness+patina*.26+(b-.5)*.14,0,1),.45); return
    elif style=='cloth':
        weave=(np.sin(x*2*np.pi*64)*np.sin(y*2*np.pi*64))*.5
        tint+=.065*weave; h+=.00035*weave
    color=rgb(base_hex)[None,None,:]+tint[...,None]
    maps(out,name,color,h,np.clip(roughness+(b-.5)*.16,0,1),.65)


def sky(out):
    # Equirectangular, self-contained painted twilight panorama. Clouds repeat at longitude seam.
    w,h=2048,1024; y,x=np.mgrid[:h,:w].astype(np.float32); v=y/(h-1); u=x/w
    elev=(.5-v)*2
    zen=rgb('2b4267'); horizon=rgb('ba987f'); distant=rgb('536e80'); below=rgb('505c75')
    warm=(.45+.55*(.5+.5*np.cos(2*np.pi*(u-.27))))[...,None]
    horizon=rgb('8198b1')*(1-warm)+horizon*warm
    base=horizon*(1-smooth(0,.9,elev)[...,None])+zen[None,None,:]*smooth(0,.9,elev)[...,None]
    mix=smooth(0,.35,-elev)[...,None]
    base=base*(1-mix)+distant*mix
    mix2=smooth(.35,1,-elev)[...,None]; base=base*(1-mix2)+below*mix2
    # Stretched brush-like cloud banks, two scale layers with seamless longitude.
    def field(seed, kx, ky):
        r=np.random.default_rng(seed).random((ky,kx)).astype(np.float32)
        return map_coordinates(r,[v*ky,u*kx],order=3,mode='grid-wrap')
    field_a=.52*field(10,22,31)+.25*field(11,41,67)+.15*field(12,97,139)+.08*field(13,220,290)
    cloud=smooth(.47,.71,field_a)*smooth(.0,.13,elev)*(1-smooth(.5,.98,elev))
    lo=smooth(.42,.66,field_a)*smooth(.015,.17,-elev)*(1-smooth(.32,.82,-elev))*.65
    cloud_color=rgb('4b5079')+(smooth(.15,.55,elev)[...,None])*.05
    highlight=smooth(.48,.68,field_a)*(.5+.5*np.cos(2*np.pi*(u-.27)))
    cloud_color=cloud_color*(1-highlight[...,None]*.64)+rgb('e7a57b')*highlight[...,None]*.64
    base=base*(1-cloud[...,None]*.91)+cloud_color*cloud[...,None]*.91
    base=base*(1-lo[...,None])+rgb('a3a3b5')*lo[...,None]
    # Sun disc and directional halo are drawn by the Godot sky shader.
    save(out,'sky_citadel',base)


def main():
    ap=argparse.ArgumentParser();ap.add_argument('--output',type=Path,default=DEFAULT);a=ap.parse_args();out=a.output;out.mkdir(parents=True,exist_ok=True)
    if not painted_surface(out,"flagstone",1024): floor(out)
    for spec in [('sandstone','918479',20,.88,'stone'),('slate','596573',33,.90,'stone'),('bronze','ac7940',45,.46,'metal'),('wood','78513b',57,.72,'wood'),('cloth','665162',69,.93,'cloth'),('robe','b2ada4',73,.89,'cloth'),('moss','626747',81,.91,'stone')]:
        if spec[0]=="sandstone" and painted_surface(out,"sandstone",512):continue
        surface(out,*spec)
    if not painted_sky(out): sky(out)
    print('Generated',len(list(out.glob('*.png'))),'original textures in',out)
if __name__=='__main__':main()
