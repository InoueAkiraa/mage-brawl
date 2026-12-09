// Authoritative wizard brawl room.
// The server owns spells, projectiles, damage, status effects, scoring and bots.
// Each client owns its own movement and reports it ("move"); the server sends knockback
// back to that client ("knock"), and the client applies it locally.
import { Room, Client } from "colyseus";
import { BrawlState, Player, Projectile, StructureState, Zone, IceWall, CataclysmMark, type BrawlStateT, type PlayerT, type ProjectileT } from "./schema.js";
import {
  ARENAS, CRYSTAL_BURST, DEFAULT_ARENA, ELEMENTS, PLAYER, SPELLS, SPELLS_BY_ELEMENT, STRUCTURE_RESPAWN, COMBAT, ULTIMATES, DEFAULT_ULTIMATE,
  type ArenaDef, type SpellDef, type StructureDef, type TrapDef,
} from "./data.js";
import { floorAt, floorOffset, nearestFloor, type FloorHit } from "./floors.js";
import { pushOut, surfaceDistance } from "./structures.js";
import {
  predictBrokenChunks,
  containsSolid,
  pushOutSolid,
  sweepStructureSolid,
  layoutChunksWithSize,
  isSoftenElement,
  softenAmountForElement,
  applySoftenBondCuts,
  softenBlastRadius,
  planMasonryCascadeSplash,
  MASONRY_CASCADE_SPLASH_MIN_CHUNKS,
} from "./destructionChunks.js";

const TICK_MS = 1000 / 30;
const GRAVITY = 25;
const MATCH_TIME = 180;
const COUNTDOWN = 3;
const END_TIME = 7;
const LAST_HIT_WINDOW = 6;     // seconds a ring-out still credits the last attacker
const DOT_INTERVAL = 0.5;      // burn and zone damage are applied in 0.5 s chunks
const MAX_PLAYERS = 4;
const TEAM_NAMES: Record<number, string> = { 1: "Azul", 2: "Vermelho" };
const BOT_NAMES = ["Bot Brasa", "Bot Garoa", "Bot Faísca", "Bot Cascalho", "Bot Geada", "Bot Zéfiro"];
const TRAP_ARM = 0.9;          // seconds an obelisk glows before it fires
const TRAP_LAUNCH_Y = 0.7;     // trap shots leave the obelisk's orb (cast height + 1.3 = 2.0 m)

/** Whatever casts a spell: a wizard, or a trap obelisk (team 0: hostile to everyone). */
type Caster = { x: number; y: number; z: number; team: number };

/** `ignore`: a structure the shot passes through (the obelisk that fired it). */
interface ProjMeta { def: SpellDef; travelled: number; hit: Set<string>; ignore: string; fanControl: Set<string>; team: number }

interface TrapRun { def: TrapDef; spell: SpellDef; x: number; z: number; next: number; armedAt: number }

interface PlayerMeta {
  lastBy: string;
  lastAt: number;
  respawnAt: number;
  cooldowns: Map<string, number>;
  loadout: Set<string>;   // the spell ids this wizard may cast, one per element
  castAt: number;
  controlUntil: number;
  knockAt: number;
  burnBy: string;
  burnDps: number;        // strength of the burn currently ticking
  burnKind: string;       // "burn" (spell) or "lava": reported with the damage
  shieldMult: number;     // incoming damage multiplier while p.shield > 0
  dotTimer: number;
  zoneDamage: number;
  prevX: number;
  prevZ: number;
  velX: number;
  velZ: number;
}

interface BotBrain {
  vx: number; vy: number; vz: number;
  onGround: boolean;
  strafe: number;
  strafeTimer: number;
  castTimer: number;
  hopUntil: number;   // mid-jump to another floor: no steering until then
  ultReadyAt: number; // room time when ultCharge first reached the threshold (0 = not ready)
}

export interface JoinOptions { name?: string; mode?: string; loadout?: unknown; arena?: string; ultimate?: unknown }

/** One valid spell per element: the requested pick when it belongs to that element, else the element's first. */
export function resolveLoadout(requested: unknown): string[] {
  const asked = Array.isArray(requested) ? requested.map(String) : [];
  return ELEMENTS.map((el) => {
    const options = SPELLS_BY_ELEMENT.get(el) ?? [];
    return (options.find((s) => asked.includes(s.id)) ?? options[0]).id;
  });
}

export class BrawlRoom extends Room<{ state: BrawlStateT }> {
  maxClients = MAX_PLAYERS;
  patchRate = 33;
  state = new BrawlState();

  private time = 0;
  private nextId = 1;
  private projMeta = new Map<string, ProjMeta>();
  private meta = new Map<string, PlayerMeta>();
  private bots = new Map<string, BotBrain>();
  private zoneTimers = new Map<string, number>();
  private zoneTeams = new Map<string, number>();
  private cataclysmTeam = 0;
  private arena: ArenaDef = ARENAS.get(DEFAULT_ARENA)!;
  private structDefs = new Map<string, StructureDef>();
  private brokenAt = new Map<string, number>();
  /** Authoritative playable holes: structure id → broken Block_Damage_* names. */
  private brokenChunks = new Map<string, Set<string>>();
  /** Residual strength scales from elemental softeners (structure id → chunk → 0..1). */
  private chunkSoften = new Map<string, Map<string, number>>();
  /** Softener mortar health (structure id → bondEdgeKey → remaining). */
  private chunkSoftenBondHealth = new Map<string, Map<string, number>>();
  /** Softener-severed contact bonds (structure id → bondEdgeKey set). */
  private chunkSoftenSevered = new Map<string, Set<string>>();
  private traps: TrapRun[] = [];
  /** Opaque late-join ferry: recent structure destruction impacts (no StructureState schema change). */
  private destructionEvents: Array<Record<string, unknown>> = [];
  private static readonly DESTRUCTION_EVENT_CAP = 240;

  messages = {
    move: (client: Client, m: { x: number; y: number; z: number; ry: number }) => {
      const p = this.state.players.get(client.sessionId);
      if (!p || !p.alive || !m) return;
      if (![m.x, m.y, m.z, m.ry].every((v) => Number.isFinite(v) && Math.abs(v) < 500)) return;
      p.x = m.x; p.y = m.y; p.z = m.z; p.ry = m.ry;
    },
    cast: (client: Client, m: { spell: string; x: number; y: number; z: number }) => {
      const p = this.state.players.get(client.sessionId);
      if (!p || !m || ![m.x, m.y, m.z].every(Number.isFinite)) return;
      const id=String(m.spell);
      if (!this.cast(client.sessionId, p, id, m.x, m.y, m.z)) {
        const meta=this.meta.get(client.sessionId);
        const remaining=Math.max(0,(meta?.cooldowns.get(id)??0)-this.time);
        client.send("cast_rejected",{spell:id,cooldown:remaining,recovery:Math.max(0,COMBAT.castRecovery-(this.time-(meta?.castAt??-99)))});
      } else if(id==="ice_freeze") client.send("wall_placed",{spell:id});
    },
    ultimate: (client: Client) => {
      const p = this.state.players.get(client.sessionId);
      if (!p) return;
      const result = this.activateUltimate(client.sessionId, p);
      if (result !== true) client.send("ritual_rejected", { reason: result });
    },
    select: (client: Client, m: { spell: string }) => {
      const p = this.state.players.get(client.sessionId);
      const lo = this.meta.get(client.sessionId)?.loadout;
      if (p && m && lo?.has(String(m.spell))) p.element = String(m.spell);
    },
    // The grimoire can be changed in the lobby, between matches.
    loadout: (client: Client, m: { spells: unknown; ultimate?: unknown }) => {
      const meta = this.meta.get(client.sessionId);
      if (!meta || !m || this.state.phase === "countdown" || this.state.phase === "playing") return;
      meta.loadout = new Set(resolveLoadout(m.spells));
      const p = this.state.players.get(client.sessionId);
      if (p && ULTIMATES.has(String(m.ultimate))) p.ultimate = String(m.ultimate);
    },
    fill_bots: (client: Client) => {
      if (client.sessionId !== this.state.host || this.state.phase !== "lobby") return;
      while (this.state.players.size < MAX_PLAYERS) this.addBot();
    },
    clear_bots: (client: Client) => {
      if (client.sessionId !== this.state.host || this.state.phase !== "lobby") return;
      for (const id of [...this.bots.keys()]) this.removePlayer(id);
    },
    arena: (client: Client, m: { id: string }) => {
      if (client.sessionId !== this.state.host || this.state.phase !== "lobby" || !m) return;
      if (ARENAS.has(String(m.id))) this.setArena(String(m.id));
    },
    start: (client: Client) => {
      if (client.sessionId !== this.state.host || this.state.phase !== "lobby") return;
      this.startCountdown();
    },
  };

  onCreate(options: JoinOptions) {
    this.state.mode = options?.mode === "2v2" ? "2v2" : "ffa";
    this.state.targetScore = this.state.mode === "2v2" ? 10 : 8;
    this.setMetadata({ mode: this.state.mode });
    this.setArena(ARENAS.has(String(options?.arena)) ? String(options?.arena) : DEFAULT_ARENA);
    this.setTimestep((dtMs: number) => this.update(dtMs / 1000), TICK_MS);
  }

  onJoin(client: Client, options: JoinOptions) {
    // A human takes the seat of a bot when the arena is full.
    if (this.state.players.size >= MAX_PLAYERS) {
      const botId = [...this.bots.keys()][0];
      if (botId) this.removePlayer(botId);
    }
    const name = String(options?.name ?? "").trim().slice(0, 14) || `Mago ${this.clients.length}`;
    this.addPlayer(client.sessionId, name, false, resolveLoadout(options?.loadout), String(options?.ultimate ?? DEFAULT_ULTIMATE));
    if (!this.state.host) this.state.host = client.sessionId;
    // Late join: replay localized destruction impacts so holes match peers (clients ignore if no DestructibleBuilding).
    if (this.destructionEvents.length > 0) {
      client.send("destruction_sync", { events: this.destructionEvents });
    }
  }

  onLeave(client: Client) {
    this.removePlayer(client.sessionId);
    if (this.state.host === client.sessionId) {
      this.state.host = this.clients.find((c) => c.sessionId !== client.sessionId)?.sessionId ?? "";
    }
  }

  /** Swaps the battlefield (lobby only): new structures and traps, everyone respawns on it. */
  private setArena(id: string) {
    this.arena = ARENAS.get(id)!;
    this.state.arena = id;
    this.state.projectiles.clear();
    this.projMeta.clear();
    this.state.zones.clear();
    this.zoneTimers.clear();
    this.zoneTeams.clear();
    this.state.walls.clear();
    this.clearCataclysm();
    this.state.structures.clear();
    this.structDefs.clear();
    this.brokenAt.clear();
    this.destructionEvents = [];
    for (const d of this.arena.structures) {
      const st = new StructureState();
      st.hp = d.hp;
      st.maxHp = d.hp;
      this.state.structures.set(d.id, st);
      this.structDefs.set(d.id, d);
    }
    this.traps = (this.arena.traps ?? []).flatMap((t) => {
      const sd = this.structDefs.get(t.id);
      const base = SPELLS.get(t.spell);
      if (!sd || !base) return [];
      const scale = (v?: number) => (v === undefined ? v : v * t.power);
      const spell: SpellDef = { ...base, damage: scale(base.damage), aoeDamage: scale(base.aoeDamage) };
      return [{ def: t, spell, x: sd.x, z: sd.z, next: this.time + 2 + Math.random() * t.every, armedAt: -1 }];
    });
    this.state.players.forEach((p, pid) => this.respawn(pid, p));
  }

  // ---------------------------------------------------------------- players

  private addPlayer(id: string, name: string, bot: boolean, loadout: string[], ultimate = DEFAULT_ULTIMATE) {
    const p = new Player();
    p.name = name;
    p.bot = bot;
    p.team = this.pickTeam();
    p.hp = PLAYER.maxHp;
    p.mana = PLAYER.maxMana;
    p.element = loadout[0];
    p.ultimate = ULTIMATES.has(ultimate) ? ultimate : DEFAULT_ULTIMATE;
    this.state.players.set(id, p);
    this.meta.set(id, {
      lastBy: "", lastAt: -99, respawnAt: 0, cooldowns: new Map(), loadout: new Set(loadout),
      castAt: -99, controlUntil: -99, knockAt: -99, burnBy: "", burnDps: 0, burnKind: "burn", shieldMult: 1, dotTimer: 0, zoneDamage: 0,
      prevX: 0, prevZ: 0, velX: 0, velZ: 0,
    });
    if (bot) {
      this.bots.set(id, {
        vx: 0, vy: 0, vz: 0, onGround: true, strafe: 1, strafeTimer: 0, castTimer: 1 + Math.random(), hopUntil: 0, ultReadyAt: 0,
      });
    }
    this.respawn(id, p);
  }

  private addBot() {
    const used = new Set([...this.state.players.values()].map((p) => p.name));
    const name = BOT_NAMES.find((n) => !used.has(n)) ?? `Bot ${this.nextId}`;
    // Bots roll a random grimoire, so matches show the whole spell list.
    const loadout = ELEMENTS.map((el) => {
      const options = SPELLS_BY_ELEMENT.get(el) ?? [];
      return options[Math.floor(Math.random() * options.length)].id;
    });
    this.addPlayer(`bot-${this.nextId++}`, name, true, loadout, [...ULTIMATES.keys()][Math.floor(Math.random()*ULTIMATES.size)]);
  }

  private removePlayer(id: string) {
    this.state.players.delete(id);
    this.meta.delete(id);
    this.bots.delete(id);
    for(const [wid,w] of this.state.walls)if(w.owner===id)this.state.walls.delete(wid);
  }

  private pickTeam(): number {
    const players = [...this.state.players.values()];
    if (this.state.mode === "2v2") {
      const a = players.filter((p) => p.team === 1).length;
      const b = players.filter((p) => p.team === 2).length;
      return a <= b ? 1 : 2;
    }
    const used = new Set(players.map((p) => p.team));
    for (let t = 1; t <= 8; t++) if (!used.has(t)) return t;
    return 1;
  }

  private isEnemy(a: Caster, b: Caster) {
    return a !== b && a.team !== b.team;
  }

  private respawn(id: string, p: PlayerT) {
    // Spawn point farthest from living enemies, never on top of another wizard.
    const others = [...this.state.players.values()].filter((o) => o !== p && o.alive);
    const enemies = others.filter((o) => this.isEnemy(p, o));
    let best = this.arena.spawns[0];
    let bestScore = -Infinity;
    for (const s of this.arena.spawns) {
      let score = enemies.length
        ? Math.min(...enemies.map((e) => Math.hypot(e.x - s[0], e.z - s[2])))
        : Math.random();
      if (others.some((o) => Math.hypot(o.x - s[0], o.z - s[2]) < 3)) score -= 1000;
      if (score > bestScore) { bestScore = score; best = s; }
    }
    p.x = best[0]; p.y = best[1]; p.z = best[2];
    p.ry = Math.atan2(-p.x, -p.z);
    p.hp = PLAYER.maxHp;
    p.mana = PLAYER.maxMana;
    p.burn = 0; p.slow = 0; p.stun = 0; p.shield = 0; p.wet = 0; p.frozen = 0; p.slowMult = 1; p.slowKind="";
    p.alive = true;
    const m = this.meta.get(id);
    if (m) { m.lastBy = ""; m.prevX = p.x; m.prevZ = p.z; m.velX = 0; m.velZ = 0; m.burnDps=0; m.burnBy=""; m.dotTimer=0; m.zoneDamage=0; m.castAt=-99; m.controlUntil=-99; m.knockAt=-99; m.cooldowns.clear(); }
    const bot = this.bots.get(id);
    if (bot) { bot.vx = 0; bot.vy = 0; bot.vz = 0; }
    this.clients.getById(id)?.send("respawn", { x: p.x, y: p.y, z: p.z, ry: p.ry });
  }

  // ---------------------------------------------------------------- match flow

  private startCountdown() {
    this.state.phase = "countdown";
    this.state.timeLeft = COUNTDOWN;
    this.state.scoreA = 0;
    this.state.scoreB = 0;
    this.state.winner = "";
    this.state.projectiles.clear();
    this.state.zones.clear();
    this.zoneTimers.clear();
    this.zoneTeams.clear();
    this.state.walls.clear();
    this.clearCataclysm();
    this.projMeta.clear();
    this.restoreStructures(true);
    this.state.players.forEach((p, id) => {
      p.kills = 0;
      p.deaths = 0;
      p.ultCharge = 0; p.ultUsed = false;
      this.respawn(id, p);
    });
    this.lock();
  }

  private endMatch(winner: string) {
    this.clearCataclysm();
    this.state.walls.clear();
    this.state.phase = "ended";
    this.state.winner = winner;
    this.state.timeLeft = END_TIME;
    this.broadcast("match_end", { winner });
  }

  private checkWin() {
    if (this.state.phase !== "playing") return;
    const target = this.state.targetScore;
    if (this.state.mode === "2v2") {
      if (this.state.scoreA >= target) this.endMatch(`Time ${TEAM_NAMES[1]}`);
      else if (this.state.scoreB >= target) this.endMatch(`Time ${TEAM_NAMES[2]}`);
      return;
    }
    for (const p of this.state.players.values()) {
      if (p.kills >= target) { this.endMatch(p.name); return; }
    }
  }

  private timeUpWinner(): string {
    if (this.state.mode === "2v2") {
      if (this.state.scoreA === this.state.scoreB) return "Empate";
      return `Time ${TEAM_NAMES[this.state.scoreA > this.state.scoreB ? 1 : 2]}`;
    }
    const sorted = [...this.state.players.values()].sort((a, b) => b.kills - a.kills || a.deaths - b.deaths);
    if (sorted.length > 1 && sorted[0].kills === sorted[1].kills && sorted[0].deaths === sorted[1].deaths) {
      return "Empate";
    }
    return sorted[0]?.name ?? "Empate";
  }

  // ---------------------------------------------------------------- spells

  private cast(id: string, p: PlayerT, spellId: string, tx: number, ty: number, tz: number): boolean {
    const def = SPELLS.get(spellId);
    const m = this.meta.get(id);
    if (!def || !m || !p.alive || p.stun > 0 || !m.loadout.has(spellId)) return false;
    if (this.state.phase === "countdown" || this.state.phase === "ended") return false;
    if (p.mana < def.cost || (m.cooldowns.get(spellId) ?? 0) > this.time || this.time - m.castAt < COMBAT.castRecovery) return false;
    let dx = tx - p.x, dz = tz - p.z;
    let len = Math.hypot(dx, dz);
    if (len < 0.01) { dx = Math.sin(p.ry); dz = Math.cos(p.ry); len = 1; }
    dx /= len; dz /= len;
    if (def.id==="rock_quake"){
      const floor=floorAt(this.arena,p.x,p.z,this.time);
      if(!floor || Math.abs(p.y-floor.y)>0.65)return false;
    }
    if (def.type === "wall" && !this.buildWall(id,p,def,dx,dz,len)) return false;
    p.mana -= def.cost;
    p.casts = (p.casts + 1) % 60000;
    p.element = spellId;
    m.castAt = this.time;
    m.cooldowns.set(spellId, this.time + def.cooldown);
    p.ry = Math.atan2(dx, dz);
    if (def.type === "self") this.castSelf(id,p,def);
    else if (def.type === "nova") this.castNova(id,p,def);
    else if (def.type === "leap") this.castLeap(id,p,def,dx,dz);
    else if (def.type !== "wall") this.launch(id,p,def,dx,dz,len,ty,Math.abs(ty-p.y)>0.65 ? ty : undefined);
    return true;
  }

  /** A fan: `count` shots spread evenly around the aim direction (lobs always fly alone). */
  private launch(id: string, from: Caster, def: SpellDef, dx: number, dz: number, len: number, ty: number,
    aimY?: number, ignore = "") {
    const count = def.type === "lob" ? 1 : Math.max(1, def.multi?.count ?? 1);
    const spread = def.multi?.spread ?? 0;
    const fanControl = new Set<string>();
    for (let i = 0; i < count; i++) {
      const a = (i - (count - 1) / 2) * spread;
      const sx = dx * Math.cos(a) + dz * Math.sin(a);
      const sz = -dx * Math.sin(a) + dz * Math.cos(a);
      this.spawnProjectile(id, from, def, sx, sz, len, ty, aimY, ignore, fanControl);
    }
  }

  /** `aimY`: straight shots tilt to reach this height at the target (traps shoot down from the orb). */
  private spawnProjectile(id: string, p: Caster, def: SpellDef, dx: number, dz: number, len: number, ty: number,
    aimY?: number, ignore = "", fanControl = new Set<string>()) {
    const proj = new Projectile();
    proj.kind = def.id;
    proj.owner = id;
    proj.x = p.x + dx * 0.8;
    proj.y = p.y + 1.3;
    proj.z = p.z + dz * 0.8;
    const speed = def.speed ?? 20;

    if (def.type === "lob") {
      const range = Math.min(len, def.range ?? 20);
      const flight = Math.min(Math.max(range / speed, 0.35), 1.4);
      const g = def.gravity ?? GRAVITY;
      const landY = Math.max(0, Math.min(ty, 6));
      proj.vx = (dx * range) / flight;
      proj.vz = (dz * range) / flight;
      proj.vy = (landY - proj.y + 0.5 * g * flight * flight) / flight;
      proj.landX=proj.x+dx*range;proj.landZ=proj.z+dz*range;
      proj.landY=floorAt(this.arena,proj.landX,proj.landZ,this.time+flight)?.y??landY;
    } else {
      proj.vx = dx * speed;
      proj.vz = dz * speed;
      if (aimY !== undefined && len > 0.5) proj.vy = ((aimY - proj.y) / len) * speed;
    }

    const pid = `p${this.nextId++}`;
    this.state.projectiles.set(pid, proj);
    this.projMeta.set(pid, { def, travelled: 0, hit: new Set(), ignore, fanControl, team: p.team });
  }

  /** Heal and/or barrier on the caster and nearby allies. */
  private castSelf(id: string, p: PlayerT, def: SpellDef) {
    this.state.players.forEach((o, oid) => {
      if (!o.alive || this.isEnemy(p, o)) return;
      if (Math.hypot(o.x - p.x, o.y - p.y, o.z - p.z) > def.radius) return;
      if (def.heal) {
        const amount = Math.min(def.heal, PLAYER.maxHp - o.hp);
        o.hp += amount;
        this.cleanse(oid,o);
        this.broadcast("heal", { target: oid, amount: Math.round(amount) });
      }
      const om = this.meta.get(oid);
      if (def.shield && om) {
        o.shield = Math.max(o.shield, def.shield.time);
        om.shieldMult = def.shield.mult;
      }
    });
    if (def.zone) this.addZone(def.id, id, p.x, p.y, p.z, def.zone.radius, def.zone.time);
  }

  /** A blast centred on the caster: damage with falloff, statuses, and a push outward. */
  private castNova(id: string, p: Caster, def: SpellDef) {
    const r = def.aoe ?? 4;
    const cy = p.y + PLAYER.hitHeight;
    this.broadcast("impact", { kind: def.id, x: p.x, y: p.y + 0.1, z: p.z, r });
    this.state.players.forEach((t, tid) => {
      if (tid === id || !t.alive || !this.isEnemy(p, t)) return;
      const dx = t.x - p.x, dz = t.z - p.z;
      const d = Math.hypot(dx, t.y + PLAYER.hitHeight - cy, dz);
      if (d > r) return;
      if (def.id==="rock_quake") {
        const floor=floorAt(this.arena,t.x,t.z,this.time);
        if (!floor || t.y>floor.y+0.7) return;
      }
      if (this.coverBetween(p.x,cy,p.z,t.x,t.y+PLAYER.hitHeight,t.z)) return;
      const falloff = 1 - (d / r) * 0.4;
      this.spellHit(tid,t,def,(def.damage ?? 0)*falloff,id,1);
      if (!t.alive) return;
      const h = Math.hypot(dx, dz) || 1;
      const k = (def.knock ?? 0) * falloff;
      if (k > 0 || def.lift) this.hostileKnock(tid, (dx / h) * k, k * 0.3 + (def.lift ?? 0) * falloff, (dz / h) * k);
    });
    if (def.structure) {
      this.damageWallsInRadius(p.x,p.y,p.z,r,def.structure,def.id);
      for (const sd of this.arena.structures) {
        if (!this.structureAlive(sd.id)) continue;
        const d = surfaceDistance(sd, p.x, p.z);
        if (d > r) continue;
        const dx = sd.x - p.x, dz = sd.z - p.z, h = Math.hypot(dx, dz) || 1;
        this.damageStructure(sd.id, def.structure * (1 - (d / r) * 0.5), def.id, id, p.x, p.y + 1, p.z, dx / h, dz / h);
      }
    }
  }

  /** Throws the caster along the aim: mobility, and a way back onto the island. */
  private castLeap(id: string, p: PlayerT, def: SpellDef, dx: number, dz: number) {
    const f = def.leap?.forward ?? 12, up = def.leap?.up ?? 10;
    this.broadcast("impact", { kind: def.id, x: p.x, y: p.y + 0.1, z: p.z });
    p.slow=0; p.slowMult=1;p.slowKind="";
    this.knock(id, dx * f, up, dz * f);
  }

  private cleanse(tid:string,p:PlayerT) {
    const m=this.meta.get(tid);
    p.burn=0; p.wet=0; p.slow=0; p.slowMult=1;p.slowKind="";
    if(p.frozen>0){p.stun=0; p.frozen=0;}
    if(m){m.burnDps=0;m.burnBy="";m.dotTimer=0;}
  }
  private wetTarget(tid:string,p:PlayerT) {
    const m=this.meta.get(tid);
    p.wet=COMBAT.wetTime; p.burn=0;
    if(m){m.burnDps=0;m.burnBy="";m.dotTimer=0;}
  }
  private slowTarget(p:PlayerT,mult:number,time:number,kind:string){
    if(p.slow<=0 || mult<p.slowMult){p.slowMult=mult;p.slow=time;p.slowKind=kind;}
    else if(mult===p.slowMult){p.slow=Math.max(time,p.slow);p.slowKind=kind;}
  }
  private stunTarget(tid:string,p:PlayerT,time:number,frozen=false){
    const m=this.meta.get(tid);
    if(!m || time<=0 || this.time<m.controlUntil) return;
    p.stun=time; if(frozen) p.frozen=time;
    m.controlUntil=this.time+time+COMBAT.controlImmunity;
  }

  /** One reaction per target per fan. Pellets still do their individual damage. */
  private spellHit(tid:string,p:PlayerT,def:SpellDef,amount:number,by:string,scale=1,control=true){
    if (!p.alive) return;
    const m=this.meta.get(tid);
    if(control && def.element==="water") this.wetTarget(tid,p);
    if(control && def.element==="thunder" && p.wet>0 && amount>0){
      amount+=COMBAT.wetThunderBonus; p.wet=0;
      this.broadcast("reaction",{target:tid,kind:"conduct"});
    }
    const wetFire=control && def.element==="fire" && p.wet>0;
    const hotIce=control && def.element==="ice" && p.burn>0;
    if(control && def.element==="fire"){
      if(p.frozen>0){p.frozen=0;p.stun=0;}
      if(p.slow>0 && p.slowKind==="ice"){p.slow=0;p.slowMult=1;p.slowKind="";}
      if(wetFire){p.wet=0;this.broadcast("reaction",{target:tid,kind:"steam"});}
    }
    if(hotIce){p.burn=0;if(m){m.burnDps=0;m.burnBy="";m.dotTimer=0;}this.broadcast("reaction",{target:tid,kind:"steam"});}
    this.damage(tid,p,amount,by,def.id);
    if(!p.alive || !control) return;
    if(def.burn && m){
      const dps=def.burn.dps*(wetFire?COMBAT.wetBurnMultiplier:1);
      if(p.burn<=0 || dps>=m.burnDps){
        p.burn=Math.max(p.burn,def.burn.time*scale);
        m.burnDps=dps;m.burnKind="burn";m.burnBy=by;
      }
    }
    if(def.slow) this.slowTarget(p,hotIce?0.82:def.slow.mult,def.slow.time*scale*(hotIce?0.5:1),def.element);
    if(def.element==="ice" && p.wet>0 && !hotIce && scale>=0.8){
      p.wet=0;this.stunTarget(tid,p,COMBAT.wetFreezeTime,true);
      this.broadcast("reaction",{target:tid,kind:"freeze"});
    }
    if(def.stun) this.stunTarget(tid,p,def.stun*scale);
  }

  private hostileKnock(tid:string,x:number,y:number,z:number){
    const m=this.meta.get(tid),p=this.state.players.get(tid);
    if(!m || !p?.alive)return;
    let factor=(p.shield>0?0.65:1);
    if(this.time-m.knockAt<COMBAT.knockWindow)factor*=COMBAT.knockRepeatMultiplier;
    m.knockAt=this.time;
    this.knock(tid,x*factor,y*factor,z*factor);
  }

  private addZone(kind: string, owner: string, x: number, y: number, z: number, radius: number, ttl: number, team = this.state.players.get(owner)?.team ?? 0) {
    const zone = new Zone();
    zone.kind = kind; zone.owner = owner; zone.team=team;
    zone.x = x; zone.y = y; zone.z = z;
    zone.radius = radius; zone.ttl = ttl;
    const zid = `z${this.nextId++}`;
    this.state.zones.set(zid, zone);
    this.zoneTimers.set(zid, 0);
    this.zoneTeams.set(zid,team);
  }

  private updateProjectiles(dt: number) {
    const toRemove: string[] = [];
    this.state.projectiles.forEach((proj, pid) => {
      const meta = this.projMeta.get(pid);
      if (!meta) { toRemove.push(pid); return; }
      const def = meta.def;
      const owner = this.state.players.get(proj.owner);

      const ox = proj.x, oy = proj.y, oz = proj.z;
      if (def.type === "lob") proj.vy -= (def.gravity ?? GRAVITY) * dt;
      proj.x += proj.vx * dt;
      proj.y += proj.vy * dt;
      proj.z += proj.vz * dt;
      meta.travelled += Math.hypot(proj.vx, proj.vz) * dt;

      // First collision in travel order, not map iteration order: cover really counters fast bolts.
      let stop=1.001, obstacle:StructureDef|undefined;
      for(const sd of this.liveCover()){
        if(sd.id===meta.ignore)continue;
        const t=this.sweepCoverSolid(sd,ox,oy,oz,proj.x,proj.y,proj.z,def.radius*0.5);
        if(t!==null && t<stop){stop=t;obstacle=sd;}
      }
      const victims:{id:string,p:PlayerT,t:number}[]=[];
      for(const [tid,target] of this.state.players){
        if(tid===proj.owner || !target.alive || target.team===meta.team || meta.hit.has(tid))continue;
        const hit=segmentSphere(ox,oy,oz,proj.x,proj.y,proj.z,target.x,target.y+PLAYER.hitHeight,target.z,PLAYER.hitRadius+def.radius);
        if(hit!==null && hit<stop)victims.push({id:tid,p:target,t:hit});
      }
      victims.sort((a,b)=>a.t-b.t);
      for(const v of victims){
        meta.hit.add(v.id);
        const control=!meta.fanControl.has(v.id);
        meta.fanControl.add(v.id);
        this.directHit(v.id,v.p,proj,def,control);
        if(def.pierce){
          const length=Math.hypot(proj.vx,proj.vz)||1;
          this.broadcast("impact",{kind:def.id,x:ox+(proj.x-ox)*v.t,y:oy+(proj.y-oy)*v.t,z:oz+(proj.z-oz)*v.t,dx:proj.vx/length,dz:proj.vz/length});
        }
        if(!def.pierce){
          this.explode(pid,proj,def,ox+(proj.x-ox)*v.t,oy+(proj.y-oy)*v.t,oz+(proj.z-oz)*v.t,v.id);
          toRemove.push(pid);return;
        }
      }
      if(obstacle){
        const hx=ox+(proj.x-ox)*stop,hy=oy+(proj.y-oy)*stop,hz=oz+(proj.z-oz)*stop;
        const len=Math.hypot(proj.vx,proj.vz)||1;
        if(this.state.walls.has(obstacle.id))this.damageWall(obstacle.id,def.structure??0,def.id,hx,hy,hz,proj.vx/len,proj.vz/len);
        else this.damageStructure(obstacle.id,def.structure??0,def.id,proj.owner,hx,hy,hz,proj.vx/len,proj.vz/len);
        this.explode(pid,proj,def,hx,hy,hz,"",obstacle.id);
        toRemove.push(pid);return;
      }

      const floor = floorAt(this.arena, proj.x, proj.z, this.time);
      if (floor && proj.y <= floor.y && oy >= floor.y - 1) {
        this.explode(pid, proj, def, proj.x, floor.y, proj.z, "");
        toRemove.push(pid);
        return;
      }
      if (meta.travelled > (def.range ?? 30) || proj.y < this.arena.killY) {
        this.explode(pid, proj, def, proj.x, proj.y, proj.z, "");
        toRemove.push(pid);
      }
    });
    for (const pid of toRemove) {
      this.state.projectiles.delete(pid);
      this.projMeta.delete(pid);
    }
  }

  private directHit(tid: string, target: PlayerT, proj: ProjectileT, def: SpellDef, control: boolean) {
    this.spellHit(tid,target,def,def.damage??0,proj.owner,1,control);
    if (!target.alive || !control) return;
    const len = Math.hypot(proj.vx, proj.vz) || 1;
    const k = def.knock ?? 0;
    if (k > 0) this.hostileKnock(tid, (proj.vx / len) * k, k * 0.3 + (def.lift ?? 0), (proj.vz / len) * k);
  }

  private explode(
    _pid: string, proj: ProjectileT, def: SpellDef, x: number, y: number, z: number, directId: string, directStruct = "",
  ) {
    const sp = Math.hypot(proj.vx, proj.vz) || 1;   // flight direction: pack effects launch from behind
    this.broadcast("impact", { kind: def.id, x, y, z, dx: proj.vx / sp, dz: proj.vz / sp });
    const team = this.projMeta.get(_pid)?.team ?? 0;

    if (def.aoe) {
      this.state.players.forEach((t, tid) => {
        if (tid === directId || tid === proj.owner || !t.alive) return;
        if (team === t.team) return;
        const dx = t.x - x, dz = t.z - z;
        const dy = t.y + PLAYER.hitHeight - y;
        const d = Math.hypot(dx, dy, dz);
        if (d > (def.aoe ?? 0)) return;
        const falloff = 1 - (d / (def.aoe ?? 1)) * 0.5;
        if (this.coverBetween(x,y,z,t.x,t.y+PLAYER.hitHeight,t.z,directStruct)) return;
        this.spellHit(tid,t,{...def,stun:0},(def.aoeDamage??0)*falloff,proj.owner,0.5);
        const h = Math.hypot(dx, dz) || 1;
        const k = (def.knock ?? 0) * falloff;
        if (k > 0) this.hostileKnock(tid, (dx / h) * k, k * 0.35 + (def.lift ?? 0) * falloff, (dz / h) * k);
      });
    }

    if (def.aoe && def.structure) {
      this.damageWallsInRadius(x,y,z,def.aoe,def.structure,def.id,directStruct);
      for (const sd of this.arena.structures) {
        if (sd.id === directStruct || !this.structureAlive(sd.id) || y > sd.h + def.aoe) continue;
        const d = surfaceDistance(sd, x, z);
        if (d > def.aoe) continue;
        const dx = sd.x - x, dz = sd.z - z, h = Math.hypot(dx, dz) || 1;
        this.damageStructure(sd.id, def.structure * (1 - (d / def.aoe) * 0.5), def.id, proj.owner, x, y, z, dx / h, dz / h);
      }
    }

    if (def.element==="fire"){
      for(const [id,patch] of this.state.zones){
        if(patch.kind==="ult_frost_age" && Math.hypot(patch.x-x,patch.z-z)<patch.radius && Math.abs(patch.y-y)<2.5){
          this.state.zones.delete(id);this.zoneTimers.delete(id);this.zoneTeams.delete(id);
        }
      }
    }
    if (def.zone) {
      const floor = floorAt(this.arena, x, z, this.time);
      const groundY = floor && y < floor.y + 2.5 ? floor.y : y;
      this.addZone(def.id, proj.owner, x, groundY, z, def.zone.radius, def.zone.time, team);
    }
  }

  private updateZones(dt: number) {
    const done: string[] = [];
    this.state.zones.forEach((zone, zid) => {
      zone.ttl -= dt;
      if (zone.ttl <= 0) { done.push(zid); return; }
      const def = zone.kind==="ult_frost_age" ? {radius:zone.radius,time:3,pull:0,dps:0,slow:0.6,wet:false,structureDps:0} : SPELLS.get(zone.kind)?.zone;
      if (!def || (def.pull <= 0 && def.dps <= 0 && !def.slow && !def.structureDps && !def.wet)) return;
      const team = this.zoneTeams.get(zid) ?? 0;
      let tick = (this.zoneTimers.get(zid) ?? 0) + dt;
      const doDamage = tick >= DOT_INTERVAL;
      if (doDamage) tick -= DOT_INTERVAL;
      this.zoneTimers.set(zid, tick);

      if (doDamage && def.structureDps) {
        for (const sd of this.arena.structures) {
          if (!this.structureAlive(sd.id) || surfaceDistance(sd, zone.x, zone.z) > zone.radius) continue;
          this.damageStructure(sd.id, def.structureDps * DOT_INTERVAL, zone.kind, zone.owner, zone.x, zone.y + 1.2, zone.z, 0, 0);
        }
      }

      this.state.players.forEach((t, tid) => {
        if (!t.alive) return;
        const dx = zone.x - t.x, dz = zone.z - t.z;
        const d = Math.hypot(dx, dz);
        if (d > zone.radius || Math.abs(t.y - zone.y) > 3) return;
        if (def.wet && t.y-zone.y<0.7) this.wetTarget(tid,t);
        if (t.team===team) return;
        if (def.pull>0) this.tagAttacker(tid,zone.owner);
        // Clients pull themselves from the synced zone; the server only moves bots.
        const bot = this.bots.get(tid);
        if (bot && d > 0.3) {
          const pull = def.pull * (1 - (d / zone.radius) * 0.4);
          bot.vx += (dx / d) * pull * dt * 4;
          bot.vz += (dz / d) * pull * dt * 4;
        }
        if (def.slow && t.y-zone.y<0.7) this.slowTarget(t,0.70,def.slow,zone.kind==="ult_frost_age"?"ice":"water");
        if (doDamage && def.dps > 0) this.spellHit(tid,t,SPELLS.get(zone.kind)!,def.dps*DOT_INTERVAL,zone.owner);
      });
    });
    for (const zid of done) {
      this.state.zones.delete(zid);
      this.zoneTimers.delete(zid);
      this.zoneTeams.delete(zid);
    }
  }

  // ---------------------------------------------------------------- temporary ice cover
  private *liveCover(): Iterable<StructureDef>{
    for(const sd of this.arena.structures)if(this.structureAlive(sd.id))yield sd;
    for(const [id,w] of this.state.walls)yield {id,kind:"icewall",shape:"box",x:w.x,y:w.y,z:w.z,ry:w.ry,w:w.w,d:w.d,h:w.h,hp:w.hp};
  }
  private coverBetween(ax:number,ay:number,az:number,bx:number,by:number,bz:number,ignore=""){
    for(const s of this.liveCover()){
      if(s.id===ignore) {
        // An explosion on the front face of a wall must not hit through it.
        const mid=(t:number)=>this.containsCoverSolid(s,ax+(bx-ax)*t,ay+(by-ay)*t,az+(bz-az)*t,0);
        if(mid(0.15)&&mid(0.35))return true;
        continue;
      }
      const t=this.sweepCoverSolid(s,ax,ay,az,bx,by,bz,0);
      if(t!==null && t>0.001 && t<0.98)return true;
    }
    return false;
  }
  private buildWall(id:string,p:PlayerT,def:SpellDef,dx:number,dz:number,len:number){
    const spec=def.wall;if(!spec)return false;
    const distance=Math.max(2.5,Math.min(len,def.range??12));
    const x=p.x+dx*distance,z=p.z+dz*distance,ry=Math.atan2(dx,dz);
    const floor=floorAt(this.arena,x,z,this.time);
    if(!floor || floor.floor.move || floor.inside<0.7 || Math.abs(floor.y-p.y)>3)return false;
    for(const side of [-1,1]){
      const ex=x+dz*(spec.width/2+0.2)*side,ez=z-dx*(spec.width/2+0.2)*side;
      const edge=floorAt(this.arena,ex,ez,this.time);
      if(!edge || edge.floor!==floor.floor || edge.inside<0.5)return false;
    }
    const box:StructureDef={id:"",kind:"icewall",shape:"box",x,y:floor.y,z,ry,w:spec.width,d:spec.depth,h:spec.height,hp:spec.hp};
    for(const other of this.liveCover()){
      if(surfaceDistance(other,x,z)<spec.width*0.5+0.35 && Math.abs((other.y??0)-floor.y)<spec.height)return false;
    }
    for(const [,o] of this.state.players)if(o.alive && Math.abs(o.y-floor.y)<2.9 && pushOut(box,o.x,o.z,0.7))return false;
    for(const [wid,w] of this.state.walls)if(w.owner===id){
      this.state.walls.delete(wid);
      this.brokenChunks.delete(wid);
      this.clearSoften(wid);
    }
    const wid=`w${this.nextId++}`;
    const w=new IceWall();w.owner=id;w.x=x;w.y=floor.y;w.z=z;w.ry=ry;w.w=spec.width;w.d=spec.depth;w.h=spec.height;w.hp=spec.hp;w.maxHp=spec.hp;w.ttl=spec.time;
    this.state.walls.set(wid,w);
    this.broadcast("impact",{kind:def.id,x,y:floor.y+0.1,z,r:spec.width*0.5});
    this.broadcast("wall_placed",{id:wid,x,y:floor.y,z,ry,w:spec.width,d:spec.depth,h:spec.height,hp:spec.hp,owner:id});
    return true;
  }
  private damageWall(
    id:string,amount:number,kind:string,
    ox?:number,oy?:number,oz?:number,dx=0,dz=0,
  ){
    const w=this.state.walls.get(id);if(!w || amount<=0)return;
    const e=SPELLS.get(kind)?.element;
    const applied=amount*(e==="fire"?1.8:e==="rock"?1.35:e==="ice"?0.35:1);
    w.hp-=applied;
    // Same localized hole contract as permanent structures (ice ashlar / kit icepillar).
    const sd:StructureDef={
      id,kind:"icewall",shape:"box",
      x:w.x,y:w.y,z:w.z,ry:w.ry,w:w.w,d:w.d,h:w.h,hp:w.hp,
    };
    const hx=ox??w.x;
    const hy=oy??(w.y+w.h*.45);
    const hz=oz??w.z;
    const intensity=Math.round(applied*10)/10;
    const radius=Math.max(0.35,Math.min(1.8,applied*0.035+0.35));
    const spell=SPELLS.get(kind);
    const spellId=spell?.id??kind;
    const element=spell?.element??(e??kind);
    const prior=this.brokenChunks.get(id)??null;
    // Prep softener before predict — mirrors client ApplyElementPrep → ApplyImpact.
    this.applySoftenResidual(sd,hx,hy,hz,radius,element);
    const hit=predictBrokenChunks(
      sd,hx,hy,hz,radius,intensity,prior,element,
      this.chunkSoften.get(id)??null,this.chunkSoftenSevered.get(id)??null,
      {spellId,dirX:dx,dirY:0,dirZ:dz},
    );
    this.rememberBrokenChunks(id,hit.ids);
    // Include wall pose so clients that missed wall_placed can spawn at the real envelope (not blast ox).
    const pose={x:w.x,y:w.y,z:w.z,ry:w.ry,w:w.w,d:w.d,h:w.h,hp:w.hp};
    const softPayload=this.softenerNetPayload(id);
    const destruction={
      ox:hx,oy:hy,oz:hz,dx,dz,
      intensity,
      radius,
      impulse:Math.max(1.5,Math.min(14,applied*0.22)),
      element,
      spellId,
      brokenChunkIds:hit.ids,
      brokenCenters:hit.centers,
      ...softPayload,
      ...pose,
    };
    this.recordDestructionEvent({id,kind:e??kind,...destruction});
    if(w.hp<=0){
      this.state.walls.delete(id);
      this.brokenChunks.delete(id);
      this.clearSoften(id);
      this.broadcast("wall_break",{id,...pose,...destruction});
      // Clients that already bound DestructibleBuilding on the temporary wall apply ashlar holes then despawn.
      this.broadcast("struct_break",{id,kind:e??kind,...pose,...destruction});
      return;
    }
    this.broadcast("struct_hit",{id,amount:Math.round(applied),kind:e??kind,...destruction});
  }
  private damageWallsInRadius(x:number,y:number,z:number,r:number,damage:number,kind:string,ignore=""){
    for(const sd of this.liveCover()){
      if(sd.id===ignore || sd.kind!=="icewall" || Math.abs(y-(sd.y??0))>sd.h+r)continue;
      const d=surfaceDistance(sd,x,z);if(d<r)this.damageWall(sd.id,damage*(1-d/r*0.5),kind,x,y,z);
    }
  }
  private updateWalls(dt:number){
    for(const [id,w] of this.state.walls){
      w.ttl-=dt;
      if(w.ttl<=0){
        // Mirror shatter despawn so online clients drop ghost ice cover (SpellCombat only tracks local walls).
        this.broadcast("wall_break",{
          id,x:w.x,y:w.y,z:w.z,ry:w.ry,w:w.w,d:w.d,h:w.h,hp:0,
          reason:"ttl",
        });
        this.state.walls.delete(id);
        this.brokenChunks.delete(id);
        this.clearSoften(id);
      }
    }
  }

  // ---------------------------------------------------------------- cataclysms
  private clearCataclysm(){
    this.state.cataclysm="";this.state.cataclysmOwner="";this.state.cataclysmStart=0;this.state.cataclysmEnd=0;
    this.state.gravityMult=1;this.state.frictionMult=1;this.state.marks.clear();this.cataclysmTeam=0;
    for(const [id,z] of this.state.zones)if(z.kind==="ult_frost_age"){this.state.zones.delete(id);this.zoneTimers.delete(id);this.zoneTeams.delete(id);}
  }
  /** Returns true on success, or a stable reason code for the invoking client. */
  private activateUltimate(id:string,p:PlayerT): true | "phase" | "dead" | "stun" | "used" | "charge" | "busy" | "time" | "unknown" {
    const st=this.state,def=ULTIMATES.get(p.ultimate);
    if(!def)return "unknown";
    if(st.phase!=="playing")return "phase";
    if(!p.alive)return "dead";
    if(p.stun>0)return "stun";
    if(p.ultUsed)return "used";
    if(p.ultCharge<COMBAT.ultimateKills)return "charge";
    if(st.cataclysm)return "busy";
    if(st.timeLeft<6)return "time";
    st.cataclysm=def.id;st.cataclysmOwner=id;st.cataclysmStart=this.time+COMBAT.ultWarning;st.cataclysmEnd=st.cataclysmStart+def.duration;
    this.cataclysmTeam=p.team;p.ultUsed=true;p.ultCharge=0;
    const brain=this.bots.get(id);if(brain)brain.ultReadyAt=0;
    this.broadcast("cataclysm",{id:def.id,by:id,name:p.name});
    // Marks are authoritative state (late patches/late clients see the same warning circles).
    let index=0;
    const rivals=[...st.players.values()].filter(o=>o.alive && this.isEnemy(p,o));
    const candidates:{x:number,y:number,z:number}[]=[];
    for(const rival of rivals){
      const f=floorAt(this.arena,rival.x,rival.z,this.time);
      if(f&&!f.floor.move)candidates.push({x:rival.x,y:f.y,z:rival.z});
    }
    for(const point of this.arena.spawns){
      const f=floorAt(this.arena,point[0],point[2],this.time);
      if(f&&!f.floor.move)candidates.push({x:point[0],y:f.y,z:point[2]});
    }
    for(const sd of this.arena.structures){
      if(sd.fixed)continue;
      const x=sd.x+2.4,z=sd.z+0.8,f=floorAt(this.arena,x,z,this.time);
      if(f&&!f.floor.move)candidates.push({x,y:f.y,z});
    }
    const used:{x:number,z:number}[]=[];
    const count=def.id==="meteorfall"?8:def.id==="astral_shift"?6:7;
    for(const c of candidates){
      if(index>=count)break;
      if(used.some(u=>Math.hypot(c.x-u.x,c.z-u.z)<5))continue;
      used.push(c);
      const mark=new CataclysmMark();mark.kind=def.id;mark.x=c.x;mark.y=c.y;mark.z=c.z;
      mark.radius=def.id==="meteorfall"?4.0:def.id==="astral_shift"?4.8:4.4;
      mark.at=st.cataclysmStart+index*(def.id==="meteorfall"?0.8:1.04);
      st.marks.set(`c${this.nextId++}`,mark);index++;
    }
    return true;
  }
  private updateCataclysm(){
    const st=this.state,def=ULTIMATES.get(st.cataclysm);
    if(!def)return;
    if(st.phase!=="playing" || this.time>=st.cataclysmEnd){this.clearCataclysm();return;}
    if(this.time<st.cataclysmStart)return;
    st.gravityMult=def.gravityMult??1;st.frictionMult=def.frictionMult??1;
    for(const [id,mark] of st.marks){
      if(this.time<mark.at)continue;
      const kind="ult_"+def.id;
      if(def.id==="frost_age")this.addZone(kind,st.cataclysmOwner,mark.x,mark.y,mark.z,mark.radius,3.1,this.cataclysmTeam);
      this.broadcast("cataclysm_impact",{id:def.id,x:mark.x,y:mark.y,z:mark.z,r:mark.radius});
      this.state.players.forEach((p,pid)=>{
        if(st.phase!=="playing" || !p.alive || p.team===this.cataclysmTeam)return;
        const dx=p.x-mark.x,dz=p.z-mark.z,d=Math.hypot(dx,p.y-mark.y,dz);
        if(d>mark.radius || this.coverBetween(mark.x,mark.y+1,mark.z,p.x,p.y+1,p.z))return;
        const f=1-0.35*d/mark.radius;
        if(def.id==="meteorfall"){
          this.spellHit(pid,p,{...SPELLS.get("fire")!,id:kind,burn:{dps:3,time:2}},27*f,st.cataclysmOwner);
          const h=Math.hypot(dx,dz)||1;this.hostileKnock(pid,dx/h*5*f,3*f,dz/h*5*f);
        }else if(def.id==="astral_shift"){
          this.damage(pid,p,13*f,st.cataclysmOwner,kind);
          this.hostileKnock(pid,dx/(d||1)*3,6*f,dz/(d||1)*3);
        }else{
          this.spellHit(pid,p,{...SPELLS.get("ice")!,id:kind,slow:{mult:0.52,time:2.2}},15*f,st.cataclysmOwner);
        }
      });
      if(st.phase!=="playing")break;
      for(const sd of this.arena.structures){
        if(!this.structureAlive(sd.id) || surfaceDistance(sd,mark.x,mark.z)>mark.radius)continue;
        this.damageStructure(sd.id,def.id==="meteorfall"?58:def.id==="astral_shift"?28:14,def.id,st.cataclysmOwner,mark.x,mark.y,mark.z,0,0);
      }
      this.damageWallsInRadius(mark.x,mark.y,mark.z,mark.radius,def.id==="meteorfall"?58:20,def.id);
      st.marks.delete(id);
      if(st.phase!=="playing")break;
    }
  }

  // ---------------------------------------------------------------- structures

  private structureAlive(id: string) {
    return (this.state.structures.get(id)?.hp ?? 0) > 0;
  }

  /** (ox, oy, oz): where the force came from (blast center, gravity well). (dx, dz): push direction. */
  private damageStructure(
    id: string, amount: number, cause: string, by: string,
    ox: number, oy: number, oz: number, dx: number, dz: number,
    /** 0 = primary hit; ≥1 skips masonry cascade splash (no chain recursion). */
    splashDepth = 0,
  ) {
    const st = this.state.structures.get(id);
    const sd = this.structDefs.get(id);
    if (!st || !sd || sd.fixed || st.hp <= 0 || amount <= 0) return;
    st.hp = Math.max(0, st.hp - amount);
    // Extra destruction fields are additive: old clients ignore them; DestructibleBuilding clients
    // use point/normal/intensity to open localized holes without changing StructureState schema.
    const intensity = Math.round(amount * 10) / 10;
    const radius = Math.max(0.35, Math.min(1.8, amount * 0.035 + 0.35));
    // `cause` is usually the spell id; clients need real element for softener/router paths.
    const spell = SPELLS.get(cause);
    const spellId = spell?.id ?? cause;
    // debris_cascade is rock energy from falling ashlar (suite F); not a soften element.
    const element = spell?.element ?? (cause === "debris_cascade" ? "rock" : cause);
    // ids match plan/grid Block_Damage_###; centers let authored damage_* ashlar (Block_DamageLower_*) map by nearest point.
    // Pass element so fire-on-wood / thunder-on-glass match client ElementScale.
    const prior = this.brokenChunks.get(id) ?? null;
    // Prep softener before predict — mirrors client ApplyElementPrep → ApplyImpact.
    this.applySoftenResidual(sd, ox, oy, oz, radius, element);
    const hit = predictBrokenChunks(
      sd, ox, oy, oz, radius, intensity, prior, element,
      this.chunkSoften.get(id) ?? null, this.chunkSoftenSevered.get(id) ?? null,
      { spellId, dirX: dx, dirY: 0, dirZ: dz },
    );
    const brokenChunkIds = hit.ids;
    const brokenCenters = hit.centers;
    this.rememberBrokenChunks(id, brokenChunkIds);
    const softPayload = this.softenerNetPayload(id);
    const destruction = {
      ox, oy, oz, dx, dz,
      intensity,
      radius,
      impulse: Math.max(1.5, Math.min(14, amount * 0.22)),
      element,
      spellId,
      brokenChunkIds,
      brokenCenters,
      ...softPayload,
    };
    this.recordDestructionEvent({ id, kind: cause, ...destruction });
    // Suite F (authoritative): large ashlar cascade sprays neighbors — DebrisImpactRelay is PhysX-local only.
    if (splashDepth < 1 && brokenChunkIds.length >= MASONRY_CASCADE_SPLASH_MIN_CHUNKS) {
      this.applyMasonryCascadeSplash(sd, by, ox, oy, oz, brokenChunkIds.length, amount);
    }
    if (st.hp > 0) {
      this.broadcast("struct_hit", { id, amount: Math.round(amount), kind: cause, ...destruction });
      return;
    }
    this.brokenAt.set(id, this.time);
    this.broadcast("struct_break", { id, kind: cause, x: ox, y: oy, z: oz, dx, dz, ...destruction });
    if (sd.kind === "crystal") this.crystalBurst(sd, by);
  }

  /**
   * Deterministic secondary destruction from a large chunk cascade (acceptance F).
   * splashDepth=1 on targets prevents recursive tower→house→tower storms.
   */
  private applyMasonryCascadeSplash(
    sd: StructureDef,
    by: string,
    ox: number,
    oy: number,
    oz: number,
    chunkCount: number,
    parentAmount: number,
  ) {
    const neighbors: StructureDef[] = [];
    for (const other of this.liveCover()) {
      if (other.id === sd.id) continue;
      if (other.kind === "icewall" || this.structureAlive(other.id)) neighbors.push(other);
    }
    const plan = planMasonryCascadeSplash(sd, neighbors, {
      chunkCount,
      ox,
      oy,
      oz,
      parentAmount,
      surfaceDistance,
    });
    for (const hit of plan) {
      if (this.state.walls.has(hit.id)) {
        this.damageWall(hit.id, hit.damage, "debris_cascade", hit.ox, hit.oy, hit.oz, hit.dx, hit.dz);
      } else {
        this.damageStructure(hit.id, hit.damage, "debris_cascade", by, hit.ox, hit.oy, hit.oz, hit.dx, hit.dz, 1);
      }
    }
  }

  private rememberBrokenChunks(id: string, ids: string[]) {
    if (!ids?.length) return;
    let set = this.brokenChunks.get(id);
    if (!set) {
      set = new Set();
      this.brokenChunks.set(id, set);
    }
    for (const name of ids) set.add(name);
    // Softener residual only applies to survivors.
    const soft = this.chunkSoften.get(id);
    if (soft) for (const name of ids) soft.delete(name);
  }

  private clearSoften(id: string) {
    this.chunkSoften.delete(id);
    this.chunkSoftenBondHealth.delete(id);
    this.chunkSoftenSevered.delete(id);
  }

  /**
   * Compact softener residual for clients / late-join (additive fields; old clients ignore).
   * Scales are absolute chunkSoften multipliers; severedBonds use bondEdgeKey "a|b".
   */
  private softenerNetPayload(id: string): {
    softenScales?: Array<{ name: string; scale: number }>;
    severedBonds?: string[];
  } {
    const out: {
      softenScales?: Array<{ name: string; scale: number }>;
      severedBonds?: string[];
    } = {};
    const soft = this.chunkSoften.get(id);
    if (soft && soft.size > 0) {
      const scales: Array<{ name: string; scale: number }> = [];
      for (const [name, scale] of soft) {
        if (scale < 0.999) scales.push({ name, scale: Math.round(scale * 1000) / 1000 });
        if (scales.length >= 64) break;
      }
      if (scales.length) out.softenScales = scales;
    }
    const severed = this.chunkSoftenSevered.get(id);
    if (severed && severed.size > 0) {
      out.severedBonds = [...severed].slice(0, 96);
    }
    return out;
  }

  /** Leave residual mortar weaken for the next hit (parity with client MaterialWeakenZone). */
  private applySoftenResidual(
    sd: StructureDef,
    ox: number,
    oy: number,
    oz: number,
    radius: number,
    element: string | undefined | null,
  ) {
    if (!isSoftenElement(element)) return;
    const amount = softenAmountForElement(element);
    if (amount <= 0) return;
    const cells = layoutChunksWithSize(sd);
    const broken = this.brokenChunks.get(sd.id);
    let map = this.chunkSoften.get(sd.id);
    if (!map) {
      map = new Map();
      this.chunkSoften.set(sd.id, map);
    }
    const r2 = softenBlastRadius(radius) ** 2;
    for (const c of cells) {
      if (broken?.has(c.name)) continue;
      const d2 = (c.x - ox) ** 2 + (c.y - oy) ** 2 + (c.z - oz) ** 2;
      if (d2 > r2) continue;
      const prev = map.get(c.name) ?? 1;
      map.set(c.name, Math.max(0.08, prev * (1 - amount)));
    }
    // Softener mortar cuts (MaterialWeakenZone DamageBond) — cascade uses severed edges.
    let health = this.chunkSoftenBondHealth.get(sd.id);
    if (!health) {
      health = new Map();
      this.chunkSoftenBondHealth.set(sd.id, health);
    }
    let severed = this.chunkSoftenSevered.get(sd.id);
    if (!severed) {
      severed = new Set();
      this.chunkSoftenSevered.set(sd.id, severed);
    }
    applySoftenBondCuts(sd, ox, oy, oz, radius, element, health, severed);
  }

  private brokenFor(sd: StructureDef): ReadonlySet<string> | null {
    // Temporary ice walls use the same ashlar hole set as permanent cover.
    return this.brokenChunks.get(sd.id) ?? null;
  }

  private sweepCoverSolid(
    sd: StructureDef,
    ax: number, ay: number, az: number,
    bx: number, by: number, bz: number,
    pad: number,
  ) {
    return sweepStructureSolid(sd, ax, ay, az, bx, by, bz, pad, this.brokenFor(sd));
  }

  private pushCoverSolid(sd: StructureDef, x: number, z: number, pad: number) {
    return pushOutSolid(sd, x, z, pad, this.brokenFor(sd));
  }

  private containsCoverSolid(sd: StructureDef, x: number, y: number, z: number, pad: number) {
    return containsSolid(sd, x, y, z, pad, this.brokenFor(sd));
  }

  private recordDestructionEvent(evt: Record<string, unknown>) {
    this.destructionEvents.push(evt);
    if (this.destructionEvents.length > BrawlRoom.DESTRUCTION_EVENT_CAP) {
      this.destructionEvents.splice(0, this.destructionEvents.length - BrawlRoom.DESTRUCTION_EVENT_CAP);
    }
  }

  /**
   * A shattered mana crystal releases a shockwave: no damage, but everyone close (the breaker and
   * allies too) is thrown outward, hard enough to fall off the island. A fall within the last-hit
   * window counts as a kill for the breaker.
   */
  private crystalBurst(sd: StructureDef, by: string) {
    const cy = sd.h * 0.5;
    this.broadcast("impact", { kind: "crystal", x: sd.x, y: cy, z: sd.z });
    this.state.players.forEach((t, tid) => {
      if (!t.alive) return;
      const dx = t.x - sd.x, dz = t.z - sd.z, d = Math.hypot(dx, dz);
      if (d > CRYSTAL_BURST.radius) return;
      const f = 1 - (d / CRYSTAL_BURST.radius) * 0.4;
      // Push away from the crystal; standing on top of it, push away from the island center.
      const h = d > 0.05 ? d : Math.hypot(t.x, t.z) || 1;
      const ux = d > 0.05 ? dx / h : t.x / h, uz = d > 0.05 ? dz / h : t.z / h;
      this.tagAttacker(tid, by);
      this.knock(tid, ux * CRYSTAL_BURST.knock * f, CRYSTAL_BURST.lift * f, uz * CRYSTAL_BURST.knock * f);
    });
    // Neighbouring structures take a hit too, so crystals can chain.
    for (const other of this.arena.structures) {
      if (other.id === sd.id || !this.structureAlive(other.id)) continue;
      const d = surfaceDistance(other, sd.x, sd.z);
      if (d > CRYSTAL_BURST.radius) continue;
      const dx = other.x - sd.x, dz = other.z - sd.z, h = Math.hypot(dx, dz) || 1;
      this.damageStructure(other.id, 40 * (1 - (d / CRYSTAL_BURST.radius) * 0.5), "crystal", by, sd.x, cy, sd.z, dx / h, dz / h);
    }
  }

  /**
   * all=true rebuilds everything (match start). Otherwise rebuilds what has been down long enough,
   * unless a wizard stands where it would rise.
   */
  private restoreStructures(all: boolean) {
    this.state.structures.forEach((st, id) => {
      if (!all && (st.hp > 0 || this.time - (this.brokenAt.get(id) ?? 0) < STRUCTURE_RESPAWN)) return;
      const sd = this.structDefs.get(id);
      if (!all && sd && [...this.state.players.values()].some((p) => p.alive && pushOut(sd, p.x, p.z, 0.8))) return;
      st.hp = st.maxHp;
      this.brokenAt.delete(id);
      this.brokenChunks.delete(id);
      this.clearSoften(id);
    });
  }

  // ---------------------------------------------------------------- damage

  private damage(tid: string, target: PlayerT, amount: number, by: string, kind: string) {
    if (!target.alive || amount <= 0) return;
    if (this.state.phase === "countdown" || this.state.phase === "ended") return;
    if (target.shield > 0) amount *= this.meta.get(tid)?.shieldMult ?? 1;
    target.hp = Math.max(0, target.hp - amount);
    const m = this.meta.get(tid);
    if (m && by && by !== tid) { m.lastBy = by; m.lastAt = this.time; }
    this.broadcast("hit", { target: tid, by, amount: Math.round(amount * 10) / 10, kind });
    if (target.hp <= 0) this.kill(tid, target, by, kind);
  }

  /** Marks `by` as the last attacker of `tid` without damage, so a ring-out credits them. */
  private tagAttacker(tid: string, by: string) {
    const m = this.meta.get(tid);
    if (m && by && by !== tid) { m.lastBy = by; m.lastAt = this.time; }
  }

  private knock(tid: string, x: number, y: number, z: number) {
    const bot = this.bots.get(tid);
    if (bot) {
      bot.vx += x; bot.vy = Math.max(bot.vy, 0) + y; bot.vz += z;
      bot.onGround = false;
      return;
    }
    this.clients.getById(tid)?.send("knock", { x, y, z });
  }

  private kill(tid: string, victim: PlayerT, by: string, kind: string) {
    victim.alive = false;
    victim.hp = 0;
    victim.burn = 0; victim.slow = 0; victim.stun = 0; victim.shield = 0; victim.frozen=0; victim.wet=0; victim.slowMult=1;victim.slowKind="";
    const m = this.meta.get(tid);
    if (m) m.respawnAt = this.time + PLAYER.respawnTime;

    const killer = by && by !== tid ? this.state.players.get(by) : undefined;
    if (this.state.phase === "playing") {
      victim.deaths++;
      if (killer && this.isEnemy(killer,victim)) {
        killer.kills++;
        if(!killer.ultUsed && !kind.startsWith("ult_")) killer.ultCharge=Math.min(COMBAT.ultimateKills,killer.ultCharge+1);
        if (this.state.mode !== "2v2") { /* FFA scores by kills only */ }
        else if (killer.team === 1) this.state.scoreA++;
        else if (killer.team === 2) this.state.scoreB++;
      }
    }
    this.broadcast("kill", { victim: tid, killer: killer ? by : "", kind });
    this.checkWin();
  }

  // ---------------------------------------------------------------- loop

  private update(dt: number) {
    this.time += dt;
    const st = this.state;
    st.clock = this.time;

    if (st.phase === "countdown") {
      st.timeLeft -= dt;
      if (st.timeLeft <= 0) { st.phase = "playing"; st.timeLeft = MATCH_TIME; }
    } else if (st.phase === "playing") {
      st.timeLeft -= dt;
      if (st.timeLeft <= 0) { st.timeLeft = 0; this.endMatch(this.timeUpWinner()); }
    } else if (st.phase === "ended") {
      st.timeLeft -= dt;
      if (st.timeLeft <= 0) {
        st.phase = "lobby";
        st.timeLeft = 0;
        this.unlock();
      }
    }

    this.restoreStructures(false);
    this.updateWalls(dt);
    this.updateCataclysm();

    st.players.forEach((p, id) => {
      const m = this.meta.get(id);
      if (!m) return;
      if (!p.alive) {
        if (this.time >= m.respawnAt) this.respawn(id, p);
        return;
      }
      m.velX = (p.x - m.prevX) / dt; m.velZ = (p.z - m.prevZ) / dt;
      m.prevX = p.x; m.prevZ = p.z;

      p.mana = Math.min(PLAYER.maxMana, p.mana + PLAYER.manaRegen * dt);
      p.slow = Math.max(0, p.slow - dt);
      if(p.slow<=0){p.slowMult=1;p.slowKind="";}
      p.wet=Math.max(0,p.wet-dt); p.frozen=Math.max(0,p.frozen-dt);
      p.stun = Math.max(0, p.stun - dt);
      p.shield = Math.max(0, p.shield - dt);
      if (p.burn > 0) {
        p.burn = Math.max(0, p.burn - dt);
        m.dotTimer += dt;
        if (m.dotTimer >= DOT_INTERVAL) {
          m.dotTimer -= DOT_INTERVAL;
          const by = m.burnBy;
          this.damage(id, p, m.burnDps * DOT_INTERVAL, by, m.burnKind);
        }
      } else {
        m.dotTimer = 0;
        m.burnDps = 0;
        m.burnBy = "";
      }
    });

    this.bots.forEach((brain, id) => {
      const p = st.players.get(id);
      if (p) this.updateBot(id, p, brain, dt);
    });

    this.updateHazards();
    this.updateTraps();
    this.updateProjectiles(dt);
    this.updateZones(dt);

    // Ring-out: anyone below the kill plane dies; the last recent attacker gets the kill.
    st.players.forEach((p, id) => {
      if (!p.alive || p.y >= this.arena.killY) return;
      const m = this.meta.get(id);
      const by = m && this.time - m.lastAt <= LAST_HIT_WINDOW ? m.lastBy : "";
      this.kill(id, p, by, "fall");
    });
  }

  // ---------------------------------------------------------------- arena hazards and traps

  /** Lava: standing in a pool keeps you burning (the burn outlasts the pool by `burn` seconds). */
  private updateHazards() {
    const hazards = this.arena.hazards;
    if (!hazards?.length) return;
    this.state.players.forEach((p, id) => {
      if (!p.alive) return;
      const floor = floorAt(this.arena, p.x, p.z, this.time);
      if (!floor || p.y > floor.y + 0.35) return;
      const m = this.meta.get(id);
      for (const h of hazards) {
        if (Math.hypot(p.x - h.x, p.z - h.z) > h.r) continue;
        p.burn = Math.max(p.burn, h.burn);
        if (m) { m.burnDps = Math.max(m.burnDps, h.dps); m.burnKind = "lava"; m.burnBy=""; }
      }
    });
  }

  /** Obelisks glow (a "trap" message), then cast at whoever is closest. Quiet while the countdown runs. */
  private updateTraps() {
    if (!this.traps.length) return;
    const phase = this.state.phase;
    const active = phase === "lobby" || phase === "playing";
    for (const tr of this.traps) {
      if (!active) { tr.armedAt = -1; tr.next = Math.max(tr.next, this.time + 1); continue; }
      if (tr.armedAt < 0) {
        if (this.time < tr.next) continue;
        if (!this.trapTarget(tr)) { tr.next = this.time + 0.5; continue; }
        tr.armedAt = this.time;
        this.broadcast("trap", { id: tr.def.id, t: TRAP_ARM });
        continue;
      }
      if (this.time < tr.armedAt + TRAP_ARM) continue;
      tr.armedAt = -1;
      tr.next = this.time + tr.def.every;
      const target = this.trapTarget(tr);
      if (!target) continue;
      const from: Caster = { x: tr.x, y: TRAP_LAUNCH_Y, z: tr.z, team: 0 };
      if (tr.def.mode === "nova") { this.castNova("", { ...from, y: 0 }, tr.spell); continue; }
      let dx = target.x - tr.x, dz = target.z - tr.z;
      const len = Math.hypot(dx, dz) || 1;
      dx /= len; dz /= len;
      this.launch("", from, tr.spell, dx, dz, len, target.y, target.y + PLAYER.hitHeight, tr.def.id);
    }
  }

  /** Closest living wizard the trap can reach: shot range, or inside the blast for novas. */
  private trapTarget(tr: TrapRun): PlayerT | undefined {
    const reach = tr.def.mode === "nova" ? (tr.spell.aoe ?? 4) * 0.9 : tr.def.range;
    let best: PlayerT | undefined;
    let bestD = reach;
    this.state.players.forEach((p) => {
      if (!p.alive) return;
      const d = Math.hypot(p.x - tr.x, p.z - tr.z);
      if (d <= bestD) { bestD = d; best = p; }
    });
    return best;
  }

  // ---------------------------------------------------------------- bots

  private updateBot(id: string, p: PlayerT, b: BotBrain, dt: number) {
    if (!p.alive) return;
    let target: PlayerT | undefined;
    let targetId = "";
    let best = Infinity;
    this.state.players.forEach((o, oid) => {
      if (!o.alive || !this.isEnemy(p, o)) return;
      const d = Math.hypot(o.x - p.x, o.z - p.z);
      if (d < best) { best = d; target = o; targetId = oid; }
    });

    // Steering: keep a duelling distance, strafe, stay away from the edge and the structures.
    let wx = 0, wz = 0;
    b.strafeTimer -= dt;
    if (b.strafeTimer <= 0) { b.strafe = Math.random() < 0.5 ? -1 : 1; b.strafeTimer = 1 + Math.random() * 2; }
    if (target) {
      const dx = (target.x - p.x) / (best || 1), dz = (target.z - p.z) / (best || 1);
      const radial = best > 11 ? 1 : best < 7 ? -1 : 0;
      wx += dx * radial - dz * b.strafe * 0.8;
      wz += dz * radial + dx * b.strafe * 0.8;
      p.ry = Math.atan2(dx, dz);
    }
    // Keep to the floor underneath: drift to its middle near the edge, head for the closest one in the air.
    const here = floorAt(this.arena, p.x, p.z, this.time);
    const home = here ?? nearestFloor(this.arena, p.x, p.z, this.time);
    if (!target) { wx += (home.cx - p.x) * 0.05; wz += (home.cz - p.z) * 0.05; }
    if (!here || here.inside < 5) {
      const ex = home.cx - p.x, ez = home.cz - p.z, el = Math.hypot(ex, ez) || 1;
      const w = here ? 2.5 * (5 - here.inside) / 5 + 1 : 4;
      wx += (ex / el) * w; wz += (ez / el) * w;
    }
    // Bots respect the exact same telegraphs as humans. No damage or position advantage.
    if(p.team!==this.cataclysmTeam){
      for(const mark of this.state.marks.values()){
        if(mark.at-this.time>2.1)continue;
        const dx=p.x-mark.x,dz=p.z-mark.z,d=Math.hypot(dx,dz),reach=mark.radius+2.0;
        if(d<reach){const w=3*(reach-d)/reach;wx+=(dx/(d||1))*w;wz+=(dz/(d||1))*w;}
      }
    }
    for (const [zid,zone] of this.state.zones) {
      if(p.team===(this.zoneTeams.get(zid)??0))continue;
      const zd=SPELLS.get(zone.kind)?.zone;
      if(!zd && zone.kind!=="ult_frost_age")continue;
      const dx=p.x-zone.x,dz=p.z-zone.z,d=Math.hypot(dx,dz);
      if(d<zone.radius+1 && d>.01){const w=2.2*(zone.radius+1-d)/(zone.radius+1);wx+=dx/d*w;wz+=dz/d*w;}
    }
    for (const h of this.arena.hazards ?? []) {
      const dx = p.x - h.x, dz = p.z - h.z, d = Math.hypot(dx, dz), reach = h.r + 2.5;
      if (d < reach && d > 0.01) { const w = 2.5 * (reach - d) / 2.5; wx += (dx / d) * w; wz += (dz / d) * w; }
    }
    for (const sd of this.arena.structures) {
      if (!this.structureAlive(sd.id)) continue;
      const out = this.pushCoverSolid(sd, p.x, p.z, 1.5);
      if (!out) continue;
      const dx = out.x - p.x, dz = out.z - p.z, d = Math.hypot(dx, dz);
      if (d > 0.01) { wx += (dx / d) * 1.5; wz += (dz / d) * 1.5; }
    }
    const wl = Math.hypot(wx, wz);
    if (wl > 1) { wx /= wl; wz /= wl; }

    const speed = PLAYER.moveSpeed * 0.85 * (p.slow > 0 ? p.slowMult : 1) * (p.stun > 0 ? 0 : 1);
    const hopping = this.time < b.hopUntil;
    const accel = hopping ? 0 : b.onGround ? 30 * (this.arena.friction ?? 1) * this.state.frictionMult : 4;
    b.vx = approach(b.vx, wx * speed, accel * dt);
    b.vz = approach(b.vz, wz * speed, accel * dt);
    if (here && target && b.onGround && p.stun <= 0 && here.inside < 3 && Math.random() < dt * 2) {
      this.botHop(p, b, here, target);
    }
    if (b.onGround && !hopping && p.stun <= 0 && Math.random() < dt * 0.25) { b.vy = 8; b.onGround = false; }

    // Riding a moving floor: carried along with it.
    if (b.onGround && here?.floor.move) {
      const now = floorOffset(here.floor, this.time), before = floorOffset(here.floor, this.time - dt);
      p.x += now.x - before.x; p.z += now.z - before.z;
    }
    b.vy -= GRAVITY * this.state.gravityMult * dt;
    const prevY = p.y;
    p.x += b.vx * dt; p.y += b.vy * dt; p.z += b.vz * dt;
    const under = floorAt(this.arena, p.x, p.z, this.time);
    if (under && p.y <= under.y && prevY >= under.y - 0.6) {
      p.y = under.y; b.vy = 0; b.onGround = true;
    } else if (!under || p.y > under.y + 0.01) {
      b.onGround = false;
    }
    for (const sd of this.liveCover()) {
      if (p.y >= (sd.y??0)+sd.h || p.y+1.8<(sd.y??0)) continue;
      const out = this.pushCoverSolid(sd, p.x, p.z, 0.5);
      if (out) { p.x = out.x; p.z = out.z; }
    }

    // Casting: lead the target, prefer pushes near the edge, heal when hurt.
    // Bots must not snatch the single ritual slot the instant they hit 3 kills —
    // that made arena weather change while the human's R felt broken.
    if(p.ultCharge>=COMBAT.ultimateKills && !p.ultUsed && !this.state.cataclysm && this.state.phase==="playing" && p.stun<=0){
      if(b.ultReadyAt<=0)b.ultReadyAt=this.time;
      // A living human with a ready ritual owns the single arena slot until they
      // spend it, die with the charge, or leave. Instant bot ults made R feel broken.
      const humanReady=[...this.state.players.values()].some((h)=>!h.bot && h.alive && !h.ultUsed && h.ultCharge>=COMBAT.ultimateKills);
      if(!humanReady && this.time-b.ultReadyAt>=2.5 && Math.random()<dt*0.45)this.activateUltimate(id,p);
    }else{
      b.ultReadyAt=0;
    }
    b.castTimer -= dt;
    if(!here && p.y>-7 && p.stun<=0 && this.meta.get(id)?.loadout.has("wind_leap")){
      if(this.cast(id,p,"wind_leap",home.cx,home.y,home.cz)) b.castTimer=0.65;
    }
    if (b.castTimer > 0 || !target || best > 28 || p.stun > 0) return;
    b.castTimer = 0.6 + Math.random() * 0.9;
    const m = this.meta.get(id)!;
    const ready = [...m.loadout].map((sid) => SPELLS.get(sid)!).filter(
      (s) => s && s.cost <= p.mana && (m.cooldowns.get(s.id) ?? 0) <= this.time,
    );
    if (!ready.length) return;
    const tm = this.meta.get(targetId);
    const t = target as PlayerT;
    const tFloor = floorAt(this.arena, t.x, t.z, this.time);
    const nearEdge = !tFloor || tFloor.inside < 7;
    // Novas only when the target is inside the blast; leaps are left to humans.
    const usable = (s: SpellDef) => s.type === "projectile" || s.type === "lob" || (s.type === "nova" && best < (s.aoe ?? 0) * 0.9);
    let pick: SpellDef | undefined;
    if (p.hp < 45) pick = ready.find((s) => s.type === "self");
    if(!pick && p.hp<55 && best>6 && best<13)pick=ready.find(s=>s.type==="wall");
    if (!pick && nearEdge && best < 12) pick = ready.find((s) => usable(s) && (s.knock ?? 0) >= 10);
    if (!pick) {
      const offensive = ready.filter(usable);
      pick = offensive[Math.floor(Math.random() * offensive.length)];
    }
    if (!pick) return;
    const lead = best / (pick.speed ?? 20);
    const aimX = t.x + (tm?.velX ?? 0) * lead + (Math.random() - 0.5) * 1.5;
    const aimZ = t.z + (tm?.velZ ?? 0) * lead + (Math.random() - 0.5) * 1.5;
    this.cast(id, p, pick.id, aimX, t.y+PLAYER.hitHeight, aimZ);
  }

  /**
   * Jump to another floor that brings the bot closer to its target, when one is within a jump
   * (checked where moving floors will be on landing). Gaps of up to ~7 m.
   */
  private botHop(p: PlayerT, b: BotBrain, here: FloorHit, target: PlayerT) {
    const land = this.time + 0.75;
    const tFloor = floorAt(this.arena, target.x, target.z, this.time);
    if (tFloor && tFloor.floor === here.floor) return;
    let bestScore = Math.hypot(here.cx - target.x, here.cz - target.z) - 3;
    let jump: { dx: number; dz: number; dist: number } | null = null;
    for (const f of this.arena.floors) {
      if (f === here.floor) continue;
      const o = floorOffset(f, land);
      const fx = f.x + o.x, fz = f.z + o.z;
      const score = Math.hypot(fx - target.x, fz - target.z);
      if (score >= bestScore) continue;
      const l = Math.hypot(fx - p.x, fz - p.z) || 1;
      const dx = (fx - p.x) / l, dz = (fz - p.z) / l;
      for (const dist of [2.5, 4, 5.5, 7]) {
        const spot = floorAt(this.arena, p.x + dx * dist, p.z + dz * dist, land);
        if (spot && spot.floor === f && spot.inside > 0.8) { bestScore = score; jump = { dx, dz, dist }; break; }
      }
    }
    if (!jump) return;
    const speed = jump.dist / 0.72 + 0.6;   // 0.72 s: airtime of a 9 m/s jump
    b.vx = jump.dx * speed; b.vz = jump.dz * speed; b.vy = 9;
    b.onGround = false;
    b.hopUntil = this.time + 0.75;
  }
}

function approach(v: number, target: number, step: number) {
  return v < target ? Math.min(v + step, target) : Math.max(v - step, target);
}

// Returns t in [0, 1] of the first point of segment A->B inside the sphere, or null.
function segmentSphere(
  ax: number, ay: number, az: number, bx: number, by: number, bz: number,
  cx: number, cy: number, cz: number, r: number,
): number | null {
  const dx = bx - ax, dy = by - ay, dz = bz - az;
  const fx = ax - cx, fy = ay - cy, fz = az - cz;
  const a = dx * dx + dy * dy + dz * dz;
  const c = fx * fx + fy * fy + fz * fz - r * r;
  if (c <= 0) return 0;
  if (a < 1e-9) return null;
  const b = 2 * (fx * dx + fy * dy + fz * dz);
  const disc = b * b - 4 * a * c;
  if (disc < 0) return null;
  const t = (-b - Math.sqrt(disc)) / (2 * a);
  return t >= 0 && t <= 1 ? t : null;
}
