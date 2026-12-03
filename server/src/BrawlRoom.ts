// Authoritative wizard brawl room.
// The server owns spells, projectiles, damage, status effects, scoring and bots.
// Each client owns its own movement and reports it ("move"); the server sends knockback
// back to that client ("knock"), and the client applies it locally.
import { Room, Client } from "colyseus";
import { BrawlState, Player, Projectile, StructureState, Zone, type BrawlStateT, type PlayerT, type ProjectileT } from "./schema.js";
import {
  ARENAS, CRYSTAL_BURST, DEFAULT_ARENA, ELEMENTS, PLAYER, SPELLS, SPELLS_BY_ELEMENT, STRUCTURE_RESPAWN,
  type ArenaDef, type SpellDef, type StructureDef, type TrapDef,
} from "./data.js";
import { floorAt, floorOffset, nearestFloor, type FloorHit } from "./floors.js";
import { contains, pushOut, surfaceDistance } from "./structures.js";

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
interface ProjMeta { def: SpellDef; travelled: number; hit: Set<string>; ignore: string }

interface TrapRun { def: TrapDef; spell: SpellDef; x: number; z: number; next: number; armedAt: number }

interface PlayerMeta {
  lastBy: string;
  lastAt: number;
  respawnAt: number;
  cooldowns: Map<string, number>;
  loadout: Set<string>;   // the spell ids this wizard may cast, one per element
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
}

export interface JoinOptions { name?: string; mode?: string; loadout?: unknown; arena?: string }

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
  private arena: ArenaDef = ARENAS.get(DEFAULT_ARENA)!;
  private structDefs = new Map<string, StructureDef>();
  private brokenAt = new Map<string, number>();
  private traps: TrapRun[] = [];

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
      this.cast(client.sessionId, p, String(m.spell), m.x, m.y, m.z);
    },
    select: (client: Client, m: { spell: string }) => {
      const p = this.state.players.get(client.sessionId);
      const lo = this.meta.get(client.sessionId)?.loadout;
      if (p && m && lo?.has(String(m.spell))) p.element = String(m.spell);
    },
    // The grimoire can be changed in the lobby, between matches.
    loadout: (client: Client, m: { spells: unknown }) => {
      const meta = this.meta.get(client.sessionId);
      if (!meta || !m || this.state.phase === "countdown" || this.state.phase === "playing") return;
      meta.loadout = new Set(resolveLoadout(m.spells));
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
    this.addPlayer(client.sessionId, name, false, resolveLoadout(options?.loadout));
    if (!this.state.host) this.state.host = client.sessionId;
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
    this.state.structures.clear();
    this.structDefs.clear();
    this.brokenAt.clear();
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

  private addPlayer(id: string, name: string, bot: boolean, loadout: string[]) {
    const p = new Player();
    p.name = name;
    p.bot = bot;
    p.team = this.pickTeam();
    p.hp = PLAYER.maxHp;
    p.mana = PLAYER.maxMana;
    p.element = loadout[0];
    this.state.players.set(id, p);
    this.meta.set(id, {
      lastBy: "", lastAt: -99, respawnAt: 0, cooldowns: new Map(), loadout: new Set(loadout),
      burnDps: 0, burnKind: "burn", shieldMult: 1, dotTimer: 0, zoneDamage: 0,
      prevX: 0, prevZ: 0, velX: 0, velZ: 0,
    });
    if (bot) {
      this.bots.set(id, {
        vx: 0, vy: 0, vz: 0, onGround: true, strafe: 1, strafeTimer: 0, castTimer: 1 + Math.random(), hopUntil: 0,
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
    this.addPlayer(`bot-${this.nextId++}`, name, true, loadout);
  }

  private removePlayer(id: string) {
    this.state.players.delete(id);
    this.meta.delete(id);
    this.bots.delete(id);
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
    p.burn = 0; p.slow = 0; p.stun = 0; p.shield = 0;
    p.alive = true;
    const m = this.meta.get(id);
    if (m) { m.lastBy = ""; m.prevX = p.x; m.prevZ = p.z; m.velX = 0; m.velZ = 0; }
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
    this.projMeta.clear();
    this.restoreStructures(true);
    this.state.players.forEach((p, id) => {
      p.kills = 0;
      p.deaths = 0;
      this.respawn(id, p);
    });
    this.lock();
  }

  private endMatch(winner: string) {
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

  private cast(id: string, p: PlayerT, spellId: string, tx: number, ty: number, tz: number) {
    const def = SPELLS.get(spellId);
    const m = this.meta.get(id);
    if (!def || !m || !p.alive || p.stun > 0 || !m.loadout.has(spellId)) return;
    if (this.state.phase === "countdown" || this.state.phase === "ended") return;
    if (p.mana < def.cost || (m.cooldowns.get(spellId) ?? 0) > this.time) return;

    p.mana -= def.cost;
    p.casts = (p.casts + 1) % 60000;
    p.element = spellId;
    m.cooldowns.set(spellId, this.time + def.cooldown);

    let dx = tx - p.x;
    let dz = tz - p.z;
    let len = Math.hypot(dx, dz);
    if (len < 0.01) { dx = Math.sin(p.ry); dz = Math.cos(p.ry); len = 1; }
    dx /= len; dz /= len;
    p.ry = Math.atan2(dx, dz);

    if (def.type === "self") { this.castSelf(id, p, def); return; }
    if (def.type === "nova") { this.castNova(id, p, def); return; }
    if (def.type === "leap") { this.castLeap(id, p, def, dx, dz); return; }

    this.launch(id, p, def, dx, dz, len, ty);
  }

  /** A fan: `count` shots spread evenly around the aim direction (lobs always fly alone). */
  private launch(id: string, from: Caster, def: SpellDef, dx: number, dz: number, len: number, ty: number,
    aimY?: number, ignore = "") {
    const count = def.type === "lob" ? 1 : Math.max(1, def.multi?.count ?? 1);
    const spread = def.multi?.spread ?? 0;
    for (let i = 0; i < count; i++) {
      const a = (i - (count - 1) / 2) * spread;
      const sx = dx * Math.cos(a) + dz * Math.sin(a);
      const sz = -dx * Math.sin(a) + dz * Math.cos(a);
      this.spawnProjectile(id, from, def, sx, sz, len, ty, aimY, ignore);
    }
  }

  /** `aimY`: straight shots tilt to reach this height at the target (traps shoot down from the orb). */
  private spawnProjectile(id: string, p: Caster, def: SpellDef, dx: number, dz: number, len: number, ty: number,
    aimY?: number, ignore = "") {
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
    } else {
      proj.vx = dx * speed;
      proj.vz = dz * speed;
      if (aimY !== undefined && len > 0.5) proj.vy = ((aimY - proj.y) / len) * speed;
    }

    const pid = `p${this.nextId++}`;
    this.state.projectiles.set(pid, proj);
    this.projMeta.set(pid, { def, travelled: 0, hit: new Set(), ignore });
  }

  /** Heal and/or barrier on the caster and nearby allies. */
  private castSelf(id: string, p: PlayerT, def: SpellDef) {
    this.state.players.forEach((o, oid) => {
      if (!o.alive || this.isEnemy(p, o)) return;
      if (Math.hypot(o.x - p.x, o.z - p.z) > def.radius) return;
      if (def.heal) {
        const amount = Math.min(def.heal, PLAYER.maxHp - o.hp);
        o.hp += amount;
        o.burn = 0;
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
      const falloff = 1 - (d / r) * 0.4;
      this.damage(tid, t, (def.damage ?? 0) * falloff, id, def.id);
      if (!t.alive) return;
      this.applyStatus(tid, t, def, 1);
      const h = Math.hypot(dx, dz) || 1;
      const k = (def.knock ?? 0) * falloff;
      if (k > 0 || def.lift) this.knock(tid, (dx / h) * k, k * 0.3 + (def.lift ?? 0) * falloff, (dz / h) * k);
    });
    if (def.structure) {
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
    this.knock(id, dx * f, up, dz * f);
  }

  /** Burn, slow and stun from a spell; `scale` shortens them for splash hits. */
  private applyStatus(tid: string, target: PlayerT, def: SpellDef, scale: number) {
    const m = this.meta.get(tid);
    if (def.burn) {
      target.burn = Math.max(target.burn, def.burn.time * scale);
      if (m) { m.burnDps = Math.max(m.burnDps, def.burn.dps); m.burnKind = "burn"; }
    }
    if (def.slow) target.slow = Math.max(target.slow, def.slow.time * scale);
    if (def.stun) target.stun = Math.max(target.stun, def.stun * scale);
  }

  private addZone(kind: string, owner: string, x: number, y: number, z: number, radius: number, ttl: number) {
    const zone = new Zone();
    zone.kind = kind; zone.owner = owner;
    zone.x = x; zone.y = y; zone.z = z;
    zone.radius = radius; zone.ttl = ttl;
    const zid = `z${this.nextId++}`;
    this.state.zones.set(zid, zone);
    this.zoneTimers.set(zid, 0);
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

      // Players: swept sphere test along this tick's segment, so fast bolts cannot tunnel.
      for (const [tid, target] of this.state.players) {
        if (tid === proj.owner || !target.alive || meta.hit.has(tid)) continue;
        if (owner && !this.isEnemy(owner, target)) continue;
        const r = PLAYER.hitRadius + def.radius;
        const hit = segmentSphere(ox, oy, oz, proj.x, proj.y, proj.z, target.x, target.y + PLAYER.hitHeight, target.z, r);
        if (hit === null) continue;
        meta.hit.add(tid);
        this.directHit(tid, target, proj, def);
        if (!def.pierce) {
          const hx = ox + (proj.x - ox) * hit, hy = oy + (proj.y - oy) * hit, hz = oz + (proj.z - oz) * hit;
          this.explode(pid, proj, def, hx, hy, hz, tid);
          toRemove.push(pid);
          return;
        }
      }

      for (const sd of this.arena.structures) {
        if (sd.id === meta.ignore) continue;
        if (!this.structureAlive(sd.id) || !contains(sd, proj.x, proj.y, proj.z, def.radius * 0.5)) continue;
        const len = Math.hypot(proj.vx, proj.vz) || 1;
        this.damageStructure(sd.id, def.structure ?? 0, def.id, proj.owner, proj.x, proj.y, proj.z, proj.vx / len, proj.vz / len);
        this.explode(pid, proj, def, proj.x, proj.y, proj.z, "", sd.id);
        toRemove.push(pid);
        return;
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

  private directHit(tid: string, target: PlayerT, proj: ProjectileT, def: SpellDef) {
    this.damage(tid, target, def.damage ?? 0, proj.owner, def.id);
    if (!target.alive) return;
    this.applyStatus(tid, target, def, 1);
    const len = Math.hypot(proj.vx, proj.vz) || 1;
    const k = def.knock ?? 0;
    if (k > 0) this.knock(tid, (proj.vx / len) * k, k * 0.3 + (def.lift ?? 0), (proj.vz / len) * k);
  }

  private explode(
    _pid: string, proj: ProjectileT, def: SpellDef, x: number, y: number, z: number, directId: string, directStruct = "",
  ) {
    const sp = Math.hypot(proj.vx, proj.vz) || 1;   // flight direction: pack effects launch from behind
    this.broadcast("impact", { kind: def.id, x, y, z, dx: proj.vx / sp, dz: proj.vz / sp });
    const owner = this.state.players.get(proj.owner);

    if (def.aoe) {
      this.state.players.forEach((t, tid) => {
        if (tid === directId || tid === proj.owner || !t.alive) return;
        if (owner && !this.isEnemy(owner, t)) return;
        const dx = t.x - x, dz = t.z - z;
        const dy = t.y + PLAYER.hitHeight - y;
        const d = Math.hypot(dx, dy, dz);
        if (d > (def.aoe ?? 0)) return;
        const falloff = 1 - (d / (def.aoe ?? 1)) * 0.5;
        this.damage(tid, t, (def.aoeDamage ?? 0) * falloff, proj.owner, def.id);
        if (t.alive) this.applyStatus(tid, t, { ...def, stun: 0 }, 0.5);
        const h = Math.hypot(dx, dz) || 1;
        const k = (def.knock ?? 0) * falloff;
        if (k > 0) this.knock(tid, (dx / h) * k, k * 0.35 + (def.lift ?? 0) * falloff, (dz / h) * k);
      });
    }

    if (def.aoe && def.structure) {
      for (const sd of this.arena.structures) {
        if (sd.id === directStruct || !this.structureAlive(sd.id) || y > sd.h + def.aoe) continue;
        const d = surfaceDistance(sd, x, z);
        if (d > def.aoe) continue;
        const dx = sd.x - x, dz = sd.z - z, h = Math.hypot(dx, dz) || 1;
        this.damageStructure(sd.id, def.structure * (1 - (d / def.aoe) * 0.5), def.id, proj.owner, x, y, z, dx / h, dz / h);
      }
    }

    if (def.zone) {
      const floor = floorAt(this.arena, x, z, this.time);
      const groundY = floor && y < floor.y + 2.5 ? floor.y : y;
      this.addZone(def.id, proj.owner, x, groundY, z, def.zone.radius, def.zone.time);
    }
  }

  private updateZones(dt: number) {
    const done: string[] = [];
    this.state.zones.forEach((zone, zid) => {
      zone.ttl -= dt;
      if (zone.ttl <= 0) { done.push(zid); return; }
      const def = SPELLS.get(zone.kind)?.zone;
      if (!def || (def.pull <= 0 && def.dps <= 0 && !def.slow && !def.structureDps)) return;
      const owner = this.state.players.get(zone.owner);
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
        if (!t.alive || (owner && !this.isEnemy(owner, t))) return;
        const dx = zone.x - t.x, dz = zone.z - t.z;
        const d = Math.hypot(dx, dz);
        if (d > zone.radius || Math.abs(t.y - zone.y) > 4) return;
        // Clients pull themselves from the synced zone; the server only moves bots.
        const bot = this.bots.get(tid);
        if (bot && d > 0.3) {
          const pull = def.pull * (1 - (d / zone.radius) * 0.4);
          bot.vx += (dx / d) * pull * dt * 4;
          bot.vz += (dz / d) * pull * dt * 4;
        }
        if (def.slow) t.slow = Math.max(t.slow, def.slow);
        if (doDamage && def.dps > 0) this.damage(tid, t, def.dps * DOT_INTERVAL, zone.owner, zone.kind);
      });
    });
    for (const zid of done) {
      this.state.zones.delete(zid);
      this.zoneTimers.delete(zid);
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
  ) {
    const st = this.state.structures.get(id);
    const sd = this.structDefs.get(id);
    if (!st || !sd || sd.fixed || st.hp <= 0 || amount <= 0) return;
    st.hp = Math.max(0, st.hp - amount);
    if (st.hp > 0) {
      this.broadcast("struct_hit", { id, amount: Math.round(amount), kind: cause });
      return;
    }
    this.brokenAt.set(id, this.time);
    this.broadcast("struct_break", { id, kind: cause, x: ox, y: oy, z: oz, dx, dz });
    if (sd.kind === "crystal") this.crystalBurst(sd, by);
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
    victim.burn = 0; victim.slow = 0; victim.stun = 0; victim.shield = 0;
    const m = this.meta.get(tid);
    if (m) m.respawnAt = this.time + PLAYER.respawnTime;

    const killer = by && by !== tid ? this.state.players.get(by) : undefined;
    if (this.state.phase === "playing") {
      victim.deaths++;
      if (killer) {
        killer.kills++;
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
      p.stun = Math.max(0, p.stun - dt);
      p.shield = Math.max(0, p.shield - dt);
      if (p.burn > 0) {
        p.burn = Math.max(0, p.burn - dt);
        m.dotTimer += dt;
        if (m.dotTimer >= DOT_INTERVAL) {
          m.dotTimer -= DOT_INTERVAL;
          const by = this.time - m.lastAt <= LAST_HIT_WINDOW ? m.lastBy : "";
          this.damage(id, p, m.burnDps * DOT_INTERVAL, by, m.burnKind);
        }
      } else {
        m.dotTimer = 0;
        m.burnDps = 0;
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
        if (m) { m.burnDps = Math.max(m.burnDps, h.dps); m.burnKind = "lava"; }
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
    for (const h of this.arena.hazards ?? []) {
      const dx = p.x - h.x, dz = p.z - h.z, d = Math.hypot(dx, dz), reach = h.r + 2.5;
      if (d < reach && d > 0.01) { const w = 2.5 * (reach - d) / 2.5; wx += (dx / d) * w; wz += (dz / d) * w; }
    }
    for (const sd of this.arena.structures) {
      if (!this.structureAlive(sd.id)) continue;
      const out = pushOut(sd, p.x, p.z, 1.5);
      if (!out) continue;
      const dx = out.x - p.x, dz = out.z - p.z, d = Math.hypot(dx, dz);
      if (d > 0.01) { wx += (dx / d) * 1.5; wz += (dz / d) * 1.5; }
    }
    const wl = Math.hypot(wx, wz);
    if (wl > 1) { wx /= wl; wz /= wl; }

    const speed = PLAYER.moveSpeed * 0.85 * (p.slow > 0 ? 0.45 : 1) * (p.stun > 0 ? 0 : 1);
    const hopping = this.time < b.hopUntil;
    const accel = hopping ? 0 : b.onGround ? 30 * (this.arena.friction ?? 1) : 4;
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
    b.vy -= GRAVITY * dt;
    const prevY = p.y;
    p.x += b.vx * dt; p.y += b.vy * dt; p.z += b.vz * dt;
    const under = floorAt(this.arena, p.x, p.z, this.time);
    if (under && p.y <= under.y && prevY >= under.y - 0.6) {
      p.y = under.y; b.vy = 0; b.onGround = true;
    } else if (!under || p.y > under.y + 0.01) {
      b.onGround = false;
    }
    for (const sd of this.arena.structures) {
      if (!this.structureAlive(sd.id) || p.y >= sd.h) continue;
      const out = pushOut(sd, p.x, p.z, 0.5);
      if (out) { p.x = out.x; p.z = out.z; }
    }

    // Casting: lead the target, prefer pushes near the edge, heal when hurt.
    b.castTimer -= dt;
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
    if (!pick && nearEdge && best < 12) pick = ready.find((s) => usable(s) && (s.knock ?? 0) >= 10);
    if (!pick) {
      const offensive = ready.filter(usable);
      pick = offensive[Math.floor(Math.random() * offensive.length)];
    }
    if (!pick) return;
    const lead = best / (pick.speed ?? 20);
    const aimX = t.x + (tm?.velX ?? 0) * lead + (Math.random() - 0.5) * 1.5;
    const aimZ = t.z + (tm?.velZ ?? 0) * lead + (Math.random() - 0.5) * 1.5;
    this.cast(id, p, pick.id, aimX, t.y, aimZ);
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
