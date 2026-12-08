#!/usr/bin/env python3
"""Headless destruction simulator for localized holes + support collapse (no Unity).

Uses factory manifests: AABB chunks, bonds, anchors. Validates Test A/C/E-style outcomes.
"""
from __future__ import annotations
import argparse
import json
import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))


def load_plan(path: Path | None, type_: str, seed: int) -> dict:
    if path and path.exists():
        return json.loads(path.read_text())
    from batch_generate import plan_for

    job = {"type": type_, "seed": seed}
    if type_ == "wizard_tower":
        job["floors"] = 3
    return plan_for(job)


class Sim:
    def __init__(self, plan: dict):
        self.chunks = {c["id"]: dict(c, alive=True) for c in plan["chunks"]}
        self.bonds = [dict(b, damage=0.0) for b in plan["bonds"]]
        self.anchors = set(plan.get("anchors") or [])
        self.id_list = list(self.chunks.keys())

    def _center(self, cid):
        return self.chunks[cid]["center"]

    def query_sphere(self, point, radius):
        hits = []
        for cid, c in self.chunks.items():
            if not c["alive"]:
                continue
            dx = c["center"][0] - point[0]
            dy = c["center"][1] - point[1]
            dz = c["center"][2] - point[2]
            if dx * dx + dy * dy + dz * dz <= radius * radius:
                hits.append(cid)
        return hits

    def apply_impact(self, point, radius, intensity):
        hits = self.query_sphere(point, radius)
        broken = []
        for cid in hits:
            c = self.chunks[cid]
            dist = math.dist(c["center"], point)
            falloff = 1.0 - min(1.0, dist / max(1e-6, radius))
            need = float(c.get("strength", 1.0)) * 0.55
            if intensity * falloff >= need * 0.35:
                c["alive"] = False
                broken.append(cid)
        # Only recompute support when something actually broke (misses must not prune floaters).
        if broken:
            self._release_unsupported()
        return broken

    def kill(self, cid, release=True):
        if cid in self.chunks:
            self.chunks[cid]["alive"] = False
        if release:
            self._release_unsupported()

    def _neighbors(self, cid):
        for b in self.bonds:
            if b["damage"] >= b["strength"]:
                continue
            if b["a"] == cid and self.chunks[b["b"]]["alive"]:
                yield b["b"]
            elif b["b"] == cid and self.chunks[b["a"]]["alive"]:
                yield b["a"]

    def supported(self):
        q = [cid for cid in self.anchors if self.chunks.get(cid, {}).get("alive")]
        seen = set(q)
        while q:
            u = q.pop()
            for v in self._neighbors(u):
                if v not in seen:
                    seen.add(v)
                    q.append(v)
        return seen

    def _release_unsupported(self):
        supp = self.supported()
        for cid, c in self.chunks.items():
            # Decorative / non-structural chunks stay until directly hit (tiles, ornaments).
            if not c.get("structural", True):
                continue
            if c["alive"] and cid not in supp:
                c["alive"] = False

    def alive_count(self):
        return sum(1 for c in self.chunks.values() if c["alive"])

    def hole_clearance(self, point, probe_radius=0.35):
        """True if a sphere probe around point intersects no alive chunk AABB (playable hole heuristic)."""
        for c in self.chunks.values():
            if not c["alive"]:
                continue
            cx, cy, cz = c["center"]
            sx, sy, sz = c["size"]
            # expand AABB by probe
            if abs(point[0] - cx) <= sx * 0.5 + probe_radius and abs(point[1] - cy) <= sy * 0.5 + probe_radius and abs(point[2] - cz) <= sz * 0.5 + probe_radius:
                return False
        return True


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("--type", default="stone_wall")
    p.add_argument("--seed", type=int, default=42)
    p.add_argument("--manifest", type=Path, default=None)
    p.add_argument("--scenario", choices=["A", "B", "C", "D", "E", "F", "all"], default="all")
    args = p.parse_args(argv)
    plan = load_plan(args.manifest, args.type, args.seed)
    results = {}

    if args.scenario in ("A", "all"):
        sim = Sim(plan)
        # Impact near the geometric center of the asset (works for walls, floors, roofs).
        xs = [c["center"][0] for c in plan["chunks"]]
        ys = [c["center"][1] for c in plan["chunks"]]
        zs = [c["center"][2] for c in plan["chunks"]]
        point = [
            (min(xs) + max(xs)) * 0.5,
            (min(ys) + max(ys)) * 0.5,
            (min(zs) + max(zs)) * 0.5,
        ]
        # Radius scales with median chunk footprint so sparse floors still get a local hole.
        spans = sorted(max(c["size"][0], c["size"][2]) for c in plan["chunks"])
        radius = max(0.7, spans[len(spans) // 2] * 0.85)
        before = sim.alive_count()
        broken = sim.apply_impact(point, radius=radius, intensity=40)
        # If centroid sits in an opening (door/window), retarget to densest nearby chunk.
        if len(broken) == 0 and plan["chunks"]:
            nearest = min(plan["chunks"], key=lambda c: sum((c["center"][i] - point[i]) ** 2 for i in range(3)))
            point = list(nearest["center"])
            broken = sim.apply_impact(point, radius=radius, intensity=40)
        after = sim.alive_count()
        results["A"] = {
            "broken": len(broken),
            "alive_before": before,
            "alive_after": after,
            "localized": 0 < len(broken) < before * 0.5,
            "hole_probe": sim.hole_clearance(point, 0.25),
            "ok": 0 < len(broken) < before * 0.5,
        }

    if args.scenario in ("B", "all"):
        # Successive localized hits: second impact on remaining mass removes more
        # chunks without vaporizing the whole asset in one shot (Test B).
        sim = Sim(plan)
        xs = [c["center"][0] for c in plan["chunks"]]
        ys = [c["center"][1] for c in plan["chunks"]]
        zs = [c["center"][2] for c in plan["chunks"]]
        spans = sorted(max(c["size"][0], c["size"][2]) for c in plan["chunks"])
        radius = max(0.65, spans[len(spans) // 2] * 0.8)
        p1 = [(min(xs) + max(xs)) * 0.5, (min(ys) + max(ys)) * 0.5, (min(zs) + max(zs)) * 0.5]
        before = sim.alive_count()
        b1 = sim.apply_impact(p1, radius=radius, intensity=28)
        if not b1 and plan["chunks"]:
            nearest = min(plan["chunks"], key=lambda c: sum((c["center"][i] - p1[i]) ** 2 for i in range(3)))
            p1 = list(nearest["center"])
            b1 = sim.apply_impact(p1, radius=radius, intensity=28)
        mid = sim.alive_count()
        # Second hit offset along +X so it prefers a different neighborhood.
        p2 = [p1[0] + radius * 1.15, p1[1], p1[2]]
        alive_targets = [c for c in sim.chunks.values() if c["alive"]]
        if alive_targets:
            nearest2 = min(alive_targets, key=lambda c: sum((c["center"][i] - p2[i]) ** 2 for i in range(3)))
            p2 = list(nearest2["center"])
        b2 = sim.apply_impact(p2, radius=radius, intensity=28)
        after = sim.alive_count()
        # First hit must be local (leave survivors). Second hit may finish a
        # slender support column via cascade (after==0 is valid PhysX-like).
        first_local = len(b1) > 0 and mid < before and mid > 0
        progressed = after < mid or (len(b2) > 0 and after <= mid)
        results["B"] = {
            "alive_before": before,
            "alive_mid": mid,
            "alive_after": after,
            "hit1": len(b1),
            "hit2": len(b2),
            "ok": first_local and progressed,
        }

    if args.scenario in ("C", "all") and args.type in ("pillar", "stone_wall", "wizard_tower", "bridge", "medieval_house"):
        sim = Sim(plan)
        foundations = [c["id"] for c in plan["chunks"] if c.get("role") == "foundation" or c.get("anchored")]
        before = sim.alive_count()
        for fid in foundations[: max(1, len(foundations) // 2)]:
            sim.kill(fid)
        after = sim.alive_count()
        results["C"] = {"alive_before": before, "alive_after": after, "dropped": before - after, "ok": after < before}

    if args.scenario in ("D", "all") and args.type in ("wizard_tower", "pillar"):
        foundations = [c for c in plan["chunks"] if c.get("role") == "foundation" or c.get("anchored")]
        if args.type == "pillar" or len(foundations) < 2:
            results["D"] = {
                "skipped": True,
                "ok": True,
                "reason": "need multi-anchor footprint for asymmetric tombamento",
            }
        else:
            # Asymmetric base removal → partial support loss (tombamento precursor).
            sim = Sim(plan)
            before = sim.alive_count()
            xs = [c["center"][0] for c in foundations]
            mid = (min(xs) + max(xs)) * 0.5
            killed = 0
            for c in foundations:
                if c["center"][0] <= mid:
                    sim.kill(c["id"])
                    killed += 1
            after = sim.alive_count()
            structural_alive = sum(1 for ch in sim.chunks.values() if ch["alive"] and ch.get("structural", True))
            results["D"] = {
                "alive_before": before,
                "alive_after": after,
                "killed_base": killed,
                "structural_alive": structural_alive,
                "ok": killed > 0 and after < before and structural_alive > 0,
            }

    if args.scenario in ("F", "all") and args.type == "bridge":
        # Remove one pier → deck should lose support (chain precursor).
        sim = Sim(plan)
        piers = [c["id"] for c in plan["chunks"] if c.get("role") in ("foundation", "pillar") and c.get("anchored")]
        if not piers:
            piers = [c["id"] for c in plan["chunks"] if c.get("role") == "foundation"]
        before = sim.alive_count()
        if piers:
            sim.kill(piers[0])
        after = sim.alive_count()
        results["F"] = {"alive_before": before, "alive_after": after, "ok": after < before}

    if args.scenario in ("E", "all"):
        sim = Sim(plan)
        before = sim.alive_count()
        structural_before = sum(
            1 for c in sim.chunks.values() if c["alive"] and c.get("structural", True)
        )
        for fid in list(sim.anchors):
            sim.kill(fid)
        after = sim.alive_count()
        structural_after = sum(
            1 for c in sim.chunks.values() if c["alive"] and c.get("structural", True)
        )
        # Decorative leftovers (coping/tiles) may remain; structural mass must collapse.
        results["E"] = {
            "alive_before": before,
            "alive_after": after,
            "structural_before": structural_before,
            "structural_after": structural_after,
            "ok": structural_after == 0 or structural_after < max(1, structural_before) * 0.15,
        }

    summary = {"ok": all(v.get("ok") for v in results.values()), "type": args.type, "seed": args.seed, "results": results}
    print(json.dumps(summary, indent=2))
    return 0 if summary["ok"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
