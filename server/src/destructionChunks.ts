/**
 * Deterministic chunk layout + impact break prediction for structure destruction sync.
 * Names match Unity RuntimeMeshChunker / BindChunks: Block_Damage_000 …
 * Envelope uses StructureDef (server authority); clients should prefer the same
 * envelope when spawning proxy chunks so brokenChunkIds line up.
 */
import type { StructureDef } from "./data.js";
import { contains, pushOut, sweepStructure } from "./structures.js";

export type ChunkCell = {
  name: string;
  x: number;
  y: number;
  z: number;
  strength: number;
};

function hashId(id: string): number {
  let h = 17;
  for (let i = 0; i < id.length; i++) h = (h * 31 + id.charCodeAt(i)) | 0;
  return Math.abs(h);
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
      // Trunk only — lower ~42% of height, tighter radius (canopy stays visual).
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
  if (kind === "statue") {
    h = Math.max(0.8, sd.h * 0.75);
    w *= 0.7;
    d *= 0.7;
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
export function layoutChunks(sd: StructureDef, maxChunks = 64): ChunkCell[] {
  return layoutChunksWithSize(sd, maxChunks).map(({ name, x, y, z, strength }) => ({ name, x, y, z, strength }));
}

type SizedCell = ChunkCell & { hx: number; hy: number; hz: number };
const layoutCache = new Map<string, SizedCell[]>();

function layoutCacheKey(sd: StructureDef, maxChunks: number): string {
  return [
    sd.id, sd.kind, sd.shape, sd.x, sd.y ?? 0, sd.z, sd.h,
    sd.r ?? "", sd.w ?? "", sd.d ?? "", maxChunks,
  ].join("|");
}

/** Half-extents of each grid cell (tiles the destructible envelope without gaps). */
export function layoutChunksWithSize(sd: StructureDef, maxChunks = 64): SizedCell[] {
  const key = layoutCacheKey(sd, maxChunks);
  const hit = layoutCache.get(key);
  if (hit) return hit;
  const env = destructibleEnvelope(sd);
  const { nx, ny, nz } = gridCounts(env.sizeX, env.sizeY, env.sizeZ, sd.kind || "", maxChunks);
  const stepX = env.sizeX / nx;
  const stepY = env.sizeY / ny;
  const stepZ = env.sizeZ / nz;
  const wallLike = env.sizeX > env.sizeZ * 1.8 || env.sizeZ > env.sizeX * 1.8;
  const runningBond = wallLike && nx >= 3;
  const seed = hashId(sd.id);
  const cells: Array<ChunkCell & { hx: number; hy: number; hz: number }> = [];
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
  // Outside the chunk grid but still in the StructureDef envelope (bond gaps / canopy) stays solid.
  if (!inAnyCell) return true;
  return false;
}

/** Envelope contains, but open through broken chunk holes. */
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

/** Push out of intact masonry only; standing in a hole returns null (clear). */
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

/** Segment sweep that ignores broken chunk volumes (projectiles pass through holes). */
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


/** Predict which Block_* names break for a structure impact (mirrors Sim.apply_impact falloff). */
export function predictBrokenChunkIds(
  sd: StructureDef,
  ox: number,
  oy: number,
  oz: number,
  radius: number,
  intensity: number,
): string[] {
  const cells = layoutChunks(sd);
  const r = Math.max(0.25, radius);
  const broken: string[] = [];
  for (const c of cells) {
    const dx = c.x - ox;
    const dy = c.y - oy;
    const dz = c.z - oz;
    const dist = Math.sqrt(dx * dx + dy * dy + dz * dz);
    if (dist > r) continue;
    const falloff = 1 - Math.min(1, dist / r);
    const need = c.strength * 0.55;
    if (intensity * falloff >= need * 0.35) broken.push(c.name);
  }
  // Always break at least the nearest cell on a solid hit so clients see a hole.
  if (broken.length === 0 && cells.length > 0 && intensity > 0.5) {
    let best = cells[0];
    let bestD = Infinity;
    for (const c of cells) {
      const d = (c.x - ox) ** 2 + (c.y - oy) ** 2 + (c.z - oz) ** 2;
      if (d < bestD) {
        bestD = d;
        best = c;
      }
    }
    if (bestD <= (r * 1.25) ** 2) broken.push(best.name);
  }
  return broken;
}
