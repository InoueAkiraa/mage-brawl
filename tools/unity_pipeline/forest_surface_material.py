"""Original material grading from four audited CC0 1k scans.
Keep real tangent normals and AO, preserve variation, pack Unity smoothness.
No concept art in the runtime material.
"""
from pathlib import Path
import sys,json,hashlib
import numpy as np
from PIL import Image
from hero_materials import fine_noise
from forest_material import pbr,load
ROOT=Path(__file__).resolve().parents[2]
LIB=ROOT/"tools/unity_pipeline/third_party/forest-surfaces"
MOSS=ROOT/"client/assets/art/citadel/textures"
SOURCES={
 "forest_compacted_earth":("forest_ground_06",),
 "forest_rocky_track":("forest_ground_04",),
 "forest_leaf_bank":("leaves_forest_ground",),
 "forest_moss_carpet":("forest_ground_04","leaves_forest_ground"),
 "forest_ancient_bark":("bark_brown_02",)
}
def validate_sources():
    rows=json.loads((LIB/"source-lock.json").read_text())
    assert {r["asset"] for r in rows}=={a for v in SOURCES.values() for a in v}
    for r in rows:
        assert r["license"]=="CC0-1.0"
        for f in r["files"]:
            path=LIB/r["asset"]/f["file"];data=path.read_bytes()
            assert hashlib.md5(data).hexdigest()==f["md5"] and hashlib.sha256(data).hexdigest()==f["sha256"],path
def inputs(key):
    paths=[LIB/"source-lock.json"]
    for asset in SOURCES[key]:
        paths.extend(sorted((LIB/asset).glob("*.jpg")))
    if key=="forest_moss_carpet":paths.extend(MOSS/("moss_"+k+".png") for k in ("albedo","normal"))
    return paths
def material(asset):
    path=LIB/asset
    col=load(path/"albedo.jpg")
    normal=load(path/"normal.jpg")/127.5-1
    rough=load(path/"roughness.jpg").mean(axis=2)/255
    ao=load(path/"occlusion.jpg").mean(axis=2)
    return col,normal,ao,rough
def grade(color,to,amount=.32,gain=1):
    # Preserve per-pixel luminance and original mineral colour variation.
    lum=color@np.array([.2126,.7152,.0722])
    target=lum[...,None]/max(1,lum.mean())*np.array(to)
    return np.clip((color*(1-amount)+target*amount)*gain,0,255)
def main(out):
    validate_sources()
    out=Path(out);out.mkdir(parents=True,exist_ok=True)
    dirt,dn,da,dr=material("forest_ground_06")
    trail,tn,ta,tr=material("forest_ground_04")
    leaf,ln,la,lr=material("leaves_forest_ground")
    bark,bn,ba,br=material("bark_brown_02")
    pbr(out,"forest_compacted_earth",grade(dirt,(105,84,59),.40,1.12),dn,da,(1-dr)*.78)
    pbr(out,"forest_rocky_track",grade(trail,(121,112,88),.42,1.06),tn,ta,(1-tr)*.75)
    pbr(out,"forest_leaf_bank",grade(leaf,(119,105,66),.43,.99),ln,la,(1-lr)*.64)
    # Correlated moss and exposed mineral flecks, with matching normal/AO.
    moss=load(MOSS/"moss_albedo.png");mn=load(MOSS/"moss_normal.png")/127.5-1
    n=fine_noise(619,7)*.65+fine_noise(620,32)*.35
    weight=np.clip((n-.23)*1.60,.15,.88)[...,None]
    leafweight=np.clip((fine_noise(621,21)-.56)*.55,0,.22)[...,None]
    base=grade(trail,(117,112,82),.40)*(1-leafweight)+grade(leaf,(125,109,67),.28)*leafweight
    carpet=grade(moss,(95,119,55),.55,1.12)*weight+base*(1-weight)
    norm=mn*weight+tn*(1-weight)
    ao=ta*(1-weight[...,0])+(la*.74+50)*weight[...,0]
    pbr(out,"forest_moss_carpet",carpet,norm,ao,.12+(1-tr)*.08)
    # Actual deep, vertical furrows and the lichen patches of the scanned oak.
    pbr(out,"forest_ancient_bark",grade(bark,(123,98,77),.36,1.03),bn,ba,(1-br)*.73)
    # Use otherwise unused green channel for AO. URP Lit continues to
    # use metallic(R)/smoothness(A), while terrain blends both from one tap.
    for key in SOURCES:
        path=out/(key+"_metallicsmooth.png")
        packed=np.array(Image.open(path).convert("RGBA"))
        packed[...,1]=np.array(Image.open(out/(key+"_occlusion.png")).convert("L"))
        Image.fromarray(packed).save(path,optimize=True)
    print("FOREST SURFACE MATERIAL PASS: 5 PBR sets from 4 verified CC0 sources")
if __name__=="__main__":main(sys.argv[1])
