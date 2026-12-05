#!/usr/bin/env python3
"""Native 3D-grimoire input/geometry/lifecycle proof across aspect ratios.

A screenshot alone is not an interaction proof. Each review validates actual
Input System events, named EventSystem receivers, moving mesh vertices, UI
state, choices entering a real match, pause/result/return and reentry.
"""
import argparse,hashlib,json,math,subprocess,sys
from pathlib import Path
from PIL import Image,ImageChops,ImageDraw,ImageFont,ImageOps,ImageStat
from dev import display
from review_chaos import MAPS,TIERS,fingerprint,ROOT,PHYSICAL,tests,read

ASPECTS={"16x9":(1280,720),"16x10":(1280,800),"21x9":(1680,720),"4x3":(1024,768),"reference":(1600,900)}
DEFAULT_ASPECTS=("16x9","16x10","21x9","4x3")
GATES=("passed","geometryProved","projectionProved","turnProved","turnGateProved","keyboardFocusProved",
       "keyboardPauseProved","selectionsPreserved","arenaPreviewProved","qualityPersisted","chaosOptional",
       "beginProved","battleHudProved","castByMouse","pauseNoCast","pauseClockContinues","pauseQualityProved",
       "resumeProved","returnProved","resultProved","reentryProved","cleanupProved",
       "keyboardPageTurnProved","submitDuringTurnBlocked","turnCancelledOnHide","turnReentryProved","turnDisableReentryProved","inputDevicesRestored","bookCameraRestored")
PHASES=("duel","preset","turn-mid","turn-settled","loadout","rituals","settings","battle","battle-cast",
        "pause-settings","resumed","returned-lobby","result","result-return","reentry")
BOOK=set(PHASES[:7])|{"returned-lobby","result-return"}
MATCH={"battle","battle-cast","pause-settings","resumed","reentry"}
LABELS={"duel":"Preparação","preset":"Códex","turn-mid":"Folha em movimento","turn-settled":"Folha assentada",
        "loadout":"Grimório","rituals":"Rituais","settings":"Configurações","battle":"Duelo","battle-cast":"Conjuração",
        "pause-settings":"Pausa","resumed":"Retorno ao duelo","returned-lobby":"Voltar ao livro",
        "result":"Resultado","result-return":"Nova partida","reentry":"Reentrada"}
def folder(a,tier,aspect):return a.work/tier/aspect
def stem(a):return a.arena+"-menu-book-flow"
def expected_image(a,phase):return stem(a)+("" if phase=="duel" else "-"+phase)+".png"
def expected_artifacts(a):return [stem(a)+".json"]+[expected_image(a,k) for k in PHASES]
def digest(path):
    h=hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda:f.read(1<<20),b""):h.update(chunk)
    return h.hexdigest()
def manifest_path(a,tier,aspect):return folder(a,tier,aspect)/(stem(a)+".evidence.json")
def manifest(a,tier,aspect,fp):
    d=folder(a,tier,aspect)
    return {"nativeFingerprint":fp,"arena":a.arena,"tier":tier,"aspect":aspect,"size":list(ASPECTS[aspect]),"frames":a.frames,
            "fullRoute":not a.short,"sha256":{name:digest(d/name) for name in expected_artifacts(a)}}
def verify_manifest(a,tier,aspect,fp):
    if read(manifest_path(a,tier,aspect))!=manifest(a,tier,aspect,fp):
        raise ValueError("Native evidence files changed or belong to another review")
def actual_profile(p,tier):
    expected_scale={"potato":.65,"medium":.83,"high":1}[tier]
    expected_mip={"potato":2,"medium":1,"high":0}[tier]
    if p["quality"]!=tier or abs(p["renderScale"]-expected_scale)>.005 or p["mipLimit"]!=expected_mip:
        raise ValueError("Measured native profile mismatches actual quality")
    if p["msaa"]!={"potato":1,"medium":2,"high":2}[tier]:raise ValueError("Unexpected actual MSAA")
    for c in p["counters"]:
        values=(c["median"],c["p90"],c["peak"])
        if c["samples"]<1 or not all(math.isfinite(v) for v in values) or not values[0]<=values[1]<=values[2]:
            raise ValueError("Invalid measured profiler counter "+str(c))
    if not isinstance(p["unavailable"],list):raise ValueError("Missing unavailable-counter list")
def image_smoke(a,d,shots):
    # Evidence smoke only, not an aesthetic score. Resize/crop just for
    # comparing the central rendered book; gallery keeps original aspect.
    decoded={};variance={}
    for phase in PHASES:
        with Image.open(d/shots[phase]["screenshot"]) as im:
            w,h=im.size;crop=im.convert("RGB").crop((int(w*.13),int(h*.12),int(w*.87),int(h*.86)))
            crop=crop.resize((144,96),Image.Resampling.BILINEAR);gray=ImageOps.grayscale(crop)
            deviation=ImageStat.Stat(gray).stddev[0]
            if deviation<1:raise ValueError("Blank central native frame: "+phase)
            decoded[phase]=gray;variance[phase]=round(deviation,4)
    differences={}
    for aphase,bphase in (("turn-mid","turn-settled"),("duel","loadout"),("loadout","rituals"),("rituals","settings"),("settings","battle"),("battle","pause-settings"),("resumed","result")):
        dif=ImageChops.difference(decoded[aphase],decoded[bphase]);hist=dif.histogram()
        mean=ImageStat.Stat(dif).mean[0];changed=sum(hist[6:])/sum(hist)
        if mean<.25 or changed<.005:raise ValueError("Duplicated/stale native evidence: "+aphase+" -> "+bphase)
        differences[aphase+" -> "+bphase]={"meanAbsolutePixelDifference":round(mean,4),"fractionChangedAt6of255":round(changed,4)}
    return {"centralLuminanceDeviation":variance,"phaseDifferences":differences}
def validate(a,tier,aspect):
    d=folder(a,tier,aspect);r=read(d/(stem(a)+".json"));w,h=ASPECTS[aspect]
    if (r["arena"],r["mode"],r["quality"],r["width"],r["height"],r["frames"])!=(a.arena,"menu-book-flow",tier,w,h,a.frames):
        raise ValueError("Wrong native book case")
    if r["renderer"]=="Null" or r["fullRoute"]==a.short:raise ValueError("Wrong native renderer/route length")
    if not all(r[k] for k in GATES):raise ValueError("Book QA failed "+str([k for k in GATES if not r[k]]))
    if not (r["bookThickness"]>.02 and r["bookVertices"]>100 and r["bookTriangles"]>80
            and r["turnDepth"]>.02 and r["turnNonplanarity"]>.005 and r["turnFreeEdgeTravel"]>.04
            and r["turnVertices"]>=200 and r["turnTriangles"]>=100):
        raise ValueError("Physical book/leaf geometry was not exercised")
    if (r["spellsTested"],r["ritualsTested"],r["presetsTested"],r["arenasTested"])!=((8,1,1,2) if a.short else (24,3,3,6)):
        raise ValueError("Incomplete spell/ritual/arena/preset cycle")
    if r["qualitiesTested"]<3 or r["realClicks"]<20 or r["controlsChecked"]<30:
        raise ValueError("Too few actual settings or input receivers validated")
    if not r["idlePerformance"] or not r["turnPerformance"]:raise ValueError("Missing native profile counters")
    actual_profile(r["idlePerformance"],tier);actual_profile(r["turnPerformance"],tier)
    timings=(r["medianMs"],r["p90Ms"],r["p99Ms"])
    if any(not math.isfinite(v) or v<=0 for v in timings) or not timings[0]<=timings[1]<=timings[2]:raise ValueError("Invalid frame timing")
    for e in r["inputs"]:
        p=e["screen"]
        if not e["raycast"] or not e["interactable"] or e["hit"]!="Grimoire control · "+e["id"] or not(0<=p["x"]<=w and 0<=p["y"]<=h):
            raise ValueError("Actual hit/raycast mismatch "+str(e))
    shots={s["phase"]:s for s in r["shots"]}
    if set(shots)!=set(PHASES) or len(r["shots"])!=len(PHASES) or Path(r["screenshot"]).name!=expected_image(a,"duel"):
        raise ValueError("Missing actual lifecycle capture")
    if any(s["screenshot"]!=expected_image(a,k) for k,s in shots.items()):
        raise ValueError("Noncanonical screenshot path/name")
    # Pause is captured at an actual alternate profile. All other evidence
    # uses the declared review tier and selections enter the chosen game.
    for k,s in shots.items():
        expected="medium" if tier=="potato" else "potato"
        if s["quality"]!=(expected if k=="pause-settings" else tier):raise ValueError("Captured wrong actual quality "+str(s))
    if any(shots[k]["spread"]!=v for k,v in {"duel":"Duel","turn-mid":"Duel","turn-settled":"Loadout",
            "loadout":"Loadout","rituals":"Rituals","settings":"Settings","returned-lobby":"Duel","result-return":"Duel"}.items()):
        raise ValueError("Wrong physical spread state")
    for phase,s in shots.items():
        if s["bookVisible"]!=(phase in BOOK) or s["playing"]!=(phase in MATCH) or s["paused"]!=(phase=="pause-settings") or s["finished"]!=(phase=="result"):
            raise ValueError("Incorrect real UI lifecycle "+str(s))
        if s["turning"]!=(phase=="turn-mid"):raise ValueError("Turning leaf leaked or missing")
        if phase=="turn-mid" and not .36<=s["turnProgress"]<=.38:raise ValueError("Missing actual middle of leaf turn")
        if phase=="settings" and not s["chaos"]:raise ValueError("Chaos opt-in setting not captured")
        if len(s["spells"])!=8 or len(set(s["spells"]))!=8:raise ValueError("Invalid spell membership")
        image=d/s["screenshot"]
        with Image.open(image) as im:
            if im.size!=(w,h):raise ValueError("Wrong screenshot size "+str(image))
            im.verify()
    start=shots["battle"]
    for phase in ("battle-cast","pause-settings","resumed","returned-lobby","result","result-return","reentry"):
        s=shots[phase]
        if s["spells"]!=start["spells"] or s["ritual"]!=start["ritual"] or s["arena"]!=start["arena"] or not s["chaos"]:
            raise ValueError("Selection lost during actual lifecycle "+phase)
    r["nativeImageSmoke"]=image_smoke(a,d,shots)
    return r
def cases(a):
    return [(tier,aspect) for tier in a.quality or TIERS for aspect in a.aspect or DEFAULT_ASPECTS]
def capture(a):
    a.work.mkdir(parents=True,exist_ok=True);fp=fingerprint(a.player);passed=[];failed=[]
    (a.work/"native-fingerprint.txt").write_text(fp+"\n")
    with display() as env:
        for tier,aspect in cases(a):
            d=folder(a,tier,aspect);proof=d/(stem(a)+".sha256");w,h=ASPECTS[aspect]
            try:
                if not a.force and proof.is_file() and proof.read_text().strip()==fp:
                    try:
                        verify_manifest(a,tier,aspect,fp);validate(a,tier,aspect);passed.append((tier,aspect));print("REUSE VERIFIED",tier,aspect,flush=True);continue
                    except (ValueError,OSError,KeyError):pass
                proof.unlink(missing_ok=True);manifest_path(a,tier,aspect).unlink(missing_ok=True)
                cmd=[sys.executable,str(ROOT/"tools/unity_pipeline/review_arenas.py"),"--player",str(a.player),"--arena",a.arena,
                     "--mode","menu-book-flow","--quality",tier,"--frames",str(a.frames),"--width",str(w),"--height",str(h),
                     "--out",str(d),"--glcore"]
                if a.short:cmd.append("--book-short")
                subprocess.run(cmd,env=env,check=True);validate(a,tier,aspect)
                manifest_path(a,tier,aspect).write_text(json.dumps(manifest(a,tier,aspect,fp),indent=2)+"\n")
                proof.write_text(fp+"\n");passed.append((tier,aspect));print("VALIDATED",tier,aspect,flush=True)
            except Exception as e:failed.append((tier,aspect,str(e)));print("FAILED",tier,aspect,str(e),flush=True)
    (a.work/"grimoire-matrix.json").write_text(json.dumps({"nativeFingerprint":fp,"passed":passed,"failed":failed,"fullRoute":not a.short},indent=2)+"\n")
    print(f"GRIMOIRE MATRIX {len(passed)} validated, {len(failed)} failed")
    if failed:raise SystemExit(1)
def gallery(path,rows,w=480,h=300):
    # Preserve native aspect ratio. Never stretch a 21:9 or 4:3 source to
    # appear better aligned than it was in the actual render.
    pad=8;caption=28;cols=max(len(row) for row in rows)
    canvas=Image.new("RGB",(cols*(w+pad)+pad,len(rows)*(h+caption+pad)+pad),"#17121d")
    draw=ImageDraw.Draw(canvas);font=ImageFont.truetype(str(ROOT/"client/assets/fonts/AlegreyaSans-Medium.ttf"),17)
    for i,row in enumerate(rows):
        for j,(label,src) in enumerate(row):
            x=pad+j*(w+pad);y=pad+i*(h+caption+pad)
            with Image.open(src) as im:
                fitted=ImageOps.contain(im.convert("RGB"),(w,h),Image.Resampling.LANCZOS)
                canvas.paste(fitted,(x+(w-fitted.width)//2,y+(h-fitted.height)//2))
            draw.text((x+5,y+h+4),label,font=font,fill="#efdbb4")
    path.parent.mkdir(parents=True,exist_ok=True);canvas.save(path,"WEBP",quality=88,method=6)
def report(a):
    a.out.mkdir(parents=True,exist_ok=True);media=a.out/"media";fp=fingerprint(a.player);rows=[]
    baseline=read(a.baseline_inspection);new=read(a.metadata/"inspection.json")
    if sorted(x["id"] for x in new["byArena"])!=sorted(MAPS) or sorted(x["id"] for x in baseline["byArena"])!=sorted(MAPS):
        raise ValueError("Missing real map inspection")
    for b in baseline["byArena"]:
        c=next(x for x in new["byArena"] if x["id"]==b["id"])
        if any(b[k]!=c[k] for k in PHYSICAL):raise ValueError("Changed physical arena "+b["id"])
    for tier,aspect in cases(a):
        d=folder(a,tier,aspect);proof=d/(stem(a)+".sha256")
        if proof.read_text().strip()!=fp:raise ValueError("Stale native proof")
        verify_manifest(a,tier,aspect,fp)
        r=validate(a,tier,aspect);r["aspect"]=aspect;rows.append(r)
        shots={s["phase"]:d/s["screenshot"] for s in r["shots"]}
        groups=(("duel","turn-mid","loadout"),("rituals","settings","battle"),("battle-cast","pause-settings","result"))
        gallery(media/f"grimoire-{tier}-{aspect}.webp",[[ (LABELS[k],shots[k]) for k in group] for group in groups])
    data={"native":True,"nativeFingerprint":fp,"fullRoute":not a.short,"samePhysicalGeometry":True,
          "buildBytes":read(a.metadata/"build.json")["bytes"],"tests":{m:tests(a.metadata/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (a.out/"grimoire-review-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n")
    print(f"GRIMOIRE REPORT: {len(rows)} real review cases")
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("action",choices=("capture","report"))
    p.add_argument("--work",type=Path,default=ROOT/"art-review/art-next/grimoire-3d/book")
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/grimoire-3d")
    p.add_argument("--baseline-inspection",type=Path,default=ROOT/"art-review/art-next/chaos-expansion/inspection.json")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--arena",choices=MAPS,default="island");p.add_argument("--quality",choices=TIERS,action="append")
    p.add_argument("--aspect",choices=ASPECTS,action="append");p.add_argument("--frames",type=int,choices=range(8,31),default=8)
    p.add_argument("--short",action="store_true",help="Pilot only: reduced spell/arena/preset route (still real input/lifecycle gates)")
    p.add_argument("--force",action="store_true");a=p.parse_args();a.work=a.work.resolve()
    capture(a) if a.action=="capture" else report(a)
if __name__=="__main__":main()
