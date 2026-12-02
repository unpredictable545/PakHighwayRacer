extends CharacterBody3D
# Enemy.gd — hostile soldier. Uses the CC0 animated Soldier.gltf placeholder;
# the AI and damage logic stay the same when your realistic model arrives.

const SOLDIER_SCENE = preload("res://assets/characters/Soldier.gltf")

var player
var health := 100
var speed := 1.9
var attack_cooldown := 0.0
var dead := false
var knockback := Vector3.ZERO
var anim = null
var current_anim := ""


func _ready() -> void:
	var col := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.4
	capsule.height = 1.75
	col.shape = capsule
	col.position = Vector3(0, 0.875, 0)
	add_child(col)

	var model = SOLDIER_SCENE.instantiate()
	# glTF characters face +Z; Godot's look_at points -Z at the target.
	model.rotation.y = PI
	add_child(model)

	var found = model.find_children("*", "AnimationPlayer", true, false)
	if found.size() > 0:
		anim = found[0]
		_play_anim(["Idle"], true)


func _play_anim(names: Array, loop: bool) -> void:
	if anim == null:
		return
	var target := ""
	for n in names:
		if anim.has_animation(n):
			target = n
			break
	if target == "":
		for a in anim.get_animation_list():
			for n in names:
				if String(a).to_lower().find(String(n).to_lower()) != -1:
					target = String(a)
					break
			if target != "":
				break
	if target == "" or current_anim == target:
		return
	current_anim = target
	anim.play(target)
	if loop:
		var animation = anim.get_animation(target)
		if animation:
			animation.loop_mode = Animation.LOOP_LINEAR


func _physics_process(delta: float) -> void:
	if dead:
		return
	if not is_instance_valid(player) or player.dead:
		velocity.x = 0.0
		velocity.z = 0.0
		_play_anim(["Idle"], true)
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
		_play_anim(["Walk", "Run"], true)
	else:
		velocity.x = 0.0
		velocity.z = 0.0
		_play_anim(["Idle"], true)
		if attack_cooldown <= 0.0:
			attack_cooldown = 0.9
			if player.has_method("take_damage"):
				player.take_damage(7)

	velocity.x += knockback.x
	velocity.z += knockback.z
	knockback = knockback.move_toward(Vector3.ZERO, 7.0 * delta)

	if is_on_floor():
		if velocity.y < 0.0:
			velocity.y = 0.0
	else:
		velocity.y -= 9.8 * delta

	move_and_slide()


func take_damage(amount: int, from_dir: Vector3 = Vector3.ZERO) -> void:
	if dead:
		return
	health -= amount
	if from_dir.length() > 0.01:
		knockback = from_dir.normalized() * 3.6
	if health <= 0:
		dead = true
		velocity = Vector3.ZERO
		set_deferred("collision_layer", 0)
		set_deferred("collision_mask", 0)
		current_anim = ""
		_play_anim(["Death"], false)
		if is_instance_valid(player) and player.main and player.main.has_method("on_enemy_killed"):
			player.main.on_enemy_killed()
		set_physics_process(false)
		get_tree().create_timer(1.2).timeout.connect(queue_free)