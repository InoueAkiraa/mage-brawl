#!/usr/bin/env python3
"""Download a narrow CC0 material kit from Poly Haven, verifying official hashes.
The small 1k source JPEGs are versioned so Unity prepare is fully offline.
"""
from fetch_environment_library import metad, obtain, ROOT
from pathlib import Path
import json
ASSETS=("forest_ground_04","forest_ground_06","leaves_forest_ground","bark_brown_02")
MAPS={"Diffuse":"albedo","nor_gl":"normal","Rough":"roughness","AO":"occlusion"}
ROOT_OUT=ROOT/"tools/unity_pipeline/third_party/forest-surfaces"
def main():
    rows=[]
    for name in ASSETS:
        files=metad("https://api.polyhaven.com/files/"+name)
        info=metad("https://api.polyhaven.com/info/"+name);out=ROOT_OUT/name
        rows.append({"asset":name,"source":"https://polyhaven.com/a/"+name,
            "license":"CC0-1.0","license_url":"https://polyhaven.com/license",
            "authors":info.get("authors",{}),"files":[obtain(files[key]["1k"]["jpg"],out,Path(label+".jpg"))
                                                     for key,label in MAPS.items()]})
        print("FOREST SURFACE CC0 PASS",name,flush=True)
    (ROOT_OUT/"source-lock.json").write_text(json.dumps(rows,indent=2)+"\n")
if __name__=="__main__":main()
