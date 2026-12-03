// Arena floors: discs and rotated boxes, some sliding back and forth with time.
// The client computes the same offsets from the synced state.clock.
import type { ArenaDef, FloorDef } from "./data.js";

/** Where a moving floor is at time t, relative to its rest position. */
export function floorOffset(f: FloorDef, t: number): { x: number; z: number } {
  if (!f.move) return { x: 0, z: 0 };
  const s = Math.sin((t / f.move.period) * Math.PI * 2 + (f.move.phase ?? 0));
  return { x: f.move.x * s, z: f.move.z * s };
}

/** Distance from (x, z) to the edge of the floor, positive inside. */
function inside(f: FloorDef, x: number, z: number, t: number): number {
  const o = floorOffset(f, t);
  const dx = x - f.x - o.x, dz = z - f.z - o.z;
  if (f.shape === "cyl") return (f.r ?? 1) - Math.hypot(dx, dz);
  const c = Math.cos(f.ry ?? 0), n = Math.sin(f.ry ?? 0);
  const lx = dx * c - dz * n, lz = dx * n + dz * c;
  return Math.min((f.w ?? 1) / 2 - Math.abs(lx), (f.d ?? 1) / 2 - Math.abs(lz));
}

export interface FloorHit { floor: FloorDef; y: number; inside: number; cx: number; cz: number }

/** The floor under (x, z) at time t, or null over the void. Overlaps keep the one reaching farthest. */
export function floorAt(arena: ArenaDef, x: number, z: number, t: number): FloorHit | null {
  let best: FloorHit | null = null;
  for (const f of arena.floors) {
    const d = inside(f, x, z, t);
    if (d < 0 || (best && d <= best.inside)) continue;
    const o = floorOffset(f, t);
    best = { floor: f, y: f.y ?? 0, inside: d, cx: f.x + o.x, cz: f.z + o.z };
  }
  return best;
}

/** The floor whose edge is closest to (x, z), for a wizard in the air looking for somewhere to land. */
export function nearestFloor(arena: ArenaDef, x: number, z: number, t: number): FloorHit {
  let best: FloorHit | null = null;
  for (const f of arena.floors) {
    const d = inside(f, x, z, t);
    if (best && d <= best.inside) continue;
    const o = floorOffset(f, t);
    best = { floor: f, y: f.y ?? 0, inside: d, cx: f.x + o.x, cz: f.z + o.z };
  }
  return best!;
}
