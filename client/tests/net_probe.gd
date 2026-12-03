extends SceneTree
## Headless probe: joins the running server with the Godot Colyseus SDK, fills bots, starts,
## casts, and prints the state snapshot shape plus the messages received.
## godot --headless --path client --script res://tests/net_probe.gd

var client
var room
var got := {}
var frames := 0
var done := false


func _initialize() -> void:
	Engine.max_fps = 60   # headless otherwise spins thousands of frames per second
	client = Colyseus.Client.new("ws://localhost:2567")
	room = client.join_or_create("brawl", {"name": "Probe", "mode": "ffa"})
	room.joined.connect(func(): print("JOINED session=", room.get_session_id()))
	room.message_received.connect(func(t, d):
		got[str(t)] = got.get(str(t), 0) + 1
		if got[str(t)] == 1:
			print("MSG ", t, " -> ", d))
	room.error.connect(func(c, m): print("ERROR ", c, " ", m))


func _process(_delta: float) -> bool:
	Colyseus.poll()
	frames += 1
	if frames == 60:
		room.send_message("fill_bots", null)
	if frames == 90:
		var s = room.get_state()
		print("STATE type=", typeof(s), " keys=", (s as Dictionary).keys())
		var players: Dictionary = s.players
		var first = players.values()[0]
		print("PLAYER sample=", first)
		room.send_message("start", null)
	if frames > 300 and frames % 20 == 0:
		var s: Dictionary = room.get_state()
		var me: Dictionary = s.players[room.get_session_id()]
		for id in s.players:
			if id != room.get_session_id():
				var p: Dictionary = s.players[id]
				room.send_message("cast", {"spell": "fire", "x": p.x, "y": p.y, "z": p.z})
				break
		if s.projectiles.size() > 0:
			print("PROJECTILE sample=", s.projectiles.values()[0], " phase=", s.phase, " me.hp=", me.hp)
	if frames > 700:
		print("MESSAGES ", got)
		room.leave()
		quit(0)
	return false
