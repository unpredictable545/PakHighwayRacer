extends CanvasLayer
# HUD.gd — code-drawn HUD + touch controls.
# Left thumb: virtual joystick. Right side drag: look.
# FIRE / RELOAD buttons. Also shows health, ammo, kills, damage flash.

var player

var move_vector := Vector2.ZERO
var look_delta := Vector2.ZERO
var fire_held := false

var joy_id := -1
var look_id := -1
var fire_id := -1
var joy_origin := Vector2.ZERO
var joy_pos := Vector2.ZERO

const JOY_RADIUS := 85.0
const FIRE_RADIUS := 68.0
const RELOAD_RADIUS := 48.0

var canvas: Control
var title_label: Label
var health_label: Label
var ammo_label: Label
var kills_label: Label
var hint_label: Label
var death_label: Label
var damage_flash := 0.0
var touch_mode := false


func _ready() -> void:
	touch_mode = DisplayServer.is_touchscreen_available()

	canvas = Control.new()
	canvas.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(canvas)
	canvas.set_anchors_preset(Control.PRESET_FULL_RECT)
	canvas.draw.connect(_on_draw)

	title_label = _make_label(17, Color(0.98, 0.82, 0.3))
	title_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title_label.text = "P A K   E A G L E"

	health_label = _make_label(22, Color(1, 1, 1))
	ammo_label = _make_label(22, Color(1, 0.95, 0.75))
	kills_label = _make_label(20, Color(0.9, 1, 0.9))
	hint_label = _make_label(16, Color(1, 1, 1, 0.85))
	hint_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	death_label = _make_label(34, Color(1, 0.25, 0.2))
	death_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	death_label.visible = false
	if touch_mode:
		hint_label.text = "Left thumb: move    Drag right side: look    FIRE: shoot"
	else:
		hint_label.text = "WASD move - Mouse look - Click fire - R reload - Shift run - Esc release mouse"


func _make_label(size: int, color: Color) -> Label:
	var l := Label.new()
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", color)
	l.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.8))
	l.add_theme_constant_override("shadow_offset_x", 2)
	l.add_theme_constant_override("shadow_offset_y", 2)
	add_child(l)
	return l


func _screen() -> Vector2:
	return get_viewport().get_visible_rect().size


func _fire_center() -> Vector2:
	var s := _screen()
	return Vector2(s.x - 120.0, s.y - 120.0)


func _reload_center() -> Vector2:
	var s := _screen()
	return Vector2(s.x - 120.0, s.y - 268.0)


func _input(event: InputEvent) -> void:
	if not is_instance_valid(player):
		return

	if event is InputEventScreenTouch:
		var pos: Vector2 = event.position
		if event.pressed:
			if player.dead:
				player.respawn()
				return
			if pos.distance_to(_fire_center()) <= FIRE_RADIUS:
				fire_id = event.index
				fire_held = true
				return
			if pos.distance_to(_reload_center()) <= RELOAD_RADIUS:
				if player.has_method("_reload"):
					player._reload()
				return
			var s := _screen()
			if joy_id == -1 and pos.x < s.x * 0.45 and pos.y > s.y * 0.28:
				joy_id = event.index
				joy_origin = pos
				joy_pos = pos
				return
			if look_id == -1:
				look_id = event.index
		else:
			if event.index == joy_id:
				joy_id = -1
				move_vector = Vector2.ZERO
			elif event.index == look_id:
				look_id = -1
			elif event.index == fire_id:
				fire_id = -1
				fire_held = false

	elif event is InputEventScreenDrag:
		if event.index == joy_id:
			joy_pos = event.position
			var v := (joy_pos - joy_origin) / JOY_RADIUS
			if v.length() > 1.0:
				v = v.normalized()
			move_vector = Vector2(v.x, -v.y)
		elif event.index == look_id:
			look_delta += event.relative

	elif event is InputEventMouseButton and event.pressed:
		if player.dead:
			player.respawn()


func _process(delta: float) -> void:
	if damage_flash > 0.0:
		damage_flash = max(0.0, damage_flash - delta * 1.4)

	var s := _screen()
	if is_instance_valid(player):
		health_label.text = "Health: %d" % player.health
		ammo_label.text = "Ammo: %d / %d" % [player.ammo, player.reserve]
		var k := 0
		if player.main and "kills" in player.main:
			k = player.main.kills
		kills_label.text = "Hostiles down: %d" % k

	title_label.size = Vector2(360, 26)
	title_label.position = Vector2(s.x * 0.5 - 180.0, 14)

	health_label.position = Vector2(18, 14)
	ammo_label.position = Vector2(18, 44)
	kills_label.position = Vector2(max(18.0, s.x - 230.0), 14)
	hint_label.size = Vector2(700, 26)
	hint_label.position = Vector2(s.x * 0.5 - 350.0, s.y - 34.0)
	death_label.size = Vector2(700, 60)
	death_label.position = Vector2(s.x * 0.5 - 350.0, s.y * 0.5 - 30.0)

	if canvas:
		canvas.queue_redraw()


func _on_draw() -> void:
	var s := _screen()
	var center := s * 0.5

	# Crosshair.
	var c := Color(1, 1, 1, 0.9)
	canvas.draw_line(center + Vector2(-12, 0), center + Vector2(-4, 0), c, 2.0)
	canvas.draw_line(center + Vector2(4, 0), center + Vector2(12, 0), c, 2.0)
	canvas.draw_line(center + Vector2(0, -12), center + Vector2(0, -4), c, 2.0)
	canvas.draw_line(center + Vector2(0, 4), center + Vector2(0, 12), c, 2.0)
	canvas.draw_circle(center, 1.6, c)

	if touch_mode:
		# Fire / reload buttons.
		var fc := _fire_center()
		canvas.draw_circle(fc, FIRE_RADIUS, Color(0.85, 0.2, 0.15, 0.35 if fire_held else 0.2))
		canvas.draw_arc(fc, FIRE_RADIUS, 0, TAU, 40, Color(1, 0.5, 0.4, 0.7), 2.0)
		var rc := _reload_center()
		canvas.draw_circle(rc, RELOAD_RADIUS, Color(0.2, 0.5, 0.9, 0.2))
		canvas.draw_arc(rc, RELOAD_RADIUS, 0, TAU, 32, Color(0.5, 0.75, 1, 0.7), 2.0)

		# Joystick.
		if joy_id != -1:
			canvas.draw_circle(joy_origin, JOY_RADIUS, Color(1, 1, 1, 0.1))
			canvas.draw_arc(joy_origin, JOY_RADIUS, 0, TAU, 48, Color(1, 1, 1, 0.35), 2.0)
			var offset := joy_pos - joy_origin
			if offset.length() > JOY_RADIUS:
				offset = offset.normalized() * JOY_RADIUS
			canvas.draw_circle(joy_origin + offset, 30.0, Color(1, 1, 1, 0.3))

	if damage_flash > 0.0:
		canvas.draw_rect(Rect2(Vector2.ZERO, s), Color(0.8, 0.05, 0.05, damage_flash * 0.4))


func flash_damage() -> void:
	damage_flash = 0.6


func show_death() -> void:
	death_label.text = "YOU DIED  -  tap to respawn"
	death_label.visible = true


func hide_death() -> void:
	death_label.visible = false