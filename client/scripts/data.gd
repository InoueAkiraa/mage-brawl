extends Node
## Game data shared with the server (res://data/*.json) and the input map.

var player: Dictionary = {}
var spells: Array = []
var spell_by_id: Dictionary = {}
## The current arena, and every arena by id (res://data/arenas/*.json) with their ids in lobby order.
var arena: Dictionary = {}
var arenas: Dictionary = {}
var arena_ids: Array = []
const DEFAULT_ARENA := "island"
## Element ids in hotbar order, and {element: [spell, spell, spell]} (first = default pick).
var elements: Array = []
var spells_by_element: Dictionary = {}
## The grimoire: one spell dictionary per element, in hotbar order. Saved between sessions.
var equipped: Array = []
var combat: Dictionary = {}
var ultimates: Array = []
var presets: Array = []
var ultimate_id := "meteorfall"

const LOADOUT_PATH := "user://loadout.cfg"

const TEAM_COLORS := {
	1: Color("3d8bff"), 2: Color("ff4b4b"), 3: Color("3ddc84"), 4: Color("ffc23d"),
	5: Color("c56bff"), 6: Color("4be3e0"), 7: Color("ff7ac8"), 8: Color("d9d9d9"),
}


func _ready() -> void:
	var spell_file: Dictionary = _load_json("res://data/spells.json")
	player = spell_file.get("player", {})
	spells = spell_file.get("spells", [])
	combat = spell_file.get("combat", {})
	ultimates = spell_file.get("ultimates", [])
	presets = spell_file.get("presets", [])
	for s in spells:
		spell_by_id[s.id] = s
		if not spells_by_element.has(s.element):
			elements.append(s.element)
			spells_by_element[s.element] = []
		spells_by_element[s.element].append(s)
	var cfg := ConfigFile.new()
	cfg.load(LOADOUT_PATH)
	set_loadout(cfg.get_value("grimoire", "spells", []))
	set_ultimate(str(cfg.get_value("grimoire", "ultimate", "meteorfall")))
	_load_arenas()
	_setup_input()


func _load_arenas() -> void:
	for f in DirAccess.get_files_at("res://data/arenas"):
		if f.ends_with(".json"):
			var a := _load_json("res://data/arenas/%s" % f)
			if a.has("id"):
				arenas[a.id] = a
	arena_ids = arenas.keys()
	arena_ids.sort_custom(func(a, b): return int(arenas[a].get("order", 0)) < int(arenas[b].get("order", 0)))
	set_arena(DEFAULT_ARENA)


## Makes `id` the current arena (unknown ids fall back to the island).
func set_arena(id: String) -> void:
	arena = arenas.get(id, arenas.get(DEFAULT_ARENA, {}))


func spell(id: String) -> Dictionary:
	return spell_by_id.get(id, {})


## Element of a spell id; other kinds ("crystal", "burn", "fall") pass through unchanged.
func element_of(id: String) -> String:
	return spell_by_id[id].element if spell_by_id.has(id) else id


func loadout_ids() -> Array:
	return equipped.map(func(s): return s.id)


## Keeps the requested pick for each element when valid, else that element's first spell.
func set_loadout(ids: Array) -> void:
	equipped.clear()
	for el in elements:
		var options: Array = spells_by_element[el]
		var pick: Dictionary = options[0]
		for s in options:
			if ids.has(s.id):
				pick = s
		equipped.append(pick)


func ultimate(id: String) -> Dictionary:
	for u in ultimates:
		if u.id == id:
			return u
	return {}


func set_ultimate(id: String) -> void:
	if not ultimate(id).is_empty():
		ultimate_id = id


func apply_preset(id: String) -> void:
	for p in presets:
		if p.id == id:
			set_loadout(p.spells)
			set_ultimate(p.ultimate)
			save_loadout()
			return


func save_loadout() -> void:
	var cfg := ConfigFile.new()
	cfg.set_value("grimoire", "spells", loadout_ids())
	cfg.set_value("grimoire", "ultimate", ultimate_id)
	cfg.save(LOADOUT_PATH)


func spell_color(id: String) -> Color:
	return Color(spell_by_id.get(id, {}).get("color", "#ffffff"))


func team_color(team: int) -> Color:
	return TEAM_COLORS.get(team, Color.WHITE)


func _load_json(path: String) -> Dictionary:
	var text := FileAccess.get_file_as_string(path)
	var parsed = JSON.parse_string(text)
	if typeof(parsed) != TYPE_DICTIONARY:
		push_error("Could not parse %s" % path)
		return {}
	return parsed


func _setup_input() -> void:
	_key("move_forward", [KEY_W, KEY_UP])
	_key("move_back", [KEY_S, KEY_DOWN])
	_key("move_left", [KEY_A, KEY_LEFT])
	_key("move_right", [KEY_D, KEY_RIGHT])
	_key("jump", [KEY_SPACE])
	_key("dash", [KEY_SHIFT])
	_key("prev_spell", [KEY_Q])
	_key("next_spell", [KEY_E])
	_key("scoreboard", [KEY_TAB])
	_key("ultimate", [KEY_R])
	for i in range(8):
		_key("spell_%d" % (i + 1), [KEY_1 + i])
	_mouse("cast", MOUSE_BUTTON_LEFT)
	_mouse("cast_alt", MOUSE_BUTTON_RIGHT)


func _key(action: String, keys: Array) -> void:
	if not InputMap.has_action(action):
		InputMap.add_action(action)
	for k in keys:
		var ev := InputEventKey.new()
		ev.physical_keycode = k
		InputMap.action_add_event(action, ev)


func _mouse(action: String, button: MouseButton) -> void:
	if not InputMap.has_action(action):
		InputMap.add_action(action)
	var ev := InputEventMouseButton.new()
	ev.button_index = button
	InputMap.action_add_event(action, ev)
