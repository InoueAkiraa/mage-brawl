import { defineServer, defineRoom } from "colyseus";
import { BrawlRoom } from "./BrawlRoom.js";

const port = Number(process.env.PORT) || 2567;

// One room type; matchmaking keeps FFA and 2v2 players apart through the "mode" option.
const server = defineServer({
  rooms: {
    brawl: defineRoom(BrawlRoom).filterBy(["mode"]),
  },
});

server.listen(port).then(() => {
  console.log(`[mage-brawl] Colyseus listening on ws://localhost:${port}`);
});
