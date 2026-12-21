## SfxPool - small sound-effect player pool for Godot 4.4+ (REEBOO Labs, Footsteps SFX)
##
## Add this script as an Autoload named "Sfx" (Project > Project Settings > Globals > Autoload),
## or add it to any scene as a Node. Then:
##
##   Sfx.play("res://Footsteps_SFX/OGG/grass/grass_walk_01.ogg")
##   Sfx.play_random([stream_a, stream_b, stream_c])            # one of several variations
##   Sfx.play_variation("res://Footsteps_SFX/OGG/grass", "grass_walk")   # random grass_walk_NN
##   Sfx.play_2d("res://.../wood_run_01.ogg", global_position)            # positional, 2D
##   Sfx.play_3d("res://.../gravel_land_01.ogg", global_position)            # positional, 3D
##
## Every one-shot gets a small random pitch and volume offset, so repeated sounds do not sound identical.
## play_variation() never repeats the same file twice in a row.
extends Node
class_name SfxPool

@export var voices: int = 16                ## simultaneous one-shots (oldest voice is reused when full)
@export var voices_2d: int = 12
@export var voices_3d: int = 12
@export var bus: StringName = &"Master"
@export var pitch_jitter: float = 0.04      ## random +- pitch for one-shots (variety on repeated sounds)
@export var volume_jitter_db: float = 1.0   ## random - volume for one-shots

var _players: Array[AudioStreamPlayer] = []
var _players_2d: Array[AudioStreamPlayer2D] = []
var _players_3d: Array[AudioStreamPlayer3D] = []
var _cache: Dictionary = {}
var _groups: Dictionary = {}
var _last: Dictionary = {}
var _next: int = 0
var _next_2d: int = 0
var _next_3d: int = 0


func _ready() -> void:
	for i in voices:
		var p := AudioStreamPlayer.new()
		p.bus = bus
		add_child(p)
		_players.append(p)
	for i in voices_2d:
		var q := AudioStreamPlayer2D.new()
		q.bus = bus
		add_child(q)
		_players_2d.append(q)
	for i in voices_3d:
		var s := AudioStreamPlayer3D.new()
		s.bus = bus
		add_child(s)
		_players_3d.append(s)


## Load (and cache) a stream from a path, or pass an AudioStream through.
func get_stream(sound: Variant) -> AudioStream:
	if sound is AudioStream:
		return sound
	var path := str(sound)
	if not _cache.has(path):
		_cache[path] = load(path)
	return _cache[path]


## All files in `folder` whose name starts with `prefix` + "_" (e.g. "grass_walk" -> grass_walk_01..10).
## Works in the editor and in exported games (reads the .import/.remap names).
func variations(folder: String, prefix: String) -> Array[String]:
	var key := folder + "|" + prefix
	if _groups.has(key):
		return _groups[key]
	var out: Array[String] = []
	var ext := ""
	for f in DirAccess.get_files_at(folder):
		var name := f.trim_suffix(".import").trim_suffix(".remap")
		if not (name.ends_with(".ogg") or name.ends_with(".wav")):
			continue
		var stem := name.get_basename()
		var tail := stem.trim_prefix(prefix + "_")
		if stem.begins_with(prefix + "_") and tail.is_valid_int():
			var full := folder.path_join(name)
			if not out.has(full):
				out.append(full)
	out.sort()
	_groups[key] = out
	return out


func _pick_player() -> AudioStreamPlayer:
	for p in _players:
		if not p.playing:
			return p
	var p2 := _players[_next]
	_next = (_next + 1) % _players.size()
	return p2


func _jitter(p: Node, volume_db: float, pitch: float) -> void:
	p.set("volume_db", volume_db - randf() * volume_jitter_db)
	p.set("pitch_scale", pitch * (1.0 + randf_range(-pitch_jitter, pitch_jitter)))


## Play a one-shot. Returns the player used.
func play(sound: Variant, volume_db: float = 0.0, pitch: float = 1.0) -> AudioStreamPlayer:
	var p := _pick_player()
	p.stop()
	p.stream = get_stream(sound)
	_jitter(p, volume_db, pitch)
	p.play()
	return p


## Play one random sound of a list (paths or AudioStreams).
func play_random(sounds: Array, volume_db: float = 0.0, pitch: float = 1.0) -> AudioStreamPlayer:
	if sounds.is_empty():
		return null
	return play(sounds[randi() % sounds.size()], volume_db, pitch)


## Pick a random variation of a sound type (never the same file twice in a row).
func pick_variation(folder: String, prefix: String) -> String:
	var files := variations(folder, prefix)
	if files.is_empty():
		push_warning("SfxPool: no files for %s in %s" % [prefix, folder])
		return ""
	var key := folder + "|" + prefix
	var i := randi() % files.size()
	if files.size() > 1 and _last.get(key, -1) == i:
		i = (i + 1 + randi() % (files.size() - 1)) % files.size()
	_last[key] = i
	return files[i]


## Play a random variation of a sound type, e.g. play_variation("res://.../OGG/grass", "grass_walk").
func play_variation(folder: String, prefix: String, volume_db: float = 0.0, pitch: float = 1.0) -> AudioStreamPlayer:
	var path := pick_variation(folder, prefix)
	return null if path == "" else play(path, volume_db, pitch)


## Positional one-shot for 2D games.
func play_2d(sound: Variant, at: Vector2, volume_db: float = 0.0, pitch: float = 1.0) -> AudioStreamPlayer2D:
	var q: AudioStreamPlayer2D = null
	for c in _players_2d:
		if not c.playing:
			q = c
			break
	if q == null:
		q = _players_2d[_next_2d]
		_next_2d = (_next_2d + 1) % _players_2d.size()
	q.stop()
	q.stream = get_stream(sound)
	q.global_position = at
	_jitter(q, volume_db, pitch)
	q.play()
	return q


## Positional one-shot for 3D games.
func play_3d(sound: Variant, at: Vector3, volume_db: float = 0.0, pitch: float = 1.0) -> AudioStreamPlayer3D:
	var s: AudioStreamPlayer3D = null
	for c in _players_3d:
		if not c.playing:
			s = c
			break
	if s == null:
		s = _players_3d[_next_3d]
		_next_3d = (_next_3d + 1) % _players_3d.size()
	s.stop()
	s.stream = get_stream(sound)
	s.global_position = at
	_jitter(s, volume_db, pitch)
	s.play()
	return s


func stop_all() -> void:
	for p in _players:
		p.stop()
	for q in _players_2d:
		q.stop()
	for s in _players_3d:
		s.stop()
