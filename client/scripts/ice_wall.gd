class_name IceWall
extends StaticBody3D
## Server-defined temporary cover. A fused, fractured row of crystalline buttresses.
## Only the authoritative rectangular collider affects gameplay.
var _visual: Node3D
var _materials: Array[ShaderMaterial] = []
var config: Dictionary

func _ice(c:Color) -> ShaderMaterial:
	var m:=ShaderMaterial.new()
	m.shader=preload("res://shaders/ice_wall.gdshader")
	m.set_shader_parameter("crystal",c)
	_materials.append(m)
	return m

func setup(def: Dictionary) -> void:
	config = def.duplicate()
	collision_layer=1
	collision_mask=0
	position=Vector3(def.x,def.y,def.z)
	rotation.y=float(def.ry)
	var dimensions:=Vector3(def.w,def.h,def.d)
	var collider:=CollisionShape3D.new()
	var box:=BoxShape3D.new()
	box.size=dimensions
	collider.shape=box
	collider.position.y=dimensions.y*0.5
	add_child(collider)
	_visual=Node3D.new()
	add_child(_visual)
	# Central opaque backing is deliberately narrow: the faceted front and backs
	# are the face of the obstacle, not hidden behind a rectangular slab.
	var core:=MeshInstance3D.new()
	var slab:=BoxMesh.new()
	slab.size=dimensions*Vector3(1.0,.91,.56)
	core.mesh=slab
	core.material_override=_ice(Color("4a91b9"))
	core.position.y=slab.size.y*0.5
	_visual.add_child(core)
	var colors:Array[Color]=[Color("9cd8f1"),Color("4a95bd"),Color("71bad9"),Color("c0ecfa")]
	for side in [-1.0,1.0]:
		for i in 9:
			var pillar:=MeshInstance3D.new()
			var crystal:=CylinderMesh.new()
			crystal.top_radius=0.08+0.08*float(i%3)
			crystal.bottom_radius=0.29+0.08*float((i+1)%3)
			crystal.radial_segments=5
			crystal.height=dimensions.y*(0.89+0.11*sin(float(i)*1.8+1.0)*sin(float(i)*1.8+1.0))
			pillar.mesh=crystal
			pillar.position=Vector3(-dimensions.x*0.5+(i+0.5)*dimensions.x/9.0,crystal.height/2.0,side*dimensions.z*.30)
			pillar.rotation.y=i*0.67+side*.33
			pillar.scale.z=0.60
			pillar.material_override=_ice(colors[(i+(0 if side>0 else 2))%colors.size()])
			_visual.add_child(pillar)
			# Narrow jagged shards up the faces supply a chunky icy silhouette.
			if i%2==0:
				var splinter:=MeshInstance3D.new()
				var shard:=CylinderMesh.new()
				shard.top_radius=0.0
				shard.bottom_radius=0.19
				shard.height=dimensions.y*.56
				shard.radial_segments=5
				splinter.mesh=shard
				splinter.position=pillar.position+Vector3(.13,-dimensions.y*.18,side*.10)
				splinter.scale.z=.54
				splinter.rotation.z=sin(i*.9)*.22
				splinter.material_override=_ice(Color("bfefff"))
				_visual.add_child(splinter)
	var tween:=create_tween()
	_visual.scale.y=0.06
	tween.tween_property(_visual,"scale:y",1.0,0.21).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)

func sync(def: Dictionary) -> void:
	var hp:=clampf(float(def.hp)/float(def.maxHp),0.0,1.0)
	for m in _materials:
		m.set_shader_parameter("integrity",hp)
