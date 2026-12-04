extends Node
## Bounded environmental reactions, new server-defined objects, real break/restore visuals.
var failures: Array[String] = []

func check(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
		push_error(message)

func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	Data.set_arena("island")
	var arena := Arena.new()
	add_child(arena)
	var effects := arena.reactions
	check(arena.structures.size() == 37 and effects != null, "Living Island objects and reaction layer")
	check(arena.structures.values().filter(func(s): return s.kind == "ruin").size() == 4, "Four destructible ruins")
	check(arena.structures.values().filter(func(s): return s.kind == "crystal").size() == 10, "Ten reactive crystals")
	check(arena.structures.values().filter(func(s): return s.kind=="arcade").size()==4, "Four carved cloister arcades")
	check(arena.structures.values().filter(func(s): return s.kind=="shrine").size()==4, "Four outer sanctuaries")
	check(arena.structures.values().filter(func(s): return s.kind=="parapet").size()==4, "Four shattered parapets")
	check(arena.structures.values().filter(func(s): return s.kind=="reliquary").size()==3, "Three ritual foci")
	check(arena.structures.s2._reliquary_orb != null, "Animated amber relic")
	var shrine: Structure=arena.structures.s21
	var shrine_hp:=shrine.hp
	arena.react_spell("wind",shrine.position,2.0)
	check(shrine._banner_material!=null and shrine._banner_gust>0.0 and shrine.hp==shrine_hp,"Shrine fabric reacts to wind without inventing damage")
	# Reset the ring buffer so the deterministic element test starts at slot zero.
	effects.reset()
	effects._cursor=0
	check(arena.structures.s0.def.r==3.25 and arena.structures.s0.def.h==9.0, "Monumental observatory geometry")
	check(arena.structures.values().filter(func(s):return s.kind=="column").size()==3,"Reduced repeated columns")
	# Every accessible architectural piece is backed by a server HP definition.
	for structure in arena.structures.values():
		check(not structure.def.get("fixed",false) and structure.max_hp>0.0,"Playable architecture must be destructible")

	var layout := arena.structures.values()
	for i in layout.size():
		var a: Structure = layout[i]
		var ar := float(a.def.r) if a.def.shape=="cyl" else Vector2(a.def.w,a.def.d).length()*0.5
		check(Vector2(a.position.x,a.position.z).length()+ar <= 34.0, "Architecture must fit playable island")
		for j in range(i+1,layout.size()):
			var b: Structure = layout[j]
			var br := float(b.def.r) if b.def.shape=="cyl" else Vector2(b.def.w,b.def.d).length()*0.5
			check(a.position.distance_to(b.position)>ar+br, "Overlapping architectural footprints: %s/%s"%[a.id,b.id])
	for i in range(37):
		var st: Structure = arena.structures["s%d"%i]
		check(not st.def.get("fixed",false) and st.max_hp > 0.0, "New resource is destructible")
		for spawn in Data.arena.spawns:
			check(Vector2(st.position.x-float(spawn[0]),st.position.z-float(spawn[2])).length() > st.footprint()+2.5, "New object blocks spawn")
	for i in ArenaReactions.ELEMENTS.size():
		var x := (i - 4)*3.0
		check(effects.impact(ArenaReactions.ELEMENTS[i],Vector3(x,0.2,5.0),1.6), "Element trace " + ArenaReactions.ELEMENTS[i])
		check(effects._materials[i].get_shader_parameter("element") == i, "Distinct element material")
	check(effects.active_count() == 9, "Eight elements + crystal trace")
	check(effects.moss_material != null and effects.moss_material.get_shader_parameter("gust_strength") > 0.0, "Nearby terrain vegetation reacts to impacts")
	check(not effects.impact("fire",Vector3(42,0,0)) and not effects.impact("ice",Vector3(0,8,0)), "No marks outside collision floor")
	for i in 30:
		effects.impact("fire",Vector3(6,0,6))
	check(effects.active_count() == ArenaReactions.MAX_MARKS and effects._slots.size() == ArenaReactions.MAX_MARKS, "Bounded reusable trace pool")
	effects._process(6.0)
	check(effects.active_count() == 0 and not effects.is_processing(), "Trace lifetime and idle suspension")
	effects.reset()
	check(is_zero_approx(effects.moss_material.get_shader_parameter("gust_strength")), "Vegetation returns to ambient sway")
	var crystal: Structure = arena.structures.s33
	var crystal_hp := crystal.hp
	arena.react_spell("thunder",crystal.position,2.0)
	check(crystal._citadel_glow_mat.emission_energy_multiplier > 0.65 and crystal.hp == crystal_hp, "Nearby crystal resonates without claiming damage")
	effects.reset()
	var ruin: Structure = arena.structures.s29
	var original_hp := ruin.hp
	var shape := ruin._shape.shape
	ruin.on_hit(20.0,"ice")
	check(not ruin._reaction_meshes.is_empty() and ruin._element_overlay.get_shader_parameter("tint") == ArenaReactions.color_for("ice"), "Hit changes only the struck stone")
	check(ruin.hp == original_hp and ruin._shape.shape == shape and not ruin.broken, "Reaction must not mutate authority")
	ruin._process(0.7)
	check(ruin._reaction_meshes.is_empty(), "Overlay released after hit")
	ruin.break_apart("ice",ruin.position-Vector3.FORWARD,Vector3.FORWARD)
	await get_tree().process_frame
	check(ruin.broken and ruin._shape.disabled and ruin._stump.visible, "New ruin breaks physically")
	check(arena.has_meta("_arcane_debris"), "Generated fracture chunks")
	ruin.apply_hp(75.0,75.0)
	await get_tree().process_frame
	check(not ruin.broken and not ruin._shape.disabled and not ruin._stump.visible, "Server HP restoration re-enables collider")

	# Stress the visual debris budget without a network dependency; actual chunks above used RigidBody3D.
	var pool := Node3D.new()
	add_child(pool)
	for i in Vfx.DEBRIS_LIMIT+20:
		var fragment := Node3D.new()
		pool.add_child(fragment)
		Vfx._track_debris(pool,fragment)
	check(pool.get_meta("_arcane_debris").size() == Vfx.DEBRIS_LIMIT, "Debris cap")
	await get_tree().process_frame
	check(pool.get_child_count() == Vfx.DEBRIS_LIMIT, "Old pieces cleaned up")
	pool.queue_free()
	remove_child(arena)
	arena.free()
	Data.set_arena("glacier")
	var other := Arena.new()
	add_child(other)
	check(other.reactions == null and other.structures.size() == Data.arena.structures.size(), "Island-specific reaction layer")
	other.queue_free()
	await get_tree().process_frame
	Data.set_arena("island")
	CitadelArt.clear_cache()
	print("LIVING ARENA REGRESSION ", "PASS" if failures.is_empty() else "FAIL", " failures=", failures.size())
	get_tree().quit(0 if failures.is_empty() else 1)
