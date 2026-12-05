"""Handcrafted familiar surface palette from verified CC0 wool, leather and sandstone.
The turnaround is reference only: no rendered concept pixels in any runtime texture.
"""
from pathlib import Path
import sys,json,hashlib,numpy as np
from forest_material import load,pbr
from hero_materials import fine_noise,cracks,luma
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/'tools/unity_pipeline/third_party/familiar-surfaces'
STONE=ROOT/'tools/unity_pipeline/third_party/sky-surfaces'
SETS={'familiar_wool':(LIB,'poly_wool_herringbone'),'familiar_leather':(LIB,'brown_leather'),
      'familiar_mineral':(STONE,'sandstone_cracks')}
def inputs(key):
    d,name=SETS[key]
    return [d/'source-lock.json',*sorted((d/name).glob('*.jpg'))]
def material(key):
    folder,name=SETS[key]
    row=next(r for r in json.loads((folder/'source-lock.json').read_text()) if r['asset']==name)
    assert row['license']=='CC0-1.0'
    for f in row['files']:
        binary=(folder/name/f['file']).read_bytes()
        assert hashlib.md5(binary).hexdigest()==f['md5'] and hashlib.sha256(binary).hexdigest()==f['sha256']
    p=folder/name
    return load(p/'albedo.jpg'),load(p/'normal.jpg')/127.5-1,load(p/'occlusion.jpg').mean(axis=2),load(p/'roughness.jpg').mean(axis=2)/255.
def main(output):
    out=Path(output);out.mkdir(parents=True,exist_ok=True)
    c,n,ao,r=material('familiar_wool')
    g=luma(c);value=np.clip(190+(g-g.mean())*1.1+(fine_noise(832,11)-.5)*24,102,239)
    pbr(out,'familiar_wool',np.stack([value*1.035,value*1.008,value*.95],axis=2),n,ao,(1-r)*.74)
    c,n,ao,r=material('familiar_leather')
    g=luma(c);value=np.clip(167+(g-g.mean())*.95+(fine_noise(634,10)-.5)*25,80,245)
    pbr(out,'familiar_leather',np.stack([value*1.08,value*.94,value*.83],axis=2),n,ao,(1-r)*.78)
    c,n,ao,r=material('familiar_mineral')
    g=luma(c);broad=fine_noise(557,7);fine=fine_noise(871,72)
    vein=cracks(811,6,2);vein=np.clip(vein*.81,0,.81)
    value=(g-g.mean())*.50+(broad-.5)*25+(fine-.5)*7
    rgb=np.array([117,139,119])+value[...,None]*np.array([.9,1,.88])
    rgb=rgb*(1-vein[...,None])+np.array([185,161,112])*vein[...,None]
    n[...,0]-=(np.roll(vein,-1,axis=1)-np.roll(vein,1,axis=1))*.65
    n[...,1]+=(np.roll(vein,-1,axis=0)-np.roll(vein,1,axis=0))*.65
    pbr(out,'familiar_mineral',rgb,n,np.clip(ao*.62+91-vein*14,0,255),.18+(1-r)*.39)
    print('FAMILIAR SURFACE PASS: wool, leather and living mineral from verified CC0 maps')
if __name__=='__main__':main(sys.argv[1])
