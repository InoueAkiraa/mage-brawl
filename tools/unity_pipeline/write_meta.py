"""Stable GUIDs for authored Unity source. Generated Baked/Generated data has local importer GUIDs."""
from pathlib import Path
import hashlib
ROOT=Path(__file__).resolve().parents[2]/"unity"
def write(path,body):
    dest=Path(str(path)+".meta")
    if dest.exists():return
    guid=hashlib.sha256(("brawl-arcano:"+path.relative_to(ROOT).as_posix()).encode()).hexdigest()[:32]
    dest.write_text("fileFormatVersion: 2\nguid: "+guid+"\n"+"\n".join(line.rstrip() for line in body.splitlines())+"\n")
def main():
    for p in sorted((ROOT/"Assets").rglob("*")):
        if p.relative_to(ROOT).parts[:3] in (("Assets","BrawlArcano","Generated"),("Assets","BrawlArcano","Baked")) or p.name.endswith(".meta"):continue
        if p.is_dir():
            if any(f.is_file() and not f.name.endswith(".meta") for f in p.rglob("*")):
                write(p,"folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: ")
        elif p.suffix==".cs":
            write(p,"MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: ")
        elif p.suffix in (".asmdef",".shader"):
            importer="AssemblyDefinitionImporter" if p.suffix==".asmdef" else "ShaderImporter"
            write(p,importer+":\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: ")
if __name__=="__main__":main()
