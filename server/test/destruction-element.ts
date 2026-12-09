/**
 * struct_hit must carry SPELLS.element separately from spell id (kind/spellId).
 * Cataclysm/combat callers pass spell ids so clients can run DestructionSpellRouter softeners.
 */
import { SPELLS } from "../src/data.js";

function fail(msg: string): never {
  console.error("FAIL", msg);
  process.exit(1);
}

const cases: Array<{ id: string; element: string }> = [
  { id: "fire_meteor", element: "fire" },
  { id: "rock_quake", element: "rock" },
  { id: "water_wave", element: "water" },
  { id: "thunder_storm", element: "thunder" },
  { id: "wind_gust", element: "wind" },
  { id: "ice_nova", element: "ice" },
  { id: "gravity_repulse", element: "gravity" },
];

for (const c of cases) {
  const def = SPELLS.get(c.id);
  if (!def) fail(`missing spell ${c.id}`);
  if (def.element !== c.element) fail(`${c.id} element=${def.element} expected ${c.element}`);
  if (def.id === def.element) {
    // ok for some spells; mismatch cases must still resolve via SPELLS.get
  }
  // Mirror BrawlRoom resolution
  const spellId = def.id;
  const element = SPELLS.get(c.id)?.element ?? c.id;
  if (spellId !== c.id || element !== c.element) {
    fail(`resolution mismatch for ${c.id}: spellId=${spellId} element=${element}`);
  }
}

const rock = SPELLS.get("rock");
if (!rock) fail("missing rock");
if (rock.element !== "rock") fail("rock element should be rock");

console.log(
  "destruction-element PASS",
  cases.map((c) => `${c.id}→${c.element}`).join(" "),
);
