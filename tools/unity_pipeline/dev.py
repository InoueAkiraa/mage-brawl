#!/usr/bin/env python3
"""Incremental native development loop. No baked/generated files are versioned."""
import argparse
import contextlib
import hashlib
import json
import os
import platform
from pathlib import Path
import shutil
import subprocess
import sys
import time

import pipeline

ROOT = pipeline.ROOT
HERE = Path(__file__).resolve().parent
CACHE = ROOT / "art-review/dev-cache.json"
ARENAS = ("island", "forest", "sky", "glacier", "volcano", "traps")
TIERS = ("potato", "medium", "high")


def command(*args, env=None):
    pipeline.checkrun([sys.executable, *args], env=env, cwd=ROOT)


def tracked_inputs():
    """Include new, untracked source files; exclude gitignored build artifacts."""
    names = subprocess.check_output(
        ["git", "ls-files", "--cached", "--others", "--exclude-standard", "-z"], cwd=ROOT
    ).decode().split("\0")
    return sorted({n for n in names if n and (ROOT / n).is_file()})


def fingerprint(paths, salt=""):
    digest = hashlib.sha256(salt.encode())
    for name in paths:
        digest.update(name.encode() + b"\0" + pipeline.sha(ROOT / name).encode() + b"\0")
    return digest.hexdigest()


def recipe_input(n):
    if n.startswith("tools/unity_pipeline/"):
        relative = n.removeprefix("tools/unity_pipeline/")
        return (relative.startswith("third_party/") or
                ("/" not in relative and not relative.startswith(("review_", "fetch_"))
                 and relative not in ("dev.py", "mcp_probe.py", "performance_report.py", "native_window_focus.py")))
    return n.startswith(("tools/art_pipeline/", "client/assets/", "client/data/", "docs/reference/")) or n == "docs/asset_manifest.json"


def runtime_input(n):
    return n.startswith(("unity/Assets/", "unity/Packages/", "unity/ProjectSettings/")) and not n.startswith("unity/Assets/BrawlArcano/Tests/")


def load_cache():
    try:
        state = json.loads(CACHE.read_text())
        if state.get("version") == 2:
            return state
        if state.get("version") == 1:
            # Keep verified asset/foundation stamps, rebuild old-format
            # player artifacts once so each has an independent file report.
            state["version"] = 2
            state.pop("player", None)
            state["players"] = []
            return state
    except (FileNotFoundError, ValueError):
        pass
    return {"version": 2, "players": []}


def save_cache(state):
    CACHE.parent.mkdir(parents=True, exist_ok=True)
    tmp = CACHE.with_suffix(".tmp")
    tmp.write_text(json.dumps(state, indent=2) + "\n")
    tmp.replace(CACHE)


def desktop_name():
    suffix = {"Darwin": ".app", "Windows": ".exe"}.get(platform.system(), ".x86_64")
    return "BrawlArcano" + suffix


def player_path():
    path = os.environ.get("BRAWL_BUILD_PATH")
    return Path(path).resolve() if path else ROOT / "unity/Builds" / desktop_name()


def player_report(key):
    return ROOT / "art-review/dev-build-reports" / (key + ".json")


def executable(path):
    if path.suffix == ".app":
        folder = path / "Contents/MacOS"
        choices = sorted(p for p in folder.glob("*") if p.is_file() and os.access(p, os.X_OK))
        if len(choices) != 1:
            raise RuntimeError("Expected a single macOS player executable: " + str(folder))
        return choices[0]
    return path


def stage_status(state, args):
    names = tracked_inputs()
    recipe = fingerprint((n for n in names if recipe_input(n)), "brawl-assets-v1")
    manifest = pipeline.GENERATED / "asset_catalog.json"
    inv = pipeline.sha(manifest) if manifest.is_file() else "missing"
    foundation = fingerprint((n for n in names if runtime_input(n)), "foundation-v1:" + recipe + ":" + inv)
    baked = ROOT / "unity/Assets/BrawlArcano/Baked"
    scene = baked / "Scenes/Training.unity"
    player = player_path()
    player_key = hashlib.sha256((foundation + str(player) + os.environ.get("BRAWL_BUILD_COMPRESSION", "lz4hc") + ":development=" + os.environ.get("BRAWL_DEVELOPMENT_BUILD", "0")).encode()).hexdigest()
    return recipe, foundation, player_key, scene, player


def foundation_ready(scene):
    baked = scene.parent.parent
    required = ("Data/GameCatalog.asset", "Data/ArtCatalog.asset", "Settings/ArcaneURP.asset",
                "Settings/ArcaneURPPotato.asset", "Settings/ArcaneURPMedium.asset")
    return scene.is_file() and all((baked / n).is_file() for n in required)


def player_ready(output, report_path):
    """Check every reported build artifact for presence and size, not only the launcher."""
    if not output.exists():
        return False
    try:
        report = json.loads(report_path.read_text())
        files = [(Path(row["path"]), row["size"]) for row in report["files"]]
        # The generated report contains absolute file paths on this machine.
        # An unrelated manual build invalidates the player cache safely.
        root = output.parent
        if not files or not all(path.is_relative_to(root) for path, _ in files) or not any(path == output or path.is_relative_to(output) for path, _ in files):
            return False
        return all(path.is_file() and path.stat().st_size == size for path, size in files)
    except (OSError, ValueError, KeyError):
        return False


def ensure(args, *, player=False):
    state = load_cache()
    recipe, foundation, key, scene, output = stage_status(state, args)
    verified = False
    if not args.force_prepare and (state.get("recipe") == recipe or args.reuse_prepared):
        try:
            command(HERE / "pipeline.py", "verify")
            verified = True
        except subprocess.CalledProcessError:
            print("Generated library failed verification: rebuilding.", flush=True)
    if not verified:
        print("RUN prepare (new or changed recipes/library)", flush=True)
        command(HERE / "pipeline.py", "prepare")
        command(HERE / "pipeline.py", "verify")
        state.pop("foundation", None)
        state.pop("players", None)
    else:
        print("SKIP prepare — verified inputs and outputs", flush=True)
    state["recipe"] = recipe
    save_cache(state)
    recipe, foundation, key, scene, output = stage_status(state, args)
    if args.force_foundation or state.get("foundation") != foundation or not foundation_ready(scene):
        print("RUN foundation", flush=True)
        command(HERE / "pipeline.py", "build")
        # The editor may serialize authored project settings during this step.
        recipe, foundation, key, scene, output = stage_status(state, args)
        if not foundation_ready(scene):
            raise RuntimeError("Foundation built but Training scene is absent: " + str(scene))
        state["foundation"] = foundation
        state.pop("players", None)
        save_cache(state)
    else:
        print("SKIP foundation — source hash matches", flush=True)
    if player:
        if args.force_player or key not in state.get("players", []) or not player_ready(output, player_report(key)):
            print("RUN native player", flush=True)
            command(HERE / "pipeline.py", "player")
            recipe, foundation, key, scene, output = stage_status(state, args)
            report = pipeline.REVIEW / "native-build-report.json"
            if not player_ready(output, report):
                raise RuntimeError("Player build returned without expected output: " + str(output))
            dest = player_report(key)
            dest.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(report, dest)
            state["foundation"] = foundation
            players = state.setdefault("players", [])
            if key not in players:
                players.append(key)
            save_cache(state)
        else:
            print("SKIP player — source hash and artifact match", flush=True)
    return output


@contextlib.contextmanager
def display():
    """Reuse actual desktop. Headless Linux may run a real software GL context."""
    if platform.system() != "Linux" or os.environ.get("DISPLAY"):
        yield os.environ.copy()
        return
    xvfb = os.environ.get("XVFB") or shutil.which("Xvfb")
    if not xvfb:
        fallback = Path.home() / ".local/opt/brawl-test-xvfb/usr/bin/Xvfb"
        if fallback.exists():
            xvfb = str(fallback)
    if not xvfb:
        raise RuntimeError("No graphical display or Xvfb. Set DISPLAY or XVFB; screenshots require real rendering.")
    for number in range(100, 130):
        if Path(f"/tmp/.X11-unix/X{number}").exists() or Path(f"/tmp/.X{number}-lock").exists():
            continue
        name = f":{number}"
        process = subprocess.Popen([xvfb, name, "-screen", "0", "1920x1080x24", "-nolisten", "tcp"],
                                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        try:
            for _ in range(50):
                if process.poll() is not None:
                    break
                if Path(f"/tmp/.X11-unix/X{number}").exists():
                    env = os.environ.copy()
                    env["DISPLAY"] = name
                    env["BRAWL_OWNED_XVFB"] = f"{name}|{process.pid}"
                    print("Native rendering on virtual display " + name + "; inspect reported device, not assumed GPU.", flush=True)
                    yield env
                    return
                time.sleep(.1)
        finally:
            if process.poll() is None:
                process.terminate()
                process.wait(timeout=10)
    raise RuntimeError("Unable to start virtual display")


def review(args, output, *, tiers, arenas, profile=False):
    with display() as env:
        for tier in tiers:
            dest = Path(args.out).resolve() / tier
            cmd = [HERE / "review_arenas.py", "--player", executable(output), "--out", dest,
                   "--quality", tier, "--mode", args.mode, "--width", str(args.width),
                   "--height", str(args.height), "--frames", str(args.frames)]
            for arena in arenas:
                cmd.extend(("--arena", arena))
            if args.glcore or (platform.system() == "Linux" and not os.environ.get("DISPLAY")):
                cmd.append("--glcore")
            if profile:
                cmd.append("--profile")
            for flag, enabled in (("--legacy-physics",args.legacy_physics),("--original-shadows",args.original_shadows),("--retain-visual-cpu",args.retain_visual_cpu)):
                if enabled:cmd.append(flag)
            if args.mode=="stress":cmd.extend(("--stress-seconds",str(args.stress_seconds)))
            command(*cmd, env=env)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("action", choices=("status", "sync", "build", "test", "preview", "profile"))
    p.add_argument("--reuse-prepared", action="store_true", help="Explicitly adopt an already verified generated library after cache loss.")
    p.add_argument("--force-prepare", action="store_true")
    p.add_argument("--force-foundation", action="store_true")
    p.add_argument("--force-player", action="store_true")
    variants=p.add_mutually_exclusive_group()
    variants.add_argument("--development",action="store_true",help="Development player with additional native profiler counters, separate output.")
    variants.add_argument("--fast-build",action="store_true",help="Separate LZ4 iteration player, faster compression than release.")
    p.add_argument("--arena", choices=ARENAS, action="append")
    p.add_argument("--quality", choices=TIERS, action="append")
    p.add_argument("--mode", default="reference")
    p.add_argument("--width", type=int)
    p.add_argument("--height", type=int)
    p.add_argument("--frames", type=int)
    p.add_argument("--glcore", action="store_true")
    p.add_argument("--legacy-physics",action="store_true")
    p.add_argument("--original-shadows",action="store_true")
    p.add_argument("--retain-visual-cpu",action="store_true")
    p.add_argument("--stress-seconds",type=float,default=8)
    p.add_argument("--out", type=Path, default=ROOT / "art-review/dev-preview")
    a = p.parse_args()
    if a.development or a.fast_build:
        subdir="Development" if a.development else "Iteration"
        os.environ.setdefault("BRAWL_BUILD_PATH",str(ROOT/"unity/Builds"/subdir/desktop_name()))
        os.environ.setdefault("BRAWL_BUILD_COMPRESSION","lz4")
        os.environ["BRAWL_DEVELOPMENT_BUILD"]="1" if a.development else "0"
    if a.action == "status":
        state = load_cache()
        recipe, foundation, key, scene, output = stage_status(state, a)
        for label, current in (("recipe", recipe), ("foundation", foundation)):
            print(label, "MATCH" if state.get(label) == current else "STALE")
        print("player", "MATCH" if key in state.get("players",[]) and player_ready(output,player_report(key)) else "STALE")
        print("scene:", scene, scene.exists(), "\nplayer:", output, output.exists())
        return
    output = ensure(a, player=a.action in ("build", "preview", "profile"))
    if a.action == "test":
        for stage in ("coretest", "syntax", "editmode"):
            command(HERE / "pipeline.py", stage)
        with display() as env:
            command(HERE / "pipeline.py", "playmode", env=env)
    elif a.action in ("preview", "profile"):
        profile = a.action == "profile"
        a.width = a.width or (1280 if profile else 960)
        a.height = a.height or (720 if profile else 540)
        a.frames = a.frames or (30 if profile else 20)
        review(a, output, tiers=a.quality or (TIERS if profile else ("high",)),
               arenas=a.arena or (ARENAS if profile else ("island",)), profile=profile)


if __name__ == "__main__":
    main()
