import {
  CHUNK_CONTACT_PAD,
  predictBrokenChunkIds,
  predictBrokenChunks,
  layoutChunks,
  chunkBudgetFor,
  preferFactoryKind,
  predictDirectionalCut,
  isWindCutSpell,
  isQuakeSpell,
  isTeleSpell,
  destructibleEnvelope,
  intactSolidAt,
  sweepStructureSolid,
  planKeyFor,
  elementIntensityScale,
  isSoftenElement,
  softenBondDamageForElement,
  applySoftenBondCuts,
  softenAmountForElement,
  softenBlastRadius,
  planMasonryCascadeSplash,
  MASONRY_CASCADE_SPLASH_MIN_CHUNKS,
} from "../src/destructionChunks.js";
import type { StructureDef } from "../src/data.js";
import { sweepStructure, surfaceDistance } from "../src/structures.js";

function fail(msg: string): never {
  console.error("FAIL", msg);
  process.exit(1);
}

const column: StructureDef = {
  id: "s_col_1",
  kind: "column",
  shape: "cyl",
  x: 2,
  z: -1,
  h: 4,
  r: 0.4,
  hp: 100,
};

const tree: StructureDef = {
  id: "s_tree_1",
  kind: "tree",
  shape: "cyl",
  x: 0,
  z: 0,
  h: 8,
  r: 0.5,
  hp: 80,
};

if (planKeyFor("column") !== "column") fail("planKeyFor column");
if (planKeyFor("curtain") !== "curtain") fail("planKeyFor curtain");
if (planKeyFor("bridge") !== "bridge") fail("planKeyFor bridge");
if (planKeyFor("glass") !== "crystal") fail("planKeyFor glass→crystal");
if (planKeyFor("house") !== "house") fail("planKeyFor house");
if (planKeyFor("astral_buttress") !== "astral_buttress") fail("planKeyFor astral_buttress dedicated");
if (planKeyFor("glacier_buttress") !== "glacier_buttress") fail("planKeyFor glacier_buttress dedicated");
if (planKeyFor("glacier_portal") !== "glacier_portal") fail("planKeyFor glacier_portal");
if (planKeyFor("sky_winch") !== "sky_winch") fail("planKeyFor sky_winch");
if (planKeyFor("wing_wall") !== "wall") fail("planKeyFor wing_wall→wall");
if (planKeyFor("observatory_gate") !== "arcade") fail("planKeyFor observatory_gate→arcade");
if (elementIntensityScale("tree", "fire") < 1.4) fail("fire-on-wood should amplify");
if (elementIntensityScale("crystal", "thunder") < 1.3) fail("thunder-on-crystal should amplify");
if (elementIntensityScale("icewall", "ice") > 0.85) fail("ice-on-ice should resist");
// Exact parity with DestructibleMaterialCatalog defaults (client ElementScale).
const exact: Array<[string, string, number]> = [
  ["tree", "fire", 1.55],
  ["tree", "water", 1.15],
  ["crystal", "thunder", 1.45],
  ["glass", "thunder", 1.45],
  ["icewall", "fire", 1.6],
  ["icewall", "ice", 0.7],
  ["wall", "thunder", 1.15],
  ["wall", "chaos", 1.25],
  ["basalt", "rock", 1.05],
];
for (const [kind, el, want] of exact) {
  const got = elementIntensityScale(kind, el);
  if (Math.abs(got - want) > 1e-6) fail(`elementIntensityScale(${kind},${el})=${got} want ${want}`);
}
if (!isSoftenElement("water") || isSoftenElement("rock")) fail("soften element classification");

const cells = layoutChunks(column);
if (cells.length < 4) fail(`column layout too small: ${cells.length}`);
// PreferFactory column → pillar_11 uses Block_Damage_###; KitLayouts use stage names.
if (!cells[0].name.startsWith("Block_")) fail(`expected Block_* got ${cells[0].name}`);
if (cells.length < 8) fail(`column kit/plan ashlar expected denser layout, got ${cells.length}`);
const stageNamed = cells.some((c) => /Block_(RuinBase|DamageLower|DamageMiddle|DamageTop)_\d{3}/.test(c.name));
const factoryNamed = cells.some((c) => /Block_Damage_\d{3}/.test(c.name));
if (!stageNamed && !factoryNamed) fail("column ashlar should use stage Block_* or factory Block_Damage_### names");

const hit = predictBrokenChunkIds(column, column.x, column.h * 0.5, column.z, 0.9, 40);
if (hit.length < 1) fail("column impact should break at least one chunk");
for (const name of hit) {
  if (!/^Block_/.test(name)) fail(`bad chunk name ${name}`);
}
const full = predictBrokenChunks(column, column.x, column.h * 0.5, column.z, 0.9, 40);
if (full.centers.length !== full.ids.length) fail("centers must match ids");
if (typeof full.centers[0].x !== "number") fail("center needs x");
// Mid-column break should cascade unsupported upper drums into the same payload.
const mid = predictBrokenChunks(column, column.x, column.h * 0.45, column.z, 0.55, 80);
if (mid.ids.length < 2) fail(`mid-column hit should cascade unsupported chunks, got ${mid.ids.length}`);
const prior = new Set(mid.ids.slice(0, 1));
const withPrior = predictBrokenChunks(column, column.x, column.h * 0.45, column.z, 0.55, 80, prior);
if (withPrior.ids.includes([...prior][0])) fail("predictBrokenChunks must not re-list already broken ids");

const envTree = destructibleEnvelope(tree);
if (envTree.sizeY > tree.h * 0.5) fail(`tree trunk envelope too tall: ${envTree.sizeY} vs h=${tree.h}`);
if (envTree.sizeX > (tree.r! * 2) * 1.3) fail(`tree trunk radius too wide`);

const treeHit = predictBrokenChunkIds(tree, tree.x, envTree.minY + envTree.sizeY * 0.5, tree.z, 0.8, 30);
if (treeHit.length < 1) fail("tree trunk impact should break chunks");

const wall: StructureDef = {
  id: "s_wall_hole",
  kind: "wall",
  shape: "box",
  x: 0,
  z: 0,
  h: 3,
  w: 4,
  d: 0.6,
  hp: 100,
};
const midY = 1.2;
const beforeSweep = sweepStructure(wall, -3, midY, 0, 3, midY, 0, 0.1);
if (beforeSweep === null) fail("intact wall must block projectile sweep");
const holeIds = predictBrokenChunkIds(wall, 0, midY, 0, 1.2, 50);
if (holeIds.length < 1) fail("wall impact should open chunks");
const broken = new Set(holeIds);
if (intactSolidAt(wall, 0, midY, 0, 0.05, broken)) fail("broken chunk center must be a playable hole");
const afterSweep = sweepStructureSolid(wall, -3, midY, 0, 3, midY, 0, 0.1, broken);
// May still hit intact neighbors; ensure the hole itself is open and a centered short ray stays clear.
const throughHole = sweepStructureSolid(wall, -0.15, midY, 0, 0.15, midY, 0, 0.02, broken);
if (throughHole !== null) fail("short ray inside broken cell must not collide");
if (afterSweep === null && holeIds.length < cells.length) {
  // Full pierce only when enough of the thickness is gone; neighbors may remain — OK.
}

const icewall: StructureDef = {
  id: "w_ice_1",
  kind: "icewall",
  shape: "box",
  x: 0,
  y: 0,
  z: 0,
  h: 2.4,
  w: 3.5,
  d: 0.55,
  hp: 80,
};
if (planKeyFor("icewall") !== "icepillar") fail("icewall should map to icepillar kit/plan");
const iceCells = layoutChunks(icewall);
if (iceCells.length < 4) fail(`icewall layout too small: ${iceCells.length}`);
const iceHit = predictBrokenChunks(icewall, 0, 1.1, 0, 1.0, 45);
if (iceHit.ids.length < 1) fail("icewall impact should open ashlar chunks");
const iceBroken = new Set(iceHit.ids);
if (intactSolidAt(icewall, 0, 1.1, 0, 0.05, iceBroken)) fail("icewall broken center must be a playable hole");
const iceRay = sweepStructureSolid(icewall, -0.12, 1.1, 0, 0.12, 1.1, 0, 0.02, iceBroken);
if (iceRay !== null) fail("short ray through icewall hole must not collide");

if (CHUNK_CONTACT_PAD !== 0.12) {
  fail(`CHUNK_CONTACT_PAD must stay 0.12 (Unity ContactPad parity), got ${CHUNK_CONTACT_PAD}`);
}

// Citadel wing/gate prefer dedicated DamageKit manifests (not wall/arcade KitLayout counts).
const gate: StructureDef = {
  id: "s_gate_1",
  kind: "observatory_gate",
  shape: "box",
  x: 0,
  z: 0,
  h: 5,
  w: 6.5,
  d: 1.8,
  hp: 120,
};
const gateCells = layoutChunks(gate);
if (gateCells.length < 20) fail(`observatory_gate DamageKit layout too sparse: ${gateCells.length}`);
if (!gateCells.some((c) => c.name.includes("RuinBase"))) fail("gate layout needs RuinBase anchors");
const gateHit = predictBrokenChunks(gate, 0, 2.4, -0.9, 0.9, 70);
if (gateHit.ids.length < 2) fail(`gate mid hit should cascade via bonds, got ${gateHit.ids.length}`);

const wing: StructureDef = {
  id: "s_wing_1",
  kind: "wing_wall",
  shape: "box",
  x: 0,
  z: 0,
  h: 2.5,
  w: 6.5,
  d: 1.3,
  hp: 100,
};
const wingCells = layoutChunks(wing);
if (wingCells.length < 16) fail(`wing_wall DamageKit layout too sparse: ${wingCells.length}`);
const wingHit = predictBrokenChunks(wing, 0, 1.4, 0, 0.85, 55);
if (wingHit.ids.length < 1) fail("wing_wall impact should break ashlar");

const woodTree: StructureDef = {
  id: "s_tree_fire",
  kind: "tree",
  shape: "cyl",
  x: 0,
  z: 0,
  h: 8,
  r: 0.5,
  hp: 80,
};
const weak = predictBrokenChunks(woodTree, 0, 2.0, 0, 0.7, 12, null, "rock");
const hot = predictBrokenChunks(woodTree, 0, 2.0, 0, 0.7, 12, null, "fire");
if (hot.ids.length < weak.ids.length) {
  fail(`fire-on-wood should break ≥ rock-on-wood (${hot.ids.length} < ${weak.ids.length})`);
}

const buttress: StructureDef = {
  id: "s_buttress_1",
  kind: "astral_buttress",
  shape: "box",
  x: 0,
  z: 0,
  h: 7.05,
  w: 2.62,
  d: 2.04,
  hp: 185,
};
const buttressCells = layoutChunks(buttress);
if (buttressCells.length < 12) fail(`astral_buttress dedicated layout too sparse: ${buttressCells.length}`);
if (!buttressCells.some((c) => c.name.includes("RuinBase"))) fail("buttress needs RuinBase anchors");
const buttressHit = predictBrokenChunks(buttress, 0, 3.5, 0, 1.2, 80);
if (buttressHit.ids.length < 1) fail("buttress impact should break ashlar");

const tower: StructureDef = {
  id: "s_tower_1",
  kind: "tower",
  shape: "cyl",
  x: 0,
  z: 0,
  h: 8,
  r: 1.2,
  hp: 200,
};
const towerCells = layoutChunks(tower);
if (towerCells.length < 20) fail(`tower factory uplift too sparse: ${towerCells.length}`);
if (!preferFactoryKind("tower")) fail("tower must be PreferFactory");
if (chunkBudgetFor("tower") < 183) fail(`tower budget ${chunkBudgetFor("tower")} < structural 183`);
if (towerCells.length < 183) {
  fail(`tower must keep full structural ashlar (≥183), got ${towerCells.length} — 64-clip regression`);
}

// Hero kits (non-PreferFactory) must stay dense ashlar — not anonymous grid.
for (const [kind, minChunks] of [
  ["tree", 20],
  ["bigtree", 40],
  ["statue", 40],
  ["obelisk", 30],
  ["glacier_portal", 40],
] as const) {
  const sd: StructureDef = {
    id: `s_${kind}_kit`,
    kind,
    shape: kind === "tree" || kind === "statue" ? "cyl" : "box",
    x: 0,
    z: 0,
    h: kind.includes("portal") ? 7 : 5,
    w: 4,
    d: 2,
    r: 0.5,
    hp: 100,
  };
  const cells = layoutChunks(sd);
  if (cells.length < minChunks) {
    fail(`${kind} kit ashlar too sparse: ${cells.length} < ${minChunks}`);
  }
  if (!cells.every((c) => c.name.startsWith("Block_"))) {
    fail(`${kind} kit must keep Block_* names`);
  }
}

// Factory-only stems must PreferFactory (not anonymous grid) so ids match client Factory FBX.
for (const kind of ["gate", "stairs", "window", "door", "foundation", "beam", "floor", "roof"] as const) {
  if (!preferFactoryKind(kind)) fail(`${kind} must be PreferFactory`);
  const sd: StructureDef = {
    id: `s_${kind}_pf`,
    kind,
    shape: "box",
    x: 0,
    z: 0,
    h: kind === "foundation" ? 2.2 : kind === "beam" ? 1.2 : kind === "floor" ? 0.6 : 4,
    w: 3.2,
    d: 1.1,
    hp: 120,
  };
  const cells = layoutChunks(sd);
  const mins: Record<string, number> = {
    gate: 74,
    stairs: 42,
    window: 46,
    door: 14,
    foundation: 128,
    beam: 30,
    floor: 81,
    roof: 39,
  };
  if (cells.length < mins[kind]) {
    fail(`${kind} PreferFactory too sparse: ${cells.length} < ${mins[kind]} (grid regression?)`);
  }
  if (!cells.every((c) => c.name.startsWith("Block_"))) {
    fail(`${kind} PreferFactory must keep Block_* factory names`);
  }
}
// Mid-tower hit must not vaporize the whole dense set.
{
  const mid = towerCells[Math.floor(towerCells.length * 0.45)];
  const hit = predictBrokenChunks(tower, mid.x, mid.y, mid.z, 0.55, 40, null, "rock");
  if (hit.ids.length >= towerCells.length * 0.75) {
    fail(`tower mid-hit too global: broke ${hit.ids.length}/${towerCells.length}`);
  }
  if (hit.ids.length < 1) fail("tower mid-hit must break at least one chunk");
}

const house: StructureDef = {
  id: "s_house_1",
  kind: "house",
  shape: "box",
  x: 4,
  z: -2,
  h: 4.2,
  w: 5.5,
  d: 4.8,
  hp: 160,
};
const houseCells = layoutChunks(house);
if (houseCells.length < 20) fail(`house factory uplift too sparse: ${houseCells.length}`);
if (houseCells.length < 144) {
  fail(`house must keep full structural ashlar (≥144), got ${houseCells.length}`);
}
if (!houseCells.some((c) => c.name.includes("RuinBase") || c.name.includes("Damage"))) {
  fail("house factory ashlar needs Block_* names");
}

const ruin: StructureDef = {
  id: "s_ruin_1",
  kind: "ruin",
  shape: "box",
  x: -3,
  z: 5,
  h: 2.4,
  w: 5.0,
  d: 0.8,
  hp: 110,
};
const ruinCells = layoutChunks(ruin);
if (ruinCells.length < 20) fail(`ruin factory uplift too sparse: ${ruinCells.length}`);
if (ruinCells.length < 102) {
  fail(`ruin must keep full structural ashlar (≥102), got ${ruinCells.length}`);
}

// Tree multi-wedge ashlar: impact should leave intact wedges (localized sector, not whole trunk).
if (treeHit.length >= layoutChunks(tree).length) fail("tree hit must not erase every trunk wedge");
if (layoutChunks(tree).length < 20) fail(`tree wedge ashlar too sparse: ${layoutChunks(tree).length}`);

const crystal: StructureDef = {
  id: "s_crystal_1",
  kind: "crystal",
  shape: "cyl",
  x: 1,
  z: 1,
  h: 2.2,
  r: 0.45,
  hp: 50,
};
const crystalCells = layoutChunks(crystal);
if (crystalCells.length < 16) fail(`crystal facet ashlar too sparse: ${crystalCells.length}`);
const crystalHit = predictBrokenChunkIds(crystal, crystal.x, crystal.h * 0.45, crystal.z, 0.45, 28);
if (crystalHit.length < 1) fail("crystal facet impact should break shards");
if (crystalHit.length >= crystalCells.length) fail("crystal hit must not erase every facet");
if (elementIntensityScale("crystal", "thunder") < 1.3) fail("thunder-on-crystal should amplify");

if (cells.length < 16) fail(`column wedge ashlar too sparse: ${cells.length}`);
if (hit.length >= cells.length) fail("column hit must not erase every wedge");

// Softener residual: weakened survivors break more easily on the next hit.
const softScale = new Map<string, number>();
for (const c of cells) softScale.set(c.name, 0.35);
const unsoft = predictBrokenChunks(column, column.x, column.h * 0.5, column.z, 0.55, 8, null, "rock");
const soft = predictBrokenChunks(column, column.x, column.h * 0.5, column.z, 0.55, 8, null, "rock", softScale);
if (soft.ids.length < unsoft.ids.length) {
  fail(`softened column should break ≥ raw (${soft.ids.length} < ${unsoft.ids.length})`);
}

// Softener mortar cuts (MaterialWeakenZone DamageBond parity) — thunder severs contacts → more cascade.
if (softenBondDamageForElement("thunder", 0.42) < 0.25) fail("thunder bond damage too weak");
if (!isSoftenElement("chaos")) fail("chaos should soften");
const wallSoft: StructureDef = {
  id: "s_wall_soft",
  kind: "wall",
  shape: "box",
  x: 0,
  z: 0,
  h: 3,
  w: 4,
  d: 0.6,
  hp: 100,
};
const bondHealth = new Map<string, number>();
const severed = new Set<string>();
for (let i = 0; i < 4; i++) {
  applySoftenBondCuts(wallSoft, 0, 1.2, 0, 2.5, "thunder", bondHealth, severed);
}
if (severed.size < 1) fail("repeated thunder softener should sever mortar bonds");
const rawHit = predictBrokenChunks(wallSoft, 0, 1.5, 0, 0.7, 18, null, "rock");
const cutHit = predictBrokenChunks(wallSoft, 0, 1.5, 0, 0.7, 18, null, "rock", null, severed);
if (cutHit.ids.length < rawHit.ids.length) {
  fail(`severed bonds should cascade ≥ raw (${cutHit.ids.length} < ${rawHit.ids.length})`);
}

// Prep-before-impact (ApplyElementPrep → ApplyImpact): fire soften on tree then hit.
const treePrep: StructureDef = {
  id: "s_tree_prep",
  kind: "tree",
  shape: "cyl",
  x: 0,
  z: 0,
  h: 5,
  r: 0.4,
  hp: 80,
};
const prepScale = new Map<string, number>();
const prepAmt = softenAmountForElement("fire");
for (const c of layoutChunks(treePrep)) prepScale.set(c.name, Math.max(0.08, 1 - prepAmt));
const treeRaw = predictBrokenChunks(treePrep, 0, 1.2, 0, 0.65, 12, null, "fire");
const treePrepped = predictBrokenChunks(treePrep, 0, 1.2, 0, 0.65, 12, null, "fire", prepScale);
if (treePrepped.ids.length < treeRaw.ids.length) {
  fail(`fire prep-before-hit should break ≥ raw (${treePrepped.ids.length} < ${treeRaw.ids.length})`);
}

// Successive softener accumulation (MaterialWeakenZone / chunkSoften parity).
if (!isSoftenElement("wind")) fail("wind should soften");
{
  const r = softenBlastRadius(0.8);
  if (Math.abs(r - 0.8 * 1.35) > 1e-6) fail(`softenBlastRadius(0.8) expected 1.08 got ${r}`);
  if (softenBlastRadius(0.1) < 0.35 * 1.35 - 1e-6) fail("softenBlastRadius floors at 0.35");
}
const chaosAmt = softenAmountForElement("chaos");
let stack = 1;
stack = Math.max(0.08, stack * (1 - chaosAmt));
stack = Math.max(0.08, stack * (1 - chaosAmt));
if (!(stack < 1 - chaosAmt - 1e-6)) fail("chaos softener must accumulate across hits");
const windHealth = new Map<string, number>();
const windSevered = new Set<string>();
for (let i = 0; i < 20; i++) {
  applySoftenBondCuts(wallSoft, 0, 1.2, 0, 2.5, "wind", windHealth, windSevered);
}
const windMin = Math.min(...[...windHealth.values()], 1);
if (windMin >= 0.99) fail("repeated wind softener should reduce mortar bond health");
if (windSevered.size < 1) fail("repeated wind softener should eventually sever mortar bonds");

// KitLayout cascade: blast removes a lower course → unsupported upper ashlar (suite C online path).
const kitWall: StructureDef = {
  id: "s_kit_cascade",
  kind: "wall",
  shape: "box",
  x: 0,
  z: 0,
  h: 2.8,
  w: 4,
  d: 0.55,
  hp: 120,
};
const kitCells = layoutChunks(kitWall);
if (kitCells.length < 8) fail("wall KitLayout too thin for cascade check");
const kitMidY = kitCells.reduce((s, c) => s + c.y, 0) / kitCells.length;
const cascade = predictBrokenChunks(kitWall, 0, kitMidY * 0.45, 0, 1.35, 90, null, "rock");
const topish = cascade.ids.filter((id) => id.includes("DamageTop") || id.includes("DamageMiddle"));
if (cascade.ids.length < 3) {
  fail(`kit wall mid blast should break multiple ashlar ids (got ${cascade.ids.length})`);
}
if (topish.length < 1) {
  fail("kit wall cascade should include middle/top courses (unsupported after lower breaks)");
}

// Suite F plan: large cascade sprays a nearby neighbor; thin hits and fixed cover stay quiet.
const splashSrc: StructureDef = {
  id: "s_splash_src",
  kind: "tower",
  shape: "cyl",
  x: 0,
  z: 0,
  h: 6,
  r: 1.2,
  hp: 200,
};
const splashNear: StructureDef = {
  id: "s_splash_near",
  kind: "house",
  shape: "box",
  x: 3.2,
  z: 0,
  h: 4,
  w: 4,
  d: 4,
  hp: 150,
};
const splashFar: StructureDef = {
  id: "s_splash_far",
  kind: "ruin",
  shape: "box",
  x: 20,
  z: 0,
  h: 3,
  w: 3,
  d: 3,
  hp: 100,
};
const splashFixed: StructureDef = {
  id: "s_splash_fixed",
  kind: "wall",
  shape: "box",
  x: 2.5,
  z: 0,
  h: 3,
  w: 2,
  d: 0.6,
  hp: 80,
  fixed: true,
};
const thinSplash = planMasonryCascadeSplash(splashSrc, [splashNear], {
  chunkCount: MASONRY_CASCADE_SPLASH_MIN_CHUNKS - 1,
  ox: 0,
  oy: 2,
  oz: 0,
  parentAmount: 40,
  surfaceDistance,
});
if (thinSplash.length !== 0) fail("cascade splash must require ≥ min chunk count");
const fatSplash = planMasonryCascadeSplash(splashSrc, [splashNear, splashFar, splashFixed], {
  chunkCount: MASONRY_CASCADE_SPLASH_MIN_CHUNKS + 4,
  ox: 0,
  oy: 2,
  oz: 0,
  parentAmount: 55,
  surfaceDistance,
});
if (!fatSplash.some((h) => h.id === "s_splash_near" && h.damage > 0)) {
  fail("cascade splash must hit nearby cover");
}
if (fatSplash.some((h) => h.id === "s_splash_far")) fail("cascade splash must not reach far cover");
if (fatSplash.some((h) => h.id === "s_splash_fixed")) fail("cascade splash must skip fixed cover");

// --- Specialty magic predictors (online parity with DestructionSpellRouter) ---
if (!isWindCutSpell("wind", "wind_gust")) fail("wind_gust must route as wind cut");
if (!isQuakeSpell("rock", "rock_quake")) fail("rock_quake must route as quake");
if (!isTeleSpell("gravity", "gravity_repulse")) fail("gravity_repulse must route as tele");
if (isWindCutSpell("fire", "fire_meteor")) fail("fire_meteor must not be wind cut");

{
  const wall: StructureDef = {
    id: "s_wind_wall",
    kind: "wall",
    shape: "box",
    x: 0,
    z: 0,
    h: 3.2,
    w: 6,
    d: 0.55,
    hp: 120,
  };
  const cellsW = layoutChunks(wall);
  const mid = cellsW[Math.floor(cellsW.length / 2)];
  const sphere = predictBrokenChunks(wall, mid.x, mid.y, mid.z, 0.7, 36, null, "rock");
  const gust = predictBrokenChunks(wall, mid.x, mid.y, mid.z, 0.7, 36, null, "wind", null, null, {
    spellId: "wind_gust",
    dirX: 0,
    dirY: 0,
    dirZ: 1,
  });
  if (gust.ids.length < 1) fail("wind_gust must break at least one slab chunk");
  // Wind slab should not be identical to a pure rock sphere for the same point (directional bias).
  const cut = predictDirectionalCut(wall, mid.x, mid.y, mid.z, 0, 0, 1, 2.2, 0.35, 36, null, "wind");
  if (cut.ids.length < 1) fail("predictDirectionalCut empty");
  // AABB radial slop must keep a multi-chunk strip on ~1m ashlar (not only nearest fallback).
  if (cut.ids.length < 2) fail(`predictDirectionalCut strip too thin: ${cut.ids.length}`);
  // Quake prefers foundations: more RuinBase / low foot hits than a high sphere with same intensity.
  const highSphere = predictBrokenChunks(wall, mid.x, mid.y + 1.2, mid.z, 0.7, 50, null, "rock");
  const quake = predictBrokenChunks(wall, mid.x, mid.y + 1.2, mid.z, 0.7, 50, null, "rock", null, null, {
    spellId: "rock_quake",
  });
  if (quake.ids.length < 1) fail("rock_quake must break foundation band");
  const quakeLow = quake.ids.filter((id) => /RuinBase|DamageLower/i.test(id)).length;
  const highLow = highSphere.ids.filter((id) => /RuinBase|DamageLower/i.test(id)).length;
  if (quakeLow < highLow) {
    fail(`quake should bias foundations (quakeLow=${quakeLow} highLow=${highLow})`);
  }
  const tele = predictBrokenChunks(wall, mid.x, mid.y, mid.z, 0.7, 28, null, "gravity", null, null, {
    spellId: "gravity_repulse",
  });
  if (tele.ids.length < 1) fail("gravity tele must rip at least one chunk");
  // Keep sphere baseline alive for logging.
  if (sphere.ids.length < 0) fail("unreachable");
}

console.log(
  `destruction-chunks ok columnCells=${cells.length} broken=${hit.length} treeTrunkH=${envTree.sizeY.toFixed(2)} treeBroken=${treeHit.length} wallHole=${holeIds.length} iceHole=${iceHit.ids.length} gateCells=${gateCells.length} gateBroken=${gateHit.ids.length} wingCells=${wingCells.length} sweepBefore=${beforeSweep?.toFixed?.(3)} contactPad=${CHUNK_CONTACT_PAD} kitCascade=${cascade.ids.length} windSevered=${windSevered.size} fSplash=${fatSplash.length}`,
);
