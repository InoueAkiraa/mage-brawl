# Installs TripoSR in an isolated Python 3.11 venv (CPU build of PyTorch).
# The MX350 (2 GB VRAM) is below the ~6 GB TripoSR needs, so this setup uses the CPU.
# Requires: Python on PATH (any version, used only to install uv), git,
# Visual Studio 2022 with the C++ workload (torchmcubes compiles a C++ extension).
# Windows PowerShell 5.1 turns native stderr into errors, so failures are checked via exit codes.
$ErrorActionPreference = "Continue"
$root = $PSScriptRoot
$venv = Join-Path $root ".venv"
$repo = Join-Path $root "TripoSR"

function Invoke-Step([string]$label, [scriptblock]$cmd) {
    Write-Host "==> $label"
    & $cmd 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE -ne 0) { Write-Host "FAILED: $label (exit $LASTEXITCODE)"; exit 1 }
}

if (-not (Test-Path $repo)) {
    Invoke-Step "clone TripoSR" { git clone --depth 1 https://github.com/VAST-AI-Research/TripoSR.git $repo }
}

Invoke-Step "install uv" { python -m pip install --user --quiet --disable-pip-version-check uv }
Invoke-Step "install Python 3.11" { python -m uv python install 3.11 }
if (-not (Test-Path $venv)) { Invoke-Step "create venv" { python -m uv venv --python 3.11 $venv } }
$py = Join-Path $venv "Scripts\python.exe"

Invoke-Step "build tools" { python -m uv pip install --python $py pip setuptools wheel cmake ninja scikit-build-core pybind11 }
Invoke-Step "torch (CPU)" { python -m uv pip install --python $py torch torchvision --index-url https://download.pytorch.org/whl/cpu }

# requirements.txt minus torchmcubes (built below) and gradio (web UI, not needed).
Invoke-Step "TripoSR deps" {
    python -m uv pip install --python $py omegaconf==2.3.0 "Pillow>=10.1" einops==0.7.0 transformers==4.35.0 `
        trimesh==4.0.5 rembg onnxruntime huggingface-hub "imageio[ffmpeg]" xatlas==0.0.9 moderngl==5.10.0 `
        "numpy<2"   # trimesh 4.0.5 calls ndarray.ptp(), removed in NumPy 2
}

# torchmcubes: C++ extension compiled against the installed torch, inside the MSVC x64 environment.
$vcvars = "C:\Program Files\Microsoft Visual Studio\2022\Community\VC\Auxiliary\Build\vcvars64.bat"
$env:PATH = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer;$env:PATH"   # vcvars calls vswhere
Invoke-Step "torchmcubes (MSVC build)" {
    cmd /c "`"$vcvars`" >nul && `"$py`" -m pip install --no-build-isolation git+https://github.com/tatsy/torchmcubes.git"
}

Push-Location $repo
Invoke-Step "import check" { & $py -c "import torch, torchmcubes; from tsr.system import TSR; print('TripoSR ready, torch', torch.__version__)" }
Pop-Location
