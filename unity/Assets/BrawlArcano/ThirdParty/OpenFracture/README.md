# OpenFracture (optional)

Optional runtime mesh-slicing backend for magic cuts / secondary fracture.

- Upstream: https://github.com/dgreenheck/OpenFracture
- License: verify MIT (or current upstream license) before vendoring
- Integration point: `BrawlArcano.Destruction.OpenFractureBackend` → `IFractureBackend`
- **Not required** for localized destruction (precomputed `Block_*` chunks + structural graph)

## Pin policy

Do not track a floating `main`. When vendoring, record:

| Field | Value |
|---|---|
| Commit | _TBD_ |
| Date | _TBD_ |
| License file | copy into this folder |

Until vendored, `OpenFractureBackend.CanFracture` returns false.
