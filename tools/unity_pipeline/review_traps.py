#!/usr/bin/env python3
"""Capture each original obelisk's real charge and authority-confirmed spell.
One player per trap avoids reused charge/impact state. No mocked VFX."""
import argparse,json,subprocess
from pathlib import Path
from PIL import Image
from review_glacier import grid,ROOT
SPELLS=("fire","water_wave","thunder_storm","rock_quake","ice_nova","gravity_mass","wind_gust","light_lance")
LABELS=("Fogo","Água","Raio","Terra","Gelo","Gravidade","Vento","Luz")
def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
    p.add_argument("--out",type=Path,default=ROOT/"art-review/sanctuary-production/obelisks")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    p.add_argument("--trap",type=int,choices=range(8),action="append")
    p.add_argument("--glcore",action="store_true")
    p.add_argument("--resume",action="store_true",help="Reuse only complete, authority-verified frames already captured from this build.")
    a=p.parse_args();a.out=a.out.resolve();a.out.mkdir(parents=True,exist_ok=True);a.media.mkdir(parents=True,exist_ok=True)
    indices=a.trap if a.trap else list(range(8));reports=[];charge=[];impact=[]
    for i in indices:
        name=f"s{i}";frame=a.out/(name+".png");out=frame.with_suffix(".json");hit=frame.with_name(name+"-impact.png")
        reuse=False
        if a.resume and all(f.is_file() for f in (frame,out,hit)):
            old=json.loads(out.read_text())
            reuse=old.get("arena")=="traps" and old.get("trapId")==name and old.get("spell")==SPELLS[i] and old.get("charged") and old.get("neutralImpact")
        if not reuse:
            for file in (frame,out,hit):file.unlink(missing_ok=True)
            cmd=[str(a.player.resolve()),"--arena=traps","--review=trap",f"--trap-id={name}",f"--capture={frame}","-screen-width","1280","-screen-height","720","-screen-fullscreen","0","-logFile",str(frame.with_suffix(".log"))]
            if a.glcore:cmd.append("-force-glcore")
            print("TRAP REVIEW",name,SPELLS[i],flush=True);subprocess.run(cmd,check=True,timeout=240,stdout=subprocess.DEVNULL)
        else:print("TRAP REVIEW REUSE",name,SPELLS[i],flush=True)
        r=json.loads(out.read_text())
        assert r["arena"]=="traps" and r["trapId"]==name and r["spell"]==SPELLS[i] and r["charged"] and r["neutralImpact"],r
        for f in (frame,hit):
            with Image.open(f) as img:
                assert img.size==(1280,720)
                if not a.trap:img.convert("RGB").save(a.media/f"sanctuary-obelisk-{f.stem}.webp",quality=87,method=6)
        if not a.trap:
            r["screenshots"]=[f"sanctuary-obelisk-{frame.stem}.webp",f"sanctuary-obelisk-{hit.stem}.webp"]
        charge.append((LABELS[i]+" · carregando",frame));impact.append((LABELS[i]+" · impacto",hit));reports.append(r)
        print("TRAP REVIEW PASS",name,SPELLS[i],flush=True)
    if not a.trap:
        grid([charge[:4],charge[4:]],a.media/"sanctuary-obelisk-warnings.webp",380,214)
        grid([impact[:4],impact[4:]],a.media/"sanctuary-obelisk-impacts.webp",380,214)
        (a.media/"sanctuary-obelisk-report.json").write_text(json.dumps(reports,indent=2,ensure_ascii=False)+"\n")
    print("TRAP REVIEW PASS:",len(reports),"authority-confirmed neutral spells")
if __name__=="__main__":main()
