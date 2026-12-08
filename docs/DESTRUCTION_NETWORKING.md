# Destruction networking contract (prepared, not schema-breaking)

PhysX is **not** deterministic across machines. Do not sync every debris Rigidbody.

## Authority

| Concern | Owner |
|---|---|
| Structure HP / stage | Server `StructureState` (existing) |
| Which chunks broke (gameplay holes) | Server event → clients apply `DestructibleBuilding` |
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

`BrawlRoom.damageStructure` now enriches existing broadcasts:

- `struct_hit` / `struct_break` include `ox,oy,oz,dx,dz,intensity,radius,impulse,element`

Clients with `DestructibleBuilding` call `DestructionNetApplicator.TryApply(id, payload)`.

Wire via `DestructionSessionHook.Bind(session)` (Networking) → `DestructionNetBridge.HandleMessage` (Runtime).
`ColyseusSession.DestructionJoined` fires after join; call `OnlineDestructionBootstrap.BindSession(session)` from the match host.

Late join: `DestructionStateLog.ExportSnapshotJson` / `ImportSnapshotJson` + `ApplyTo(building)` — compacted broken ids per building, **without** changing `StructureState` schema. Room can ferry the JSON as an opaque string later.

## Local sink

Until the room wires `destruction`, `LocalDestructionNetSink` records events for lab/tests.

## Non-goals for this phase

- Syncing particle FX
- Per-frame PhysX replication
- Changing `StructureState` schema without a coordinated client regenerate
