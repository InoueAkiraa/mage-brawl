"""Reference-directed weathered Citadel plaster/mineral, gravel and moss.
Official CC0 scan inputs are locked; 1K derivatives retain measured normals,
ambient occlusion and roughness. No concept pixels are used in materials.
"""
from pathlib import Path
import sys,json,hashlib,numpy as np
from PIL import Image
from hero_materials import load,luma,fine_noise
from forest_material import save
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/'tools/unity_pipeline/third_party/citadel-surfaces'
SETS={'citadel_relief_paving':'sandstone_cracks','citadel_relief_ashlar':'rock_boulder_cracked',
      'citadel_joint_earth':'rocky_trail_02','citadel_relief_moss':'rock_pitted_mossy'}
def inputs(key):
    src=SETS[key]
    return [LIB/'source-lock.json',*sorted((LIB/src).glob('*.jpg'))]
def scan(name):
    row=next(r for r in json.loads((LIB/'source-lock.json').read_text()) if r['asset']==name)
    assert row['license']=='CC0-1.0'
    for f in row['files']:
        b=(LIB/name/f['file']).read_bytes()
        assert len(b)==f['bytes'] and hashlib.md5(b).hexdigest()==f['md5'] and hashlib.sha256(b).hexdigest()==f['sha256']
    p=LIB/name
    return load(p/'albedo.jpg'),load(p/'normal.jpg')/127.5-1,load(p/'roughness.jpg').mean(axis=2)/255.,load(p/'occlusion.jpg').mean(axis=2)
def write(out,key,rgb,n,rough,ao):
    n=n/np.maximum(np.linalg.norm(n,axis=2,keepdims=True),.001)
    save(rgb,out/(key+'_albedo.png'));save((n+1)*127.5,out/(key+'_normal.png'))
    oc=np.uint8(np.clip(ao,0,255));zeros=np.zeros_like(oc)
    packed=np.stack([zeros,oc,zeros,np.uint8(np.clip((1-rough)*255,8,220))],axis=2)
    save(packed,out/(key+'_metallicsmooth.png'))
    save(np.repeat(oc[...,None],3,axis=2),out/(key+'_occlusion.png'))
def grade(c,target,contrast,seed):
    g=luma(c);broad=fine_noise(seed,8);micro=fine_noise(seed+1,104)
    v=(g-g.mean())*contrast+(broad-.5)*18+(micro-.5)*7
    return np.array(target)+v[...,None]*np.array([1.0,.92,.90])+(c-g[...,None])*.19
def main(out):
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    c,n,r,ao=scan('sandstone_cracks')
    old=load(out/'hero_paving_albedo.png');oldn=load(out/'hero_paving_normal.png')/127.5-1
    # The ground reference is a weathered mauve/rose-grey mineral; retain
    # real stone pores and fine cracks instead of a photograph of small slabs.
    rgb=grade(c,(163,145,148),1.62,184)*.78+old*.22
    write(out,'citadel_relief_paving',rgb,n*.79+oldn*.21,np.clip(r*.86+.08,.63,.96),np.clip(ao*.84+17,0,255))
    c,n,r,ao=scan('rock_boulder_cracked')
    old=load(out/'hero_ashlar_albedo.png');oldn=load(out/'hero_ashlar_normal.png')/127.5-1
    rgb=grade(c,(172,157,144),1.24,378)*.66+old*.34
    write(out,'citadel_relief_ashlar',rgb,n*.74+oldn*.26,np.clip(r*.88+.055,.60,.96),np.clip(ao*.83+19,0,255))
    c,n,r,ao=scan('rocky_trail_02')
    rgb=grade(c,(110,87,65),1.32,617)
    write(out,'citadel_joint_earth',rgb,n,np.clip(r*.90+.07,.70,.99),ao)
    c,n,r,ao=scan('rock_pitted_mossy')
    # The scan is weathered rock with natural pitting. Blend the project CC0
    # woodland moss carpet into it to obtain original sheltered olive growth.
    moss=load(out/'forest_moss_carpet_albedo.png')
    mn=load(out/'forest_moss_carpet_normal.png')/127.5-1
    rgb=grade(c,(101,106,63),1.15,914)*.44+moss*.56
    write(out,'citadel_relief_moss',rgb,n*.47+mn*.53,np.clip(r*.91+.09,.73,.99),ao)
    print('CITADEL SURFACES PASS: four graded and locked 1K PBR sets, 16 maps')
if __name__=='__main__':main(sys.argv[1])
