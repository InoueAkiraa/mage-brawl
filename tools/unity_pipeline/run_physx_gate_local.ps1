# Run Destruction PhysX gate on Windows with Unity Personal already active in Hub
# (Microsoft Store Hub is fine — license is UnityEntitlementLicense.xml, not .ulf).
# Store Hub path:
#   %LOCALAPPDATA%\Packages\UnityTechnologies.UnityHub_*\LocalCache\Local\Unity\licenses\UnityEntitlementLicense.xml
# From repo root:
#   powershell -ExecutionPolicy Bypass -File tools/unity_pipeline/run_physx_gate_local.ps1
$ErrorActionPreference = "Stop"
$Root = Resolve-Path (Join-Path $PSScriptRoot "../..")
Set-Location $Root

function Find-UnityEditor6000 {
  if ($env:UNITY_EDITOR -and (Test-Path $env:UNITY_EDITOR)) {
    return $env:UNITY_EDITOR
  }
  $version = "6000.3.30f1"
  $candidates = @(
    "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe",
    "${env:ProgramFiles(x86)}\Unity\Hub\Editor\$version\Editor\Unity.exe",
    "$env:LOCALAPPDATA\Programs\Unity\Hub\Editor\$version\Editor\Unity.exe",
    "$env:LOCALAPPDATA\Unity\Hub\Editor\$version\Editor\Unity.exe"
  )
  foreach ($c in $candidates) {
    if ($c -and (Test-Path $c)) { return $c }
  }
  # Hub may install under any drive; search shallow Hub Editor folders.
  $hubRoots = @(
    "$env:ProgramFiles\Unity\Hub\Editor",
    "${env:ProgramFiles(x86)}\Unity\Hub\Editor",
    "$env:LOCALAPPDATA\Programs\Unity\Hub\Editor"
  ) | Where-Object { $_ -and (Test-Path $_) }
  foreach ($hub in $hubRoots) {
    $hit = Get-ChildItem -Path $hub -Filter "Unity.exe" -Recurse -ErrorAction SilentlyContinue |
      Where-Object { $_.FullName -match [regex]::Escape($version) } |
      Select-Object -First 1
    if ($hit) { return $hit.FullName }
  }
  return $null
}

$Editor = Find-UnityEditor6000
if (-not $Editor) {
  Write-Error "Set UNITY_EDITOR to Unity 6000.3.30f1\Editor\Unity.exe (Hub Personal already logged in)."
}
$env:UNITY_EDITOR = $Editor
Write-Host "UNITY_EDITOR=$Editor"

$storeLic = Get-ChildItem -Path "$env:LOCALAPPDATA\Packages" -Filter "UnityEntitlementLicense.xml" -Recurse -ErrorAction SilentlyContinue |
  Where-Object { $_.FullName -match "UnityTechnologies\.UnityHub_" } |
  Select-Object -First 1
if ($storeLic) {
  Write-Host "Store Hub entitlement: $($storeLic.FullName)"
} else {
  $classic = Join-Path $env:LOCALAPPDATA "Unity\licenses\UnityEntitlementLicense.xml"
  if (Test-Path $classic) { Write-Host "Classic Hub entitlement: $classic" }
}

python tools/unity_pipeline/unity_personal_license.py status
python tools/unity_pipeline/destruction_physx_gate.py
if ($LASTEXITCODE -ne 0) {
  Write-Error "PhysX gate failed (exit $LASTEXITCODE). Fix tests/license then re-run."
}
Write-Host "OK — commit docs/unity/destruction_lab_suite_t.json + destruction_test_m_physx*.json if green"
