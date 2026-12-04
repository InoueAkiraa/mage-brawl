//
// THIS FILE HAS BEEN GENERATED AUTOMATICALLY
// DO NOT CHANGE IT MANUALLY UNLESS YOU KNOW WHAT YOU'RE DOING
//
// GENERATED USING @colyseus/schema 5.0.52
//

namespace BrawlArcano.Networking.Generated {
	public partial class CataclysmMark : global::Colyseus.Schema.Schema {
#if UNITY_5_3_OR_NEWER
		[global::UnityEngine.Scripting.Preserve]
#endif
		public CataclysmMark() { }

		[global::Colyseus.Schema.Type(0, "number")]
		public double x = 0;

		[global::Colyseus.Schema.Type(1, "number")]
		public double y = 0;

		[global::Colyseus.Schema.Type(2, "number")]
		public double z = 0;

		[global::Colyseus.Schema.Type(3, "number")]
		public double radius = 3;

		[global::Colyseus.Schema.Type(4, "number")]
		public double at = 0;

		[global::Colyseus.Schema.Type(5, "string")]
		public string kind = "";
	}
}
