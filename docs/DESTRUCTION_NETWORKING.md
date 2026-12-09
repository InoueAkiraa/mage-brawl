# Destruction networking contract (prepared, not schema-breaking)

PhysX is **not** deterministic across machines. Do not sync every debris Rigidbody.

## Authority

| Concern | Owner |
|---|---|
| Structure HP / stage | Server `StructureState` (existing) |
| Which chunks broke (gameplay holes) | Server tracks `brokenChunks` + emits `brokenChunkIds`; `sweep`/`pushOut`/`contains` ignore broken cells; clients `ApplyBrokenChunkIds` + envelope adopted off |
| Cosmetic dust / tiny shards | Local only |
| Large dynamic clusters pose | Local PhysX after authoritative hole set; optional pose correction later |
| Chain / secondary (suite F) | Server `planMasonryCascadeSplash` when ≥8 ashlar ids break in one hit → reduced `debris_cascade` rock damage on nearby cover (depth 1). `DebrisImpactRelay` remains local VFX/PhysX only |

## Event payload

Matches `BrawlArcano.Destruction.DestructionNetEvent`:

```json
{
  "id": "s12",
  "ox": 1.2, "oy": 1.1, "oz": -0.4,
  "dx": 0.0, "dz": 1.0,
  "intensity": 28,
  "radius": 0.9,
  "impulse": 6,
  "element": "fire",
  "spellId": "fire_meteor",
  "brokenChunkIds": ["Block_DamageLower_003", "Block_DamageMiddle_002"],
  "brokenCenters": [{"x": 1.1, "y": 0.9, "z": -0.4}, {"x": 1.1, "y": 1.5, "z": -0.4}]
}
```

## Live path (no `StructureState` schema change)

`BrawlRoom.damageStructure` enriches existing broadcasts:

- `struct_hit` / `struct_break` include `ox,oy,oz,dx,dz,intensity,radius,impulse,element`
- **`brokenChunkIds`**: deterministic `Block_*` list from `server/src/destructionChunks.ts` — **PreferFactory Factory hier.manifest → DamageKits → KitLayouts → Plans → grid** (`layoutChunks`). PreferFactory stems include tower/house/ruin/curtain/bridge/column/basalt/icepillar/gate/stairs/window/door/foundation. Dedicated kinds (`wing_wall`, `observatory_gate`, buttresses) keep their own DamageKit/KitLayout stems. Temporary `icewall` uses the same set (server `brokenFor` + `struct_hit`).
- **`brokenCenters`**: world `{x,y,z}` parallel to `brokenChunkIds`. Authored `damage_*` kits use `Block_DamageLower_*` / `Block_RuinBase_*` names; clients `ApplyAuthoritativeBreaks` match ids **and** centers (no early-return on partial id match). Net path does **not** run local `ReleaseUnsupported` — server cascade owns support.
- **Elemental softener residual**: after a soften-capable hit (`water`/`ice`/`fire`/`thunder`/`chaos`/`wind`), survivors in the blast keep a strength scale on the server (`chunkSoften`: `max(0.08, prev*(1-amount))`, blast `softenBlastRadius = max(0.35,r)*1.35`). Client `MaterialWeakenZone` uses the same radius/amounts and keeps residual after the zone MonoBehaviour expires (server never TTL-clears soften until the structure dies). Mortar cuts via `DamageBond` / `applySoftenBondCuts`. Wire: `struct_hit` / `struct_break` / `destruction_sync` may include additive `softenScales: [{name,scale}]` and `severedBonds: ["a|b",…]` (capped); clients `ApplyAuthoritativeSoftener` before holes (skip local prep when present).

Clients call `DestructionNetApplicator.TryApply`: `ApplyElementPrep` then authoritative breaks when the list is present; falls back to full `DestructionSpellRouter` / `ApplyImpact` if empty/mismatched. Payloads carry `element` + `spellId` + cascaded `brokenChunkIds`. `DestructionNetBridge` also handles `wall_placed` / `wall_break` for temporary ice cover.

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
