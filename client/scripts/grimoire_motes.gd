class_name GrimoireMotes
extends Control
## Tiny localized arcane dust around the painted crystal and hourglass.
## Decoration never captures mouse/focus or animates over interactive text.

var clock := 0.0
var _seeds: Array[Vector3] = []


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var rng := RandomNumberGenerator.new()
	rng.seed = 37219
	for i in 18:
		_seeds.append(Vector3(rng.randf(), rng.randf(), rng.randf()))
	queue_redraw()


func set_effects(active: bool, paused: bool) -> void:
	visible = active
	set_process(active and not paused)
	if paused:
		clock = 0.0
		queue_redraw()


func _process(delta: float) -> void:
	clock += delta
	queue_redraw()


func _draw() -> void:
	for i in _seeds.size():
		var s := _seeds[i]
		var base := Vector2(101, 300) if i < 12 else Vector2(1520, 716)
		var rise := fposmod(s.y + clock * (0.045 + 0.025*s.z), 1.0)
		var p := base + Vector2((s.x - 0.5) * 97.0 + sin(clock + s.x*TAU)*8.0, -rise*74.0)
		var alpha := sin(rise * PI) * 0.52
		var c := Color(0.82, 0.58, 1.0, alpha) if i % 3 else Color(1.0, 0.80, 0.43, alpha)
		draw_circle(p, 4.0, Color(c.r, c.g, c.b, c.a*0.12))
		draw_circle(p, 1.15+s.z*0.8, c)
