extends CharacterBody3D
# Player.gd — first-person controller: keyboard/mouse on desktop,
# twin-stick touch (left move / right look / buttons) on phones.

var hud
var main

var camera: Camera3D
var muzzle: OmniLight3D
var gun_sound: AudioStreamPlayer

var health := 100
var ammo := 30
var reserve := 120
var kills_local := 0

var walk_speed := 4.6
var run_speed := 7.0
var jump_speed := 4.6
var gravity: float = ProjectSettings.get_setting("physics/3d/default_gravity", 9.8)

var look_pitch := 0.0
var fire_cooldown := 0.0
var muzzle_energy := 0.0
var dead := false


func _ready() -> void:
	var col := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.35
	capsule.height = 1.7
	col.shape = capsule
	col.position = Vector3(0, 0.85, 0)
	add_child(col)

	camera = Camera3D.new()
	camera.position = Vector3(0, 1.55, 0)
	camera.fov = 74.0
	camera.far = 250.0
	add_child(camera)
	camera.current = true

	gun_sound = AudioStreamPlayer.new()
	gun_sound.stream = _make_gunshot()
	gun_sound.volume_db = -4.0
	add_child(gun_sound)

	muzzle = OmniLight3D.new()
	muzzle.light_color = Color(1.0, 0.82, 0.45)
	muzzle.light_energy = 0.0
	muzzle.omni_range = 7.0
	muzzle.position = Vector3(0.28, -0.22, -0.7)
	camera.add_child(muzzle)

	# Simple first-person "hands + weapon" placeholder (replaced by your asset).
	var gun := MeshInstance3D.new()
	var gun_mesh := BoxMesh.new()
	gun_mesh.size = Vector3(0.09, 0.13, 0.55)
	gun.mesh = gun_mesh
	var gun_mat := StandardMaterial3D.new()
	gun_mat.albedo_color = Color(0.12, 0.12, 0.13)
	gun_mat.metallic = 0.7
	gun_mat.roughness = 0.35
	gun.material_override = gun_mat
	gun.position = Vector3(0.28, -0.24, -0.55)
	camera.add_child(gun)

	if not OS.has_feature("mobile") and DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _unhandled_input(event: InputEvent) -> void:
	if dead:
		return
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		_apply_look(event.relative * 0.0023)
	elif event is InputEventMouseButton and event.pressed:
		if not OS.has_feature("mobile") and Input.mouse_mode != Input.MOUSE_MODE_CAPTURED:
			Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	elif event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE:
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE


func _apply_look(amount: Vector2) -> void:
	rotation.y -= amount.x
	look_pitch = clamp(look_pitch - amount.y, -1.35, 1.35)
	if camera:
		camera.rotation.x = look_pitch


func _physics_process(delta: float) -> void:
	if dead:
		return

	fire_cooldown = max(0.0, fire_cooldown - delta)
	muzzle_energy = max(0.0, muzzle_energy - delta * 30.0)
	if muzzle:
		muzzle.light_energy = muzzle_energy

	# Touch look.
	if hud and hud.look_delta.length_squared() > 0.0:
		_apply_look(hud.look_delta * 0.0032)
		hud.look_delta = Vector2.ZERO

	# Movement (keyboard + touch joystick combined).
	var move2 := Input.get_vector("move_left", "move_right", "move_back", "move_forward")
	if hud:
		move2 += hud.move_vector
	move2 = move2.limit_length(1.0)

	var wants_run := Input.is_key_pressed(KEY_SHIFT)
	var speed := run_speed if wants_run else walk_speed
	var dir := (transform.basis * Vector3(move2.x, 0.0, -move2.y)).normalized()

	velocity.x = dir.x * speed
	velocity.z = dir.z * speed

	if is_on_floor():
		if velocity.y < 0.0:
			velocity.y = 0.0
		if Input.is_action_just_pressed("jump"):
			velocity.y = jump_speed
	else:
		velocity.y -= gravity * delta

	move_and_slide()

	# Firing.
	var wants_fire := Input.is_action_pressed("fire")
	if hud and hud.fire_held:
		wants_fire = true
	if wants_fire and fire_cooldown <= 0.0:
		_shoot()


func _shoot() -> void:
	if ammo <= 0:
		fire_cooldown = 0.3
		_reload()
		return
	ammo -= 1
	fire_cooldown = 0.13
	muzzle_energy = 3.2
	if gun_sound:
		gun_sound.play()

	var origin := camera.global_position
	var dir := -camera.global_transform.basis.z
	var query := PhysicsRayQueryParameters3D.create(origin, origin + dir * 120.0)
	query.exclude = [get_rid()]
	var hit := get_world_3d().direct_space_state.intersect_ray(query)
	if hit and hit.has("collider"):
		var body = hit["collider"]
		if body and body.has_method("take_damage"):
			body.take_damage(34)

	if ammo == 0 and reserve > 0:
		_reload()


func _reload() -> void:
	if ammo >= 30 or reserve <= 0 or dead:
		return
	var needed := 30 - ammo
	var take: int = min(needed, reserve)
	reserve -= take
	ammo += take


func take_damage(amount: int) -> void:
	if dead:
		return
	health -= amount
	if hud and hud.has_method("flash_damage"):
		hud.flash_damage()
	if health <= 0:
		health = 0
		dead = true
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
		if hud and hud.has_method("show_death"):
			hud.show_death()


func respawn() -> void:
	health = 100
	ammo = 30
	reserve = 120
	dead = false
	position = Vector3(0, 0.2, 10)
	velocity = Vector3.ZERO
	if hud and hud.has_method("hide_death"):
		hud.hide_death()
	if not OS.has_feature("mobile") and DisplayServer.get_name() != "headless":
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _make_gunshot() -> AudioStreamWAV:
	var wav := AudioStreamWAV.new()
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.mix_rate = 22050
	wav.stereo = false
	var count := int(22050 * 0.22)
	var data := PackedByteArray()
	data.resize(count * 2)
	var r := RandomNumberGenerator.new()
	r.randomize()
	for i in range(count):
		var t := float(i) / 22050.0
		var env := exp(-t * 21.0)
		var noise := r.randf_range(-1.0, 1.0)
		var thump := sin(t * 150.0) * exp(-t * 16.0)
		var s := clampf((noise * 0.75 + thump * 0.85) * env, -1.0, 1.0)
		var v := int(s * 32767.0)
		data[i * 2] = v & 0xFF
		data[i * 2 + 1] = (v >> 8) & 0xFF
	wav.data = data
	return wav