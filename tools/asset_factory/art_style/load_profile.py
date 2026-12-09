"""Load ArtStyleProfile JSON for generators."""
from __future__ import annotations
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
DEFAULT = Path(__file__).with_name("citadel_profile.json")


def load(path: Path | None = None) -> dict:
    p = Path(path) if path else DEFAULT
    data = json.loads(p.read_text(encoding="utf-8"))
    assert data.get("schema_version") == 1, data.get("schema_version")
    assert "palette_srgb" in data
    return data


def srgb_to_linear(hx: str):
    hx = hx.lstrip("#")
    def lin(c):
        x = int(c, 16) / 255.0
        return x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4
    return tuple(lin(hx[i : i + 2]) for i in (0, 2, 4)) + (1.0,)
