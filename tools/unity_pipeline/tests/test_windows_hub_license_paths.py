#!/usr/bin/env python3
"""Windows Store Hub entitlement discovery (UnityEntitlementLicense.xml, not .ulf)."""
from __future__ import annotations

import importlib.util
import os
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
MOD_PATH = ROOT / "tools/unity_pipeline/unity_personal_license.py"


def load_mod():
    spec = importlib.util.spec_from_file_location("unity_personal_license", MOD_PATH)
    assert spec and spec.loader
    mod = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = mod
    spec.loader.exec_module(mod)
    return mod


def test_store_hub_entitlement_discovered(tmp_path: Path | None = None):
    mod = load_mod()
    with tempfile.TemporaryDirectory() as td:
        local = Path(td)
        hub = local / "Packages" / "UnityTechnologies.UnityHub_2vrhnee42bhxm"
        lic_dir = hub / "LocalCache" / "Local" / "Unity" / "licenses"
        lic_dir.mkdir(parents=True)
        lic = lic_dir / "UnityEntitlementLicense.xml"
        lic.write_text("<UnityEntitlementLicense/>\n", encoding="utf-8")
        prev = os.environ.get("LOCALAPPDATA")
        os.environ["LOCALAPPDATA"] = str(local)
        try:
            found = mod.windows_hub_entitlement_paths()
            assert lic in found, found
            candidates = mod.iter_license_candidates()
            assert any(p.resolve() == lic.resolve() for p in candidates if p.exists()), candidates[:12]
        finally:
            if prev is None:
                os.environ.pop("LOCALAPPDATA", None)
            else:
                os.environ["LOCALAPPDATA"] = prev


def test_classic_hub_entitlement_listed():
    mod = load_mod()
    with tempfile.TemporaryDirectory() as td:
        local = Path(td)
        classic = local / "Unity" / "licenses" / "UnityEntitlementLicense.xml"
        classic.parent.mkdir(parents=True)
        classic.write_text("<UnityEntitlementLicense/>\n", encoding="utf-8")
        prev = os.environ.get("LOCALAPPDATA")
        os.environ["LOCALAPPDATA"] = str(local)
        try:
            found = mod.windows_hub_entitlement_paths()
            assert classic in found, found
        finally:
            if prev is None:
                os.environ.pop("LOCALAPPDATA", None)
            else:
                os.environ["LOCALAPPDATA"] = prev


if __name__ == "__main__":
    test_store_hub_entitlement_discovered()
    test_classic_hub_entitlement_listed()
    print("ok")
