class_name MenuPreferences
extends RefCounted
## Presentation preferences are separate from the existing grimoire and server data.
const DEFAULT_PATH := "user://menu_preferences.cfg"

var reduced_motion := false
var economy_mode := false
var sound_enabled := true
var sound_level := 0.8
var smooth_edges := true
var quality_hint_seen := false

func read(path: String = DEFAULT_PATH) -> void:
	var config := ConfigFile.new()
	if config.load(path) != OK:
		return
	reduced_motion = bool(config.get_value("menu", "reduced_motion", false))
	economy_mode = bool(config.get_value("menu", "economy_mode", false))
	sound_enabled = bool(config.get_value("menu", "sound_enabled", true))
	sound_level = clampf(float(config.get_value("menu", "sound_level", 0.8)), 0.0, 1.0)
	smooth_edges = bool(config.get_value("graphics", "smooth_edges", true))
	quality_hint_seen = bool(config.get_value("graphics", "quality_hint_seen", false))

func write(path: String = DEFAULT_PATH) -> Error:
	var config := ConfigFile.new()
	config.set_value("menu", "reduced_motion", reduced_motion)
	config.set_value("menu", "economy_mode", economy_mode)
	config.set_value("menu", "sound_enabled", sound_enabled)
	config.set_value("menu", "sound_level", sound_level)
	config.set_value("graphics", "smooth_edges", smooth_edges)
	config.set_value("graphics", "quality_hint_seen", quality_hint_seen)
	return config.save(path)
