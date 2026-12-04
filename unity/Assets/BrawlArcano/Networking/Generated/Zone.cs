//
// THIS FILE HAS BEEN GENERATED AUTOMATICALLY
// DO NOT CHANGE IT MANUALLY UNLESS YOU KNOW WHAT YOU'RE DOING
//
// GENERATED USING @colyseus/schema 5.0.52
//

namespace BrawlArcano.Networking.Generated {
	public partial class Zone : global::Colyseus.Schema.Schema {
#if UNITY_5_3_OR_NEWER
		[global::UnityEngine.Scripting.Preserve]
#endif
		public Zone() { }

		[global::Colyseus.Schema.Type(0, "string")]
		public string kind = "";

		[global::Colyseus.Schema.Type(1, "string")]
		public string owner = "";

		[global::Colyseus.Schema.Type(2, "uint8")]
		public byte team = 0;

		[global::Colyseus.Schema.Type(3, "number")]
		public double x = 0;

		[global::Colyseus.Schema.Type(4, "number")]
		public double y = 0;

		[global::Colyseus.Schema.Type(5, "number")]
		public double z = 0;

		[global::Colyseus.Schema.Type(6, "number")]
		public double radius = 1;

		[global::Colyseus.Schema.Type(7, "number")]
		public double ttl = 1;
	}
}
