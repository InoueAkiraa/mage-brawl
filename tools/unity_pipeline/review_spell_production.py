"""Package actual native spell flight/impact/aftermath frames. No mockups."""
from pathlib import Path
import argparse,json
from PIL import Image,ImageStat
from review_glacier import ROOT,grid

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--source',type=Path,default=ROOT/'art-review/world-vfx-refine/native')
    p.add_argument('--media',type=Path,default=ROOT/'docs/unity/media')
    args=p.parse_args();base=args.source;media=args.media;media.mkdir(parents=True,exist_ok=True)
    specs=json.loads((ROOT/'client/data/spells.json').read_text())['spells']
    report=json.loads((base/'spellbook.json').read_text());phases={x['id']:x for x in report['phases']}
    flight_report=json.loads((base/'flights.json').read_text())
    recaptured={x['id']:x for x in flight_report['phases']}
    assert set(recaptured)=={x['id'] for x in specs if x['type'] in ('projectile','lob')}
    assert flight_report['renderer']==report['renderer']
    for id,f in recaptured.items():
        assert f['accepted'] and f['flight'],f
        phases[id]['flight']=f['flight'];phases[id]['flightVisibility']=f['flightVisibility']
    assert len(phases)==24 and set(phases)=={s['id'] for s in specs}==set(report['confirmed'])
    assert report['renderer'] and report['renderer']!='Null'
    files={};flights=0
    for spec in specs:
        id=spec['id'];phase=phases[id]
        assert phase['confirmed'] and phase['accepted'],phase
        assert 0<=phase['marks']<=44 and 0<=phase['vertices']<=180000 and 0<=phase['draws']<=80,phase
        for key in ('flight','impact','aftermath'):
            if key=='flight' and spec['type'] not in ('projectile','lob'):
                continue
            assert phase.get(key),f'Missing frame {id} {key}'
            src=base/Path(phase[key]).name
            with Image.open(src) as im:
                assert im.size==(1280,720),(src,im.size)
                st=ImageStat.Stat(im.convert('L'))
                assert st.mean[0]>16 and st.stddev[0]>10,src
            files[(id,key)]=src
            phase[key]=src.name
            if key=='flight':flights+=1
    assert any(p['marks']>0 for p in phases.values()),'No surviving surface marks'
    for family in dict.fromkeys(x['element'] for x in specs):
        rows=[]
        for spec in (x for x in specs if x['element']==family):
            id=spec['id'];row=[]
            if (id,'flight') in files:row.append((f"{id} · trajetória",files[(id,'flight')]))
            row.extend([(f"{id} · impacto confirmado",files[(id,'impact')]),(f"{id} · resíduo ({phases[id]['marks']})",files[(id,'aftermath')])])
            rows.append(row)
        grid(rows,media/f'elemental-production-{family}.webp',480,270)
    grid([[(f"{spec['id']} · impacto",files[(spec['id'],'impact')]),(f"{spec['id']} · depois",files[(spec['id'],'aftermath')])]
          for spec in specs],media/'elemental-production-all.webp',400,225)
    report['screenshots']=[p.name for p in files.values()]
    report['flightReview']={'renderer':flight_report['renderer'],'visibilityMinimum':min(x['flightVisibility'] for x in recaptured.values()),'reviewOnlyCamera':True}
    ritual=json.loads((base/'rituals.json').read_text())
    assert set(ritual['confirmed'])=={'meteorfall','astral_shift','frost_age'} and ritual['restored'] and ritual['arena']=='sky',ritual
    ritual['screenshots']=[Path(x).name for x in ritual['screenshots']]
    assert len(ritual['screenshots'])==9 and all((base/x).exists() for x in ritual['screenshots'])
    grid([[(f"{name} · {phase}",base/f"rituals-{name}-{phase}.png") for phase in ('warning','impact','weather')] for name in ritual['confirmed']],
          media/'elemental-rituals.webp',480,270)
    (media/'elemental-ritual-report.json').write_text(json.dumps(ritual,ensure_ascii=False,indent=2)+'\n')
    keeper=json.loads((base/'keeper.json').read_text())
    assert keeper['allGestures'] and keeper['allScreens'] and keeper['isolatedCamera'] and keeper['arena']=='island',keeper
    shots={x['name']:x for x in keeper['frames']}
    names=['thrust','heave','sweep','brace','invocation','leap']
    for name in names:assert shots[name]['confirmed'] and shots[name]['sparks']>0
    grid([[(f"{name} · primeira pessoa",base/f"keeper-{name}.png") for name in names[i:i+2]] for i in range(0,len(names),2)],
         media/'elemental-first-person.webp',640,360)
    for frame in keeper['frames']:frame['file']=Path(frame['file']).name
    (media/'elemental-first-person-report.json').write_text(json.dumps(keeper,ensure_ascii=False,indent=2)+'\n')
    report['native']=True;report['flightCount']=flights;report['imageCount']=len(files)
    (media/'elemental-production-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n')
    print(f'ELEMENTAL PRODUCTION PASS {len(phases)} accepted casts and impacts, {flights} actual flights, {len(files)} real frames')
if __name__=='__main__':main()
