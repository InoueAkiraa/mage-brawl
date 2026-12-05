"""Assemble checked native viewmodel/HUD frames and separate Blender evidence.
Never generates or paints a gameplay screenshot.
"""
from pathlib import Path
import argparse,json
from PIL import Image,ImageStat
from review_glacier import ROOT,grid
GESTURES={"thrust":"Thrust","heave":"Heave","sweep":"Sweep","brace":"Brace","invocation":"Invocation","leap":"Leap"}

def read_run(folder,name,width,height):
    p=folder/(name+'.json');r=json.loads(p.read_text())
    assert r['renderer']!='Null' and r['device'] and r['isolatedCamera'] and r['allScreens'] and r['allGestures'],r
    assert (r['width'],r['height'])==(width,height),r
    files={}
    for f in r['frames']:
        file=folder/(name+'-'+f['name']+'.png')
        with Image.open(file) as img:
            assert img.size==(width,height),file
            stat=ImageStat.Stat(img.convert('L'));assert stat.mean[0]>20 and stat.stddev[0]>15,file
        assert f['crystalX']>.56 and f['crystalX']<.99,(f['name'],f['crystalX'])
        if f['name'] in GESTURES:
            assert f['gesture']==GESTURES[f['name']] and f['confirmed'] and f['focusSpell'] and f['pulse']>.2,(f['name'],f)
            assert f['sparks']>0,f
        f['file']=file.name;files[f['name']]=file
    return r,files

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--out',type=Path,default=ROOT/'art-review/first-person-refine')
    p.add_argument('--native',default='native-final')
    p.add_argument('--media',type=Path,default=ROOT/'docs/unity/media');a=p.parse_args()
    a.media.mkdir(parents=True,exist_ok=True);folder=a.out/a.native
    r,files=read_run(folder,'keeper',1280,720)
    assert r['arena']=='island' and r['walked']>.5 and r['maxLookLag']<=4.001,r
    assert set(GESTURES).issubset(files) and len(files)>=13,r
    f,ff=read_run(folder,'forest',1600,900)
    assert f['arena']=='forest' and ff.keys()=={'idle','status'}
    g,gf=read_run(folder,'glacier',1280,720)
    assert g['arena']=='glacier' and gf.keys()=={'idle','status'}
    reports=[r,f,g]
    for row,name in [(r,'keeper'),(f,'forest'),(g,'glacier')]:
        for shot in row['frames']:
            name2=shot['name'];src=folder/(name+'-'+name2+'.png')
            dest=a.media/(f'keeper-{name}-{name2}.webp')
            with Image.open(src) as im:im.convert('RGB').save(dest,quality=90,method=6)
            shot['file']=dest.name
    # Preserve comparable native art from the previous actual build.
    baseline=a.media/'keeper-before-island.webp'
    grid([[("Blender • cajado anterior",a.media/'keeper-before-blender.webp'),("Blender • novo cajado e mão",a.out/'staff-production-blender.png')]],a.media/'keeper-staff-blender.webp',540,540)
    grid([[("Unity • posição de combate / arte anterior",baseline),("Unity • novo cajado e instrumentos",files['idle'])],
          [("Unity • movimento",files['stride']),("Unity • giro de mouse",files['turn'])],
          [("Unity • corrida arcana",files['dash']),("Unity • aterrissagem",files['landing'])]],
         a.media/'keeper-feel-comparison.webp',640,360)
    grid([[("Impulso • água",files['thrust']),("Arco • meteoro",files['heave'])],
          [("Varredura • terremoto",files['sweep']),("Bloqueio • muralha",files['brace'])],
          [("Invocação • cura",files['invocation']),("Salto • vento",files['leap'])]],
         a.media/'keeper-six-gestures.webp',640,360)
    grid([[("Cidadela · HUD 1280×720",files['idle']),("Cidadela · vida, mana, recarga, status",files['status'])],
          [("Floresta · HUD 1600×900",ff['idle']),("Floresta · estado de combate",ff['status'])],
          [("Geleira · céu e neve",gf['idle']),("Geleira · estado de combate",gf['status'])]],
         a.media/'keeper-hud-comparison.webp',640,360)
    (a.media/'keeper-first-person-report.json').write_text(json.dumps({'native':True,'runs':reports},ensure_ascii=False,indent=2)+'\n')
    print('KEEPER REVIEW PASS: native camera, six accepted gestures, movement, HUD on three arenas at two resolutions')
if __name__=='__main__':main()
