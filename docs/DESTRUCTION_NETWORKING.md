# Destruction networking contract (prepared, not schema-breaking)

PhysX is **not** deterministic across machines. Do not sync every debris Rigidbody.

## Authority

| Concern | Owner |
|---|---|
| Structure HP / stage | Server `StructureState` (existing) |
| Which chunks broke (gameplay holes) | Server tracks `brokenChunks` + emits `brokenChunkIds`; `sweep`/`pushOut`/`contains` ignore broken cells; clients `ApplyBrokenChunkIds` + envelope adopted off |
| Cosmetic dust / tiny shards | Local only |
| Large dynamic clusters pose | Occasional correction snapshots (future) |

## Event payload

Matches `BrawlArcano.Destruction.DestructionNetEvent`:

```json
{
  "assetId": "stone_wall",
  "buildingInstanceId": "tower_a",
  "seed": 42,
  "point": [x,y,z],
  "normal": [nx,ny,nz],
  "intensity": 28,
  "radius": 0.9,
  "impulse": 6,
  "element": "fire",
  "brokenChunkIds": ["wall_..._0012", "..."],
  "sequence": 7
}
```

## Live path (no `StructureState` schema change)

`BrawlRoom.damageStructure` enriches existing broadcasts:

- `struct_hit` / `struct_break` include `ox,oy,oz,dx,dz,intensity,radius,impulse,element`
- **`brokenChunkIds`**: deterministic `Block_*` list from `server/src/destructionChunks.ts` — same order as Unity runtime: **DamageKits FBX / KitLayouts → Plans → grid** (`layoutChunks`). Parity: `python3 tools/asset_factory/tests/test_plan_layout_parity.py` + `test_kit_layout.py`. Temporary `icewall` uses the same set (server `brokenFor` + `struct_hit`).
- **`brokenCenters`**: world `{x,y,z}` parallel to `brokenChunkIds`. Authored `damage_*` kits use `Block_DamageLower_*` / `Block_RuinBase_*` names; clients `ApplyAuthoritativeBreaks` match ids first, then nearest chunk to each center so holes still open.

Clients call `DestructionNetApplicator.TryApply`: applies `DestructionSpellRouter.ApplyElementPrep` first, then **authoritative breaks** when the list is present (holes + residual softener); falls back to full `DestructionSpellRouter` (wind/quake/tele) and only then raw `ApplyImpact` if the list is empty/mismatched. Server `struct_hit` / `struct_break` carry real `element` (from `SPELLS`) separate from `spellId`/`kind`, plus cascade unsupported chunk ids. `DestructionNetBridge` also handles `wall_placed` / `wall_break` to spawn/despawn temporary ice cover.

Wire path (automatic on join):

`ColyseusSession.JoinAsync` → `OnlineDestructionBootstrap.NotifyJoined` → `DestructionSessionHook` → `DestructionNetBridge.HandleMessage` → `DestructionNetApplicator.TryApply` (+ `StructureDestructibleBootstrap.BindAll`). Magias locais e Lab usam `DestructionSpellRouter` (mesmo caminho elemental).

`DestructionJoined` / `AnyDestructionJoined` remain available for custom hosts.

Late join (live):

- Server keeps a capped ring of destruction impact events (`destructionEvents`, cap 240).
- On `onJoin`, sends `destruction_sync` `{ events: [...] }` with the same fields as `struct_hit` (incl. `brokenChunkIds`).
- Client `DestructionNetBridge` replays via `DestructionNetApplicator.TryApply` (no `StructureState` schema change).
- Optional local compact log: `DestructionStateLog.ExportSnapshotJson` / `ImportSnapshotJson` for lab/tests.

## Local sink

`LocalDestructionNetSink` records lab/test events. Online cover uses `wall_placed` / `wall_break` / `struct_hit` / `destruction_sync` via `DestructionNetBridge` (live icewalls also seeded from `BrawlState.walls` on join).

## Non-goals for this phase

- Syncing particle FX
- Per-frame PhysX replication
- Changing `StructureState` schema without a coordinated client regenerate
