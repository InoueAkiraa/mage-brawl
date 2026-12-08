#!/usr/bin/env python3
"""Multi-building headless stress (Test M structural subset without PhysX).

Loads default batch plans, applies simultaneous impacts, measures plan+sim time
and final alive/broken counts.
"""
from __future__ import annotations
import json
import time
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from batch_generate import DEFAULT_JOBS, plan_for
from simulate_destruction import Sim


def main():
    t0 = time.perf_counter()
    sims = []
    for job in DEFAULT_JOBS:
        plan = plan_for(job)
        sims.append((job["type"], job.get("seed"), plan, Sim(plan)))
    plan_ms = (time.perf_counter() - t0) * 1000

    t1 = time.perf_counter()
    rows = []
    for typ, seed, plan, sim in sims:
        xs = [c["center"][0] for c in plan["chunks"]]
        ys = [c["center"][1] for c in plan["chunks"]]
        zs = [c["center"][2] for c in plan["chunks"]]
        point = [(min(xs) + max(xs)) * 0.5, (min(ys) + max(ys)) * 0.5, (min(zs) + max(zs)) * 0.5]
        before = sim.alive_count()
        # Three impacts per asset (barrage)
        broken_total = 0
        for _ in range(3):
            broken_total += len(sim.apply_impact(point, radius=0.9, intensity=36))
            point[0] += 0.35
        after = sim.alive_count()
        rows.append(
            {
                "type": typ,
                "seed": seed,
                "chunks": len(plan["chunks"]),
                "alive_before": before,
                "alive_after": after,
                "broken_direct": broken_total,
            }
        )
    sim_ms = (time.perf_counter() - t1) * 1000
    out = {
        "ok": True,
        "buildings": len(rows),
        "plan_ms": round(plan_ms, 2),
        "sim_ms": round(sim_ms, 2),
        "note": "Not PhysX — structural graph stress only. PlayMode DestructionMetrics required for FPS/CPU.",
        "results": rows,
    }
    Path("docs/unity/destruction_stress_headless.json").write_text(json.dumps(out, indent=2) + "\n")
    print(json.dumps(out, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
