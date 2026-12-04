#!/usr/bin/env python3
"""Pack original transparent HUD ornaments from the painted source sheet."""
from pathlib import Path
import hashlib, json, sys
from PIL import Image

ROOT=Path(__file__).resolve().parents[2]
SOURCE=ROOT/'tools/art_pipeline/source/hud_art/ornaments.png'
OUT=ROOT/'client/assets/art/hud'
MANIFEST=ROOT/'docs/hud_art_manifest.json'
# Explicit boxes with clear alpha margins, chosen after visual review of the master.
CROPS={
    'life_relic': ((132,4,494,617),(145,245)),
    'mana_relic': ((790,66,1094,575),(146,245)),
    'spell_seal': ((15,635,620,1240),(256,256)),
    'astral_crest': ((637,800,1248,1047),(384,155)),
}

def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()

def generate():
    OUT.mkdir(parents=True,exist_ok=True)
    with Image.open(SOURCE) as master:
        assert master.size==(1254,1254) and master.mode=='RGBA'
        for name,(box,size) in CROPS.items():
            master.crop(box).resize(size,Image.Resampling.LANCZOS).save(OUT/f'{name}.png',optimize=True)
    validate(True)

def validate(write=False):
    with Image.open(SOURCE) as m:
        assert m.size==(1254,1254) and m.mode=='RGBA'
    assert {p.stem for p in OUT.glob('*.png')}==set(CROPS)
    records=[]
    for name,(box,size) in CROPS.items():
        p=OUT/f'{name}.png'
        with Image.open(p) as im:
            assert im.size==size and im.mode=='RGBA'
            assert im.getchannel('A').getextrema()==(0,255),f'Alpha required: {p}'
        records.append({
            'id':name,'path':p.relative_to(ROOT).as_posix(),'dimensions':list(size),
            'sha256':digest(p),'source':SOURCE.relative_to(ROOT).as_posix(),'source_sha256':digest(SOURCE),
            'crop_xyxy':list(box),'origin':'Original painted HUD ornament, art-directed for Brawl Arcano','license':'LicenseRef-Original-Project'
        })
    fonts=ROOT/'client/assets/fonts'
    font_records=[]
    for font,lic in [('Marcellus-Regular.ttf','Marcellus-OFL.txt'),('AlegreyaSans-Medium.ttf','AlegreyaSans-OFL.txt')]:
        p=fonts/font;license_file=fonts/lic
        assert 'SIL OPEN FONT LICENSE' in license_file.read_text().upper(), f'OFL text missing: {font}'
        font_records.append({'path':p.relative_to(ROOT).as_posix(),'sha256':digest(p),'license_path':license_file.relative_to(ROOT).as_posix(),'license':'OFL-1.1'})
    registry={'version':1,'assets':records,'fonts':font_records}
    if write:MANIFEST.write_text(json.dumps(registry,indent=2)+'\n')
    else:assert json.loads(MANIFEST.read_text())==registry,'HUD art manifest stale'
    print(f'Validated {len(records)} original HUD ornaments and {len(font_records)} OFL fonts.')

if __name__=='__main__':
    if len(sys.argv)>1 and sys.argv[1]=='generate':generate()
    else:validate('--write-manifest' in sys.argv)
