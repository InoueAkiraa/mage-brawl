//
// THIS FILE HAS BEEN GENERATED AUTOMATICALLY
// DO NOT CHANGE IT MANUALLY UNLESS YOU KNOW WHAT YOU'RE DOING
//
// GENERATED USING @colyseus/schema 5.0.52
//

namespace BrawlArcano.Networking.Generated {
	public partial class BrawlState : global::Colyseus.Schema.Schema {
#if UNITY_5_3_OR_NEWER
		[global::UnityEngine.Scripting.Preserve]
#endif
		public BrawlState() { }

		[global::Colyseus.Schema.Type(0, "string")]
		public string phase = "lobby";

		[global::Colyseus.Schema.Type(1, "string")]
		public string mode = "ffa";

		[global::Colyseus.Schema.Type(2, "string")]
		public string host = "";

		[global::Colyseus.Schema.Type(3, "string")]
		public string arena = "island";

		[global::Colyseus.Schema.Type(4, "number")]
		public double clock = 0;

		[global::Colyseus.Schema.Type(5, "number")]
		public double timeLeft = 0;

		[global::Colyseus.Schema.Type(6, "uint8")]
		public byte targetScore = 10;

		[global::Colyseus.Schema.Type(7, "uint16")]
		public ushort scoreA = 0;

		[global::Colyseus.Schema.Type(8, "uint16")]
		public ushort scoreB = 0;

		[global::Colyseus.Schema.Type(9, "string")]
		public string winner = "";

		[global::Colyseus.Schema.Type(10, "map", typeof(global::Colyseus.Schema.MapSchema<Player>))]
		public global::Colyseus.Schema.MapSchema<Player> players = new global::Colyseus.Schema.MapSchema<Player>();

		[global::Colyseus.Schema.Type(11, "map", typeof(global::Colyseus.Schema.MapSchema<Projectile>))]
		public global::Colyseus.Schema.MapSchema<Projectile> projectiles = new global::Colyseus.Schema.MapSchema<Projectile>();

		[global::Colyseus.Schema.Type(12, "map", typeof(global::Colyseus.Schema.MapSchema<Zone>))]
		public global::Colyseus.Schema.MapSchema<Zone> zones = new global::Colyseus.Schema.MapSchema<Zone>();

		[global::Colyseus.Schema.Type(13, "map", typeof(global::Colyseus.Schema.MapSchema<StructureState>))]
		public global::Colyseus.Schema.MapSchema<StructureState> structures = new global::Colyseus.Schema.MapSchema<StructureState>();

		[global::Colyseus.Schema.Type(14, "map", typeof(global::Colyseus.Schema.MapSchema<IceWall>))]
		public global::Colyseus.Schema.MapSchema<IceWall> walls = new global::Colyseus.Schema.MapSchema<IceWall>();

		[global::Colyseus.Schema.Type(15, "string")]
		public string cataclysm = "";

		[global::Colyseus.Schema.Type(16, "string")]
		public string cataclysmOwner = "";

		[global::Colyseus.Schema.Type(17, "number")]
		public double cataclysmStart = 0;

		[global::Colyseus.Schema.Type(18, "number")]
		public double cataclysmEnd = 0;

		[global::Colyseus.Schema.Type(19, "number")]
		public double gravityMult = 1;

		[global::Colyseus.Schema.Type(20, "number")]
		public double frictionMult = 1;

		[global::Colyseus.Schema.Type(21, "map", typeof(global::Colyseus.Schema.MapSchema<CataclysmMark>))]
		public global::Colyseus.Schema.MapSchema<CataclysmMark> marks = new global::Colyseus.Schema.MapSchema<CataclysmMark>();
	}
}
