// Deterministic server combat tests: exercise the production room's private simulation,
// without a clock, clients or network trust shortcuts exposed by gameplay.
import assert from "node:assert/strict";
import { BrawlRoom, resolveLoadout } from "../src/BrawlRoom.js";
import { SPELLS, ELEMENTS, COMBAT, ULTIMATES } from "../src/data.js";

const room = new BrawlRoom() as any;
const events: {kind:string,data:any}[] = [];
room.broadcast = (kind:string,data:any)=>events.push({kind,data});
room.setArena("island");
room.addPlayer("a","A",false,resolveLoadout(["ice_freeze","fire","water"]),"meteorfall");
room.addPlayer("b","B",false,resolveLoadout([]),"astral_shift");
room.addPlayer("c","C",false,resolveLoadout([]),"frost_age");
const a=room.state.players.get("a"),b=room.state.players.get("b"),c=room.state.players.get("c");
const m=room.meta.get("a");
function hit(id:string,by="a",damage?:number,control=true){
  const spell=SPELLS.get(id)!;
  room.spellHit("b",b,spell,damage??spell.damage??0,by,1,control);
}
function resetB(){
  b.hp=100;b.alive=true;b.burn=0;b.wet=0;b.stun=0;b.frozen=0;b.slow=0;b.slowMult=1;b.shield=0;
  const bm=room.meta.get("b");bm.burnDps=0;bm.burnBy="";bm.controlUntil=-99;bm.dotTimer=0;
}
assert.equal(resolveLoadout(["fire_meteor","fire_fan","not_real"]).length,ELEMENTS.length);
for(const spell of SPELLS.values())assert(spell.cost>0 && spell.cooldown>=COMBAT.castRecovery);
resetB();
hit("fire");
assert.equal(b.hp,88);assert.equal(b.burn,3);assert.equal(room.meta.get("b").burnBy,"a");
hit("water");
assert.equal(b.burn,0);assert.equal(b.wet,COMBAT.wetTime);
const hp=b.hp;hit("thunder");
assert.equal(hp-b.hp,17+COMBAT.wetThunderBonus);assert.equal(b.wet,0);
const stun=b.stun;hit("thunder_chain");assert.equal(b.stun,stun,"no overlapping stun");
room.time+=COMBAT.controlImmunity+1;
resetB();
hit("water");hit("ice");
assert.equal(b.frozen,COMBAT.wetFreezeTime);assert.equal(b.slowMult,.65);
hit("fire");assert.equal(b.frozen,0);assert.equal(b.stun,0);assert.equal(b.slow,0);
resetB();hit("water");hit("fire");
assert.equal(b.wet,0);assert.equal(room.meta.get("b").burnDps,3*COMBAT.wetBurnMultiplier);
room.cleanse("b",b);assert.equal(b.burn,0);assert.equal(b.wet,0);
resetB();hit("fire_fan");const burn=b.burn;hit("fire_fan","a",6,false);assert.equal(b.burn,burn);assert.equal(b.hp,88);
resetB();
a.x=19;a.y=0;a.z=5;b.x=-20;b.z=-5;b.y=0;c.x=-21;c.z=6;c.y=0;
room.time+=5;
m.castAt=-99;a.mana=100;
assert(room.cast("a",a,"fire",21,1,5));
assert.equal(room.cast("a",a,"water",21,1,5),false,"global recovery blocks slot spam");
room.time+=COMBAT.castRecovery+.1;
assert(room.cast("a",a,"water",21,1,5));
// Wall on actual open island pavement, target center validated.
room.time+=5;a.mana=100;a.x=17;a.z=6;
assert(room.cast("a",a,"ice_freeze",21,0,6));
assert.equal(room.state.walls.size,1);
const [wallId,wall]=[...room.state.walls.entries()][0];
assert(room.coverBetween(17,1.2,6,25,1.2,6),"wall blocks LOS");
room.damageWall(wallId,20,"ice");
assert.equal(wall.hp,45);
room.damageWall(wallId,30,"fire");
assert.equal(room.state.walls.size,0);
assert(room.cast("a",a,"ice_freeze",100,0,100)===false,"cooldown denies repeated wall");
room.time+=10;a.mana=100;
assert.equal(room.buildWall("a",a,SPELLS.get("ice_freeze"),1,0,30),true);
room.updateWalls(7);
assert.equal(room.state.walls.size,0);

// All three ultimates: earn from scored enemy kills only, never from lobby; one use;
// mark warning is state, weather changes only after warning; owner and ally safe.
room.state.phase="lobby";
a.ultCharge=0;room.kill("b",b,"a","fire");assert.equal(a.ultCharge,0);
room.state.phase="playing";room.state.timeLeft=180;
a.kills=0;room.state.targetScore=100;
for(let i=0;i<COMBAT.ultimateKills;i++){b.alive=true;b.hp=100;room.kill("b",b,"a","fire");}
assert.equal(a.ultCharge,COMBAT.ultimateKills);
for(const ult of ULTIMATES.values()){
  a.ultimate=ult.id;a.ultUsed=false;a.ultCharge=COMBAT.ultimateKills;a.alive=true;a.stun=0;
  resetB();b.x=18;b.z=-9;b.y=0;
  c.x=18;c.z=-9;c.y=0;c.team=a.team;c.hp=100;c.alive=true;
  room.time+=20;room.state.timeLeft=180;
  assert.equal(room.activateUltimate("a",a),true,ult.id);
  assert.equal(a.ultUsed,true);assert.equal(a.ultCharge,0);
  assert.equal(room.activateUltimate("a",a),"used");
  assert(room.state.marks.size>0);
  const first=[...room.state.marks.values()][0];b.x=first.x;b.y=first.y;b.z=first.z;c.x=b.x;c.y=b.y;c.z=b.z;
  room.updateCataclysm();assert.equal(b.hp,100,"warning cannot hurt");
  room.time=room.state.cataclysmStart+.01;room.updateCataclysm();
  assert(b.hp<100,ult.id+" impact deals damage");
  assert.equal(c.hp,100,"friendly fire forbidden in cataclysm");
  assert.equal(room.state.gravityMult,ult.gravityMult??1);
  assert.equal(room.state.frictionMult,ult.frictionMult??1);
  assert(events.some(e=>e.kind==="cataclysm_impact"&&e.data.id===ult.id));
  room.time=room.state.cataclysmEnd+.1;room.updateCataclysm();
  assert.equal(room.state.cataclysm,"");assert.equal(room.state.marks.size,0);
  assert.equal(room.state.gravityMult,1);assert.equal(room.state.frictionMult,1);
  assert.equal(room.activateUltimate("a",a),"used");
}
// Charged human keeps the ritual slot: bots must not fire while that charge is ready.
room.state.phase="playing";room.state.timeLeft=180;room.clearCataclysm();
a.ultUsed=false;a.ultCharge=COMBAT.ultimateKills;a.alive=true;a.stun=0;a.bot=false;
b.bot=true;c.bot=true; // a remains the only human seat in this fixture
room.bots.set("b",{vx:0,vy:0,vz:0,onGround:true,strafe:1,strafeTimer:0,castTimer:1,hopUntil:0,ultReadyAt:room.time-10});
const brain=room.bots.get("b");
b.ultCharge=COMBAT.ultimateKills;b.ultUsed=false;b.alive=true;b.stun=0;
for(let i=0;i<20;i++)room.updateBot("b",b,brain,1);
assert.equal(room.state.cataclysm,"","bot must yield while a charged human can still press R");
a.ultCharge=0;
for(let i=0;i<80 && !room.state.cataclysm;i++)room.updateBot("b",b,brain,1);
assert.equal(room.state.cataclysm,b.ultimate,"bot may invoke after the human no longer holds a ready charge");
console.log("COMBAT BALANCE PASS — reactions, cooldown, actual cover, charge, all 3 cataclysms, team protection, bot yield and resets");
process.exit(0);
