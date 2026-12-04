//
// THIS FILE HAS BEEN GENERATED AUTOMATICALLY
// DO NOT CHANGE IT MANUALLY UNLESS YOU KNOW WHAT YOU'RE DOING
//
// GENERATED USING @colyseus/schema 5.0.52
//

namespace BrawlArcano.Networking.Generated {
	public partial class Projectile : global::Colyseus.Schema.Schema {
#if UNITY_5_3_OR_NEWER
		[global::UnityEngine.Scripting.Preserve]
#endif
		public Projectile() { }

		[global::Colyseus.Schema.Type(0, "string")]
		public string kind = "";

		[global::Colyseus.Schema.Type(1, "string")]
		public string owner = "";

		[global::Colyseus.Schema.Type(2, "number")]
		public double x = 0;

		[global::Colyseus.Schema.Type(3, "number")]
		public double y = 0;

		[global::Colyseus.Schema.Type(4, "number")]
		public double z = 0;

		[global::Colyseus.Schema.Type(5, "number")]
		public double vx = 0;

		[global::Colyseus.Schema.Type(6, "number")]
		public double vy = 0;

		[global::Colyseus.Schema.Type(7, "number")]
		public double vz = 0;

		[global::Colyseus.Schema.Type(8, "number")]
		public double landX = 0;

		[global::Colyseus.Schema.Type(9, "number")]
		public double landY = 0;

		[global::Colyseus.Schema.Type(10, "number")]
		public double landZ = 0;
	}
}
