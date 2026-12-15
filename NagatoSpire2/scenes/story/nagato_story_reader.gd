extends Control
## Pure presentation: deliberately independent of combat, networking and saves.
signal closed
signal completed
signal sfx_requested(event_path: String)

const ART = "res://NagatoSpire2/images/story/"
const VOICE = "res://NagatoSpire2/audio/story/chapter01/"
const CHAPTER = "res://NagatoSpire2/story/chapter01.json"
const PORTRAIT = "res://NagatoSpire2/images/ui/battle_rewards/changmen_painting.png"
const DESIGN = Vector2(1920, 1080)
const LANGUAGES = ["zhs", "jpn", "eng"]
const LANGUAGE_NAMES = ["简体中文", "日本語", "English"]
const LANGUAGE_FONTS = {
	"zhs": {
		"body": ["res://fonts/zhs/SourceHanSerifSC-Medium.otf"],
		"speaker": ["res://fonts/zhs/SourceHanSerifSC-Bold.otf", "res://fonts/zhs/SourceHanSerifSC-Medium.otf"]
	},
	"jpn": {
		"body": ["res://fonts/jpn/NotoSansCJKjp-Medium.otf"],
		"speaker": ["res://fonts/jpn/NotoSansCJKjp-Bold.otf", "res://fonts/jpn/NotoSansCJKjp-Medium.otf"]
	},
	"eng": {
		"body": ["res://fonts/kreon_regular.ttf", "res://NagatoSpire2/fonts/kreon_bold.ttf"],
		"speaker": ["res://fonts/kreon_bold.ttf", "res://NagatoSpire2/fonts/kreon_bold.ttf"]
	}
}
const COPY = {
	"zhs": {
		"hide": "隐藏", "auto": "自动", "history": "历史", "mute": "静音", "exit": "退出", "skip": "快进",
		"next": "点击继续 / Space", "narrator": "", "nagato": "长门", "commander": "指挥官", "vakuu": "瓦库",
		"back": "返回剧情", "replay": "重听", "history_title": "对话回顾",
		"exit_title": "退出剧情？", "exit_hint": "本章可随时从时间线重新阅读。",
		"cancel": "继续阅读", "return": "返回章节", "choice": "请选择你的回应"
	},
	"jpn": {
		"hide": "非表示", "auto": "自動", "history": "履歴", "mute": "消音", "exit": "終了", "skip": "早送り",
		"next": "クリック / Space で次へ", "narrator": "", "nagato": "長門", "commander": "指揮官", "vakuu": "ヴァクー",
		"back": "物語へ戻る", "replay": "再生", "history_title": "会話履歴",
		"exit_title": "物語を終了しますか？", "exit_hint": "この章はタイムラインから何度でも読めます。",
		"cancel": "読み続ける", "return": "章の詳細へ", "choice": "返事を選んでください"
	},
	"eng": {
		"hide": "Hide", "auto": "Auto", "history": "History", "mute": "Mute", "exit": "Exit", "skip": "Skip",
		"next": "Click / Space to continue", "narrator": "", "nagato": "Nagato", "commander": "Commander", "vakuu": "Vakuu",
		"back": "Back to Story", "replay": "Replay", "history_title": "Dialogue History",
		"exit_title": "Leave the story?", "exit_hint": "You can read this chapter again from the timeline.",
		"cancel": "Keep Reading", "return": "Back to Chapter", "choice": "Choose your reply"
	}
}
const VAKUU_CRIMSON = Color(0.98, 0.34, 0.42)
const VAKUU_CRIMSON_HEX = "#ff5568"
const NAGATO_GOLD = Color(1.0, 0.90, 0.68)
const SAKURA_ACCENT = Color(0.96, 0.62, 0.72)

var _chapter: Dictionary = {}
var _chapter_id = "chapter01"
var _voice_root = VOICE
var _scene_key = ""
var _profile: Dictionary = {}
var _prop_keys: Array = []
var _prop_layout: String = "auto"
var _prop_rect: Array = []
var _visual_time = 0.0
var _sway_time = 0.0
var _bg_ken_burns = false
var _bg_kb_time = 0.0
var _lines: Array = []
var _index = -1
var _language = "zhs"
var _font: Font
var _speaker_font: Font
var _history: Array[Dictionary] = []
var _auto = false
var _skip = false
var _muted = false
var _hidden = false
var _choosing = false
var _finished = false
var _closing = false
var _elapsed = 0.0
var _typed = 0.0
var _transition = 0.0
var _history_open = false
var _confirm_open = false
var _portrait_origin = Vector2(180, 48)
var _shake: Tween
var _fade: Tween
var _design: Control
var _background: TextureRect
var _portrait: Control
var _body: TextureRect
var _face: TextureRect
var _dialogue: Control
var _name: Label
var _speaker_panel: Panel
var _speaker_accent: ColorRect
var _text: RichTextLabel
var _hint: Label
var _title: Label
var _toolbar: HBoxContainer
var _buttons: Dictionary = {}
var _language_selector: OptionButton
var _choices: VBoxContainer
var _history_panel: Control
var _history_rows: VBoxContainer
var _scroll: ScrollContainer
var _confirm: Control
var _flash: ColorRect
var _voice: AudioStreamPlayer
var _replay: AudioStreamPlayer
var _opponent: TextureRect
var _opponent_name: Label
var _opponent_tween: Tween
var _opponent_base_pos: Vector2 = Vector2(1210, 122)
var _opponent_hover: bool = false
var _active_opponent_data: Dictionary = {}
var _props_layer: Control
var _vfx_layer: Control
var _vfx_glow_tex: GradientTexture2D
var _stage_shake_time: float = 0.0
var _stage_shake_duration: float = 0.0
var _stage_shake_strength: float = 0.0
var _design_base_pos: Vector2 = Vector2.ZERO
var _curtain: ColorRect
var _fire_glow: TextureRect
var _background_material: ShaderMaterial

func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP
	process_mode = Node.PROCESS_MODE_ALWAYS
	gui_input.connect(_on_surface_input)
	resized.connect(_layout)
	_build()
	_layout()
	configure("zhs")

func configure(language: String, chapter_id: String = "chapter01") -> void:
	_language = language if COPY.has(language) else "zhs"
	_chapter_id = chapter_id if chapter_id in ["chapter01", "chapter02", "chapter03", "chapter04", "chapter05"] else "chapter01"
	_scene_key = ""
	_profile = {}
	_prop_keys = []
	_prop_layout = "auto"
	_prop_rect = []
	_active_opponent_data = {}
	_opponent_hover = false
	_opponent_base_pos = Vector2(1210, 122)
	_bg_ken_burns = false
	_bg_kb_time = 0.0
	_clear_vfx()
	_opponent.hide()
	_opponent_name.hide()
	_props_layer.hide()
	_curtain.hide()
	_fire_glow.hide()
	_background_material.set_shader_parameter("lighten", false)
	_background_material.set_shader_parameter("darken", false)
	_background.scale = Vector2.ONE
	_background.position = Vector2.ZERO
	_portrait.rotation = 0
	_portrait_origin = Vector2(180, 48)
	_portrait.scale = Vector2(0.86, 0.86)
	_body.texture = load(PORTRAIT)
	if _body.texture != null:
		_body.size = _body.texture.get_size()
		_portrait.size = _body.size
	_face.position = Vector2(854, 428)
	_face.size = Vector2(100, 99)
	_refresh_fonts()
	var chapter_path = "res://NagatoSpire2/story/" + _chapter_id + ".json"
	var parsed = JSON.parse_string(FileAccess.get_file_as_string(chapter_path))
	if not parsed is Dictionary or not parsed.get("lines") is Array or parsed.lines.is_empty():
		push_error("[NagatoStory] Invalid or missing chapter: " + chapter_path)
		close_reader()
		return
	_chapter = parsed
	_voice_root = str(_chapter.get("voice_root", VOICE))
	_lines = _chapter.lines
	_title.text = _localized(_chapter.title)
	_history.clear()
	_finished = false
	_show_line(0)
	_refresh_buttons()

func _load_first_font(paths: Array) -> Font:
	for path in paths:
		if ResourceLoader.exists(str(path)):
			var loaded = load(str(path))
			if loaded is Font: return loaded
	return null

func _build_multilingual_font(primary: Font) -> Font:
	if primary == null: return null
	var variation = FontVariation.new()
	variation.base_font = primary
	var fallbacks: Array[Font] = []
	for lang in ["zhs", "jpn"]:
		var candidate = _load_first_font(LANGUAGE_FONTS[lang]["body"])
		if candidate != null and candidate != primary and not fallbacks.has(candidate):
			fallbacks.append(candidate)
	if not fallbacks.is_empty():
		variation.fallbacks = fallbacks
	return variation

func _refresh_fonts() -> void:
	var spec: Dictionary = LANGUAGE_FONTS.get(_language, LANGUAGE_FONTS["zhs"])
	var body_base = _load_first_font(spec["body"])
	var speaker_base = _load_first_font(spec["speaker"])
	if body_base == null: body_base = _load_first_font(LANGUAGE_FONTS["zhs"]["body"])
	if speaker_base == null: speaker_base = body_base
	_font = _build_multilingual_font(body_base) if _language == "eng" else body_base
	_speaker_font = _build_multilingual_font(speaker_base) if _language == "eng" else speaker_base
	if _font != null: _apply_font(self)
	if _speaker_font != null:
		_name.add_theme_font_override("font", _speaker_font)
		var history_title = _history_panel.get_node_or_null("Title")
		if history_title is Control: history_title.add_theme_font_override("font", _speaker_font)
	var selector_font = _build_multilingual_font(body_base)
	if selector_font != null:
		_language_selector.add_theme_font_override("font", selector_font)
		var popup_theme = Theme.new()
		popup_theme.set_font("font", "PopupMenu", selector_font)
		popup_theme.set_font_size("font_size", "PopupMenu", 24)
		_language_selector.get_popup().theme = popup_theme

func _apply_font(node: Node) -> void:
	if node is Control:
		var bold = _speaker_font if _speaker_font != null else _font
		node.add_theme_font_override("font", _font)
		node.add_theme_font_override("normal_font", _font)
		node.add_theme_font_override("italics_font", _font)
		node.add_theme_font_override("bold_font", bold)
		node.add_theme_font_override("bold_italics_font", bold)
	for child in node.get_children(): _apply_font(child)

func _copy(key: String) -> String:
	return str(COPY[_language].get(key, key))

func _localized(value: Variant) -> String:
	if value is Dictionary: return str(value.get(_language, value.get("zhs", "")))
	return str(value)

func _control(parent: Node, rect: Rect2) -> Control:
	var node = Control.new()
	node.position = rect.position
	node.size = rect.size
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	parent.add_child(node)
	return node

func _texture(parent: Node, path: String, rect: Rect2) -> TextureRect:
	var node = TextureRect.new()
	node.position = rect.position
	node.size = rect.size
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if not path.is_empty() and ResourceLoader.exists(path): node.texture = load(path)
	parent.add_child(node)
	return node

func _label(parent: Node, value: String, rect: Rect2, font_size: int = 28) -> Label:
	var node = Label.new()
	node.text = value
	node.position = rect.position
	node.size = rect.size
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.add_theme_font_size_override("font_size", font_size)
	node.add_theme_color_override("font_color", Color.WHITE)
	node.add_theme_color_override("font_shadow_color", Color(0.05, 0.01, 0.02, 0.85))
	node.add_theme_constant_override("shadow_offset_x", 1)
	node.add_theme_constant_override("shadow_offset_y", 2)
	parent.add_child(node)
	return node

func _style(color: Color, border: Color = Color.TRANSPARENT) -> StyleBoxFlat:
	var box = StyleBoxFlat.new()
	box.bg_color = color
	box.border_color = border
	box.set_border_width_all(1)
	box.set_corner_radius_all(4)
	box.content_margin_left = 16
	box.content_margin_right = 16
	return box

func _button(parent: Node, value: String, action: Callable, minimum: Vector2 = Vector2(128, 50)) -> Button:
	var node = Button.new()
	node.text = value
	node.custom_minimum_size = minimum
	node.add_theme_font_size_override("font_size", 25)
	if _font != null: node.add_theme_font_override("font", _font)
	node.add_theme_color_override("font_color", Color.WHITE)
	node.add_theme_stylebox_override("normal", _style(Color(0.14, 0.04, 0.07, 0.84), Color(0.95, 0.72, 0.62, 0.48)))
	node.add_theme_stylebox_override("hover", _style(Color(0.38, 0.11, 0.17, 0.96), Color(1.0, 0.84, 0.64)))
	node.add_theme_stylebox_override("pressed", _style(Color(0.50, 0.15, 0.22, 0.98), Color.WHITE))
	node.add_theme_stylebox_override("focus", _style(Color(0.28, 0.08, 0.13, 0.55), Color.WHITE))
	parent.add_child(node)
	node.pressed.connect(action)
	return node

func _build() -> void:
	var black = ColorRect.new()
	black.color = Color.BLACK
	black.mouse_filter = Control.MOUSE_FILTER_IGNORE
	black.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(black)
	_design = _control(self, Rect2(Vector2.ZERO, DESIGN))
	_design.clip_contents = true
	_background = _texture(_design, "", Rect2(Vector2.ZERO, DESIGN))
	_background.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	_background.pivot_offset = DESIGN * 0.5
	var lighting = Shader.new()
	lighting.code = "shader_type canvas_item; uniform bool lighten=false; uniform bool darken=false; varying vec4 tint; void vertex(){tint=COLOR;} void fragment(){vec4 c=texture(TEXTURE,UV); if(lighten){c.rgb=pow(c.rgb,vec3(0.68))*vec3(1.08,0.97,0.88);} else if(darken){c.rgb*=vec3(0.52,0.45,0.58);} COLOR=c*tint;}"
	_background_material = ShaderMaterial.new()
	_background_material.shader = lighting
	_background.material = _background_material
	var gradient = Gradient.new()
	gradient.colors = PackedColorArray([Color(1.0, 0.50, 0.18, 0.30), Color(1.0, 0.30, 0.10, 0.0)])
	var glow = GradientTexture2D.new()
	glow.gradient = gradient
	glow.fill = GradientTexture2D.FILL_RADIAL
	glow.fill_from = Vector2(0.5, 0.5)
	glow.fill_to = Vector2(1.0, 0.5)
	glow.width = 512
	glow.height = 256
	_fire_glow = _texture(_design, "", Rect2(600, 470, 720, 440))
	_fire_glow.texture = glow
	var additive = CanvasItemMaterial.new()
	additive.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	_fire_glow.material = additive
	_fire_glow.pivot_offset = _fire_glow.size * 0.5
	_fire_glow.hide()
	_opponent = _texture(_design, "", Rect2(1210, 122, 580, 550))
	_opponent.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_opponent.hide()
	_opponent_name = _label(_design, "", Rect2(1210, 88, 580, 38), 28)
	_opponent_name.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_opponent_name.add_theme_constant_override("outline_size", 4)
	_opponent_name.add_theme_color_override("font_outline_color", Color(0.04, 0.01, 0.02, 0.92))
	_opponent_name.hide()
	_portrait = _control(_design, Rect2(_portrait_origin, Vector2(1799, 1184)))
	_portrait.scale = Vector2(0.86, 0.86)
	_body = _texture(_portrait, PORTRAIT, Rect2(0, 0, 1799, 1184))
	_face = _texture(_portrait, "", Rect2(854, 428, 100, 99))
	_props_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
	_props_layer.hide()
	_build_vfx()
	_curtain = ColorRect.new()
	_curtain.size = DESIGN
	_curtain.color = Color(0.02, 0.01, 0.025, 0.96)
	_curtain.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_design.add_child(_curtain)
	_curtain.hide()
	_flash = ColorRect.new()
	_flash.color = Color(1, 1, 1, 0)
	_flash.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_flash.size = DESIGN
	_design.add_child(_flash)
	_dialogue = _control(_design, Rect2(0, 740, 1920, 340))
	_texture(_dialogue, ART + "dialogue_bg.png", Rect2(0, -45, 1920, 385))
	_speaker_panel = Panel.new()
	_speaker_panel.position = Vector2(148, 8)
	_speaker_panel.size = Vector2(360, 70)
	_speaker_panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_speaker_panel.add_theme_stylebox_override("panel", _style(Color(0.12, 0.03, 0.055, 0.96), Color(0.95, 0.72, 0.56, 0.88)))
	_dialogue.add_child(_speaker_panel)
	_speaker_accent = ColorRect.new()
	_speaker_accent.position = Vector2(0, 0)
	_speaker_accent.size = Vector2(6, 70)
	_speaker_accent.color = SAKURA_ACCENT
	_speaker_accent.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_speaker_panel.add_child(_speaker_accent)
	_name = _label(_speaker_panel, "", Rect2(26, 6, 318, 58), 36)
	_name.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_name.add_theme_color_override("font_color", NAGATO_GOLD)
	_name.add_theme_color_override("font_shadow_color", Color.TRANSPARENT)
	_text = RichTextLabel.new()
	_text.position = Vector2(148, 100)
	_text.size = Vector2(1624, 196)
	_text.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_text.bbcode_enabled = true
	_text.scroll_active = false
	_text.add_theme_font_size_override("normal_font_size", 32)
	_text.add_theme_font_size_override("bold_font_size", 32)
	_text.add_theme_font_size_override("italics_font_size", 32)
	_text.add_theme_font_size_override("bold_italics_font_size", 32)
	_text.add_theme_constant_override("line_separation", 8)
	_text.add_theme_color_override("default_color", Color.WHITE)
	_text.add_theme_color_override("font_shadow_color", Color(0.03, 0.01, 0.02, 0.95))
	_text.add_theme_constant_override("shadow_offset_x", 1)
	_text.add_theme_constant_override("shadow_offset_y", 2)
	_text.add_theme_constant_override("outline_size", 2)
	_text.add_theme_color_override("font_outline_color", Color(0.03, 0.01, 0.02, 0.82))
	_dialogue.add_child(_text)
	_hint = _label(_dialogue, "", Rect2(1280, 300, 490, 32), 21)
	_hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_texture(_dialogue, ART + "next.png", Rect2(1800, 307, 26, 20))
	_title = _label(_design, "", Rect2(38, 26, 710, 45), 24)
	_toolbar = HBoxContainer.new()
	_toolbar.position = Vector2(900, 24)
	_toolbar.add_theme_constant_override("separation", 8)
	_design.add_child(_toolbar)
	_buttons.hide = _button(_toolbar, "", _toggle_hidden)
	_buttons.auto = _button(_toolbar, "", _toggle_auto)
	_buttons.history = _button(_toolbar, "", _open_history)
	_buttons.mute = _button(_toolbar, "", _toggle_mute)
	_buttons.skip = _button(_toolbar, "", _toggle_skip)
	_buttons.exit = _button(_toolbar, "", _ask_exit)
	_language_selector = OptionButton.new()
	_language_selector.custom_minimum_size = Vector2(168, 50)
	_language_selector.add_theme_font_size_override("font_size", 24)
	_language_selector.add_theme_stylebox_override("normal", _style(Color(0.14, 0.04, 0.07, 0.92), Color(0.95, 0.72, 0.62, 0.62)))
	_language_selector.add_theme_stylebox_override("hover", _style(Color(0.38, 0.11, 0.17, 0.96), Color(1.0, 0.84, 0.64)))
	for language_name in LANGUAGE_NAMES: _language_selector.add_item(language_name)
	_language_selector.item_selected.connect(func(index: int): _set_language(LANGUAGES[index]))
	_toolbar.add_child(_language_selector)
	_toolbar.minimum_size_changed.connect(func(): call_deferred("_position_toolbar"))
	_choices = VBoxContainer.new()
	_choices.position = Vector2(460, 460)
	_choices.size = Vector2(1000, 240)
	_choices.add_theme_constant_override("separation", 20)
	_design.add_child(_choices)
	_history_panel = _modal()
	_history_panel.name = "History"
	_texture(_history_panel, ART + "chat_bg.png", Rect2(120, 100, 1680, 120))
	var history_title = _label(_history_panel, "HISTORY", Rect2(168, 125, 1200, 60), 36)
	history_title.name = "Title"
	history_title.add_theme_color_override("font_color", Color(0.26, 0.08, 0.12))
	history_title.add_theme_color_override("font_shadow_color", Color.TRANSPARENT)
	var back = _button(_history_panel, "", _close_history, Vector2(260, 58))
	back.name = "Back"
	back.position = Vector2(1480, 131)
	_scroll = ScrollContainer.new()
	_scroll.position = Vector2(156, 241)
	_scroll.size = Vector2(1608, 720)
	_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	_history_panel.add_child(_scroll)
	_history_rows = VBoxContainer.new()
	_history_rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_history_rows.add_theme_constant_override("separation", 16)
	_scroll.add_child(_history_rows)
	_confirm = _modal()
	_label(_confirm, "", Rect2(420, 370, 1100, 90), 46).name = "Title"
	_label(_confirm, "", Rect2(420, 475, 1100, 80), 30).name = "Hint"
	var cancel = _button(_confirm, "", _cancel_exit, Vector2(420, 70))
	cancel.name = "Cancel"
	cancel.position = Vector2(420, 620)
	var leave = _button(_confirm, "", close_reader, Vector2(420, 70))
	leave.name = "Leave"
	leave.position = Vector2(1020, 620)
	_voice = AudioStreamPlayer.new()
	_voice.name = "ChapterVoice"
	if AudioServer.get_bus_index("SFX") >= 0: _voice.bus = "SFX"
	add_child(_voice)
	_replay = AudioStreamPlayer.new()
	_replay.name = "HistoryVoice"
	if AudioServer.get_bus_index("SFX") >= 0: _replay.bus = "SFX"
	add_child(_replay)

func _modal() -> Control:
	var node = _control(_design, Rect2(Vector2.ZERO, DESIGN))
	node.mouse_filter = Control.MOUSE_FILTER_STOP
	var shade = ColorRect.new()
	shade.color = Color(0.06, 0.018, 0.032, 0.95)
	shade.size = DESIGN
	shade.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.add_child(shade)
	node.hide()
	return node

func _layout() -> void:
	if _design == null: return
	var factor = minf(size.x / DESIGN.x, size.y / DESIGN.y)
	_design.scale = Vector2.ONE * factor
	_design_base_pos = (size - DESIGN * factor) * 0.5
	_design.position = _design_base_pos

func _position_toolbar() -> void:
	if _toolbar == null: return
	_toolbar.reset_size()
	_toolbar.position = Vector2(DESIGN.x - 32 - _toolbar.size.x, 24)
	_title.size.x = minf(710, _toolbar.position.x - 76)

func _refresh_buttons() -> void:
	for key in ["hide", "auto", "history", "mute", "skip", "exit"]:
		var active = (key == "auto" and _auto) or (key == "skip" and _skip) or (key == "mute" and _muted) or (key == "hide" and _hidden)
		_buttons[key].text = ("✓ " if active else "") + _copy(key)
	_hint.text = _copy("choice") if _choosing else _copy("next")
	_history_panel.get_node("Title").text = _copy("history_title")
	_history_panel.get_node("Back").text = _copy("back")
	_confirm.get_node("Title").text = _copy("exit_title")
	_confirm.get_node("Hint").text = _copy("exit_hint")
	_confirm.get_node("Cancel").text = _copy("cancel")
	_confirm.get_node("Leave").text = _copy("return")
	_language_selector.select(LANGUAGES.find(_language))
	call_deferred("_position_toolbar")

func _show_line(index: int) -> void:
	if _closing: return
	_voice.stop()
	_voice.stream_paused = false
	_replay.stop()
	if index >= _lines.size():
		_complete_chapter()
		return
	_index = index
	var line: Dictionary = _lines[index]
	_clear_vfx()
	if line.has("scene"): _set_scene(str(line.scene))
	_elapsed = 0
	_typed = 0
	_text.text = _format_story_bbcode(_localized(line.text))
	_text.visible_characters = 0
	var speaker: String = str(line.speaker)
	_name.text = _copy(speaker)
	if speaker == "vakuu":
		_name.add_theme_color_override("font_color", VAKUU_CRIMSON)
		_speaker_accent.color = VAKUU_CRIMSON
	elif speaker == "nagato":
		_name.add_theme_color_override("font_color", NAGATO_GOLD)
		_speaker_accent.color = SAKURA_ACCENT
	else:
		_name.add_theme_color_override("font_color", Color(0.97, 0.985, 1.0))
		_speaker_accent.color = Color(0.84, 0.88, 0.96)
	_speaker_panel.visible = speaker != "narrator"
	var scene_dict: Dictionary = _chapter.get("scenes", {}).get(_scene_key, {})
	var is_cg_scene: bool = bool(scene_dict.get("cg", false))
	_portrait.visible = false if is_cg_scene else bool(line.get("portrait", true))
	_portrait.modulate = Color.WHITE if speaker == "nagato" else Color(0.84, 0.84, 0.88)
	var expression: String = str(line.get("expression", "normal"))
	_face.visible = expression != "normal" and _portrait.visible
	if _face.visible:
		var faces: Dictionary = _profile.get("faces", {})
		var face_path = str(faces.get(expression, ART + "face_" + expression + ".png"))
		_face.visible = ResourceLoader.exists(face_path)
		if _face.visible: _face.texture = load(face_path)
	if line.has("background"):
		var bg_key = str(line.background)
		var bg_path = bg_key if bg_key.begins_with("res://") else ART + bg_key + ".jpg"
		if ResourceLoader.exists(bg_path):
			_background.texture = load(bg_path)
			_transition = 0.45
			_background.modulate.a = 0.1
	if _shake != null: _shake.kill()
	_portrait.position = _portrait_origin
	_portrait.rotation_degrees = 0
	if line.has("opponent"): _set_opponent(str(line.opponent))
	if line.has("props"):
		_prop_keys = line.props.duplicate()
		_prop_layout = str(line.get("prop_layout", "auto"))
		_prop_rect = line.get("prop_rect", []).duplicate() if line.get("prop_rect", null) is Array else []
	elif line.has("prop_layout") or line.has("prop_rect"):
		if line.has("prop_layout"): _prop_layout = str(line.prop_layout)
		if line.has("prop_rect") and line.prop_rect is Array: _prop_rect = line.prop_rect.duplicate()
	_refresh_props()
	var effect_name: String = str(line.get("effect", ""))
	if effect_name == "lean":
		_portrait.position += Vector2(36, 10)
		_portrait.rotation_degrees = -1.8
	if effect_name == "sway": _sway_time = 1.5
	if effect_name in ["shake", "attack"]:
		_shake = create_tween()
		for offset in [Vector2(-12, 2), Vector2(12, -2), Vector2(-7, 1), Vector2(7, 0), Vector2.ZERO]:
			_shake.tween_property(_portrait, "position", _portrait_origin + offset, 0.055)
		_screen_shake(12.0, 0.25)
	if effect_name in ["flash", "attack"]:
		_trigger_flash(Color(1.0, 0.94, 0.96, 0.62), 0.55)
	if effect_name == "dark":
		_trigger_flash(Color(0.08, 0.02, 0.12, 0.72), 0.75)
	if effect_name in ["heavy_shake", "sakura_salvo", "crimson_slash", "dark_pact", "rift_tear"]:
		_play_story_vfx(effect_name)
	_history.append({"index": index})
	_choosing = line.has("choices")
	_choices.hide()
	for child in _choices.get_children():
		_choices.remove_child(child)
		child.queue_free()
	if _choosing:
		_skip = false
		for option in line.choices:
			_button(_choices, _localized(option), _choose.bind(option), Vector2(1000, 80))
	_play_voice(_voice, line)
	_refresh_buttons()

func _set_scene(key: String) -> void:
	if key == _scene_key: return
	var scenes: Dictionary = _chapter.get("scenes", {})
	if not scenes.has(key): return
	var scene: Dictionary = scenes[key]
	_scene_key = key
	_sway_time = 0
	_profile = _chapter.get("portrait_profiles", {}).get(str(scene.get("profile", "default")), {})
	if not _profile.is_empty():
		var body_path := str(_profile.body)
		if ResourceLoader.exists(body_path):
			_body.texture = load(body_path)
			_body.size = _body.texture.get_size()
			_portrait.size = _body.size
		_face.position = Vector2(_profile.face_position[0], _profile.face_position[1])
		_face.size = Vector2(_profile.face_size[0], _profile.face_size[1])
		var use_battle_origin: bool = str(scene.get("layout", "")) == "battle" or key.contains("battle")
		var origin_arr: Array = _profile.get("battle_origin", _profile.origin) if use_battle_origin else _profile.origin
		_portrait_origin = Vector2(origin_arr[0], origin_arr[1])
		var s: float = float(_profile.get("scale", 0.85))
		_portrait.scale = Vector2(s, s)
	var bg_path := str(scene.get("background", ""))
	if not bg_path.is_empty() and ResourceLoader.exists(bg_path):
		_background.texture = load(bg_path)
	_background_material.set_shader_parameter("lighten", bool(scene.get("lighten", false)))
	_background_material.set_shader_parameter("darken", bool(scene.get("darken", false)))
	_curtain.visible = bool(scene.get("blackout", false))
	_fire_glow.visible = bool(scene.get("fire_glow", scene.get("lighten", false)))
	_bg_ken_burns = bool(scene.get("cg", false))
	_bg_kb_time = 0.0
	_background.scale = Vector2.ONE * (1.03 if _bg_ken_burns else 1.0)
	_background.position = Vector2.ZERO
	_transition = 0.48
	_background.modulate.a = 0.12
	_prop_keys = []
	_prop_layout = "auto"
	_prop_rect = []
	_refresh_props()
	if not bool(scene.get("keep_opponent", false)) and not key.contains("battle"):
		_set_opponent("none")

func _set_opponent(state: String) -> void:
	if _opponent_tween != null: _opponent_tween.kill()
	if state == "none":
		_active_opponent_data = {}
		_opponent_hover = false
		_opponent.hide()
		_opponent_name.hide()
		return
	var data: Dictionary = _chapter.get("opponent", {})
	var action: String = state
	if state.contains(":"):
		var parts = state.split(":", false, 1)
		data = _chapter.get("opponents", {}).get(parts[0], data)
		action = parts[1] if parts.size() > 1 else "idle"
	if data.is_empty(): return
	_active_opponent_data = data
	var tex_path := str(data.get("texture", ""))
	if ResourceLoader.exists(tex_path):
		_opponent.texture = load(tex_path)
	_opponent_name.text = _localized(data.get("label", ""))
	var label_hex: String = str(data.get("label_color", ""))
	_opponent_name.add_theme_color_override("font_color", Color(label_hex) if not label_hex.is_empty() else Color.WHITE)
	var rect_arr = data.get("rect", [1220, 130, 560, 540])
	_opponent_base_pos = Vector2(float(rect_arr[0]), float(rect_arr[1]))
	var opp_size := Vector2(float(rect_arr[2]), float(rect_arr[3]))
	_opponent.position = _opponent_base_pos
	_opponent.size = opp_size
	_opponent_name.position = Vector2(_opponent_base_pos.x, _opponent_base_pos.y - 38.0)
	_opponent_name.size = Vector2(opp_size.x, 42.0)
	_opponent_hover = bool(data.get("hover", false))
	_opponent.show()
	_opponent_name.visible = not _hidden
	_opponent.modulate = Color.WHITE
	if action == "hurt":
		_opponent_tween = create_tween()
		_opponent_tween.tween_property(_opponent, "modulate", Color(1.4, 0.72, 0.72, 1.0), 0.06)
		_opponent_tween.parallel().tween_property(_opponent, "position:x", _opponent_base_pos.x + 24.0, 0.06)
		_opponent_tween.tween_property(_opponent, "position:x", _opponent_base_pos.x - 18.0, 0.07)
		_opponent_tween.parallel().tween_property(_opponent, "modulate", Color.WHITE, 0.14)
		_opponent_tween.tween_property(_opponent, "position:x", _opponent_base_pos.x, 0.10)
	elif action == "defeated":
		_opponent_hover = false
		_opponent_name.hide()
		_opponent_tween = create_tween()
		_opponent_tween.tween_property(_opponent, "modulate:a", 0.0, 1.1)
		_opponent_tween.tween_callback(_opponent.hide)

func _refresh_props() -> void:
	if _props_layer == null: return
	for child in _props_layer.get_children():
		_props_layer.remove_child(child)
		child.queue_free()
	var catalogue: Dictionary = _chapter.get("props", {})
	var items: Array[Dictionary] = []
	for key in _prop_keys:
		if not catalogue.has(key): continue
		items.append(catalogue[key])
		if items.size() >= 3: break
	if items.is_empty():
		_props_layer.hide()
		return
	var layout: String = _prop_layout
	if layout == "auto":
		if not _portrait.visible and not _opponent.visible: layout = "center"
		elif _opponent.visible: layout = "center"
		elif items.size() == 1: layout = "right"
		else: layout = "sides"
	var rects: Array[Rect2] = []
	if _prop_rect.size() == 4:
		var base_rect := Rect2(float(_prop_rect[0]), float(_prop_rect[1]), float(_prop_rect[2]), float(_prop_rect[3]))
		for i in items.size():
			rects.append(Rect2(base_rect.position + Vector2(i * (base_rect.size.x + 20.0), 0.0), base_rect.size))
	else:
		match layout:
			"center":
				if items.size() == 1:
					rects.append(Rect2(820, 210, 280, 280))
				else:
					var sz := 240.0
					var gap := 48.0
					var total_w := items.size() * sz + (items.size() - 1) * gap
					var start_x := (DESIGN.x - total_w) * 0.5
					for i in items.size(): rects.append(Rect2(start_x + i * (sz + gap), 230, sz, sz))
			"left":
				for i in items.size(): rects.append(Rect2(160, 170 + i * 245, 220, 220))
			"right":
				if items.size() == 1: rects.append(Rect2(1500, 240, 250, 250))
				else:
					for i in items.size(): rects.append(Rect2(1520, 160 + i * 245, 220, 220))
			_:
				var slots: Array[Rect2] = [Rect2(1500, 240, 240, 240), Rect2(170, 240, 240, 240), Rect2(1500, 500, 210, 210)]
				for i in items.size(): rects.append(slots[mini(i, slots.size() - 1)])
	for i in items.size():
		var picture = _texture(_props_layer, str(items[i].texture), rects[i])
		picture.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_props_layer.visible = not _hidden and _props_layer.get_child_count() > 0

func _play_voice(player: AudioStreamPlayer, line: Dictionary) -> void:
	player.stop()
	if not line.has("voice"): return
	var path = _voice_root + str(line.voice)
	if ResourceLoader.exists(path):
		player.stream = load(path)
		player.volume_db = -80 if _muted else -1.5
		player.play()

func _choose(option: Dictionary) -> void:
	if not _choosing: return
	_choosing = false
	_history.append({"choice": option})
	_choices.hide()
	_show_line(_index + 1)

func _process(delta: float) -> void:
	if _closing or _index < 0: return
	if _transition > 0:
		_transition = maxf(0, _transition - delta)
		_background.modulate.a = 1.0 - _transition / 0.48 * 0.88
	_visual_time += delta
	if _bg_ken_burns:
		_bg_kb_time += delta
		var zoom := 1.03 + 0.032 * clampf(_bg_kb_time / 12.0, 0.0, 1.0)
		_background.scale = Vector2(zoom, zoom)
	if _fire_glow.visible:
		_fire_glow.scale = Vector2.ONE * (1.0 + 0.018 * sin(_visual_time * 2.2))
		_fire_glow.modulate.a = 0.78 + 0.10 * sin(_visual_time * 3.4)
	if _sway_time > 0:
		_sway_time = maxf(0, _sway_time - delta)
		_portrait.rotation_degrees = sin(_visual_time * 4.5) * 1.6 * _sway_time / 1.5
	if _opponent_hover and _opponent.visible and (_opponent_tween == null or not _opponent_tween.is_running()):
		_opponent.position.y = _opponent_base_pos.y + sin(_visual_time * 1.9) * 9.0
	if _stage_shake_time > 0.0:
		_stage_shake_time = maxf(0.0, _stage_shake_time - delta)
		var decay: float = _stage_shake_time / maxf(0.001, _stage_shake_duration)
		var amp: float = _stage_shake_strength * decay
		var factor: float = _design.scale.x
		_design.position = _design_base_pos + Vector2(sin(_visual_time * 67.0) * amp, cos(_visual_time * 53.0) * amp * 0.7) * factor
		if _stage_shake_time <= 0.0:
			_design.position = _design_base_pos
	if _history_open or _confirm_open or _hidden or _finished: return
	_elapsed += delta
	_typed += delta * (48.0 if _language == "eng" else 32.0)
	var count = _text.get_total_character_count()
	_text.visible_characters = mini(count, int(_typed))
	if _choosing:
		if _text.visible_characters >= count: _choices.show()
		return
	var reading = maxf(2.2, float(count) / (17.5 if _language == "eng" else 8.5) + 0.8)
	if _lines[_index].get("end_chapter", false) and _elapsed >= reading:
		_complete_chapter()
		return
	if _skip and _elapsed >= 0.22:
		_show_line(_index + 1)
		return
	if _auto and _elapsed >= reading and _text.visible_characters >= count and not _voice.playing:
		var spoken = float(_lines[_index].get("voice_seconds", 0))
		if _elapsed >= maxf(reading, spoken + 0.65): _show_line(_index + 1)

func advance() -> void:
	if _hidden:
		_toggle_hidden()
		return
	if _history_open or _confirm_open or _finished: return
	var count = _text.get_total_character_count()
	if _text.visible_characters < count:
		_typed = count
		_text.visible_characters = count
		if _choosing: _choices.show()
	elif not _choosing:
		_show_line(_index + 1)

func _on_surface_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		accept_event()
		advance()

func _input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		if _language_selector.get_popup().visible: return
		if event.keycode == KEY_ESCAPE:
			get_viewport().set_input_as_handled()
			if _history_open: _close_history()
			elif _confirm_open: _cancel_exit()
			elif _hidden: _toggle_hidden()
			elif _finished: close_reader()
			else: _ask_exit()
		elif event.keycode in [KEY_SPACE, KEY_ENTER, KEY_KP_ENTER]:
			if _hidden:
				get_viewport().set_input_as_handled()
				advance()
				return
			if _choosing or _confirm_open or _finished or _history_open: return
			if event.keycode in [KEY_ENTER, KEY_KP_ENTER] and get_viewport().gui_get_focus_owner() is BaseButton: return
			get_viewport().set_input_as_handled()
			advance()

func _toggle_hidden() -> void:
	if _history_open or _confirm_open or _finished: return
	_hidden = not _hidden
	_dialogue.visible = not _hidden
	_title.visible = not _hidden
	_toolbar.visible = not _hidden
	_props_layer.visible = not _hidden and _props_layer.get_child_count() > 0
	_opponent_name.visible = not _hidden and _opponent.visible
	_choices.visible = not _hidden and _choosing and _text.visible_characters >= _text.get_total_character_count()
	_refresh_buttons()

func _toggle_auto() -> void:
	_auto = not _auto
	_skip = false
	_refresh_buttons()

func _toggle_skip() -> void:
	if _choosing: return
	_skip = not _skip
	_auto = false
	_refresh_buttons()

func _toggle_mute() -> void:
	_muted = not _muted
	_voice.volume_db = -80 if _muted else -1.5
	_replay.volume_db = -80 if _muted else -1.5
	_refresh_buttons()

func _set_language(language: String) -> void:
	if not COPY.has(language) or _closing: return
	_language = language
	_refresh_fonts()
	_title.text = _localized(_chapter.title)
	var cur_line: Dictionary = _lines[_index] if _index >= 0 and _index < _lines.size() else {}
	_text.text = _format_story_bbcode(_localized(cur_line.get("text", "")))
	_name.text = _copy(str(cur_line.get("speaker", "narrator")))
	_typed = _text.get_total_character_count()
	_text.visible_characters = int(_typed)
	if _choosing and cur_line.has("choices"):
		for i in _choices.get_child_count(): _choices.get_child(i).text = _localized(cur_line.choices[i])
	var opp_label = _active_opponent_data.get("label", _chapter.get("opponent", {}).get("label", {}))
	_opponent_name.text = _localized(opp_label)
	_refresh_props()
	_refresh_buttons()

func _open_history() -> void:
	if _history_open or _finished: return
	_history_open = true
	_voice.stream_paused = true
	for child in _history_rows.get_children():
		_history_rows.remove_child(child)
		child.queue_free()
	for entry in _history:
		var line: Dictionary = _lines[entry.index] if entry.has("index") else {"speaker": "commander", "text": entry.choice}
		var panel = PanelContainer.new()
		panel.add_theme_stylebox_override("panel", _style(Color(0.18, 0.06, 0.09, 0.96), Color(0.75, 0.48, 0.45, 0.45)))
		_history_rows.add_child(panel)
		var margin = MarginContainer.new()
		margin.add_theme_constant_override("margin_top", 16)
		margin.add_theme_constant_override("margin_bottom", 18)
		panel.add_child(margin)
		var column = VBoxContainer.new()
		margin.add_child(column)
		var heading = HBoxContainer.new()
		column.add_child(heading)
		var speaker = Label.new()
		speaker.text = _copy(line.speaker)
		speaker.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		speaker.add_theme_font_size_override("font_size", 27)
		var sp_col := VAKUU_CRIMSON if str(line.speaker) == "vakuu" else (NAGATO_GOLD if str(line.speaker) == "nagato" else Color(0.86, 0.92, 1.0))
		speaker.add_theme_color_override("font_color", sp_col)
		heading.add_child(speaker)
		if line.has("voice"): _button(heading, _copy("replay"), _play_voice.bind(_replay, line), Vector2(112, 44))
		var body = RichTextLabel.new()
		body.bbcode_enabled = true
		body.fit_content = true
		body.scroll_active = false
		body.mouse_filter = Control.MOUSE_FILTER_IGNORE
		body.text = _format_story_bbcode(_localized(line.text))
		body.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		body.add_theme_font_size_override("normal_font_size", 28)
		body.add_theme_font_size_override("bold_font_size", 28)
		body.add_theme_font_size_override("italics_font_size", 28)
		body.add_theme_font_size_override("bold_italics_font_size", 28)
		body.add_theme_color_override("default_color", Color.WHITE)
		column.add_child(body)
	if _font != null: _apply_font(_history_rows)
	_history_panel.show()
	_history_panel.get_node("Back").grab_focus()
	call_deferred("_scroll_history_bottom")

func _scroll_history_bottom() -> void:
	await get_tree().process_frame
	if is_instance_valid(_scroll): _scroll.scroll_vertical = int(_scroll.get_v_scroll_bar().max_value)

func _close_history() -> void:
	_history_open = false
	_history_panel.hide()
	_replay.stop()
	_voice.stream_paused = false
	get_viewport().gui_release_focus()

func _ask_exit() -> void:
	if _finished:
		close_reader()
		return
	_confirm_open = true
	_voice.stream_paused = true
	_confirm.show()
	_confirm.get_node("Cancel").grab_focus()

func _cancel_exit() -> void:
	_confirm_open = false
	_confirm.hide()
	_voice.stream_paused = false
	get_viewport().gui_release_focus()

func _complete_chapter() -> void:
	if _finished or _closing: return
	_finished = true
	completed.emit()
	close_reader()

func close_reader() -> void:
	if _closing: return
	_closing = true
	_voice.stop()
	_replay.stop()
	hide()
	closed.emit()
	queue_free()

func _exit_tree() -> void:
	if is_instance_valid(_voice): _voice.stop()
	if is_instance_valid(_replay): _replay.stop()
	if _shake != null: _shake.kill()
	if _fade != null: _fade.kill()
	if _opponent_tween != null: _opponent_tween.kill()

func _format_story_bbcode(raw: String) -> String:
	var safe: String = raw.replace("[", "[lb]")
	match _language:
		"zhs":
			return safe.replace("瓦库", "[color=" + VAKUU_CRIMSON_HEX + "]瓦库[/color]")
		"jpn":
			return safe.replace("ヴァクー", "[color=" + VAKUU_CRIMSON_HEX + "]ヴァクー[/color]")
		_:
			return safe.replace("Vakuu", "[color=" + VAKUU_CRIMSON_HEX + "]Vakuu[/color]")

func _build_vfx() -> void:
	_vfx_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
	var grad := Gradient.new()
	grad.colors = PackedColorArray([Color(1, 1, 1, 1), Color(1, 1, 1, 0.45), Color(1, 1, 1, 0)])
	grad.offsets = PackedFloat32Array([0.0, 0.35, 1.0])
	_vfx_glow_tex = GradientTexture2D.new()
	_vfx_glow_tex.gradient = grad
	_vfx_glow_tex.fill = GradientTexture2D.FILL_RADIAL
	_vfx_glow_tex.fill_from = Vector2(0.5, 0.5)
	_vfx_glow_tex.fill_to = Vector2(1.0, 0.5)
	_vfx_glow_tex.width = 256
	_vfx_glow_tex.height = 256

func _clear_vfx() -> void:
	_stage_shake_time = 0.0
	if _design != null: _design.position = _design_base_pos
	if _vfx_layer == null: return
	for child in _vfx_layer.get_children():
		_vfx_layer.remove_child(child)
		child.queue_free()

func _trigger_flash(col: Color, duration: float = 0.55) -> void:
	if _fade != null: _fade.kill()
	_flash.color = col
	_fade = create_tween()
	_fade.tween_property(_flash, "color:a", 0.0, duration)

func _screen_shake(strength: float = 18.0, duration: float = 0.35) -> void:
	_stage_shake_strength = maxf(_stage_shake_strength, strength)
	_stage_shake_duration = maxf(0.05, duration)
	_stage_shake_time = _stage_shake_duration

func _spawn_glow_orb(center: Vector2, radius: float, col: Color, duration: float = 0.45, end_scale: float = 1.8) -> void:
	if _vfx_layer == null: return
	var orb := TextureRect.new()
	orb.texture = _vfx_glow_tex
	orb.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	orb.mouse_filter = Control.MOUSE_FILTER_IGNORE
	orb.size = Vector2(radius * 2.0, radius * 2.0)
	orb.position = center - Vector2(radius, radius)
	orb.pivot_offset = Vector2(radius, radius)
	orb.modulate = col
	var mat := CanvasItemMaterial.new()
	mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	orb.material = mat
	_vfx_layer.add_child(orb)
	var tw := create_tween().set_parallel(true)
	tw.tween_property(orb, "scale", Vector2.ONE * end_scale, duration).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	tw.tween_property(orb, "modulate:a", 0.0, duration)
	tw.chain().tween_callback(orb.queue_free)

func _spawn_slash_arc(p0: Vector2, p1: Vector2, col: Color, width: float = 20.0, duration: float = 0.34) -> void:
	if _vfx_layer == null: return
	var line := Line2D.new()
	var mid: Vector2 = (p0 + p1) * 0.5 + Vector2(-36.0, -44.0)
	line.points = PackedVector2Array([p0, p0.lerp(mid, 0.55), mid, mid.lerp(p1, 0.55), p1])
	line.width = width
	line.default_color = col
	line.antialiased = true
	line.begin_cap_mode = Line2D.LINE_CAP_ROUND
	line.end_cap_mode = Line2D.LINE_CAP_ROUND
	var mat := CanvasItemMaterial.new()
	mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	line.material = mat
	_vfx_layer.add_child(line)
	var tw := create_tween().set_parallel(true)
	tw.tween_property(line, "width", 2.0, duration)
	tw.tween_property(line, "modulate:a", 0.0, duration)
	tw.chain().tween_callback(line.queue_free)

func _spawn_sparks(center: Vector2, col: Color, count: int = 14, speed: float = 280.0) -> void:
	if _vfx_layer == null: return
	var mat := CanvasItemMaterial.new()
	mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	for i in range(count):
		var angle: float = TAU * float(i) / float(count) + 0.17 * float(i % 3)
		var p := Polygon2D.new()
		p.polygon = PackedVector2Array([Vector2(-10, 0), Vector2(0, -5), Vector2(14, 0), Vector2(0, 5)])
		p.color = col
		p.position = center
		p.rotation = angle
		p.material = mat
		_vfx_layer.add_child(p)
		var dist: float = speed * (0.65 + 0.55 * float((i * 7) % 5) / 4.0)
		var tw := create_tween().set_parallel(true)
		tw.tween_property(p, "position", center + Vector2(cos(angle), sin(angle)) * dist, 0.48).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
		tw.tween_property(p, "modulate:a", 0.0, 0.48)
		tw.chain().tween_callback(p.queue_free)

func _play_story_vfx(effect_name: String) -> void:
	var opp_center := Vector2(1380, 420)
	if _opponent.visible:
		opp_center = _opponent.position + _opponent.size * 0.5
	var center := Vector2(960, 440)
	match effect_name:
		"heavy_shake":
			_screen_shake(26.0, 0.45)
			_trigger_flash(Color(1.0, 0.88, 0.88, 0.35), 0.38)
		"sakura_salvo":
			_spawn_glow_orb(opp_center, 220.0, Color(1.0, 0.58, 0.72, 0.85), 0.55, 2.3)
			_spawn_glow_orb(opp_center + Vector2(-90, -40), 160.0, Color(1.0, 0.88, 0.42, 0.82), 0.48, 1.9)
			_spawn_sparks(opp_center, Color(1.0, 0.68, 0.82, 0.96), 20, 420.0)
			_screen_shake(24.0, 0.42)
			_trigger_flash(Color(1.0, 0.82, 0.88, 0.55), 0.48)
		"crimson_slash":
			_spawn_slash_arc(center + Vector2(360, -280), center + Vector2(-320, 220), Color(0.75, 0.18, 0.95, 0.96), 28.0, 0.40)
			_spawn_slash_arc(center + Vector2(310, -240), center + Vector2(-280, 260), Color(1.0, 0.25, 0.30, 0.95), 18.0, 0.36)
			_spawn_sparks(center, Color(1.0, 0.22, 0.32, 0.96), 18, 380.0)
			_screen_shake(30.0, 0.50)
			_trigger_flash(Color(0.95, 0.16, 0.24, 0.62), 0.52)
		"dark_pact":
			_spawn_glow_orb(center, 240.0, Color(0.72, 0.12, 0.35, 0.82), 0.65, 2.4)
			_spawn_sparks(center, Color(0.95, 0.25, 0.42, 0.92), 18, 340.0)
			_screen_shake(20.0, 0.40)
			_trigger_flash(Color(0.32, 0.04, 0.18, 0.72), 0.65)
		"rift_tear":
			_spawn_slash_arc(Vector2(420, 80), Vector2(1540, 560), Color(0.68, 0.32, 1.0, 0.96), 30.0, 0.46)
			_spawn_glow_orb(Vector2(960, 320), 280.0, Color(0.88, 0.72, 1.0, 0.85), 0.60, 2.6)
			_screen_shake(26.0, 0.48)
			_trigger_flash(Color(0.92, 0.84, 1.0, 0.78), 0.68)
