class_name Game
extends Node3D
## Match orchestration: syncs wizards/projectiles/zones from the Colyseus state, renders server
## events as effects, handles aiming and casting for the local wizard.

const MOVE_SEND_INTERVAL := 0.05     # 20 Hz position updates
const MOUSE_SENSITIVITY := 0.0022    # radians per pixel
const AIM_RANGE := 80.0


## Center-screen crosshair: a dot and four ticks in the spell's color. Kicks outward on cast,
## flashes an X when one of your spells hits someone.
class Crosshair extends Control:
	var color := Color.WHITE
	var _kick := 0.0
	var _hit := 0.0

	func _ready() -> void:
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		set_anchors_preset(Control.PRESET_FULL_RECT)
		queue_redraw()

	func kick() -> void:
		_kick = 1.0

	func hit() -> void:
		_hit = 1.0

	func _process(dt: float) -> void:
		var kick := _kick
		var hit := _hit
		_kick = maxf(0.0, _kick - dt * 6.0)
		_hit = maxf(0.0, _hit - dt * 4.0)
		if kick > 0.0 or hit > 0.0:
			queue_redraw()

	func _draw() -> void:
		var c := get_viewport_rect().size * 0.5   # anchors under a CanvasLayer leave size at 0
		var gap := 5.5 + _kick * 7.0
		var outline := Color(0.04, 0.025, 0.04, 0.75)
		draw_circle(c, 2.0, outline, true, -1.0, true)
		draw_circle(c, 1.15, color, true, -1.0, true)
		for d in [Vector2.UP, Vector2.DOWN, Vector2.LEFT, Vector2.RIGHT]:
			var tangent: Vector2 = d.orthogonal()
			var tip: Vector2 = c + d * gap
			var outer: Vector2 = c + d * (gap + 3.2)
			for side in [-1.0, 1.0]:
				draw_line(tip, outer + tangent * 2.1 * side, outline, 2.6, true)
				draw_line(tip, outer + tangent * 2.1 * side, color.lightened(0.2), 1.15, true)
		if _hit > 0.0:
			var hc := Color(1, 0.85, 0.3, _hit)
			for d in [Vector2(1, 1), Vector2(-1, 1), Vector2(1, -1), Vector2(-1, -1)]:
				draw_line(c + d.normalized() * 10.0, c + d.normalized() * (18.0 + (1.0 - _hit) * 6.0), hc, 3.0)

var arena: Arena
var cam: CameraRig
var audio: ArcaneAudio
var hud: Hud
var hud_layer: CanvasLayer
var world_finish: WorldFinish
var cataclysms: CataclysmEffects
var ice_walls: Dictionary = {}
var _cast_ready_at := 0.0
var _last_phase := ""
var reticle: MeshInstance3D
var reticle_mat: ShaderMaterial
var crosshair: Crosshair

var online := false
var autoplay := false
var local: Wizard
var wizards := {}            # id -> Wizard
var projectiles := {}        # id -> {node, pos, vel, age, kind}
var zones := {}              # id -> {node, kind, pos, radius}
var state := {}

var selected := 0
var cooldowns := {}          # spell id -> local clock time when ready
var clock := 0.0
var cast_held := false
var aim_point := Vector3.ZERO
var _move_timer := 0.0
var _last_casts := {}        # id -> casts counter seen


func _ready() -> void:
	arena = Arena.new()
	add_child(arena)
	cataclysms = CataclysmEffects.new()
	add_child(cataclysms)
	cataclysms.bind_map(arena)
	cam = CameraRig.new()
	add_child(cam)
	audio = ArcaneAudio.new()
	add_child(audio)
	cam.footstep.connect(audio.footstep)
	cam.landed.connect(audio.landing)
	audio.set_arena(str(arena.def.id))

	reticle = MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(1.4, 1.4)
	reticle.mesh = plane
	reticle_mat = Vfx.ring_material(Color.WHITE, 2.2, 0.12, 0.08)
	reticle.material_override = reticle_mat
	reticle.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	reticle.visible = false
	add_child(reticle)

	world_finish = WorldFinish.new()
	add_child(world_finish)
	apply_visual_presentation(true)
	hud_layer = CanvasLayer.new()
	hud_layer.layer = 5
	add_child(hud_layer)
	hud = Hud.new()
	hud.visible = false
	hud_layer.add_child(hud)
	hud.fill_bots_pressed.connect(func(): Net.send("fill_bots"))
	hud.clear_bots_pressed.connect(func(): Net.send("clear_bots"))
	hud.start_pressed.connect(func(): Net.send("start"))
	hud.arena_picked.connect(func(id): Net.send("arena", {"id": id}))
	crosshair = Crosshair.new()
	crosshair.visible = false
	hud_layer.add_child(crosshair)

	Net.state_updated.connect(_on_state)
	Net.message.connect(_on_message)


var _reduced_motion := false
var _economy := false


## The painted finish stays on. Economy only scales the 3D view, AA, bloom and shadow distance.
func apply_visual_presentation(smooth_edges: bool, reduced_motion := false, economy_mode := false) -> void:
	_reduced_motion = reduced_motion
	_economy = economy_mode
	Vfx.economy = economy_mode
	cam.reduced_camera_motion = reduced_motion
	if arena:
		arena.set_reduced_motion(reduced_motion)
		arena.set_economy_rendering(economy_mode)
	var vp := get_viewport()
	if economy_mode:
		vp.scaling_3d_mode = Viewport.SCALING_3D_MODE_FSR
		vp.scaling_3d_scale = 0.75
		vp.msaa_3d = Viewport.MSAA_DISABLED
	else:
		vp.scaling_3d_mode = Viewport.SCALING_3D_MODE_BILINEAR
		vp.scaling_3d_scale = 1.0
		vp.msaa_3d = Viewport.MSAA_2X
	if RenderingServer.get_current_rendering_method() != "gl_compatibility":
		var edges := smooth_edges and not economy_mode
		vp.screen_space_aa = Viewport.SCREEN_SPACE_AA_SMAA if edges else Viewport.SCREEN_SPACE_AA_DISABLED


func start_online() -> void:
	online = true
	cast_held=false
	hud.visible = true
	reticle.visible = true
	cam.first_person = true
	selected = 0
	cooldowns.clear()
	_cast_ready_at=0.0
	_last_phase=""
	hud.refresh_spellbar()
	cam.set_element(Data.equipped[selected].id)
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func stop_online() -> void:
	online = false
	cast_held=false
	audio.stop_feedback()
	hud.visible = false
	reticle.visible = false
	crosshair.visible = false
	cam.first_person = false
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	for w in wizards.values():
		w.queue_free()
	wizards.clear()
	for p in projectiles.values():
		p.node.queue_free()
		if p.has("telegraph") and is_instance_valid(p.telegraph): p.telegraph.queue_free()
	projectiles.clear()
	for z in zones.values():
		z.node.queue_free()
	zones.clear()
	arena.clear_reactions()
	local = null
	cam.target = null
	_clear_ragdolls()
	_clear_walls()
	cataclysms.clear()
	state = {}


# ------------------------------------------------------------------ state sync

func _on_state(s: Dictionary) -> void:
	if not online:
		return
	state = s
	var arena_id: String = s.get("arena", arena.def.get("id", ""))
	if arena_id != arena.def.get("id", ""):
		swap_arena(arena_id)
	var phase: String = s.get("phase", "lobby")
	if phase=="countdown" and _last_phase!="countdown":
		cooldowns.clear()
		_cast_ready_at=0.0
	_last_phase=phase
	_sync_players(s.get("players", {}))
	_sync_projectiles(s.get("projectiles", {}))
	_sync_zones(s.get("zones", {}))
	_sync_walls(s.get("walls", {}))
	cataclysms.sync(s)
	arena.sync_clock(float(s.get("clock", 0.0)))
	arena.sync_structures(s.get("structures", {}))
	hud.update_state(s, Net.session_id)
	if local:
		local.input_enabled = phase == "lobby" or phase == "playing"
		local.gravity_mult=float(s.get("gravityMult",1.0))
		local.friction_mult=float(s.get("frictionMult",1.0))
		hud.set_shield(local.alive and local.shield > 0.0)


func _clear_walls() -> void:
	for node in ice_walls.values():
		if is_instance_valid(node): node.queue_free()
	ice_walls.clear()


func _sync_walls(list: Dictionary) -> void:
	for id in list:
		var def: Dictionary = list[id]
		if not ice_walls.has(id):
			var wall:=IceWall.new()
			add_child(wall)
			wall.setup(def)
			ice_walls[id]=wall
		ice_walls[id].sync(def)
	for id in ice_walls.keys():
		if not list.has(id):
			ice_walls[id].queue_free()
			ice_walls.erase(id)


func _clear_ragdolls() -> void:
	for child in get_children():
		if child is FamiliarRagdoll:
			child.queue_free()


func swap_arena(id: String) -> void:
	_clear_ragdolls()
	_clear_walls()
	cataclysms.clear()
	Data.set_arena(id)
	var old := arena
	remove_child(old)
	old.free()      # now, not at frame end: two WorldEnvironments must never coexist
	arena = Arena.new()
	add_child(arena)
	move_child(arena, 0)
	arena.set_reduced_motion(_reduced_motion)
	arena.set_economy_rendering(_economy)
	cataclysms.bind_map(arena)
	audio.set_arena(str(arena.def.id))


func _sync_players(players: Dictionary) -> void:
	for id in players:
		var p: Dictionary = players[id]
		var w: Wizard = wizards.get(id)
		if w == null:
			w = Wizard.new()
			w.setup(id, p.name, p.team, id == Net.session_id)
			add_child(w)
			w.global_position = Vector3(p.x, p.y, p.z)
			w.target_pos = w.global_position
			w.facing_ry = p.ry
			wizards[id] = w
			_last_casts[id] = p.casts
			if w.is_local:
				local = w
				cam.target = w
				w.set_first_person(true)
				cam.yaw = float(p.ry) - PI
				cam.pitch = -0.08
		var was_alive := w.alive
		w.apply_state(p)
		if w.is_local and not was_alive and w.alive:
			cooldowns.clear()
			_cast_ready_at=0.0
		if p.casts != _last_casts.get(id, p.casts) and not w.is_local:
			w.play_cast(p.element)
		_last_casts[id] = p.casts
	for id in wizards.keys():
		if not players.has(id):
			wizards[id].queue_free()
			wizards.erase(id)
			_last_casts.erase(id)


func _sync_projectiles(list: Dictionary) -> void:
	for id in list:
		var p: Dictionary = list[id]
		var pos := Vector3(p.x, p.y, p.z)
		var vel := Vector3(p.vx, p.vy, p.vz)
		var entry: Dictionary = projectiles.get(id, {})
		if entry.is_empty():
			var node := Vfx.make_projectile(p.kind)
			add_child(node)
			node.global_position = pos
			entry = {"node": node, "kind": p.kind}
			var spell := Data.spell(str(p.kind))
			if spell.get("type","")=="lob" and p.has("landX"):
				var rad:=float(spell.get("zone",{}).get("radius",spell.get("aoe",0.0)))
				if rad>0.5:
					var warning:=MeshInstance3D.new()
					var shape:=PlaneMesh.new()
					shape.size=Vector2.ONE*rad*2.0
					warning.mesh=shape
					warning.material_override=Vfx.ring_material(Data.spell_color(str(p.kind)),1.15,.045,.12)
					warning.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
					add_child(warning)
					warning.global_position=Vector3(p.landX,p.landY+.045,p.landZ)
					entry.telegraph=warning
			projectiles[id] = entry
		entry.pos = pos
		entry.vel = vel
		entry.age = 0.0
	for id in projectiles.keys():
		if not list.has(id):
			projectiles[id].node.queue_free()
			if projectiles[id].has("telegraph"): projectiles[id].telegraph.queue_free()
			projectiles.erase(id)


func _sync_zones(list: Dictionary) -> void:
	var pulls: Array = []
	var wells: Array = []
	for id in list:
		var z: Dictionary = list[id]
		var pos := Vector3(z.x, z.y, z.z)
		if not zones.has(id):
			var node := CataclysmEffects.frost_patch(float(z.radius)) if z.kind=="ult_frost_age" else Vfx.make_zone(z.kind, z.radius)
			add_child(node)
			node.global_position = pos
			if cam.first_person and local and node.has_node("Pillar") and pos.distance_to(local.global_position) < 2.0:
				node.get_node("Pillar").visible = false   # the light column would wrap the camera
			zones[id] = {"node": node, "kind": z.kind, "pos": pos, "radius": float(z.radius)}
		var def: Dictionary = Data.spell(z.kind).get("zone", {})
		if def.get("pull", 0.0) > 0.0:
			wells.append({"pos": pos + Vector3.UP * 1.2, "radius": float(z.radius)})
			if local and (int(z.team)!=local.team if z.has("team") else _is_enemy(z.owner, Net.session_id)):
				pulls.append({"pos": pos, "radius": float(z.radius), "pull": float(def.pull)})
	for id in zones.keys():
		if not list.has(id):
			var entry: Dictionary = zones[id]
			var node: Node3D = entry.node
			if Data.element_of(entry.kind) == "gravity" and Data.spell(entry.kind).get("zone", {}).get("pull", 0.0) > 0.0:
				Vfx.gravity_collapse(self, entry.pos, entry.radius)
				_trauma_at(entry.pos, 0.35)
			var tw := node.create_tween()
			tw.tween_property(node, "scale", Vector3(0.01, 0.01, 0.01), 0.25).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_IN)
			tw.tween_callback(node.queue_free)
			zones.erase(id)
	arena.set_wells(wells)
	if local:
		local.gravity_zones = pulls


func _trauma_at(pos: Vector3, amount: float) -> void:
	if local:
		var d := local.global_position.distance_to(pos)
		cam.add_trauma(amount * clampf(1.0 - d / 24.0, 0.0, 1.0))


func _is_enemy(a: String, b: String) -> bool:
	var players: Dictionary = state.get("players", {})
	if a == b or not players.has(a) or not players.has(b):
		return a != b
	return players[a].team != players[b].team


# ------------------------------------------------------------------ server events

func _on_message(type: String, data: Variant) -> void:
	if not online or not (data is Dictionary):
		return
	match type:
		"cast_rejected":
			cooldowns[str(data.spell)]=clock+float(data.get("cooldown",0.0))
			_cast_ready_at=maxf(_cast_ready_at,clock+float(data.get("recovery",0.0)))
			if data.get("spell","")=="ice_freeze" and float(data.get("cooldown",0.0))<=0.01:
				hud.ritual_notice("Muralha precisa de chão livre")
		"wall_placed":
			if local:
				local.play_cast("ice_freeze")
				cam.cast_kick()
				audio.cast()
				crosshair.kick()
		"cataclysm":
			var u := Data.ultimate(str(data.id))
			if not u.is_empty():
				hud.ritual_notice("%s invocou %s" % [data.name,u.name],Color(u.color))
				audio.ritual(str(data.id))
				cam.add_trauma(0.45)
		"cataclysm_impact":
			var at:=Vector3(data.x,data.y,data.z)
			CataclysmEffects.impact(self,str(data.id),at,float(data.r))
			var ult := Data.ultimate(str(data.id))
			arena.react_spell(str(ult.get("element","fire")),at,float(data.r))
			audio.world("fracture" if data.id=="meteorfall" else "crystal",at)
			_trauma_at(at,0.66)
		"reaction":
			var target: Wizard = wizards.get(data.target)
			if target:
				var color:=Color("ffe67b") if data.kind=="conduct" else Color("b7efff")
				if data.target==Net.session_id:
					hud.ritual_notice("CONDUTOR" if data.kind=="conduct" else "CONGELADO" if data.kind=="freeze" else "VAPOR",color)
				else:
					Vfx.burst(self,target.global_position+Vector3.UP,{"amount":16,"lifetime":.5,"vmin":1,"vmax":3,"smin":.12,"smax":.19,"colors":[color,Color(color,0)]})
		"wall_break":
			var at:=Vector3(data.x,data.y+.6,data.z)
			Vfx.spawn_impact(self,"ice",at)
			audio.world("crystal",at)
		"trap":
			arena.arm_trap(str(data.id), float(data.get("t", 0.9)))
		"impact":
			var pos := Vector3(data.x, data.y, data.z)
			arena.react_spell(str(data.kind), pos, float(data.get("r", 0.0)), Vector3(data.get("dx",0.0),0.0,data.get("dz",0.0)))
			audio.spell_impact(str(data.kind),pos)
			# A blast at your own feet (nova, leap) would cover the first-person view: rings only.
			var at_eye := cam.first_person and local != null and local.alive 				and pos.distance_to(local.global_position) < 2.5
			if at_eye:
				if Data.spell(str(data.kind)).get("type","") in ["nova","leap"]:
					SpellSignatures.impact(self,str(data.kind),pos,Vector3.ZERO)
				Vfx.shockwave(self, pos + Vector3.UP * 0.1, Data.spell_color(data.kind), 3.0, 0.35, 0.1)
				cam.add_trauma(0.2)
			else:
				var fly := Vector3(data.get("dx", 0.0), 0.0, data.get("dz", 0.0))
				_trauma_at(pos, Vfx.spawn_impact(self, data.kind, pos, fly))
			if data.has("r"):   # nova: a blast ring as wide as the hit area
				var nc := Data.spell_color(data.kind)
				Vfx.shockwave(self, pos + Vector3.UP * 0.15, nc, float(data.r), 0.4, 0.14)
				Vfx.shockwave(self, pos + Vector3.UP * 0.6, nc.lightened(0.3), float(data.r) * 0.8, 0.3, 0.08, 0.06)
				Vfx.ground_decal(self, pos, nc, float(data.r) * 0.7, 2.5, 0.6)
				_trauma_at(pos, 0.3)
		"struct_hit":
			var sh: Structure = arena.structures.get(data.id)
			if sh:
				sh.on_hit(float(data.amount), str(data.get("kind","")))
		"struct_break":
			var sb: Structure = arena.structures.get(data.id)
			if sb:
				var origin := Vector3(data.x, data.y, data.z)
				sb.break_apart(Data.element_of(data.kind), origin, Vector3(data.dx, 0, data.dz))
				arena.react_spell(str(data.kind), sb.global_position, sb.footprint()+0.8, Vector3(data.dx,0,data.dz))
				audio.world("crystal" if sb.kind == "crystal" else "fracture", sb.global_position)
				print("[game] structure %s (%s) broken by %s" % [data.id, sb.kind, data.kind])
				_trauma_at(sb.global_position, 0.3 + float(sb.def.h) * 0.04)
		"hit":
			var w: Wizard = wizards.get(data.target)
			if w == null:
				return
			w.flash_hit()
			var color := Color(1, 0.95, 0.85)
			if data.by == Net.session_id:
				color = Color("ffd23d")
				crosshair.hit()
			elif data.target == Net.session_id:
				color = Color("ff5050")
				hud.flash_damage(data.amount)
				cam.add_trauma(0.12 + data.amount / 80.0)
			var amount: float = data.amount
			var txt := str(roundi(amount)) if amount >= 1.5 else "%.1f" % amount
			Vfx.float_text(self, w.global_position + Vector3.UP * 2.3, txt, color, amount >= 15.0)
		"heal":
			var hw: Wizard = wizards.get(data.target)
			if hw and data.amount > 0:
				Vfx.float_text(self, hw.global_position + Vector3.UP * 2.3, "+%d" % data.amount, Color("7dff9a"), true)
		"knock":
			if local:
				local.apply_knock(Vector3(data.x, data.y, data.z))
				cam.add_trauma(0.25)
		"respawn":
			if local:
				local.teleport(Vector3(data.x, data.y, data.z), data.ry)
				cam.yaw = float(data.ry) - PI
				cam.pitch = -0.08
		"kill":
			_on_kill(data)
		"match_end":
			cam.add_trauma(0.4)


func _on_kill(data: Dictionary) -> void:
	var players: Dictionary = state.get("players", {})
	var victim: Dictionary = players.get(data.victim, {})
	var killer: Dictionary = players.get(data.killer, {})
	print("[game] %s -> %s (%s) | phase=%s A=%s B=%s" % [killer.get("name", "-"), victim.get("name", "?"), data.kind,
		state.get("phase", ""), state.get("scoreA", 0), state.get("scoreB", 0)])
	hud.add_kill(killer.get("name", ""), Data.team_color(killer.get("team", 0)).lightened(0.3),
		victim.get("name", "?"), Data.team_color(victim.get("team", 0)).lightened(0.3), data.kind)
	if data.killer == Net.session_id and data.killer != "":
		cam.add_trauma(0.35)
		var w: Wizard = wizards.get(data.victim)
		if w:
			Vfx.float_text(self, w.global_position + Vector3.UP * 2.8, "ABATE!", Color("ffd23d"), true)


# ------------------------------------------------------------------ input

func _unhandled_input(event: InputEvent) -> void:
	if not online:
		return
	if event is InputEventMouseButton and event.pressed:
		match event.button_index:
			MOUSE_BUTTON_LEFT:
				if Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
					Input.mouse_mode = Input.MOUSE_MODE_CAPTURED   # first click only grabs the mouse
				else:
					cast_held = true
			MOUSE_BUTTON_WHEEL_UP:
				_select((selected - 1 + Data.equipped.size()) % Data.equipped.size())
			MOUSE_BUTTON_WHEEL_DOWN:
				_select((selected + 1) % Data.equipped.size())
	for i in Data.equipped.size():
		if event.is_action_pressed("spell_%d" % (i + 1)):
			_select(i)
	if event.is_action_pressed("ultimate") and local and local.alive:
		var me: Dictionary = state.get("players", {}).get(Net.session_id,{})
		if state.get("phase","")=="playing" and int(me.get("ultCharge",0))>=int(Data.combat.get("ultimateKills",3)) and not me.get("ultUsed",false) and str(state.get("cataclysm","")).is_empty() and local.stun<=0.0:
			Net.send("ultimate")
	elif event.is_action_pressed("next_spell"):
		_select((selected + 1) % Data.equipped.size())
	elif event.is_action_pressed("prev_spell"):
		_select((selected - 1 + Data.equipped.size()) % Data.equipped.size())


func _input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and not event.pressed:
		cast_held = false
	if not online:
		return
	var captured := Input.mouse_mode == Input.MOUSE_MODE_CAPTURED
	if event is InputEventMouseMotion and captured:
		cam.look(event.relative, MOUSE_SENSITIVITY)
	elif event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE and captured:
		# First Esc frees the mouse (lobby buttons, other windows); a second Esc leaves the room.
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
		cast_held = false
		get_viewport().set_input_as_handled()


func _select(i: int) -> void:
	if i == selected:
		return
	selected = i
	hud.set_selected(i)
	cam.set_element(Data.equipped[i].id)
	Net.send("select", {"spell": Data.equipped[i].id})


func _try_cast() -> void:
	if local == null or not local.alive or not local.input_enabled or local.stun > 0.0:
		return
	var spell: Dictionary = Data.equipped[selected]
	var me: Dictionary = state.get("players", {}).get(Net.session_id, {})
	if me.get("mana", 0.0) < spell.cost or clock < cooldowns.get(spell.id, 0.0) or clock < _cast_ready_at:
		return
	cooldowns[spell.id] = clock + float(spell.cooldown)
	_cast_ready_at=clock+float(Data.combat.get("castRecovery",0.34))+0.025
	Net.send("cast", {"spell": spell.id, "x": aim_point.x, "y": aim_point.y, "z": aim_point.z})
	local.facing_ry = atan2(aim_point.x - local.global_position.x, aim_point.z - local.global_position.z)
	if spell.type=="wall":
		cast_held=false
		return
	local.play_cast(spell.id)
	cam.cast_kick()
	audio.cast()
	crosshair.kick()


func _update_aim() -> void:
	var fp := local != null and local.alive
	if fp:
		# First person: whatever is under the crosshair (floor, structure, wizard).
		var from := cam.global_position
		var dir := -cam.global_basis.z
		var q := PhysicsRayQueryParameters3D.create(from, from + dir * AIM_RANGE, 1 | 2, [local.get_rid()])
		var hit := get_world_3d().direct_space_state.intersect_ray(q)
		if hit:
			aim_point = hit.position
		else:
			# Sky: aim along the view, landing point on the floor plane for lobbed spells.
			var flat := Vector3(dir.x, 0, dir.z).normalized()
			aim_point = Vector3(from.x, 0, from.z) + flat * AIM_RANGE * 0.5
		local.view_yaw = cam.yaw
	crosshair.visible = fp
	if local:
		local.aim_point = aim_point
	cam.aim_point = aim_point
	var spell: Dictionary = Data.equipped[selected]
	var c := Color(spell.color)
	reticle_mat.set_shader_parameter("color", c)
	var size := 1.4
	if spell.type == "lob":
		size = float(spell.get("zone", {}).get("radius",spell.get("aoe",1.0))) * 2.0
	elif spell.type in ["self","nova"]:
		size = float(spell.get("aoe",spell.radius)) * 2.0
	reticle.scale = Vector3(size / 1.4, 1, size / 1.4)
	var at := local.global_position if (spell.type in ["self","nova"] and local) else aim_point
	if spell.type=="wall" and local:
		var v:=Vector3(aim_point.x-local.global_position.x,0,aim_point.z-local.global_position.z)
		at=local.global_position+v.normalized()*clampf(v.length(),2.5,float(spell.range))
		reticle.scale=Vector3(float(spell.wall.width)/1.4,1.0,float(spell.wall.depth)/1.4)
		reticle.rotation.y=atan2(v.x,v.z)
	else:
		reticle.rotation.y=0.0
	reticle.global_position = Vector3(at.x, at.y + 0.06, at.z)
	# In first person the crosshair aims straight shots; the ground ring only shows areas.
	reticle.visible = not fp or spell.type != "projectile"
	crosshair.color = c.lightened(0.35)


# ------------------------------------------------------------------ frame

func _process(dt: float) -> void:
	clock += dt
	_animate_projectiles(dt)
	if not online:
		return
	_update_aim()
	if autoplay:
		_autoplay_step()
	if cast_held:
		_try_cast()
	if local:
		var me: Dictionary = state.get("players", {}).get(Net.session_id, {})
		hud.update_cooldowns(cooldowns, clock, me.get("mana", 0.0))
		hud.update_dash(local.dash_cooldown)
		hud.update_recovery(maxf(0.0,_cast_ready_at-clock))
		_move_timer -= dt
		if _move_timer <= 0.0 and local.alive:
			_move_timer = MOVE_SEND_INTERVAL
			var p := local.global_position
			Net.send("move", {"x": p.x, "y": p.y, "z": p.z, "ry": local.facing_ry})
	if Input.is_action_just_pressed("scoreboard") or Input.is_action_just_released("scoreboard"):
		hud.update_state(state, Net.session_id)


## Debug/demo (--autoplay): aim at the nearest enemy and cycle spells every 1.2 s.
func _autoplay_step() -> void:
	if local == null:
		return
	var best: Wizard = null
	for w in wizards.values():
		if w != local and w.alive and _is_enemy(w.id, local.id):
			if best == null or w.global_position.distance_to(local.global_position) < best.global_position.distance_to(local.global_position):
				best = w
	if best:
		cam.look_toward(best.global_position + Vector3.UP * 0.9)
	cast_held = best != null
	if fmod(clock, 1.2) < get_process_delta_time():
		_select((selected + 1) % Data.equipped.size())


## Projectiles: extrapolate from the last server sample, then ease the drawn position toward it.
func _animate_projectiles(dt: float) -> void:
	for entry in projectiles.values():
		entry.age += dt
		var def: Dictionary = Data.spell(entry.kind)
		var predicted: Vector3 = entry.pos + entry.vel * entry.age
		var vel: Vector3 = entry.vel
		if def.get("type", "") == "lob":
			var g: float = def.get("gravity", 25.0)
			predicted.y -= 0.5 * g * entry.age * entry.age
			vel.y -= g * entry.age
		var node: Node3D = entry.node
		node.global_position = node.global_position.lerp(predicted, 1.0 - exp(-25.0 * dt))
		if cam.first_person and local and local.alive:
			# A spell right at the eye fills the screen: show it once it is a few steps away.
			var near := 4.0 if node.has_meta("upright") else 1.6 * maxf(1.0, def.get("vfxScale", 1.0))
			node.visible = node.global_position.distance_to(cam.global_position) > near
		if node.has_meta("upright"):
			continue                                     # tornado: stays vertical, spins itself
		if vel.length() > 0.1:
			node.look_at(node.global_position + vel, Vector3.UP if absf(vel.normalized().y) < 0.99 else Vector3.FORWARD)
			node.rotate_object_local(Vector3.UP, PI)     # look_at aims -Z; the visuals face +Z


func _exit_tree() -> void:
	CitadelArt.clear_cache()
	ArcaneVfx.clear_cache()
