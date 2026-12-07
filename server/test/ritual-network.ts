// Real Colyseus clients, normal protocol: earn 3 ring-outs, place/break cover, invoke the actual ritual.
import assert from "node:assert/strict";
process.env.PORT="2598";
await import("../src/index.js");
const {Client}=await import("@colyseus/sdk");
const delay=(n:number)=>new Promise(r=>setTimeout(r,n));
await delay(350);
const endpoint="ws://localhost:2598";
const client=new Client(endpoint),client2=new Client(endpoint);
const a:any=await client.joinOrCreate("brawl",{name:"Ritualista",mode:"ffa",ultimate:"astral_shift",loadout:["ice_freeze","fire","water"]});
const b:any=await client2.joinById(a.roomId,{name:"Rival",mode:"ffa"});
for(const room of [a,b])for(const kind of ["impact","hit","kill","knock","respawn","heal","struct_hit","struct_break","match_end","cast_rejected","ritual_rejected","reaction","wall_placed","wall_break","cataclysm","cataclysm_impact"])room.onMessage(kind,()=>{});
const until=async(fn:()=>boolean,msg:string,ms=4000)=>{
  const end=Date.now()+ms;
  while(Date.now()<end){if(fn())return;await delay(45);}
  throw new Error(msg);
};
const pa=()=>a.state.players.get(a.sessionId);
const pb=()=>a.state.players.get(b.sessionId);
const place=(room:any,x:number,y:number,z:number)=>room.send("move",{x,y,z,ry:0});
await until(()=>a.state.players.size===2,"players");
assert.equal(pa().ultimate,"astral_shift");
place(a,17,0,6);place(b,25,0,6);await delay(130);
a.send("cast",{spell:"ice_freeze",x:21,y:0,z:6});
await until(()=>a.state.walls.size===1,"wall not synced");
assert.equal(b.state.walls.size,1);
const before=pb().hp;
await delay(450);
a.send("cast",{spell:"water",x:25,y:1.2,z:6});
await delay(650);
assert.equal(pb().hp,before,"wall blocked projectile");
a.send("cast",{spell:"fire",x:21,y:1.2,z:6});
await until(()=>a.state.walls.size===0,"fire did not melt wall");
await delay(450);
a.send("ultimate"); // Lobby / uncharged invocations must be refused.
await delay(160);
assert.equal(a.state.cataclysm,"");
a.send("start");await until(()=>a.state.phase==="playing","start",4500);
for(let i=0;i<3;i++){
  await until(()=>pb().alive,"respawn",4500);
  place(a,17,0,6);place(b,23,0,6);
  await delay(110);
  a.send("cast",{spell:"water",x:23,y:1.15,z:6});
  await until(()=>pb().wet>0,"water hit did not wet rival",2000);
  place(b,23,-16,6); // controlled test client reports its ring-out, as real local physics would.
  await until(()=>pa().ultCharge===i+1,"ring-out charge not awarded");
}
assert.equal(pa().kills,3);
a.send("ultimate");
await until(()=>a.state.cataclysm==="astral_shift","charged ritual not synced");
assert(pa().ultUsed);
assert(a.state.marks.size>0);
assert.equal(a.state.gravityMult,1,"warning first");
await until(()=>a.state.gravityMult<0.9,"active gravity multiplier",3500);
assert.equal(b.state.cataclysm,"astral_shift");
console.log("RITUAL NETWORK PASS — wall replicated, physical projectile blocked, melted, 3 real scored ring-outs, ritual state and gravity synced");
await b.leave();await a.leave();
process.exit(0);
