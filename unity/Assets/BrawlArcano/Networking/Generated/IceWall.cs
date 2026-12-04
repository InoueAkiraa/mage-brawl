//
// THIS FILE HAS BEEN GENERATED AUTOMATICALLY
// DO NOT CHANGE IT MANUALLY UNLESS YOU KNOW WHAT YOU'RE DOING
//
// GENERATED USING @colyseus/schema 5.0.52
//

namespace BrawlArcano.Networking.Generated {
	public partial class IceWall : global::Colyseus.Schema.Schema {
#if UNITY_5_3_OR_NEWER
		[global::UnityEngine.Scripting.Preserve]
#endif
		public IceWall() { }

		[global::Colyseus.Schema.Type(0, "string")]
		public string owner = "";

		[global::Colyseus.Schema.Type(1, "number")]
		public double x = 0;

		[global::Colyseus.Schema.Type(2, "number")]
		public double y = 0;

		[global::Colyseus.Schema.Type(3, "number")]
		public double z = 0;

		[global::Colyseus.Schema.Type(4, "number")]
		public double ry = 0;

		[global::Colyseus.Schema.Type(5, "number")]
		public double w = 4.8;

		[global::Colyseus.Schema.Type(6, "number")]
		public double h = 2.9;

		[global::Colyseus.Schema.Type(7, "number")]
		public double d = 0.75;

		[global::Colyseus.Schema.Type(8, "number")]
		public double hp = 52;

		[global::Colyseus.Schema.Type(9, "number")]
		public double maxHp = 52;

		[global::Colyseus.Schema.Type(10, "number")]
		public double ttl = 6;
	}
}
