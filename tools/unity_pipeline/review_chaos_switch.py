#!/usr/bin/env python3
"""Resumable native proof of choosing both temporary artifacts in one event."""
import argparse,json,subprocess,sys
from pathlib import Path
from PIL import Image
from dev import display
from review_chaos import MAPS,TIERS,GATES as BASE_GATES,fingerprint,ROOT,PHYSICAL,tests,read,gallery
STARTS=("emitter","blade")
GATES=BASE_GATES+("preSelectRejected","warningSelectRejected","postSelectRejected","switchAccepted","switchMeshChanged",
    "switchChargePreserved","switchReadinessPreserved","switchCooldownBlocked","switchLatchBlocked","switchInspectStarted",
    "switchAttackStarted","switchAttackCancelledInspection","switchImpactConfirmed","switchAttackEffectPresent")
def near(a,b,tol=.015):return abs(a-b)<tol
def validate(a,arena,initial,tier):
    mode="chaos-event-switch-"+initial;folder=a.work/tier
    r=read(folder/f"{arena}-{mode}.json");other="blade" if initial=="emitter" else "emitter"
    if (r["arena"],r["mode"],r["quality"],r["eventId"],r["chaosProfile"],r["switchProfile"])!=(arena,mode,tier,"chaos_relics",initial,other):
        raise ValueError("Wrong native switch")
    if (r["width"],r["height"],r["frames"])!=(a.width,a.height,a.frames) or r["renderer"]=="Null":raise ValueError("Wrong capture")
    if not all(r[k] for k in GATES):raise ValueError("Failed gate: "+str([k for k in GATES if not r[k]]))
    if r["collidersBefore"]!=r["collidersAfter"]:raise ValueError("Collider count changed")
    if not r["opticalCleanup"]:raise ValueError("Optical emitter leak after recovery")
    for proof,expected in ((r["opticalAnchorProof"],initial=="emitter"),(r["switchOpticalAnchorProof"],other=="emitter")):
        if not proof or not proof["passed"]:raise ValueError("Missing emitter or blade anchor proof")
        for sample in (proof["first"],proof["second"]):
            if sample["emitterExpected"]!=expected or not sample["passed"]:raise ValueError("Wrong optical profile")
            if expected and (not all(sample[k] for k in ("worldOwned","localOwned","hasEmission","hasLocalConnector","hasPacket","finiteEndpoints"))
                              or max(sample[k] for k in ("worldError","localError","contactError","packetError"))>=.003 or not .059<=sample["packetProgress"]<=.961):
                raise ValueError("Visible optical emission did not originate at both real lens anchors")
            if expected and (not sample["clippedLinkPassed"] or sample["fullWorldLinkVisible"]
                             or max(sample[k] for k in ("worldJoinError","tailJoinError","viewportJoinError","visiblePacketError"))>=.003
                             or not 0<sample["worldJoinProgress"]<=1
                             or sample["hasLocalTail"]!=(sample["worldJoinProgress"]<.999)
                             or sample["hasLocalPacket"]!=(sample["packetProgress"]<sample["worldJoinProgress"])):
                raise ValueError("Local optical route duplicated or disconnected at the projected join")
        if expected and (proof["localAnchorTravel"]<=.001 or abs(proof["localAnchorTravel"]-proof["localConnectorTravel"])>=.003):
            raise ValueError("Optical connector did not follow the animated lens")
    if not near(r["attackDamage"],13 if initial=="emitter" else 23,.05) or not near(r["switchAttackDamage"],23 if initial=="emitter" else 13,.05):
        raise ValueError("Both distinct attacks must deal actual damage")
    if not near(r["attackTargetHpAfter"],r["switchAttackHpBefore"]) or not near(r["attackTargetHpBefore"]-r["switchAttackHpAfter"],36,.05):
        raise ValueError("Switch reset target damage")
    if not near(r["attackManaBefore"],r["attackManaAfter"]) or not near(r["switchAttackManaBefore"],r["switchAttackManaAfter"]) or not near(r["attackManaBefore"],r["switchAttackManaBefore"]):
        raise ValueError("Switched attack consumed normal magic mana")
    if not near(r["attackChargeBefore"]-r["attackChargeAfter"],28 if initial=="emitter" else 34,.05):
        raise ValueError("Wrong first charge consumption")
    if not near(r["switchChargeBefore"],r["attackChargeAfter"]) or not near(r["switchChargeBefore"],r["switchChargeAfter"]) or not r["switchChargeBefore"]<99.9:
        raise ValueError("Switch reset shared charge")
    if r["switchReadyBefore"]<.25 or r["switchReadyAfter"]<r["switchReadyBefore"]-.001 or r["switchReadyAfter"]<.299:
        raise ValueError("Switch skipped shared readiness")
    if not near(r["switchAttackChargeBefore"]-r["switchAttackChargeAfter"],34 if other=="blade" else 28,.05):
        raise ValueError("Wrong shared charge consumption")
    if r["attackGesture"]!=("EnergyPulse" if initial=="emitter" else "BladeArc") or r["switchAttackGesture"]!=("EnergyPulse" if other=="emitter" else "BladeArc"):
        raise ValueError("No separate presentation pose")
    if not (r["switchAttackDisplacement"]>.005 or r["switchAttackRotation"]>1) or r["switchInspectDisplacement"]<=.005:
        raise ValueError("Second authored pose missing")
    phases={p["phase"]:p for p in r["phases"]}
    if set(phases)!={"before","warning","active","wide","recovery","after"}:raise ValueError("Missing lifecycle phase")
    active=phases["active"];wide=phases["wide"]
    if active["festivalRelics"]!=5 or wide["festivalRelics"]!=5 or active["firstPersonArtifact"]==wide["firstPersonArtifact"]:
        raise ValueError("No actual model switch")
    first=active["firstPersonArtifact"];second=wide["firstPersonArtifact"]
    if active["worldArtifacts"].count(first)!=2 or active["worldArtifacts"].count(second)!=2 or wide["worldArtifacts"].count(first)!=1 or wide["worldArtifacts"].count(second)!=3:
        raise ValueError("Switch changed other actors or mismatched world model")
    if wide["worldArtifacts"][0]!=second or phases["after"]["festivalRelics"]!=0 or phases["after"]["objects"]!=0:
        raise ValueError("Temporary model leak")
    shots=[p["screenshot"] for p in phases.values()]+[p["screenshot"] for p in r["artifactScreenshots"]]
    shots += [r[k] for k in ("inspectionScreenshot","attackScreenshot","switchScreenshot","switchInspectScreenshot","switchAttackScreenshot","restoredCastScreenshot")]
    for name in set(shots):
        with Image.open(folder/name) as im:
            if im.size!=(a.width,a.height):raise ValueError("Wrong screenshot size")
            im.verify()
    return r
def capture(a):
    a.work.mkdir(parents=True,exist_ok=True);fp=fingerprint(a.player);(a.work/"native-fingerprint.txt").write_text(fp+"\n")
    passed=[];failed=[]
    with display() as env:
        for tier in a.quality or TIERS:
            for arena in a.arena or MAPS:
                for initial in a.variant or STARTS:
                    mode="chaos-event-switch-"+initial;folder=a.work/tier;proof=folder/f"{arena}-{mode}.sha256"
                    try:
                        if not a.force and proof.is_file() and proof.read_text().strip()==fp:
                            try:validate(a,arena,initial,tier);passed.append((arena,initial,tier));print("REUSE VERIFIED",arena,initial,tier,flush=True);continue
                            except (OSError,ValueError,KeyError):pass
                        cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),"--arena",arena,"--mode",mode,
                             "--quality",tier,"--frames",str(a.frames),"--width",str(a.width),"--height",str(a.height),"--out",str(folder),"--glcore"]
                        subprocess.run(cmd,env=env,check=True);validate(a,arena,initial,tier);proof.write_text(fp+"\n");passed.append((arena,initial,tier))
                        print("VALIDATED",arena,initial,tier,flush=True)
                    except Exception as e:failed.append((arena,initial,tier,str(e)));print("FAILED",arena,initial,tier,str(e),flush=True)
    (a.work/"matrix.json").write_text(json.dumps({"nativeFingerprint":fp,"passed":passed,"failed":failed},indent=2)+"\n")
    print(f"CHAOS SWITCH MATRIX {len(passed)} validated, {len(failed)} failed")
    if failed:raise SystemExit(1)
def report(a):
    fp=fingerprint(a.player);rows=[];metadata=a.metadata
    base=read(ROOT/"art-review/art-next/phenomena-v3/inspection.json");current=read(metadata/"inspection.json")
    if len(base["byArena"])!=len(MAPS) or len(current["byArena"])!=len(MAPS):raise ValueError("Expected six complete prefabs")
    for b,c in zip(base["byArena"],current["byArena"]):
        if b["id"]!=c["id"] or any(b[k]!=c[k] for k in PHYSICAL):raise ValueError("Changed physical arena")
    out=a.out;media=out/"media";media.mkdir(parents=True,exist_ok=True)
    for arena in MAPS:
        for initial in STARTS:
            profile_sheets=[];high=None
            for tier in TIERS:
                proof=a.work/tier/f"{arena}-chaos-event-switch-{initial}.sha256"
                if proof.read_text().strip()!=fp:raise ValueError("Stale native proof")
                r=validate(a,arena,initial,tier);rows.append(r);folder=a.work/tier
                label={"high":"Alto","medium":"Médio","potato":"Batata"}[tier]
                profile_sheets.append([(label+" · inspeção",folder/r["inspectionScreenshot"]),(label+" · ação",folder/r["attackScreenshot"]),
                                       (label+" · outra inspeção",folder/r["switchInspectScreenshot"]),(label+" · outra ação",folder/r["switchAttackScreenshot"])])
                if tier=="high":high=r
            gallery(media/f"chaos-switch-{arena}-{initial}-profiles.webp",profile_sheets,w=480,h=270)
            folder=a.work/"high"
            gallery(media/f"chaos-switch-{arena}-{initial}.webp",[
                [("Inspeção inicial",folder/high["inspectionScreenshot"]),("Primeiro ataque",folder/high["attackScreenshot"]),("Transição",folder/high["switchScreenshot"])],
                [("Outra inspeção",folder/high["switchInspectScreenshot"]),("Segundo ataque",folder/high["switchAttackScreenshot"]),("Grimório voltou",folder/high["restoredCastScreenshot"])]],w=480,h=270)
    data={"native":True,"nativeFingerprint":fp,"buildBytes":read(metadata/"build.json")["bytes"],"samePhysicalGeometry":True,
          "tests":{m:tests(metadata/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (out/"chaos-switch-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n")
    print(f"CHAOS SWITCH REPORT PASS: {len(rows)} native pairs of arena/direction/quality")
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("action",choices=("capture","report"))
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/chaos-switch")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/chaos-world")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity");p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--arena",choices=MAPS,action="append");p.add_argument("--variant",choices=STARTS,action="append");p.add_argument("--quality",choices=TIERS,action="append")
    p.add_argument("--width",type=int,default=960);p.add_argument("--height",type=int,default=540);p.add_argument("--frames",type=int,default=8);p.add_argument("--force",action="store_true")
    a=p.parse_args();a.work=a.work.resolve();capture(a) if a.action=="capture" else report(a)
if __name__=="__main__":main()
