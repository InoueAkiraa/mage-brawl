#!/usr/bin/env python3
"""Fetch biome references from the official Poly Haven CC0 API with hash checks.
Raw large files stay in the ignored art-review cache; derived, optimized assets are committed."""
from fetch_environment_library import CACHE, metad, obtain
from pathlib import Path
import json, time
MODELS=("island_tree_01","island_tree_02","grass_medium_01","grass_medium_02","tree_stump_02","dead_tree_trunk_02")
SKIES={"sky_day":"kloofendal_38d_partly_cloudy_puresky","sky_forest":"mossy_forest","sky_night":"qwantani_moonrise_puresky","sky_storm":"wasteland_clouds_puresky"}
def main():
    rows=[]
    for asset in MODELS+tuple(SKIES.values()):
        folder=CACHE/"biomes"/asset
        meta=metad("https://api.polyhaven.com/info/"+asset)
        data=metad("https://api.polyhaven.com/files/"+asset)
        if asset in MODELS:
            node=data["gltf"]["1k"]["gltf"]
            files=[obtain(node,folder,Path(node["url"].split("/")[-1]))]
            for rel,item in node.get("include",{}).items():
                safe=Path(rel)
                if safe.is_absolute() or ".." in safe.parts:raise ValueError("unsafe archive path")
                files.append(obtain(item,folder,safe))
        else:
            node=data["tonemapped"]
            files=[obtain(node,folder,Path(asset+".jpg"))]
        rows.append({"asset":asset,"source":"https://polyhaven.com/a/"+asset,"authors":meta.get("authors",{}),"license":"CC0-1.0","files":files})
        print("BIOME CC0 PASS",asset,round(sum(x["bytes"] for x in files)/1024**2,2),"MiB",flush=True)
        time.sleep(.15)
    (CACHE/"biomes"/"source-lock.json").write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":main()
