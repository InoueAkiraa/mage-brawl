# Unity migration — agent operating contract

This project is separate from `../client` (Godot) and `../server` (reference/online authority).
Read `../docs/unity/MIGRATION.md`, `AI_PIPELINE.md`, `VALIDATION.md`, and the original Art Bible + Asset Licenses before modifying visuals.
- Canonical shared balance/layout: `../client/data`. Do not silently change damage, shape, radius, spawn, IDs, or protocol. Generate derived data.
- `Core` must remain Unity-independent; run `coretest` and `syntax` after edits. For network changes regenerate schema and execute `networktest` plus server tests. Do not confuse transport smoke with online-client parity.
- Assets: use original procedural source or audited permissive licenses. Preserve provenance; never include restricted Godot addons, account tokens, Unity license, Library, builds or generated caches. Review `asset_inventory.json`.
- Build via `python tools/unity_pipeline/pipeline.py bootstrap`. Add source-defined custom tools or prefabs, not hand edits to ignored Baked output.
- For visual work capture actual Unity desktop player, inspect images, fix and repeat. Blender thumbnails are asset-only checks, not game screenshots.
- Keep the permanent pigment finish independent of quality presets, per-arena moods independent, and HUD legible.
- No paid services, no unauthorized external cloud uploads. Keep any editor-agent MCP local and explicit. Prefer deterministic CLI to opaque agent services.
- Work on the migration branch until parity and performance gates are approved; never overwrite the Godot main.
