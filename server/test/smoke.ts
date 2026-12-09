// End-to-end smoke test: boots the server, joins as a real client, fills bots, fights.
// Run: npm test
process.env.PORT = process.env.PORT || "2599";
await import("../src/index.js");
const { Client } = await import("@colyseus/sdk");
const fs = await import("node:fs");

const fail = (msg: string) => { console.error("FAIL:", msg); process.exit(1); };
const wait = (ms: number) => new Promise((r) => setTimeout(r, ms));

await wait(300);
const client = new Client(`ws://localhost:${process.env.PORT}`);
const room: any = await client.joinOrCreate("brawl", { mode: "2v2", name: "Tester" });

const seen: Record<string, number> = {};
const structPayloads: any[] = [];
for (const t of ["cast_rejected","reaction","wall_placed","wall_break","cataclysm","cataclysm_impact"]) room.onMessage(t,()=>{});
let destructionSync: any = null;
for (const type of ["hit", "impact", "kill", "knock", "respawn", "heal", "match_end", "struct_hit", "struct_break", "destruction_sync"]) {
  room.onMessage(type, (payload: any) => {
    seen[type] = (seen[type] ?? 0) + 1;
    if (type === "struct_hit" || type === "struct_break") structPayloads.push(payload);
    if (type === "destruction_sync") destructionSync = payload;
  });
}
const knocks: { x: number; y: number; z: number }[] = [];
room.onMessage("knock", (k: any) => knocks.push(k));

await wait(200);
if (room.state.host !== room.sessionId) fail("first client should be host");
// Structures first, alone in the warm-up lobby (bots would break them first and knock us around).
const me = room.state.players.get(room.sessionId);
const arena = JSON.parse((await import("node:fs")).readFileSync(new URL("../../data/arenas/island.json", import.meta.url), "utf8"));
// Stand next to the nearest mana crystal and break it: its shockwave must throw us hard, no damage.
const crystal = arena.structures
  .filter((s: any) => s.kind === "crystal")
  .sort((a: any, b: any) => Math.hypot(a.x - me.x, a.z - me.z) - Math.hypot(b.x - me.x, b.z - me.z))[0];
const out = Math.hypot(crystal.x, crystal.z) || 1;
const stand = { x: crystal.x + (crystal.x / out) * 2.5, z: crystal.z + (crystal.z / out) * 2.5 };
let strongest = 0;
for (let i = 0; i < 40 && room.state.structures.get(crystal.id).hp > 0; i++) {
  if (me.alive) {
    room.send("move", { x: stand.x, y: 0.2, z: stand.z, ry: 0 });
    await wait(60);
    room.send("cast", { spell: "rock", x: crystal.x, y: 0, z: crystal.z });
  }
  await wait(300);
}
const knocksBefore = knocks.length;
const crystalHp = room.state.structures.get(crystal.id).hp;   // match start rebuilds it later
await wait(300);
for (const k of knocks) strongest = Math.max(strongest, Math.hypot(k.x, k.z));
console.log(`crystal ${crystal.id} hp=${room.state.structures.get(crystal.id).hp} strongest knock=${strongest.toFixed(1)} knocks=${knocksBefore}`);

// Smash the nearest column with rocks until it breaks.
const column = arena.structures
  .filter((s: any) => s.kind === "column")
  .sort((a: any, b: any) => Math.hypot(a.x - me.x, a.z - me.z) - Math.hypot(b.x - me.x, b.z - me.z))[0];
for (let i = 0; i < 40 && room.state.structures.get(column.id).hp > 0; i++) {
  room.send("cast", { spell: "rock", x: column.x, y: 0, z: column.z });
  await wait(250);
}
const colHp = room.state.structures.get(column.id).hp;
console.log(`column ${column.id} hp after rocks: ${colHp}`);
const destructionHit = structPayloads.find(
  (p) => p && p.id === column.id && typeof p.intensity === "number" && Array.isArray(p.brokenChunkIds) && p.brokenChunkIds.length > 0,
) || structPayloads.find((p) => p && p.id === column.id && typeof p.intensity === "number");
if (!destructionHit) fail("struct_hit/break for column must include destruction intensity");
for (const key of ["ox", "oy", "oz", "dx", "dz", "intensity", "radius", "impulse", "element", "spellId"]) {
  if (destructionHit[key] === undefined || destructionHit[key] === null) fail(`destruction payload missing ${key}`);
}
if (destructionHit.element !== "rock") {
  fail(`struct_hit element should be spell element 'rock', got ${destructionHit.element}`);
}
if (destructionHit.spellId !== "rock") {
  fail(`struct_hit spellId should be 'rock', got ${destructionHit.spellId}`);
}
if (!Array.isArray(destructionHit.brokenChunkIds) || destructionHit.brokenChunkIds.length < 1) {
  fail("struct_hit must include brokenChunkIds for authoritative holes");
}
if (!String(destructionHit.brokenChunkIds[0]).startsWith("Block_")) {
  fail(`brokenChunkIds[0] should be Block_* got ${destructionHit.brokenChunkIds[0]}`);
}
if (!Array.isArray(destructionHit.brokenCenters) || destructionHit.brokenCenters.length < 1) {
  fail("struct_hit must include brokenCenters for authored ashlar mapping");
}
if (destructionHit.brokenCenters.length !== destructionHit.brokenChunkIds.length) {
  fail("brokenCenters must align 1:1 with brokenChunkIds");
}
const c0 = destructionHit.brokenCenters[0];
if (typeof c0?.x !== "number" || typeof c0?.y !== "number" || typeof c0?.z !== "number") {
  fail("brokenCenters[0] must be {x,y,z}");
}
console.log(`destruction payload ok intensity=${destructionHit.intensity} radius=${destructionHit.radius} chunks=${destructionHit.brokenChunkIds.length} centers=${destructionHit.brokenCenters.length}`);

// Late-join ferry: second client must receive destruction_sync with prior structure hits.
const late: any = await client.joinOrCreate("brawl", { mode: "2v2", name: "LateJoin" });
let lateSync: any = null;
late.onMessage("destruction_sync", (p: any) => { lateSync = p; });
await wait(400);
if (!lateSync || !Array.isArray(lateSync.events) || lateSync.events.length < 1) {
  fail("late join must receive destruction_sync with prior events");
}
const syncHasColumn = lateSync.events.some((e: any) => e && e.id === column.id && typeof e.intensity === "number");
if (!syncHasColumn) fail("destruction_sync must include prior column destruction");
console.log(`destruction_sync ok events=${lateSync.events.length}`);
await late.leave();

room.send("fill_bots");
await wait(300);
const players = [...room.state.players.entries()] as [string, any][];
if (players.length !== 4) fail(`expected 4 players, got ${players.length}`);
const teams = players.map(([, p]) => p.team).sort().join("");
if (teams !== "1122") fail(`2v2 teams should be 1122, got ${teams}`);

room.send("start");
await wait(3400);
if (room.state.phase !== "playing") fail(`expected playing, got ${room.state.phase}`);

// Stand still at our spawn and fire at the nearest enemy for a few seconds.
const spells = ["fire", "ice", "thunder", "rock", "water", "wind", "gravity", "light"];
for (let i = 0; i < 40; i++) {
  const enemy = (([...room.state.players.values()] as any[])
    .filter((p) => p.team !== me.team && p.alive)
    .sort((a, b) => Math.hypot(a.x - me.x, a.z - me.z) - Math.hypot(b.x - me.x, b.z - me.z)))[0];
  if (enemy) room.send("cast", { spell: spells[i % spells.length], x: enemy.x, y: enemy.y, z: enemy.z });
  room.send("move", { x: me.x, y: me.y, z: me.z, ry: me.ry });
  await wait(150);
}


console.log("events:", JSON.stringify(seen));
console.log("score A/B:", room.state.scoreA, room.state.scoreB, "time left:", room.state.timeLeft.toFixed(1));
for (const [id, p] of room.state.players.entries() as Iterable<[string, any]>) {
  console.log(` ${p.name.padEnd(12)} team=${p.team} hp=${p.hp.toFixed(0)} k/d=${p.kills}/${p.deaths} bot=${p.bot} ${id === room.sessionId ? "(me)" : ""}`);
}
if (!seen.impact) fail("no impact events");
if (!seen.hit) fail("no hit events");
if (colHp > 0 || !seen.struct_break) fail("column did not break");
if (room.state.structures.size !== arena.structures.length) fail("structures not synced");
if (crystalHp > 0) fail("crystal did not break");
if (strongest < 15) fail(`crystal shockwave too weak (${strongest.toFixed(1)})`);
await room.leave();

// Grimoire: an FFA room where we equip the alternative spells and try each new mechanic.
const pick = ["fire_meteor", "water_tide", "thunder_storm", "rock_quake", "ice_nova", "gravity_repulse", "wind_leap", "light_barrier"];
const r2: any = await client.joinOrCreate("brawl", { mode: "ffa", name: "Grimorio", loadout: pick });
const ev2: Record<string, any[]> = { impact: [], knock: [] };
for (const t of ["cast_rejected","reaction","wall_placed","wall_break","cataclysm","cataclysm_impact"]) r2.onMessage(t,()=>{});
r2.onMessage("impact", (m: any) => ev2.impact.push(m));
r2.onMessage("knock", (m: any) => ev2.knock.push(m));
for (const t of ["hit", "kill", "respawn", "heal", "struct_hit", "struct_break", "match_end"]) r2.onMessage(t, () => {});
await wait(200);
r2.send("fill_bots");
await wait(200);
r2.send("start");
await wait(3400);
const me2 = r2.state.players.get(r2.sessionId);
const castWait = async (spell: string, x: number, z: number) => {
  r2.send("move", { x: me2.x, y: me2.y, z: me2.z, ry: me2.ry });
  r2.send("cast", { spell, x, y: 0, z });
  await wait(700);   // lets mana regen between casts
};
const before = me2.casts;
await castWait("fire", me2.x + 5, me2.z);                 // not equipped: must be refused
if (me2.casts !== before) fail("cast a spell outside the loadout");
await castWait("light_barrier", me2.x, me2.z);
if (!(me2.shield > 0)) fail("barrier gave no shield");
await castWait("rock_quake", me2.x, me2.z);
if (!ev2.impact.some((m) => m.kind === "rock_quake" && m.r > 0)) fail("quake sent no nova impact");
await castWait("thunder_storm", me2.x * 0.7, me2.z * 0.7);
await wait(1200);
const sawStorm = ev2.impact.some((m) => m.kind === "thunder_storm");
await castWait("wind_leap", 0, 0);
const leap = ev2.knock.find((k) => k.y >= 13);
if (!leap) fail("leap did not throw the caster");
console.log(`grimoire: casts=${me2.casts - before} shield ok, quake ok, storm impact=${sawStorm}, leap up=${leap.y}`);
await r2.leave();

// Arenas: create on the volcano, stand in lava; switch to the trap sanctuary and wait for a trap shot;
// switch to the sky ruins with bots and check nobody ends up in an impossible place.
const readArena = (id: string) =>
  JSON.parse(fs.readFileSync(new URL(`../../data/arenas/${id}.json`, import.meta.url), "utf8"));
const r3: any = await client.joinOrCreate("brawl", { mode: "ffa", name: "Arenas", arena: "volcano" });
const ev3: Record<string, any[]> = { trap: [], hit: [] };
for (const t of ["cast_rejected","reaction","wall_placed","wall_break","cataclysm","cataclysm_impact"]) r3.onMessage(t,()=>{});
r3.onMessage("trap", (m: any) => ev3.trap.push(m));
r3.onMessage("hit", (m: any) => ev3.hit.push(m));
for (const t of ["impact", "kill", "knock", "respawn", "heal", "struct_hit", "struct_break", "match_end"]) r3.onMessage(t, () => {});
await wait(300);
if (r3.state.arena !== "volcano") fail(`room should start on the volcano, got ${r3.state.arena}`);
if (r3.state.structures.size !== readArena("volcano").structures.length) fail("volcano structures not synced");
const me3 = r3.state.players.get(r3.sessionId);
for (let i = 0; i < 10; i++) { r3.send("move", { x: 0.3, y: 0, z: 0.2, ry: 0 }); await wait(100); }
await wait(800);
const lava = ev3.hit.filter((h) => h.target === r3.sessionId && h.kind === "lava").length;
if (!(me3.burn > 0) || lava === 0) fail(`lava did not burn (burn=${me3.burn}, hits=${lava})`);

r3.send("arena", { id: "traps" });
await wait(300);
if (r3.state.arena !== "traps") fail("host could not switch to the trap sanctuary");
const traps = readArena("traps");
if (r3.state.structures.size !== traps.structures.length) fail("trap arena structures not synced");
const ob = traps.structures.find((s: any) => s.id === traps.traps[0].id);
const hpBefore = me3.hp;
for (let i = 0; i < 60 && !ev3.trap.length; i++) {
  r3.send("move", { x: ob.x * 0.7, y: 0, z: ob.z * 0.7, ry: 0 });
  await wait(100);
}
if (!ev3.trap.length) fail("no trap armed with a wizard in range");
await wait(1600);
const trapHits = ev3.hit.filter((h) => h.target === r3.sessionId && h.by === "").length;
console.log(`arenas: lava ticks=${lava}, trap armed=${ev3.trap[0].id}, trap hits=${trapHits}, hp ${hpBefore}->${me3.hp.toFixed(0)}`);
if (trapHits === 0) fail("trap shot never hit the wizard standing in front of it");

r3.send("arena", { id: "sky" });
r3.send("fill_bots");
await wait(4000);
const sky = readArena("sky");
for (const [, p] of r3.state.players.entries() as [string, any][]) {
  if (![p.x, p.y, p.z].every(Number.isFinite)) fail(`player ${p.name} has a broken position`);
}
const bots = ([...r3.state.players.values()] as any[]).filter((p) => p.bot);
console.log(`sky: ${bots.length} bots, positions ${bots.map((b) => `${b.x.toFixed(0)},${b.y.toFixed(1)},${b.z.toFixed(0)}`).join(" ")}`);
if (r3.state.structures.size !== sky.structures.length) fail("sky structures not synced");
await r3.leave();
console.log("PASS");
process.exit(0);
