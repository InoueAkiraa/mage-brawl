extends Node
## Colyseus connection (autoload "Net").
## The room state arrives as a Dictionary snapshot on every patch (no GDScript schema classes),
## and server events arrive as messages.

signal connected
signal connection_failed(message: String)
signal state_updated(state: Dictionary)
signal message(type: String, data: Variant)
signal disconnected(reason: String)

var client = null
var room = null
var session_id := ""
var state: Dictionary = {}
var endpoint := "ws://localhost:2567"


func join(server_url: String, player_name: String, mode: String) -> void:
	leave()
	endpoint = server_url
	client = Colyseus.Client.new(server_url)
	room = client.join_or_create("brawl", {"name": player_name, "mode": mode, "loadout": Data.loadout_ids(), "ultimate": Data.ultimate_id})
	if room == null:
		connection_failed.emit("Falha ao criar a conexão (GDExtension carregada?)")
		return
	room.joined.connect(_on_joined)
	room.state_changed.connect(_on_state_changed)
	room.message_received.connect(_on_message)
	room.error.connect(_on_error)
	room.left.connect(_on_left)


func leave() -> void:
	# Native Colyseus may deliver a queued state patch while a room is leaving.
	# Disconnect the old room before clearing it so it cannot touch a future join.
	var old_room = room
	room = null
	state = {}
	session_id = ""
	if old_room != null:
		if old_room.joined.is_connected(_on_joined): old_room.joined.disconnect(_on_joined)
		if old_room.state_changed.is_connected(_on_state_changed): old_room.state_changed.disconnect(_on_state_changed)
		if old_room.message_received.is_connected(_on_message): old_room.message_received.disconnect(_on_message)
		if old_room.error.is_connected(_on_error): old_room.error.disconnect(_on_error)
		if old_room.left.is_connected(_on_left): old_room.left.disconnect(_on_left)
		if old_room.connected:
			old_room.leave()
	client = null


func send(type: String, data = null) -> void:
	if room != null and room.connected:
		room.send_message(type, data)


func is_online() -> bool:
	return room != null and room.connected


func _on_joined() -> void:
	if room == null:
		return
	session_id = room.get_session_id()
	print("[net] joined room %s as %s" % [room.get_id(), session_id])
	connected.emit()


func _on_state_changed() -> void:
	if room == null:
		return
	var s = room.get_state()
	if s is Dictionary:
		state = s
		state_updated.emit(state)


func _on_message(type: Variant, data: Variant) -> void:
	message.emit(str(type), data)


func _on_error(code: int, msg: String) -> void:
	push_warning("Colyseus error %d: %s" % [code, msg])
	if session_id == "":
		connection_failed.emit("Erro %d: %s" % [code, msg])


func _on_left(code: int, reason: String) -> void:
	if room == null:
		return
	leave()
	disconnected.emit("%s (%d)" % [reason, code])


func _exit_tree() -> void:
	leave()
