#!/usr/bin/env python3
"""Pack the original, isolated grimoire and engraved button art for runtime."""
from pathlib import Path
from PIL import Image
import hashlib,json,sys
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/'tools/art_pipeline/source/menu_art'
OUT=ROOT/'client/assets/art/grimoire'
MANIFEST=ROOT/'docs/menu_art_manifest.json'
ASSETS={
 'open_grimoire':((1942,809),(0,0,1942,809),(1600,667)),
 'gold_plate':((1910,823),(0,115,1910,703),(960,296)),
}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def generate():
 OUT.mkdir(parents=True,exist_ok=True)
 for name,(original,box,size) in ASSETS.items():
  with Image.open(SRC/(name+'.png')) as im:
   assert im.size==original and im.mode=='RGBA'
   im.crop(box).resize(size,Image.Resampling.LANCZOS).save(OUT/(name+'.webp'),'WEBP',quality=96,method=6)
 validate(True)
def validate(write=False):
 assert {p.stem for p in OUT.glob('*.webp')}==set(ASSETS)
 records=[]
 for name,(original,box,size) in ASSETS.items():
  source=SRC/(name+'.png'); target=OUT/(name+'.webp')
  with Image.open(source) as im:assert im.size==original and im.mode=='RGBA'
  with Image.open(target) as im:
   assert im.mode=='RGBA' and im.size==size and im.getchannel('A').getextrema()==(0,255)
  records.append({'id':name,'path':target.relative_to(ROOT).as_posix(),'dimensions':list(size),'sha256':sha(target),'source':source.relative_to(ROOT).as_posix(),'source_sha256':sha(source),'crop_xyxy':list(box),'origin':'Original AI-assisted painted interface prop, art-directed for Brawl Arcano','license':'LicenseRef-Original-Project'})
 reg={'version':1,'assets':records}
 if write:MANIFEST.write_text(json.dumps(reg,indent=2)+'\n')
 else:assert json.loads(MANIFEST.read_text())==reg
 print(f'Validated {len(records)} original grimoire interface objects.')
if __name__=='__main__':
 if len(sys.argv)>1 and sys.argv[1]=='generate':generate()
 else:validate('--write-manifest' in sys.argv)
