#!/usr/bin/env python3
"""Cross-arena native HIGH review of all three real ultimate rituals."""
import argparse,json
from pathlib import Path
from types import SimpleNamespace
from review_citadel_districts import ROOT,gallery,read
from review_live_events import verify_native_fingerprint,tests
from review_rituals import RITUALS,validate
from review_phenomena_index import NAMES,MAPS

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--metadata",type=Path,default=ROOT/"art-review/art-next/phenomena-v3")
    p.add_argument("--out",type=Path,default=ROOT/"docs/unity")
    p.add_argument("--width",type=int,default=960);p.add_argument("--height",type=int,default=540)
    p.add_argument("--frames",type=int,default=8)
    a=p.parse_args();w=a.metadata;out=a.out
    rows=[];active=[];wide=[];impact=[]
    for arena in MAPS:
        opts=SimpleNamespace(arena=arena,work=w/("ritual-"+arena),width=a.width,height=a.height,frames=a.frames)
        phases_by_id={}
        for id,label in RITUALS:
            verify_native_fingerprint(opts.work,arena,"ritual-review-"+id,"high")
            row,phases=validate(opts,id,"high")
            rows.append(row);phases_by_id[id]=phases
        for phase,dest in (("active",active),("wide",wide),("impact",impact)):
            dest.append([(f"{NAMES[arena]} · {label}",opts.work/phases_by_id[id][phase]["screenshot"]) for id,label in RITUALS])
    actual={(r["arena"],r["mode"],r["quality"]) for r in rows if r["arena"]!="island"}
    matrix=read(w/"matrix-high.json")
    fingerprint=(w/"native-fingerprint.txt").read_text().strip()
    if len(actual)!=15 or matrix["failed"] or set(map(tuple,matrix["passed"]))!=actual or matrix["nativeFingerprint"]!=fingerprint:
        raise ValueError("Incomplete cross-arena native ritual matrix")
    if len(rows)!=18:raise ValueError("Expected all 18 arena + ultimate cases")
    data={"schema":1,"native":True,"nativeFingerprint":fingerprint,"buildBytes":read(w/"build.json")["bytes"],
        "tests":{m:tests(w/(m+".xml")) for m in ("editmode","playmode")},"reviews":rows}
    (out/"ritual-world-report.json").write_text(json.dumps(data,ensure_ascii=False,indent=2)+"\n",encoding="utf8")
    for name,grid in (("active",active),("wide",wide),("impact",impact)):
        gallery(out/"media"/f"ritual-world-{name}.webp",grid,w=555,h=312)
    print("RITUAL WORLD PASS: three ultimates across all six arenas, native HIGH, same fingerprint")
if __name__=="__main__":main()
