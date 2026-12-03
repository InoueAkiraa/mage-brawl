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
	room = client.join_or_create("brawl", {"name": player_name, "mode": mode, "loadout": Data.loadout_ids()})
	if room == null:
		connection_failed.emit("Falha ao criar a conexão (GDExtension carregada?)")
		return
	room.joined.connect(_on_joined)
	room.state_changed.connect(_on_state_changed)
	room.message_received.connect(_on_message)
	room.error.connect(_on_error)
	room.left.connect(_on_left)


func leave() -> void:
	if room != null and room.connected:
		room.leave()
	room = null
	state = {}
	session_id = ""


func send(type: String, data = null) -> void:
	if room != null and room.connected:
		room.send_message(type, data)


func is_online() -> bool:
	return room != null and room.connected


func _on_joined() -> void:
	session_id = room.get_session_id()
	print("[net] joined room %s as %s" % [room.get_id(), session_id])
	connected.emit()


func _on_state_changed() -> void:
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
	room = null
	session_id = ""
	disconnected.emit("%s (%d)" % [reason, code])


func _exit_tree() -> void:
	leave()
