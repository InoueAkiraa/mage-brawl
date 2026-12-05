#!/usr/bin/env python3
"""Resumable native QA matrix for optional world anomalies, all six arenas."""
import argparse,json,math,subprocess,sys
from pathlib import Path
from PIL import Image
from dev import display
from review_chaos import MAPS,TIERS,fingerprint,ROOT,PHYSICAL,tests,read,gallery
VARIANTS=("shuffle","swap")
GATES=("restored","optInRejected","optInEnabled","fixturePrepared","normalMagicAllPhases","warningIntact","activeStatePreserved",
       "statePreservedAfterCast","loadoutRestored","activeMappingCorrect","mappingStable","swapValid","swapStable","noReversal",
       "castDuring","castAfter","activeCastMapped","selectedRestored","sourcePreserved")
def near(a,b,tol=.015):return abs(a-b)<tol
def posnear(a,b,tol=.06):return math.dist([a[k] for k in ("x","y","z")],[b[k] for k in ("x","y","z")])<tol
def validate(a,arena,variant,tier):
    mode="chaos-event-"+variant;folder=a.work/tier
    r=read(folder/f"{arena}-{mode}.json")
    if (r["arena"],r["mode"],r["quality"],r["eventId"])!=(arena,mode,tier,"chaos_"+variant):raise ValueError("Wrong native anomaly")
    if (r["width"],r["height"],r["frames"])!=(a.width,a.height,a.frames) or r["renderer"]=="Null":raise ValueError("Wrong native capture")
    if not all(r[k] for k in GATES):raise ValueError("Failed gate: "+str([k for k in GATES if not r[k]]))
    if r["collidersBefore"]!=r["collidersAfter"]:raise ValueError("Collider count changed")
    phases={p["phase"]:p for p in r["phases"]}
    if set(phases)!={"before","warning","active","wide","recovery","after"}:raise ValueError("Six real lifecycle phases required")
    if any(p["magicSuppressed"] or len(p["mages"])!=4 for p in phases.values()):raise ValueError("Normal magic suppressed")
    before,warning,active,wide,recovery,after=(phases[k] for k in ("before","warning","active","wide","recovery","after"))
    if before["elapsed"]!=0 or after["elapsed"]!=0 or before["objects"]!=0 or after["objects"]!=0:
        raise ValueError("Event-owned presentation leak")
    if not (0<warning["intensity"]<.26 and active["intensity"]>.65 and 0<recovery["intensity"]<1):raise ValueError("Invalid lifecycle envelope")
    if any(not near(p["gravity"],before["gravity"]) or not near(p["friction"],before["friction"]) for p in phases.values()):
        raise ValueError("Unexpected global physical modifier")
    originals=before["mages"];post=r["afterDeliberateCast"]
    if len(post)!=4 or [x["slot"] for x in originals]!=list(range(4)):raise ValueError("Bad mage fixture")
    if not all(x["hp"]<100 and x["mana"]<100 and any(c>0 for c in x["cooldowns"]) for x in originals):
        raise ValueError("Trivial state fixture")
    for phase in (warning,active,wide,recovery,after):
        for old,cur in zip(originals,phase["mages"]):
            if old["equipped"]!=cur["equipped"]:raise ValueError("Loadout membership mutated")
            if sorted(old["equipped"])!=sorted(cur["effective"]):raise ValueError("Bad effective permutation")
            if variant=="shuffle" and phase in (active,wide):
                if any(x==y for x,y in zip(old["equipped"],cur["effective"])):raise ValueError("Shuffle did not dereference actual keys")
            elif cur["equipped"]!=cur["effective"]:raise ValueError("Key mapping leaked")
    for original,cur in zip(originals,active["mages"]):
        if not near(original["hp"],cur["hp"]) or not near(original["mana"],cur["mana"]) or any(not near(x,y) for x,y in zip(original["cooldowns"],cur["cooldowns"])):
            raise ValueError("Preexisting combat state changed")
    slot=r["castSlot"];cast=r["castSpell"]
    if not 0<=slot<8 or cast!=active["mages"][0]["effective"][slot] or (variant=="shuffle" and cast==originals[0]["equipped"][slot]):
        raise ValueError("No real cast from actual mapped slot")
    if not near(r["castManaBefore"]-r["castManaAfter"],r["castCost"]) or r["castCooldownAfter"]<=r["castCooldownBefore"]:
        raise ValueError("Deliberate cast did not spend mana/establish cooldown")
    for cur,end in zip(post,after["mages"]):
        if not near(cur["hp"],end["hp"]) or not near(cur["mana"],end["mana"]) or any(not near(x,y) for x,y in zip(cur["cooldowns"],end["cooldowns"])):
            raise ValueError("Post-cast state was reset")
    mask=r["swapMovedMask"]
    if variant=="swap":
        if mask&1!=1 or mask.bit_count() not in (2,4) or active["movedMask"]!=mask or wide["movedMask"]!=mask:
            raise ValueError("Missing real local pair exchange")
        if before["movedMask"]!=0 or warning["movedMask"]!=0 or recovery["movedMask"]!=0 or after["movedMask"]!=0:
            raise ValueError("Swap bookkeeping leaked")
        expected=0
        for pair in r["pairs"]:
            aidx,bidx=pair["first"],pair["second"]
            if pair["moved"]:
                expected|=(1<<aidx)|(1<<bidx)
                if not posnear(pair["firstAfter"],pair["secondBefore"]) or not posnear(pair["secondAfter"],pair["firstBefore"]):
                    raise ValueError("Swap position proof does not exchange actual actors")
            elif not posnear(pair["firstAfter"],pair["firstBefore"]) or not posnear(pair["secondAfter"],pair["secondBefore"]):
                raise ValueError("Unsafe pair moved")
        if expected!=mask:raise ValueError("Moved mask disagrees with exact pair proof")
        for cur,end in zip(active["mages"],after["mages"]):
            if not posnear(cur["position"],end["position"]):raise ValueError("Swap reversed or moved again")
    elif mask!=0 or any(not posnear(a0["position"],a1["position"]) for a0,a1 in zip(originals,after["mages"])):
        raise ValueError("Shuffle moved an actor")
    shots=[p["screenshot"] for p in phases.values()]+[r["castScreenshot"],r["castAfterScreenshot"]]
    for name in set(shots):
        with Image.open(folder/name) as im:
            if im.size!=(a.width,a.height):raise ValueError("Wrong screenshot size")
            im.verify()
    return r
def capture(a):
    a.work.mkdir(parents=True,exist_ok=True);fp=fingerprint(a.player)
    (a.work/"native-fingerprint.txt").write_text(fp+"\n");passed=[];failed=[]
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
                        cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),"--arena",arena,"--mode",mode,
                             "--quality",tier,"--frames",str(a.frames),"--width",str(a.width),"--height",str(a.height),"--out",str(folder),"--glcore"]
                        subprocess.run(cmd,env=env,check=True);validate(a,arena,variant,tier);proof.write_text(fp+"\n");passed.append((arena,variant,tier))
                        print("VALIDATED",arena,variant,tier,flush=True)
                    except Exception as e:failed.append((arena,variant,tier,str(e)));print("FAILED",arena,variant,tier,str(e),flush=True)
    (a.work/"matrix.json").write_text(json.dumps({"nativeFingerprint":fp,"passed":passed,"failed":failed},indent=2)+"\n")
    print(f"CHAOS WORLD MATRIX {len(passed)} validated, {len(failed)} failed")
    if failed:raise SystemExit(1)
def report(a):
    fp=fingerprint(a.player);rows=[];metadata=a.metadata
    base=read(ROOT/"art-review/art-next/phenomena-v3/inspection.json")
    current=read(metadata/"inspection.json")
    if len(base["byArena"])!=len(MAPS) or len(current["byArena"])!=len(MAPS):raise ValueError("Expected six complete prefabs")
    for b,c in zip(base["byArena"],current["byArena"]):
        if b["id"]!=c["id"] or any(b[k]!=c[k] for k in PHYSICAL):raise ValueError("Changed physical arena")
    out=a.out;media=out/"media";media.mkdir(parents=True,exist_ok=True)
    for arena in MAPS:
        for variant in VARIANTS:
            high=None;profile_sheets=[]
            for tier in TIERS:
                proof=a.work/tier/f"{arena}-chaos-event-{variant}.sha256"
                if proof.read_text().strip()!=fp:raise ValueError("Stale native proof")
                r=validate(a,arena,variant,tier);rows.append(r);folder=a.work/tier
                phases={p["phase"]:p["screenshot"] for p in r["phases"]};label={"high":"Alto","medium":"Médio","potato":"Batata"}[tier]
                profile_sheets.append([(label+" · ativo",folder/phases["active"]),(label+" · ampla",folder/phases["wide"]),
                                       (label+" · conjuração",folder/r["castScreenshot"]),(label+" · restaurado",folder/phases["after"])])
                if tier=="high":high=r
            gallery(media/f"chaos-world-{arena}-{variant}-profiles.webp",profile_sheets,w=480,h=270)
            folder=a.work/"high";phases={p["phase"]:p["screenshot"] for p in high["phases"]}
            gallery(media/f"chaos-world-{arena}-{variant}.webp",[
                [("Antes",folder/phases["before"]),("Aviso",folder/phases["warning"]),("Ativo",folder/phases["active"]),("Ampla",folder/phases["wide"])],
                [("Conjuração durante",folder/high["castScreenshot"]),("Recuperação",folder/phases["recovery"]),("Depois",folder/phases["after"]),
                 ("Conjuração normal",folder/high["castAfterScreenshot"])]],w=480,h=270)
    data={"native":True,"nativeFingerprint":fp,"buildBytes":read(metadata/"build.json")["bytes"],"samePhysicalGeometry":True,
          "tests":{m:tests(metadata/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (out/"chaos-world-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n")
    print(f"CHAOS WORLD REPORT PASS: {len(rows)} native pairs of arena/event/quality")
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("action",choices=("capture","report"))
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/chaos-world")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/chaos-world")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity");p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--arena",choices=MAPS,action="append");p.add_argument("--variant",choices=VARIANTS,action="append");p.add_argument("--quality",choices=TIERS,action="append")
    p.add_argument("--width",type=int,default=960);p.add_argument("--height",type=int,default=540);p.add_argument("--frames",type=int,default=8);p.add_argument("--force",action="store_true")
    a=p.parse_args();a.work=a.work.resolve();capture(a) if a.action=="capture" else report(a)
if __name__=="__main__":main()
