# Destruction stack — dependencies

| Dependency | Origin | License | Version / pin | Compat | Purpose | Limits | Editor | Runtime |
|---|---|---|---|---|---|---|---|---|
| Blender | blender.org | GPL-2.0+ | **4.3.2** (pipeline pin) | Linux/macOS/Windows headless | Geometry factory, UV, export FBX | GPL → **production only**, not shipped with game | yes | no |
| bpy scripts | this repo `tools/asset_factory` | project | tracked | Blender 4.3 API | Generators, manifests | Requires Blender for mesh export | yes | no |
| Art pipeline `models.Mesh` | `tools/art_pipeline/models.py` | project | tracked | Blender 4.3 | Shared mesh primitives / materials | — | yes | no |
| Cell Fracture | extensions.blender.org | GPL | evaluate per Blender | optional pre-fracture | Prefer ashlar/procedural first; Cell Fracture when automated | Extension may need enable in headless | yes | no |
| OpenFracture | github.com/dgreenheck/OpenFracture | MIT | **6d0ddff** (`unity/Packages/com.dgreenheck.openfracture`, scripts only) | Unity Mesh | Optional `IFractureBackend` / cuts | Open/self-intersect; multi-submesh; no joint transfer; cost spikes | optional | optional |
| OpenFracture | github.com/dgreenheck/OpenFracture | MIT | **6d0ddff** (`unity/Packages/com.dgreenheck.openfracture`, scripts only) | Unity Mesh | Optional `IFractureBackend` / cuts | Open/self-intersecting; multi-submesh; no joint transfer; cost spikes | optional | optional |
| CoACD | github.com/SarahWeiii/CoACD | check upstream | **not introduced** | bake-time convex | Only if primitive/chunk colliders insufficient | Heavy; bake only | optional | no |
| NVIDIA Blast | NVIDIAGameWorks | proprietary/SDK | **reference only** | concepts | Chunks/bonds/support design | Do **not** ship native SDK | no | no |
| mcp-for-blender | github.com/ahujasid/mcp-for-blender | check upstream | optional agent tool | LLM↔Blender | Inspection/refine; **not** required for factory CLI | Telemetry: disable if present; never block headless generate | optional | no |
| Unity PhysX / Rigidbody / Joints | Unity 6000.3.30f1 | Unity ToS | engine | URP project | Runtime destruction physics | Non-deterministic across machines → MP via events | — | yes |
| Unity Test Framework | package | Unity | project | EditMode graph tests | CI contracts | Needs Unity license on agent | yes | test |

## Policy

- No paid plugins, credit APIs, or floating `main` branches for production libs.
- Keep GPL Blender tooling under `tools/`; ship only exported FBX + JSON + Unity C#.
- Prefer factory convex box/chunk colliders before CoACD.
- OpenFracture stays behind `IFractureBackend`; localized holes work without it.
