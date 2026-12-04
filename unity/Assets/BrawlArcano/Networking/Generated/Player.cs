//
// THIS FILE HAS BEEN GENERATED AUTOMATICALLY
// DO NOT CHANGE IT MANUALLY UNLESS YOU KNOW WHAT YOU'RE DOING
//
// GENERATED USING @colyseus/schema 5.0.52
//

namespace BrawlArcano.Networking.Generated {
	public partial class Player : global::Colyseus.Schema.Schema {
#if UNITY_5_3_OR_NEWER
		[global::UnityEngine.Scripting.Preserve]
#endif
		public Player() { }

		[global::Colyseus.Schema.Type(0, "string")]
		public string name = "";

		[global::Colyseus.Schema.Type(1, "number")]
		public double x = 0;

		[global::Colyseus.Schema.Type(2, "number")]
		public double y = 0;

		[global::Colyseus.Schema.Type(3, "number")]
		public double z = 0;

		[global::Colyseus.Schema.Type(4, "number")]
		public double ry = 0;

		[global::Colyseus.Schema.Type(5, "number")]
		public double hp = 100;

		[global::Colyseus.Schema.Type(6, "number")]
		public double mana = 100;

		[global::Colyseus.Schema.Type(7, "uint8")]
		public byte team = 0;

		[global::Colyseus.Schema.Type(8, "boolean")]
		public bool alive = true;

		[global::Colyseus.Schema.Type(9, "uint16")]
		public ushort kills = 0;

		[global::Colyseus.Schema.Type(10, "uint16")]
		public ushort deaths = 0;

		[global::Colyseus.Schema.Type(11, "string")]
		public string element = "fire";

		[global::Colyseus.Schema.Type(12, "uint16")]
		public ushort casts = 0;

		[global::Colyseus.Schema.Type(13, "number")]
		public double burn = 0;

		[global::Colyseus.Schema.Type(14, "number")]
		public double slow = 0;

		[global::Colyseus.Schema.Type(15, "number")]
		public double stun = 0;

		[global::Colyseus.Schema.Type(16, "number")]
		public double shield = 0;

		[global::Colyseus.Schema.Type(17, "number")]
		public double wet = 0;

		[global::Colyseus.Schema.Type(18, "number")]
		public double frozen = 0;

		[global::Colyseus.Schema.Type(19, "number")]
		public double slowMult = 1;

		[global::Colyseus.Schema.Type(20, "string")]
		public string slowKind = "";

		[global::Colyseus.Schema.Type(21, "string")]
		public string ultimate = "meteorfall";

		[global::Colyseus.Schema.Type(22, "uint8")]
		public byte ultCharge = 0;

		[global::Colyseus.Schema.Type(23, "boolean")]
		public bool ultUsed = false;

		[global::Colyseus.Schema.Type(24, "boolean")]
		public bool bot = false;
	}
}
