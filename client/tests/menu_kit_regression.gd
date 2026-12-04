extends Node
## Exercise the real production Menu/ArcaneTitle and preference lifecycle, not the showcase.
var failures: Array[String] = []
var _prefs_path := "user://menu_kit_regression_%d.cfg" % Time.get_ticks_usec()

func check(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
		push_error(message)

func _ready() -> void:
	call_deferred("_run")

func _find_check(menu: Menu, caption: String) -> CheckButton:
	for item in menu._modal.find_children("*", "CheckButton", true, false):
		if item.text == caption:
			return item
	return null

func _run() -> void:
	# Legacy users may have disabled the old optional filter. The old key is ignored,
	# then removed from the next save so the permanent finish cannot be disabled.
	var legacy := ConfigFile.new()
	legacy.set_value("graphics", "textured_world", false)
	legacy.set_value("menu", "sound_enabled", false)
	legacy.save(_prefs_path)
	var menu := Menu.new()
	menu.preferences_path = _prefs_path
	menu.preferences.sound_enabled = false
	add_child(menu)
	await get_tree().process_frame
	await get_tree().process_frame
	var title := menu.arcane_title
	var logo := title.get_node("Logo") as TextureRect
	check(logo.texture.resource_path.ends_with("/logo.png"), "Must use original uploaded logo")
	check(logo.mouse_filter == Control.MOUSE_FILTER_IGNORE, "Title must not intercept input")
	check(menu._choice_buttons.size() == 8, "Eight elements remain available")
	check(menu.theme.default_font == ArcaneTheme.BODY and menu._heading_font == ArcaneTheme.DISPLAY, "Menu must use bundled original typography")
	check(menu.book_art.texture.resource_path.ends_with("open_grimoire.webp") and menu.book_art.mouse_filter == Control.MOUSE_FILTER_IGNORE, "Book is a painted backdrop, never an input target")
	check(menu.join_button.get_theme_stylebox("normal") is StyleBoxTexture, "Join button uses an original gold plate")
	check(menu.book_art.material != null and menu._book_motes.is_processing(), "Normal menu displays local magical effects")
	check(menu.settings_button.is_visible_in_tree() and menu.exit_button.is_visible_in_tree(), "Utility actions are visible")
	var visible_rect := Rect2(Vector2.ZERO, menu.size)
	for control in [menu.card, menu.grimoire, menu.settings_button, menu.exit_button]:
		check(visible_rect.encloses(control.get_rect()) or visible_rect.encloses(control.get_global_rect()), "Menu layout outside viewport: %s" % control.name)
	await get_tree().create_timer(1.1).timeout
	check(logo.modulate.a > 0.99, "Intro must finish")
	# Actual built-in Godot UI input actions: keyboard Tab and controller D-pad.
	menu.join_button.grab_focus()
	var tab := InputEventKey.new()
	tab.keycode=KEY_TAB
	tab.physical_keycode=KEY_TAB
	tab.pressed=true
	Input.parse_input_event(tab)
	await get_tree().process_frame
	check(get_viewport().gui_get_focus_owner()!=menu.join_button,"Keyboard Tab navigates focus")
	tab.pressed=false
	Input.parse_input_event(tab)
	var row: Array=menu._choice_buttons[Data.elements[0]]
	row[0].button.grab_focus()
	var pad := InputEventJoypadButton.new()
	pad.button_index=JOY_BUTTON_DPAD_RIGHT
	pad.pressed=true
	Input.parse_input_event(pad)
	await get_tree().process_frame
	check(get_viewport().gui_get_focus_owner()==row[1].button,"Controller D-pad navigates choices")
	pad.pressed=false
	Input.parse_input_event(pad)

	menu.settings_button.pressed.emit()
	await get_tree().process_frame
	check(menu._modal_kind == "settings" and not title.is_processing(), "Settings pauses title without replay")
	check(menu.join_button.focus_mode == Control.FOCUS_NONE, "Modal must trap underlying focus")
	var motion := _find_check(menu, "Reduzir movimento")
	var economy := _find_check(menu, "Qualidade econômica")
	var sounds := _find_check(menu, "Sons da interface")
	var texture_toggle := _find_check(menu, "Acabamento texturizado")
	var aa_toggle := _find_check(menu, "Suavizar contornos")
	check(texture_toggle == null and aa_toggle != null, "World finish is mandatory; AA remains optional")
	if aa_toggle:
		aa_toggle.button_pressed = false
	check(motion != null and economy != null and sounds != null, "Settings controls missing")
	if motion and economy and sounds:
		motion.button_pressed = true
		economy.button_pressed = true
		sounds.button_pressed = false
		var slider := menu._modal.find_children("*", "HSlider", true, false)[0] as HSlider
		slider.value = 0.35
	check(title.reduced_motion and title.economy_mode, "Preferences did not affect title")
	check(logo.texture.resource_path.ends_with("/logo_lite.png"), "Economy must use actual lite asset")
	check(title.particle_count <= 14 and is_zero_approx(title.parallax_pixels), "Economy effects budget")
	check(menu._shade.material == null and menu.book_art.material == null and not menu._book_motes.is_processing() and not menu.is_processing(), "Economy must disable book/atmospheric effects")
	check(not title._sound.playing, "Muted title")
	menu._close_modal()
	await get_tree().process_frame
	check(menu.join_button.focus_mode == Control.FOCUS_ALL and not title.is_processing(), "Restore focus; reduced motion remains active")
	check(get_viewport().gui_get_focus_owner() == menu.settings_button, "Focus must return to opening action")
	var restored := MenuPreferences.new()
	restored.read(_prefs_path)
	check(restored.reduced_motion and restored.economy_mode and not restored.sound_enabled and is_equal_approx(restored.sound_level, 0.35), "Settings persistence")
	check(not restored.smooth_edges, "AA option persisted")
	var cleaned := ConfigFile.new()
	cleaned.load(_prefs_path)
	check(not cleaned.has_section_key("graphics", "textured_world"), "Legacy finish toggle is not saved")

	menu._open_settings()
	await get_tree().process_frame
	_find_check(menu, "Reduzir movimento").button_pressed = false
	_find_check(menu, "Qualidade econômica").button_pressed = false
	_find_check(menu, "Suavizar contornos").button_pressed = true
	menu._close_modal()
	await get_tree().process_frame
	check(logo.texture.resource_path.ends_with("/logo.png") and title.is_processing(), "Restore normal texture and motion")
	check(logo.modulate.a > 0.99, "Returning from settings must not repeat intro")
	menu.set_menu_active(false)
	await get_tree().process_frame
	check(not title.is_processing() and not menu.is_processing() and not menu._book_motes.is_processing() and not title._sound.playing and not menu._sfx.playing, "Hidden menu effects/audio stopped")
	menu.set_menu_active(true)
	await get_tree().process_frame
	check(title.is_processing() and logo.modulate.a > 0.99, "Returning from game restores menu")

	var joined: Array = []
	menu.join_requested.connect(func(url, player, mode): joined.append([url,player,mode]))
	menu.name_edit.text = " Teste "
	menu.server_edit.text = " ws://localhost:2567 "
	menu.mode_select.select(1)
	menu._on_join()
	menu._on_join()
	check(joined.size() == 1 and joined[0] == ["ws://localhost:2567","Teste","2v2"], "Preserve signal and duplicate join guard")
	check(menu._loader.visible and menu.join_button.disabled, "Connecting feedback")
	menu.show_error("Falha de validação")
	check(not menu._loader.visible and not menu.join_button.disabled, "Error enables retry")
	menu.reset()

	var quit_events := []
	menu.exit_requested.connect(func(): quit_events.append(true))
	menu.exit_button.pressed.emit()
	await get_tree().process_frame
	check(menu._modal_kind == "exit", "Exit must confirm")
	var cancel := InputEventAction.new()
	cancel.action = "ui_cancel"
	cancel.pressed = true
	menu._unhandled_input(cancel)
	await get_tree().process_frame
	check(quit_events.is_empty() and not is_instance_valid(menu._modal), "Cancel exit must not quit")
	menu._open_exit()
	await menu._confirm_exit()
	check(quit_events.size() == 1, "Confirmed exit signal")
	menu.queue_free()
	await get_tree().process_frame
	await get_tree().process_frame
	DirAccess.remove_absolute(ProjectSettings.globalize_path(_prefs_path))
	print("MENU KIT REGRESSION ", "PASS" if failures.is_empty() else "FAIL", " failures=", failures.size())
	get_tree().quit(0 if failures.is_empty() else 1)
