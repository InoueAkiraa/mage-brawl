#!/usr/bin/env python3
"""Technical packing of original painted 3x2 spell sheets; not an image generator.
Source PNGs stay untouched. Each square cell is exported as an independent WebP.
"""
from pathlib import Path
import hashlib
import json
import sys
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'tools/art_pipeline/source/spell_art'
OUT = ROOT / 'client/assets/art/spells'
MANIFEST = ROOT / 'docs/spell_art_manifest.json'
SHEETS = {
    'fire_water': ('fire', 'fire_meteor', 'fire_fan', 'water', 'water_wave', 'water_tide'),
    'thunder_rock': ('thunder', 'thunder_storm', 'thunder_chain', 'rock', 'rock_quake', 'rock_shards'),
    'ice_gravity': ('ice', 'ice_nova', 'ice_freeze', 'gravity', 'gravity_repulse', 'gravity_mass'),
    'wind_light': ('wind', 'wind_gust', 'wind_leap', 'light', 'light_lance', 'light_barrier'),
}
CELL = 512

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def check_sheet(path):
    with Image.open(path) as im:
        assert im.size == (CELL * 3, CELL * 2), f'{path}: must be a 1536x1024 sheet'
        im.verify()

def cells():
    for sheet, spells in SHEETS.items():
        source = SOURCE / f'{sheet}.png'
        check_sheet(source)
        for i, spell_id in enumerate(spells):
            x, y = i % 3 * CELL, i // 3 * CELL
            yield source, spell_id, (x, y, x + CELL, y + CELL)

def generate():
    OUT.mkdir(parents=True, exist_ok=True)
    for source, spell_id, box in cells():
        with Image.open(source) as im:
            # Pure rectangular extraction and encoding; no generated content is recoloured or filtered.
            im.convert('RGB').crop(box).save(OUT / f'{spell_id}.webp', 'WEBP', quality=94, method=6)
    validate(write=True)

def validate(write=False):
    data = json.loads((ROOT / 'client/data/spells.json').read_text())['spells']
    defs = {s['id']: s for s in data}
    expected = set(defs)
    source_ids = [spell_id for row in SHEETS.values() for spell_id in row]
    assert set(source_ids) == expected and len(source_ids) == len(expected), 'Illustrations must cover all spell IDs exactly once'
    assert {p.stem for p in SOURCE.glob('*.png')} == set(SHEETS), 'Unexpected/missing source sheets'
    assert {p.stem for p in OUT.glob('*.webp')} == expected, 'Unexpected/missing runtime illustrations'
    records = []
    source_hashes = {s: digest(SOURCE/f'{s}.png') for s in SHEETS}
    for source, spell_id, box in cells():
        target = OUT / f'{spell_id}.webp'
        with Image.open(target) as im:
            assert im.size == (CELL, CELL) and im.mode == 'RGB', f'Invalid spell art: {target}'
            im.verify()
        records.append({
            'id': spell_id,
            'element': defs[spell_id]['element'],
            'name': defs[spell_id]['name'],
            'path': target.relative_to(ROOT).as_posix(),
            'dimensions': [CELL, CELL],
            'bytes': target.stat().st_size,
            'sha256': digest(target),
            'source': source.relative_to(ROOT).as_posix(),
            'source_sha256': source_hashes[source.stem],
            'crop_xyxy': list(box),
            'origin': 'Original AI-assisted spell illustration, art-directed for Brawl Arcano',
            'license': 'LicenseRef-Original-Project',
        })
    assert len({r['sha256'] for r in records}) == len(records), 'Duplicate spell illustrations'
    total = sum(r['bytes'] for r in records)
    assert total < 4_500_000, f'Spell illustration disk budget exceeded: {total}'
    manifest = {'version': 1, 'assets': records}
    if write:
        MANIFEST.write_text(json.dumps(manifest, indent=2, ensure_ascii=False)+'\n')
    else:
        assert json.loads(MANIFEST.read_text()) == manifest, 'Spell art manifest stale'
    print(f'Validated {len(records)} unique spell illustrations, {total / 1_048_576:.2f} MiB WebP runtime assets.')

if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'generate':
        generate()
    else:
        validate(write='--write-manifest' in sys.argv)
