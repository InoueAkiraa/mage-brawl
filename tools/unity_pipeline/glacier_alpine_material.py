"""Real CC0 scanned snow/rock/ice, graded to the project's alpine palette.
Also decode archived public-domain SRTM tiles to shared normalized DEM fields.
"""
from pathlib import Path
import sys,json,hashlib,math
import numpy as np
from PIL import Image
from forest_material import load,save
from hero_materials import fine_noise,luma
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/'tools/unity_pipeline/third_party/glacier-alpine'
SETS={'glacier_powder':'snow_02','glacier_wind_crust':'snow_01','glacier_alpine_rock':'rock_face_03',
      'glacier_clear_ice':'Ice003','glacier_glazed_ice':'Ice004'}
def inputs(key):return [LIB/'surface-lock.json',*sorted((LIB/SETS[key]).glob('*.jpg'))]
def dem_inputs(region):return [LIB/'dem-lock.json',*sorted((LIB/'dem'/region).glob('*.png'))]
def verify(p,record):
    b=p.read_bytes()
    assert len(b)==record['bytes'] and hashlib.md5(b).hexdigest()==record['md5'] and hashlib.sha256(b).hexdigest()==record['sha256'],p
def material(asset):
    row=next(x for x in json.loads((LIB/'surface-lock.json').read_text()) if x['asset']==asset)
    assert row['license']=='CC0-1.0'
    for f in row['files']:verify(LIB/asset/f['file'],f)
    root=LIB/asset;color=load(root/'albedo.jpg');normal=load(root/'normal.jpg')/127.5-1
    rough=load(root/'roughness.jpg').mean(axis=2)/255.
    if (root/'occlusion.jpg').exists():ao=load(root/'occlusion.jpg').mean(axis=2)
    else:ao=np.clip(181+load(root/'height.jpg').mean(axis=2)*.29,0,255)
    return color,normal,rough,ao
def pbr(out,key,c,n,s,ao):
    n/=np.maximum(np.linalg.norm(n,axis=2,keepdims=True),.001)
    save(c,out/(key+'_albedo.png'));save((n+1)*127.5,out/(key+'_normal.png'))
    a=np.uint8(np.clip(s*255,5,235));z=np.zeros_like(a)
    save(np.stack([z,np.uint8(np.clip(ao,0,255)),z,a],axis=2),out/(key+'_metallicsmooth.png'))
    save(np.repeat(ao[...,None],3,axis=2),out/(key+'_occlusion.png'))
def surfaces(out):
    for key,asset in SETS.items():
        c,n,r,ao=material(asset);g=luma(c)
        if asset.startswith('snow'):
            target=(231,236,240) if asset=='snow_02' else (215,223,232)
            v=(g-g.mean())*(.78 if asset=='snow_02' else 1.02)+(fine_noise(773 if asset=='snow_02' else 775,11)-.5)*9
            c=np.array(target)+v[...,None];s=(1-r)*.48
        elif asset=='rock_face_03':
            v=(g-g.mean())*1.17+(fine_noise(992,14)-.5)*21
            c=np.array([124,140,155])+v[...,None]*np.array([1,.98,1.02]);s=(1-r)*.73
        else:
            # Preserve the authentic fractured-mosaic contrast and clear-to-
            # white ridges. Saturation is art-directed, not a false uniform wash.
            t=np.clip((g-np.percentile(g,8))/max(1,np.percentile(g,98)-np.percentile(g,8)),0,1)
            dark=np.array([31,88,123]) if asset=='Ice003' else np.array([45,106,144])
            light=np.array([177,220,233]) if asset=='Ice003' else np.array([218,237,246])
            c=dark+(light-dark)*t[...,None]**.82
            s=np.clip(.27+(1-r)*.50,.15,.83)
        pbr(out,key,c,n,s,ao)
        print('ALPINE PBR PASS',key,flush=True)
def smoothstep(a,b,x):
    v=np.clip((x-a)/(b-a),0,1);return v*v*(3-2*v)
def decode_dem(out):
    lock=json.loads((LIB/'dem-lock.json').read_text());rows=[]
    for i,row in enumerate(lock['regions']):
        raw=np.zeros((512,512),np.float32)
        for f in row['files']:
            p=LIB/'dem'/row['region']/f['file'];verify(p,f)
            rgb=np.asarray(Image.open(p).convert('RGB'),dtype=np.float32)
            h=rgb[...,0]*256+rgb[...,1]+rgb[...,2]/256-32768
            x=(f['x']-row['x0'])*256;y=(f['y']-row['y0'])*256
            raw[y:y+256,x:x+256]=h
        # Strip the outer 12 pixels (the source mosaic remains pinned).
        # The surrounding scenery uses actual terrain profiles in a fictional scale.
        raw=raw[12:-12,12:-12]
        base=float(np.percentile(raw,2.0));high=float(raw.max());assert high-base>1800
        H=np.asarray(Image.fromarray(raw).resize((97,97),Image.Resampling.BICUBIC),dtype=np.float32)
        hnorm=np.clip((H-base)/(high-base),0,1)
        yy,xx=np.mgrid[-1:1:97j,-1:1:97j]
        edge=smoothstep(0,.17,np.minimum(1-abs(xx),1-abs(yy)))
        # Existing mountain palette is stylized. Natural ridges/valleys stay,
        # only a taper at the bottom edges hides the rectangular terrain cut.
        geom=hnorm*edge
        dy,dx=np.gradient(H)
        slope=np.sqrt(dx*dx+dy*dy)/(high-base)*48
        drift=(np.sin(xx*12+np.sin(yy*9))*np.cos(yy*8-xx*3)+1)*.5
        snow=(.54+.42*smoothstep(.045,.40,hnorm))*(1-.72*smoothstep(.47,1.28,slope))+.095*drift
        snow=np.clip(snow,0,1)
        # Snow weight in glacial gullies as well as sheltered high slopes.
        snow=np.maximum(snow,smoothstep(.18,.48,hnorm)*(.78*(1-smoothstep(.30,.82,slope))))
        rows.append({'region':row['region'],'base_m':base,'peak_m':high,
                     'size':97,'heights':np.round(geom,5).ravel().tolist(),'snow':np.round(snow,5).ravel().tolist(),
                     'source_resolution':list(raw.shape),'snow_mean':float(snow.mean())})
        print('ALPINE DEM FIELD PASS',row['region'],round(base),round(high),'m, snow',round(snow.mean(),3),flush=True)
    Path(out).write_text(json.dumps(rows,separators=(',',':'))+'\n')
def main(output,dem):
    out=Path(output);out.mkdir(parents=True,exist_ok=True);surfaces(out);decode_dem(dem)
if __name__=='__main__':main(*sys.argv[1:])
