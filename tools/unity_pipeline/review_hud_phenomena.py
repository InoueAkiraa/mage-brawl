#!/usr/bin/env python3
"""Native post-HUD regression on all six arenas, global anomalies and three rituals.
Uses the existing authority, lifecycle and optical proof validators; no mock UI.
"""
import argparse,hashlib,json,subprocess,sys
from pathlib import Path
from types import SimpleNamespace
from dev import display
from review_chaos import ROOT,NAMES,fingerprint,read,gallery,tests
from review_live_events import EVENTS,validate as local_validate
from review_chaos_switch import validate as switch_validate
from review_chaos_world import validate as world_validate
from review_rituals import RITUALS,validate as ritual_validate
CASES=[
 ("local","island","high","citadel-event-alignment"),
 ("local","sky","high","sky-event-leviathans"),
 ("local","glacier","potato","glacier-event-aurora"),
 ("local","volcano","medium","volcano-event-caldera"),
 ("local","forest","medium","forest-event-carnival"),
 ("local","traps","high","traps-event-resonance"),
 ("global","island","medium","chaos-event-switch-emitter"),
 ("global","sky","potato","chaos-event-shuffle"),
 ("global","traps","high","chaos-event-swap"),
 ("ritual","volcano","high","ritual-review-meteorfall"),
 ("ritual","sky","medium","ritual-review-astral_shift"),
 ("ritual","glacier","high","ritual-review-frost_age"),
]
TIERS={"high":"Alto","medium":"Médio","potato":"Batata"}
def digest(p):
    h=hashlib.sha256()
    with p.open("rb") as f:
        for c in iter(lambda:f.read(1<<20),b""):h.update(c)
    return h.hexdigest()
def folder(a,case):
    group,arena,tier,mode=case
    # Separate native harness families; never overwrite expansion evidence.
    return a.work/group/tier
def stem(case):return case[1]+"-"+case[3]
def proof_path(a,case):return folder(a,case)/(stem(case)+".proof.json")
def validate(a,case):
    group,arena,tier,mode=case
    opts=SimpleNamespace(arena=arena,work=a.work/group,width=a.width,height=a.height,frames=a.frames)
    if group=="local":
        id,label=next((id,name) for m,id,name in EVENTS[arena] if mode==m)
        r,_=local_validate(opts,mode,id,tier)
    elif group=="global" and mode.startswith("chaos-event-switch-"):
        label="Curto-circuito";r=switch_validate(opts,arena,mode.split("-")[-1],tier)
    elif group=="global":
        variant=mode.split("-")[-1];label={"shuffle":"Grimório Embaralhado","swap":"Troca de Destinos"}[variant]
        r=world_validate(opts,arena,variant,tier)
    else:
        id=mode.removeprefix("ritual-review-");label=dict(RITUALS)[id];r,_=ritual_validate(opts,id,tier)
    # Validators use exact source filenames. Local/ritual helpers append
    # tier paths to the returned dict; normalize inside our own report.
    d=folder(a,case);files=[d/(stem(case)+".json"),*d.glob(stem(case)+"*.png")]
    hashes={p.name:digest(p) for p in sorted(set(files))}
    for p in r["phases"]:p["screenshot"]=Path(p["screenshot"]).name
    r["screenshot"]=Path(r["screenshot"]).name
    return r,label,hashes
def cases(a):return [c for c in CASES if not a.group or c[0] in a.group]
def capture(a):
    a.work.mkdir(parents=True,exist_ok=True);fp=fingerprint(a.player);ok=[];fail=[]
    with display() as env:
        for c in cases(a):
            group,arena,tier,mode=c;d=folder(a,c);d.mkdir(parents=True,exist_ok=True)
            try:
                p=proof_path(a,c)
                if not a.force and p.is_file():
                    try:
                        _,_,hashes=validate(a,c)
                        if read(p)=={"nativeFingerprint":fp,"hashes":hashes}:
                            ok.append(c);print("REUSE VERIFIED",*c,flush=True);continue
                    except (ValueError,OSError,KeyError):pass
                p.unlink(missing_ok=True)
                for old in d.glob(stem(c)+"*.png"):old.unlink()
                cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),
                     "--arena",arena,"--quality",tier,"--mode",mode,"--width",str(a.width),"--height",str(a.height),
                     "--frames",str(a.frames),"--glcore","--out",str(d)]
                subprocess.run(cmd,env=env,check=True);_,_,hashes=validate(a,c)
                p.write_text(json.dumps({"nativeFingerprint":fp,"hashes":hashes},indent=2)+"\n")
                ok.append(c);print("HUD PHENOMENA PASS",*c,flush=True)
            except Exception as e:fail.append([*c,str(e)]);print("FAILED",*c,str(e),flush=True)
    (a.work/"matrix.json").write_text(json.dumps({"nativeFingerprint":fp,"passed":ok,"failed":fail},indent=2)+"\n")
    if fail:raise SystemExit(1)
def report(a):
    fp=fingerprint(a.player);media=a.out/"media";media.mkdir(parents=True,exist_ok=True)
    rows=[];grids={group:[] for group in ("local","global","ritual")}
    for c in cases(a):
        group,arena,tier,mode=c;d=folder(a,c);r,label,hashes=validate(a,c)
        if read(proof_path(a,c))!={"nativeFingerprint":fp,"hashes":hashes}:raise ValueError("Stale native evidence")
        phases={p["phase"]:p["screenshot"] for p in r["phases"]}
        title=f"{NAMES[arena]} · {TIERS[tier]} · {label}"
        if group=="global" and mode.startswith("chaos-event-switch-"):
            shots=[("Aviso",phases["warning"]),("Ação",r["attackScreenshot"]),("Após troca",r["switchAttackScreenshot"]),("Retorno",phases["after"])]
        elif group=="global" and mode.endswith("shuffle"):
            shots=[("Aviso",phases["warning"]),("Ativo",phases["active"]),("Conjuração",r["castScreenshot"]),("Retorno",phases["after"])]
        else:
            shots=[("Aviso",phases["warning"]),("Ativo",phases["active"]),("Recuperação",phases["recovery"]),("Retorno",phases["after"])]
        grids[group].append([(title if i==0 else label2,d/Path(name).name) for i,(label2,name) in enumerate(shots)])
        rows.append(r)
    for group,grid in grids.items():
        if grid:gallery(media/f"hud-{group}-regression.webp",grid,w=640,h=360)
    meta=a.metadata
    data={"native":True,"nativeFingerprint":fp,"buildBytes":read(meta/"build.json")["bytes"],
          "tests":{m:tests(meta/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (a.out/"hud-phenomena-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n")
    print(f"HUD PHENOMENA REPORT PASS: {len(rows)} matched native scenes")
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("action",choices=("capture","report"))
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/grimoire-3d/phenomena")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/grimoire-3d")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity");p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--group",choices=("local","global","ritual"),action="append")
    p.add_argument("--width",type=int,default=1280);p.add_argument("--height",type=int,default=720);p.add_argument("--frames",type=int,default=8)
    p.add_argument("--force",action="store_true");a=p.parse_args();a.work=a.work.resolve()
    capture(a) if a.action=="capture" else report(a)
if __name__=="__main__":main()
