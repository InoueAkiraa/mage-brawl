#!/usr/bin/env python3
"""Activate Unity Editor license on this machine (Personal-eligible accounts).

Does not store or commit secrets. License files stay out of git (.gitignore).

Unity 6 / Hub reality:
  - Modern Hub (incl. Microsoft Store) stores Personal as
    UnityEntitlementLicense.xml — NOT Unity_lic.ulf.
  - .ulf is the legacy serial / manual-activation format. Personal via Hub
    typically never creates C:\\ProgramData\\Unity\\Unity_lic.ulf.
  - MS Store Hub path (Windows):
      %LOCALAPPDATA%\\Packages\\UnityTechnologies.UnityHub_*\\LocalCache\\Local\\Unity\\licenses\\UnityEntitlementLicense.xml
  - Classic Windows non-Store: %LOCALAPPDATA%\\Unity\\licenses\\UnityEntitlementLicense.xml
  - Linux Editor Licensing Client:
      ~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml
  - Copying entitlement XML alone often fails headless (missing access token /
    machine binding). Prefer online activate with UNITY_EMAIL + UNITY_PASSWORD
    (optional UNITY_SERIAL for Pro/Plus/legacy Personal serial).
  - Official docs: CLI -serial activation is for Pro/named seats; Personal is
    Hub-first. Online login still works in practice for many Personal accounts.

Flows:
  status         — print whether the Editor has a valid license
  hub-hint       — print Personal Hub / entitlement / credential steps
  install-lic    — install .ulf OR UnityEntitlementLicense.xml (path / UNITY_LICENSE)
  apply          — alias of install-lic
  activate       — online activate via UNITY_EMAIL + UNITY_PASSWORD (+ UNITY_SERIAL)
  alf            — create .alf (Enterprise/Industry/legacy only; not Personal Hub)

Personal eligibility: https://unity.com/products/unity-personal
"""
from __future__ import annotations

import argparse
import base64
import os
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ARTIFACTS = Path("/opt/cursor/artifacts")
DEFAULT_ALF = ARTIFACTS / "Unity_v6000.3.30f1.alf"

# Legacy serial ULF location (Linux)
ULF_DIR = Path.home() / ".local/share/unity3d/Unity"
ULF_FILE = ULF_DIR / "Unity_lic.ulf"

# Modern entitlement location (Linux Licensing Client)
ENTITLEMENT_DIR = Path.home() / ".config/unity3d/Unity/licenses"
ENTITLEMENT_FILE = ENTITLEMENT_DIR / "UnityEntitlementLicense.xml"

DEFAULT_LICENSE_CANDIDATES = (
    ARTIFACTS / "UnityEntitlementLicense.xml",
    ARTIFACTS / "Unity_lic.ulf",
    ARTIFACTS / "Unity_v6000.3.30f1.ulf",
    ARTIFACTS / "Unity_v6.ulf",
    Path("/agent/UnityEntitlementLicense.xml"),
    Path("/agent/Unity_lic.ulf"),
    Path("/tmp/UnityEntitlementLicense.xml"),
    Path("/tmp/Unity_lic.ulf"),
    Path.home() / "Downloads" / "UnityEntitlementLicense.xml",
    Path.home() / "Downloads" / "Unity_lic.ulf",
    ENTITLEMENT_FILE,
    ULF_FILE,
)


def windows_hub_entitlement_paths() -> list[Path]:
    """Microsoft Store Hub + classic Windows Hub entitlement XML locations.

    Modern Personal never creates C:\\ProgramData\\Unity\\Unity_lic.ulf — the live
    file is UnityEntitlementLicense.xml (confirmed for Store Hub under Packages).
    """
    out: list[Path] = []
    local = os.environ.get("LOCALAPPDATA", "").strip()
    if not local:
        # Fall back to the conventional Windows profile path when unset (Linux CI).
        win_home = Path.home() / "AppData" / "Local"
        if win_home.is_dir():
            local = str(win_home)
    if not local:
        return out
    local_p = Path(local)
    classic = local_p / "Unity" / "licenses" / "UnityEntitlementLicense.xml"
    out.append(classic)
    packages = local_p / "Packages"
    if packages.is_dir():
        for hub in sorted(packages.glob("UnityTechnologies.UnityHub_*")):
            candidate = (
                hub
                / "LocalCache"
                / "Local"
                / "Unity"
                / "licenses"
                / "UnityEntitlementLicense.xml"
            )
            out.append(candidate)
            # Also accept any nested UnityEntitlementLicense.xml under that Hub package.
            if hub.is_dir():
                out.extend(sorted(hub.rglob("UnityEntitlementLicense.xml")))
    return out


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


def run_editor(args: list[str], log: Path, *, redact: list[str] | None = None) -> int:
    exe = unity_editor()
    log.parent.mkdir(parents=True, exist_ok=True)
    cmd = [str(exe), "-batchmode", "-nographics", "-quit", "-logfile", str(log), *args]
    printable = list(cmd)
    for secret in redact or []:
        if secret:
            printable = [p.replace(secret, "***") for p in printable]
    print("+", subprocess.list2cmdline(printable), flush=True)
    return subprocess.run(cmd).returncode


def license_ok(log_text: str) -> bool:
    if "No valid Unity Editor license found" in log_text:
        return False
    if "Found 0 entitlement groups and 0 free entitlements" in log_text:
        return False
    bad = (
        "No valid Unity Editor license found",
        "Failed to activate",
        "License activation failed",
        "Token not found in cache",
    )
    if any(b in log_text for b in bad):
        return False
    good = (
        "License activated successfully",
        "Successfully updated license",
        "entitlement groups and",
    )
    # "Found N entitlement groups" with N>0 is success; avoid matching the 0 case above.
    if "Found 0 entitlement" in log_text:
        return False
    if "entitlement groups and" in log_text and "Found 0" not in log_text:
        return True
    return any(g in log_text for g in good)


def print_personal_hint() -> None:
    print(
        "Unity Personal (Unity 6) — Hub moderno NÃO gera Unity_lic.ulf.\n"
        "O arquivo real é UnityEntitlementLicense.xml (entitlement).\n"
        "\n"
        "Windows Hub Microsoft Store:\n"
        "  %LOCALAPPDATA%\\Packages\\UnityTechnologies.UnityHub_*\\LocalCache\\Local\\Unity\\licenses\\UnityEntitlementLicense.xml\n"
        "Windows Hub clássico:\n"
        "  %LOCALAPPDATA%\\Unity\\licenses\\UnityEntitlementLicense.xml\n"
        "Linux Licensing Client:\n"
        "  ~/.config/unity3d/Unity/licenses/UnityEntitlementLicense.xml\n"
        "\n"
        "IMPORTANTE: só copiar o XML costuma falhar headless (sem access token).\n"
        "Preferido nesta VM — secrets de ambiente (não cole no chat):\n"
        "  UNITY_EMAIL + UNITY_PASSWORD  (+ UNITY_SERIAL se a conta tiver serial)\n"
        "  python3 tools/unity_pipeline/unity_personal_license.py activate\n"
        "\n"
        "Alternativa arquivo:\n"
        "  python3 tools/unity_pipeline/unity_personal_license.py install-lic --file /caminho/UnityEntitlementLicense.xml\n"
        "  # ou secret UNITY_LICENSE = conteúdo do XML/.ulf\n"
        "\n"
        "Depois: status → destruction_physx_gate.py\n"
        "PhysX local no Windows com Hub já logado também fecha A–M sem esta VM."
    )


def cmd_status() -> int:
    log = Path("/tmp/unity-license-status.log")
    code = run_editor([], log)
    text = log.read_text(encoding="utf-8", errors="replace") if log.is_file() else ""
    ok = license_ok(text) and "No valid Unity Editor license found" not in text
    print("UNITY_EDITOR", unity_editor())
    print("ENTITLEMENT_FILE", ENTITLEMENT_FILE, "exists=" + str(ENTITLEMENT_FILE.is_file()))
    print("ULF_FILE", ULF_FILE, "exists=" + str(ULF_FILE.is_file()))
    print("LICENSE", "OK" if ok else "MISSING")
    if not ok:
        print_personal_hint()
        return 1
    return 0 if code == 0 else code


def cmd_hub_hint() -> int:
    print_personal_hint()
    return 0


def looks_like_entitlement(data: bytes) -> bool:
    soft = data[:4096].lower()
    return b"entitlement" in soft or b"unityentitlementlicense" in soft


def looks_like_license_blob(data: bytes) -> bool:
    soft = data[:4096]
    return b"Unity" in soft or b"License" in soft or b"<" in soft or b"entitlement" in soft.lower()


def iter_license_candidates(explicit: Path | None = None) -> list[Path]:
    out: list[Path] = []
    if explicit is not None:
        out.append(explicit.expanduser())
    # Windows Hub entitlement first when present (Store Hub path user-confirmed).
    out.extend(windows_hub_entitlement_paths())
    out.extend(DEFAULT_LICENSE_CANDIDATES)
    if ARTIFACTS.is_dir():
        out.extend(sorted(ARTIFACTS.glob("*.ulf")))
        out.extend(sorted(ARTIFACTS.glob("*Entitlement*.xml")))
        out.extend(sorted(ARTIFACTS.glob("*License*.xml")))
    for extra in (Path("/tmp"), Path("/agent"), Path.home() / "Downloads"):
        if extra.is_dir():
            out.extend(sorted(extra.glob("Unity*.ulf")))
            out.extend(sorted(extra.glob("*lic*.ulf")))
            out.extend(sorted(extra.glob("*Entitlement*.xml")))
            out.extend(sorted(extra.glob("Unity*License*.xml")))
    seen: set[str] = set()
    unique: list[Path] = []
    for p in out:
        key = str(p.resolve()) if p.exists() else str(p)
        if key in seen:
            continue
        seen.add(key)
        unique.append(p)
    return unique


def resolve_license_bytes(explicit: Path | None) -> tuple[bytes, str]:
    env = os.environ.get("UNITY_LICENSE", "").strip()
    if env and explicit is None:
        if "<" not in env and Path(env).expanduser().is_file():
            path = Path(env).expanduser().resolve()
            return path.read_bytes(), str(path)
        if "<" not in env and " " not in env and len(env) > 64:
            try:
                decoded = base64.b64decode(env, validate=True)
                if looks_like_license_blob(decoded):
                    return decoded, "env:UNITY_LICENSE(base64)"
            except Exception:
                pass
        return env.encode("utf-8"), "env:UNITY_LICENSE"
    for c in iter_license_candidates(explicit):
        if c.is_file():
            return c.read_bytes(), str(c.resolve())
    raise SystemExit(
        "Nenhum UnityEntitlementLicense.xml / .ulf / UNITY_LICENSE.\n"
        "Hub Store Windows: ...\\UnityHub_*\\LocalCache\\Local\\Unity\\licenses\\UnityEntitlementLicense.xml\n"
        "Ou secrets UNITY_EMAIL+UNITY_PASSWORD → python3 tools/unity_pipeline/unity_personal_license.py activate"
    )


def cmd_install_lic(path: Path | None) -> int:
    data, source = resolve_license_bytes(path)
    if not looks_like_license_blob(data):
        raise SystemExit(f"Conteúdo não parece licença Unity (fonte={source})")

    ARTIFACTS.mkdir(parents=True, exist_ok=True)
    entitlement = looks_like_entitlement(data)
    if entitlement:
        ENTITLEMENT_DIR.mkdir(parents=True, exist_ok=True)
        ENTITLEMENT_FILE.write_bytes(data)
        (ARTIFACTS / "UnityEntitlementLicense.xml").write_bytes(data)
        print("INSTALLED", ENTITLEMENT_FILE, "from", source, "(entitlement xml)")
        # Entitlement files are not ingested via -manualLicenseFile (that path is ULF-only).
        print("NOTE: entitlement XML installed; headless still needs access token → prefer `activate`")
        return cmd_status()

    ULF_DIR.mkdir(parents=True, exist_ok=True)
    ULF_FILE.write_bytes(data)
    (ARTIFACTS / "Unity_lic.ulf").write_bytes(data)
    print("INSTALLED", ULF_FILE, "from", source, "(legacy ulf)")
    log = Path("/tmp/unity-apply-ulf.log")
    code = run_editor(["-manualLicenseFile", str(ULF_FILE)], log)
    print("MANUAL_INGEST exit=", code)
    return cmd_status()


def cmd_activate() -> int:
    """Online activation with account credentials from the environment."""
    email = os.environ.get("UNITY_EMAIL", "").strip()
    password = os.environ.get("UNITY_PASSWORD", "").strip()
    serial = os.environ.get("UNITY_SERIAL", "").strip()
    if not email or not password:
        print_personal_hint()
        raise SystemExit(
            "activate precisa de UNITY_EMAIL + UNITY_PASSWORD no ambiente "
            "(opcional UNITY_SERIAL). Não cole no chat — use o formulário seguro."
        )

    # Unity CLI: -serial with empty value activates named-user seat via login.
    # With UNITY_SERIAL set, pass the serial (Pro/Plus/legacy Personal F-…).
    args = ["-username", email, "-password", password, "-serial"]
    if serial:
        args.append(serial)
    log = Path("/tmp/unity-activate-online.log")
    code = run_editor(args, log, redact=[password, serial] if serial else [password])
    text = log.read_text(encoding="utf-8", errors="replace") if log.is_file() else ""
    print("ACTIVATE exit=", code)
    # Never dump password-bearing command; show license-relevant tail only.
    for line in text.splitlines()[-40:]:
        low = line.lower()
        if any(k in low for k in ("license", "entitlement", "activat", "error", "token", "serial")):
            print(line)
    return cmd_status()


def cmd_alf(out: Path) -> int:
    print(
        "AVISO: -createManualActivationFile / license.unity3d.com/manual NÃO ativa Unity Personal "
        "via Hub entitlement (só Enterprise/Industry assigned ou serial legado)."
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
    print("Portal (não-Personal entitlement): https://license.unity3d.com/manual")
    return 0


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__)
    sub = p.add_subparsers(dest="cmd", required=True)
    sub.add_parser("status", help="Check Editor license")
    sub.add_parser("hub-hint", help="Print Personal Hub entitlement / credential steps")
    sub.add_parser("activate", help="Online activate via UNITY_EMAIL + UNITY_PASSWORD")
    alf = sub.add_parser("alf", help="Create .alf (Enterprise/Industry/legacy only)")
    alf.add_argument("--out", type=Path, default=DEFAULT_ALF)
    install = sub.add_parser(
        "install-lic",
        help="Install UnityEntitlementLicense.xml or legacy .ulf (path / UNITY_LICENSE)",
    )
    install.add_argument("--file", "--ulf", dest="file", type=Path, default=None)
    apply = sub.add_parser("apply", help="Alias of install-lic")
    apply.add_argument("--file", "--ulf", dest="file", type=Path, default=None)
    a = p.parse_args()
    if a.cmd == "status":
        raise SystemExit(cmd_status())
    if a.cmd == "hub-hint":
        raise SystemExit(cmd_hub_hint())
    if a.cmd == "activate":
        raise SystemExit(cmd_activate())
    if a.cmd == "alf":
        raise SystemExit(cmd_alf(a.out))
    if a.cmd in ("install-lic", "apply"):
        raise SystemExit(cmd_install_lic(a.file))
    raise SystemExit(2)


if __name__ == "__main__":
    main()
