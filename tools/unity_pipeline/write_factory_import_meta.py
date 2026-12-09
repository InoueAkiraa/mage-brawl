#!/usr/bin/env python3
"""Deterministic .meta for factory outputs under Art/Generated/Buildings.

Unity assigns random GUIDs on first import otherwise — breaking stable references.
GUIDs are sha256("brawl-arcano:"+posix-relative)[:32], same scheme as write_meta.py.

Does not require a licensed Editor. Safe to re-run (skips existing metas unless --force).
"""
from __future__ import annotations

import argparse
import hashlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
UNITY = ROOT / "unity"
BUILDINGS = UNITY / "Assets/BrawlArcano/Art/Generated/Buildings"
ART_GENERATED = UNITY / "Assets/BrawlArcano/Art/Generated"


def guid_for(path: Path) -> str:
    rel = path.relative_to(UNITY).as_posix()
    return hashlib.sha256(("brawl-arcano:" + rel).encode()).hexdigest()[:32]


def write_meta(path: Path, body: str, *, force: bool) -> bool:
    dest = Path(str(path) + ".meta")
    if dest.exists() and not force:
        return False
    text = "fileFormatVersion: 2\nguid: " + guid_for(path) + "\n"
    text += "\n".join(line.rstrip() for line in body.splitlines()) + "\n"
    dest.write_text(text, encoding="utf-8")
    return True


FOLDER = """folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: """

# Readable meshes + preserve hierarchy so Block_* ashlar children stay addressable.
FBX = """ModelImporter:
  serializedVersion: 24200
  internalIDToNameTable: []
  externalObjects: {}
  materials:
    materialImportMode: 2
    materialName: 0
    materialSearch: 1
    materialLocation: 1
  animations:
    legacyGenerateAnimations: 4
    bakeSimulation: 0
    resampleCurves: 1
    optimizeGameObjects: 0
    removeConstantScaleCurves: 0
    motionNodeName: 
    animationImportErrors: 
    animationImportWarnings: 
    animationRetargetingWarnings: 
    animationDoRetargetingWarnings: 0
    importAnimatedCustomProperties: 0
    importConstraints: 0
    animationCompression: 1
    animationRotationError: 0.5
    animationPositionError: 0.5
    animationScaleError: 0.5
    animationWrapMode: 0
    extraExposedTransformPaths: []
    extraUserProperties: []
    clipAnimations: []
    isReadable: 1
  meshes:
    lODScreenPercentages: []
    globalScale: 1
    meshCompression: 0
    addColliders: 0
    useSRGBMaterialColor: 1
    sortHierarchyByName: 1
    importPhysicalCameras: 1
    importVisibility: 1
    importBlendShapes: 1
    importCameras: 1
    importLights: 1
    nodeNameCollisionStrategy: 1
    fileIdsGeneration: 2
    swapUVChannels: 0
    generateSecondaryUV: 0
    useFileUnits: 1
    keepQuads: 0
    weldVertices: 1
    bakeAxisConversion: 0
    preserveHierarchy: 1
    skinWeightsMode: 0
    maxBonesPerVertex: 4
    minBoneWeight: 0.001
    optimizeBones: 1
    generateMeshLods: 0
    meshLodGenerationFlags: 0
    maximumMeshLod: -1
    meshOptimizationFlags: -1
    indexFormat: 0
    secondaryUVAngleDistortion: 8
    secondaryUVAreaDistortion: 15.000001
    secondaryUVHardAngle: 88
    secondaryUVMarginMethod: 1
    secondaryUVMinLightmapResolution: 40
    secondaryUVMinObjectScale: 1
    secondaryUVPackMargin: 4
    useFileScale: 1
    strictVertexDataChecks: 0
  tangentSpace:
    normalSmoothAngle: 60
    normalImportMode: 0
    tangentImportMode: 3
    normalCalculationMode: 4
    legacyComputeAllNormalsFromSmoothingGroupsWhenMeshHasBlendShapes: 0
    blendShapeNormalImportMode: 1
    normalSmoothingSource: 0
  referencedClips: []
  importAnimation: 0
  humanDescription:
    serializedVersion: 3
    human: []
    skeleton: []
    armTwist: 0.5
    foreArmTwist: 0.5
    upperLegTwist: 0.5
    legTwist: 0.5
    armStretch: 0.05
    legStretch: 0.05
    feetSpacing: 0
    globalScale: 1
    rootMotionBoneName: 
    hasTranslationDoF: 0
    hasExtraRoot: 0
    skeletonHasParents: 1
  lastHumanDescriptionAvatarSource: {instanceID: 0}
  autoGenerateAvatarMappingIfUnspecified: 1
  animationType: 0
  humanoidOversampling: 1
  avatarSetup: 0
  addHumanoidExtraRootOnlyWhenUsingAvatar: 1
  importBlendShapeDeformPercent: 1
  remapMaterialsIfMaterialImportModeIsNone: 0
  additionalBone: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: """

JSON = """TextScriptImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: """

PNG = """TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings: []
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: """

DEFAULT = """DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: """


def body_for(path: Path) -> str:
    if path.is_dir():
        return FOLDER
    suf = path.suffix.lower()
    if suf == ".fbx":
        return FBX
    if suf in (".json", ".txt", ".md"):
        return JSON
    if suf in (".png", ".jpg", ".jpeg", ".webp"):
        return PNG
    return DEFAULT


def main() -> int:
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--force", action="store_true")
    p.add_argument("--check", action="store_true", help="Exit 1 if any asset lacks .meta")
    a = p.parse_args()

    if not BUILDINGS.is_dir():
        raise SystemExit(f"missing {BUILDINGS}")

    targets: list[Path] = []
    if ART_GENERATED.is_dir():
        targets.append(ART_GENERATED)
    targets.append(BUILDINGS)
    SKIP_NAMES = {"batch_report.json", "factory_cache.json"}
    for path in sorted(BUILDINGS.iterdir()):
        if path.name.endswith(".meta") or path.name in SKIP_NAMES:
            continue
        targets.append(path)

    written = skipped = 0
    missing = []
    for path in targets:
        meta = Path(str(path) + ".meta")
        if a.check:
            if not meta.is_file():
                missing.append(path)
            continue
        if write_meta(path, body_for(path), force=a.force):
            written += 1
        else:
            skipped += 1

    if a.check:
        print({"ok": not missing, "missing": [str(m.relative_to(UNITY)) for m in missing]})
        return 0 if not missing else 1

    print({"ok": True, "written": written, "skipped": skipped, "targets": len(targets)})
    # Post-write check
    missing = [t for t in targets if not Path(str(t) + ".meta").is_file()]
    if missing:
        raise SystemExit(f"still missing metas: {missing[:5]}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
