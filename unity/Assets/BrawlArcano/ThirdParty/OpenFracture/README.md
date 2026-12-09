# OpenFracture (optional)

Optional runtime mesh-slicing backend for magic cuts / secondary fracture.

- Upstream: https://github.com/dgreenheck/OpenFracture
- License: **MIT** (see `unity/Packages/com.dgreenheck.openfracture/LICENSE.md`, pin 6d0ddff)
- Integration point: `BrawlArcano.Destruction.OpenFractureBackend` → `IFractureBackend`
- **Not required** for localized destruction (precomputed `Block_*` chunks + structural graph)

## Pin policy

Do not track a floating `main`. When vendoring, record:

| Field | Value |
|---|---|
| Commit | `6d0ddff64173193f024638c2de2dbeb8a2525965` |
| Date | 2024-07-17 |
| Package | `unity/Packages/com.dgreenheck.openfracture` (Runtime/Scripts only) |
| License | MIT (`LICENSE.md` in package) |

`OpenFractureBackend` implements `IFractureBackend.TrySlice` via `MeshSlicer`. Primary destruction remains precomputed chunks.
