#!/usr/bin/env python3
"""Review the native Unity desktop build; real graphics output required.
Runs one player per arena/mode, checks native JSON and emits a gallery report.
Use DISPLAY or the platform's actual graphical session; never -nographics.
"""
import argparse,json,os,subprocess,time
from native_window_focus import owned_display,focus_owned_xvfb
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
ARENAS=("island","forest","sky","glacier","volcano","traps")
def main():
 p=argparse.ArgumentParser(description=__doc__)
 p.add_argument("--player",type=Path,default=ROOT/"unity/Builds/BrawlArcano.x86_64")
 p.add_argument("--out",type=Path,default=ROOT/"art-review/arena-review")
 p.add_argument("--arena",choices=ARENAS,action="append")
 p.add_argument("--mode",choices=("reference","overview","lobby","lobby-chaos","menu-book-flow","combat","stress","citadel-crown","citadel-district","composition","ground-detail","edge","edge-glyph","destruction","glacier-edge","glacier-bridge","glacier-break","glacier-dais","glacier-alpine","glacier-snow","volcano-approach","volcano-edge","volcano-break","volcano-lava","volcano-eruption","forest-court","forest-oak","forest-break","forest-path","forest-roots","forest-root-break","forest-approach","chaos-event-emitter","chaos-event-blade","chaos-event-shuffle","chaos-event-swap","chaos-event-switch-emitter","chaos-event-switch-blade","citadel-event-alignment","citadel-event-parade","citadel-event-festival","citadel-event-festival-classic","glacier-event-aurora","glacier-event-fracture","glacier-event-giant","volcano-event-caldera","volcano-event-ash","volcano-event-inversion","forest-event-bloom","forest-event-walking","forest-event-carnival","traps-event-ghostbells","traps-event-resonance","traps-event-mirror-moon","ritual-review-meteorfall","ritual-review-astral_shift","ritual-review-frost_age","sky-event-tide","sky-event-leviathans","sky-event-windturn","sky-crossing","sky-edge","sky-break","sky-clouds","sky-clouds-clear","sky-horizon","sky-winch","sky-winch-break","sky-approach","sky-district","sky-drain","light-study","traps-approach","traps-obelisk","traps-break","traps-ground","traps-edge"),action="append")
 p.add_argument("--book-short",action="store_true")
 p.add_argument("--frames",type=int,default=60)
 p.add_argument("--width",type=int,default=1280)
 p.add_argument("--height",type=int,default=720)
 p.add_argument("--glcore",action="store_true")
 p.add_argument("--profile",action="store_true")
 p.add_argument("--legacy-physics",action="store_true")
 p.add_argument("--original-shadows",action="store_true")
 p.add_argument("--retain-visual-cpu",action="store_true")
 p.add_argument("--stress-seconds",type=float,default=8)
 p.add_argument("--quality",choices=("potato","medium","high"),default=None)
 a=p.parse_args()
 if not a.player.is_file():p.error("Build the native Unity player first, or set --player")
 out=a.out.resolve();out.mkdir(parents=True,exist_ok=True);reports=[]
 modes=a.mode or ["reference","overview"]
 restricted=any(mode.startswith("citadel-event-") or mode in ("composition","ground-detail","edge","edge-glyph","destruction","citadel-crown","citadel-district") for mode in modes)
 glacier=any(mode.startswith("glacier-") for mode in modes)
 volcano=any(mode.startswith("volcano-") for mode in modes)
 forest=any(mode.startswith("forest-") for mode in modes)
 sky=any(mode.startswith("sky-") for mode in modes)
 traps=any(mode.startswith("traps-") for mode in modes)
 if sum((restricted,glacier,volcano,forest,sky,traps))>1:p.error("Use separate map-specific reviews")
 arenas=a.arena or (("island",) if restricted else ("glacier",) if glacier else ("volcano",) if volcano else ("forest",) if forest else ("sky",) if sky else ("traps",) if traps else ARENAS)
 if restricted and any(id!="island" for id in arenas):p.error("Citadel-specific review requires island")
 if glacier and any(id!="glacier" for id in arenas):p.error("Glacier-specific review requires glacier")
 if volcano and any(id!="volcano" for id in arenas):p.error("Volcano-specific review requires volcano")
 if forest and any(id!="forest" for id in arenas):p.error("Forest-specific review requires forest")
 if sky and any(id!="sky" for id in arenas):p.error("Sky-specific review requires sky")
 if traps and any(id!="traps" for id in arenas):p.error("Sanctuary-specific review requires traps")
 for id in arenas:
  for mode in modes:
   dest=out/f"{id}-{mode}.png";report=dest.with_suffix(".json");log=dest.with_suffix(".log")
   for path in (dest,report):path.unlink(missing_ok=True)
   cmd=[str(a.player.resolve()),f"--arena={id}",f"--review={mode}",f"--review-frames={a.frames}",f"--capture={dest}","-screen-width",str(a.width),"-screen-height",str(a.height),"-screen-fullscreen","0","-logFile",str(log)]
   if a.glcore:cmd.append("-force-glcore")
   if a.profile:cmd.append("--profile")
   if a.legacy_physics:cmd.append("--physics-queries=linear")
   if a.original_shadows:cmd.append("--terrain-shadows=original")
   if a.retain_visual_cpu:cmd.append("--retain-visual-mesh-cpu")
   if mode=="menu-book-flow" and a.book_short:cmd.append("--book-short")
   if mode=="stress":cmd.append(f"--stress-seconds={a.stress_seconds}")
   if a.quality:cmd.append("--graphics="+a.quality)
   print("REVIEW",id,mode,flush=True)
   timeout=600 if mode=="menu-book-flow" else 240
   private_display=owned_display(os.environ) if mode=="menu-book-flow" else None
   if private_display:
    # Only dev.display's own fresh Xvfb. Never focus a user's real desktop.
    start=time.monotonic()
    with subprocess.Popen(cmd,stdout=subprocess.DEVNULL) as child:
     try:
      focus_owned_xvfb(child,private_display,(a.width,a.height))
      code=child.wait(timeout=max(1,timeout-(time.monotonic()-start)))
      if code:raise subprocess.CalledProcessError(code,cmd)
     finally:
      if child.poll() is None:
       child.terminate()
       try:child.wait(timeout=8)
       except subprocess.TimeoutExpired:child.kill();child.wait()
   else:subprocess.run(cmd,check=True,timeout=timeout,stdout=subprocess.DEVNULL)
   if not dest.is_file() or dest.stat().st_size<1024 or not report.is_file():raise RuntimeError("Capture missing: "+str(dest))
   row=json.loads(report.read_text())
   if row.get("arena")!=id or row.get("mode")!=mode or row.get("screenshot")=="MISSING" or row.get("renderer")=="Null":raise RuntimeError("Invalid real review result: "+str(row))
   row["screenshot"]=dest.name;reports.append(row)
   print("REVIEW PASS",id,mode,round(row["medianMs"],1),"ms",row["device"],flush=True)
 (out/"review-report.json").write_text(json.dumps(reports,indent=2)+"\n")
if __name__=="__main__":main()
