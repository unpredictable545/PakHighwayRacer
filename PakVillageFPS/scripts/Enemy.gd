extends CharacterBody3D
# Enemy.gd — simple placeholder hostile. Walks to the player, attacks in melee.
# Replace the capsule with your realistic model later; logic stays the same.

var player
var health := 100
var speed := 1.9
var attack_cooldown := 0.0
var body_mat: StandardMaterial3D
var flash_time := 0.0


func _ready() -> void:
	var col := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.4
	capsule.height = 1.75
	col.shape = capsule
	col.position = Vector3(0, 0.875, 0)
	add_child(col)

	var body := MeshInstance3D.new()
	var mesh := CapsuleMesh.new()
	mesh.radius = 0.4
	mesh.height = 1.75
	body.mesh = mesh
	body.position = Vector3(0, 0.875, 0)
	body_mat = StandardMaterial3D.new()
	body_mat.albedo_color = Color(0.38, 0.27, 0.2)
	body_mat.roughness = 0.9
	body.material_override = body_mat
	add_child(body)

	# A small face marker so you can see which way it faces.
	var face := MeshInstance3D.new()
	var face_mesh := BoxMesh.new()
	face_mesh.size = Vector3(0.26, 0.12, 0.08)
	face.mesh = face_mesh
	face.position = Vector3(0, 1.35, -0.36)
	var face_mat := StandardMaterial3D.new()
	face_mat.albedo_color = Color(0.85, 0.18, 0.14)
	face.material_override = face_mat
	add_child(face)


func _physics_process(delta: float) -> void:
	if not is_instance_valid(player) or player.dead:
		return

	attack_cooldown = max(0.0, attack_cooldown - delta)

	var to_player: Vector3 = player.global_position - global_position
	to_player.y = 0.0
	var dist := to_player.length()
	var dir := Vector3.ZERO
	if dist > 0.01:
		dir = to_player / dist

	if dist > 1.5:
		velocity.x = dir.x * speed
		velocity.z = dir.z * speed
		look_at(Vector3(player.global_position.x, global_position.y, player.global_position.z), Vector3.UP)
	else:
		velocity.x = 0.0
		velocity.z = 0.0
		if attack_cooldown <= 0.0:
			attack_cooldown = 0.9
			if player.has_method("take_damage"):
				player.take_damage(7)

	if is_on_floor():
		if velocity.y < 0.0:
			velocity.y = 0.0
	else:
		velocity.y -= 9.8 * delta

	move_and_slide()

	if flash_time > 0.0:
		flash_time -= delta
		if flash_time <= 0.0:
			body_mat.albedo_color = Color(0.38, 0.27, 0.2)


func take_damage(amount: int) -> void:
	health -= amount
	flash_time = 0.12
	if body_mat:
		body_mat.albedo_color = Color(1.0, 0.35, 0.25)
	if health <= 0:
		if is_instance_valid(player) and player.main and player.main.has_method("on_enemy_killed"):
			player.main.on_enemy_killed()
		queue_free()