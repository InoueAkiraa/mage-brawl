// Game data shared with the Godot client: both sides read the same JSON files in client/data.
import { readdirSync, readFileSync } from "node:fs";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const dataDir = resolve(here, "../../client/data");

export interface ZoneDef {
  radius: number; time: number; pull: number; dps: number;
  structureDps?: number;
  wet?: boolean;
  slow?: number;       // seconds of slow refreshed on everyone standing inside
}

export interface SpellDef {
  id: string;
  element: string;     // the loadout slot: one spell per element
  name: string;
  /** projectile/lob fly; self buffs around the caster; nova hits around the caster; leap throws the caster. */
  type: "projectile" | "lob" | "self" | "nova" | "leap" | "wall";
  cost: number;
  cooldown: number;
  speed?: number;
  gravity?: number;
  radius: number;
  range?: number;
  damage?: number;
  knock?: number;
  lift?: number;
  aoe?: number;
  aoeDamage?: number;
  burn?: { dps: number; time: number };
  slow?: { mult: number; time: number };
  stun?: number;
  pierce?: boolean;
  heal?: number;
  zone?: ZoneDef;
  structure?: number;   // damage dealt to arena structures
  multi?: { count: number; spread: number };   // several projectiles in a fan, spread in radians
  shield?: { mult: number; time: number };     // incoming damage multiplier while it lasts
  leap?: { forward: number; up: number };
  wall?: { width: number; depth: number; height: number; hp: number; time: number };
}

export interface PlayerTuning {
  maxHp: number;
  maxMana: number;
  manaRegen: number;
  moveSpeed: number;
  respawnTime: number;
  hitRadius: number;
  hitHeight: number;
}

export interface StructureDef {
  id: string;
  kind: string;     // tower, column, wall, arcade, shrine, parapet, ruin, reliquary, statue, crystal, icepillar, basalt, tree, boulder, bigtree, obelisk
  shape: "cyl" | "box";
  x: number;
  z: number;
  h: number;
  y?: number;       // optional base height for temporary ice walls
  hp: number;
  r?: number;       // cyl
  w?: number;       // box: width along local X
  d?: number;       // box: depth along local Z
  ry?: number;      // box: rotation around Y (Godot convention)
  fixed?: boolean;  // indestructible (forest border trees, trap obelisks)
  spell?: string;   // obelisk: the spell its trap casts (colors the client model)
}

/** A walkable piece of floor, top at y (default 0). `move` slides it back and forth along (x, z). */
export interface FloorDef {
  shape: "cyl" | "box";
  x: number;
  z: number;
  y?: number;
  r?: number;
  w?: number;
  d?: number;
  ry?: number;
  move?: { x: number; z: number; period: number; phase?: number };
}

/** Ground that burns whoever stands on it. */
export interface HazardDef { kind: "lava"; x: number; z: number; r: number; dps: number; burn: number }

/** An obelisk that casts `spell`: "aim" shoots at the nearest wizard in range, "nova" pulses when one is close. */
export interface TrapDef { id: string; spell: string; mode: "aim" | "nova"; every: number; range: number; power: number }

export interface ArenaDef {
  id: string;
  name: string;
  order: number;
  radius: number;       // bounds of the playable area
  killY: number;
  friction?: number;    // ground grip multiplier (ice < 1); client movement and bots
  floors: FloorDef[];
  spawns: [number, number, number][];
  structures: StructureDef[];
  hazards?: HazardDef[];
  traps?: TrapDef[];
}

const spellFile = JSON.parse(readFileSync(resolve(dataDir, "spells.json"), "utf8"));

export interface UltimateDef {
  id: string; name: string; subtitle: string; color: string; element: string;
  duration: number; gravityMult?: number; frictionMult?: number;
}
export const COMBAT = spellFile.combat as {
  castRecovery:number; controlImmunity:number; knockWindow:number; knockRepeatMultiplier:number;
  wetTime:number; wetThunderBonus:number; wetFreezeTime:number; wetBurnMultiplier:number;
  ultimateKills:number; ultWarning:number;
};
export const ULTIMATES = new Map<string, UltimateDef>((spellFile.ultimates as UltimateDef[]).map(u => [u.id,u]));
export const DEFAULT_ULTIMATE = "meteorfall";
export const PLAYER: PlayerTuning = spellFile.player;
/** Shattered mana crystal: no damage, a shockwave that throws wizards outward (ring-out risk). */
export const CRYSTAL_BURST: { radius: number; knock: number; lift: number } = spellFile.crystalBurst;
export const STRUCTURE_RESPAWN: number = spellFile.structureRespawn;
export const SPELLS: Map<string, SpellDef> = new Map(
  (spellFile.spells as SpellDef[]).map((s) => [s.id, s]),
);
/** Element ids in hotbar order, and the spells of each one (first = default pick). */
export const ELEMENTS: string[] = [...new Set([...SPELLS.values()].map((s) => s.element))];
export const SPELLS_BY_ELEMENT: Map<string, SpellDef[]> = new Map(
  ELEMENTS.map((e) => [e, [...SPELLS.values()].filter((s) => s.element === e)]),
);
/** Every arena in client/data/arenas, by id, in menu order. */
export const ARENAS: Map<string, ArenaDef> = new Map(
  readdirSync(resolve(dataDir, "arenas"))
    .filter((f) => f.endsWith(".json"))
    .map((f) => JSON.parse(readFileSync(resolve(dataDir, "arenas", f), "utf8")) as ArenaDef)
    .sort((a, b) => a.order - b.order)
    .map((a) => [a.id, a]),
);
export const DEFAULT_ARENA = "island";
