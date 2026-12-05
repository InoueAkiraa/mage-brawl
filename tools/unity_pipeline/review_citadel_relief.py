"""Build evidence of actual native environment refinement; no generated gameplay images."""
from pathlib import Path
import argparse,json
from PIL import Image,ImageStat
from review_glacier import ROOT,grid
MODES=("reference","composition","ground-detail","edge")
def read(folder,mode):
    filename=folder/f"island-{mode}.png";r=json.loads(filename.with_suffix(".json").read_text())
    assert r['arena']=='island' and r['mode']==mode and r['renderer']!='Null' and r['screenshot']!='MISSING'
    with Image.open(filename) as im:
        assert im.size==(1280,720)
        stat=ImageStat.Stat(im.convert('L'));assert stat.stddev[0]>10 and stat.mean[0]>18
    r['screenshot']=filename.name
    return r,filename
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--base',type=Path,default=ROOT/'art-review/citadel-relief')
    p.add_argument('--after',default='final')
    p.add_argument('--before-spells',type=Path,default=ROOT/'art-review/world-vfx-refine/native')
    p.add_argument('--media',type=Path,default=ROOT/'docs/unity/media');a=p.parse_args()
    out=a.media;out.mkdir(parents=True,exist_ok=True);base=a.base;after=base/a.after
    rows=[];reports=[]
    for mode in MODES:
        old,before=read(base/'before',mode);new,capture=read(after,mode)
        assert old['renderer']==new['renderer'] and old['device']==new['device']
        for name,src in [('before',before),('after',capture)]:
            with Image.open(src) as im:im.convert('RGB').save(out/f'citadel-relief-{mode}-{name}.webp',quality=90,method=6)
        rows.append([(f"Antes · {mode}",before),(f"Depois · {mode}",capture)])
        old['screenshot']=f'citadel-relief-{mode}-before.webp';new['screenshot']=f'citadel-relief-{mode}-after.webp'
        reports.append({'mode':mode,'before':old,'after':new})
    grid(rows,out/'citadel-relief-comparison.webp',640,360)
    with Image.open(ROOT/'docs/reference/citadel-ground-production-sheet.png') as im:
        concept=im.crop((3,60,1093,717))
    grid([[("Concept aprovado · detalhe de solo",concept),("Unity atual · detalhe de solo",after/'island-ground-detail.png')],
          [("Unity atual · composição",after/'island-composition.png'),("Unity atual · margem física",after/'island-edge.png')]],
         out/'citadel-relief-concept.webp',640,360)
    _,destroyed=read(after,'destruction')
    grid([[("Unity atual · setor real quebrado",destroyed),("Unity atual · coluna e pedra",after/'island-ground-detail.png')]],out/'citadel-relief-physics.webp',640,360)
    grid([[("Blender · coluna anterior",base/'blender/damage_column.png'),("Blender · nova coluna de quatro estágios",base/'blender/hero_column.png')]],
         out/'citadel-relief-column.webp',500,500)
    tex=ROOT/'unity/Assets/BrawlArcano/Generated/Textures'
    materials=('citadel_relief_paving','citadel_relief_ashlar','citadel_joint_earth','citadel_relief_moss')
    grid([[(f"{k} · albedo",tex/f'{k}_albedo.png') for k in materials],
          [(f"{k} · normal",tex/f'{k}_normal.png') for k in materials]],out/'citadel-relief-materials.webp',280,280)
    spell=base/'targeted';r=json.loads((spell/'spells.json').read_text());expected={'water','water_wave','thunder_storm'}
    assert set(r['confirmed'])==expected and len(r['phases'])==3
    for phase in r['phases']:
        assert phase['accepted'] and phase['confirmed'] and phase['marks']>0
        for key in ('flight','impact','aftermath'):
            name=Path(phase[key]).name;phase[key]=name;assert (spell/name).is_file()
    before_spells=a.before_spells
    grid([[(f"{id} · anterior",before_spells/f'spellbook-{id}.png'),(f"{id} · atual",spell/f'spells-{id}.png')] for id in ('water','water_wave','thunder_storm')],
         out/'citadel-relief-vfx.webp',640,360)
    r['screenshots']=[Path(n).name for n in r['screenshots']]
    (out/'citadel-relief-vfx-report.json').write_text(json.dumps(r,ensure_ascii=False,indent=2)+'\n')
    mineral=[]
    arena_names=('island','glacier','volcano','sky','forest','traps')
    for id in arena_names:
        mp=base/'minerals'/f'{id}.png';mr=json.loads(mp.with_suffix('.json').read_text())
        assert mr['arena']==id and mr['material'] and mr['shader'] and mr['owner'] and mr['renderer']
        with Image.open(mp) as im:assert im.size==(1280,720)
        mineral.append(mr)
    grid([[(f"{id} · {mineral[i]['material']}",base/'minerals'/f'{id}.png') for i,id in enumerate(arena_names) if i//2==row] for row in range(3)],
         out/'citadel-relief-minerals.webp',640,360)
    (out/'citadel-relief-minerals.json').write_text(json.dumps(mineral,ensure_ascii=False,indent=2)+'\n')
    (out/'citadel-relief-report.json').write_text(json.dumps({'native':True,'sameCameras':True,'reviews':reports},ensure_ascii=False,indent=2)+'\n')
    print('CITADEL RELIEF REVIEW PASS: matched native before/after, Blender column, targeted spells')
if __name__=='__main__':main()
