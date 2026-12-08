/**
 * Icewall online lifecycle: pose on hit, TTL emits wall_break (no ghost cover).
 * Exercises BrawlRoom private simulation the same way as combat-balance.ts.
 */
import assert from "node:assert/strict";
import { BrawlRoom, resolveLoadout } from "../src/BrawlRoom.js";
import { SPELLS } from "../src/data.js";

const room = new BrawlRoom() as any;
const events: { kind: string; data: any }[] = [];
room.broadcast = (kind: string, data: any) => events.push({ kind, data });
room.setArena("island");
room.addPlayer("a", "A", false, resolveLoadout(["ice_freeze", "fire", "water"]), "meteorfall");
const a = room.state.players.get("a");
a.x = 17; a.y = 0; a.z = 6; a.alive = true; a.mana = 100;
room.state.phase = "playing";
room.time += 5;

assert(room.cast("a", a, "ice_freeze", 21, 0, 6), "place ice wall");
assert.equal(room.state.walls.size, 1);
assert.ok(events.some((e) => e.kind === "wall_placed"), "wall_placed");
const [wallId, wall] = [...room.state.walls.entries()][0] as [string, any];

events.length = 0;
room.damageWall(wallId, 8, "rock", wall.x, wall.y + 1, wall.z);
const hit = events.find((e) => e.kind === "struct_hit")?.data;
assert.ok(hit, "struct_hit");
assert.equal(typeof hit.x, "number");
assert.equal(typeof hit.w, "number");
assert.equal(hit.x, wall.x);
assert.equal(hit.w, wall.w);

// Fresh wall for TTL path (previous may still be alive).
room.time += 10; a.mana = 100;
assert.equal(room.buildWall("a", a, SPELLS.get("ice_freeze"), 1, 0, 30), true);
const [ttlId, ttlWall] = [...room.state.walls.entries()][0] as [string, any];
events.length = 0;
ttlWall.ttl = 0.01;
room.updateWalls(0.02);
assert.equal(room.state.walls.has(ttlId), false, "TTL removes wall");
const ttlBreak = events.find((e) => e.kind === "wall_break" && e.data?.id === ttlId)?.data;
assert.ok(ttlBreak, "TTL wall_break");
assert.equal(ttlBreak.reason, "ttl");
assert.equal(typeof ttlBreak.x, "number");
assert.equal(typeof ttlBreak.ry, "number");

console.log("icewall-lifecycle PASS");
