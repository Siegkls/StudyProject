## Footsteps SFX - demo (REEBOO Labs)
## Open footsteps_demo.tscn and press F6 (Run Current Scene). It finds the OGG folder of this pack by itself
## (two folders up from this script).
##   - Top: one button per sound type (click = random variation, never the same file twice in a row).
##   - Bottom: a floor made of every surface in this copy of the pack. Hold Left/Right to walk, hold Shift to run,
##     Space to jump (plays the landing), turning around plays a scuff. Steps follow the walk/run cadence and
##     the surface under the walker.
## Nothing here is needed in your game; it only shows the pack. The pattern for your own character is in
## step_on() and _advance(): play one step every STEP_WALK / STEP_RUN seconds while moving on the ground.
extends Control

const POOL := preload("../sfx_pool.gd")
const STEP_WALK := 0.48      ## seconds between steps while walking
const STEP_RUN := 0.30       ## seconds between steps while running
const SPEED_WALK := 150.0
const SPEED_RUN := 330.0
const GRAVITY := 1500.0
const JUMP := 520.0
const COLORS := {
	"concrete": Color("8d9097"), "stone": Color("5d5a66"), "wood": Color("9a6a3f"), "metal": Color("6f8798"),
	"grass": Color("4f8f3a"), "leaves": Color("b5702a"), "gravel": Color("9d958a"), "dirt": Color("6e4f35"),
	"sand": Color("d8c08a"), "snow": Color("e9eef5"), "mud": Color("4a3a2a"), "water": Color("3d78b8"),
}

var sfx: SfxPool
var ogg_root := ""
var info: Label
var types: Dictionary = {}          # surface -> Array of type prefixes (e.g. "grass_walk")
var surfaces: Array[String] = []
var strip: Control
var walker_x := 30.0
var walker_y := 0.0                 # height above the floor (jump)
var vy := 0.0
var facing := 1
var step_timer := 0.0
var steps_played := 0


func _ready() -> void:
	sfx = POOL.new()
	add_child(sfx)
	ogg_root = (get_script() as Script).resource_path.get_base_dir().get_base_dir().get_base_dir().path_join("OGG")
	_scan()
	_build_ui()


func _scan() -> void:
	types.clear()
	surfaces.clear()
	var order := COLORS.keys()
	for cat in DirAccess.get_directories_at(ogg_root):
		var found: Array[String] = []
		for f in DirAccess.get_files_at(ogg_root.path_join(cat)):
			var name := f.trim_suffix(".import").trim_suffix(".remap")
			if not name.ends_with(".ogg"):
				continue
			var stem := name.get_basename()
			var prefix := stem.substr(0, stem.rfind("_"))
			if not found.has(prefix):
				found.append(prefix)
		if not found.is_empty():
			types[cat] = found
	for s in order:
		if types.has(s):
			surfaces.append(s)
	for s in types:
		if not surfaces.has(s):
			surfaces.append(s)


func count_sounds() -> int:
	var n := 0
	for cat in types:
		for p in types[cat]:
			n += sfx.variations(ogg_root.path_join(cat), p).size()
	return n


func _build_ui() -> void:
	var bg := ColorRect.new()
	bg.color = Color("14161a")
	bg.set_anchors_preset(Control.PRESET_FULL_RECT)
	add_child(bg)
	var col := VBoxContainer.new()
	col.set_anchors_preset(Control.PRESET_FULL_RECT)
	col.offset_left = 16
	col.offset_top = 10
	col.offset_right = -16
	col.offset_bottom = -10
	add_child(col)
	var title := Label.new()
	title.text = "Footsteps SFX - %d sounds on %d surfaces (click = random variation)" % [count_sounds(), surfaces.size()]
	title.add_theme_font_size_override("font_size", 22)
	title.add_theme_color_override("font_color", Color("ffb347"))
	col.add_child(title)
	info = Label.new()
	info.text = "Floor below: hold Left/Right to walk, Shift to run, Space to jump, turn around to scuff"
	info.add_theme_color_override("font_color", Color("c9ced6"))
	col.add_child(info)
	var scroll := ScrollContainer.new()
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	col.add_child(scroll)
	var grid := GridContainer.new()
	grid.columns = 5
	grid.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(grid)
	for s in surfaces:
		var head := Label.new()
		head.text = s.capitalize()
		head.custom_minimum_size = Vector2(110, 30)
		head.add_theme_font_size_override("font_size", 17)
		head.add_theme_color_override("font_color", COLORS.get(s, Color.WHITE).lightened(0.25))
		grid.add_child(head)
		for g in ["walk", "run", "land", "scuff"]:
			var prefix: String = s + "_" + g
			var b := Button.new()
			if (types[s] as Array).has(prefix):
				b.text = "%s  x%d" % [g, sfx.variations(ogg_root.path_join(s), prefix).size()]
				b.pressed.connect(play_type.bind(s, prefix))
			else:
				b.text = "%s  (full pack)" % g
				b.disabled = true
			b.custom_minimum_size = Vector2(150, 30)
			grid.add_child(b)
	strip = Control.new()
	strip.custom_minimum_size = Vector2(0, 170)
	strip.draw.connect(_draw_strip)
	col.add_child(strip)


func play_type(cat: String, prefix: String) -> AudioStreamPlayer:
	var path := sfx.pick_variation(ogg_root.path_join(cat), prefix)
	if path == "":
		return null
	if info:
		info.text = "playing " + path.get_file()
	return sfx.play(path)


## One footstep of `gait` ("walk", "run", "land", "scuff") on `surface`. Falls back to walk if the type is missing.
func step_on(surface: String, gait: String) -> AudioStreamPlayer:
	if not types.has(surface):
		return null
	var prefix := surface + "_" + gait
	if not (types[surface] as Array).has(prefix):
		prefix = surface + "_walk"
		if not (types[surface] as Array).has(prefix):
			return null
	steps_played += 1
	return play_type(surface, prefix)


func surface_at(x: float) -> String:
	if surfaces.is_empty():
		return ""
	var w := maxf(strip.size.x if strip else 1200.0, 1.0)
	var i := clampi(int(x / w * surfaces.size()), 0, surfaces.size() - 1)
	return surfaces[i]


## Moves the walker for `dt` seconds (dir -1/0/1) and plays steps on the cadence. Used by _process and by tests.
func _advance(dt: float, dir: int, running: bool) -> void:
	var w := maxf(strip.size.x if strip else 1200.0, 1.0)
	var on_ground := walker_y <= 0.0
	if dir != 0 and dir != facing:
		facing = dir
		if on_ground:
			step_on(surface_at(walker_x), "scuff")
	if not on_ground:
		vy -= GRAVITY * dt
		walker_y += vy * dt
		if walker_y <= 0.0:
			walker_y = 0.0
			vy = 0.0
			step_on(surface_at(walker_x), "land")
			step_timer = STEP_RUN
	if dir != 0:
		walker_x = clampf(walker_x + dir * (SPEED_RUN if running else SPEED_WALK) * dt, 10.0, w - 10.0)
		if walker_y <= 0.0:
			step_timer -= dt
			if step_timer <= 0.0:
				step_on(surface_at(walker_x), "run" if running else "walk")
				step_timer = STEP_RUN if running else STEP_WALK
	else:
		step_timer = 0.05


func jump() -> void:
	if walker_y <= 0.0:
		vy = JUMP
		walker_y = 0.01


func _process(delta: float) -> void:
	var dir := int(Input.is_key_pressed(KEY_RIGHT)) - int(Input.is_key_pressed(KEY_LEFT))
	_advance(delta, dir, Input.is_key_pressed(KEY_SHIFT))
	if strip:
		strip.queue_redraw()


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo and event.keycode == KEY_SPACE:
		jump()


func _draw_strip() -> void:
	if surfaces.is_empty():
		return
	var w := strip.size.x
	var h := strip.size.y
	var fy := h - 46.0
	var sw := w / surfaces.size()
	var font := ThemeDB.fallback_font
	for i in surfaces.size():
		var c: Color = COLORS.get(surfaces[i], Color.GRAY)
		strip.draw_rect(Rect2(i * sw, fy, sw - 2, 40), c)
		var tc := Color("101214") if c.get_luminance() > 0.55 else Color("f2f2f2")
		strip.draw_string(font, Vector2(i * sw + 6, fy + 26), surfaces[i], HORIZONTAL_ALIGNMENT_LEFT, sw - 8, 15, tc)
	var bx := walker_x - 12
	var by := fy - 52 - walker_y * 0.25
	strip.draw_rect(Rect2(bx, by, 24, 52), Color("ffb347"))
	strip.draw_rect(Rect2(bx + (14 if facing > 0 else 4), by + 8, 6, 6), Color("14161a"))
	strip.draw_string(font, Vector2(8, 18), "on: %s" % surface_at(walker_x), HORIZONTAL_ALIGNMENT_LEFT, -1, 16, Color("c9ced6"))
