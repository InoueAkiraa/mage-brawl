# Run Destruction PhysX gate on Windows with Unity Personal already active in Hub
# (Microsoft Store Hub is fine — license is UnityEntitlementLicense.xml, not .ulf).
# Store Hub path:
#   %LOCALAPPDATA%\Packages\UnityTechnologies.UnityHub_*\LocalCache\Local\Unity\licenses\UnityEntitlementLicense.xml
# From repo root:
#   powershell -ExecutionPolicy Bypass -File tools/unity_pipeline/run_physx_gate_local.ps1
$ErrorActionPreference = "Stop"
$Root = Resolve-Path (Join-Path $PSScriptRoot "../..")
Set-Location $Root

if ($env:UNITY_EDITOR -and (Test-Path $env:UNITY_EDITOR)) {
  $Editor = $env:UNITY_EDITOR
} else {
  $candidates = @(
    "$env:ProgramFiles\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe",
    "${env:ProgramFiles(x86)}\Unity\Hub\Editor\6000.3.30f1\Editor\Unity.exe"
  )
  $Editor = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $Editor) {
  Write-Error "Set UNITY_EDITOR to Unity 6000.3.30f1\Editor\Unity.exe"
}
$env:UNITY_EDITOR = $Editor

python tools/unity_pipeline/unity_personal_license.py status
python tools/unity_pipeline/destruction_physx_gate.py
Write-Host "OK — commit docs/unity/destruction_lab_suite_t.json + destruction_test_m_physx*.json if green"
