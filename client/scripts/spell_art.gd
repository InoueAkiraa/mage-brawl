class_name SpellArt
extends RefCounted
## Shared, original illustrations indexed by exact spell ID rather than element.
## The 512px artwork is reused by both grimoire and in-match spell slots.
## Legacy elemental SVGs remain a compatibility fallback only.

const ROOT := "res://assets/art/spells/"
static var _textures: Dictionary = {}


static func illustration_path(id: String) -> String:
	return ROOT + id + ".webp"


static func has_illustration(id: String) -> bool:
	return ResourceLoader.exists(illustration_path(id))


static func texture(spell: Dictionary) -> Texture2D:
	var id := str(spell.get("id", ""))
	if not _textures.has(id):
		var path := illustration_path(id)
		if not ResourceLoader.exists(path):
			path = "res://assets/icons/%s.svg" % spell.get("element", id)
		_textures[id] = load(path) as Texture2D
	return _textures[id] as Texture2D
