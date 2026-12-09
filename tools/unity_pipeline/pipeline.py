#!/usr/bin/env python3
"""AI-first pipeline, no network or paid services required after editor activation."""
import argparse, hashlib, json, os, platform, shutil, subprocess, sys, tempfile, socket, time, signal
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
UNITY=ROOT/"unity"
GENERATED=UNITY/"Assets/BrawlArcano/Generated"
REVIEW=ROOT/"art-review/unity-migration"
def sha(p):
    h=hashlib.sha256()
    with p.open("rb") as f:
        for chunk in iter(lambda:f.read(1024*1024),b""):h.update(chunk)
    return h.hexdigest()
def ensure_lock_sha(path, expected, label="Source"):
    """Accept Windows Git autocrlf checkouts of locked text files by restoring LF bytes."""
    actual=sha(path)
    if actual==expected:return actual
    data=path.read_bytes()
    if b"\r\n" in data:
        fixed=data.replace(b"\r\n",b"\n")
        if hashlib.sha256(fixed).hexdigest()==expected:
            path.write_bytes(fixed)
            return expected
    raise ValueError(f"{label} hash mismatch: {path}")
def checkrun(args, **kw):
    print("+",subprocess.list2cmdline([str(x) for x in args]),flush=True)
    try:
        subprocess.run([str(x) for x in args],check=True,**kw)
    except subprocess.CalledProcessError:
        out=kw.get("stdout")
        log_path=None
        if hasattr(out,"name"):log_path=Path(out.name)
        elif isinstance(kw.get("stderr"),Path):log_path=kw["stderr"]
        if log_path and log_path.is_file():
            text=log_path.read_text(encoding="utf-8",errors="replace")
            tail="\n".join(text.splitlines()[-80:])
            print(f"--- log tail: {log_path} ---\n{tail}\n--- end log ---",flush=True)
        raise
def read(p):return json.loads(p.read_text(encoding="utf-8"))
def write(p,d):
    p.parent.mkdir(parents=True,exist_ok=True);p.write_text(json.dumps(d,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
def unity_path():
    env=os.environ.get("UNITY_EDITOR")
    if env:
        p=Path(env).expanduser()
        if p.is_file(): return str(p)
        raise SystemExit("UNITY_EDITOR aponta para um arquivo inexistente: "+env)
    version=(UNITY/"ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split(": ")[1]
    candidates=[shutil.which("Unity"),
        f"/opt/unity/editors/{version}/Editor/Unity",f"/opt/Unity/Hub/Editor/{version}/Editor/Unity",
        # Linux Hub installs often place the binary next to Data/ (no nested Editor/).
        f"/opt/Unity/Hub/Editor/{version}/Unity",
        str(Path.home()/f"Unity/Hub/Editor/{version}/Editor/Unity"),
        str(Path.home()/f"Unity/Hub/Editor/{version}/Unity"),
        f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/MacOS/Unity",
        str(Path(os.environ.get("ProgramFiles","C:/Program Files"))/f"Unity/Hub/Editor/{version}/Editor/Unity.exe")]
    return next((p for p in candidates if p and Path(p).is_file()),None)
def blender_path():
    path=os.environ.get("BLENDER") or shutil.which("blender")
    if path:return path
    candidates=[Path("/Applications/Blender.app/Contents/MacOS/Blender"),Path("C:/Program Files/Blender Foundation/Blender 4.3/blender.exe")]
    return next((str(p) for p in candidates if p.is_file()),None)
def preflight():
    d={"os":platform.platform(),"python":platform.python_version(),"unity_editor":unity_path(),
        "blender":blender_path(),"gpu_tool":shutil.which("nvidia-smi"),
        "dotnet":shutil.which("dotnet") or (str(Path.home()/".local/dotnet/dotnet") if (Path.home()/".local/dotnet/dotnet").exists() else None),
        "unity_cli":shutil.which("unity") or (str(Path.home()/".local/bin/unity") if (Path.home()/".local/bin/unity").is_file() else None),
        "unity_hub":shutil.which("unityhub") or (str(Path.home()/".local/bin/unityhub") if (Path.home()/".local/bin/unityhub").is_file() else None),
        "display":bool(os.environ.get("DISPLAY")),"disk_free_gib":round(shutil.disk_usage(ROOT).free/2**30,1)}
    print(json.dumps(d,indent=2));return d
def prepare_volcano(stage,records):
    """Shared deterministic recipe for the full and scoped asset pipeline."""
    blender=blender_path()
    if not blender:raise SystemExit("Blender is required.")
    REVIEW.mkdir(parents=True,exist_ok=True)
    (stage/"Models").mkdir(parents=True,exist_ok=True);(stage/"Textures").mkdir(parents=True,exist_ok=True)
    base=ROOT/read(ROOT/"docs/asset_manifest.json")["asset_root"]
    glacier_lib=ROOT/"tools/unity_pipeline/third_party/extreme-biomes/Textures"
    scripts=[ROOT/"tools/unity_pipeline"/name for name in ("volcano_production.py","volcano_material.py","volcanic_cliff.py")]
    initial={p:sha(p) for p in scripts}
    volcano=ROOT/"tools/unity_pipeline/volcano_production.py"
    checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",volcano,"--",stage/"Models",REVIEW/"volcano-production.json"],stdout=(REVIEW/"volcano-production.log").open("w"),stderr=subprocess.STDOUT)
    for row in read(REVIEW/"volcano-production.json"):
        dst="Models/"+row["output"]
        records.append({"source":volcano.relative_to(ROOT).as_posix(),"source_sha256":sha(volcano),
            "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
            "origin":"Reference-led basalt temple, eroded volcanic masses and closed fissured escarpments; Blender roundtrip",
            "concept_sha256":sha(ROOT/"docs/reference/six-arena-mood-sheet.png"),**{k:v for k,v in row.items() if k!="output"}})
    volcano_material=ROOT/"tools/unity_pipeline/volcano_material.py"
    checkrun([sys.executable,volcano_material,stage/"Textures"])
    volcano_sources=[glacier_lib/(key+".png") for key in ("volcanic_paving_albedo","volcanic_paving_normal","volcanic_paving_occlusion","extreme_face_albedo","extreme_face_normal","extreme_crust_albedo","sky_extreme_volcano")]
    for key in ("volcanic_weathered_albedo","volcanic_weathered_normal","volcanic_weathered_metallicsmooth","volcanic_weathered_occlusion","volcanic_flow_field","sky_volcanic_caldera"):
        dst="Textures/"+key+".png"
        records.append({"source":volcano_material.relative_to(ROOT).as_posix(),"source_sha256":sha(volcano_material),
            "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
            "origin":"Original graded basalt, periodic flow field and ash panorama using audited CC0 maps and the original project's authored clouds",
            "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in volcano_sources+([base/"textures/sky_citadel.png"] if key=="sky_volcanic_caldera" else [])]})
    cliff_dir=ROOT/"tools/unity_pipeline/third_party/volcanic-cliff"
    cliff_lock=read(cliff_dir/"source-lock.json")[0]
    cliff_sources=[]
    for f in cliff_lock["files"]:
        path=cliff_dir/cliff_lock["asset"]/f["file"]
        ensure_lock_sha(path,f["sha256"],"Volcanic cliff source")
        cliff_sources.append({"source":path.relative_to(ROOT).as_posix(),"sha256":f["sha256"]})
    cliff_script=ROOT/"tools/unity_pipeline/volcanic_cliff.py"
    checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",cliff_script,"--",cliff_dir/cliff_lock["asset"],stage,REVIEW/"volcanic-cliff.json"],stdout=(REVIEW/"volcanic-cliff.log").open("w"),stderr=subprocess.STDOUT)
    for row in read(REVIEW/"volcanic-cliff.json"):
        dst=row["file"]
        records.append({"source":cliff_script.relative_to(ROOT).as_posix(),"source_sha256":sha(cliff_script),
            "output":dst,"output_sha256":sha(stage/dst),"license":"CC0-1.0",
            "origin":"Poly Haven Coastal Cliff 01, Blender cut and decimated atlas-preserving mesh",
            "upstream_url":cliff_lock["source"],"original_project_dependencies":cliff_sources,
            **{k:v for k,v in row.items() if k not in ("source","file","sha256","license")}})
    for suffix in ("albedo","normal","metallicsmooth","occlusion"):
        dst="Textures/volcanic_cliffscan_"+suffix+".png"
        records.append({"source":volcano_material.relative_to(ROOT).as_posix(),"source_sha256":sha(volcano_material),
            "output":dst,"output_sha256":sha(stage/dst),"license":"CC0-1.0",
            "origin":"Poly Haven Cliff 01 preserved atlas graded to volcanic basalt",
            "upstream_url":cliff_lock["source"],"original_project_dependencies":cliff_sources})
    if any(sha(p)!=value for p,value in initial.items()):
        raise RuntimeError("Volcanic sources changed during generation; rerun prepare.")
def refresh_volcano():
    """Fast, isolated rebuild of an already prepared volcano asset group.
    Never remove/add a catalog entry here; use full prepare for membership changes."""
    catalog=GENERATED/"asset_catalog.json"
    if not catalog.is_file():raise SystemExit("Run full prepare before refresh_volcano.")
    data=read(catalog);rows=data["assets"];updated=[]
    with tempfile.TemporaryDirectory(prefix="volcano-assets-") as tmp:
        stage=Path(tmp);prepare_volcano(stage,updated)
        lookup={r["output"]:r for r in updated}
        scripts={r["source"] for r in updated}
        prior={r["output"] for r in rows if r["source"] in scripts}
        if len(lookup)!=len(updated) or prior!=set(lookup):
            raise RuntimeError("Volcano catalog membership changed; use full prepare.")
        for r in updated:
            src=stage/r["output"]
            if sha(src)!=r["output_sha256"]:raise RuntimeError("Invalid scoped output.")
        for r in updated:
            shutil.copy2(stage/r["output"],GENERATED/r["output"])
        data["assets"]=[lookup.get(r["output"],r) for r in rows]
        write(catalog,data)
        write(ROOT/"docs/unity/asset_inventory.json",{"schema_version":1,"assets":[
            {k:v for k,v in r.items() if k!="output_sha256"} for r in data["assets"]]})
    verify()
    print("VOLCANO REFRESH PASS",len(updated),"source-defined outputs")
def prepare_citadel_hero(stage,records):
    blender=blender_path()
    if not blender:raise SystemExit("Blender is required.")
    REVIEW.mkdir(parents=True,exist_ok=True);(stage/"Models").mkdir(parents=True,exist_ok=True)
    helper=ROOT/"tools/art_pipeline/models.py";validator=ROOT/"tools/unity_pipeline/convert_models.py"
    hero=ROOT/"tools/unity_pipeline/hero_observatory.py"
    monuments=ROOT/"tools/unity_pipeline/citadel_monuments.py"
    staged_blocks=ROOT/"tools/unity_pipeline/staged_blocks.py"
    sources=[hero,monuments,helper,validator,staged_blocks]
    before={path:sha(path) for path in sources}
    for script,report,concept,origin,deps in [
        (hero,"hero-observatory","citadel-construction-sheet.png","Original concept-led hero architecture; Blender geometry",[helper,validator]),
        (monuments,"citadel-monuments","citadel-concept.png","Original staged Citadel monuments with authored Block_* ashlar on hero_column; Blender",[helper,validator,hero,ROOT/"tools/unity_pipeline/staged_blocks.py"])]:
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",script,"--",stage/"Models",REVIEW/(report+".json")],stdout=(REVIEW/(report+".log")).open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/(report+".json")):
            dst="Models/"+row["output"]
            records.append({"source":script.relative_to(ROOT).as_posix(),"source_sha256":before[script],
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
                "origin":origin,"concept_sha256":sha(ROOT/"docs/reference"/concept),
                "original_project_dependencies":[{"source":path.relative_to(ROOT).as_posix(),"sha256":before[path]} for path in deps],
                **{k:v for k,v in row.items() if k!="output"}})
    if any(sha(path)!=value for path,value in before.items()):
        raise RuntimeError("Citadel sources changed during generation; rerun prepare.")

def prepare_sky_geometry(stage,records):
    blender=blender_path()
    if not blender:raise SystemExit("Blender is required.")
    REVIEW.mkdir(parents=True,exist_ok=True);(stage/"Models").mkdir(parents=True,exist_ok=True)
    src=ROOT/"tools/unity_pipeline/sky_production.py"
    deps=[ROOT/"tools/art_pipeline/models.py",ROOT/"tools/unity_pipeline/convert_models.py"]
    before={path:sha(path) for path in (src,*deps)}
    report=REVIEW/"sky-production.json"
    checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",src,
              "--",stage/"Models",report],stdout=(REVIEW/"sky-production.log").open("w"),stderr=subprocess.STDOUT)
    for row in read(report):
        dst="Models/"+row["output"]
        records.append({"source":src.relative_to(ROOT).as_posix(),"source_sha256":before[src],
            "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
            "origin":"Original suspension strata, carved arches, mechanisms, ivy and scenic ruined districts, Blender roundtrip",
            "concept_sha256":sha(ROOT/"docs/reference/six-arena-mood-sheet.png"),
            "original_project_dependencies":[{"source":path.relative_to(ROOT).as_posix(),"sha256":before[path]} for path in deps],
            **{k:v for k,v in row.items() if k!="output"}})
    if any(sha(path)!=value for path,value in before.items()):
        raise RuntimeError("Sky geometry sources changed during generation; rerun prepare.")

def refresh_existing_geometry(recipe,label,command):
    """Scoped generation must retain the catalog identity and provenance."""
    catalog=GENERATED/"asset_catalog.json"
    if not catalog.is_file():raise SystemExit("Run full prepare before "+command+".")
    data=read(catalog);rows=data["assets"];updated=[]
    with tempfile.TemporaryDirectory(prefix=command+"-") as tmp:
        stage=Path(tmp);recipe(stage,updated)
        lookup={r["output"]:r for r in updated};scripts={r["source"] for r in updated}
        prior={r["output"] for r in rows if r["source"] in scripts}
        if len(lookup)!=len(updated) or not updated or prior!=set(lookup):
            raise RuntimeError(label+" catalog membership changed; use full prepare.")
        for r in updated:
            if sha(stage/r["output"])!=r["output_sha256"]:raise RuntimeError("Invalid scoped "+label+" output.")
        for r in updated:
            shutil.copy2(stage/r["output"],GENERATED/r["output"])
        data["assets"]=[lookup.get(r["output"],r) for r in rows]
        write(catalog,data)
        write(ROOT/"docs/unity/asset_inventory.json",{"schema_version":1,"assets":[
            {k:v for k,v in r.items() if k!="output_sha256"} for r in data["assets"]]})
    verify()
    print(label.upper()+" REFRESH PASS",len(updated),"source-defined outputs")

def refresh_citadel_hero():
    refresh_existing_geometry(prepare_citadel_hero,"Citadel hero","refresh_citadel_hero")

def prepare_citadel_architecture(stage,records):
    """Regenerate gate/wing wall FBX with authored Block_* ashlar children."""
    blender=blender_path()
    if not blender:raise SystemExit("Blender is required.")
    REVIEW.mkdir(parents=True,exist_ok=True);(stage/"Models").mkdir(parents=True,exist_ok=True)
    architecture=ROOT/"tools/unity_pipeline/citadel_architecture.py"
    helper=ROOT/"tools/art_pipeline/models.py"
    staged=ROOT/"tools/unity_pipeline/staged_blocks.py"
    validator=ROOT/"tools/unity_pipeline/convert_models.py"
    sources=[architecture,helper,staged,validator]
    before={path:sha(path) for path in sources}
    checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",architecture,"--",stage/"Models",REVIEW/"citadel_architecture.json"],stdout=(REVIEW/"citadel-architecture.log").open("w"),stderr=subprocess.STDOUT)
    for row in read(REVIEW/"citadel_architecture.json"):
        dst="Models/"+row["output"]
        records.append({"source":architecture.relative_to(ROOT).as_posix(),"source_sha256":before[architecture],
            "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
            "origin":"Original Blender procedural architecture with authored Block_* ashlar; citadel-construction-sheet.png",
            "concept_sha256":sha(ROOT/"docs/reference/citadel-construction-sheet.png"),
            "original_project_dependencies":[{"source":path.relative_to(ROOT).as_posix(),"sha256":before[path]} for path in (helper,staged,validator)],
            **{k:v for k,v in row.items() if k!="output"}})
    if any(sha(path)!=value for path,value in before.items()):
        raise RuntimeError("Citadel architecture sources changed during generation; rerun prepare.")

def refresh_citadel_architecture():
    refresh_existing_geometry(prepare_citadel_architecture,"Citadel architecture","refresh_citadel_architecture")

def refresh_sky_geometry():
    refresh_existing_geometry(prepare_sky_geometry,"Sky geometry","refresh_sky_geometry")

def prepare():
    from PIL import Image,ImageOps
    blender=blender_path()
    if not blender: raise SystemExit("Instale Blender 4.3+ gratuito e defina BLENDER.")
    REVIEW.mkdir(parents=True,exist_ok=True)
    previous=GENERATED/"asset_catalog.json"
    prior_outputs={e["output"] for e in read(previous)["assets"]} if previous.is_file() else set()
    records=[]
    def add(src,dst,license,origin,expected=None,convert=None):
        src=ROOT/src if not Path(src).is_absolute() else Path(src)
        if not src.is_file():raise FileNotFoundError(src)
        actual=sha(src)
        if expected and actual!=expected:
            actual=ensure_lock_sha(src,expected)
        p=stage/dst;p.parent.mkdir(parents=True,exist_ok=True)
        if convert:convert(src,p)
        else:shutil.copy2(src,p)
        records.append({"source":src.relative_to(ROOT).as_posix(),"source_sha256":actual,"output":dst,
            "output_sha256":sha(p),"license":license,"origin":origin})
    def png(src,dst):
        with Image.open(src) as image:image.convert("RGBA").save(dst)
    with tempfile.TemporaryDirectory(prefix="unity-assets-") as tmp:
        stage=Path(tmp)
        manifest=read(ROOT/"docs/asset_manifest.json")
        base=ROOT/manifest["asset_root"]
        source_models=stage/"_source_models";source_models.mkdir()
        model_records={}
        for a in manifest["assets"]:
            src=base/a["path"]
            if sha(src)!=a["sha256"]:ensure_lock_sha(src,a["sha256"])
            if src.suffix==".glb":
                shutil.copy2(src,source_models/src.name);model_records[src.stem]=a
            elif a["path"].startswith("textures/"):
                add(src,"Textures/"+src.name,a["license"],a["origin"],a["sha256"])
                if src.stem.endswith("_roughness"):
                    def metallic(infile,outfile):
                        with Image.open(infile) as img:
                            r=img.convert("L"); sm=ImageOps.invert(r)
                            m=Image.new("L",r.size,166 if infile.stem.startswith("bronze") else 0)
                            b=Image.new("L",r.size,0)
                            Image.merge("RGBA",(m,b,b,sm)).save(outfile)
                    add(src,"Textures/"+src.stem.replace("_roughness","_metallicsmooth")+".png",a["license"],"Derived URP metallic/smoothness from original roughness",a["sha256"],metallic)
            elif a["path"].startswith("audio/"):
                add(src,"Audio/"+src.name,a["license"],a["origin"],a["sha256"])
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",ROOT/"tools/unity_pipeline/convert_models.py","--",source_models,stage/"Models",REVIEW/"model_roundtrip.json"],stdout=(REVIEW/"blender-conversion.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"model_roundtrip.json"):
            a=model_records[Path(row["source"]).stem];src=base/a["path"];dst="Models/"+row["output"]
            records.append({"source":src.relative_to(ROOT).as_posix(),"source_sha256":sha(src),"output":dst,"output_sha256":sha(stage/dst),
                "license":a["license"],"origin":"Blender GLB -> FBX; original Unity asset",**{k:v for k,v in row.items() if k not in ("source","output")}})
        fracture=ROOT/"tools/unity_pipeline/fracture_models.py"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",fracture,"--",source_models,stage/"Models",REVIEW/"fracture_roundtrip.json"],stdout=(REVIEW/"fracture-conversion.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"fracture_roundtrip.json"):
            a=model_records[Path(row["source"]).stem];src=base/a["path"];dst="Models/"+row["output"]
            records.append({"source":src.relative_to(ROOT).as_posix(),"source_sha256":sha(src),"output":dst,"output_sha256":sha(stage/dst),
                "license":a["license"],"origin":"Blender masonry fracture groups, original Unity asset","generator_sha256":sha(fracture),**{k:v for k,v in row.items() if k not in ("source","output")}})
        shutil.rmtree(source_models)
        marker_source=ROOT/"tools/unity_pipeline/procedural_marker.py"
        marker_folder=REVIEW/"procedural"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",marker_source,"--",marker_folder],stdout=(REVIEW/"procedural.log").open("w"),stderr=subprocess.STDOUT)
        marker=marker_folder/"spawn_marker.fbx"
        shutil.copy2(marker,stage/"Models/spawn_marker.fbx")
        records.append({"source":marker_source.relative_to(ROOT).as_posix(),"source_sha256":sha(marker_source),
            "output":"Models/spawn_marker.fbx","output_sha256":sha(marker),
            "origin":"Original parameterized Blender Python compass inlay","generator_version":1,**read(marker_folder/"spawn_marker.json")})
        prepare_citadel_architecture(stage,records)
        # Hero model, crown and monuments: same recipe as scoped refresh.
        prepare_citadel_hero(stage,records)
        staff=ROOT/"tools/unity_pipeline/staff_production.py"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",staff,"--",stage/"Models",REVIEW/"staff-production.json"],stdout=(REVIEW/"staff-production.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"staff-production.json"):
            dst="Models/"+row["output"]
            records.append({"source":staff.relative_to(ROOT).as_posix(),"source_sha256":sha(staff),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
                "origin":"Original keeper's sceptre, forged blades, articulated grip, pendant and floating crystal; Blender FBX roundtrip",
                "concept_sha256":sha(ROOT/"docs/reference/mineral-familiar-concept.png"),
                "original_project_dependencies":[{"source":p.relative_to(ROOT).as_posix(),"sha256":sha(p)} for p in [ROOT/"tools/art_pipeline/models.py"]],
                **{k:v for k,v in row.items() if k!="output"}})
        staff_material=ROOT/"tools/unity_pipeline/staff_surface_material.py"
        checkrun([sys.executable,staff_material,stage/"Textures"])
        from staff_surface_material import SETS as STAFF_SURFACES,inputs as staff_inputs
        for key in STAFF_SURFACES:
            for suffix in ("albedo","normal","metallicsmooth","occlusion"):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":staff_material.relative_to(ROOT).as_posix(),"source_sha256":sha(staff_material),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                    "origin":"Official CC0 dark wood and metal plate scans, artist-graded bronze/gold/patina and real PBR properties",
                    "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in staff_inputs(key)]})
        extremes=ROOT/"tools/unity_pipeline/extreme_hero_models.py"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",extremes,"--",stage/"Models",REVIEW/"extreme-heroes.json"],stdout=(REVIEW/"extreme-heroes.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"extreme-heroes.json"):
            dst="Models/"+row["output"]
            records.append({"source":extremes.relative_to(ROOT).as_posix(),"source_sha256":sha(extremes),"output":dst,"output_sha256":sha(stage/dst),
                "license":"LicenseRef-Original-Project","origin":"Original concept-led glacial, volcanic and sanctuary architecture; Blender geometry",
                "concept_sha256":sha(ROOT/"docs/reference/six-arena-mood-sheet.png"),**{k:v for k,v in row.items() if k!="output"}})
        glacier=ROOT/"tools/unity_pipeline/glacier_production.py"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",glacier,"--",stage/"Models",REVIEW/"glacier-production.json"],stdout=(REVIEW/"glacier-production.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"glacier-production.json"):
            dst="Models/"+row["output"]
            records.append({"source":glacier.relative_to(ROOT).as_posix(),"source_sha256":sha(glacier),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
                "origin":"Original glacial masonry, closed ice escarpments, and erosion-shaped massifs; Blender roundtrip",
                "concept_sha256":sha(ROOT/"docs/reference/six-arena-mood-sheet.png"),**{k:v for k,v in row.items() if k!="output"}})
        alpine_material=ROOT/"tools/unity_pipeline/glacier_alpine_material.py"
        dem_fields=REVIEW/"glacier-alpine-fields.json"
        checkrun([sys.executable,alpine_material,stage/"Textures",dem_fields])
        from glacier_alpine_material import SETS as ALPINE_SURFACES, inputs as alpine_inputs, dem_inputs as alpine_dem
        for key in ALPINE_SURFACES:
            for suffix in ("albedo","normal","metallicsmooth","occlusion"):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":alpine_material.relative_to(ROOT).as_posix(),"source_sha256":sha(alpine_material),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                    "origin":"Graded official Poly Haven snow/rock and ambientCG ice scans, packed AO and roughness",
                    "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in alpine_inputs(key)]})
        alpine_models=ROOT/"tools/unity_pipeline/glacier_alpine_models.py"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",alpine_models,"--",stage/"Models",REVIEW/"glacier-alpine-models.json",dem_fields],stdout=(REVIEW/"glacier-alpine-models.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"glacier-alpine-models.json"):
            dst="Models/"+row["output"];region=row.get("region")
            deps=[ROOT/"tools/art_pipeline/models.py"]
            if region:deps.extend([alpine_material,*alpine_dem(region)])
            records.append({"source":alpine_models.relative_to(ROOT).as_posix(),"source_sha256":sha(alpine_models),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with public-domain SRTM input" if region else "LicenseRef-Original-Project",
                "origin":"Actual USGS SRTM elevation from Mapzen Terrain Tiles; normalized alpine DEM, sculpted snow vertex mask" if region else "Authorial closed glacier headwalls and hanging icicle curtains",
                "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in deps],
                **{k:v for k,v in row.items() if k!="output"}})
        glacier_material=ROOT/"tools/unity_pipeline/glacier_material.py"
        checkrun([sys.executable,glacier_material,stage/"Textures"])
        glacier_lib=ROOT/"tools/unity_pipeline/third_party/extreme-biomes/Textures"
        dependencies=[glacier_lib/(key+".png") for key in ("glacier_strata_albedo","glacier_snow_albedo","glacier_strata_normal","glacier_snow_normal","glacier_strata_occlusion")]
        for suffix in ("albedo","normal","metallicsmooth","occlusion"):
            dst="Textures/glacier_frosted_paving_"+suffix+".png"
            records.append({"source":glacier_material.relative_to(ROOT).as_posix(),"source_sha256":sha(glacier_material),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                "origin":"Procedural frost and fissures on the existing audited Poly Haven CC0 glacial stone/snow",
                "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in dependencies]})
        prepare_volcano(stage,records)
        forest=ROOT/"tools/unity_pipeline/forest_production.py"
        woodland_library=ROOT/"tools/unity_pipeline/third_party/biome-library/Models"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",forest,"--",stage/"Models",REVIEW/"forest-production.json",woodland_library],stdout=(REVIEW/"forest-production.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"forest-production.json"):
            dst="Models/"+row["output"]
            f=woodland_library/row["library_input"] if row.get("library_input") else None
            inputs=[f] if f else []
            records.append({"source":forest.relative_to(ROOT).as_posix(),"source_sha256":sha(forest),
                "output":dst,"output_sha256":sha(stage/dst),"license":"CC0-1.0" if f else "LicenseRef-Original-Project",
                "origin":("Poly Haven CC0 source tree; preserved trunk, stage hierarchy, UV and sampled foliage; detail reduction and grouped grove" if f else "Original gnarled oak, sculpted leaves and ruined woodland temple; Blender roundtrip"),
                "original_project_dependencies":[{"source":x.relative_to(ROOT).as_posix(),"sha256":sha(x)} for x in inputs],
                "concept_sha256":sha(ROOT/"docs/reference/six-arena-mood-sheet.png"),**{k:v for k,v in row.items() if k!="output"}})
        forest_material=ROOT/"tools/unity_pipeline/forest_material.py"
        checkrun([sys.executable,forest_material,stage/"Textures"])
        envtex=ROOT/"tools/unity_pipeline/third_party/environment-library/Textures"
        forest_sources=[envtex/(key+".png") for key in ("library_rocksurface_albedo","library_mosswall_albedo","library_rocksurface_normal","library_rocksurface_occlusion")]+[base/"textures"/("moss_"+key+".png") for key in ("albedo","normal")]
        for key in ("forest_weathered_paving","forest_leaf_litter","forest_leaf_vein"):
            for suffix in (("albedo","occlusion") if key=="forest_leaf_vein" else ("albedo","normal","metallicsmooth","occlusion")):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":forest_material.relative_to(ROOT).as_posix(),"source_sha256":sha(forest_material),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs" if key!="forest_leaf_vein" else "LicenseRef-Original-Project",
                    "origin":"Original weathered woodland PBR, leaf litter and botanical leaf UV maps",
                    "original_project_dependencies":[{"source":x.relative_to(ROOT).as_posix(),"sha256":sha(x)} for x in (forest_sources if key!="forest_leaf_vein" else [])]})
        forest_sky=ROOT/"tools/unity_pipeline/third_party/biome-library/Textures"
        dst="Textures/sky_forest_canopy.png"
        records.append({"source":forest_material.relative_to(ROOT).as_posix(),"source_sha256":sha(forest_material),
            "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
            "origin":"Blue-green woodland sky and golden haze derived from audited CC0 panoramas",
            "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in (forest_sky/"sky_day.png",forest_sky/"sky_forest.png")]})
        forest_surface=ROOT/"tools/unity_pipeline/forest_surface_material.py"
        checkrun([sys.executable,forest_surface,stage/"Textures"])
        sys.path.insert(0,str(forest_surface.parent))
        from forest_surface_material import SOURCES as FOREST_SURFACES,inputs as forest_inputs
        for key in FOREST_SURFACES:
            for suffix in ("albedo","normal","metallicsmooth","occlusion"):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":forest_surface.relative_to(ROOT).as_posix(),"source_sha256":sha(forest_surface),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                    "origin":"Graded Poly Haven CC0 woodland surface, tangent normal/AO and packed roughness; verified source lock",
                    "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in forest_inputs(key)]})
        familiar=ROOT/"tools/unity_pipeline/mineral_familiar.py"
        checkrun([blender,"--background","--factory-startup","--disable-autoexec","--python-exit-code","1","--python",familiar,"--",stage/"Models",REVIEW/"mineral-familiar.json"],stdout=(REVIEW/"mineral-familiar.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"mineral-familiar.json"):
            dst="Models/"+row["output"]
            records.append({"source":familiar.relative_to(ROOT).as_posix(),"source_sha256":sha(familiar),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                "origin":"Adapted CC0 Wizard Creation robe, hat and weights; Wizard Lizard nonhuman head; 22-bone rig and original wide eyes, ornaments; Blender FBX roundtrip",
                "concept_sha256":sha(ROOT/"docs/reference/mineral-familiar-concept.png"),
                "original_project_dependencies":[{"source":p.relative_to(ROOT).as_posix(),"sha256":sha(p)} for p in
                    [ROOT/"tools/art_pipeline/models.py",ROOT/"tools/unity_pipeline/third_party/character-library/source-lock.json",
                     *sorted((ROOT/"tools/unity_pipeline/third_party/character-library/wizard").glob("*")),
                     *sorted((ROOT/"tools/unity_pipeline/third_party/character-library/lizard").glob("*"))]],
                **{k:v for k,v in row.items() if k!="output"}})
        familiar_material=ROOT/"tools/unity_pipeline/familiar_surface_material.py"
        checkrun([sys.executable,familiar_material,stage/"Textures"])
        from familiar_surface_material import SETS as FAMILIAR_SURFACES,inputs as familiar_inputs
        for key in FAMILIAR_SURFACES:
            for suffix in ("albedo","normal","metallicsmooth","occlusion"):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":familiar_material.relative_to(ROOT).as_posix(),"source_sha256":sha(familiar_material),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                    "origin":"Verified CC0 woven wool, leather and mineral PBR surfaces, original pigment and veins",
                    "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in familiar_inputs(key)]})
        prepare_sky_geometry(stage,records)
        sky_material=ROOT/"tools/unity_pipeline/sky_material.py"
        checkrun([sys.executable,sky_material,stage/"Textures"])
        rock_sources=[envtex/(key+".png") for key in ("library_masonry_albedo","library_rocksurface_albedo","library_escarpment_albedo","library_rocksurface_normal","library_escarpment_normal","library_rocksurface_occlusion")]
        for key in ("sky_limestone_albedo","sky_limestone_normal","sky_limestone_metallicsmooth","sky_limestone_occlusion","sky_cloud_flow_field","sky_ruins_clouds"):
            dst="Textures/"+key+".png"
            inputs=rock_sources if key.startswith("sky_limestone") else [forest_sky/"sky_day.png",base/"textures/sky_citadel.png"] if key=="sky_ruins_clouds" else []
            records.append({"source":sky_material.relative_to(ROOT).as_posix(),"source_sha256":sha(sky_material),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs" if inputs else "LicenseRef-Original-Project",
                "origin":"Original limestone PBR, periodic cloud density field and sunlit sky panorama",
                "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in inputs]})
        sky_surface=ROOT/"tools/unity_pipeline/sky_surface_material.py"
        checkrun([sys.executable,sky_surface,stage/"Textures"])
        from sky_surface_material import SETS as SKY_SURFACES,inputs as sky_inputs
        for key in SKY_SURFACES:
            for suffix in ("albedo","normal","metallicsmooth","occlusion"):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":sky_surface.relative_to(ROOT).as_posix(),"source_sha256":sha(sky_surface),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                    "origin":"Graded Poly Haven sandstone material, official source lock and verified hashes",
                    "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in sky_inputs(key)]})
        cloud_volume=ROOT/"tools/unity_pipeline/sky_cloud_volume.py"
        checkrun([sys.executable,cloud_volume,stage/"Textures"])
        dst="Textures/sky_cloud_density_atlas.png"
        records.append({"source":cloud_volume.relative_to(ROOT).as_posix(),"source_sha256":sha(cloud_volume),
            "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
            "origin":"64 cubed periodic cellular and fBm density, four linear channels; 512px atlas converted into native Texture3D by Unity Builder"})
        sanctuary=ROOT/"tools/unity_pipeline/sanctuary_production.py"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",sanctuary,"--",stage/"Models",REVIEW/"sanctuary-production.json"],stdout=(REVIEW/"sanctuary-production.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"sanctuary-production.json"):
            dst="Models/"+row["output"]
            records.append({"source":sanctuary.relative_to(ROOT).as_posix(),"source_sha256":sha(sanctuary),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project",
                "origin":"Original gothic sanctuary, eight elemental obelisks, carved physical brazier and cloister geometry; Blender roundtrip",
                "concept_sha256":sha(ROOT/"docs/reference/six-arena-mood-sheet.png"),**{k:v for k,v in row.items() if k!="output"}})
        sanctuary_material=ROOT/"tools/unity_pipeline/sanctuary_material.py"
        checkrun([sys.executable,sanctuary_material,stage/"Textures"])
        sanctuary_sources=[glacier_lib/(key+".png") for key in ("sanctuary_paving_albedo","sanctuary_ashlar_albedo","extreme_face_albedo","sanctuary_paving_normal","extreme_face_normal","sanctuary_paving_occlusion")]
        for key in ("sanctuary_weathered_albedo","sanctuary_weathered_normal","sanctuary_weathered_metallicsmooth","sanctuary_weathered_occlusion","sanctuary_moon","sky_sanctuary_moonlight",
                    *("sanctuary_"+kind+"_"+suffix for kind in ("flagstone","lichen") for suffix in ("albedo","normal","metallicsmooth","occlusion"))):
            dst="Textures/"+key+".png"
            inputs=sanctuary_sources if key.startswith("sanctuary_weathered") else [glacier_lib/"extreme_crust_albedo.png"] if key=="sanctuary_moon" else [glacier_lib/"sky_extreme_sanctuary.png",base/"textures/sky_citadel.png"]
            if key.startswith(("sanctuary_flagstone","sanctuary_lichen")):
                raw=ROOT/"tools/unity_pipeline/third_party/citadel-surfaces"
                scan_name="rock_boulder_cracked" if key.startswith("sanctuary_flagstone") else "rock_pitted_mossy"
                inputs=[raw/"source-lock.json",*sorted((raw/scan_name).glob("*.jpg")),ROOT/"tools/unity_pipeline/citadel_surface_material.py"]
            records.append({"source":sanctuary_material.relative_to(ROOT).as_posix(),"source_sha256":sha(sanctuary_material),
                "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                "origin":"Original twilight slate PBR, crater lunar texture and moonlit cloud panorama",
                "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in inputs]})
        spell_meshes=ROOT/"tools/unity_pipeline/spell_mesh_assets.py"
        checkrun([blender,"--background","--factory-startup","--python-exit-code","1","--python",spell_meshes,"--",stage/"Models",REVIEW/"spell-meshes.json"],stdout=(REVIEW/"spell-meshes.log").open("w"),stderr=subprocess.STDOUT)
        for row in read(REVIEW/"spell-meshes.json"):
            dst="Models/"+row["output"]
            records.append({"source":spell_meshes.relative_to(ROOT).as_posix(),"source_sha256":sha(spell_meshes),"output":dst,
                "output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project","origin":"Original solid glacial spell mesh; canonical wall envelope",
                **{k:v for k,v in row.items() if k!="output"}})
        # Source-based seamless mineral materials: original art + CC0 scan detail.
        material_script=ROOT/"tools/unity_pipeline/hero_materials.py"
        checkrun([sys.executable,material_script,stage/"Textures"])
        lib=ROOT/"tools/unity_pipeline/third_party/environment-library/Textures"
        for key in ("hero_paving","hero_ashlar"):
            dependencies=[base/"textures/sandstone_albedo.png",base/"textures/slate_albedo.png",
                lib/("library_rocksurface_albedo.png" if key=="hero_paving" else "library_masonry_albedo.png"),
                lib/"library_rocksurface_normal.png"]
            for suffix in ("albedo","normal","metallicsmooth"):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":material_script.relative_to(ROOT).as_posix(),"source_sha256":sha(material_script),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                    "origin":"Generated weathered tileable mineral material, original sandstone/slate and Poly Haven CC0 scan details",
                    "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in dependencies]})
        relief_script=ROOT/"tools/unity_pipeline/citadel_surface_material.py"
        checkrun([sys.executable,relief_script,stage/"Textures"])
        from citadel_surface_material import SETS as CITADEL_RELIEF,inputs as relief_inputs
        for key in CITADEL_RELIEF:
            deps=relief_inputs(key)+[material_script,ROOT/"tools/unity_pipeline/forest_surface_material.py"]
            for suffix in ("albedo","normal","metallicsmooth","occlusion"):
                dst="Textures/"+key+"_"+suffix+".png"
                records.append({"source":relief_script.relative_to(ROOT).as_posix(),"source_sha256":sha(relief_script),
                    "output":dst,"output_sha256":sha(stage/dst),"license":"LicenseRef-Original-Project with CC0 inputs",
                    "origin":"Graded Poly Haven CC0 Citadel scans: real mineral relief, compacted earth and moss",
                    "original_project_dependencies":[{"source":f.relative_to(ROOT).as_posix(),"sha256":sha(f)} for f in deps]})
        # CC0 scanned microdetail, controlled palette: retained source maps with direct provenance.
        cc0=ROOT/"tools/unity_pipeline/third_party/polyhaven-stone-floor"
        def stone_albedo(src,dst):
            from PIL import ImageEnhance,ImageFilter
            # The concept asks for *single large stones*, not a tiny cobblestone grid
            # tiled across a large geometry slab. Keep only a little CC0 wear detail.
            with Image.open(src) as img:
                scan=ImageEnhance.Brightness(ImageEnhance.Color(img.convert("RGB")).enhance(.27)).enhance(1.4)
                with Image.open(stage/"Textures/sandstone_albedo.png") as sand,Image.open(stage/"Textures/slate_albedo.png") as slate:
                    painted=Image.blend(sand.convert("RGB").resize(scan.size),slate.convert("RGB").resize(scan.size),.40)
                painted=ImageEnhance.Brightness(painted).enhance(1.32)
                Image.blend(painted,scan,.16).filter(ImageFilter.SMOOTH).save(dst)
        def stone_normal(src,dst):
            with Image.open(src) as scan,Image.open(stage/"Textures/sandstone_normal.png") as base:
                Image.blend(base.convert("RGB").resize(scan.size),scan.convert("RGB"),.17).save(dst)
        def roughness(src,dst):
            with Image.open(src) as img:
                r=ImageOps.invert(img.convert("L"))
                zero=Image.new("L",r.size,0)
                Image.merge("RGBA",(zero,zero,zero,r)).save(dst)
        for file,out,fn in [
            ("stone_floor_diff_1k.jpg","citadel_paving_albedo.png",stone_albedo),
            ("stone_floor_nor_gl_1k.jpg","citadel_paving_normal.png",stone_normal),
            ("stone_floor_rough_1k.jpg","citadel_paving_metallicsmooth.png",roughness)]:
            add(cc0/file,"Textures/"+out,"CC0-1.0","Poly Haven Stone Floor / Dimitrios Savva; 1K source, painted original texture blend where applicable",convert=fn)
            dependencies={"citadel_paving_albedo.png":["sandstone_albedo.png","slate_albedo.png"],
                "citadel_paving_normal.png":["sandstone_normal.png"]}.get(out,[])
            records[-1]["output_license"]="LicenseRef-Original-Project (with CC0 source)" if dependencies else "CC0-1.0"
            records[-1]["original_project_dependencies"]=[{"source":(base/"textures"/f).relative_to(ROOT).as_posix(),
                "sha256":sha(base/"textures"/f)} for f in dependencies]
        # Optimized CC0 library: reproducible offline from versioned derivative meshes/maps.
        library=ROOT/"tools/unity_pipeline/third_party/environment-library"
        for manifest_name in ("model-manifest.json","texture-manifest.json"):
            for row in read(library/manifest_name):
                f=library/row["file"]
                add(f,row["file"],row["license"],row["provider"]+" | "+row["source"],row["sha256"])
                records[-1].update({k:v for k,v in row.items() if k not in ("file","sha256","source","license")})
                records[-1]["upstream_url"]=row["source"]
                if row.get("original_project_dependency"):
                    records[-1]["original_project_dependencies"]=[row["original_project_dependency"]]
                    records[-1]["output_license"]="LicenseRef-Original-Project with CC0 inputs"
        # Biome scans/vegetation and sky panoramas (derived from verified CC0 sources).
        biome=ROOT/"tools/unity_pipeline/third_party/biome-library"
        for manifest_name in ("model-manifest.json","texture-manifest.json"):
            for row in read(biome/manifest_name):
                add(biome/row["file"],row["file"],row["license"],row["provider"]+" | "+row["source"],row["sha256"])
                records[-1].update({k:v for k,v in row.items() if k not in ("file","sha256","source","license")})
                records[-1]["upstream_url"]=row["source"]
        extreme=ROOT/"tools/unity_pipeline/third_party/extreme-biomes"
        for manifest_name in ("model-manifest.json","texture-manifest.json"):
            for row in read(extreme/manifest_name):
                add(extreme/row["file"],row["file"],row["license"],row["provider"]+" | "+row["source"],row["sha256"])
                records[-1].update({k:v for k,v in row.items() if k not in ("file","sha256","source","license")})
                records[-1]["upstream_url"]=row["source"]
        # Import only known original artwork and OFL fonts, not arbitrary addons or caches.
        for folder,dest in [("spells","SpellArt"),("hud","HudArt"),("grimoire","Grimoire")]:
            for p in sorted((ROOT/"assets/art"/folder).iterdir()):
                if p.suffix.lower() in {".png",".webp"}:
                    add(p,f"{dest}/{p.stem}.png","LicenseRef-Original-Project","Original project artwork",convert=png)
        for p in sorted((ROOT/"assets/fonts").iterdir()):
            if p.suffix.lower() in {".ttf",".txt"}:
                add(p,"Fonts/"+p.name,"OFL-1.1","Original font distribution; see included notice")
        for name in ["logo.png","logo_lite.png","arcane_hover.wav","arcane_confirm.wav","arcane_intro.wav","aura.png"]:
            p=ROOT/"assets/brand"/name
            add(p,"Brand/"+name,"LicenseRef-User-Supplied-MenuKit","User supplied MenuKit; retain rights provenance")
        book=ROOT/"data/spells.json"
        add(book,"Data/spells.json","LicenseRef-Original-Project","Canonical game balance shared with Colyseus")
        for p in sorted((ROOT/"data/arenas").glob("*.json")):
            def arena_json(src,dst):
                d=read(src)
                d["spawns"]=[dict(zip(("x","y","z"),point)) for point in d["spawns"]]
                d.setdefault("friction",1.0)
                write(dst,d)
            add(p,"Data/arenas/"+p.name,"LicenseRef-Original-Project","Converted nested spawn arrays for Unity JsonUtility; all other fields retained",convert=arena_json)
        write(stage/"asset_catalog.json",{"schema_version":1,"assets":records})
        for p in sorted(stage.rglob("*")):
            if p.is_file():
                dest=GENERATED/p.relative_to(stage);dest.parent.mkdir(parents=True,exist_ok=True)
                if not dest.exists() or sha(dest)!=sha(p):shutil.copy2(p,dest)
        # Remove only retired, previously catalog-owned derivatives and
        # their Unity metas, never untracked authored files. The exact old
        # cloud bank names cover workspaces that ran the pre-prune builder.
        retired=prior_outputs-{e["output"] for e in records}
        retired.update("Models/sky_cloud_bank_"+str(i)+".fbx" for i in range(1,5))
        current={e["output"] for e in records}
        for rel in sorted(retired-current):
            safe=Path(rel)
            if safe.is_absolute() or ".." in safe.parts:raise ValueError("Unsafe retired path: "+rel)
            target=GENERATED/safe
            for file in (target,Path(str(target)+".meta")):
                if file.is_file() and file.resolve().is_relative_to(GENERATED.resolve()):file.unlink()
        # A source-only catalog is committed; output hashes are local because exporters can embed timestamps.
        source_catalog=[{k:v for k,v in row.items() if k!="output_sha256"} for row in records]
        write(ROOT/"docs/unity/asset_inventory.json",{"schema_version":1,"assets":source_catalog})
        print(f"Prepared {len(records)} catalogued assets, {len(model_records)} validated FBX models.")
def verify():
    data=read(GENERATED/"asset_catalog.json")
    errors=[]
    for e in data["assets"]:
        for p,key in [(ROOT/e["source"],"source_sha256"),(GENERATED/e["output"],"output_sha256")]:
            if not p.is_file() or sha(p)!=e[key]:errors.append(str(p))
        for dependency in e.get("original_project_dependencies",[]):
            p=ROOT/dependency["source"]
            if not p.is_file() or sha(p)!=dependency["sha256"]:errors.append(str(p))
    if errors:raise SystemExit("Changed/missing assets:\n"+"\n".join(errors))
    from collections import Counter
    print("UNITY PIPELINE PASS",len(data["assets"]),"assets",dict(Counter(e["output"].split("/")[0] for e in data["assets"])))
def editor(command,extra=(),*,test_filter=None,assembly_names=None):
    exe=unity_path()
    if not exe: raise SystemExit("Unity Editor 6000.3.30f1 não está instalado. Ative uma licença Unity elegível no Hub; use UNITY_EDITOR.")
    REVIEW.mkdir(parents=True,exist_ok=True)
    log=REVIEW/(command+".log")
    args=[exe,"-projectPath",UNITY,"-batchmode","-logFile",log]
    if command in ("build","inspect"):
        args+=["-nographics","-quit","-executeMethod","BrawlArcano.EditorTools.ProjectBuilder."+("Build" if command=="build" else "Inspect")]
    elif command in ("editmode","playmode"):
        args+=["-runTests","-testPlatform","EditMode" if command=="editmode" else "PlayMode","-testResults",REVIEW/(command+".xml")]
        if command=="editmode":args+=["-nographics"]
        # PhysX / destruction gates pass filters so Chaos/UI smokes don't fail the A–M proof.
        filt=test_filter or os.environ.get("UNITY_TEST_FILTER")
        asms=assembly_names or os.environ.get("UNITY_TEST_ASSEMBLIES")
        if filt:args+=["-testFilter",filt]
        if asms:args+=["-assemblyNames",asms]
    elif command=="player":
        args+=["-nographics","-quit","-executeMethod","BrawlArcano.EditorTools.ProjectBuilder.BuildPlayer"]
    else:raise ValueError(command)
    print("+",subprocess.list2cmdline([str(x) for x in [*args,*extra]]),flush=True)
    result=subprocess.run([str(x) for x in [*args,*extra]])
    if result.returncode!=0:
        summary=log.read_text(encoding="utf-8",errors="replace") if log.exists() else ""
        if "No valid Unity Editor license found" in summary:
            raise SystemExit("BLOCKED: Unity instalado, sem licença ativada. Faça login/ative uma licença elegível no Unity Hub. Log: "+str(log))
        raise SystemExit(f"Unity {command} exit={result.returncode}. Log: {log}")
def dotnetrun(project,*args):
    dotnet=os.environ.get("DOTNET") or shutil.which("dotnet") or str(Path.home()/".local/dotnet/dotnet")
    if not Path(dotnet).exists():raise SystemExit("Install .NET 10 SDK or set DOTNET.")
    checkrun([dotnet,"run","--project",ROOT/f"tools/unity_pipeline/{project}/{project}.csproj","--",*(args or (ROOT,))])
def coretest():dotnetrun("CoreTests")
def syntax():dotnetrun("SyntaxCheck")
def schema(update=False):
    folder=ROOT/"tools/unity_pipeline/network"
    if not (folder/"node_modules").exists():checkrun(["npm","--prefix",folder,"ci","--ignore-scripts","--no-audit","--no-fund"])
    checkrun(["npm","--prefix",folder,"run","generate"])
    written=REVIEW/"schema";authored=UNITY/"Assets/BrawlArcano/Networking/Generated"
    paths=sorted(written.glob("*.cs")); assert len(paths)==7
    if update:
        for p in paths:(authored/p.name).write_text("\n".join(line.rstrip() for line in p.read_text().splitlines())+"\n")
        checkrun([sys.executable,ROOT/"tools/unity_pipeline/write_meta.py"])
    else:
        assert {p.name for p in paths}=={p.name for p in authored.glob("*.cs")}
        for p in paths:
            assert "\n".join(line.rstrip() for line in p.read_text().splitlines())+"\n"==(authored/p.name).read_text(),"Stale C# schema: "+p.name
    print("SCHEMA PASS: 7 generated classes from canonical server/schema.ts")
def networktest():
    REVIEW.mkdir(parents=True,exist_ok=True)
    with socket.socket() as s:s.bind(("127.0.0.1",0));port=s.getsockname()[1]
    server=ROOT/"server"
    if not (server/"node_modules").exists():checkrun(["npm","--prefix",server,"ci","--no-audit","--no-fund"])
    # Spawn tsx directly so cleanup terminates our test process, not other services.
    env={**os.environ,"PORT":str(port)}
    with (REVIEW/"network-server.log").open("w") as out:
        proc=subprocess.Popen(["node",str(server/"node_modules/tsx/dist/cli.mjs"),"src/index.ts"],cwd=server,env=env,stdout=out,stderr=subprocess.STDOUT,start_new_session=os.name!="nt")
        try:
            deadline=time.monotonic()+15
            while True:
                if proc.poll() is not None or time.monotonic()>deadline:raise RuntimeError("Test server failed; see network-server.log")
                try:
                    with socket.create_connection(("127.0.0.1",port),timeout=.5):break
                except OSError:time.sleep(.2)
            dotnetrun("NetworkSmoke",f"ws://127.0.0.1:{port}")
        finally:
            if proc.poll() is None:
                if os.name!="nt":os.killpg(proc.pid,signal.SIGTERM)
                else:proc.terminate()
                try:proc.wait(timeout=5)
                except subprocess.TimeoutExpired:proc.kill()
def reference_compile():
    from compile_references import main
    main()
def main():
    p=argparse.ArgumentParser();p.add_argument("command",choices=["preflight","prepare","refresh_volcano","refresh_citadel_hero","refresh_citadel_architecture","refresh_sky_geometry","verify","build","inspect","editmode","playmode","player","coretest","syntax","schema","networktest","reference_compile","bootstrap"])
    p.add_argument("--update-schema",action="store_true")
    p.add_argument("--test-filter",default=None,help="Unity -testFilter (editmode/playmode)")
    p.add_argument("--assembly-names",default=None,help="Unity -assemblyNames (editmode/playmode)")
    a=p.parse_args()
    if a.command=="bootstrap":prepare();verify();editor("build")
    elif a.command=="schema":schema(a.update_schema)
    elif a.command in ("preflight","prepare","refresh_volcano","refresh_citadel_hero","refresh_citadel_architecture","refresh_sky_geometry","verify","coretest","syntax","networktest","reference_compile"):globals()[a.command]()
    else:editor(a.command,test_filter=a.test_filter,assembly_names=a.assembly_names)
if __name__=="__main__":main()
