#!/usr/bin/env python3
"""Verified CC0 source cache for the next glacier, volcanic and dungeon art pass.
These raw materials are not imported into Unity until adapted and round-trip validated."""
from fetch_environment_library import CACHE, metad, obtain
from pathlib import Path
import json
MODELS=("namaqualand_cliff_01","rock_face_01","rock_09","moon_rock_01")
TEXTURES=("snow_02","snow_03","volcanic_rock_tiles","volcanic_herringbone_01","medieval_blocks_06","castle_brick_broken_06","slate_floor_03","rock_wall_02")
def main():
    out=CACHE/"extreme-biomes";out.mkdir(parents=True,exist_ok=True);rows=[]
    for kind,assets in (("model",MODELS),("texture",TEXTURES)):
        for asset in assets:
            meta=metad("https://api.polyhaven.com/info/"+asset)
            data=metad("https://api.polyhaven.com/files/"+asset);folder=out/asset;files=[]
            if kind=="model":
                node=data["gltf"]["1k"]["gltf"]
                files.append(obtain(node,folder,Path(node["url"].split("/")[-1])))
                for rel,entry in node.get("include",{}).items():
                    safe=Path(rel)
                    if safe.is_absolute() or ".." in safe.parts:raise ValueError("unsafe relative asset path")
                    files.append(obtain(entry,folder,safe))
            else:
                for key in ("Diffuse","nor_gl","Rough"):
                    node=data[key]["1k"]["jpg"];files.append(obtain(node,folder,Path(node["url"].split("/")[-1])))
            rows.append({"asset":asset,"kind":kind,"source":"https://polyhaven.com/a/"+asset,"license":"CC0-1.0","authors":meta.get("authors",{}),"files":files})
            (out/"source-lock.json").write_text(json.dumps(rows,indent=2)+"\n")
            print("EXTREME CC0 PASS",asset,round(sum(f["bytes"] for f in files)/1024**2,2),"MiB",flush=True)
if __name__=="__main__":main()
