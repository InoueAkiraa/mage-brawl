#!/usr/bin/env python3
"""Headless generation budget sample (Test M subset without Unity PhysX).

Records plan times and chunk/bond counts for the default batch set.
"""
from __future__ import annotations
import json
import time
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from batch_generate import DEFAULT_JOBS, plan_for


def main():
    rows = []
    t_all = time.perf_counter()
    for job in DEFAULT_JOBS:
        t0 = time.perf_counter()
        plan = plan_for(job)
        dt = (time.perf_counter() - t0) * 1000
        rows.append(
            {
                "type": job["type"],
                "seed": job.get("seed"),
                "plan_ms": round(dt, 3),
                "chunks": len(plan["chunks"]),
                "bonds": len(plan["bonds"]),
                "hash": plan.get("input_hash"),
            }
        )
    total = (time.perf_counter() - t_all) * 1000
    out = {
        "ok": True,
        "jobs": len(rows),
        "total_plan_ms": round(total, 2),
        "avg_plan_ms": round(total / max(1, len(rows)), 2),
        "note": "Unity PhysX FPS/CPU/alloc metrics require licensed Editor PlayMode lab",
        "results": rows,
    }
    print(json.dumps(out, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
