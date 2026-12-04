class_name SpellSignatures
extends RefCounted
## Variant-specific original geometry and motion; no asset pack needed.
## Thin spell silhouettes differ before hit, and impact choreography matches gameplay.
static func _mesh(parent: Node3D, mesh: Mesh, mat: Material, pos: Vector3, scl := Vector3.ONE) -> MeshInstance3D:
	var m := MeshInstance3D.new()
	m.mesh=mesh
	m.material_override=mat
	m.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	m.position=pos
	m.scale=scl
	parent.add_child(m)
	return m


static func _torus(parent:Node3D,r:float,c:Color,at:Vector3,rot:Vector3,thickness:=0.08) -> MeshInstance3D:
	var t:=TorusMesh.new()
	t.inner_radius=maxf(0.02,r-thickness)
	t.outer_radius=r+thickness
	t.rings=24
	t.ring_segments=5
	var m:=_mesh(parent,t,Vfx.energy_material(c,1.2,0.3,1.1),at)
	m.rotation=rot
	return m


static func _ember(parent:Node3D,c:Color,amount:int,size:float) -> void:
	parent.add_child(Vfx.particles({"amount":amount,"lifetime":0.65,"radius":size*.35,"dir":Vector3.FORWARD,"spread":29.0,
		"vmin":2.0,"vmax":5.0,"gravity":Vector3(0,1.4,0),"smin":size*.12,"smax":size*.3,
		"colors":[Color("ffe3a2"),c,Color(c,0.0)]}))


static func meteor(c:Color,size:float=1.0) -> Node3D:
	var root:=Node3D.new()
	var tumble:=Vfx.Spinner.new()
	tumble.spin=Vector3(3.0,4.5,2.0)
	root.add_child(tumble)
	var rock_mat:=Vfx.lit_material(Color("392b2a"),0.06,0.96)
	var rock:=CitadelArt.make_model("boulder",{"Slate":rock_mat,"Moss":rock_mat})
	if rock:
		CitadelArt.fit_to_footprint(rock,Vector3(1.32,1.28,1.32)*size)
		rock.position.y=-size*.65
		tumble.add_child(rock)
	else:
		tumble.add_child(Vfx._sphere(size*.63,rock_mat,9))
	var glow:=Vfx._sphere(size*.72,Vfx.energy_material(c,1.6,0.06,1.0),13)
	glow.scale=Vector3(.97,.97,1.14)
	root.add_child(glow)
	for i in 3:
		var a:=i*TAU/3.0
		var m:=Vfx._sphere(size*.18,Vfx.energy_material(Color("ffbc57"),1.8,.3,.65),8)
		m.position=Vector3(cos(a)*size*.5,sin(a)*size*.5,-size*.55)
		m.scale=Vector3(.8,.8,3.0)
		root.add_child(m)
	_ember(root,c,30,size)
	root.add_child(Vfx._light(c,2.0,size*4.0))
	ArcaneVfx.decorate_projectile(root,"fire",c)
	return root


static func projectile(id:String,c:Color) -> Node3D:
	if id=="fire_meteor":
		return meteor(c)
	var root:=Node3D.new()
	match id:
		"fire_fan":
			var blade:=Vfx._sphere(.27,Vfx.energy_material(Color("ffd087"),1.9,.6,1.0),12)
			blade.scale=Vector3(.65,.4,3.3)
			root.add_child(blade)
			_ember(root,c,15,.8)
		"water_wave":
			# Broad curling breaker instead of a scaled water orb. Physical hit width is read from its crest.
			for i in 7:
				var x:float=(float(i)-3.0)*.24
				var water:=Vfx._sphere(.30,Vfx.water_material(),16)
				water.position=Vector3(x,-.05+(1.0-absf(x))*.50,.18-absf(x)*.32)
				water.scale=Vector3(1.15,2.0,.82)
				root.add_child(water)
				var foam:=Vfx._sphere(.15,Vfx.energy_material(Color("bdefff"),.7,.34,1.0),9)
				foam.position=water.position+Vector3(0,.38,.18)
				foam.scale=Vector3(1.5,.45,1.0)
				root.add_child(foam)
			root.add_child(Vfx.particles({"amount":30,"lifetime":.6,"radius":.75,"vmin":1,"vmax":3,"gravity":Vector3(0,-7,0),"smin":.12,"smax":.26,"colors":[Color("d5f9ff"),Color("7ccaff"),Color(0.2,.5,1,0)]}))
		"water_tide":
			var orb:=Vfx._sphere(.48,Vfx.water_material(),18)
			orb.scale=Vector3(1.0,1.32,1.0)
			root.add_child(orb)
			_torus(root,.56,c,Vector3.ZERO,Vector3(.3,0,0),.031)
		"thunder_chain":
			var glow:=Vfx._sphere(.18,Vfx.energy_material(Color("fff2a3"),2.3,.95,1.1))
			glow.scale=Vector3(.8,.8,3.0)
			root.add_child(glow)
			var arc:=Vfx.Crackle.new()
			arc.radius=.50;arc.arcs=2;arc.color=c;arc.thickness=.022
			root.add_child(arc)
		"thunder_storm":
			var cloud:=Vfx._sphere(.56,Vfx.lit_material(Color("42465d"),.04,.95),13)
			cloud.scale=Vector3(1.4,.66,1.1)
			root.add_child(cloud)
			var arc:=Vfx.Crackle.new()
			arc.color=c;arc.arcs=4;arc.radius=.85
			root.add_child(arc)
		"rock_shards":
			var spin:=Vfx.Spinner.new()
			spin.spin=Vector3(2.0,0,12)
			root.add_child(spin)
			var shard:=Vfx._shard_mesh(1.4,.48,Vfx.lit_material(Color("89664b"),0,.9))
			_mesh(spin,shard,shard.material,Vector3.ZERO,Vector3(.82,.86,1.0)).rotation.x=PI/2
			root.add_child(Vfx.particles({"amount":9,"lifetime":.43,"radius":.2,"vmin":.1,"vmax":.6,"smin":.2,"smax":.3,"additive":false,"colors":[Color("ba9163"),Color(.35,.2,.13,0)]}))
		"gravity_mass":
			var center:=Vfx._sphere(.65,Vfx.lit_material(Color("1a1528"),.08,.42),15)
			root.add_child(center)
			var rings:=Vfx.Spinner.new()
			rings.spin=Vector3(1.5,4.0,0.7)
			root.add_child(rings)
			_torus(rings,.74,c,Vector3.ZERO,Vector3(PI/2,0,0),.075)
			_torus(rings,.74,c.lightened(.2),Vector3.ZERO,Vector3(0,0,PI*.38),.055)
			_torus(rings,.74,c,Vector3.ZERO,Vector3(PI/4,0,PI/2),.065)
			root.add_child(Vfx._light(c,1.8,4.0))
		"wind_gust":
			var spin:=Vfx.Spinner.new()
			spin.spin.z=7.0
			root.add_child(spin)
			for i in 4:
				_torus(spin,.45+float(i)*.11,Color("d7ffe8"),Vector3(0,0,-.32*i),Vector3(PI/2,0,.26*i),.035)
			root.add_child(Vfx.particles({"amount":16,"lifetime":.35,"radius":.32,"vmin":.1,"vmax":1.8,"smin":.12,"smax":.25,"colors":[Color("ccffe5"),Color(.6,.9,.7,0)]}))
		_:
			root.free()
			return null
	return root


static func impact(parent:Node,id:String,pos:Vector3,dir:Vector3) -> float:
	var c:=Data.spell_color(id)
	var ground:=pos if id in ["rock_quake","ice_nova","gravity_repulse","wind_leap","ice_freeze"] else Vector3(pos.x,maxf(pos.y-1.0,0.0),pos.z)
	match id:
		"fire_meteor":
			# Impact: dense orange shockfront, cone of real embers and long-lived scorch.
			Vfx.pop_orb(parent,pos+Vector3.UP*.35,Color("ffae4b"),2.6,.32)
			Vfx.shockwave(parent,ground+Vector3.UP*.06,Color("ffb34f"),4.2,.52,.17)
			Vfx.shockwave(parent,ground+Vector3.UP*.24,c,3.2,.62,.08,.10)
			Vfx.burst(parent,pos,{"amount":52,"lifetime":1.22,"dir":Vector3.UP,"spread":62,"vmin":3,"vmax":10,"gravity":Vector3(0,-8,0),"smin":.17,"smax":.42,"colors":[Color("fff3b1"),c,Color(.5,.11,.01,0)]})
			Vfx._smoke_column(parent,pos,1.8,3.9)
			Vfx.ground_decal(parent,ground,Color("703120"),4.2,7.0,0.12)
			Vfx.flash_light(parent,pos,c,3.1,9.0,.42)
			return .64
		"fire_fan":
			Vfx.burst(parent,pos,{"amount":14,"lifetime":.36,"dir":dir if dir.length()>.1 else Vector3.UP,"spread":65,"vmin":2,"vmax":4,"smin":.10,"smax":.24,"colors":[Color("ffdb91"),c,Color(c,0)]})
			Vfx.pop_orb(parent,pos,c,.68,.17)
			return .12
		"water_wave":
			Vfx.burst(parent,pos+Vector3.UP*.25,{"amount":40,"lifetime":.9,"dir":Vector3.UP,"spread":60,"vmin":3,"vmax":7,"gravity":Vector3(0,-15,0),"smin":.4,"smax":.9,"mesh":Vfx._droplet_mesh(.09),"colors":[Color.WHITE,Color.WHITE]})
			Vfx.shockwave(parent,ground,Color("b8eaff"),3.6,.65,.12)
			return .35
		"water_tide":
			Vfx.shockwave(parent,ground,c,4.2,.55,.11)
			Vfx.burst(parent,pos,{"amount":24,"lifetime":.8,"vmin":2,"vmax":5,"gravity":Vector3(0,-9,0),"smin":.1,"smax":.31,"colors":[Color("c9eeff"),c,Color(c,0)]})
			return .24
		"thunder_chain":
			var arc:=Vfx.Crackle.new()
			arc.color=c;arc.radius=.62;arc.arcs=3;arc.life=.22
			parent.add_child(arc);arc.global_position=pos
			Vfx.pop_orb(parent,pos,Color("fff1a3"),.65,.12)
			return .12
		"thunder_storm":
			Vfx.shockwave(parent,ground,c,3.8,.5,.07)
			var arc:=Vfx.Crackle.new()
			arc.color=c;arc.radius=1.2;arc.arcs=4;arc.life=.5
			parent.add_child(arc);arc.global_position=pos
			return .23
		"rock_shards":
			Vfx.burst(parent,pos,{"amount":9,"lifetime":.6,"vmin":2,"vmax":4,"gravity":Vector3(0,-12,0),"smin":.5,"smax":1.5,"mesh":Vfx._shard_mesh(.19,.08,Vfx.lit_material(Color("927251"),0,.92)),"colors":[Color.WHITE,Color.WHITE]})
			return .16
		"rock_quake":
			_ground_spikes(parent,ground,5.5,Color("8e7152"),false)
			Vfx.shockwave(parent,ground+Vector3.UP*.12,Color("e0b27f"),5.5,.54,.14)
			Vfx.ground_decal(parent,ground,Color("76503a"),5.3,4.2,.35)
			return .54
		"ice_nova":
			_ground_spikes(parent,ground,5.0,Color("98e8ff"),true)
			Vfx.shockwave(parent,ground+Vector3.UP*.1,c,5.0,.65,.12)
			Vfx.ground_decal(parent,ground,Color("93d9f1"),4.8,3.0,.55)
			return .36
		"ice_freeze":
			Vfx.shockwave(parent,ground+Vector3.UP*.07,c,2.5,.45,.075)
			Vfx.burst(parent,pos,{"amount":26,"lifetime":.66,"vmin":1,"vmax":5,"dir":Vector3.UP,"spread":58,"gravity":Vector3(0,-7,0),"smin":.1,"smax":.28,"colors":[Color.WHITE,c,Color(c,0)]})
			return .25
		"gravity_repulse":
			for i in 3:
				Vfx.shockwave(parent,ground+Vector3.UP*(.08+i*.62),c.lightened(.13*i),6.0-.6*i,.38+.1*i,.12,.055*i)
			Vfx.burst(parent,pos+Vector3.UP*.4,{"amount":26,"lifetime":.66,"vmin":5,"vmax":10,"spread":85.0,"dir":Vector3.UP,"smin":.1,"smax":.31,"colors":[Color.WHITE,c,Color(c,0)]})
			return .56
		"gravity_mass":
			Vfx.pop_orb(parent,pos,Color("4b2b76"),2.4,.29)
			Vfx.shockwave(parent,ground,c,3.0,.45,.16)
			_ground_spikes(parent,ground,2.6,Color("59436d"),false)
			return .42
		"wind_gust":
			for i in 2:
				Vfx.shockwave(parent,pos+Vector3.UP*.15*i,c,1.5+float(i)*.6,.35,.07,.06*i)
			return .13
		"wind_leap":
			for i in 3:
				Vfx.shockwave(parent,ground+Vector3.UP*(.1+i*.44),c,2.25-.3*i,.52,.10,i*.08)
			Vfx.burst(parent,ground,{"amount":22,"lifetime":.55,"vmin":2,"vmax":6,"dir":Vector3.UP,"spread":50,"smin":.16,"smax":.35,"colors":[Color.WHITE,c,Color(c,0)]})
			return .25
		_:
			return -1.0


static func _ground_spikes(parent:Node,pos:Vector3,r:float,c:Color,ice:bool) -> void:
	var root:=Node3D.new()
	parent.add_child(root)
	root.global_position=pos
	var m:=Vfx.lit_material(c,0.12 if ice else 0.0,.35 if ice else .87)
	var mesh:=Vfx._shard_mesh(1.1,.34,m)
	for i in 14:
		var a:=TAU*i/14.0
		var offset:=r*(.42+.45*float((i*7)%11)/10.0)
		var spike:=_mesh(root,mesh,m,Vector3(cos(a)*offset,.25,sin(a)*offset))
		spike.rotation=Vector3(sin(a)*.32,a,cos(a)*.32)
		spike.scale=Vector3(.9,.07,1.0)
		var tw:=spike.create_tween()
		tw.tween_property(spike,"scale:y",.70+.48*float(i%4)/3.0,.19).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
		tw.tween_interval(.39)
		tw.tween_property(spike,"scale:y",.01,.35)
	Vfx.auto_free(root,1.1)
