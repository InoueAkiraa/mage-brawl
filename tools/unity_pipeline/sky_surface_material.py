"""Graded sandstone for sunlit ruin faces, using verified CC0 scans."""
from pathlib import Path
import sys,json,hashlib,numpy as np
from forest_material import load,pbr
from forest_surface_material import grade
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/"tools/unity_pipeline/third_party/sky-surfaces"
SETS={"sky_sandstone_weathered":"sandstone_cracks","sky_masonry_moss":"mossy_sandstone"}
def inputs(key):
    return [LIB/"source-lock.json",*sorted((LIB/SETS[key]).glob("*.jpg"))]
def main(output):
    out=Path(output);out.mkdir(parents=True,exist_ok=True)
    rows=json.loads((LIB/"source-lock.json").read_text())
    assert {x["asset"] for x in rows}==set(SETS.values())
    for row in rows:
        assert row["license"]=="CC0-1.0"
        for f in row["files"]:
            path=LIB/row["asset"]/f["file"];data=path.read_bytes()
            assert hashlib.md5(data).hexdigest()==f["md5"] and hashlib.sha256(data).hexdigest()==f["sha256"]
    for key,asset in SETS.items():
        base=LIB/asset;rgb=load(base/"albedo.jpg")
        normal=load(base/"normal.jpg")/127.5-1;ao=load(base/"occlusion.jpg").mean(axis=2);rough=load(base/"roughness.jpg").mean(axis=2)/255
        target=(174,153,141) if key.endswith("weathered") else (147,151,103)
        pbr(out,key,grade(rgb,target,.55,1.04),normal,ao,(1-rough)*.81)
    print("SKY SURFACE MATERIAL PASS: two graded PBR scans")
if __name__=="__main__":main(sys.argv[1])
