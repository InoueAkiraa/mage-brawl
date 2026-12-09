"""Production modules authored from docs/reference/citadel-construction-sheet.png.

Each Damage* stage is an empty parenting discrete Block_* ashlar meshes so Unity
can throw the real construction stones under elemental magic, matching the sheet's
progressive damage / missing-masonry frames.

`masonry(kind, staged=...)` is Blender-free when `staged` is supplied (manifest export).
"""
from __future__ import annotations

import json
import random
import sys
from math import cos, pi, sin
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
sys.path.insert(0, str(Path(__file__).parent.parent / "art_pipeline"))

# Palette names only — avoid importing Blender `models` at module load.
STONE = ("StoneDark", "Sandstone", "StoneLight", "Patina")


def masonry(kind, staged=None):
    if staged is None:
        from staged_blocks import StagedMasonry

        staged = StagedMasonry()
    rng = random.Random(492 if kind == "observatory_gate" else 859)
    gate = kind == "observatory_gate"
    width = 6.5
    deep = 1.8 if gate else 1.28
    # Stepped plinth — RuinBase blocks stay after collapse.
    for j, (w, d, h, z) in enumerate(
        [(width + .35, deep + .6, .20, .1), (width + .08, deep + .3, .24, .32), (width - .18, deep + .1, .20, .54)]
    ):
        staged.block("RuinBase", (0, 0, z), (w, d, h), ("StoneDark", "Sandstone", "StoneLight")[j], .055)
    height = 5.0 if gate else 2.3
    rows = 8 if gate else 4
    pitch = (height - .70) / rows
    for i in range(rows):
        stage = "DamageLower" if i < rows * .42 else "DamageMiddle" if i < rows * .78 else "DamageTop"
        z = .70 + pitch * (i + .5)
        count = 7 if i % 2 == 0 else 8
        for j in range(count):
            x = -width / 2 + width * (j + .5) / count
            w = width / count - .038
            recess = gate and abs(x) < 1.24 and z < 3.9
            if recess:
                staged.block(stage, (x, .20, z), (w, deep * .65, pitch - .035), "StoneDark", .025)
            else:
                staged.block(
                    stage,
                    (x, rng.uniform(-.014, .014), z),
                    (w, deep, pitch - .035),
                    rng.choice(STONE),
                    .045,
                )
    for sign in (-1, 1):
        x = sign * (width * .5 - .40)
        staged.block("RuinBase", (x, 0, .36), (.96, deep + .44, .64), "StoneLight", .055)
        for i in range(rows):
            g = "DamageLower" if i < rows * .42 else "DamageMiddle" if i < rows * .78 else "DamageTop"
            z = .72 + pitch * (i + .5)
            staged.block(g, (x, -.10, z), (.62, deep + .24, pitch - .03), rng.choice(["Sandstone", "StoneLight"]), .05)
        staged.block("DamageTop", (x, 0, height + .12), (.94, deep + .45, .32), "StoneLight", .07)
        staged.block("DamageTop", (x, 0, height + .36), (.72, deep * .85, .23), "Bronze", .04)
        if gate:
            staged.gem("DamageTop", (x, 0, height + .5), .22, .57, "Crystal", pi / 6)
    if gate:
        r = 1.28
        z0 = 2.82
        front = -deep * .5 - .04
        for i in range(8):
            a = pi * i / 8
            b = pi * (i + 1) / 8
            angle = (a + b) * .5
            mat = "StoneLight" if i % 3 == 0 else "Sandstone"
            staged.block(
                "DamageMiddle",
                (cos(angle) * (r + .17), front, z0 + sin(angle) * (r + .17)),
                (.48, .27, .45),
                mat,
                .04,
            )
        for side in (-1, 1):
            for i in range(4):
                staged.block("DamageLower", (side * (r + .17), front, .93 + i * .50), (.36, .28, .47), "StoneLight", .035)
            staged.block("DamageLower", (side * (r + .17), front, .70), (.48, .36, .2), "Bronze", .035)
            staged.block("DamageMiddle", (side * 2.10, front - .10, 2.85), (.20, .30, .46), "Amber", .025)
            staged.block("DamageMiddle", (side * 2.10, front - .10, 3.12), (.31, .38, .12), "Bronze", .025)
            staged.block("DamageMiddle", (side * 2.10, front - .10, 2.58), (.31, .38, .12), "Bronze", .025)
        staged.block("DamageLower", (0, front + .12, 1.61), (2.43, .20, 1.70), "Patina", .035)
        staged.block("DamageMiddle", (0, front + .12, 2.68), (2.43, .20, .50), "Patina", .035)
        verts = [(cos(pi - i * pi / 16) * r, front + .02, z0 + sin(pi - i * pi / 16) * r) for i in range(17)]
        staged.add("DamageMiddle", verts, [tuple(range(len(verts)))], "Patina")
        pts = [(-r, front - .08, .76), (-r, front - .08, z0)] + [
            (cos(pi - i * pi / 24) * r, front - .08, z0 + sin(pi - i * pi / 24) * r) for i in range(25)
        ] + [(r, front - .08, .76)]
        staged.tube("DamageMiddle", pts, .045, "Bronze", 6)
        staged.circle("DamageMiddle", (0, front - .115, 2.75), .54, .038, "Bronze", (0, -1, 0), 28)
        staged.tube(
            "DamageMiddle",
            [
                (
                    cos(i * pi / 4) * (.48 if i % 2 == 0 else .19),
                    front - .13,
                    2.75 + sin(i * pi / 4) * (.48 if i % 2 == 0 else .19),
                )
                for i in range(8)
            ],
            .028,
            "Rune",
            5,
            True,
        )
        staged.block("DamageLower", (0, front - .04, 1.60), (.06, .07, 1.65), "Bronze", .011)
    else:
        for i in range(5):
            if i in (1, 3):
                continue
            x = -2.4 + i * 1.2
            staged.block("DamageTop", (x, 0, height + .15), (.81, deep + .15, .38), "StoneLight", .045)
    staged.block("DamageTop", (0, 0, height - .04), (width + .08, deep + .24, .22), "StoneLight", .045)
    return staged


def main(out, report):
    import bpy  # noqa: F401 — Blender runtime only
    from staged_blocks import export_staged

    out, report = Path(out), Path(report)
    out.mkdir(parents=True, exist_ok=True)
    rows = []
    for kind in ("observatory_gate", "wing_wall"):
        staged = masonry(kind)
        row = export_staged(staged, out / f"damage_{kind}.fbx", budget=14000 if kind == "observatory_gate" else 9000)
        rows.append(row)
        print("CITADEL ARCHITECTURE BLOCKS", kind, row["blocks"], row["triangles"], flush=True)
    report.write_text(json.dumps(rows, indent=2) + "\n")


if __name__ == "__main__":
    main(*sys.argv[sys.argv.index("--") + 1 :])
