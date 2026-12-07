# Prop opcional via TripoSR. O cliente jogável é Unity — importe o GLB pelo unity_pipeline.
# Image -> 3D prop for the arena, with TripoSR on the CPU.
#
#   .\make_prop.ps1 -Image ..\..\art\column.png -Name column          # replaces every column's look
#   (structure kinds: tower, column, wall, statue, crystal)
#   .\make_prop.ps1 -Image ..\..\art\crystal.png -Name crystal -Deco  # floating decoration
#
# Output: assets/props/<Name>.glb (or props/deco/). Open the Unity import once so the GLB
# gets imported; the arena loads it on the next run. Mesh colors are per-vertex.
# Best input: one object, centered, plain background, roughly front/three-quarter view.
param(
    [Parameter(Mandatory = $true)][string]$Image,
    [Parameter(Mandatory = $true)][string]$Name,
    [switch]$Deco,
    [int]$Resolution = 192,        # marching-cubes grid: 256 = finer but slower on CPU
    [switch]$KeepBackground        # skip background removal (image already has transparency)
)
$ErrorActionPreference = "Continue"
$root = $PSScriptRoot
$py = Join-Path $root ".venv\Scripts\python.exe"
$repo = Join-Path $root "TripoSR"
if (-not (Test-Path $py)) { Write-Host "Run setup.ps1 first."; exit 1 }

$imagePath = (Resolve-Path $Image).Path
$work = Join-Path $root "output\$Name"
New-Item -ItemType Directory -Force $work | Out-Null

$runArgs = @("run.py", $imagePath, "--device", "cpu", "--model-save-format", "glb",
             "--mc-resolution", "$Resolution", "--output-dir", $work)
if ($KeepBackground) { $runArgs += "--no-remove-bg" }

Push-Location $repo
$sw = [Diagnostics.Stopwatch]::StartNew()
& $py @runArgs 2>&1 | ForEach-Object { "$_" }
$code = $LASTEXITCODE
Pop-Location
if ($code -ne 0) { Write-Host "TripoSR failed (exit $code)"; exit $code }

$mesh = Join-Path $work "0\mesh.glb"
$destDir = Join-Path $root "..\..\client\assets\props"
if ($Deco) { $destDir = Join-Path $destDir "deco" }
New-Item -ItemType Directory -Force $destDir | Out-Null
$dest = Join-Path $destDir "$Name.glb"
Copy-Item $mesh $dest -Force
Write-Host ("Prop saved: {0} ({1:N0} KB, {2:N0}s)" -f (Resolve-Path $dest), ((Get-Item $dest).Length / 1KB), $sw.Elapsed.TotalSeconds)
