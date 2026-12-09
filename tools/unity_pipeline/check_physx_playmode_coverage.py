#!/usr/bin/env python3
"""Headless: PlayMode DestructionLabSmoke must declare PhysX acceptance tests A–M + T.

Does not run Unity — only verifies the licensed gate's test surface is present so
PhysX proof can land on the first licensed Editor run.
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SMOKE = ROOT / "unity/Assets/BrawlArcano/Tests/PlayMode/DestructionLabSmoke.cs"

REQUIRED = (
    "TestA_LocalizedHoleRemovesOnlyNearbyChunks",
    "TestB_SuccessiveHitsAccumulate",
    "TestC_KillFoundationDropsStack",
    "TestD_AsymmetricBaseTipCreatesUnsupportedSide",
    "TestE_FullFoundationLossCollapses",
    "TestF_SecondaryImpactRelayPresentOnDebris",
    "TestF_TowerDebrisDamagesNeighborHouse",
    "TestG_GlassBreaksMoreThanStone",
    "TestH_DoorClearanceHoleIsPlayable",
    "TestH_ImpactHoleOpensThroughChunkColliders",
    "TestA_LabShotRouterOpensLocalizedHole",
    "TestI_ProceduralBlocksUseStableDamageIds",
    "TestJ_IdenticalLayoutsReproduceChunkCounts",
    "TestK_ClusterSecondaryFractureComponentAttaches",
    "TestL_IntactDoesNotSpontaneouslyCollapse",
    "TestM_MetricsSampleAndExportJson",
    "TestT_LabAcceptanceSuiteExportsJson",
)


def main() -> int:
    if not SMOKE.is_file():
        print("MISSING", SMOKE, file=sys.stderr)
        return 1
    text = SMOKE.read_text(encoding="utf-8", errors="replace")
    missing = [name for name in REQUIRED if not re.search(rf"\b{re.escape(name)}\b", text)]
    if missing:
        print("PLAYMODE_PHYSX_COVERAGE_MISSING", missing, file=sys.stderr)
        return 1
    # Suite T must assert physx:true / proxy:false in exported JSON (gate rejects proxy).
    # C# source stores the needle as \"physx\": true inside a string literal.
    if 'physx\\": true' not in text and 'physx": true' not in text and '"physx": true' not in text:
        print("PLAYMODE_PHYSX_FLAG_ASSERT_MISSING", file=sys.stderr)
        return 1
    if 'proxy\\": false' not in text and 'proxy": false' not in text and '"proxy": false' not in text:
        print("PLAYMODE_PROXY_FALSE_ASSERT_MISSING", file=sys.stderr)
        return 1
    print("playmode_physx_coverage_ok", len(REQUIRED))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
