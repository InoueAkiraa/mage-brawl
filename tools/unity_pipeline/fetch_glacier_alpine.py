"""Fetch explicit open glacier surface and topography sources. No paid APIs.
Poly Haven MD5, ambientCG official archive size/hash, and Mapzen SRTM tile checks.
"""
from pathlib import Path
import sys,json,hashlib,math,subprocess,io,zipfile
from fetch_environment_library import metad,obtain,ROOT
from PIL import Image
import numpy as np
LIB=ROOT/'tools/unity_pipeline/third_party/glacier-alpine'
PH=('snow_01','snow_02','rock_face_03')
ICE=('Ice003','Ice004')
# Himalayan regions from the global SRTM source (outside national supplementary
# elevation overlays). z12 ~35m ground samples; each 256px tile ~8-10 km.
REGIONS=(('khumbu',27.9881,86.9250),('kangchenjunga',27.7025,88.1475),('karakoram',35.8808,76.5158))
MAPS={'Diffuse':'albedo','nor_gl':'normal','Rough':'roughness','AO':'occlusion'}
def curl(url):
    return subprocess.check_output(['curl','-fsSL','--retry','2','--max-time','90',url])
def record_file(p,url):
    b=p.read_bytes()
    return {'file':p.name,'url':url,'bytes':len(b),'sha256':hashlib.sha256(b).hexdigest(),'md5':hashlib.md5(b).hexdigest()}
def main():
    rows=[];LIB.mkdir(parents=True,exist_ok=True)
    for asset in PH:
        info=metad('https://api.polyhaven.com/info/'+asset);data=metad('https://api.polyhaven.com/files/'+asset)
        fs=[]
        for k,label in MAPS.items():
            node=data.get(k,{}).get('1k',{}).get('jpg')
            if not node:raise ValueError((asset,k))
            fs.append(obtain(node,LIB/asset,Path(label+'.jpg')))
        rows.append({'asset':asset,'source':'https://polyhaven.com/a/'+asset,'authors':info.get('authors'), 'license':'CC0-1.0','license_url':'https://polyhaven.com/license','files':fs})
        print('ALPINE PH PASS',asset,flush=True)
    for asset in ICE:
        url='https://ambientcg.com/api/v2/full_json?id='+asset+'&include=downloadData'
        d=json.loads(curl(url))['foundAssets'][0]
        node=next(x for x in d['downloadFolders']['default']['downloadFiletypeCategories']['zip']['downloads'] if x['attribute']=='1K-JPG')
        raw=curl(node['fullDownloadPath']);assert len(raw)==node['size'],(asset,len(raw),node['size'])
        z=zipfile.ZipFile(io.BytesIO(raw));fs=[];folder=LIB/asset;folder.mkdir(exist_ok=True)
        aliases={'Color':'albedo','NormalGL':'normal','Roughness':'roughness','AmbientOcclusion':'occlusion','Displacement':'height'}
        for label,dest in aliases.items():
            match=next((n for n in z.namelist() if n.endswith('_'+label+'.jpg')),None)
            if not match:continue
            p=folder/(dest+'.jpg');p.write_bytes(z.read(match));fs.append(record_file(p,node['fullDownloadPath']+'#'+match))
        assert {f['file'] for f in fs}>={'albedo.jpg','normal.jpg','roughness.jpg'},(asset,z.namelist())
        rows.append({'asset':asset,'source':'https://ambientcg.com/a/'+asset,'authors':{'ambientCG (Lennart Demes)':'creator'},'license':'CC0-1.0','license_url':'https://docs.ambientcg.com/license/','archive_sha256':hashlib.sha256(raw).hexdigest(),'archive_url':node['fullDownloadPath'],'files':fs})
        print('ALPINE AMBIENTCG PASS',asset,flush=True)
    # Use a 2x2 mosaic centered around each real peak so heights don't cut at
    # an arbitrary original tile border. All sources are archived and pinned.
    tiles=[]
    for name,lat,lon in REGIONS:
        z=12;n=2**z;xf=(lon+180)/360*n;yf=(1-math.asinh(math.tan(math.radians(lat)))/math.pi)*.5*n
        x0=math.floor(xf-.5);y0=math.floor(yf-.5);folder=LIB/'dem'/name;folder.mkdir(parents=True,exist_ok=True)
        fs=[]
        for dy in (0,1):
            for dx in (0,1):
                x=x0+dx;y=y0+dy;u=f'https://s3.amazonaws.com/elevation-tiles-prod/terrarium/{z}/{x}/{y}.png'
                p=folder/f'{z}_{x}_{y}.png';p.write_bytes(curl(u))
                with Image.open(p) as im:
                    assert im.size==(256,256)
                    rgb=np.array(im.convert('RGB'),dtype=np.float32);h=rgb[...,0]*256+rgb[...,1]+rgb[...,2]/256-32768
                    assert np.isfinite(h).all() and h.max()>3000
                fs.append({**record_file(p,u),'x':x,'y':y,'z':z})
        tiles.append({'region':name,'latitude':lat,'longitude':lon,'x0':x0,'y0':y0,'zoom':z,'fractional_x':xf,'fractional_y':yf,'files':fs})
        print('ALPINE DEM PASS',name,[(x['x'],x['y']) for x in fs],flush=True)
    (LIB/'surface-lock.json').write_text(json.dumps(rows,indent=2)+'\n')
    (LIB/'dem-lock.json').write_text(json.dumps({'dataset':'Mapzen Terrain Tiles (Terrarium RGB global SRTM elevations)','source':'https://registry.opendata.aws/terrain-tiles/','attribution':'SRTM terrain data courtesy of the U.S. Geological Survey; Mapzen Terrain Tiles, accessed 2026-12-05','rights':'https://github.com/tilezen/joerd/blob/master/docs/attribution.md','regions':tiles},indent=2)+'\n')
if __name__=='__main__':main()
