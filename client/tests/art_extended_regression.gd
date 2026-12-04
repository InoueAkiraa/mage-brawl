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
	check(wizard._familiar_skeleton != null, "Original familiar must use imported skeleton, not the veteran fallback")
	if wizard._familiar_skeleton:
		var rig := wizard._familiar_skeleton
		wizard.set_process(false)
		check(rig.get_bone_count() == Wizard.FAMILIAR_BONES.size(), "Familiar rig bone count changed")
		for bone in Wizard.FAMILIAR_BONES:
			check(rig.find_bone(bone) >= 0, "Familiar bone missing: " + bone)
		var skinned := false
		for part in wizard.model.find_children("*", "MeshInstance3D", true, false):
			if (part as MeshInstance3D).skin != null:
				skinned = true
		check(skinned, "Familiar has no actual skinned mesh")
		check(wizard.staff_pivot is BoneAttachment3D and (wizard.staff_pivot as BoneAttachment3D).bone_name == "HandR", "Staff must follow gripping hand")
		wizard._animate_familiar(false, 0.0, 0.3)
		await get_tree().process_frame
		var hand := rig.get_bone_global_pose(rig.find_bone("HandR"))
		check(wizard.staff_pivot.global_position.distance_to(rig.to_global(hand.origin)) < 0.01, "Staff socket detached from animated hand")
		check(wizard.orb_position().distance_to(wizard._art_orb.global_position) < 0.01, "Elemental cast origin detached from orb")
		var idle_orb := wizard.orb_position()
		wizard._animate_familiar(false, 1.0, 0.3)
		await get_tree().process_frame
		check(wizard.orb_position().distance_to(idle_orb) > 0.10, "Cast pose did not move staff")
		wizard._anim_t = PI * 0.5
		wizard._speed_visual = 7.0
		wizard._animate_familiar(true, 0.0, 0.3)
		var hip_left := rig.get_bone_pose_rotation(rig.find_bone("HipL"))
		var hip_right := rig.get_bone_pose_rotation(rig.find_bone("HipR"))
		check(hip_left.angle_to(hip_right) > 0.5, "Run gait needs opposing hip poses")
		check(rig.get_bone_pose_rotation(rig.find_bone("KneeR")).angle_to(Quaternion.IDENTITY) > 0.2, "Run gait needs knee articulation")
		wizard._speed_visual = 0.0
		wizard._blink_clock = 4.35 - wizard._blink_seed + 0.075
		wizard._animate_familiar(false, 0.0, 0.001)
		check(rig.get_bone_pose_scale(rig.find_bone("EyeL")).y < 0.25, "Eye blink did not animate")
		wizard.set_process(true)
	var rival := Wizard.new()
	rival.setup("rival-check", "Rival", 5, false)
	stage.add_child(rival)
	check(rival._familiar_skeleton != null and rival._familiar_skeleton != wizard._familiar_skeleton, "Remote familiar needs independent pose")
	check(rival.robe_mat != wizard.robe_mat and not rival.robe_mat.albedo_color.is_equal_approx(wizard.robe_mat.albedo_color), "Team colours must remain per player")
	rival.queue_free()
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
	var camera := CameraRig.new()
	stage.add_child(camera)
	camera.target = wizard
	camera.first_person = true
	camera._first_person(wizard, 0.1)
	var familiar_hand := false
	for part in camera._staff.find_children("*", "MeshInstance3D", true, false):
		var mi := part as MeshInstance3D
		for i in mi.mesh.get_surface_count():
			var mat := mi.get_surface_override_material(i)
			if mat and mat.resource_name == "FamiliarSkin":
				familiar_hand = true
	check(familiar_hand, "First-person staff must have non-human hand")
	check(camera._familiar_sleeve.albedo_color.is_equal_approx(wizard.robe_mat.albedo_color), "First person clothing must match team")
	check(is_equal_approx(CameraRig.EYE_HEIGHT, 1.62), "Gameplay camera height changed")
	camera.queue_free()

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
	var illustrations := {}
	await get_tree().process_frame
	var grimoire_height := menu.grimoire.size.y
	for element in Data.elements:
		check(menu._choice_buttons[element].size() == Data.spells_by_element[element].size(), "Lost grimoire choices for " + str(element))
		for entry in menu._choice_buttons[element]:
			var sp: Dictionary = entry.spell
			var tex := SpellArt.texture(sp)
			check(SpellArt.has_illustration(sp.id), "Missing unique illustration: " + sp.id)
			check(tex != null and tex.get_size() == Vector2(512, 512), "Wrong illustrated texture for " + sp.id)
			if tex:
				illustrations[tex.resource_path] = true
			check(entry.button.icon == tex, "Choice must use the exact spell artwork")
			entry.button.mouse_entered.emit()
			check(menu._preview_spell_id == sp.id and menu.spell_preview.texture == tex, "Inspection must follow hovered spell")
			check(menu.spell_preview_title.text == sp.name and menu.spell_detail.text == sp.desc, "Inspection must describe the actual spell")
			await get_tree().process_frame
			check(absf(menu.grimoire.size.y - grimoire_height) <= 1.0, "Inspection must not resize the grimoire: %s %s -> %s" % [sp.id, grimoire_height, menu.grimoire.size.y])
			entry.button.mouse_exited.emit()
			check(menu._preview_spell_id == menu._equipped_of(element).id, "Mouse exit must restore equipped spell")
	check(illustrations.size() == Data.spells.size(), "All spells must have unique illustration resources")
	print("SPELL ART CHECK ", illustrations.size(), " unique paintings")
	var first: String = Data.elements[0]
	var next: Dictionary = menu._choice_buttons[first][1].spell
	menu._on_choice(true, next)
	check(Data.equipped[0].id == next.id, "Menu does not persist selected spell")
	var hud := Hud.new()
	add_child(hud)
	await get_tree().process_frame
	check(hud.spell_slots.size() == 8, "HUD must retain eight spell slots")
	for i in hud.spell_slots.size():
		var slot: Dictionary = hud.spell_slots[i]
		check(slot.id == Data.equipped[i].id and slot.icon.texture == SpellArt.texture(Data.equipped[i]), "HUD must use the selected variant's art")
	var first_slot: Dictionary = hud.spell_slots[0]
	hud.update_cooldowns({first_slot.id: float(next.cooldown)}, 0.0, 0.0)
	check(is_equal_approx(float(first_slot.material.get_shader_parameter("cooldown")), 1.0) and is_equal_approx(first_slot.icon.modulate.a, 0.3) and first_slot.countdown.visible, "Radial cooldown and low mana still dim art")
	hud.update_cooldowns({}, 0.0, 999.0)
	check(is_zero_approx(float(first_slot.material.get_shader_parameter("cooldown"))) and is_equal_approx(first_slot.icon.modulate.a, 1.0) and not first_slot.countdown.visible, "Ready spell restores original art")
	hud.set_selected(2)
	check(hud.spell_slots[2].material.get_shader_parameter("selected") and hud.spell_slots[2].marker.visible, "Selected arcane seal must remain visible")
	check(not hud.spell_slots[0].marker.visible, "Only the active seal has its selection mark")
	hud.hp_bar.max_value = 100.0
	hud.hp_bar.value = 42.0
	hud.mana_bar.value = 65.0
	check(is_equal_approx(float(hud.hp_bar.material.get_shader_parameter("fill")), 0.42), "Vital gemstone must show real health")
	check(is_equal_approx(float(hud.mana_bar.material.get_shader_parameter("fill")), 0.65), "Mana gemstone must show real mana")
	check(hud.hp_bar.texture.resource_path.ends_with("life_relic.png") and hud.mana_bar.texture.resource_path.ends_with("mana_relic.png"), "Original resource relics must render")
	check(hud.theme.default_font == ArcaneTheme.BODY and hud.timer_label.get_theme_font("font") == ArcaneTheme.DISPLAY, "HUD uses bundled fonts")
	hud.queue_free()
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
