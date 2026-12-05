"""Evidence of actual near-camera neutral fire, terrain collision invariance,
and native masonry detail. The brightness proxy is not a gameplay/visibility
oracle; real camera captures are separately required."""
import argparse,json
from pathlib import Path
from PIL import Image
import numpy as np
from review_glacier import grid,ROOT
MATCHED=(("island","reference"),("island","ground-detail"),("island","composition"),
         ("traps","traps-approach"),("traps","traps-obelisk"),("traps","overview"))
def image(p):
    with Image.open(p) as im:
        assert im.size==(1280,720),p
        return im.convert("RGB")
def warm(p):
    # Exclude the weapon and HUD from a fixed left-eye ROI. This is a pixel
    # brightness/colour proxy, not a claim of precise geometrical occlusion.
    rgb=np.asarray(image(p),dtype=np.float32)[:620,:735]/255
    r,g,b=rgb[...,0],rgb[...,1],rgb[...,2]
    return float(np.mean((r>.69)&(g>.47)&(r-g>.035)&(g-b>.035)))
def read(p):return json.loads(p.read_text())
def main():
    p=argparse.ArgumentParser()
    p.add_argument("--root",type=Path,default=ROOT/"art-review/sanctuary-depth")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    a=p.parse_args();root=a.root;media=a.media;media.mkdir(parents=True,exist_ok=True)
    old=read(root/"before/inspection.json");new=read(root/"final-inspection.json")
    oldmap={x["id"]:x for x in old["byArena"]};newmap={x["id"]:x for x in new["byArena"]}
    for key,x in oldmap.items():
        y=newmap[key]
        assert x["terrainFingerprint"] and x["terrainFingerprint"]==y["terrainFingerprint"],("collision fingerprint changed",key)
        assert x["terrainSectors"]==y["terrainSectors"] and x["structures"]==y["structures"],key
    (media/"sanctuary-depth-inspection.json").write_text(json.dumps({"samePhysicalFloor":True,"before":old,"after":new},indent=2)+"\n")
    camera={};camera_rows=[]
    for phase,folder in (("before",root/"before"),("after",root/"final-camera")):
        rep=read(folder/"impact.json")
        assert rep["neutralFire"] and rep["contactDistance"]<2.0 and rep["renderer"],rep
        frames={f["phase"]:f for f in rep["frames"]}
        assert all(k in frames for k in ("impact","aftermath-1","aftermath-2")),frames
        for name,f in frames.items():
            src=folder/f["screenshot"]
            dest=f"sanctuary-camera-{name}-{phase}.webp"
            image(src).save(media/dest,quality=90,method=5)
            f["warmCoverageProxy"]=warm(src);f["screenshot"]=dest
            camera[phase,name]=src
        rep["peakWarmCoverageProxy"]=max(f["warmCoverageProxy"] for k,f in frames.items() if k!="flight")
        rep["phase"]=phase;camera_rows.append(rep)
    grid([[("Neutral fire · anterior",camera["before",k]),("Neutral fire · atual",camera["after",k])] for k in ("impact","aftermath-1","aftermath-2")],
         media/"sanctuary-camera-comparison.webp",640,360)
    (media/"sanctuary-camera-report.json").write_text(json.dumps({"warmProxyROI":[0,0,735,620],"reviews":camera_rows},indent=2)+"\n")
    shots={};records=[]
    for id,mode in MATCHED:
        for phase,folder in (("before",root/("before" if mode=="reference" else "baseline-scene")),("after",root/"final")):
            r=read(folder/f"{id}-{mode}.json");assert r["arena"]==id and r["mode"]==mode and r["renderer"]!="Null" and r["screenshot"]!="MISSING",r
            src=folder/f"{id}-{mode}.png";name=f"sanctuary-depth-{id}-{mode}-{phase}.webp"
            image(src).save(media/name,quality=86,method=5);shots[phase,id,mode]=src
            r["phase"]=phase;r["screenshot"]=name;records.append(r)
    grid([[("Anterior · "+id+" "+mode,shots["before",id,mode]),("Atual · "+id+" "+mode,shots["after",id,mode])] for id,mode in MATCHED[:3]],
        media/"citadel-scale-comparison.webp",640,360)
    grid([[("Anterior · "+mode,shots["before",id,mode]),("Atual · "+mode,shots["after",id,mode])] for id,mode in MATCHED[3:]],
        media/"sanctuary-depth-comparison.webp",640,360)
    extra={}
    for mode in ("reference","traps-ground","traps-edge","traps-break"):
        f=root/"final"/f"traps-{mode}.png";r=read(f.with_suffix(".json"));assert r["renderer"]!="Null" and r["arena"]=="traps",r
        name=f"sanctuary-depth-{mode}.webp";image(f).save(media/name,quality=89,method=5);r["phase"]="after";r["screenshot"]=name;records.append(r);extra[mode]=f
    with Image.open(ROOT/"docs/reference/six-arena-mood-sheet.png") as im:concept=im.crop((1112,473,1668,889))
    grid([[("Prancha · Santuário",concept),("Unity · câmera real",extra["reference"])],
          [("Unity · cantaria",extra["traps-ground"]),("Unity · corte da falésia",extra["traps-edge"])]],
        media/"sanctuary-depth-concept.webp",640,360)
    grid([[("Massa e fundação",extra["traps-edge"]),("Setor, pilar e braseiro após dano",extra["traps-break"])]],
        media/"sanctuary-depth-physics.webp",640,360)
    b=ROOT/"art-review/sanctuary-production/hero_sanctuary_gateway.png";f=root/"models/gateway.png"
    if b.exists() and f.exists():grid([[("Blender · relicário anterior",b),("Blender · nova cantaria e selo",f)]],media/"sanctuary-depth-gateway.webp",480,480)
    (media/"sanctuary-depth-report.json").write_text(json.dumps({"native":True,"reviews":records},indent=2)+"\n")
    targeted=root/"targeted"
    report=read(targeted/"spells.json")
    expected=("fire","fire_meteor","water_wave","thunder_storm","gravity_mass","light_barrier")
    phases={x["id"]:x for x in report["phases"]}
    assert set(phases)==set(expected)==set(report["confirmed"])
    assert report["renderer"] and report["renderer"]!="Null"
    rows=[];count=0
    for id in expected:
        phase=phases[id];assert phase["accepted"] and phase["confirmed"],phase
        assert 0<=phase["marks"]<=44 and 0<=phase["vertices"]<=180000 and 0<=phase["draws"]<=80,phase
        row=[]
        for kind in ("flight","impact","aftermath"):
            if not phase.get(kind):continue
            f=targeted/Path(phase[kind]).name;image(f)
            phase[kind]=f.name;row.append((id+" · "+kind,f));count+=1
        assert phase.get("impact") and phase.get("aftermath"),phase
        rows.append(row)
    grid(rows,media/"camera-clearance-spells.webp",480,270)
    report["native"]=True;report["imageCount"]=count
    report["screenshots"]=[Path(f).name for f in report.get("screenshots",[])]
    (media/"camera-clearance-spells-report.json").write_text(json.dumps(report,indent=2)+"\n")
    print("SANCTUARY DEPTH PASS: 6 physical fingerprints unchanged; camera fire coverage",round(camera_rows[0]["peakWarmCoverageProxy"],3),round(camera_rows[1]["peakWarmCoverageProxy"],3))
if __name__=="__main__":main()
