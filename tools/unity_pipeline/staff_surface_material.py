"""Art-directed hero staff PBR from locked, official Poly Haven CC0 scans.
Longitudinal mahogany grain; metal color is original bronze adaptation of
measured corrosion/roughness, not industrial panel imagery in game.
"""
from pathlib import Path
import sys,json,hashlib,numpy as np
from forest_material import load,save
from hero_materials import fine_noise,luma
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/'tools/unity_pipeline/third_party/staff-surfaces'
SETS={'staff_heartwood':'dark_wood','staff_bronze':'metal_plate_02','staff_goldedge':'metal_plate_02','staff_patina':'metal_plate_02'}
def inputs(key):
    return [LIB/'source-lock.json',*sorted((LIB/SETS[key]).glob('*.jpg'))]
def load_set(name):
    row=next(r for r in json.loads((LIB/'source-lock.json').read_text()) if r['asset']==name)
    assert row['license']=='CC0-1.0'
    for f in row['files']:
        b=(LIB/name/f['file']).read_bytes()
        assert len(b)==f['bytes'] and hashlib.md5(b).hexdigest()==f['md5'] and hashlib.sha256(b).hexdigest()==f['sha256']
    p=LIB/name
    return load(p/'albedo.jpg'),load(p/'normal.jpg')/127.5-1,load(p/'roughness.jpg').mean(axis=2)/255.,load(p/'occlusion.jpg').mean(axis=2)
def pbr(out,key,c,n,s,ao,metal):
    n=n/np.maximum(np.linalg.norm(n,axis=2,keepdims=True),.0001)
    save(c,out/(key+'_albedo.png'));save((n+1)*127.5,out/(key+'_normal.png'))
    m=np.uint8(np.clip(metal*255,0,255));alpha=np.uint8(np.clip(s*255,12,240));z=np.zeros_like(m)
    save(np.stack([m,z,z,alpha],axis=2),out/(key+'_metallicsmooth.png'))
    save(np.repeat(ao[...,None],3,axis=2),out/(key+'_occlusion.png'))
def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    c,n,r,ao=load_set('dark_wood');g=luma(c);grain=fine_noise(621,83);broad=fine_noise(668,6)
    # Real bark-like striation along the shaft, warmer polished high spots.
    v=(g-g.mean())*.95+(broad-.5)*23+(grain-.5)*8
    rgb=np.array([94,64,42])+v[...,None]*np.array([1.10,.83,.59])
    s=np.clip(.20+(1-r)*.50+v*.0018,.18,.64)
    pbr(out,'staff_heartwood',rgb,n,s,np.clip(ao*.83+28,0,255),np.zeros_like(r))
    c,n,r,ao=load_set('metal_plate_02');g=luma(c)
    # Pitting from the actual plate scan. Only fine-scale surface remains:
    # tighter UV scale plus gradual patina, warm alloy highlights on relief.
    v=(g-g.mean())*.82+(fine_noise(624,45)-.5)*17
    oxide=np.clip((g.mean()-g)*.012 + (fine_noise(91,12)-.47)*.8,0,.77)
    for key,base,pat,smoothness in [
        ('staff_bronze',(148,111,66),(57,74,62),.42),
        ('staff_goldedge',(202,155,88),(108,95,62),.57),
        ('staff_patina',(66,89,78),(39,59,51),.32)]:
        o=oxide*(.72 if key=='staff_bronze' else .36 if key=='staff_goldedge' else .87)
        rgb=(np.array(base)+v[...,None]*np.array([1.04,.83,.62]))*(1-o[...,None])+np.array(pat)*o[...,None]
        sm=np.clip(smoothness+(1-r)*.24-o*.21,.09,.79)
        metal=np.clip(.84-o*.52+(v/500),.36,.92)
        pbr(out,key,rgb,n,sm,np.clip(ao*.68+79-o*20,0,255),metal)
    print('STAFF SURFACE PASS: four locked, graded PBR sets from two official CC0 scans')
if __name__=='__main__':main(sys.argv[1])
