extends Node
## Headless construction, footprint, destruction and optional-pack regression for all existing arenas.
var failures: Array[String] = []

func check(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
		push_error(message)

func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	check(Data.arena_ids.size() == 6, "Expected six existing arenas")
	for id in Data.arena_ids:
		Data.set_arena(id)
		var arena := Arena.new()
		add_child(arena)
		check(arena.structures.size() == Data.arena.structures.size(), "%s structure count" % id)
		var optimized_shadows: bool = id in ["island", "forest"]
		var sun_found := false
		for child in arena.get_children():
			if child is DirectionalLight3D and child.shadow_enabled:
				sun_found = true
				var expected_mode := DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS if optimized_shadows else DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
				check(child.directional_shadow_mode == expected_mode, "%s shadow profile" % id)
				check(is_equal_approx(child.directional_shadow_max_distance, 75.0 if optimized_shadows else 95.0), "%s shadow coverage" % id)
		check(sun_found, "%s shadow light missing" % id)
		for d in Data.arena.structures:
			var st: Structure = arena.structures.get(d.id)
			check(st != null, "%s missing %s" % [id, d.id])
			if not st: continue
			check(st.kind == d.kind and st.hp == float(d.hp), "%s/%s state changed" % [id, d.id])
			check(st.position.is_equal_approx(Vector3(d.x, 0, d.z)), "%s/%s position changed" % [id, d.id])
			check(st.collision_layer == 1 and st.collision_mask == 0, "%s/%s collision layer changed" % [id, d.id])
			var collision := st._shape
			if d.shape == "box":
				check(collision.shape is BoxShape3D and (collision.shape as BoxShape3D).size.is_equal_approx(Vector3(d.w,d.h,d.d)), "%s/%s box changed" % [id,d.id])
			else:
				check(collision.shape is CylinderShape3D and is_equal_approx((collision.shape as CylinderShape3D).radius,float(d.r)) and is_equal_approx((collision.shape as CylinderShape3D).height,float(d.h)), "%s/%s cylinder changed" % [id,d.id])
			if d.kind in CitadelArt.STRUCTURES:
				var imported := false
				for child in st.find_children("*", "MeshInstance3D", true, false):
					var mesh := (child as MeshInstance3D).mesh
					if mesh is ArrayMesh:
						imported = true
				check(imported, "%s is missing its generated GLB" % d.id)
		if id == "island":
			var tower: Structure = arena.structures["s0"]
			check(tower._tower_orrery != null and tower._tower_core != null, "Tower celestial animation missing")
			var st: Structure = arena.structures["s1"]
			var collision := st._shape
			st.break_apart("rock", st.global_position + Vector3.RIGHT, Vector3.RIGHT)
			await get_tree().process_frame
			check(st.broken and collision.disabled, "Destruction should disable original collider")
			st.restore()
			await get_tree().process_frame
			check(not st.broken and not collision.disabled, "Restore should re-enable original collider")
			var crystal: Structure = arena.structures["s15"]
			check(crystal._citadel_glow_mat != null, "Crystal visual emission is missing")
			crystal.on_hit(15.0)
			check(crystal._citadel_glow_mat.emission_energy_multiplier > 0.65, "Crystal hit must flash the visual surface")
			crystal.break_apart("crystal", crystal.global_position, Vector3.ZERO)
			await get_tree().process_frame
			crystal.restore()
			await get_tree().process_frame
			check(not crystal.broken, "Crystal restoration failed")
		# Existing special maps retain their moving floors, hazards, or fixed structures.
		if id == "sky": check(arena._movers.size() == 4, "Sky moving floors changed")
		if id == "forest":
			check(arena.structures.values().any(func(s): return s.def.get("fixed", false)), "Forest lost fixed structures")
		print("ART CHECK ", id, " structures=",arena.structures.size()," floors=",arena.def.floors.size())
		remove_child(arena)
		arena.free()
		await get_tree().process_frame
	Data.set_arena("island")
	PackFx.enabled = true
	if not ResourceLoader.exists(PackFx.OBSSIDIAN + "storm_piercer.tscn"):
		check(not PackFx.impact(self, "thunder", Vector3.ZERO, Vector3.FORWARD), "Missing optional pack must fall back")
	CitadelArt.clear_cache()
	print("ART REGRESSION ", "PASS" if failures.is_empty() else "FAIL", " failures=", failures.size())
	get_tree().quit(0 if failures.is_empty() else 1)
