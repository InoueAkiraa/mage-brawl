# Destructible Asset Factory & Destruction Engine

Infraestrutura permanente para gerar construções Citadel-ready e destruí-las com buracos reais, grafo estrutural e física.

## Comandos funcionais

```bash
# Plano apenas (sem Blender)
python3 tools/asset_factory/generate_asset.py --type stone_wall --seed 42 --plan-only \
  --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42

# Geração headless + FBX + manifest
blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \
  --type stone_wall --seed 42 --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_stone_42

blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \
  --type wood_wall --seed 7 --out unity/Assets/BrawlArcano/Art/Generated/Buildings/wall_wood_07

blender --background --factory-startup --python tools/asset_factory/generate_asset.py -- \
  --type pillar --seed 11 --height 4.2 --out unity/Assets/BrawlArcano/Art/Generated/Buildings/pillar_11
```

Tipos atuais: `stone_wall`, `wood_wall`, `pillar`, `wizard_tower`, `bridge`, `glass_panel`, `medieval_house`, `curtain_wall`. Mesma seed + params + `generator_version` ⇒ mesmo `input_hash` e geometria.

## Unity

- Runtime: `Assets/BrawlArcano/Destruction/`
  - `DestructibleBuilding` — buraco localizado, spatial hash, clusters dinâmicos
  - `StructuralGraph` — chunks / bonds / anchors / support
  - `DestructionImpact` — contrato magia → engine (`SpellCombat.DamageStructure` já encaminha)
  - `ExistingAssetAdapter` — liga `Block_*` existentes
  - `IFractureBackend` — OpenFracture opcional (null por padrão)
- Editor: `Brawl Arcano/Destruction/*` (`DestructibleBuildingStudio`)
- Arte: `ArtStyleProfile` em `tools/asset_factory/art_style/citadel_profile.json`
- Arquitetura: `docs/unity/DESTRUCTION_ARCHITECTURE.md`

## Novo gerador

1. Criar `tools/asset_factory/generators/<name>.py` com `plan_*` + `build_blender` emitindo `destruction.manifest.v1`.
2. Registrar em `generate_asset.py` (`--type`).
3. Consumir só cores/proporções de `citadel_profile.json` / ART_BIBLE.
4. Exportar malhas fechadas com espessura real; nomes `Block_Damage_###`.

## Integrar magia

`SpellCombat` monta `DestructionImpact.FromSpell(...)` e chama `DestructibleBuilding.ApplyImpact`. Não acoplar magias a fragmentos internos.

## Assets existentes

Adicionar `ExistingAssetAdapter` (ou menu **Bind Selected**) no root com filhos `Block_*` / `Chunk_*`.

## Validação

- EditMode: `DestructionGraphTests`
- Repro: gerar duas vezes com mesma seed e comparar `input_hash`
- Lab (em progresso): parede de pedra/madeira + pilar com impactos pontuais

## Dependências

Ver `docs/DESTRUCTION_DEPENDENCIES.md`. Blender só no pipeline de produção — nunca no cliente.
