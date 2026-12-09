#!/usr/bin/env python3
"""PhysX gate must reject headless Suite T proxy artifacts."""
from __future__ import annotations

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from destruction_physx_gate import suite_physx_ok  # noqa: E402


def test_rejects_proxy_even_when_failed_zero():
    assert not suite_physx_ok(
        {
            "schema": "destruction.lab_suite_t.v1",
            "proxy": True,
            "physx": False,
            "failed": 0,
            "passed": 13,
        }
    )


def test_rejects_physx_false():
    assert not suite_physx_ok(
        {
            "schema": "destruction.lab_suite_t.v1",
            "proxy": False,
            "physx": False,
            "failed": 0,
        }
    )


def test_rejects_failures():
    assert not suite_physx_ok(
        {
            "schema": "destruction.lab_suite_t.v1",
            "proxy": False,
            "physx": True,
            "failed": 1,
        }
    )


def test_accepts_lab_physx_suite():
    assert suite_physx_ok(
        {
            "schema": "destruction.lab_suite_t.v1",
            "method": "DestructionLaboratory.RunAcceptanceSuite",
            "proxy": False,
            "physx": True,
            "failed": 0,
            "passed": 13,
        }
    )


if __name__ == "__main__":
    test_rejects_proxy_even_when_failed_zero()
    test_rejects_physx_false()
    test_rejects_failures()
    test_accepts_lab_physx_suite()
    print("test_physx_gate_suite_ok")
