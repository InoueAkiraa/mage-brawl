#!/usr/bin/env bash
# Run Destruction PhysX gate on a machine with Unity Personal already active
# (Hub logged in — Windows Store Hub / classic / Linux; entitlement XML not .ulf).
# Writes A–M artifacts
# into docs/unity/ for the cloud agent / PR to pick up.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT"

if [[ -n "${UNITY_EDITOR:-}" ]]; then
  EDITOR="$UNITY_EDITOR"
elif [[ -x "$HOME/Unity/Hub/Editor/6000.3.30f1/Unity" ]]; then
  EDITOR="$HOME/Unity/Hub/Editor/6000.3.30f1/Unity"
elif [[ -x "$HOME/Unity/Hub/Editor/6000.3.30f1/Editor/Unity" ]]; then
  EDITOR="$HOME/Unity/Hub/Editor/6000.3.30f1/Editor/Unity"
else
  echo "Set UNITY_EDITOR to your Unity 6000.3.30f1 binary" >&2
  exit 1
fi
export UNITY_EDITOR="$EDITOR"

python3 tools/unity_pipeline/unity_personal_license.py status
python3 tools/unity_pipeline/destruction_physx_gate.py
echo "OK — PhysX gate green. Commit these artifacts (proxy:false / physx:true required):"
for a in \
  docs/unity/destruction_lab_suite_t.json \
  docs/unity/destruction_test_m_physx.json \
  docs/unity/destruction_test_m_physx_metrics.json \
  docs/unity/destruction_physx_readiness.json \
  docs/unity/destruction_goal_audit.json \
  docs/unity/destruction_goal_audit.md \
  art-review/unity-migration/editmode.xml \
  art-review/unity-migration/playmode.xml
do
  if [[ -e "$a" ]]; then echo "  present  $a"; else echo "  MISSING  $a"; fi
done
echo "git add the present files above, commit, and push cursor/destructible-factory-d752"
