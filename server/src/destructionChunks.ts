/**
 * Deterministic chunk layout + impact break prediction for structure destruction sync.
 * Prefers KitLayouts (Block_DamageLower_* stage names) then Plans (Block_Damage_###),
 * both scaled into the StructureDef envelope; falls back to the aspect-aware grid.
 * Clients must use the same order (RuntimeMeshChunker).
 */
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import type { StructureDef } from "./data.js";
import { contains, pushOut, sweepStructure } from "./structures.js";

export type ChunkCell = {
  name: string;
  x: number;
  y: number;
  z: number;
  strength: number;
};

type SizedCell = ChunkCell & { hx: number; hy: number; hz: number };

type PlanChunk = {
  id?: string;
  name?: string;
  strength?: number;
  center?: number[];
  size?: number[];
  structural?: boolean;
};

type PlanBond = {
  a?: string;
  b?: string;
};

type RuntimePlan = {
  kind?: string;
  chunks?: PlanChunk[];
  bonds?: PlanBond[];
};

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PLAN_DIR = path.resolve(
  __dirname,
  "../../unity/Assets/BrawlArcano/Resources/Destruction/Plans",
);
const KIT_DIR = path.resolve(
  __dirname,
  "../../unity/Assets/BrawlArcano/Resources/Destruction/KitLayouts",
);
const DAMAGE_KIT_DIR = path.resolve(
  __dirname,
  "../../unity/Assets/BrawlArcano/Resources/Destruction/DamageKits",
);
const FACTORY_DIR = path.resolve(
  __dirname,
  "../../unity/Assets/BrawlArcano/Resources/Destruction/Factory",
);

/** Kinds where factory hero ashlar beats thin DamageKit drums (mirrors PreferFactoryOverDamageKit). */
const PREFER_FACTORY_STEM: Record<string, string> = {
  tower: "wizard_tower_99",
  house: "house_55",
  ruin: "ruins_88",
  curtain: "curtain_77",
  bridge: "bridge_21",
  column: "pillar_11",
  pillar: "pillar_11",
  basalt: "pillar_11",
  icepillar: "pillar_11",
  // No KitLayout / DamageKit for these — without PreferFactory the server fell through to
  // layoutFromGrid while the client spawned Factory FBX (Block_* id mismatch).
  gate: "gate_33",
  stairs: "stairs_14",
  window: "window_08",
  door: "door_05",
  foundation: "foundation_02",
  // Lab/Factory stems — without PreferFactory server used layoutFromGrid while client bound FBX.
  beam: "beam_17",
  floor: "floor_27",
  roof: "roof_19",
  tree: "tree_201",
  bigtree: "bigtree_202",
  statue: "statue_303",
  obelisk: "obelisk_404",
  crystal: "crystal_301",
  glass: "glass_03",
  astral_buttress: "astral_buttress_501",
  glacier_buttress: "glacier_buttress_502",
  glacier_portal: "glacier_portal_511",
  volcano_portal: "volcano_portal_512",
  sanctuary_portal: "sanctuary_portal_513",
  sky_winch: "sky_winch_521",
  sanctuary_brazier: "sanctuary_brazier_531",
};

/**
 * Per-kind chunk budget — must cover full structural PreferFactory / KitLayout counts.
 * Mirrors Unity StructureDestructionPolicy.BudgetFor. Silent 64-clip is forbidden for dense ashlar.
 */
export function chunkBudgetFor(kind: string | undefined | null): number {
  const raw = (kind || "").trim().toLowerCase();
  const key = planKeyFor(raw) || raw;
  switch (key) {
    case "tower":
      return 200; // wizard_tower structural 183
    case "curtain":
      return 180; // 163
    case "house":
      return 160; // 144
    case "ruin":
      return 120; // 102
    case "bridge":
      return 96; // 70
    case "column":
    case "pillar":
    case "basalt":
    case "icepillar":
      return 80; // pillar_11 / kits 71
    case "wall":
    case "arcade":
      return 80; // wall kit 69 / arcade 69
    case "parapet":
      return 96; // 81
    case "tree":
    case "bigtree":
      return 100; // bigtree 92 / tree 72
    case "statue":
      return 80; // 63
    case "obelisk":
      return 80; // sanctuary trap shaft
    case "crystal":
      return 64; // 56
    case "footprint":
      return 48; // 32
    case "astral_buttress":
    case "glacier_buttress":
      return 96; // 82
    case "glacier_portal":
    case "sanctuary_portal":
    case "volcano_portal":
      return 240; // 227
    case "shrine":
    case "reliquary":
    case "sky_winch":
    case "sanctuary_brazier":
    case "boulder":
      return 96;
    case "gate":
      return 96; // gate_33 structural 74
    case "stairs":
      return 64; // stairs_14 structural 42
    case "window":
      return 64; // window_08 structural 46
    case "door":
      return 32; // door_05 structural 14
    case "beam":
      return 48; // beam_17 structural 30
    case "floor":
      return 96; // floor_27 structural 81
    case "roof":
      return 48; // roof_19 structural 39
    case "foundation":
      return 160; // foundation_02 structural 128
    default:
      return 96;
  }
}

export function preferFactoryKind(kind: string | undefined | null): boolean {
  const k = (kind || "").trim().toLowerCase();
  if (!k) return false;
  if (PREFER_FACTORY_STEM[k]) return true;
  const key = planKeyFor(k);
  return !!(key && PREFER_FACTORY_STEM[key]);
}

const planCache = new Map<string, RuntimePlan | null>();
const kitCache = new Map<string, RuntimePlan | null>();
const damageKitCache = new Map<string, RuntimePlan | null>();
const factoryCache = new Map<string, RuntimePlan | null>();
const layoutCache = new Map<string, SizedCell[]>();
/** Bond adjacency for kit/damage-kit layouts (null → AABB cascade). */
const bondAdjCache = new Map<string, Map<string, string[]> | null>();

function hashId(id: string): number {
  let h = 17;
  for (let i = 0; i < id.length; i++) h = (h * 31 + id.charCodeAt(i)) | 0;
  return Math.abs(h);
}

/** Same mapping as Unity RuntimeMeshChunker.PlanKeyFor. */
export function planKeyFor(kind: string | undefined | null): string | null {
  if (!kind) return null;
  const k = kind.trim().toLowerCase();
  switch (k) {
    case "stone":
      return "wall";
    case "wood":
      return "tree";
    case "column":
    case "basalt":
    case "icepillar":
    case "wall":
    case "parapet":
    case "arcade":
    case "curtain":
    case "bridge":
    case "footprint":
    case "ruin":
    case "shrine":
    case "reliquary":
    case "tower":
    case "boulder":
    case "crystal":
    case "house":
    case "tree":
    case "bigtree":
    case "statue":
    case "obelisk":
      return k;
    // Citadel Fit: wing/gate alias KitLayouts; buttresses have dedicated kits.
    case "wing_wall":
      return "wall";
    case "observatory_gate":
      return "arcade";
    case "astral_buttress":
    case "glacier_buttress":
    case "glacier_portal":
    case "volcano_portal":
    case "sanctuary_portal":
    case "sky_winch":
    case "sanctuary_brazier":
      return k;
    case "pillar":
      return "column";
    case "glass":
      return "crystal";
    case "ice":
    case "icewall":
      return "icepillar";
    default:
      return null;
  }
}

function loadJsonLayout(dir: string, key: string, cache: Map<string, RuntimePlan | null>): RuntimePlan | null {
  if (cache.has(key)) return cache.get(key) ?? null;
  const file = path.join(dir, `${key}.json`);
  if (!fs.existsSync(file)) {
    cache.set(key, null);
    return null;
  }
  try {
    const plan = JSON.parse(fs.readFileSync(file, "utf8")) as RuntimePlan;
    cache.set(key, plan);
    return plan;
  } catch {
    cache.set(key, null);
    return null;
  }
}

function loadPlan(key: string): RuntimePlan | null {
  return loadJsonLayout(PLAN_DIR, key, planCache);
}

function loadKit(key: string): RuntimePlan | null {
  return loadJsonLayout(KIT_DIR, key, kitCache);
}

/** Companion JSON next to damage_*.fbx (`damage_{kind}.json`). */
function loadDamageKit(kind: string): RuntimePlan | null {
  if (!kind) return null;
  return loadJsonLayout(DAMAGE_KIT_DIR, `damage_${kind}`, damageKitCache);
}

function loadFactoryManifest(stem: string): RuntimePlan | null {
  if (!stem) return null;
  if (factoryCache.has(stem)) return factoryCache.get(stem) ?? null;
  for (const name of [`${stem}.hier.manifest`, `${stem}.manifest`]) {
    const file = path.join(FACTORY_DIR, `${name}.json`);
    if (!fs.existsSync(file)) continue;
    try {
      const plan = JSON.parse(fs.readFileSync(file, "utf8")) as RuntimePlan;
      factoryCache.set(stem, plan);
      return plan;
    } catch {
      /* try next */
    }
  }
  factoryCache.set(stem, null);
  return null;
}

function sourcePlanFor(sd: StructureDef): RuntimePlan | null {
  const kind = (sd.kind || "").trim().toLowerCase();
  const key = planKeyFor(kind);
  const factoryStem = PREFER_FACTORY_STEM[kind] || (key ? PREFER_FACTORY_STEM[key] : undefined);
  if (factoryStem) {
    const factory = loadFactoryManifest(factoryStem);
    if (factory?.chunks && factory.chunks.length >= 4) return factory;
  }
  return (
    (kind ? loadDamageKit(kind) : null) ||
    (key ? loadDamageKit(key) : null) ||
    (key ? loadKit(key) : null)
  );
}

function adoptPriority(name: string): number {
  if (name.includes("RuinBase") || name.includes("Foundation")) return 0;
  if (name.includes("DamageLower")) return 1;
  if (name.includes("DamageMiddle")) return 2;
  if (name.includes("DamageTop")) return 3;
  return 4;
}

/** Destructible volume in world space (Y-up). Trees/statues use trunk/body subset. */
export function destructibleEnvelope(sd: StructureDef): {
  minX: number; minY: number; minZ: number;
  sizeX: number; sizeY: number; sizeZ: number;
} {
  const y0 = sd.y ?? 0;
  const kind = sd.kind || "";
  if (sd.shape === "cyl") {
    let r = Math.max(0.2, sd.r ?? 0.4);
    let h = Math.max(0.5, sd.h);
    let cy = y0 + h * 0.5;
    if (kind === "tree" || kind === "bigtree") {
      h = Math.max(0.8, sd.h * 0.42);
      r = Math.max(0.15, (sd.r ?? 0.35) * (kind === "bigtree" ? 1.1 : 0.95));
      cy = y0 + h * 0.5;
    }
    return {
      minX: sd.x - r, minY: cy - h * 0.5, minZ: sd.z - r,
      sizeX: r * 2, sizeY: h, sizeZ: r * 2,
    };
  }
  let w = Math.max(0.4, sd.w ?? 1);
  let d = Math.max(0.4, sd.d ?? 1);
  let h = Math.max(0.5, sd.h);
  let cy = y0 + h * 0.5;
  if (kind === "statue" || kind === "obelisk") {
    h = Math.max(0.8, sd.h * (kind === "obelisk" ? 0.95 : 0.75));
    w *= kind === "obelisk" ? 0.85 : 0.7;
    d *= kind === "obelisk" ? 0.85 : 0.7;
    cy = y0 + h * 0.5;
  }
  return {
    minX: sd.x - w * 0.5, minY: cy - h * 0.5, minZ: sd.z - d * 0.5,
    sizeX: w, sizeY: h, sizeZ: d,
  };
}

function gridCounts(sizeX: number, sizeY: number, sizeZ: number, kind: string, maxChunks = 64): { nx: number; ny: number; nz: number } {
  const cell = kind === "tree" || kind === "bigtree" || kind === "column" || kind === "basalt" || kind === "icepillar"
    ? 0.45
    : 0.55;
  const pillarLike = sizeY > sizeX * 1.6 && sizeY > sizeZ * 1.6;
  const wallLike = sizeX > sizeZ * 1.8 || sizeZ > sizeX * 1.8;
  let nx: number, ny: number, nz: number;
  if (pillarLike) {
    nx = Math.max(1, Math.min(3, Math.ceil(Math.max(sizeX, sizeZ) / Math.max(cell, 0.4))));
    nz = nx;
    ny = Math.max(3, Math.min(12, Math.ceil(sizeY / (cell * 0.85))));
  } else if (wallLike) {
    const along = sizeX >= sizeZ ? sizeX : sizeZ;
    const thick = sizeX >= sizeZ ? sizeZ : sizeX;
    const nAlong = Math.max(2, Math.min(10, Math.ceil(along / cell)));
    const nThick = Math.max(1, Math.min(3, Math.ceil(thick / Math.max(cell * 0.7, 0.25))));
    ny = Math.max(2, Math.min(10, Math.ceil(sizeY / (cell * 0.75))));
    if (sizeX >= sizeZ) {
      nx = nAlong;
      nz = nThick;
    } else {
      nx = nThick;
      nz = nAlong;
    }
  } else {
    nx = Math.max(1, Math.min(8, Math.ceil(sizeX / cell)));
    ny = Math.max(1, Math.min(10, Math.ceil(sizeY / cell)));
    nz = Math.max(1, Math.min(8, Math.ceil(sizeZ / cell)));
  }
  while (nx * ny * nz > maxChunks) {
    if (ny >= nx && ny >= nz && ny > 1) ny--;
    else if (nx >= nz && nx > 1) nx--;
    else if (nz > 1) nz--;
    else break;
  }
  return { nx, ny, nz };
}

/** Same nested loop order as Unity RuntimeMeshChunker.SpawnGrid (y,z,x). */
export function layoutChunks(sd: StructureDef, maxChunks?: number): ChunkCell[] {
  const budget = maxChunks ?? chunkBudgetFor(sd.kind);
  return layoutChunksWithSize(sd, budget).map(({ name, x, y, z, strength }) => ({ name, x, y, z, strength }));
}

function layoutCacheKey(sd: StructureDef, maxChunks: number): string {
  return [
    sd.id, sd.kind, sd.shape, sd.x, sd.y ?? 0, sd.z, sd.h,
    sd.r ?? "", sd.w ?? "", sd.d ?? "", maxChunks,
  ].join("|");
}

/**
 * Scale factory/kit layout (Blender Z-up centers) into world envelope — mirrors
 * Unity RuntimeMeshChunker axis map + AABB fit.
 * @param preserveNames when true, keep Block_DamageLower_* (kits); else Block_Damage_### (plans).
 */
function layoutFromSource(
  sd: StructureDef,
  plan: RuntimePlan,
  maxChunks: number,
  preserveNames: boolean,
  /** PreferFactory / dense kits: never silently clip then re-stretch into the envelope. */
  unclipped = false,
): SizedCell[] | null {
  if (!plan?.chunks || plan.chunks.length < 4) return null;

  const env = destructibleEnvelope(sd);
  type Local = {
    name: string;
    lx: number; ly: number; lz: number;
    sx: number; sy: number; sz: number;
    strength: number;
  };
  const locals: Local[] = [];
  let minX = Infinity, minY = Infinity, minZ = Infinity;
  let maxX = -Infinity, maxY = -Infinity, maxZ = -Infinity;

  for (const c of plan.chunks) {
    if (!c?.center || c.center.length < 3 || !c.size || c.size.length < 3) continue;
    if (c.structural === false) continue;
    // Factory (x,y,z_up) → Unity/world (x, z_up→y, y→z)
    const cx = c.center[0];
    const cy = c.center[2];
    const cz = c.center[1];
    const sx = Math.max(0.05, c.size[0]);
    const sy = Math.max(0.05, c.size[2]);
    const sz = Math.max(0.05, c.size[1]);
    const raw = (c.name || c.id || "").trim();
    locals.push({
      name: raw,
      lx: cx, ly: cy, lz: cz, sx, sy, sz,
      strength: typeof c.strength === "number" ? c.strength : 1,
    });
  }
  // Prefer foundations when truncating under budget (mirrors RuntimeMeshChunker.AdoptPriority).
  locals.sort((a, b) => {
    const pa = adoptPriority(a.name);
    const pb = adoptPriority(b.name);
    if (pa !== pb) return pa - pb;
    return a.name.localeCompare(b.name);
  });
  let budget = maxChunks;
  if (unclipped && locals.length > budget) budget = locals.length;
  if (locals.length > budget) locals.length = budget;
  for (const c of locals) {
    minX = Math.min(minX, c.lx - c.sx * 0.5);
    maxX = Math.max(maxX, c.lx + c.sx * 0.5);
    minY = Math.min(minY, c.ly - c.sy * 0.5);
    maxY = Math.max(maxY, c.ly + c.sy * 0.5);
    minZ = Math.min(minZ, c.lz - c.sz * 0.5);
    maxZ = Math.max(maxZ, c.lz + c.sz * 0.5);
  }
  if (locals.length < 4 || !Number.isFinite(minX)) return null;

  const planSizeX = Math.max(0.01, maxX - minX);
  const planSizeY = Math.max(0.01, maxY - minY);
  const planSizeZ = Math.max(0.01, maxZ - minZ);
  const scaleX = env.sizeX / planSizeX;
  const scaleY = env.sizeY / planSizeY;
  const scaleZ = env.sizeZ / planSizeZ;
  const mortar = 0.035;

  const cells: SizedCell[] = [];
  for (let i = 0; i < locals.length && i < budget; i++) {
    const c = locals[i];
    const wx = env.minX + (c.lx - minX) * scaleX;
    const wy = env.minY + (c.ly - minY) * scaleY;
    const wz = env.minZ + (c.lz - minZ) * scaleZ;
    const hx = Math.max(0.025, c.sx * scaleX * (1 - mortar) * 0.5);
    const hy = Math.max(0.025, c.sy * scaleY * (1 - mortar * 0.6) * 0.5);
    const hz = Math.max(0.025, c.sz * scaleZ * (1 - mortar) * 0.5);
    const fallback = `Block_Damage_${String(i).padStart(3, "0")}`;
    const name = preserveNames && c.name.startsWith("Block_") ? c.name : fallback;
    cells.push({
      name,
      x: wx, y: wy, z: wz,
      strength: c.strength,
      hx, hy, hz,
    });
  }
  return cells.length >= 4 ? cells : null;
}

function layoutFromFactory(sd: StructureDef, maxChunks: number): SizedCell[] | null {
  const kind = (sd.kind || "").trim().toLowerCase();
  const key = planKeyFor(kind);
  const stem = PREFER_FACTORY_STEM[kind] || (key ? PREFER_FACTORY_STEM[key] : undefined);
  if (!stem) return null;
  const plan = loadFactoryManifest(stem);
  if (!plan) return null;
  // Full structural factory ashlar — never clip-then-stretch.
  return layoutFromSource(sd, plan, maxChunks, true, true);
}

function layoutFromDamageKit(sd: StructureDef, maxChunks: number): SizedCell[] | null {
  const kind = (sd.kind || "").trim().toLowerCase();
  const key = planKeyFor(kind);
  // PreferFactory kinds skip thin DamageKits when factory ashlar is available.
  if (preferFactoryKind(kind)) {
    const fromFactory = layoutFromFactory(sd, maxChunks);
    if (fromFactory && fromFactory.length >= 4) return fromFactory;
  }
  const kit = (kind ? loadDamageKit(kind) : null) || (key ? loadDamageKit(key) : null);
  if (!kit) return null;
  return layoutFromSource(sd, kit, maxChunks, true, preferFactoryKind(kind));
}

function layoutFromKit(sd: StructureDef, maxChunks: number): SizedCell[] | null {
  const key = planKeyFor(sd.kind);
  if (!key) return null;
  const kit = loadKit(key);
  if (!kit) return null;
  // KitLayouts for PreferFactory kinds are full structural ashlar — keep unclipped.
  return layoutFromSource(sd, kit, maxChunks, true, preferFactoryKind(sd.kind) || key === "tower");
}

/** Authored contact bonds for the active layout source (DamageKit → KitLayout). */
function bondAdjacencyFor(
  sd: StructureDef,
  maxChunks: number,
  cells: SizedCell[],
): Map<string, string[]> | null {
  const cacheKey = layoutCacheKey(sd, maxChunks);
  if (bondAdjCache.has(cacheKey)) return bondAdjCache.get(cacheKey) ?? null;
  const src = sourcePlanFor(sd);
  if (!src?.bonds?.length) {
    bondAdjCache.set(cacheKey, null);
    return null;
  }
  const names = new Set(cells.map((c) => c.name));
  const adj = new Map<string, string[]>();
  for (const b of src.bonds) {
    const a = (b.a || "").trim();
    const bb = (b.b || "").trim();
    if (!a || !bb || !names.has(a) || !names.has(bb) || a === bb) continue;
    if (!adj.has(a)) adj.set(a, []);
    if (!adj.has(bb)) adj.set(bb, []);
    adj.get(a)!.push(bb);
    adj.get(bb)!.push(a);
  }
  const result = adj.size > 0 ? adj : null;
  bondAdjCache.set(cacheKey, result);
  return result;
}

function layoutFromPlan(sd: StructureDef, maxChunks: number): SizedCell[] | null {
  const key = planKeyFor(sd.kind);
  if (!key) return null;
  const plan = loadPlan(key);
  if (!plan) return null;
  return layoutFromSource(sd, plan, maxChunks, false);
}

function layoutFromGrid(sd: StructureDef, maxChunks: number): SizedCell[] {
  const env = destructibleEnvelope(sd);
  const { nx, ny, nz } = gridCounts(env.sizeX, env.sizeY, env.sizeZ, sd.kind || "", maxChunks);
  const stepX = env.sizeX / nx;
  const stepY = env.sizeY / ny;
  const stepZ = env.sizeZ / nz;
  const wallLike = env.sizeX > env.sizeZ * 1.8 || env.sizeZ > env.sizeX * 1.8;
  const runningBond = wallLike && nx >= 3;
  const seed = hashId(sd.id);
  const cells: SizedCell[] = [];
  let id = 0;
  for (let y = 0; y < ny; y++) {
    const xOff = runningBond && y % 2 === 1 ? stepX * 0.5 : 0;
    let xCount = nx;
    if (runningBond && y % 2 === 1 && nx > 1) xCount = nx - 1;
    for (let z = 0; z < nz; z++) {
      for (let x = 0; x < xCount; x++) {
        const cx = env.minX + (x + 0.5) * stepX + xOff;
        const cy = env.minY + (y + 0.5) * stepY;
        const cz = env.minZ + (z + 0.5) * stepZ;
        const strength = y === 0 ? 1.35 : 1.0 + ((seed + id) % 7) * 0.02;
        cells.push({
          name: `Block_Damage_${String(id).padStart(3, "0")}`,
          x: cx, y: cy, z: cz, strength,
          hx: stepX * 0.5, hy: stepY * 0.5, hz: stepZ * 0.5,
        });
        id++;
      }
    }
  }
  return cells;
}

/** Half-extents of each cell (DamageKits → KitLayouts → Plans → grid). */
export function layoutChunksWithSize(sd: StructureDef, maxChunks?: number): SizedCell[] {
  const budget = maxChunks ?? chunkBudgetFor(sd.kind);
  const key = layoutCacheKey(sd, budget);
  const hit = layoutCache.get(key);
  if (hit) return hit;
  const fromDamage = layoutFromDamageKit(sd, budget);
  if (fromDamage && fromDamage.length >= 4) {
    layoutCache.set(key, fromDamage);
    return fromDamage;
  }
  const fromKit = layoutFromKit(sd, budget);
  if (fromKit && fromKit.length >= 4) {
    layoutCache.set(key, fromKit);
    return fromKit;
  }
  const fromPlan = layoutFromPlan(sd, budget);
  const cells = fromPlan && fromPlan.length >= 4 ? fromPlan : layoutFromGrid(sd, budget);
  layoutCache.set(key, cells);
  return cells;
}

/** True when (x,y,z) still hits intact masonry (broken Block_* = playable holes). */
export function intactSolidAt(
  sd: StructureDef,
  x: number,
  y: number,
  z: number,
  pad: number,
  broken?: ReadonlySet<string> | null,
): boolean {
  if (!contains(sd, x, y, z, pad)) return false;
  if (!broken || broken.size === 0) return true;
  const cells = layoutChunksWithSize(sd);
  let inAnyCell = false;
  for (const c of cells) {
    const inside =
      Math.abs(x - c.x) <= c.hx + pad &&
      Math.abs(y - c.y) <= c.hy + pad &&
      Math.abs(z - c.z) <= c.hz + pad;
    if (!inside) continue;
    inAnyCell = true;
    if (!broken.has(c.name)) return true;
  }
  if (!inAnyCell) return true;
  return false;
}

export function containsSolid(
  sd: StructureDef,
  x: number,
  y: number,
  z: number,
  pad: number,
  broken?: ReadonlySet<string> | null,
): boolean {
  return intactSolidAt(sd, x, y, z, pad, broken);
}

export function pushOutSolid(
  sd: StructureDef,
  x: number,
  z: number,
  pad: number,
  broken?: ReadonlySet<string> | null,
  y = (sd.y ?? 0) + Math.min(1.0, sd.h * 0.45),
): { x: number; z: number } | null {
  if (!broken || broken.size === 0) return pushOut(sd, x, z, pad);
  if (!intactSolidAt(sd, x, y, z, pad, broken)) return null;
  return pushOut(sd, x, z, pad);
}

export function sweepStructureSolid(
  sd: StructureDef,
  ax: number, ay: number, az: number,
  bx: number, by: number, bz: number,
  pad: number,
  broken?: ReadonlySet<string> | null,
): number | null {
  if (!broken || broken.size === 0) return sweepStructure(sd, ax, ay, az, bx, by, bz, pad);
  const bound = sd.shape === "cyl" ? (sd.r ?? 1) : Math.hypot(sd.w ?? 1, sd.d ?? 1) * 0.5;
  const horizontal = Math.hypot(bx - ax, bz - az);
  if (Math.hypot(ax - sd.x, az - sd.z) > bound + horizontal + pad) return null;
  const n = Math.max(1, Math.ceil(Math.hypot(bx - ax, by - ay, bz - az) / 0.12));
  for (let i = 0; i <= n; i++) {
    const t = i / n;
    const x = ax + (bx - ax) * t;
    const y = ay + (by - ay) * t;
    const z = az + (bz - az) * t;
    if (intactSolidAt(sd, x, y, z, pad, broken)) return t;
  }
  return null;
}

export type BrokenChunkHit = {
  ids: string[];
  /** World centers parallel to ids — clients map authored Block_DamageLower_* ashlar by nearest point. */
  centers: Array<{ x: number; y: number; z: number }>;
};

/** Contact pad for support neighbors — keep in sync with DestructibleBuilding.ContactPad (0.12). */
export const CHUNK_CONTACT_PAD = 0.12;

function aabbTouch(a: SizedCell, b: SizedCell, pad = CHUNK_CONTACT_PAD): boolean {
  return (
    Math.abs(a.x - b.x) <= a.hx + b.hx + pad &&
    Math.abs(a.y - b.y) <= a.hy + b.hy + pad &&
    Math.abs(a.z - b.z) <= a.hz + b.hz + pad
  );
}

/** Cells that lose all support paths to ground/anchors after direct hits — cascade collapse. */
function unsupportedAfterBreaks(
  cells: SizedCell[],
  broken: ReadonlySet<string>,
  adj: Map<string, string[]> | null = null,
): SizedCell[] {
  if (cells.length === 0) return [];
  const byName = new Map(cells.map((c) => [c.name, c]));
  const minFoot = Math.min(...cells.map((c) => c.y - c.hy));
  const groundBand = minFoot + 0.4;
  const supported = new Set<string>();
  const q: string[] = [];
  for (const c of cells) {
    if (broken.has(c.name)) continue;
    const anchored =
      c.name.includes("RuinBase") ||
      c.name.includes("Foundation") ||
      c.y - c.hy <= groundBand + 0.05;
    if (anchored) {
      supported.add(c.name);
      q.push(c.name);
    }
  }
  while (q.length) {
    const n = q.pop()!;
    const a = byName.get(n);
    if (!a) continue;
    if (adj) {
      // Authored KitLayout / DamageKit contact bonds (parity with DestructibleBuilding graph).
      for (const m of adj.get(n) || []) {
        if (broken.has(m) || supported.has(m)) continue;
        if (!byName.has(m)) continue;
        supported.add(m);
        q.push(m);
      }
    } else {
      for (const c of cells) {
        if (broken.has(c.name) || supported.has(c.name)) continue;
        if (aabbTouch(a, c)) {
          supported.add(c.name);
          q.push(c.name);
        }
      }
    }
  }
  const extra: SizedCell[] = [];
  for (const c of cells) {
    if (!broken.has(c.name) && !supported.has(c.name)) extra.push(c);
  }
  return extra;
}

/** Material bucket for kind — mirrors DestructibleMaterialCatalog / StructureDestructibleBootstrap. */
function materialForKind(kind: string | undefined | null): string {
  const k = (kind || "").trim().toLowerCase();
  if (k === "tree" || k === "bigtree" || k === "wood") return "wood";
  if (k === "icewall" || k === "icepillar" || k.includes("ice") || k.includes("glacier")) return "ice";
  if (k === "crystal" || k === "glass") return "crystal";
  if (k === "basalt") return "stone";
  return "stone";
}

/**
 * Element vs material multipliers — keep in sync with DestructibleMaterialCatalog defaults.
 * Used so authoritative holes match client ElementScale (fire-on-wood, thunder-on-glass, …).
 */
export function elementIntensityScale(kind: string | undefined | null, element: string | undefined | null): number {
  const e = (element || "").trim().toLowerCase();
  if (!e) return 1;
  const mat = materialForKind(kind);
  const table: Record<string, Record<string, number>> = {
    wood: { fire: 1.55, water: 1.15, ice: 1.0, wind: 1.05, thunder: 1.1, rock: 1.05, gravity: 1.1, chaos: 1.25, light: 1.05 },
    ice: { fire: 1.6, ice: 0.7, water: 0.95, wind: 1.0, thunder: 1.2, rock: 1.05, gravity: 1.1, chaos: 1.25, light: 1.05 },
    crystal: { fire: 1.05, ice: 1.1, water: 0.9, wind: 1.0, thunder: 1.45, rock: 1.15, gravity: 1.1, chaos: 1.3, light: 1.15 },
    stone: { fire: 1.0, ice: 1.05, water: 0.9, wind: 1.0, thunder: 1.15, rock: 1.05, gravity: 1.1, chaos: 1.25, light: 1.05 },
  };
  // light_lance structure damage — same scale as rock pressure when table omits a mat key.
  if (e === "light") return table[mat]?.light ?? table[mat]?.rock ?? 1;
  return table[mat]?.[e] ?? 1;
}

/** Softener elements that leave residual strength scale for successive hits (client MaterialWeakenZone parity). */
export function isSoftenElement(element: string | undefined | null): boolean {
  const e = (element || "").trim().toLowerCase();
  return e === "water" || e === "ice" || e === "fire" || e === "thunder" || e === "chaos" || e === "chaos_neutral" || e === "wind";
}

export function softenAmountForElement(element: string | undefined | null): number {
  const e = (element || "").trim().toLowerCase();
  if (e === "water") return 0.28;
  if (e === "ice") return 0.4;
  if (e === "fire") return 0.38;
  if (e === "thunder") return 0.42;
  if (e === "chaos" || e === "chaos_neutral") return 0.48;
  if (e === "wind") return 0.18;
  return 0;
}

/** Softener sphere radius — mirrors MaterialWeakenZone (max(0.35,r)*1.35). */
export function softenBlastRadius(radius: number): number {
  return Math.max(0.35, radius) * 1.35;
}

/** Bond damage fraction — mirrors MaterialWeakenZone bondMul × amount. */
export function softenBondDamageForElement(element: string | undefined | null, amount: number): number {
  const e = (element || "").trim().toLowerCase();
  const bondMul = e === "water" ? 0.62 : e === "thunder" ? 0.72 : e === "wind" ? 0.35 : 0.42;
  return Math.max(0.05, Math.min(0.85, amount * bondMul));
}

export function bondEdgeKey(a: string, b: string): string {
  return a < b ? `${a}|${b}` : `${b}|${a}`;
}

/** Drop severed edges from authored adjacency (client DamageBond → support path cut). */
export function filterBondAdjacency(
  adj: Map<string, string[]> | null,
  severed: ReadonlySet<string> | null | undefined,
): Map<string, string[]> | null {
  if (!adj || !severed || severed.size === 0) return adj;
  const out = new Map<string, string[]>();
  for (const [a, list] of adj) {
    const kept = list.filter((b) => !severed.has(bondEdgeKey(a, b)));
    if (kept.length) out.set(a, kept);
  }
  return out.size > 0 ? out : null;
}

/**
 * Softener mortar cut — parity with MaterialWeakenZone DamageBond.
 * Mutates bondHealth (edge → remaining 0..1) and severed (edge keys).
 */
export function applySoftenBondCuts(
  sd: StructureDef,
  ox: number,
  oy: number,
  oz: number,
  radius: number,
  element: string | undefined | null,
  bondHealth: Map<string, number>,
  severed: Set<string>,
): void {
  if (!isSoftenElement(element)) return;
  const amount = softenAmountForElement(element);
  if (amount <= 0) return;
  const bondDmg = softenBondDamageForElement(element, amount);
  const cells = layoutChunksWithSize(sd);
  const adj = bondAdjacencyFor(sd, chunkBudgetFor(sd.kind), cells);
  if (!adj || adj.size === 0) return;
  const r2 = softenBlastRadius(radius) ** 2;
  const inRadius = new Set<string>();
  for (const c of cells) {
    const d2 = (c.x - ox) ** 2 + (c.y - oy) ** 2 + (c.z - oz) ** 2;
    if (d2 <= r2) inRadius.add(c.name);
  }
  for (const a of inRadius) {
    for (const b of adj.get(a) || []) {
      if (!inRadius.has(b) || a >= b) continue; // undirected once
      const key = bondEdgeKey(a, b);
      if (severed.has(key)) continue;
      const prev = bondHealth.get(key) ?? 1;
      const next = Math.max(0, prev - bondDmg);
      bondHealth.set(key, next);
      if (next < 0.15) severed.add(key);
    }
  }
}

/** Optional spell routing — mirrors Unity DestructionSpellRouter (wind cut / quake / tele). */
export type PredictSpellOpts = {
  spellId?: string | null;
  /** Aim / blast direction (world). Used for wind slab cuts. */
  dirX?: number;
  dirY?: number;
  dirZ?: number;
};

export function isWindCutSpell(
  element: string | null | undefined,
  spellId: string | null | undefined,
): boolean {
  const e = (element ?? "").trim().toLowerCase();
  const s = (spellId ?? "").trim().toLowerCase();
  return e === "wind" || s.includes("blade") || s.includes("slash");
}

export function isQuakeSpell(
  element: string | null | undefined,
  spellId: string | null | undefined,
): boolean {
  const e = (element ?? "").trim().toLowerCase();
  const s = (spellId ?? "").trim().toLowerCase();
  return s === "rock_quake" || (e === "rock" && s.includes("quake"));
}

export function isTeleSpell(
  element: string | null | undefined,
  spellId: string | null | undefined,
): boolean {
  const e = (element ?? "").trim().toLowerCase();
  const s = (spellId ?? "").trim().toLowerCase();
  return e === "gravity" || s.includes("tele");
}

function normalizeDir(x: number, y: number, z: number): { x: number; y: number; z: number } {
  const len = Math.hypot(x, y, z);
  if (len < 1e-6) return { x: 0, y: 0, z: 1 };
  return { x: x / len, y: y / len, z: z / len };
}

function finalizeBrokenHits(
  sd: StructureDef,
  cells: SizedCell[],
  hits: SizedCell[],
  hitNames: Set<string>,
  priorBroken: ReadonlySet<string> | null,
  severedBonds: ReadonlySet<string> | null,
): BrokenChunkHit {
  const allBroken = new Set<string>(priorBroken ?? []);
  for (const n of hitNames) allBroken.add(n);
  const adj = filterBondAdjacency(bondAdjacencyFor(sd, chunkBudgetFor(sd.kind), cells), severedBonds);
  for (const c of unsupportedAfterBreaks(cells, allBroken, adj)) {
    if (hitNames.has(c.name)) continue;
    hits.push(c);
    hitNames.add(c.name);
  }
  return {
    ids: hits.map((c) => c.name),
    centers: hits.map((c) => ({ x: c.x, y: c.y, z: c.z })),
  };
}

/**
 * Wind blade / gust slab — parity with DestructibleBuilding.ApplyDirectionalCut (no mesh OpenFracture).
 * Plane normal = cut direction; keep chunks within thickness of the plane and along 0..length.
 */
export function predictDirectionalCut(
  sd: StructureDef,
  ox: number,
  oy: number,
  oz: number,
  dirX: number,
  dirY: number,
  dirZ: number,
  length: number,
  thickness: number,
  intensity: number,
  priorBroken: ReadonlySet<string> | null = null,
  element: string | null = "wind",
  strengthScale: ReadonlyMap<string, number> | null = null,
  severedBonds: ReadonlySet<string> | null = null,
): BrokenChunkHit {
  const cells = layoutChunksWithSize(sd);
  const dir = normalizeDir(dirX, dirY, dirZ);
  // Client starts the slab slightly behind the hit so the plane catches face bricks.
  const originX = ox - dir.x * 0.2;
  const originY = oy - dir.y * 0.2;
  const originZ = oz - dir.z * 0.2;
  const half = Math.max(0.08, thickness * 0.5);
  const len = Math.max(0.5, length);
  const scaled = intensity * elementIntensityScale(sd.kind, element);
  const hits: SizedCell[] = [];
  const hitNames = new Set<string>();
  for (const c of cells) {
    if (priorBroken?.has(c.name)) continue;
    const vx = c.x - originX;
    const vy = c.y - originY;
    const vz = c.z - originZ;
    const along = vx * dir.x + vy * dir.y + vz * dir.z;
    if (along < -0.1 || along > len) continue;
    // Radial distance to the cut ray (not plane-distance≡|along| — that collapsed long slabs).
    const dist = Math.hypot(vx - dir.x * along, vy - dir.y * along, vz - dir.z * along);
    const alongExtent = Math.abs(dir.x) * c.hx + Math.abs(dir.y) * c.hy + Math.abs(dir.z) * c.hz;
    const extentPerp = Math.sqrt(
      Math.max(0, c.hx * c.hx + c.hy * c.hy + c.hz * c.hz - alongExtent * alongExtent),
    );
    // AABB radial extent + mortar pad (CHUNK_CONTACT_PAD) — parity with ApplyDirectionalCut.
    if (dist > half + extentPerp + CHUNK_CONTACT_PAD) continue;
    const soft = strengthScale?.get(c.name) ?? 1;
    const need = c.strength * Math.max(0.08, soft) * 0.55;
    // Along-slab falloff: stronger near the entry face.
    const falloff = 1 - Math.min(1, Math.max(0, along) / Math.max(0.01, len)) * 0.35;
    if (scaled * falloff >= need * 0.28) {
      hits.push(c);
      hitNames.add(c.name);
    }
  }
  if (hits.length === 0 && cells.length > 0 && scaled > 0.5) {
    // Nearest cell to the cut origin still in front of the blade.
    let best: SizedCell | null = null;
    let bestD = Infinity;
    for (const c of cells) {
      if (priorBroken?.has(c.name)) continue;
      const vx = c.x - originX;
      const vy = c.y - originY;
      const vz = c.z - originZ;
      const along = vx * dir.x + vy * dir.y + vz * dir.z;
      if (along < -0.1 || along > len) continue;
      const d = vx * vx + vy * vy + vz * vz;
      if (d < bestD) {
        bestD = d;
        best = c;
      }
    }
    if (best) {
      hits.push(best);
      hitNames.add(best.name);
    }
  }
  return finalizeBrokenHits(sd, cells, hits, hitNames, priorBroken, severedBonds);
}

export function predictBrokenChunks(
  sd: StructureDef,
  ox: number,
  oy: number,
  oz: number,
  radius: number,
  intensity: number,
  priorBroken: ReadonlySet<string> | null = null,
  element: string | null = null,
  /** Residual strength scales from prior elemental softeners (name → 0..1 multiplier). */
  strengthScale: ReadonlyMap<string, number> | null = null,
  /** Softener-severed contact bonds (edge keys from bondEdgeKey). */
  severedBonds: ReadonlySet<string> | null = null,
  /** Spell routing (wind slab / foundation quake / tele). */
  spell: PredictSpellOpts | null = null,
): BrokenChunkHit {
  const spellId = spell?.spellId ?? null;

  // Wind: authoritative directional slab (same contract as ApplyDirectionalCut).
  if (isWindCutSpell(element, spellId)) {
    const dirX = spell?.dirX ?? 0;
    const dirY = spell?.dirY ?? 0;
    const dirZ = spell?.dirZ ?? 0;
    const dir = normalizeDir(dirX, dirY, dirZ);
    const length = Math.max(1.2, radius * 2.5);
    const thickness = 0.35;
    return predictDirectionalCut(
      sd,
      ox,
      oy,
      oz,
      dir.x,
      dir.y,
      dir.z,
      length,
      thickness,
      intensity,
      priorBroken,
      element ?? "wind",
      strengthScale,
      severedBonds,
    );
  }

  const cells = layoutChunksWithSize(sd);
  let useOx = ox;
  let useOy = oy;
  let useOz = oz;
  let r = Math.max(0.25, radius);
  const quake = isQuakeSpell(element, spellId);
  const tele = isTeleSpell(element, spellId);
  let minFoot = Infinity;
  if (cells.length > 0) {
    for (const c of cells) minFoot = Math.min(minFoot, c.y - c.hy);
  }
  if (quake && Number.isFinite(minFoot)) {
    // ApplyQuakeToFoundations: blast near foot anchors with a wider band.
    useOy = minFoot + 0.25;
    r = Math.max(r, 1.2, radius * 1.5);
  }
  if (tele) {
    // TryTelekinesisRip uses a tighter rip radius around the grab point.
    r = Math.max(0.35, Math.min(r, Math.max(0.55, radius)));
  }

  const scaled = intensity * elementIntensityScale(sd.kind, element);
  const hits: SizedCell[] = [];
  const hitNames = new Set<string>();
  const heightBand = Math.max(1.1, r * 0.85);
  for (const c of cells) {
    if (priorBroken?.has(c.name)) continue;
    const dx = c.x - useOx;
    const dy = c.y - useOy;
    const dz = c.z - useOz;
    const dist = Math.sqrt(dx * dx + dy * dy + dz * dz);
    if (dist > r) continue;
    const falloff = 1 - Math.min(1, dist / r);
    const soft = strengthScale?.get(c.name) ?? 1;
    const need = c.strength * Math.max(0.08, soft) * 0.55;
    let boost = 1;
    if (quake) {
      const nearFoot = c.y - c.hy <= minFoot + heightBand;
      const namedBase = /RuinBase|foundation|plinth/i.test(c.name);
      if (nearFoot || namedBase) boost = 1.4;
    }
    if (tele) boost = 1.15;
    if (scaled * falloff * boost >= need * 0.35) {
      hits.push(c);
      hitNames.add(c.name);
    }
  }
  if (hits.length === 0 && cells.length > 0 && scaled > 0.5) {
    let best = cells[0];
    let bestD = Infinity;
    for (const c of cells) {
      if (priorBroken?.has(c.name)) continue;
      const d = (c.x - useOx) ** 2 + (c.y - useOy) ** 2 + (c.z - useOz) ** 2;
      if (d < bestD) {
        bestD = d;
        best = c;
      }
    }
    if (bestD <= (r * 1.25) ** 2 && !priorBroken?.has(best.name)) {
      hits.push(best);
      hitNames.add(best.name);
    }
  }
  return finalizeBrokenHits(sd, cells, hits, hitNames, priorBroken, severedBonds);
}

export function predictBrokenChunkIds(
  sd: StructureDef,
  ox: number,
  oy: number,
  oz: number,
  radius: number,
  intensity: number,
): string[] {
  return predictBrokenChunks(sd, ox, oy, oz, radius, intensity).ids;
}

/** Minimum ashlar ids in one hit before suite-F masonry splash can fire. */
export const MASONRY_CASCADE_SPLASH_MIN_CHUNKS = 8;

export type MasonryCascadeSplashHit = {
  id: string;
  damage: number;
  ox: number;
  oy: number;
  oz: number;
  dx: number;
  dz: number;
};

/**
 * Authoritative DebrisImpactRelay analogue: a large localized cascade sprays
 * reduced rock damage onto nearby cover (structures + icewalls). Pure plan —
 * BrawlRoom applies via damageStructure/damageWall with splashDepth guard.
 */
export function planMasonryCascadeSplash(
  source: StructureDef,
  neighbors: ReadonlyArray<StructureDef>,
  opts: {
    chunkCount: number;
    ox: number;
    oy: number;
    oz: number;
    parentAmount: number;
    /** surfaceDistance from structures.ts — injected to avoid cycles. */
    surfaceDistance: (s: StructureDef, x: number, z: number) => number;
  },
): MasonryCascadeSplashHit[] {
  const { chunkCount, ox, oy, oz, parentAmount, surfaceDistance } = opts;
  if (chunkCount < MASONRY_CASCADE_SPLASH_MIN_CHUNKS) return [];
  const radius = Math.min(4.5, 2.2 + chunkCount * 0.045);
  const energy = Math.min(48, 12 + chunkCount * 1.05 + Math.max(0, parentAmount) * 0.12);
  const hits: MasonryCascadeSplashHit[] = [];
  for (const other of neighbors) {
    if (!other?.id || other.id === source.id) continue;
    if (other.fixed) continue;
    const d = surfaceDistance(other, source.x, source.z);
    if (d > radius) continue;
    const dx = other.x - ox;
    const dz = other.z - oz;
    const h = Math.hypot(dx, dz) || 1;
    const falloff = Math.max(0.2, 1 - (d / Math.max(0.01, radius)) * 0.55);
    hits.push({
      id: other.id,
      damage: energy * falloff,
      ox,
      oy,
      oz,
      dx: dx / h,
      dz: dz / h,
    });
  }
  return hits;
}
