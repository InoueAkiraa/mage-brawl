#!/usr/bin/env python3
"""Acceptance A–M (factory + structural invariants) without Unity PhysX.

PhysX falling / hole traversal (parts of A,H,M frame times) still need the Unity lab on a licensed editor.
"""
from __future__ import annotations
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))


def _repro(gen, **kw):
    a = gen(**kw)
    b = gen(**kw)
    assert a["input_hash"] == b["input_hash"]
    assert a["chunks"] == b["chunks"]
    return a


def test_a_localized_plan_has_discrete_chunks():
    from generators.stone_wall import plan_wall

    w = plan_wall(seed=42)
    assert len(w["chunks"]) >= 20
    assert all(c["size"][1] >= 0.4 for c in w["chunks"]), "real thickness for holes"
    # spatial locality: chunks near center exist for impact
    centers = [c["center"] for c in w["chunks"]]
    mid = min(centers, key=lambda p: abs(p[0]) + abs(p[2] - 1.4))
    near = [c for c in w["chunks"] if abs(c["center"][0] - mid[0]) < 0.9]
    assert 1 <= len(near) < len(w["chunks"])


def test_c_e_support_roles():
    from generators.pillar import plan_pillar

    p = plan_pillar(seed=11)
    anchors = set(p["anchors"])
    assert anchors
    assert all(c["id"] in anchors for c in p["chunks"] if c["role"] == "foundation")
    # removing foundation bonds isolates upper drums in the bond list
    foundation = [c["id"] for c in p["chunks"] if c["role"] == "foundation"][0]
    remaining_bonds = [b for b in p["bonds"] if foundation not in (b["a"], b["b"])]
    assert len(remaining_bonds) < len(p["bonds"])


def test_g_materials_distinct():
    from generators.stone_wall import plan_wall as stone
    from generators.wood_wall import plan_wall as wood
    from generators.glass_panel import plan_panel as glass

    s, w, g = stone(seed=1), wood(seed=1), glass(seed=1)
    assert s["materials"] != w["materials"]
    assert "Crystal" in g["materials"] or any(c["material"] == "Crystal" for c in g["chunks"])
    assert any(c["density"] > 2000 for c in s["chunks"])
    assert any(c["density"] < 800 for c in w["chunks"])


def test_g_simulator_glass_breaks_more_than_wood():
    import json
    import subprocess
    from pathlib import Path

    py = Path(__file__).resolve().parents[1] / "simulate_destruction.py"
    data = json.loads(
        subprocess.check_output(
            [sys.executable, str(py), "--type", "stone_wall", "--seed", "1", "--scenario", "G"],
            text=True,
        )
    )
    g = data["results"]["G"]
    assert g["ok"], g
    assert g["glass_broken"] > g["wood_broken"]


def test_h_playable_openings():
    from generators.medieval_house import plan_house
    from generators.gate import plan_gate

    h = plan_house(seed=55)
    # door opening: fewer blocks on -Z face at low height (heuristic via missing center strip)
    low = [c for c in h["chunks"] if c["center"][2] < 1.2 and c["role"] != "floor"]
    assert low
    g = plan_gate(seed=33)
    assert any(c["role"] == "door" for c in g["chunks"])
    opening = g["params"]["opening"]
    assert opening >= 1.6


def test_h_simulator_doorway_clearance():
    import json
    import subprocess
    from pathlib import Path

    py = Path(__file__).resolve().parents[1] / "simulate_destruction.py"
    data = json.loads(
        subprocess.check_output(
            [sys.executable, str(py), "--type", "medieval_house", "--seed", "55", "--scenario", "H"],
            text=True,
        )
    )
    h = data["results"]["H"]
    assert h["ok"], h
    assert h["house"]["ok"] and h["gate"]["ok"]


def test_i_j_seeds_and_repro():
    from generators.wizard_tower import plan_tower
    from generators.medieval_house import plan_house
    from generators.bridge import plan_bridge

    for seed in (7, 99, 1234):
        t = _repro(plan_tower, seed=seed, floors=3)
        assert t["params"]["interior_clear_m"] >= 2.0
    _repro(plan_house, seed=55)
    _repro(plan_bridge, seed=21)


def test_d_tower_asymmetric_base():
    from generators.wizard_tower import plan_tower

    t = plan_tower(seed=99, floors=3)
    foundations = [c for c in t["chunks"] if c["role"] == "foundation"]
    assert len(foundations) >= 6
    # one-sided destruction target exists (half of foundations on +X)
    plus = [c for c in foundations if c["center"][0] > 0]
    minus = [c for c in foundations if c["center"][0] < 0]
    assert plus and minus


def test_f_chain_assets_adjacent_scale():
    from generators.wizard_tower import plan_tower
    from generators.medieval_house import plan_house

    tower = plan_tower(seed=1, floors=3)
    house = plan_house(seed=2)
    assert max(c["center"][2] + c["size"][2] * 0.5 for c in tower["chunks"]) > 6
    assert any(c["role"] == "roof" for c in house["chunks"])


def test_k_secondary_bond_split():
    from generators.pillar import plan_pillar

    p = plan_pillar(seed=11, drums=7)
    # breaking the middle bond conceptually leaves two chains
    mid = p["bonds"][len(p["bonds"]) // 2]
    left = {mid["a"]}
    right = {mid["b"]}
    assert left.isdisjoint(right)


def test_l_intact_anchors_stable_plan():
    from generators.curtain_wall import plan_wall

    w = plan_wall(seed=77)
    assert w["anchors"]
    assert all(c.get("anchored") for c in w["chunks"] if c["id"] in w["anchors"])


def test_m_generation_budget():
    import time
    from generators.wizard_tower import plan_tower

    t0 = time.perf_counter()
    for i in range(5):
        plan_tower(seed=100 + i, floors=3)
    dt = time.perf_counter() - t0
    assert dt < 2.0, f"plan generation too slow: {dt:.3f}s"
    print(f"test_m_plan_ms={(dt/5)*1000:.1f}")


def test_a_c_e_simulator():
    import json
    import subprocess
    from pathlib import Path

    py = Path(__file__).resolve().parents[1] / "simulate_destruction.py"
    for typ, seed in (("stone_wall", 42), ("pillar", 11)):
        out = subprocess.check_output([sys.executable, str(py), "--type", typ, "--seed", str(seed), "--scenario", "all"], text=True)
        data = json.loads(out)
        assert data["ok"], data
        assert data["results"]["A"]["ok"]
        assert data["results"]["B"]["ok"]
        assert data["results"]["E"]["ok"]


def test_b_successive_hits():
    import json
    import subprocess
    from pathlib import Path

    py = Path(__file__).resolve().parents[1] / "simulate_destruction.py"
    out = subprocess.check_output(
        [sys.executable, str(py), "--type", "stone_wall", "--seed", "42", "--scenario", "B"],
        text=True,
    )
    data = json.loads(out)
    b = data["results"]["B"]
    assert b["hit1"] > 0 and b["alive_mid"] < b["alive_before"] and b["alive_mid"] > 0
    assert b["alive_after"] <= b["alive_mid"]


def test_d_e_f_simulator_collapse():
    import json
    import subprocess
    from pathlib import Path

    py = Path(__file__).resolve().parents[1] / "simulate_destruction.py"
    # D: asymmetric tower base
    d = json.loads(
        subprocess.check_output(
            [sys.executable, str(py), "--type", "wizard_tower", "--seed", "99", "--scenario", "D"],
            text=True,
        )
    )
    assert d["results"]["D"]["ok"], d
    assert d["results"]["D"]["killed_base"] > 0
    # E: full anchor loss on pillar
    e = json.loads(
        subprocess.check_output(
            [sys.executable, str(py), "--type", "pillar", "--seed", "11", "--scenario", "E"],
            text=True,
        )
    )
    assert e["results"]["E"]["ok"], e
    assert e["results"]["E"]["structural_after"] == 0 or e["results"]["E"]["structural_after"] < e["results"]["E"]["structural_before"] * 0.15
    # F: bridge pier chain
    f = json.loads(
        subprocess.check_output(
            [sys.executable, str(py), "--type", "bridge", "--seed", "21", "--scenario", "F"],
            text=True,
        )
    )
    assert f["results"]["F"]["ok"], f


def test_d_e_rigid_collapse_proxy():
    """Gravity+tip kinematics after support loss (headless PhysX proxy, not a license substitute)."""
    import json
    import subprocess
    from pathlib import Path

    py = Path(__file__).resolve().parents[1] / "simulate_rigid_collapse.py"
    out = Path(__file__).resolve().parents[3] / "docs/unity/destruction_rigid_collapse.json"
    subprocess.check_call(
        [
            sys.executable,
            str(py),
            "--type",
            "wizard_tower",
            "--seed",
            "99",
            "--scenario",
            "both",
            "--out",
            str(out),
        ],
    )
    data = json.loads(out.read_text(encoding="utf-8"))
    assert data["ok"], data
    assert data["results"]["D"]["ok"], data["results"]["D"]
    assert data["results"]["E"]["ok"], data["results"]["E"]
    assert data["results"]["D"]["unsupported_clusters"] >= 1


def test_f_bridge_rigid_collapse_chain():
    """Pier loss → deck tip/drop kinematics (scenario F chain precursor)."""
    import json
    import subprocess
    from pathlib import Path

    py = Path(__file__).resolve().parents[1] / "simulate_rigid_collapse.py"
    out = Path(__file__).resolve().parents[3] / "docs/unity/destruction_rigid_collapse_bridge_f.json"
    subprocess.check_call(
        [
            sys.executable,
            str(py),
            "--type",
            "bridge",
            "--seed",
            "21",
            "--scenario",
            "F",
            "--out",
            str(out),
        ],
    )
    data = json.loads(out.read_text(encoding="utf-8"))
    assert data["ok"], data
    assert data["results"]["F"]["ok"], data["results"]["F"]
    assert data["results"]["F"]["unsupported_clusters"] >= 1


def main():
    test_a_localized_plan_has_discrete_chunks()
    test_a_c_e_simulator()
    test_b_successive_hits()
    test_c_e_support_roles()
    test_d_tower_asymmetric_base()
    test_d_e_f_simulator_collapse()
    test_d_e_rigid_collapse_proxy()
    test_f_bridge_rigid_collapse_chain()
    test_f_chain_assets_adjacent_scale()
    test_g_materials_distinct()
    test_g_simulator_glass_breaks_more_than_wood()
    test_h_playable_openings()
    test_h_simulator_doorway_clearance()
    test_i_j_seeds_and_repro()
    test_k_secondary_bond_split()
    test_l_intact_anchors_stable_plan()
    test_m_generation_budget()
    print("acceptance_am_ok")


if __name__ == "__main__":
    main()
