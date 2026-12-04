extends Node
## Verify imported wizard rig, all 24 elemental spell visuals, and the unchanged menu contract.
var failures: Array[String] = []

func check(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
		push_error(message)

func _ready() -> void:
	Engine.max_fps = 60
	call_deferred("_run")

func _run() -> void:
	Data.set_arena("island")
	var stage := Node3D.new()
	add_child(stage)
	var wizard := Wizard.new()
	wizard.setup("rig-check", "Rig Review", 2, true)
	stage.add_child(wizard)
	wizard.set_physics_process(false)
	wizard.input_enabled = false
	check(wizard._art_rig, "Imported wizard art rig missing (legacy fallback)")
	var cap := wizard.collider.shape as CapsuleShape3D
	check(cap != null and is_equal_approx(cap.radius,0.45) and is_equal_approx(cap.height,1.8), "Wizard collider changed")
	check(wizard._left_leg != null and wizard._right_elbow != null and wizard.hat_tip != null and wizard._cape != null, "Rig joints missing")
	wizard.set_element("water")
	check(wizard._art_orb_mat != null and wizard._art_orb_mat.emission.is_equal_approx(Data.spell_color("water")), "Animated staff element color")
	wizard.set_first_person(false)
	wizard.play_cast("water")
	await get_tree().process_frame
	check(wizard._cast_kick > 0.0, "Cast impulse missing")
	wizard.set_first_person(true)
	check(not wizard.name_label.visible and not wizard.ground_ring.visible, "First-person body markers should be hidden")
	for part in wizard.model.find_children("*", "MeshInstance3D", true, false):
		check((part as MeshInstance3D).cast_shadow == GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY, "First-person part should be shadow-only")
	wizard.set_first_person(false)
	check(wizard.name_label.visible, "Remote/third-person name must remain visible")

	# Every existing spell gets a visual, not just the first variant.
	PackFx.enabled = false
	var fx := Node3D.new()
	add_child(fx)
	var projectile_count := 0
	var zone_count := 0
	for spell in Data.spells:
		var id: String = spell.id
		var projectile := Vfx.make_projectile(id)
		check(projectile != null, "Projectile missing for " + id)
		if projectile:
			fx.add_child(projectile)
			projectile.position = Vector3(projectile_count * 7, 2, 0)
			projectile_count += 1
		Vfx.spawn_impact(fx, id, Vector3(projectile_count * 7, 1.3, 9), Vector3.FORWARD)
		if spell.has("zone"):
			var zone := Vfx.make_zone(id, float(spell.zone.radius))
			check(zone != null, "Zone missing for " + id)
			if zone:
				fx.add_child(zone)
				zone.position = Vector3(zone_count * 8, 0, 18)
				zone_count += 1
	check(projectile_count == Data.spells.size(), "All spell variants must have visual resources")
	print("VFX CHECK ", projectile_count, " projectile variants, ", zone_count, " zones")
	# Let deferred emitter timers and short-lived animation callbacks finish before cleanup.
	await get_tree().create_timer(1.4).timeout
	fx.queue_free()
	wizard.queue_free()
	await get_tree().process_frame

	var original := Data.loadout_ids()
	var menu := Menu.new()
	add_child(menu)
	await get_tree().process_frame
	check(menu._choice_buttons.size() == 8, "Menu must expose all eight elements")
	for element in Data.elements:
		check(menu._choice_buttons[element].size() == Data.spells_by_element[element].size(), "Lost grimoire choices for " + str(element))
	var first: String = Data.elements[0]
	var next: Dictionary = menu._choice_buttons[first][1].spell
	menu._on_choice(true, next)
	check(Data.equipped[0].id == next.id, "Menu does not persist selected spell")
	var joined: Array = []
	menu.join_requested.connect(func(url, player, mode): joined.append([url,player,mode]))
	menu.name_edit.text = "  Teste  "
	menu.server_edit.text = " ws://localhost:2567 "
	menu.mode_select.select(0)
	menu._on_join()
	check(joined.size() == 1 and joined[0] == ["ws://localhost:2567","Teste","ffa"], "FFA join signal changed")
	check(menu.join_button.disabled, "Join must disable while connecting")
	menu.show_error("Falha de teste")
	check(not menu.join_button.disabled and menu.status.text == "Falha de teste", "Connection error recovery changed")
	menu.mode_select.select(1)
	menu._on_join()
	check(joined.size() == 2 and joined[1][2] == "2v2", "Team join signal changed")
	menu.reset()
	check(not menu.join_button.disabled and menu.status.text.is_empty(), "Menu reset changed")
	Data.set_loadout(original)
	Data.save_loadout()
	menu.set_menu_active(false)
	await get_tree().create_timer(0.15).timeout # allow native stopped SFX playback to drain
	menu.queue_free()
	await get_tree().create_timer(0.10).timeout
	CitadelArt.clear_cache()
	ArcaneVfx.clear_cache()
	print("EXTENDED ART REGRESSION ", "PASS" if failures.is_empty() else "FAIL", " failures=", failures.size())
	get_tree().quit(0 if failures.is_empty() else 1)
