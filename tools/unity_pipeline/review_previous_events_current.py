#!/usr/bin/env python3
"""Revalidate the five previously published events against the current native build."""
import argparse,json
from types import SimpleNamespace
from pathlib import Path
from review_citadel_districts import ROOT,gallery,read
from review_live_events import EVENTS,TIERS,validate,tests,verify_native_fingerprint

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/phenomena-v3")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    p.add_argument("--width",type=int,default=960);p.add_argument("--height",type=int,default=540);p.add_argument("--frames",type=int,default=8)
    a=p.parse_args();w=a.metadata;out=a.out
    rows=[];profiles=[];phases=[]
    for arena in ("sky","island"):
        opts=SimpleNamespace(arena=arena,work=w/("live-"+arena),width=a.width,height=a.height,frames=a.frames)
        for mode,id,label in EVENTS[arena]:
            if id=="citadel_festival":continue
            pp=[];h=None
            for tier in TIERS:
                verify_native_fingerprint(opts.work,arena,mode,tier)
                row,ps=validate(opts,mode,id,tier);rows.append(row)
                pp.append((f"{label} · {tier}",opts.work/ps["active"]["screenshot"]))
                if tier=="high":h=ps
            profiles.append(pp)
            phases.append([(f"{label} · Antes",opts.work/h["before"]["screenshot"]),
                           ("Clímax",opts.work/h["active"]["screenshot"]),("Horizonte",opts.work/h["wide"]["screenshot"]),
                           ("Restaurado",opts.work/h["after"]["screenshot"])])
    matrix=read(w/"matrix-previous-events-current.json")
    fingerprint=(w/"native-fingerprint.txt").read_text().strip()
    actual={(r["arena"],r["mode"],r["quality"]) for r in rows}
    expected=actual|{("island","citadel-event-festival",q) for q in TIERS}
    if len(actual)!=15 or set(map(tuple,matrix["passed"]))!=expected or matrix["failed"] or matrix["nativeFingerprint"]!=fingerprint:
        raise ValueError("Incomplete current-player event revalidation")
    data={"schema":1,"native":True,"nativeFingerprint":fingerprint,"buildBytes":read(w/"build.json")["bytes"],
          "tests":{m:tests(w/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (out/"previous-events-current-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    gallery(out/"media"/"previous-events-current-profiles.webp",profiles,w=555,h=312)
    gallery(out/"media"/"previous-events-current-phases.webp",phases,w=445,h=250)
    print("PREVIOUS EVENTS PASS: all five × three profiles on the same current player")
if __name__=="__main__":main()
