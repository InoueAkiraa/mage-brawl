# Unity client — agent operating contract

This is the playable Brawl Arcano client. Online authority remains `../server` (Colyseus). Canonical shared balance and layout: `../data`. Authored source textures/models/fonts for pipelines: `../assets`.

Read `../docs/unity/MIGRATION.md`, `AI_PIPELINE.md`, `VALIDATION.md`, plus the Art Bible and Asset Licenses before changing visuals.

Destructible buildings / ashlar / Lab A–M: also read `../.agents/skills/destructible-asset-factory/SKILL.md` and `../docs/DESTRUCTIBLE_ASSET_FACTORY.md`. Do not invent a parallel fracture path — use KitLayouts, DamageKits, and the Destruction Engine.

- Do not silently change damage, shape, radius, spawn, IDs or protocol. Generate derived data from `../data`.
- `Core` must stay Unity-independent; run `coretest` and `syntax` after edits. For network changes regenerate schema and run `networktest` plus `npm --prefix server test`.
- Assets: original procedural source or audited permissive licenses only. Preserve provenance. Never commit restricted packs, account tokens, Unity license, Library, builds or generated caches. Review `docs/unity/asset_inventory.json`.
- Build with `python tools/unity_pipeline/pipeline.py bootstrap`. Prefer source-defined builders over hand-editing ignored Baked output.
- For visual work capture the real Unity desktop player, inspect images, fix and repeat.
- Keep the permanent pigment finish independent of quality presets, per-arena moods independent, and HUD legible.
- No paid services and no unauthorized external uploads. Prefer deterministic CLI tools.
