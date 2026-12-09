#!/usr/bin/env python3
"""Headless rigid-body collapse proxy for unsupported clusters (no Unity PhysX).

After support loss, integrates gravity + tipping torque on each unsupported
component's COM for a short horizon. Proves tombamento/collapse kinematics
that PlayMode PhysX will later validate on a licensed Editor.

Not a substitute for destruction_physx_gate.py — use this for CI without license.
"""
from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))

from simulate_destruction import Sim, load_plan  # noqa: E402

G = 9.81


def _mass(chunk: dict) -> float:
    dens = float(chunk.get("density") or 2200)
    sx, sy, sz = chunk["size"]
    vol = max(0.01, float(sx) * float(sy) * float(sz))
    return max(0.08, vol * (dens / 2200.0) * 1.2)


def unsupported_components(sim: Sim) -> list[list[str]]:
    supp = sim.supported()
    alive = [cid for cid, c in sim.chunks.items() if c["alive"] and c.get("structural", True)]
    remaining = set(alive) - supp
    # Flood via intact bonds within unsupported set
    comps: list[list[str]] = []
    seen: set[str] = set()
    for start in remaining:
        if start in seen:
            continue
        stack = [start]
        seen.add(start)
        comp = []
        while stack:
            u = stack.pop()
            comp.append(u)
            for v in sim._neighbors(u):
                if v in remaining and v not in seen:
                    seen.add(v)
                    stack.append(v)
        comps.append(comp)
    return comps


def integrate_cluster(sim: Sim, ids: list[str], dt: float = 1 / 30, seconds: float = 1.2) -> dict:
    chunks = [sim.chunks[i] for i in ids]
    masses = [_mass(c) for c in chunks]
    total = sum(masses)
    com = [
        sum(c["center"][i] * m for c, m in zip(chunks, masses)) / total
        for i in range(3)
    ]
    # Pivot ≈ lowest remaining support under the building, else impact at min Y of cluster.
    supp = sim.supported()
    if supp:
        anchors = [sim.chunks[i]["center"] for i in supp]
        pivot = [
            sum(p[0] for p in anchors) / len(anchors),
            min(p[1] for p in anchors),
            sum(p[2] for p in anchors) / len(anchors),
        ]
    else:
        pivot = [com[0], min(c["center"][1] for c in chunks), com[2]]

    # Horizontal lever arm → angular acceleration about pivot.
    lever = [com[0] - pivot[0], 0.0, com[2] - pivot[2]]
    lever_len = math.hypot(lever[0], lever[2])
    # Moment of inertia approx as total * (radius^2); tip about Z then X.
    inertia = max(0.5, total * max(0.25, lever_len ** 2))
    omega = 0.0  # rad/s about axis perpendicular to lever
    angle = 0.0
    vy = 0.0
    y0 = com[1]
    steps = max(1, int(seconds / dt))
    for _ in range(steps):
        # Gravity on COM + torque from offset support
        vy -= G * dt
        com[1] += vy * dt
        if lever_len > 0.05 and angle < math.radians(80):
            # τ = m g * lever (horizontal); α = τ / I — clamp before tip-over.
            alpha = (total * G * lever_len) / inertia
            omega += alpha * dt
            angle = min(angle + omega * dt, math.radians(80))
            direction = (lever[0] / lever_len, lever[2] / lever_len)
            radius = math.hypot(lever_len, max(0.01, y0 - pivot[1]))
            com[0] = pivot[0] + direction[0] * radius * math.sin(angle)
            com[2] = pivot[2] + direction[1] * radius * math.sin(angle)
            com[1] = pivot[1] + radius * math.cos(angle)
        if com[1] <= pivot[1] + 0.05:
            com[1] = pivot[1] + 0.05
            vy = 0.0
            break
    drop = max(0.0, y0 - com[1])
    return {
        "chunks": len(ids),
        "mass": round(total, 3),
        "lever_m": round(lever_len, 3),
        "com_drop_m": round(drop, 3),
        "tip_deg": round(math.degrees(min(angle, math.radians(80))), 2),
        "final_com": [round(v, 3) for v in com],
    }


def run_scenario(plan: dict, scenario: str) -> dict:
    sim = Sim(plan)
    # Kill supports without cascading release first — capture falling clusters while still "alive".
    if scenario == "D":
        foundations = [c for c in plan["chunks"] if c.get("role") == "foundation" or c.get("anchored")]
        if len(foundations) < 2:
            return {"scenario": "D", "ok": True, "skipped": True, "reason": "need multi-anchor footprint"}
        xs = [c["center"][0] for c in foundations]
        mid = (min(xs) + max(xs)) * 0.5
        for c in foundations:
            if c["center"][0] <= mid:
                sim.kill(c["id"], release=False)
    elif scenario == "E":
        for fid in list(sim.anchors):
            sim.kill(fid, release=False)
    elif scenario == "F":
        # Bridge chain precursor: remove one pier side. Deck may stay graph-supported via the
        # opposite pier (cantilever) — tip from COM lever against remaining supports.
        piers = [
            c
            for c in plan["chunks"]
            if c.get("role") in ("foundation", "pier", "pillar") or c.get("anchored")
        ]
        if len(piers) < 2:
            return {"scenario": "F", "ok": False, "reason": "need two piers/foundations"}
        xs = [c["center"][0] for c in piers]
        mid = (min(xs) + max(xs)) * 0.5
        for c in piers:
            if c["center"][0] <= mid:
                sim.kill(c["id"], release=False)
    else:
        raise SystemExit(f"unsupported scenario {scenario}")

    if scenario == "F":
        # Cantilever deck: integrate remaining structural mass about surviving supports.
        deck = [
            cid
            for cid, c in sim.chunks.items()
            if c["alive"] and c.get("structural", True) and c.get("role") != "ornament"
        ]
        reports = [integrate_cluster(sim, deck)] if len(deck) >= 2 else []
        sim._release_unsupported()
        ok = bool(reports) and any(
            r["com_drop_m"] >= 0.2 or r["tip_deg"] >= 8 for r in reports
        ) and any(r["lever_m"] > 0.05 for r in reports)
        return {
            "scenario": scenario,
            "unsupported_clusters": len(reports),
            "clusters": reports,
            "mode": "cantilever_tip",
            "ok": ok,
        }

    comps = unsupported_components(sim)
    reports = [integrate_cluster(sim, comp) for comp in comps if comp]
    sim._release_unsupported()
    # Collapse / tip evidence: significant COM drop or tip angle on at least one cluster.
    if scenario == "E":
        ok = any(r["com_drop_m"] >= 0.6 or r["tip_deg"] >= 25 for r in reports)
        if not reports:
            structural = sum(1 for c in sim.chunks.values() if c["alive"] and c.get("structural", True))
            ok = structural == 0
    else:  # D
        ok = bool(reports) and any(r["com_drop_m"] >= 0.35 or r["tip_deg"] >= 12 for r in reports) and any(
            r["lever_m"] > 0.05 for r in reports
        )
    return {
        "scenario": scenario,
        "unsupported_clusters": len(reports),
        "clusters": reports,
        "ok": ok,
    }


def main(argv=None) -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--type", default="wizard_tower")
    p.add_argument("--seed", type=int, default=99)
    p.add_argument("--floors", type=int, default=3)
    p.add_argument("--scenario", choices=["D", "E", "F", "both", "all"], default="both")
    p.add_argument("--out", type=Path, default=None)
    args = p.parse_args(argv)

    # Ensure tower floors for plan_for path
    if args.type == "wizard_tower":
        from batch_generate import plan_for

        plan = plan_for({"type": "wizard_tower", "seed": args.seed, "floors": args.floors})
    else:
        plan = load_plan(None, args.type, args.seed)

    if args.scenario == "both":
        scenarios = ["D", "E"]
    elif args.scenario == "all":
        scenarios = ["D", "E", "F"]
    else:
        scenarios = [args.scenario]
    results = {s: run_scenario(plan, s) for s in scenarios}
    summary = {
        "ok": all(v.get("ok") for v in results.values()),
        "type": args.type,
        "seed": args.seed,
        "method": "headless_rigid_collapse_proxy",
        "note": "Not PhysX; licensed PlayMode remains required for destruction_physx_gate.py",
        "results": results,
    }
    text = json.dumps(summary, indent=2) + "\n"
    if args.out:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        args.out.write_text(text, encoding="utf-8")
        print("WROTE", args.out)
    print(text, end="")
    return 0 if summary["ok"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
