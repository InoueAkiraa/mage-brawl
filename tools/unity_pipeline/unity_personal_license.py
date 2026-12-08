#!/usr/bin/env python3
"""Activate Unity Editor license on this machine (Personal-eligible accounts).

Does not store or commit secrets. .ulf/.alf stay out of git (.gitignore).

Unity 6 reality (official docs):
  - Unity Personal: activate in Unity Hub (Licenses → Personal), then copy
    Unity_lic.ulf onto this VM. Manual ALF→ULF is NOT supported for Personal.
  - Enterprise / Industry assigned seats / legacy serial: ALF→ULF still works.

Flows:
  status       — print whether the Editor has a valid license
  install-lic  — install a Unity_lic.ulf (path or UNITY_LICENSE env contents)
  apply        — alias of install-lic (also tries -manualLicenseFile)
  alf          — create .alf (Enterprise/Industry/legacy only; not Personal)
  hub-hint     — print Personal Hub activation steps

Personal eligibility: https://unity.com/products/unity-personal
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
LICENSE_DIR = Path.home() / ".local/share/unity3d/Unity"
LICENSE_FILE = LICENSE_DIR / "Unity_lic.ulf"
DEFAULT_ULF_CANDIDATES = (
    ARTIFACTS / "Unity_lic.ulf",
    ARTIFACTS / "Unity_v6000.3.30f1.ulf",
    ARTIFACTS / "Unity_v6.ulf",
    Path.home() / "Downloads" / "Unity_lic.ulf",
    Path.home() / "Downloads" / "Unity_v6000.3.30f1.ulf",
    Path.home() / "Downloads" / "Unity_v6.ulf",
    LICENSE_FILE,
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
        return "License activated successfully" in log_text
    bad = (
        "No valid Unity Editor license found",
        "Failed to activate",
        "License activation failed",
    )
    return not any(b in log_text for b in bad)


def print_personal_hint() -> None:
    print(
        "Unity Personal (Unity 6): Hub é o caminho oficial — ALF→ULF manual NÃO serve para Personal.\n"
        "1) No desktop: Unity Hub → Sign in → Licenses → Add → Unity Personal\n"
        "2) Copie o arquivo de licença para esta VM:\n"
        "     Linux desktop: ~/.local/share/unity3d/Unity/Unity_lic.ulf\n"
        "     macOS: /Library/Application Support/Unity/Unity_lic.ulf\n"
        "     Windows: C:\\\\ProgramData\\\\Unity\\\\Unity_lic.ulf\n"
        "3) Nesta VM:\n"
        "     python3 tools/unity_pipeline/unity_personal_license.py install-lic --ulf /caminho/Unity_lic.ulf\n"
        "   ou defina o secret/env UNITY_LICENSE com o conteúdo do .ulf e rode install-lic.\n"
        "4) python3 tools/unity_pipeline/unity_personal_license.py status\n"
        "5) python3 tools/unity_pipeline/destruction_physx_gate.py"
    )


def cmd_status() -> int:
    log = Path("/tmp/unity-license-status.log")
    code = run_editor([], log)
    text = log.read_text(encoding="utf-8", errors="replace") if log.is_file() else ""
    ok = license_ok(text) and "No valid Unity Editor license found" not in text
    if "Found 0 entitlement groups and 0 free entitlements" in text:
        ok = False
    print("UNITY_EDITOR", unity_editor())
    print("LICENSE_FILE", LICENSE_FILE, "exists=" + str(LICENSE_FILE.is_file()))
    print("LICENSE", "OK" if ok else "MISSING")
    if not ok:
        print_personal_hint()
        return 1
    return 0 if code == 0 else code


def cmd_hub_hint() -> int:
    print_personal_hint()
    return 0


def resolve_ulf_bytes(explicit: Path | None) -> tuple[bytes, str]:
    env = os.environ.get("UNITY_LICENSE", "").strip()
    if env and (explicit is None or str(explicit) == ""):
        # Allow raw ULF XML/text from secret; normalize newlines.
        data = env.encode("utf-8") if not env.lstrip().startswith("\ufeff") else env.encode("utf-8")
        if "<" not in env and Path(env).expanduser().is_file():
            path = Path(env).expanduser().resolve()
            return path.read_bytes(), str(path)
        return data, "env:UNITY_LICENSE"
    if explicit:
        p = explicit.expanduser().resolve()
        if not p.is_file():
            raise SystemExit(f".ulf não encontrado: {p}")
        return p.read_bytes(), str(p)
    for c in DEFAULT_ULF_CANDIDATES:
        if c.is_file():
            return c.read_bytes(), str(c.resolve())
    raise SystemExit(
        "Nenhum .ulf / UNITY_LICENSE. Ative Personal no Hub, copie Unity_lic.ulf, "
        "ou passe --ulf /caminho/Unity_lic.ulf"
    )


def cmd_install_lic(ulf: Path | None) -> int:
    data, source = resolve_ulf_bytes(ulf)
    if b"Unity" not in data and b"License" not in data and b"<" not in data:
        raise SystemExit(f"Conteúdo não parece um .ulf válido (fonte={source})")
    LICENSE_DIR.mkdir(parents=True, exist_ok=True)
    LICENSE_FILE.write_bytes(data)
    # Also park a copy in artifacts for operators.
    ARTIFACTS.mkdir(parents=True, exist_ok=True)
    (ARTIFACTS / "Unity_lic.ulf").write_bytes(data)
    print("INSTALLED", LICENSE_FILE, "from", source)
    # Best-effort Editor ingest (works for some license shapes; Personal usually just needs the file).
    log = Path("/tmp/unity-apply-ulf.log")
    code = run_editor(["-manualLicenseFile", str(LICENSE_FILE)], log)
    text = log.read_text(encoding="utf-8", errors="replace") if log.is_file() else ""
    print("MANUAL_INGEST exit=", code)
    return cmd_status()


def cmd_alf(out: Path) -> int:
    print(
        "AVISO: -createManualActivationFile / license.unity3d.com/manual NÃO ativa Unity Personal "
        "(só Enterprise/Industry assigned ou serial legado)."
    )
    out = out.expanduser().resolve()
    out.parent.mkdir(parents=True, exist_ok=True)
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
        alfs = sorted(Path.home().glob("Unity_v*.alf")) + sorted(Path("/tmp").glob("Unity_v*.alf"))
    if not alfs:
        tail = log.read_text(encoding="utf-8", errors="replace")[-2000:] if log.is_file() else ""
        raise SystemExit(f"ALF não gerado (exit={code}). Log:\n{tail}")
    shutil.copy2(alfs[0], out)
    print("ALF", out)
    print("Portal (não-Personal): https://license.unity3d.com/manual")
    return 0


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__)
    sub = p.add_subparsers(dest="cmd", required=True)
    sub.add_parser("status", help="Check Editor license")
    sub.add_parser("hub-hint", help="Print Personal Hub → Unity_lic.ulf steps")
    alf = sub.add_parser("alf", help="Create .alf (Enterprise/Industry/legacy only)")
    alf.add_argument("--out", type=Path, default=DEFAULT_ALF)
    install = sub.add_parser("install-lic", help="Install Unity_lic.ulf from path or UNITY_LICENSE")
    install.add_argument("--ulf", type=Path, default=None)
    apply = sub.add_parser("apply", help="Alias of install-lic")
    apply.add_argument("--ulf", type=Path, default=None)
    a = p.parse_args()
    if a.cmd == "status":
        raise SystemExit(cmd_status())
    if a.cmd == "hub-hint":
        raise SystemExit(cmd_hub_hint())
    if a.cmd == "alf":
        raise SystemExit(cmd_alf(a.out))
    if a.cmd in ("install-lic", "apply"):
        raise SystemExit(cmd_install_lic(a.ulf))
    raise SystemExit(2)


if __name__ == "__main__":
    main()
