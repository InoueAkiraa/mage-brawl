#!/usr/bin/env python3
"""Map natural-language build requests → factory CLI params (AI / agent entrypoint).

Does not call paid APIs. Deterministic keyword mapping for Portuguese + English.

Examples:
  python3 tools/asset_factory/nl_request.py \\
    "Crie uma torre de mago antiga, de três andares, com paredes de pedra irregular"

  python3 tools/asset_factory/nl_request.py "stone wall seed 42" --emit-cmd
  python3 tools/asset_factory/nl_request.py "ponte de pedra" --run-plan
"""
from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT_ROOT = ROOT / "unity/Assets/BrawlArcano/Art/Generated/Buildings"

# type → lab stem prefix (must match batch_generate.STEM_PREFIX / LabBuilder)
STEM_PREFIX = {
    "stone_wall": "wall_stone",
    "wood_wall": "wall_wood",
    "glass_panel": "glass",
    "medieval_house": "house",
    "curtain_wall": "curtain",
}

TYPE_PATTERNS: list[tuple[str, list[str]]] = [
    ("wizard_tower", ["torre de mago", "wizard tower", "mage tower", "torre mágica", "torre"]),
    ("medieval_house", ["casa medieval", "casa", "house", "cottage", "habita"]),
    ("curtain_wall", ["muralha", "curtain wall", "cortina de pedra", "muralla"]),
    ("bridge", ["ponte", "bridge"]),
    ("ruins", ["ruína", "ruina", "ruins", "ruin"]),
    ("gate", ["portão", "portao", "gate", "portal"]),
    ("stairs", ["escada", "stairs", "staircase"]),
    ("foundation", ["fundação", "fundacao", "foundation"]),
    ("beam", ["viga", "beam", "trave"]),
    ("roof", ["telhado", "roof"]),
    ("floor", ["piso", "floor", "assoalho"]),
    ("door", ["porta", "door"]),
    ("window", ["janela", "window"]),
    ("pillar", ["pilar", "pillar", "coluna", "column"]),
    ("glass_panel", ["vidro", "glass", "vitral"]),
    ("wood_wall", ["parede de madeira", "wood wall", "madeira"]),
    ("stone_wall", ["parede de pedra", "stone wall", "parede", "muro", "wall"]),
]

FLOOR_WORDS = {
    "um": 1,
    "uma": 1,
    "dois": 2,
    "duas": 2,
    "três": 3,
    "tres": 3,
    "quatro": 4,
    "cinco": 5,
    "one": 1,
    "two": 2,
    "three": 3,
    "four": 4,
    "five": 5,
}


def detect_type(text: str) -> str:
    low = text.lower()
    for typ, keys in TYPE_PATTERNS:
        for k in keys:
            if k in low:
                return typ
    return "stone_wall"


def detect_floors(text: str, default: int = 3) -> int:
    low = text.lower()
    m = re.search(r"(\d+)\s*(?:andares|andar|floors|floor|pisos)", low)
    if m:
        return max(1, min(8, int(m.group(1))))
    # Prefer "<word> andares" adjacency so "uma torre … três andares" ≠ 1.
    words = "|".join(re.escape(w) for w in FLOOR_WORDS)
    m = re.search(rf"\b({words})\s+(?:andares|andar|floors|floor|pisos)\b", low)
    if m:
        return FLOOR_WORDS[m.group(1)]
    m = re.search(rf"\b(?:andares|andar|floors|floor|pisos)\s+({words})\b", low)
    if m:
        return FLOOR_WORDS[m.group(1)]
    return default


def detect_seed(text: str, default: int = 42) -> int:
    m = re.search(r"\bseed\s*[:=]?\s*(\d+)\b", text.lower())
    if m:
        return int(m.group(1))
    # Stable hash from phrase when no seed given (reproducible NL → seed).
    h = 0
    for ch in text.strip().lower():
        h = (h * 131 + ord(ch)) & 0xFFFFFFFF
    return default if not text.strip() else (h % 900) + 1


def detect_dims(text: str) -> dict:
    out: dict = {}
    low = text.lower()
    m = re.search(r"(?:largura|width)\s*[:=]?\s*([\d.]+)", low)
    if m:
        out["width"] = float(m.group(1))
    m = re.search(r"(?:altura|height)\s*[:=]?\s*([\d.]+)", low)
    if m:
        out["height"] = float(m.group(1))
    m = re.search(r"(?:espessura|thickness)\s*[:=]?\s*([\d.]+)", low)
    if m:
        out["thickness"] = float(m.group(1))
    return out


def stem_for(typ: str, seed: int) -> str:
    prefix = STEM_PREFIX.get(typ, typ)
    return f"{prefix}_{seed:02d}"


def parse_request(text: str) -> dict:
    typ = detect_type(text)
    seed = detect_seed(text)
    floors = detect_floors(text) if typ == "wizard_tower" else None
    dims = detect_dims(text)
    stem = stem_for(typ, seed)
    out_path = str(OUT_ROOT / stem)
    params = {
        "type": typ,
        "seed": seed,
        "out": out_path,
        "profile": "citadel",
        "notes": [],
    }
    if floors is not None:
        params["floors"] = floors
    params.update(dims)
    low = text.lower()
    if any(w in low for w in ("antiga", "ancient", "desgaste", "worn", "irregular")):
        params["notes"].append("wear/irregularity via citadel_profile ashlar_irregularity")
    if any(w in low for w in ("interior", "explorável", "exploravel", "playable")):
        params["notes"].append("prefer medieval_house / wizard_tower interiors")
    if any(w in low for w in ("viga", "madeira", "beam", "wood")) and typ == "wizard_tower":
        params["notes"].append("tower generator already seats wood beams")
    return params


def blender_cmd(params: dict) -> list[str]:
    cmd = [
        "blender",
        "--background",
        "--factory-startup",
        "--python",
        str(ROOT / "tools/asset_factory/generate_asset.py"),
        "--",
        "--type",
        params["type"],
        "--seed",
        str(params["seed"]),
        "--out",
        params["out"],
    ]
    if "floors" in params:
        cmd.extend(["--floors", str(params["floors"])])
    if "width" in params:
        cmd.extend(["--width", str(params["width"])])
    if "height" in params:
        cmd.extend(["--height", str(params["height"])])
    if "thickness" in params:
        cmd.extend(["--thickness", str(params["thickness"])])
    return cmd


def plan_cmd(params: dict) -> list[str]:
    cmd = [
        sys.executable,
        str(ROOT / "tools/asset_factory/generate_asset.py"),
        "--type",
        params["type"],
        "--seed",
        str(params["seed"]),
        "--out",
        params["out"],
        "--plan-only",
    ]
    if "floors" in params:
        cmd.extend(["--floors", str(params["floors"])])
    if "width" in params:
        cmd.extend(["--width", str(params["width"])])
    if "height" in params:
        cmd.extend(["--height", str(params["height"])])
    if "thickness" in params:
        cmd.extend(["--thickness", str(params["thickness"])])
    return cmd


def main(argv=None):
    p = argparse.ArgumentParser(description="NL → Destructible Asset Factory params")
    p.add_argument("request", nargs="+", help="Natural language request")
    p.add_argument("--emit-cmd", action="store_true", help="Print blender command line")
    p.add_argument("--run-plan", action="store_true", help="Execute plan-only generation")
    p.add_argument("--run-blender", action="store_true", help="Execute full Blender generate")
    args = p.parse_args(argv)
    text = " ".join(args.request)
    params = parse_request(text)
    result = {"ok": True, "request": text, "params": params, "blender_cmd": blender_cmd(params)}
    if args.emit_cmd:
        result["shell"] = " ".join(blender_cmd(params))
    if args.run_plan:
        cp = subprocess.run(plan_cmd(params), cwd=str(ROOT), capture_output=True, text=True)
        result["plan_exit"] = cp.returncode
        result["plan_stdout"] = cp.stdout[-2000:]
        result["ok"] = cp.returncode == 0
    if args.run_blender:
        cp = subprocess.run(blender_cmd(params), cwd=str(ROOT), capture_output=True, text=True)
        result["blender_exit"] = cp.returncode
        result["blender_stdout"] = (cp.stdout + cp.stderr)[-3000:]
        result["ok"] = cp.returncode == 0
    print(json.dumps(result, indent=2, ensure_ascii=False))
    return 0 if result.get("ok", True) else 1


if __name__ == "__main__":
    raise SystemExit(main())
