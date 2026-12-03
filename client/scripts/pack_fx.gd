class_name PackFx
extends RefCounted
## Effects from third-party VFX packs, mapped onto our spells. Vfx asks here first and falls back
## to its procedural look for any spell not listed.
##   Binbun Elemental Magic FX (free, CC0)       res://assets/BinbunVFX_Vol2/
##   Obssidian Free Combat VFX (free, no redistribution of the source)  res://addons/obssidian_free_vfx/
## The Obssidian scenes are full attacks (launch, travel, contact). We only use them at impact:
## the travel is our own projectile, so playback jumps straight to the contact moment.

## Off with --nopacks: every spell uses the procedural look (slow PCs, comparisons).
static var enabled := true

const BINBUN := "res://assets/BinbunVFX_Vol2/ElementalMagicFX/effects/"
const OBSSIDIAN := "res://addons/obssidian_free_vfx/scenes/"

## Spell id -> projectile scene. The Binbun projectile points along +X; ours face +Z.
const PROJECTILES := {
	"fire": BINBUN + "projectile/vfx_fire_projectile_01.tscn",
	"fire_meteor": BINBUN + "projectile/vfx_fire_projectile_01.tscn",
	"fire_fan": BINBUN + "projectile/vfx_fire_projectile_01.tscn",
}

## Spell id -> Obssidian impact: scene, size (0.5-1.5), whether our procedural impact still plays,
## and "tint" to recolor it with the spell's color (thunder is yellow in this game, blue in the pack).
## These build their meshes on the CPU when they start, so they stay off spells cast every half second.
const IMPACTS := {
	"fire_meteor": {"scene": "inferno_bloom", "size": 1.5, "keep": true},
	"thunder": {"scene": "storm_piercer", "size": 1.4, "keep": true, "tint": true},
	"water_wave": {"scene": "tidal_crown", "size": 1.3, "keep": false},
	"water_tide": {"scene": "tidal_crown", "size": 1.1, "keep": false},
	"gravity": {"scene": "abyssal_tether", "size": 1.2, "keep": true},
	"gravity_mass": {"scene": "abyssal_tether", "size": 1.0, "keep": false},
	"light_lance": {"scene": "helios_recall", "size": 1.0, "keep": false},
}
## Sequence time of the contact frame of each Obssidian skill (effect.gd CONTACTS), by scene.
const CONTACT := {"helios_recall": 0.88, "inferno_bloom": 0.94, "storm_piercer": 0.73,
	"abyssal_tether": 1.05, "tidal_crown": 0.91}
const EYE_HEIGHT := 1.15   # the Obssidian rings sit this far below the target point

## Spell id -> ground fire that lingers after the impact (Binbun area), with its lifetime.
const GROUND := {
	"fire": {"scene": BINBUN + "area/vfx_fire_area_01.tscn", "scale": 0.7, "life": 1.1},
	"fire_meteor": {"scene": BINBUN + "area/vfx_fire_area_01.tscn", "scale": 1.6, "life": 2.2},
}


static func projectile(id: String) -> Node3D:
	if not enabled or not PROJECTILES.has(id):
		return null
	var root := Node3D.new()
	var fx := (load(PROJECTILES[id]) as PackedScene).instantiate() as Node3D
	fx.rotation.y = -PI * 0.5
	fx.scale = Vector3.ONE * 1.1
	root.add_child(fx)
	return root


## Plays the pack impact of `id` at `pos`. Returns true when it replaces the procedural impact.
## `dir` is the flight direction (flat); the effect's "source" sits a few metres back along it.
static func impact(parent: Node, id: String, pos: Vector3, dir: Vector3) -> bool:
	if not enabled:
		return false
	var replaced := false
	if IMPACTS.has(id) and ResourceLoader.exists(OBSSIDIAN + str(IMPACTS[id].scene) + ".tscn"):
		var info: Dictionary = IMPACTS[id]
		var fx := (load(OBSSIDIAN + info.scene + ".tscn") as PackedScene).instantiate() as Node3D
		fx.set("auto_play", false)
		var ground_y := 0.0 if pos.y < 3.0 else pos.y - EYE_HEIGHT
		var back := -dir.normalized() if dir.length() > 0.01 else Vector3.BACK
		fx.set("effect_size", info.size)
		if info.get("tint", false):
			fx.set("use_custom_color", true)
			fx.set("custom_color", Data.spell_color(id))
		fx.set("source_position", Vector3(0, EYE_HEIGHT, 0) + back * 3.0)
		fx.set("target_position", Vector3(0, EYE_HEIGHT, 0))
		parent.add_child(fx)
		fx.global_position = Vector3(pos.x, ground_y, pos.z)
		fx.call("play")
		fx.set("elapsed", CONTACT[info.scene] - 0.05)
		fx.connect("finished", fx.queue_free)
		replaced = not info.keep
	if GROUND.has(id):
		var g: Dictionary = GROUND[id]
		var area := (load(g.scene) as PackedScene).instantiate() as Node3D
		parent.add_child(area)
		area.global_position = Vector3(pos.x, 0.02 if pos.y < 3.0 else pos.y, pos.z)
		area.scale = Vector3.ONE * float(g.scale)
		# Close (the pack's fade-out animation) then free.
		Vfx.later(area, float(g.life), func(): area.set("emitting", false))
		Vfx.auto_free(area, float(g.life) + 1.0)
	return replaced
