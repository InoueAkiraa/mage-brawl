#!/usr/bin/env python3
"""Activate Unity Personal on this machine (eligible accounts only).

Does not store or commit secrets. .ulf/.alf stay out of git (.gitignore).

Flows:
  status  — print whether the Editor has a valid license
  alf     — write a manual activation request (.alf) for license.unity3d.com
  apply   — install a .ulf returned by Unity after manual activation

Personal eligibility: https://unity.com/products/unity-personal
Manual portal: https://license.unity3d.com/manual
"""
from __future__ import annotations

import argparse
import os
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ARTIFACTS = Path("/opt/cursor/artifacts")
DEFAULT_ALF = ARTIFACTS / "Unity_v6000.3.30f1.alf"
DEFAULT_ULF_CANDIDATES = (
    ARTIFACTS / "Unity_v6000.3.30f1.ulf",
    ARTIFACTS / "Unity_v6.ulf",
    Path.home() / "Downloads" / "Unity_v6000.3.30f1.ulf",
    Path.home() / "Downloads" / "Unity_v6.ulf",
)


def unity_editor() -> Path:
    env = os.environ.get("UNITY_EDITOR")
    if env:
        p = Path(env).expanduser()
        if p.is_file():
            return p
        raise SystemExit(f"UNITY_EDITOR aponta para arquivo inexistente: {env}")
    version = (ROOT / "unity/ProjectSettings/ProjectVersion.txt").read_text().splitlines()[0].split(": ")[1]
    candidates = [
        shutil.which("Unity"),
        f"/opt/unity/editors/{version}/Editor/Unity",
        f"/opt/Unity/Hub/Editor/{version}/Editor/Unity",
        str(Path.home() / f"Unity/Hub/Editor/{version}/Editor/Unity"),
        # Debian/Ubuntu Hub layout used on this cloud image (no nested Editor/).
        str(Path.home() / f"Unity/Hub/Editor/{version}/Unity"),
        f"/Applications/Unity/Hub/Editor/{version}/Unity.app/Contents/MacOS/Unity",
        str(Path(os.environ.get("ProgramFiles", "C:/Program Files")) / f"Unity/Hub/Editor/{version}/Editor/Unity.exe"),
    ]
    for c in candidates:
        if c and Path(c).is_file():
            return Path(c)
    raise SystemExit("Unity Editor 6000.3.30f1 não encontrado. Instale via Hub ou defina UNITY_EDITOR.")


def run_editor(args: list[str], log: Path) -> int:
    exe = unity_editor()
    log.parent.mkdir(parents=True, exist_ok=True)
    cmd = [str(exe), "-batchmode", "-nographics", "-quit", "-logfile", str(log), *args]
    print("+", subprocess.list2cmdline(cmd), flush=True)
    return subprocess.run(cmd).returncode


def license_ok(log_text: str) -> bool:
    if "No valid Unity Editor license found" in log_text:
        return False
    if "Found 0 entitlement groups and 0 free entitlements" in log_text and "Successfully updated license" not in log_text:
        # 404 entitlement with no later success still means unlicensed.
        return "No valid Unity Editor license found" not in log_text and "License activated successfully" in log_text
    bad = (
        "No valid Unity Editor license found",
        "Failed to activate",
        "License activation failed",
    )
    return not any(b in log_text for b in bad)


def cmd_status() -> int:
    log = Path("/tmp/unity-license-status.log")
    code = run_editor([], log)
    text = log.read_text(encoding="utf-8", errors="replace") if log.is_file() else ""
    ok = license_ok(text) and "No valid Unity Editor license found" not in text
    # Entitlement 404 is the usual unlicensed cloud signal.
    if "Found 0 entitlement groups and 0 free entitlements" in text:
        ok = False
    print("UNITY_EDITOR", unity_editor())
    print("LICENSE", "OK" if ok else "MISSING")
    if not ok:
        print(
            "Ative Personal (conta elegível): Hub → Licenses → Personal,\n"
            "ou: python3 tools/unity_pipeline/unity_personal_license.py alf\n"
            "    → https://license.unity3d.com/manual → devolva o .ulf → apply"
        )
        return 1
    return 0 if code == 0 else code


def cmd_alf(out: Path) -> int:
    out = out.expanduser().resolve()
    out.parent.mkdir(parents=True, exist_ok=True)
    # Unity writes Unity_v*.alf into the current working directory.
    work = Path("/tmp/unity-alf-work")
    if work.exists():
        shutil.rmtree(work)
    work.mkdir(parents=True)
    log = Path("/tmp/unity-create-alf.log")
    prev = Path.cwd()
    try:
        os.chdir(work)
        code = run_editor(["-createManualActivationFile"], log)
    finally:
        os.chdir(prev)
    alfs = sorted(work.glob("Unity_v*.alf"))
    if not alfs:
        # Sometimes Unity writes next to the binary or into $HOME.
        alfs = sorted(Path.home().glob("Unity_v*.alf")) + sorted(Path("/tmp").glob("Unity_v*.alf"))
    if not alfs:
        tail = log.read_text(encoding="utf-8", errors="replace")[-2000:] if log.is_file() else ""
        raise SystemExit(f"ALF não gerado (exit={code}). Log:\n{tail}")
    shutil.copy2(alfs[0], out)
    print("ALF", out)
    print("Envie este arquivo em https://license.unity3d.com/manual (login Unity ID).")
    print("Baixe o .ulf e rode: python3 tools/unity_pipeline/unity_personal_license.py apply --ulf /caminho/arquivo.ulf")
    return 0


def resolve_ulf(explicit: Path | None) -> Path:
    if explicit:
        p = explicit.expanduser().resolve()
        if not p.is_file():
            raise SystemExit(f".ulf não encontrado: {p}")
        return p
    for c in DEFAULT_ULF_CANDIDATES:
        if c.is_file():
            return c.resolve()
    raise SystemExit(
        "Nenhum .ulf encontrado. Coloque em /opt/cursor/artifacts/Unity_v6000.3.30f1.ulf "
        "ou passe --ulf /caminho/arquivo.ulf"
    )


def cmd_apply(ulf: Path | None) -> int:
    path = resolve_ulf(ulf)
    log = Path("/tmp/unity-apply-ulf.log")
    code = run_editor(["-manualLicenseFile", str(path)], log)
    text = log.read_text(encoding="utf-8", errors="replace") if log.is_file() else ""
    ok = "No valid Unity Editor license found" not in text and (
        "License updated successfully" in text
        or "License activated successfully" in text
        or "Successfully updated license" in text
        or "Found 0 entitlement groups" not in text
    )
    print("ULF", path)
    print("APPLY", "OK" if ok else "FAILED", f"exit={code}")
    if not ok:
        print(text[-2500:])
        return 1
    return cmd_status()


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__)
    sub = p.add_subparsers(dest="cmd", required=True)
    sub.add_parser("status", help="Check Editor license")
    alf = sub.add_parser("alf", help="Create manual activation .alf")
    alf.add_argument("--out", type=Path, default=DEFAULT_ALF)
    apply = sub.add_parser("apply", help="Install .ulf from license.unity3d.com")
    apply.add_argument("--ulf", type=Path, default=None)
    a = p.parse_args()
    if a.cmd == "status":
        raise SystemExit(cmd_status())
    if a.cmd == "alf":
        raise SystemExit(cmd_alf(a.out))
    if a.cmd == "apply":
        raise SystemExit(cmd_apply(a.ulf))
    raise SystemExit(2)


if __name__ == "__main__":
    main()
