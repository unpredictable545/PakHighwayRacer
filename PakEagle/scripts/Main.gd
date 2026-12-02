extends Node3D
# Main.gd — Pak Eagle: builds the whole game in code: village, lighting,
# player, enemies, HUD. No editor scene work needed.

const PLAYER_SCRIPT = preload("res://scripts/Player.gd")
const ENEMY_SCRIPT = preload("res://scripts/Enemy.gd")
const HUD_SCRIPT = preload("res://scripts/HUD.gd")
const MAPLE_TREE = preload("res://assets/nature/MapleTree_1.gltf")
const BUSH_SMALL = preload("res://assets/nature/Bush_Small.gltf")
const GRASS_SMALL = preload("res://assets/nature/Grass_Small.gltf")
const DEAD_TREE = preload("res://assets/nature/DeadTree_1.gltf")
const STREET_TEX = preload("res://assets/textures/street.jpg")
const PLASTER_TEX = preload("res://assets/textures/plaster.jpg")

var player
var hud
var kills := 0
var rng := RandomNumberGenerator.new()

var spawn_points := [
	Vector3(-5, 0.2, -8),
	Vector3(6, 0.2, -14),
	Vector3(-7, 0.2, -22),
	Vector3(7, 0.2, -28),
	Vector3(0, 0.2, -36),
]


func _ready() -> void:
	Engine.max_fps = 60
	rng.randomize()
	_setup_input_map()
	_build_lights()
	_build_village()

	hud = CanvasLayer.new()
	hud.set_script(HUD_SCRIPT)
	add_child(hud)

	player = CharacterBody3D.new()
	player.set_script(PLAYER_SCRIPT)
	player.hud = hud
	player.main = self
	player.position = Vector3(0, 0.2, 10)
	add_child(player)
	hud.player = player

	for i in range(4):
		_spawn_enemy(spawn_points[i])

	var timer := Timer.new()
	timer.wait_time = 3.0
	timer.autostart = true
	timer.timeout.connect(_on_respawn_tick)
	add_child(timer)


func _setup_input_map() -> void:
	_add_key_action("move_forward", [KEY_W, KEY_UP])
	_add_key_action("move_back", [KEY_S, KEY_DOWN])
	_add_key_action("move_left", [KEY_A, KEY_LEFT])
	_add_key_action("move_right", [KEY_D, KEY_RIGHT])
	_add_key_action("reload", [KEY_R])
	_add_key_action("jump", [KEY_SPACE])
	if not InputMap.has_action("fire"):
		InputMap.add_action("fire")
		var mouse := InputEventMouseButton.new()
		mouse.button_index = MOUSE_BUTTON_LEFT
		InputMap.action_add_event("fire", mouse)


func _add_key_action(action: String, keys: Array) -> void:
	if not InputMap.has_action(action):
		InputMap.add_action(action)
	for k in keys:
		var ev := InputEventKey.new()
		ev.physical_keycode = k
		InputMap.action_add_event(action, ev)


func _build_lights() -> void:
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -32, 0)
	sun.light_color = Color(1.0, 0.93, 0.82)
	sun.light_energy = 1.35
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 70.0
	sun.shadow_normal_bias = 1.5
	add_child(sun)

	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var sky_mat := ProceduralSkyMaterial.new()
	sky_mat.sky_top_color = Color(0.32, 0.5, 0.78)
	sky_mat.sky_horizon_color = Color(0.83, 0.76, 0.62)
	sky_mat.ground_bottom_color = Color(0.45, 0.38, 0.3)
	sky_mat.ground_horizon_color = Color(0.83, 0.76, 0.62)
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.66, 0.64, 0.59)
	env.ambient_light_energy = 0.7
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.fog_enabled = true
	env.fog_light_color = Color(0.78, 0.72, 0.6)
	env.fog_density = 0.006
	env.fog_sky_affect = 0.4

	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)


func _build_village() -> void:
	# Ground — packed earth street.
	_add_box(Vector3(0, -0.5, -12), Vector3(70, 1, 80), Color(0.95, 0.93, 0.9), true, STREET_TEX, Vector3(16, 16, 1))

	# Mud / plaster houses lining the street (placeholder blockout).
	var plaster := [
		Color(0.76, 0.66, 0.5),
		Color(0.7, 0.58, 0.44),
		Color(0.8, 0.71, 0.55),
		Color(0.66, 0.55, 0.42),
	]
	var z := -2.0
	var i := 0
	while z > -44.0:
		var left_h := 3.0 + rng.randf_range(0.0, 1.4)
		var right_h := 3.0 + rng.randf_range(0.0, 1.4)
		_add_house(Vector3(-7.5, 0, z), Vector3(6, left_h, 6), plaster[i % plaster.size()])
		_add_house(Vector3(7.5, 0, z - 2.0), Vector3(6, right_h, 6), plaster[(i + 1) % plaster.size()])
		z -= 8.0
		i += 1

	# A few low walls and crates for cover.
	_add_box(Vector3(-3, 0.6, -6), Vector3(2.4, 1.2, 1.0), Color(0.6, 0.5, 0.36), true)
	_add_crate(Vector3(3.5, 0.5, -18), Vector3(1.6, 1.0, 1.6), Color(0.45, 0.34, 0.22))
	_add_box(Vector3(-2.5, 0.75, -30), Vector3(3.0, 1.5, 1.0), Color(0.6, 0.5, 0.36), true)
	_add_crate(Vector3(2.8, 0.5, -38), Vector3(1.4, 1.0, 1.4), Color(0.45, 0.34, 0.22))

	_build_nature()


func _build_nature() -> void:
	# Arid dead trees — scrub at the village edge (CC0, from the shared packs).
	for pos in [Vector3(-9.5, 0.0, -34.0), Vector3(9.0, 0.0, -20.0), Vector3(-10.5, 0.0, -10.0), Vector3(10.0, 0.0, -41.0)]:
		_add_nature(DEAD_TREE, pos, rng.randf_range(0.9, 1.25))

	# CC0 trees / bushes / grass — temporary vegetation until realistic assets.
	for i in range(6):
		var z := 2.0 - float(i) * 8.0
		_add_nature(MAPLE_TREE, Vector3(-12.5, 0.0, z), 0.85)
		_add_nature(MAPLE_TREE, Vector3(12.5, 0.0, z - 3.0), 0.85)
	for i in range(16):
		var side := -1.0 if i % 2 == 0 else 1.0
		var x := side * rng.randf_range(4.7, 6.0)
		var z := rng.randf_range(-44.0, 3.0)
		_add_nature(BUSH_SMALL, Vector3(x, 0.55, z), rng.randf_range(0.7, 1.1))
	for i in range(30):
		var side := -1.0 if i % 2 == 0 else 1.0
		var x := side * rng.randf_range(4.4, 6.2)
		var z := rng.randf_range(-45.0, 4.0)
		_add_nature(GRASS_SMALL, Vector3(x, 0.02, z), rng.randf_range(0.8, 1.3))


func _add_nature(scene, pos: Vector3, scale_value: float) -> void:
	var node = scene.instantiate()
	node.position = pos
	node.scale = Vector3.ONE * scale_value
	node.rotation.y = rng.randf_range(0.0, TAU)
	add_child(node)


func _add_house(pos: Vector3, size: Vector3, color: Color) -> void:
	_add_box(Vector3(pos.x, size.y * 0.5, pos.z), size, color, true, PLASTER_TEX, Vector3(2.0, 1.4, 1))
	# Flat roof ledge.
	_add_box(Vector3(pos.x, size.y + 0.12, pos.z), Vector3(size.x + 0.4, 0.24, size.z + 0.4), color.darkened(0.25), false)
	# Door (dark inset) facing the street.
	var door_z: float = pos.z + size.z * 0.5 + 0.02
	if pos.x > 0:
		door_z = pos.z + size.z * 0.5 + 0.02
	_add_box(Vector3(pos.x, 1.05, door_z), Vector3(1.1, 2.1, 0.08), Color(0.16, 0.11, 0.08), false)


func _add_box(pos: Vector3, size: Vector3, color: Color, solid: bool, texture: Texture2D = null, uv_scale: Vector3 = Vector3.ONE) -> void:
	var mesh_inst := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	mesh_inst.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 1.0
	if texture != null:
		mat.albedo_texture = texture
		mat.uv1_scale = uv_scale
	mesh_inst.material_override = mat
	mesh_inst.position = pos
	add_child(mesh_inst)

	if solid:
		var body := StaticBody3D.new()
		var col := CollisionShape3D.new()
		var shape := BoxShape3D.new()
		shape.size = size
		col.shape = shape
		body.position = pos
		body.add_child(col)
		add_child(body)


func _add_crate(pos: Vector3, size: Vector3, color: Color) -> void:
	# Shootable / pushable debris — real physics body.
	var body := RigidBody3D.new()
	body.mass = 26.0
	body.linear_damp = 0.7
	body.angular_damp = 1.1
	body.position = pos
	var mesh_inst := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	mesh_inst.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.roughness = 0.85
	mesh_inst.material_override = mat
	body.add_child(mesh_inst)
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	col.shape = shape
	body.add_child(col)
	add_child(body)


func _spawn_enemy(pos: Vector3) -> void:
	var enemy = CharacterBody3D.new()
	enemy.set_script(ENEMY_SCRIPT)
	enemy.position = pos
	enemy.player = player
	enemy.add_to_group("enemies")
	add_child(enemy)


func _on_respawn_tick() -> void:
	var alive := get_tree().get_nodes_in_group("enemies").size()
	if alive < 5:
		var pos: Vector3 = spawn_points[rng.randi_range(0, spawn_points.size() - 1)]
		_spawn_enemy(pos)


func on_enemy_killed() -> void:
	kills += 1