class_name CataclysmEffects
extends Node3D
## Authoritative state supplies mark positions/times. This node only renders and restores the local arena.
var arena: Arena
var kind := ""
var _environment: Environment
var _original_sky: Sky
var _original: Dictionary = {}
var _sun: DirectionalLight3D
var _sun_color: Color
var _sun_energy: float
var _weather: Node3D
var _overlays: Array[MeshInstance3D] = []
var _marks: Dictionary = {}
var _strength := 0.0
var _goal := 0.0
var _elapsed := 0.0
var _rotation_ring: Node3D
var _light_color := Color.WHITE
var _fog_color := Color.WHITE
var _base_clock := 0.0
const COLORS := {"meteorfall":Color("ff8041"),"astral_shift":Color("c08bff"),"frost_age":Color("b7efff")}


func bind_map(map: Arena) -> void:
	clear()
	arena=map
	for n in arena.get_children():
		if n is WorldEnvironment:
			_environment=n.environment
		elif n is DirectionalLight3D and n.shadow_enabled:
			_sun=n
	if not _environment or not _sun:
		return
	_original_sky=_environment.sky
	_original = {"fog":_environment.fog_light_color,"density":_environment.fog_density,
		"fog_sky":_environment.fog_sky_affect,"ambient":_environment.ambient_light_color,
		"ambient_source":_environment.ambient_light_source,"ambient_energy":_environment.ambient_light_energy,
		"exposure":_environment.tonemap_exposure}
	_sun_color=_sun.light_color
	_sun_energy=_sun.light_energy


func sync(s: Dictionary) -> void:
	var next := str(s.get("cataclysm",""))
	if next != kind:
		clear()
		if next in COLORS:
			_begin(next)
	if kind.is_empty():
		return
	_base_clock=float(s.get("clock",0.0))
	_goal=1.0 if _base_clock>=float(s.get("cataclysmStart",0.0)) else 0.58
	var data: Dictionary=s.get("marks",{})
	for id in data:
		var m: Dictionary=data[id]
		if not _marks.has(id):
			_add_mark(id,m)
		_marks[id].at=float(m.at)
	for id in _marks.keys():
		if not data.has(id):
			_marks[id].node.queue_free()
			_marks.erase(id)


func _begin(id: String) -> void:
	if not is_instance_valid(arena) or not _environment:
		return
	kind=id
	_goal=0.58
	_elapsed=0.0
	var mode:=0 if id=="meteorfall" else 1 if id=="astral_shift" else 2
	var sky:=Sky.new()
	var mat:=ShaderMaterial.new()
	mat.shader=preload("res://shaders/cataclysm_sky.gdshader")
	mat.set_shader_parameter("mode",mode)
	mat.set_shader_parameter("panorama",CitadelArt.texture("sky_citadel"))
	mat.set_shader_parameter("painted",arena.def.id=="island")
	mat.set_shader_parameter("base_top",Color(str(arena.theme.skyTop)))
	mat.set_shader_parameter("base_horizon",Color(str(arena.theme.skyHorizon)))
	sky.radiance_size=Sky.RADIANCE_SIZE_64
	sky.sky_material=mat
	_environment.sky=sky
	_environment.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	_light_color=COLORS[id]
	_fog_color=Color("89584b") if mode==0 else Color("685182") if mode==1 else Color("aac8d8")
	_weather=Node3D.new()
	add_child(_weather)
	# Floor effects follow the REAL floor body (including moving islands).
	for i in arena.floor_surfaces.size():
		var entry:Dictionary=arena.floor_surfaces[i]
		var f:Dictionary=entry.def
		var mesh:=MeshInstance3D.new()
		var plane:=PlaneMesh.new()
		var ext:=Vector2(float(f.get("r",1.0))*2.0,float(f.get("r",1.0))*2.0) if f.shape=="cyl" else Vector2(f.w,f.d)
		plane.size=ext
		mesh.mesh=plane
		var fm:=ShaderMaterial.new()
		fm.shader=preload("res://shaders/cataclysm_floor.gdshader")
		fm.set_shader_parameter("mode",mode)
		fm.set_shader_parameter("extent",ext*0.5)
		fm.set_shader_parameter("disk",f.shape=="cyl")
		mesh.material_override=fm
		mesh.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		entry.body.add_child(mesh)
		mesh.position.y=0.035
		_overlays.append(mesh)
	# Bounded atmospheric particles over the full arena, not inside the camera.
	var r:=float(arena.def.radius)
	var weather:=Vfx.particles({"amount":160 if mode==2 else 90,"lifetime":3.8,"radius":r*0.72,"vmin":4.0 if mode==2 else 1.0,"vmax":8.0 if mode==2 else 2.5,
		"dir":Vector3(-0.43,-1,-0.18) if mode==2 else Vector3(0.26,-1,0.18) if mode==0 else Vector3.UP,"spread":19.0,
		"gravity":Vector3(0,-0.9,0) if mode==2 else Vector3.ZERO,"smin":0.11,"smax":0.25,
		"colors":[Color(_light_color,0.0),_light_color.lightened(0.4),Color(_light_color,0.0)]})
	weather.position.y=12.0 if mode!=1 else 3.5
	weather.visibility_aabb=AABB(Vector3(-r-8,-25,-r-8),Vector3(2*r+16,55,2*r+16))
	_weather.add_child(weather)
	if mode==1:
		# Floating debris and luminous orbital bands visibly lift from the arena's center.
		_rotation_ring=Node3D.new()
		_weather.add_child(_rotation_ring)
		_rotation_ring.position.y=8.0
		for i in 3:
			var ring:=Vfx._sphere(1.0,Vfx.energy_material(_light_color,0.6,0.0,0.9))
			var torus:=TorusMesh.new()
			torus.inner_radius=r*(0.59+0.12*i)
			torus.outer_radius=torus.inner_radius+0.16
			torus.rings=56
			torus.ring_segments=5
			ring.mesh=torus
			ring.rotation_degrees=Vector3(14+i*22,35*i,9-i*16)
			_rotation_ring.add_child(ring)
		var rng:=RandomNumberGenerator.new()
		rng.seed=842
		for i in 18:
			var stone:=Vfx._sphere(rng.randf_range(0.30,0.78),Vfx.lit_material(Color("625878"),0.1,0.9),7)
			var a:=TAU*i/18.0
			stone.position=Vector3(cos(a)*r*0.73,rng.randf_range(-2,7),sin(a)*r*0.73)
			stone.rotation=Vector3(rng.randf(),rng.randf(),rng.randf())
			stone.scale=Vector3(1.5,0.6,1.1)
			_rotation_ring.add_child(stone)


func _add_mark(id: String, m: Dictionary) -> void:
	var root:=Node3D.new()
	add_child(root)
	root.global_position=Vector3(m.x,m.y+0.065,m.z)
	var disc:=MeshInstance3D.new()
	var plane:=PlaneMesh.new()
	plane.size=Vector2.ONE*float(m.radius)*2.0
	disc.mesh=plane
	var mat:=ShaderMaterial.new()
	mat.shader=preload("res://shaders/cataclysm_warning.gdshader")
	mat.set_shader_parameter("tint",COLORS[kind])
	disc.material_override=mat
	disc.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	root.add_child(disc)
	var meteor:Node3D
	if kind=="meteorfall":
		meteor=SpellSignatures.meteor(Color("ff8041"),1.8)
		root.add_child(meteor)
		meteor.visible=false
	_marks[id]={"node":root,"mat":mat,"meteor":meteor,"at":float(m.at)}


func _process(dt:float) -> void:
	if kind.is_empty() or not is_instance_valid(_sun):
		return
	_elapsed+=dt
	_base_clock+=dt
	_strength=lerpf(_strength,_goal,1.0-exp(-2.2*dt))
	_sun.light_color=_sun_color.lerp(_light_color,_strength*0.88)
	_sun.light_energy=lerpf(_sun_energy,0.62 if kind!="frost_age" else 0.78,_strength)
	_environment.fog_light_color=_original.fog.lerp(_fog_color,_strength)
	_environment.fog_density=lerpf(float(_original.density),0.012 if kind=="frost_age" else 0.011,_strength)
	_environment.fog_sky_affect=lerpf(float(_original.fog_sky),0.08 if kind=="frost_age" else 0.19,_strength)
	_environment.ambient_light_color=_original.ambient.lerp(_fog_color.lightened(.15),_strength)
	_environment.ambient_light_energy=lerpf(float(_original.ambient_energy),0.43 if kind=="frost_age" else 0.50,_strength)
	if is_instance_valid(_rotation_ring):
		_rotation_ring.rotate_y(dt*0.17)
		_rotation_ring.position.y=8.0+sin(_elapsed*.8)*2.0
	for mark in _marks.values():
		var remaining:=float(mark.at)-_base_clock
		mark.mat.set_shader_parameter("progress",clampf(1.0-remaining/1.8,0.0,1.0))
		if is_instance_valid(mark.meteor):
			mark.meteor.visible=remaining<1.2
			var t:=clampf(remaining/1.2,0.0,1.0)
			mark.meteor.position=Vector3(-t*9.0,t*28.0,t*6.0)
			mark.meteor.rotation=Vector3(0.65,0.6,0.25)


func clear() -> void:
	for mark in _marks.values():
		if is_instance_valid(mark.node): mark.node.queue_free()
	_marks.clear()
	for mesh in _overlays:
		if is_instance_valid(mesh): mesh.queue_free()
	_overlays.clear()
	if is_instance_valid(_weather): _weather.queue_free()
	_weather=null
	_rotation_ring=null
	if not kind.is_empty() and is_instance_valid(_environment):
		_environment.sky=_original_sky
		_environment.fog_light_color=_original.fog
		_environment.fog_density=_original.density
		_environment.fog_sky_affect=_original.fog_sky
		_environment.ambient_light_color=_original.ambient
		_environment.ambient_light_source=_original.ambient_source
		_environment.ambient_light_energy=_original.ambient_energy
		if is_instance_valid(_sun):
			_sun.light_color=_sun_color
			_sun.light_energy=_sun_energy
	kind=""
	_strength=0.0
	_goal=0.0


static func impact(parent:Node,id:String,pos:Vector3,r:float) -> void:
	match id:
		"meteorfall":
			SpellSignatures.impact(parent,"fire_meteor",pos,Vector3.ZERO)
			Vfx.shockwave(parent,pos+Vector3.UP*.08,Color("ffce65"),r,.55,.15)
			Vfx.ground_decal(parent,pos,Color("321314"),r*.88,8.0,.15)
		"astral_shift":
			SpellSignatures.impact(parent,"gravity_repulse",pos,Vector3.ZERO)
			Vfx.burst(parent,pos,{"amount":37,"lifetime":1.25,"radius":r*.7,"dir":Vector3.UP,"spread":24.0,"vmin":5,"vmax":10,"gravity":Vector3(0,-2,0),"smin":.12,"smax":.4,"colors":[Color("ddccff"),Color("a773ff"),Color(0.5,0.3,1,0)]})
		"frost_age":
			SpellSignatures.impact(parent,"ice_nova",pos,Vector3.ZERO)
			Vfx.ground_decal(parent,pos,Color("a0e7ff"),r*.95,4.3,.35)
	Vfx.shockwave(parent,pos+Vector3.UP*.13,COLORS.get(id,Color.WHITE),r,.72,.09)


static func frost_patch(radius:float) -> Node3D:
	var node:=Node3D.new()
	var plane:=PlaneMesh.new()
	plane.size=Vector2.ONE*radius*2.0
	var mi:=MeshInstance3D.new()
	mi.mesh=plane
	var mat:=ShaderMaterial.new()
	mat.shader=preload("res://shaders/cataclysm_floor.gdshader")
	mat.set_shader_parameter("mode",2)
	mat.set_shader_parameter("extent",Vector2.ONE*radius)
	mi.material_override=mat
	mi.position.y=.09
	mi.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	node.add_child(mi)
	return node
