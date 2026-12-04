// Geometry for arena structures: vertical cylinders and Y-rotated boxes standing on y = 0.
// Box rotation follows Godot: local +X maps to (cos ry, -sin ry), local +Z to (sin ry, cos ry).
import type { StructureDef } from "./data.js";

function toLocal(s: StructureDef, x: number, z: number) {
  const dx = x - s.x, dz = z - s.z;
  const c = Math.cos(s.ry ?? 0), n = Math.sin(s.ry ?? 0);
  return { lx: dx * c - dz * n, lz: dx * n + dz * c };
}

function toWorld(s: StructureDef, lx: number, lz: number) {
  const c = Math.cos(s.ry ?? 0), n = Math.sin(s.ry ?? 0);
  return { x: s.x + lx * c + lz * n, z: s.z - lx * n + lz * c };
}

/** Horizontal distance from (x, z) to the structure's outline; 0 when inside. */
export function surfaceDistance(s: StructureDef, x: number, z: number): number {
  if (s.shape === "cyl") return Math.max(0, Math.hypot(x - s.x, z - s.z) - (s.r ?? 1));
  const { lx, lz } = toLocal(s, x, z);
  const ex = Math.max(0, Math.abs(lx) - (s.w ?? 1) / 2);
  const ez = Math.max(0, Math.abs(lz) - (s.d ?? 1) / 2);
  return Math.hypot(ex, ez);
}

/** True when the point is inside the structure grown by `pad`, below its top. */
export function contains(s: StructureDef, x: number, y: number, z: number, pad: number): boolean {
  if (y > (s.y ?? 0) + s.h + pad || y < (s.y ?? 0) - pad) return false;
  return surfaceDistance(s, x, z) <= pad;
}

/** Pushes a circle of radius `pad` at (x, z) out of the structure. Returns null when clear. */
export function pushOut(s: StructureDef, x: number, z: number, pad: number): { x: number; z: number } | null {
  if (s.shape === "cyl") {
    const dx = x - s.x, dz = z - s.z, d = Math.hypot(dx, dz), min = (s.r ?? 1) + pad;
    if (d >= min || d < 1e-4) return null;
    return { x: s.x + (dx / d) * min, z: s.z + (dz / d) * min };
  }
  const hw = (s.w ?? 1) / 2 + pad, hd = (s.d ?? 1) / 2 + pad;
  const { lx, lz } = toLocal(s, x, z);
  if (Math.abs(lx) >= hw || Math.abs(lz) >= hd) return null;
  // Leave through the nearest face.
  const px = hw - Math.abs(lx), pz = hd - Math.abs(lz);
  const out = px < pz ? { lx: Math.sign(lx || 1) * hw, lz } : { lx, lz: Math.sign(lz || 1) * hd };
  return toWorld(s, out.lx, out.lz);
}

/** Point on the structure's axis/center at height y, used as an explosion origin. */
export function center(s: StructureDef): { x: number; y: number; z: number } {
  return { x: s.x, y: s.h * 0.5, z: s.z };
}

/** Segment entry into expanded geometry; interval bounded below a fifth of the thinnest wall. */
export function sweepStructure(s: StructureDef, ax:number, ay:number, az:number, bx:number, by:number, bz:number, pad:number): number | null {
  // Broad phase rejects non-near structures before sampling.
  const bound = s.shape === "cyl" ? (s.r ?? 1) : Math.hypot(s.w ?? 1,s.d ?? 1)*0.5;
  const horizontal = Math.hypot(bx-ax,bz-az);
  if (Math.hypot(ax-s.x,az-s.z) > bound+horizontal+pad) return null;
  const n = Math.max(1, Math.ceil(Math.hypot(bx-ax,by-ay,bz-az)/0.12));
  for(let i=0;i<=n;i++){
    const t=i/n;
    if(contains(s,ax+(bx-ax)*t,ay+(by-ay)*t,az+(bz-az)*t,pad)) return t;
  }
  return null;
}
