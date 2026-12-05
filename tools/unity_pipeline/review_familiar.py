"""Compose native gameplay evidence and actual Blender source/adapted previews."""
from pathlib import Path
import argparse,json
from PIL import Image,ImageStat
from review_glacier import grid,ROOT
def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument("--out",type=Path,default=ROOT/"art-review/familiar-production");p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media");a=p.parse_args()
    a.media.mkdir(parents=True,exist_ok=True);base=a.out/"before";final=a.out/"final";candidates=a.out/"candidates"
    r=json.loads((final/"familiar.json").read_text())
    assert r["renderer"]!="Null"and r["arena"]=="island"and r["castConfirmed"] and r["firstPersonCast"] and r["deathPresented"] and r["ragdollFound"] and r["staffMechanism"]
    assert r["ragdollBodies"]==10 and r["ragdollJoints"]==9 and r["travelled"]>.5
    modes=("front","face","back","run","cast","ragdoll","ragdoll-landed","first-person")
    files={mode:final/f"familiar-{mode}.png" for mode in modes}
    for mode,f in files.items():
        with Image.open(f) as im:
            assert im.size==(1280,720),f
            frame=im.convert("RGB");stats=ImageStat.Stat(frame.convert("L"))
            assert stats.mean[0]>24 and stats.stddev[0]>19,(mode,stats.mean,stats.stddev)
            frame.save(a.media/f"familiar-native-{mode}.webp",quality=91,method=6)
    grid([[
        ("Fonte CC0 • Wizard Creation",candidates/"wizard-textured.png"),
        ("Fonte CC0 • Wizard Lizard",candidates/"lizard-textured.png"),
        ("Blender • adaptação e materiais",a.out/"adapted-preview2.png")
    ]],a.media/"familiar-source-comparison.webp",400,400)
    # The old import faced backwards. Its back-mode captured the actual face.
    grid([[("Unity antigo • frente do modelo",base/"familiar-back.png"),("Unity novo • frente",files["front"])],
          [("Nova face / olhos",files["face"]),("Manto e chapéu",files["back"])],
          [("Movimento real",files["run"]),("Conjuração confirmada",files["cast"])],
          [("Ragdoll físico",files["ragdoll"]),("Cajado em primeira pessoa",files["first-person"])]],
         a.media/"familiar-native-comparison.webp",640,360)
    grid([[("Ragdoll após o impulso",files["ragdoll"]),("Ragdoll durante a queda",files["ragdoll-landed"])]],a.media/"familiar-ragdoll-sequence.webp",640,360)
    with Image.open(candidates/"goblin-dg-review.png") as im:im.convert("RGB").save(a.media/"goblin-enemy-reserved.webp",quality=92,method=6)
    if (a.out/"staff-preview.png").is_file():
        with Image.open(a.out/"staff-preview.png") as im:im.convert("RGB").save(a.media/"familiar-staff-blender.webp",quality=91,method=6)
    r["screenshots"]=[f.name for f in files.values()]
    (a.media/"familiar-native-report.json").write_text(json.dumps(r,indent=2)+"\n")
    print("FAMILIAR NATIVE REVIEW PASS",r["travelled"],"m; 10 bodies, 9 joints; real spell and staff")
if __name__=="__main__":main()
