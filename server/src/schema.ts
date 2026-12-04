import { schema, t } from "@colyseus/schema";

export const Player = schema({
  name: t.string().default(""),
  x: t.number().default(0),
  y: t.number().default(0),
  z: t.number().default(0),
  ry: t.number().default(0),
  hp: t.number().default(100),
  mana: t.number().default(100),
  team: t.uint8().default(0),
  alive: t.boolean().default(true),
  kills: t.uint16().default(0),
  deaths: t.uint16().default(0),
  element: t.string().default("fire"),
  casts: t.uint16().default(0),       // increments on every cast: clients play the cast animation
  burn: t.number().default(0),        // seconds left of each status effect
  slow: t.number().default(0),
  stun: t.number().default(0),
  shield: t.number().default(0),
  wet: t.number().default(0),
  frozen: t.number().default(0),
  slowMult: t.number().default(1),
  slowKind: t.string().default(""),
  ultimate: t.string().default("meteorfall"),
  ultCharge: t.uint8().default(0),
  ultUsed: t.boolean().default(false),      // seconds left of a damage-reducing barrier
  bot: t.boolean().default(false),
}, "Player");

export const Projectile = schema({
  kind: t.string().default(""),
  owner: t.string().default(""),
  x: t.number().default(0),
  y: t.number().default(0),
  z: t.number().default(0),
  vx: t.number().default(0),
  vy: t.number().default(0),
  vz: t.number().default(0),
  landX: t.number().default(0), landY: t.number().default(0), landZ: t.number().default(0),
}, "Projectile");

export const Zone = schema({
  kind: t.string().default(""),
  owner: t.string().default(""),
  team: t.uint8().default(0),
  x: t.number().default(0),
  y: t.number().default(0),
  z: t.number().default(0),
  radius: t.number().default(1),
  ttl: t.number().default(1),
}, "Zone");

export const StructureState = schema({
  hp: t.number().default(1),
  maxHp: t.number().default(1),
}, "StructureState");

export const IceWall = schema({
  owner: t.string().default(""),
  x: t.number().default(0), y: t.number().default(0), z: t.number().default(0),
  ry: t.number().default(0), w: t.number().default(4.8), h: t.number().default(2.9),
  d: t.number().default(0.75), hp: t.number().default(52), maxHp: t.number().default(52),
  ttl: t.number().default(6),
}, "IceWall");

export const CataclysmMark = schema({
  x: t.number().default(0), y: t.number().default(0), z: t.number().default(0),
  radius: t.number().default(3), at: t.number().default(0), kind: t.string().default(""),
}, "CataclysmMark");

export const BrawlState = schema({
  phase: t.string().default("lobby"),   // lobby | countdown | playing | ended
  mode: t.string().default("ffa"),      // ffa | 2v2
  host: t.string().default(""),
  arena: t.string().default("island"),  // arena id (client/data/arenas/<id>.json), host picks in the lobby
  clock: t.number().default(0),         // room time in seconds: moving floors follow it
  timeLeft: t.number().default(0),
  targetScore: t.uint8().default(10),
  scoreA: t.uint16().default(0),        // 2v2 team scores (team 1 = A, team 2 = B)
  scoreB: t.uint16().default(0),
  winner: t.string().default(""),
  players: t.map(Player),
  projectiles: t.map(Projectile),
  zones: t.map(Zone),
  structures: t.map(StructureState),
  walls: t.map(IceWall),
  cataclysm: t.string().default(""),
  cataclysmOwner: t.string().default(""),
  cataclysmStart: t.number().default(0),
  cataclysmEnd: t.number().default(0),
  gravityMult: t.number().default(1),
  frictionMult: t.number().default(1),
  marks: t.map(CataclysmMark),
}, "BrawlState");

export type PlayerT = InstanceType<typeof Player>;
export type ProjectileT = InstanceType<typeof Projectile>;
export type ZoneT = InstanceType<typeof Zone>;
export type BrawlStateT = InstanceType<typeof BrawlState>;
