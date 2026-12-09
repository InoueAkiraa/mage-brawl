"""Compile authored assemblies against real installed Unity and official template references.
Not an Editor import, shader compile, Unity license activation or Unity test run.
Outputs only validation DLLs in art-review; never modifies Unity installation."""
import os, subprocess, pathlib, sys, glob
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
def main(editor_data=None,dotnet=None):
    if not editor_data:
        from pipeline import unity_path
        exe=unity_path()
        if not exe:raise SystemExit("Unity Editor required")
        p=Path(exe);editor_data=p.parent/"Data"
        if not editor_data.exists():editor_data=p.parent.parent/"Contents"
    data=Path(editor_data)
    dotnet=dotnet or os.environ.get("DOTNET") or str(Path.home()/".local/dotnet/dotnet")
    if not Path(dotnet).exists():
        import shutil
        dotnet=shutil.which("dotnet")
    if not dotnet:raise SystemExit("Install .NET SDK")
    sdk=subprocess.check_output([dotnet,"--list-sdks"],text=True).splitlines()[-1]
    version,base=sdk.split(" [");compiler=Path(base.rstrip("]"))/version/"Roslyn/bincore/csc.dll"
    template=next((data/"Resources/PackageManager/ProjectTemplates/libcache").glob("com.unity.template.3d-cross-platform-*/ScriptAssemblies"))
    unityrefs=[*sorted((data/"Managed/UnityEngine").glob("*.dll")),data/"NetStandard/ref/2.1.0/netstandard.dll",*sorted((data/"NetStandard/compat/2.1.0/shims/netfx").glob("*.dll"))]
    packages={n:template/(n+".dll") for n in ["Unity.InputSystem","UnityEngine.UI","Unity.RenderPipelines.Core.Runtime","Unity.RenderPipelines.Core.Runtime.Shared","Unity.RenderPipelines.Universal.Runtime","Unity.RenderPipelines.Universal.Editor","Unity.RenderPipelines.Core.Editor","UnityEngine.TestRunner","UnityEditor.TestRunner"]}
    nunit=data/"Resources/PackageManager/BuiltInPackages/com.unity.ext.nunit/net40/unity-custom/nunit.framework.dll"
    nuget=Path.home()/".nuget/packages/colyseus/0.18.11/lib/netstandard2.1/Colyseus.dll"
    # Actual SDK 0.18.11 is restored by NetworkSmoke project.
    out=ROOT/"art-review/unity-migration/reference-compile";out.mkdir(parents=True,exist_ok=True)
    source=ROOT/"unity/Assets/BrawlArcano"
    allfiles=lambda folder:sorted(folder.rglob("*.cs"))
    runtime=[p for p in allfiles(source) if p.relative_to(source).parts[0] not in {"Core","Editor","Tests","Networking","Generated","Baked"}]
    tests=[*packages.values(),nunit]
    def compile(name,files,refs,engine=True):
        path=out/(name+".dll");rsp=out/(name+".rsp")
        paths=[*(unityrefs if engine else [data/"NetStandard/ref/2.1.0/netstandard.dll"]),*refs]
        for p in paths:
            if not p.exists():raise FileNotFoundError(p)
        flags=["-nologo","-nostdlib","-target:library","-langversion:9.0","-define:UNITY_EDITOR,UNITY_5_3_OR_NEWER,UNITY_6000_3_OR_NEWER,ENABLE_INPUT_SYSTEM",f'-out:"{path}"']
        flags += [f'-r:"{r}"' for r in paths]
        flags += [f'"{f}"' for f in files]
        rsp.write_text("\n".join(flags)+"\n")
        print("Reference compile",name,len(files),"sources",flush=True)
        subprocess.run([dotnet,str(compiler),"@"+str(rsp)],check=True)
        return path
    core=compile("BrawlArcano.Core",allfiles(source/"Core"),[],False)
    openfracture_src=ROOT/"unity/Packages/com.dgreenheck.openfracture/Runtime/Scripts"
    openfracture=compile("OpenFracture.Runtime",allfiles(openfracture_src),[])
    runtime_dll=compile("BrawlArcano.Runtime",runtime,[core,openfracture,packages["Unity.InputSystem"],packages["UnityEngine.UI"],packages["Unity.RenderPipelines.Core.Runtime"],packages["Unity.RenderPipelines.Core.Runtime.Shared"],packages["Unity.RenderPipelines.Universal.Runtime"]])
    editor=compile("BrawlArcano.Editor",allfiles(source/"Editor"),[core,runtime_dll,packages["Unity.InputSystem"],packages["Unity.RenderPipelines.Core.Runtime"],packages["Unity.RenderPipelines.Core.Runtime.Shared"],packages["Unity.RenderPipelines.Universal.Runtime"],packages["Unity.RenderPipelines.Universal.Editor"],packages["Unity.RenderPipelines.Core.Editor"]])
    net=compile("BrawlArcano.Networking",allfiles(source/"Networking"),[nuget,runtime_dll])
    compile("BrawlArcano.EditModeTests",allfiles(source/"Tests/EditMode"),[core,runtime_dll,editor,*tests])
    compile("BrawlArcano.PlayModeTests",allfiles(source/"Tests/PlayMode"),[core,runtime_dll,packages["UnityEngine.UI"],packages["Unity.InputSystem"],packages["Unity.RenderPipelines.Core.Runtime"],packages["Unity.RenderPipelines.Core.Runtime.Shared"],packages["Unity.RenderPipelines.Universal.Runtime"],packages["UnityEngine.TestRunner"],packages["UnityEditor.TestRunner"],nunit])
    print("REFERENCE COMPILE PASS: 7 assemblies against actual Unity Editor/template DLLs; licensed editor import remains separate.")
if __name__=="__main__":main(*sys.argv[1:])
