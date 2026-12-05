#!/usr/bin/env python3
"""Actual native reviews for the opt-in, in-match Chaos anomaly."""
import argparse,hashlib,json,subprocess,sys
from pathlib import Path
from PIL import Image
from dev import display
from review_live_events import TIERS,tests
from review_citadel_districts import ROOT,gallery,read,PHYSICAL
MAPS=("island","sky","glacier","volcano","forest","traps")
VARIANTS=("emitter","blade")
NAMES={"island":"Cidadela","sky":"Ruínas Celestes","glacier":"Geleira","volcano":"Vulcão","forest":"Floresta","traps":"Santuário"}
GATES=("restored","inspectionStarted","attackStarted","attackCancelledInspection","preAttackRejected","warningAttackRejected","postAttackRejected","chaosAssignmentCorrect","loadoutRestored","castRestored","damagePreserved","impactConfirmed","attackEffectPresent","cooldownRestored")
def fingerprint(player):
    folder=player.parent/(player.name.split(".x86_64")[0]+"_Data")
    h=hashlib.sha256()
    for p in (player,folder/"data.unity3d",folder/"Managed/BrawlArcano.Runtime.dll",folder/"Managed/BrawlArcano.Core.dll"):
        with p.open("rb") as f:
            for c in iter(lambda:f.read(1<<20),b""):h.update(c)
    return h.hexdigest()
def validate(a,arena,variant,tier):
    folder=a.work/tier;mode="chaos-event-"+variant
    p=folder/f"{arena}-{mode}.json";r=read(p)
    if (r["arena"],r["mode"],r["quality"],r["eventId"])!=(arena,mode,tier,"chaos_relics"):raise ValueError("Wrong native anomaly")
    if (r["width"],r["height"],r["frames"])!=(a.width,a.height,a.frames) or r["renderer"]=="Null":raise ValueError("Wrong capture")
    if not all(r[k] for k in GATES):raise ValueError("Failed gate: "+str([k for k in GATES if not r[k]]))
    if r["collidersBefore"]!=r["collidersAfter"] or abs(r["attackManaBefore"]-r["attackManaAfter"])>.01:raise ValueError("Physical/mana mismatch")
    if abs(r["attackDamage"]-(13 if variant=="emitter" else 23))>.05:raise ValueError("Unexpected damage")
    if r["attackGesture"]!=("EnergyPulse" if variant=="emitter" else "BladeArc"):raise ValueError("Unexpected pose")
    phases={x["phase"]:x for x in r["phases"]}
    if len(phases)!=6 or phases["active"]["festivalRelics"]!=5 or len(set(phases["active"]["worldArtifacts"]))!=2:raise ValueError("Invalid morph")
    if phases["after"]["festivalRelics"]!=0 or phases["after"]["objects"]!=0:raise ValueError("Morph leak")
    shots=[x["screenshot"] for x in r["phases"]]+[x["screenshot"] for x in r["artifactScreenshots"]]+[r["inspectionScreenshot"],r["attackScreenshot"],r["restoredCastScreenshot"]]
    for name in set(shots):
        with Image.open(folder/name) as im:
            if im.size!=(a.width,a.height):raise ValueError("Wrong screenshot size")
            im.verify()
    return r
def capture(a):
    a.work.mkdir(parents=True,exist_ok=True);fp=fingerprint(a.player);(a.work/"native-fingerprint.txt").write_text(fp+"\n");passed=[];failed=[]
    with display() as env:
        for tier in a.quality or TIERS:
            for arena in a.arena or MAPS:
                for variant in a.variant or VARIANTS:
                    mode="chaos-event-"+variant;folder=a.work/tier
                    proof=folder/f"{arena}-{mode}.sha256"
                    try:
                        if not a.force and proof.is_file() and proof.read_text().strip()==fp:
                            try:validate(a,arena,variant,tier);passed.append((arena,variant,tier));print("REUSE VERIFIED",arena,variant,tier,flush=True);continue
                            except (OSError,ValueError,KeyError):pass
                        cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),"--arena",arena,"--mode",mode,"--quality",tier,"--frames",str(a.frames),"--width",str(a.width),"--height",str(a.height),"--out",str(folder),"--glcore"]
                        subprocess.run(cmd,env=env,check=True);validate(a,arena,variant,tier);proof.write_text(fp+"\n");passed.append((arena,variant,tier));print("VALIDATED",arena,variant,tier,flush=True)
                    except Exception as e:failed.append((arena,variant,tier,str(e)));print("FAILED",arena,variant,tier,str(e),flush=True)
    (a.work/"matrix.json").write_text(json.dumps({"nativeFingerprint":fp,"passed":passed,"failed":failed},indent=2)+"\n")
    print(f"CHAOS MATRIX {len(passed)} validated, {len(failed)} failed")
    if failed:raise SystemExit(1)
def report(a):
    fp=fingerprint(a.player);rows=[]
    metadata=a.metadata
    original=read(ROOT/"art-review/art-next/phenomena-v3/inspection.json")
    current=read(metadata/"inspection.json")
    if len(original["byArena"])!=len(MAPS) or len(current["byArena"])!=len(MAPS):
        raise ValueError("Expected six complete prefabs")
    for b,c in zip(original["byArena"],current["byArena"]):
        if b["id"]!=c["id"] or any(b[k]!=c[k] for k in PHYSICAL):raise ValueError("Changed physical arena")
    out=a.out;media=out/"media";media.mkdir(parents=True,exist_ok=True)
    for arena in MAPS:
        sheets=[]
        for variant in VARIANTS:
            high=None;profile_sheets=[]
            for tier in TIERS:
                proof=a.work/tier/f"{arena}-chaos-event-{variant}.sha256"
                if proof.read_text().strip()!=fp:raise ValueError("Stale native proof")
                r=validate(a,arena,variant,tier);rows.append(r)
                folder=a.work/tier
                active=next(x["screenshot"] for x in r["phases"] if x["phase"]=="active")
                label={"high":"Alto","medium":"Médio","potato":"Batata"}[tier]
                profile_sheets.append([(label+" · ativo",folder/active),(label+" · inspeção",folder/r["inspectionScreenshot"]),(label+" · ação",folder/r["attackScreenshot"])])
                if tier=="high":high=r
            gallery(media/f"chaos-{arena}-{variant}-profiles.webp",profile_sheets,w=480,h=270)
            folder=a.work/"high"
            active=next(x["screenshot"] for x in high["phases"] if x["phase"]=="active")
            sheets.append([(variant+" · ativo",folder/active),("Inspeção",folder/high["inspectionScreenshot"]),("Ataque aceito",folder/high["attackScreenshot"]),("Grimório voltou",folder/high["restoredCastScreenshot"])])
        gallery(media/f"chaos-{arena}.webp",sheets,w=480,h=270)
    report={"native":True,"nativeFingerprint":fp,"buildBytes":read(metadata/"build.json")["bytes"],"samePhysicalGeometry":True,"tests":{m:tests(metadata/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (out/"chaos-anomaly-report.json").write_text(json.dumps(report,ensure_ascii=False,indent=2)+"\n")
    print(f"CHAOS REPORT PASS: {len(rows)} native pairs of arena/equipment/quality")
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("action",choices=("capture","report"))
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/chaos-anomaly")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/context-refinement")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity");p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--arena",choices=MAPS,action="append");p.add_argument("--variant",choices=VARIANTS,action="append");p.add_argument("--quality",choices=TIERS,action="append")
    p.add_argument("--width",type=int,default=960);p.add_argument("--height",type=int,default=540);p.add_argument("--frames",type=int,default=8);p.add_argument("--force",action="store_true")
    a=p.parse_args();a.work=a.work.resolve();capture(a) if a.action=="capture" else report(a)
if __name__=="__main__":main()
