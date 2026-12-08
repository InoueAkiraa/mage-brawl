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
- **`brokenChunkIds`**: deterministic `Block_Damage_NNN` list from `server/src/destructionChunks.ts` — prefers the same ashlar `Resources/Destruction/Plans/{kind}.json` scaled into the StructureDef envelope as Unity `RuntimeMeshChunker.TrySpawnFromPlan` (grid only as fallback). Parity: `python3 tools/asset_factory/tests/test_plan_layout_parity.py`.
- **`brokenCenters`**: world `{x,y,z}` parallel to `brokenChunkIds`. Authored `damage_*` kits use `Block_DamageLower_*` / `Block_RuinBase_*` names; clients `ApplyAuthoritativeBreaks` match ids first, then nearest chunk to each center so holes still open.

Clients call `DestructionNetApplicator.TryApply`: **prefers `ApplyBrokenChunkIds`** when the list is present (authoritative holes); falls back to local `ApplyImpact` only if the list is empty/mismatched.

Wire path (automatic on join):

`ColyseusSession.JoinAsync` → `OnlineDestructionBootstrap.NotifyJoined` → `DestructionSessionHook` → `DestructionNetBridge.HandleMessage` → `DestructionNetApplicator.TryApply` (+ `StructureDestructibleBootstrap.BindAll`).

`DestructionJoined` / `AnyDestructionJoined` remain available for custom hosts.

Late join (live):

- Server keeps a capped ring of destruction impact events (`destructionEvents`, cap 240).
- On `onJoin`, sends `destruction_sync` `{ events: [...] }` with the same fields as `struct_hit` (incl. `brokenChunkIds`).
- Client `DestructionNetBridge` replays via `DestructionNetApplicator.TryApply` (no `StructureState` schema change).
- Optional local compact log: `DestructionStateLog.ExportSnapshotJson` / `ImportSnapshotJson` for lab/tests.

## Local sink

Until the room wires `destruction`, `LocalDestructionNetSink` records events for lab/tests.

## Non-goals for this phase

- Syncing particle FX
- Per-frame PhysX replication
- Changing `StructureState` schema without a coordinated client regenerate
