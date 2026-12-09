# Run Destruction PhysX gate on Windows with Unity Personal already active in Hub
# (Microsoft Store Hub is fine - license is UnityEntitlementLicense.xml, not .ulf).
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

# Prefer the exact Store Hub entitlement path (UnityEntitlementLicense.xml - not .ulf).
$storeLic = $null
$storeExact = Get-ChildItem -Path "$env:LOCALAPPDATA\Packages" -Directory -Filter "UnityTechnologies.UnityHub_*" -ErrorAction SilentlyContinue |
  ForEach-Object {
    $p = Join-Path $_.FullName "LocalCache\Local\Unity\licenses\UnityEntitlementLicense.xml"
    if (Test-Path $p) { Get-Item $p }
  } |
  Select-Object -First 1
if ($storeExact) {
  $storeLic = $storeExact
} else {
  $storeLic = Get-ChildItem -Path "$env:LOCALAPPDATA\Packages" -Filter "UnityEntitlementLicense.xml" -Recurse -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -match "UnityTechnologies\.UnityHub_" } |
    Select-Object -First 1
}
if ($storeLic) {
  Write-Host "Store Hub entitlement: $($storeLic.FullName)"
  if (-not $env:UNITY_LICENSE) {
    $env:UNITY_LICENSE = $storeLic.FullName
    Write-Host "UNITY_LICENSE=$($env:UNITY_LICENSE)"
  }
} else {
  $classic = Join-Path $env:LOCALAPPDATA "Unity\licenses\UnityEntitlementLicense.xml"
  if (Test-Path $classic) {
    Write-Host "Classic Hub entitlement: $classic"
    if (-not $env:UNITY_LICENSE) {
      $env:UNITY_LICENSE = $classic
      Write-Host "UNITY_LICENSE=$($env:UNITY_LICENSE)"
    }
  } else {
    Write-Host "No UnityEntitlementLicense.xml found under Packages or Local\Unity\licenses - Hub must be signed in with Personal."
  }
}

python tools/unity_pipeline/unity_personal_license.py status
if ($LASTEXITCODE -ne 0) {
  Write-Error "Unity Editor license not active. Open Hub (Microsoft Store ok), confirm Personal, then re-run. No .ulf required."
}
python tools/unity_pipeline/destruction_physx_gate.py
if ($LASTEXITCODE -ne 0) {
  Write-Error "PhysX gate failed (exit $LASTEXITCODE). Fix tests/license then re-run."
}
Write-Host "OK - PhysX gate green. Commit these artifacts (proxy:false / physx:true required):"
$artifacts = @(
  "docs/unity/destruction_lab_suite_t.json",
  "docs/unity/destruction_test_m_physx.json",
  "docs/unity/destruction_test_m_physx_metrics.json",
  "docs/unity/destruction_physx_readiness.json",
  "docs/unity/destruction_goal_audit.json",
  "docs/unity/destruction_goal_audit.md",
  "art-review/unity-migration/editmode.xml",
  "art-review/unity-migration/playmode.xml"
)
foreach ($a in $artifacts) {
  if (Test-Path $a) { Write-Host "  present  $a" } else { Write-Host "  MISSING  $a" }
}
Write-Host "git add the present files above, commit, and push cursor/destructible-factory-d752"
