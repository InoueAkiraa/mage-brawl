//
// THIS FILE HAS BEEN GENERATED AUTOMATICALLY
// DO NOT CHANGE IT MANUALLY UNLESS YOU KNOW WHAT YOU'RE DOING
//
// GENERATED USING @colyseus/schema 5.0.52
//

namespace BrawlArcano.Networking.Generated {
	public partial class StructureState : global::Colyseus.Schema.Schema {
#if UNITY_5_3_OR_NEWER
		[global::UnityEngine.Scripting.Preserve]
#endif
		public StructureState() { }

		[global::Colyseus.Schema.Type(0, "number")]
		public double hp = 1;

		[global::Colyseus.Schema.Type(1, "number")]
		public double maxHp = 1;
	}
}
