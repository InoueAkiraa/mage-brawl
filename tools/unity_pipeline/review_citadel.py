#!/usr/bin/env python3
"""Evidence gallery from the real native Citadel player.
Use review_arenas.py --arena island and the modes below to create the
PNGs/JSON first. Only resizing, captions and WebP compression are applied."""
import argparse,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[2]
MODES=("reference","composition","ground-detail","edge","edge-glyph","overview","destruction")

def grid(rows,path,w=512,h=288):
    cols=max(len(row) for row in rows);label=27
    art=Image.new("RGB",(cols*w,len(rows)*(h+label)),"#17111d")
    draw=ImageDraw.Draw(art);font=ImageFont.truetype(str(ROOT/"client/assets/fonts/AlegreyaSans-Medium.ttf"),19)
    for y,row in enumerate(rows):
        for x,(title,image) in enumerate(row):
            with Image.open(image) as im:
                art.paste(im.convert("RGB").resize((w,h),Image.Resampling.LANCZOS),(x*w,y*(h+label)))
            draw.text((x*w+8,y*(h+label)+h+4),title,font=font,fill="#e8d8bc")
    art.save(path,quality=89,method=6)

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument("--out",type=Path,default=ROOT/"art-review/citadel-monuments/final")
    p.add_argument("--media",type=Path,default=ROOT/"docs/unity/media")
    p.add_argument("--assets",type=Path,default=ROOT/"art-review/citadel-monuments")
    args=p.parse_args();out=args.out.resolve();media=args.media.resolve()
    media.mkdir(parents=True,exist_ok=True)
    images={};reports=[]
    for mode in MODES:
        base=out/f"island-{mode}.png"
        report=json.loads(base.with_suffix(".json").read_text())
        if report["mode"]!=mode or report["arena"]!="island" or report["renderer"]=="Null" or report["screenshot"]=="MISSING":
            raise ValueError(f"Invalid native report {mode}")
        with Image.open(base) as image:
            if image.size!=(1280,720):raise ValueError(f"Unexpected native capture size {base}")
            image.convert("RGB").save(media/f"citadel-monument-{mode}.webp",quality=90,method=6)
        report["screenshot"]=f"citadel-monument-{mode}.webp";reports.append(report);images[mode]=base
    grid([[("Concept · alvo de direção",ROOT/"docs/reference/citadel-concept.png"),
           ("Unity · antes desta passagem",media/"citadel-hero-reference.webp"),
           ("Unity · nova composição (mesma câmera)",images["reference"])],
          [("Unity · aproximação dos guardiões",images["composition"]),
           ("Unity · detalhe de piso",images["ground-detail"]),
           ("Unity · massa e arquitetura da borda",images["edge"])]],
         media/"citadel-monument-comparison.webp")
    grid([[("Unity · arena inteira",images["overview"]),
           ("Unity · dano real de terreno/cobertura",images["destruction"]),("Unity · inscrição geométrica",images["edge-glyph"])]],
         media/"citadel-monument-physics.webp",w=640,h=360)
    assets=args.assets
    asset_rows=[[("Blender · observatório",assets/"hero_observatory.png"),
                 ("Blender · contraforte",assets/"hero_buttress.png"),
                 ("Blender · cajado",assets/"hero_staff_fp-final.png")],
                [("Blender · guardião astral",assets/"hero_guardian_astrolabe-final.png"),
                 ("Blender · guardião do cristal",assets/"hero_guardian_crystal-final.png"),
                 ("Blender · escarpa e inscrição",assets/"citadel_cliff_glyph-final.png")]]
    if all(path.is_file() for row in asset_rows for _,path in row):
        grid(asset_rows,media/"citadel-monument-assets.webp",w=380,h=380)
    (media/"citadel-monument-report.json").write_text(json.dumps({"native":True,"review_modes":reports},indent=2,ensure_ascii=False)+"\n")
    print("CITADEL REVIEW PASS:",", ".join(MODES),flush=True)
if __name__=="__main__":main()
