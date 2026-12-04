#!/usr/bin/env python3
"""One local, deterministic entry point for the art studio. No paid APIs or downloads."""
from pathlib import Path
import argparse, hashlib, json, os, shutil, struct, subprocess, sys, wave
from PIL import Image
import spell_art
import hud_art
import menu_art

ROOT=Path(__file__).resolve().parents[2]
TOOL=Path(__file__).resolve().parent
ART=ROOT/'client/assets/art/citadel'
MODELS={'tower':20000,'tower_orrery':1400,'tower_core':150,'column':3500,'wall':5500,'statue':10500,'crystal':1800,'staff':5000,'staff_tassel':600,'island_cliff':7500,'sky_rock':1000,'sky_ruin':1600,'moss_cluster':200,'rubble_cluster':350,'hanging_vine':160,'orbit_chip':180,'rim_post':180,'fallen_block':100,'rim_crystal':80,'sky_chain':120,'mist_fall':12,'wizard_torso':1800,'wizard_head':3200,'wizard_hat_tip':750,'wizard_cape':800,'wizard_upper_arm':350,'wizard_forearm':650,'wizard_leg':650,'wizard_staff':1500,'icepillar':900,'basalt':1100,'tree':2200,'bigtree':2200,'boulder':1000,'obelisk':3400,'ruin':1300,'fracture_chunk':120,'arcade':6000,'shrine':4500,'parapet':1800,'reliquary':2200,'arcane_familiar':7400,'familiar_staff_fp':4500}
SURFACES=['flagstone','sandstone','slate','bronze','wood','cloth','robe','moss']
AUDIO=['wind','cast','impact','fracture','crystal','footstep_1','footstep_2','landing','hit_fire','hit_water','hit_thunder','hit_rock','hit_ice','hit_gravity','hit_wind','hit_light','ritual_meteorfall','ritual_astral_shift','ritual_frost_age']

def run(args,**kw):
    print('+',' '.join(map(str,args)),flush=True);subprocess.run(list(map(str,args)),cwd=ROOT,check=True,**kw)

def preflight():
    for name in ['godot','blender','python3','node','npm','ffmpeg','git']:
        path=shutil.which(name)
        if not path: raise SystemExit(f'Missing tool: {name}')
        print(f'{name}: {path}')
    run(['godot','--version']);run(['blender','--version']);run(['node','--version'])
    import numpy, scipy
    print('NumPy',numpy.__version__,'SciPy',scipy.__version__,'Pillow',Image.__version__)
    print('GPU device nodes:',list(Path('/dev/dri').glob('*')) if Path('/dev/dri').exists() else 'none detected')

def glb_doc(p):
    with p.open('rb') as f:
        magic,version,total=struct.unpack('<4sII',f.read(12));size,kind=struct.unpack('<I4s',f.read(8));doc=json.loads(f.read(size))
    if magic!=b'glTF' or version!=2 or kind!=b'JSON' or total!=p.stat().st_size:raise ValueError(f'Invalid GLB: {p}')
    return doc

def validate(write=False):
    expected={f'models/{x}.glb' for x in MODELS}|{f'textures/{x}_{m}.png' for x in SURFACES for m in ['albedo','normal','roughness']}|{'textures/sky_citadel.png'}|{f'audio/{x}.wav' for x in AUDIO}
    actual={p.relative_to(ART).as_posix() for p in ART.rglob('*') if p.is_file() and p.suffix in ['.glb','.png','.wav']}
    assert actual==expected,f'Missing {expected-actual}; unexpected {actual-expected}'
    result=[]; tris={}
    for rel in sorted(actual):
        p=ART/rel; record={'path':rel,'bytes':p.stat().st_size,'sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'origin':'Original deterministic procedural production','license':'LicenseRef-Original-Project'}
        paint_name=('sky' if p.stem=='sky_citadel' else 'flagstone' if p.stem.startswith('flagstone_') else 'sandstone' if p.stem.startswith('sandstone_') else None)
        if paint_name:
            source=TOOL/'source/painted'/(paint_name+'.png')
            if source.exists():
                record['origin']='Original AI-assisted painted source, processed locally into game-ready maps'
                record['source_art']=source.relative_to(ROOT).as_posix()
                record['source_sha256']=hashlib.sha256(source.read_bytes()).hexdigest()
        if p.suffix=='.glb':
            doc=glb_doc(p); assert not any('uri' in b for b in doc.get('buffers',[])),f'External buffer: {rel}'
            assert not doc.get('images'),f'Textures are shared from Godot: {rel}'
            tri=0
            for mesh in doc['meshes']:
                for primitive in mesh['primitives']:
                    assert primitive.get('mode',4)==4,f'Non-triangle mesh: {rel}'
                    assert 'TEXCOORD_0' in primitive['attributes'],f'Missing UV: {rel}'
                    tri+=doc['accessors'][primitive['indices']]['count']//3
            assert 0<tri<=MODELS[p.stem],f'Triangle budget exceeded: {rel} {tri}'
            record['triangles']=tri;tris[p.stem]=tri
            if p.stem=='arcane_familiar':
                assert len(doc.get('skins',[]))==1 and len(doc['skins'][0]['joints'])==17, 'Familiar must export one complete 17-bone skin'
                assert all({'JOINTS_0','WEIGHTS_0'} <= prim['attributes'].keys() for mesh in doc['meshes'] for prim in mesh['primitives']), 'Unweighted skin surface'
                record['bones']=len(doc['skins'][0]['joints'])
        elif p.suffix=='.png':
            with Image.open(p) as im:
                assert im.size==((2048,1024) if p.stem=='sky_citadel' else ((1024,1024) if p.stem.startswith('flagstone_') else (512,512))),f'Bad resolution {rel}: {im.size}'
                record['dimensions']=list(im.size)
        else:
            with wave.open(str(p),'rb') as w:
                assert w.getnchannels()==1 and w.getframerate()==44100 and w.getsampwidth()==2
                record['seconds']=round(w.getnframes()/w.getframerate(),3)
        result.append(record)
    registry={'version':1,'asset_root':'client/assets/art/citadel','source':'tools/art_pipeline','assets':result}
    dest=ROOT/'docs/asset_manifest.json'
    if write:
        dest.write_text(json.dumps(registry,indent=2)+'\n')
    else:
        assert dest.exists() and json.loads(dest.read_text())==registry,'Asset manifest stale. Run validate --write-manifest after generation.'
    island=json.loads((ROOT/'client/data/arenas/island.json').read_text())
    moss_n=sum(7 if s['kind'] in ('wall','arcade') else 6 if s['kind']=='tower' else 5 if s['kind'] in ('ruin','shrine','parapet') else 3 if s['kind']!='crystal' else 0 for s in island['structures'])+60
    rubble_n=sum(4 if s['kind'] in ('wall','arcade','tower') else 2 if s['kind'] in ('statue','ruin','shrine','parapet') else 0 for s in island['structures'])
    # Backdrop matches _build_citadel_backdrop: 17 silhouettes (every 4th a ruin) plus 2 extra rocks, and 4 chains.
    sky=5*tris['sky_ruin']+14*tris['sky_rock']+4*tris['sky_chain']
    # Visual dressing under the lip and outside the walk disc. Counts match arena.gd.
    dress=8*tris['hanging_vine']+6*tris['orbit_chip']+8*tris['rim_post']+6*tris['fallen_block']+6*tris['rim_crystal']+2*tris['mist_fall']
    # Two 3x5 cloth banners (48 tris) and two 6-side rods (20) on each of 4 arcades; shrine banners stay at 240.
    banners=4*(2*48+2*20)+sum(s['kind']=='shrine' for s in island['structures'])*240
    drift=32*2 # dust and petal cards, same class as the mote field
    total=(sum(tris[s['kind']] for s in island['structures'])+tris['island_cliff']+sky
        +moss_n*tris['moss_cluster']+rubble_n*tris['rubble_cluster']
        +tris['familiar_staff_fp']+tris['staff_tassel']+tris['tower_orrery']
        +(1+sum(s['kind']=='reliquary' for s in island['structures']))*tris['tower_core']
        +dress+banners+drift)
    assert total<180000,f'Estimated island triangle budget: {total}'
    wizard_tris=tris['wizard_torso']+tris['wizard_head']+tris['wizard_hat_tip']+tris['wizard_cape']+2*(tris['wizard_upper_arm']+tris['wizard_forearm']+tris['wizard_leg'])+tris['wizard_staff']
    assert wizard_tris<8500,f'Wizard triangle budget: {wizard_tris}'
    familiar_tris=tris['arcane_familiar']+tris['wizard_staff']+tris['tower_core']
    assert familiar_tris<8500,f'Familiar triangle budget: {familiar_tris}'
    print(f'Playable familiar: {familiar_tris:,} triangles including staff; legacy wizard: {wizard_tris:,}.')
    print(f'Validated {len(result)} original assets; estimated arena kit {total:,} triangles (conservative upper bound).')
    spell_art.validate(write)
    hud_art.validate(write)
    menu_art.validate(write)

def generate(what):
    if what in ('all','textures'):run([sys.executable,TOOL/'textures.py'])
    if what in ('all','models'):
        run(['blender','--background','--factory-startup','--python',TOOL/'models.py'])
        run(['blender','--background','--factory-startup','--python',TOOL/'familiar.py'])
    if what in ('all','audio'):run([sys.executable,TOOL/'audio.py'])
    if what in ('all','spells'):spell_art.generate()
    if what in ('all','hud'):hud_art.generate()
    if what in ('all','menu'):menu_art.generate()
    validate(True)

def review(arena,view,output,renderer):
    output=Path(output).resolve();output.parent.mkdir(parents=True,exist_ok=True)
    run(['godot','--headless','--path','client','--editor','--import','--quit'])
    run(['godot','--path','client','--rendering-method',renderer,'--audio-driver','Dummy','--resolution','1280x720','res://tests/visual_review.tscn','--',f'--arena={arena}',f'--view={view}',f'--output={output}'])

def main():
    ap=argparse.ArgumentParser(description=__doc__);sub=ap.add_subparsers(dest='cmd',required=True)
    sub.add_parser('preflight');g=sub.add_parser('generate');g.add_argument('what',choices=['all','textures','models','audio','spells','hud','menu'],default='all',nargs='?')
    v=sub.add_parser('validate');v.add_argument('--write-manifest',action='store_true')
    r=sub.add_parser('review');r.add_argument('--arena',default='island');r.add_argument('--view',choices=['ground','wide','edge','detail','character','reference','statue'],default='ground');r.add_argument('--output',default='art-review/ground.png');r.add_argument('--renderer',choices=['mobile','gl_compatibility','forward_plus'],default='mobile')
    sub.add_parser('check-game')
    a=ap.parse_args()
    if a.cmd=='preflight':preflight()
    elif a.cmd=='generate':generate(a.what)
    elif a.cmd=='validate':validate(a.write_manifest)
    elif a.cmd=='review':review(a.arena,a.view,a.output,a.renderer)
    elif a.cmd=='check-game':
        run(['godot','--headless','--path','client','--editor','--import','--quit'],timeout=300)
        run(['godot','--headless','--path','client','res://tests/art_regression.tscn'],timeout=120)
        run(['godot','--headless','--path','client','res://tests/art_extended_regression.tscn'],timeout=120)
        run(['godot','--headless','--path','client','res://tests/menu_kit_regression.tscn'],timeout=120)
        run(['godot','--headless','--path','client','res://tests/arena_live_regression.tscn'],timeout=120)
        run(['godot','--headless','--path','client','res://tests/physical_motion_regression.tscn'],timeout=120)
        run(['godot','--headless','--path','client','res://tests/combat_ritual_regression.tscn'],timeout=120)
        run(['npm','--prefix','server','run','typecheck'],timeout=120)
if __name__=='__main__':main()
