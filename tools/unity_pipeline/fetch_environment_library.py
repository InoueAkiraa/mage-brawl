#!/usr/bin/env python3
"""Fetch selected CC0 environment sources for Brawl Arcano. Manual tool, no paid service.
Cache is ignored; optimized and material-adapted deliverables are versioned separately.
Downloads use the official asset API's declared User-Agent and verified MD5.
"""
import argparse, hashlib, json, urllib.request, time
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
CACHE=ROOT/"art-review/asset-library"
UA="BrawlArcanoEnvironmentLibrary/1.0 (indie game environment asset downloader)"
MODELS=("gothic_statue","rock_moss_set_01","rock_moss_set_02","root_cluster_01","root_cluster_02","rock_face_02","stone_01","fern_02","coastal_cliff_02","planter_pot_clay")
TEXTURES=("mossy_stone_wall","medieval_wall_02","mossy_rock")
def fetch(url):
    request=urllib.request.Request(url,headers={"User-Agent":UA})
    with urllib.request.urlopen(request,timeout=90) as r:return r.read()
def metad(url):
    return json.loads(fetch(url))
def obtain(node, dest, relative):
    url=node["url"];m=node["md5"];p=dest/relative;p.parent.mkdir(parents=True,exist_ok=True)
    if not p.is_file() or hashlib.md5(p.read_bytes()).hexdigest()!=m:
        data=fetch(url)
        if len(data)!=node["size"] or hashlib.md5(data).hexdigest()!=m:raise ValueError("checksum mismatch "+url)
        p.write_bytes(data)
    data=p.read_bytes()
    return {"file":str(relative),"url":url,"bytes":len(data),"md5":m,"sha256":hashlib.sha256(data).hexdigest()}
def main():
    p=argparse.ArgumentParser();p.add_argument("--models",nargs="*",default=MODELS);p.add_argument("--textures",nargs="*",default=TEXTURES);a=p.parse_args()
    CACHE.mkdir(parents=True,exist_ok=True)
    rows=[]
    for kind,ids in (("model",a.models),("texture",a.textures)):
        for asset in ids:
            try:
                metadata=metad("https://api.polyhaven.com/info/"+asset)
                data=metad("https://api.polyhaven.com/files/"+asset)
                folder=CACHE/"polyhaven"/asset
                if kind=="model":
                    node=data["gltf"]["1k"]["gltf"]
                    files=[obtain(node,folder,Path(node["url"].split("/")[-1]))]
                    for rel,item in node.get("include",{}).items():
                        safe=Path(rel)
                        if safe.is_absolute() or ".." in safe.parts:raise ValueError("unsafe archive path")
                        files.append(obtain(item,folder,safe))
                else:
                    files=[]
                    for k in ("Diffuse","nor_gl","Rough"):
                        n=data[k]["1k"]["jpg"]
                        files.append(obtain(n,folder,Path(n["url"].split("/")[-1])))
                rows.append({"asset":asset,"kind":kind,"source":"https://polyhaven.com/a/"+asset,"authors":metadata.get("authors",{}),"license":"CC0-1.0","files":files})
                print("PH PASS",asset,len(files),round(sum(f["bytes"] for f in files)/1024**2,2),"MiB",flush=True)
            except Exception as e:print("PH SKIP",asset,str(e),flush=True)
            time.sleep(.15)
    (CACHE/"polyhaven-source-lock.json").write_text(json.dumps(rows,indent=2)+"\n")
    if not rows:raise SystemExit(1)
if __name__=="__main__":main()
