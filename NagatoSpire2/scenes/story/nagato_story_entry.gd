extends Button
## Follow the native epoch portrait, including its opening tween and viewport scaling.

func _ready() -> void:
	_position_at_portrait()

func _process(_delta: float) -> void:
	if is_visible_in_tree(): _position_at_portrait()

func _position_at_portrait() -> void:
	var mask = get_parent().get_node_or_null("Mask") as Control
	if mask == null: return
	var corner: Vector2 = mask.get_transform() * mask.size
	position = corner + Vector2(10, -size.y)
