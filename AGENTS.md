# Brawl Arcano — workflow for agents

The playable client is **Unity 6.3 LTS** under `unity/`. Shared balance and arena layout live in `data/`. Source art for pipelines lives in `assets/`. The Colyseus room in `server/` remains the online authority reference.

Read `docs/ART_BIBLE.md`, `docs/ASSET_LICENSES.md`, and `unity/AGENTS.md` before art or gameplay changes. For destructible buildings / Destruction Engine, also use `.agents/skills/destructible-asset-factory/SKILL.md` and `docs/DESTRUCTIBLE_ASSET_FACTORY.md`. Project skills are in `.agents/skills/<name>/SKILL.md`; pick only the relevant ones. Prefer the local CLI (`tools/unity_pipeline`, `tools/art_pipeline`) before adding dependencies. No paid API or temporary credit service. Never publish restricted packs without maintainer confirmation.

Preserve protocol, spell IDs, radii, damage and arena collision unless the request explicitly changes mechanics. Art-only work stays on presentation nodes. Validate with `python3 tools/art_pipeline/pipeline.py validate`, `npm --prefix server test`, and Unity review captures from `tools/unity_pipeline`. Keep generated sources in the repo; ignore caches, `Library/`, and build products. Each arena keeps its own mood — do not force Citadel lighting onto other maps.
