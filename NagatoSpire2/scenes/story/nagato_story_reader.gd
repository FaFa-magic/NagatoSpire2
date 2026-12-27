extends Control
## Pure presentation: deliberately independent of combat, networking and saves.
signal closed
signal completed
signal sfx_requested(event_path: String)

const ART = "res://NagatoSpire2/images/story/"
const OATH_ART = "res://NagatoSpire2/images/story/chapter05/"
const OATH_AUDIO = "res://NagatoSpire2/audio/story/chapter05/"
const IAI_DIR = "res://NagatoSpire2/images/vfx/iai/"
const SEAL_RING_TEX = "res://NagatoSpire2/images/vfx/boss/nagato_divine_seal_ring.png"
const VOICE = "res://NagatoSpire2/audio/story/chapter01/"
const CHAPTER = "res://NagatoSpire2/story/chapter01.json"
const PORTRAIT = "res://NagatoSpire2/images/ui/battle_rewards/changmen_painting.png"
const DESIGN = Vector2(1920, 1080)
const OATH_HAND_RECT = Rect2(852, -40, 460, 692)
const OATH_RING_SIZE = Vector2(116, 68)
const OATH_RING_START_CENTER = Vector2(960, 622)
const OATH_RING_TARGET_CENTER = Vector2(960, 358)
const LANGUAGES = ["zhs", "jpn", "eng", "kor"]
const LANGUAGE_NAMES = ["简体中文", "日本語", "English", "한국어"]
const LANGUAGE_FONTS = {
	"zhs": {
		"body": ["res://fonts/zhs/SourceHanSerifSC-Medium.otf"],
		"speaker": ["res://fonts/zhs/SourceHanSerifSC-Bold.otf", "res://fonts/zhs/SourceHanSerifSC-Medium.otf"]
	},
	"jpn": {
		"body": ["res://fonts/jpn/NotoSansCJKjp-Medium.otf"],
		"speaker": ["res://fonts/jpn/NotoSansCJKjp-Bold.otf", "res://fonts/jpn/NotoSansCJKjp-Medium.otf"]
	},
	"kor": {
		"body": ["res://fonts/kor/GyeonggiCheonnyeonBatangBold.ttf"],
		"speaker": ["res://fonts/kor/GyeonggiCheonnyeonBatangBold.ttf"]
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
		"cancel": "继续阅读", "return": "返回章节", "choice": "请选择你的回应",
		"wear_ring": "按住誓约之戒向上拖动，为长门戴在无名指上（或按 Space）",
		"wear_ring_short": "向上拖动戴上誓约之戒"
	},
	"jpn": {
		"hide": "非表示", "auto": "自動", "history": "履歴", "mute": "消音", "exit": "終了", "skip": "早送り",
		"next": "クリック / Space で次へ", "narrator": "", "nagato": "長門", "commander": "指揮官", "vakuu": "ヴァクー",
		"back": "物語へ戻る", "replay": "再生", "history_title": "会話履歴",
		"exit_title": "物語を終了しますか？", "exit_hint": "この章はタイムラインから何度でも読めます。",
		"cancel": "読み続ける", "return": "章の詳細へ", "choice": "返事を選んでください",
		"wear_ring": "指輪を押したまま上にドラッグして、長門の薬指にはめてください（または Space）",
		"wear_ring_short": "指輪を上にドラッグ"
	},
	"kor": {
		"hide": "숨기기", "auto": "자동", "history": "기록", "mute": "음소거", "exit": "나가기", "skip": "빨리 감기",
		"next": "클릭 또는 스페이스바로 계속", "narrator": "", "nagato": "나가토", "commander": "지휘관", "vakuu": "바쿠",
		"back": "스토리로 돌아가기", "replay": "다시 듣기", "history_title": "대화 기록",
		"exit_title": "스토리를 종료하시겠습니까?", "exit_hint": "연대표에서 언제든지 이 장을 다시 읽을 수 있습니다.",
		"cancel": "계속 읽기", "return": "챕터로 돌아가기", "choice": "대답을 선택하세요.",
		"wear_ring": "서약의 반지를 위로 끌어 나가토의 약지에 끼우거나 스페이스바를 누르세요.",
		"wear_ring_short": "위로 끌어 서약의 반지 끼우기"
	},
	"eng": {
		"hide": "Hide", "auto": "Auto", "history": "History", "mute": "Mute", "exit": "Exit", "skip": "Skip",
		"next": "Click / Space to continue", "narrator": "", "nagato": "Nagato", "commander": "Commander", "vakuu": "Vakuu",
		"back": "Back to Story", "replay": "Replay", "history_title": "Dialogue History",
		"exit_title": "Leave the story?", "exit_hint": "You can read this chapter again from the timeline.",
		"cancel": "Keep Reading", "return": "Back to Chapter", "choice": "Choose your reply",
		"wear_ring": "Hold and drag the oath ring upward onto Nagato's finger (or press Space)",
		"wear_ring_short": "Drag oath ring onto finger"
	}
}
const CHOICE_WIDTH = 1400.0
const CHOICE_MAX_WIDTH = 1520.0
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
var _portrait_origin = Vector2(258, 42)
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
var _oath_bgm: AudioStreamPlayer
var _oath_sfx: AudioStreamPlayer
var _oath_bell: AudioStreamPlayer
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

# Live Weather / Atmosphere Layer (Storm Rain + Kamui Black-Crimson Embers)
var _weather_layer: Control
var _weather_mode: String = "none"
var _rain_drops: Array[Dictionary] = []
var _flame_embers: Array[Dictionary] = []
var _next_ambient_lightning: float = 5.5

# Sakura Interactive Oath Ceremony Layer
var _oath_back: Control
var _oath_rays: TextureRect
var _oath_veil: TextureRect
var _oath_front: Control
var _oath_petals_root: Control
var _oath_petals: Array[Dictionary] = []
var _oath_petals_active: bool = false
var _oath_miracle_halo: TextureRect
var _oath_ringbox: TextureRect
var _oath_wear_backdrop: ColorRect
var _oath_hand: TextureRect
var _oath_ring_glow: TextureRect
var _oath_ring: TextureRect
var _oath_drag_guide: Control
var _oath_drag_arrows: Array[Label] = []
var _oath_drag_hint: Label
var _oath_burst: TextureRect
var _oath_tween: Tween
var _oath_bgm_active: bool = false
var _oath_wear_active: bool = false
var _oath_wear_completing: bool = false
var _oath_ring_dragging: bool = false
var _oath_ring_drag_offset: Vector2 = Vector2.ZERO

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
	_set_weather("none")
	_reset_oath_visuals()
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
	_portrait_origin = Vector2(258, 42)
	_portrait.scale = Vector2(0.78, 0.78)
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

func _load_optional(path: String) -> Texture2D:
	return load(path) if ResourceLoader.exists(path) else null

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
	for lang in ["zhs", "jpn", "kor"]:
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
	_font = _build_multilingual_font(body_base) if _language in ["eng", "kor"] else body_base
	_speaker_font = _build_multilingual_font(speaker_base) if _language in ["eng", "kor"] else speaker_base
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
	_build_oath_back()
	_opponent = _texture(_design, "", Rect2(1210, 122, 580, 550))
	_opponent.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_opponent.hide()
	_opponent_name = _label(_design, "", Rect2(1210, 88, 580, 38), 28)
	_opponent_name.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_opponent_name.add_theme_constant_override("outline_size", 4)
	_opponent_name.add_theme_color_override("font_outline_color", Color(0.04, 0.01, 0.02, 0.92))
	_opponent_name.hide()
	_portrait = _control(_design, Rect2(_portrait_origin, Vector2(1799, 1184)))
	_portrait.scale = Vector2(0.78, 0.78)
	_body = _texture(_portrait, PORTRAIT, Rect2(0, 0, 1799, 1184))
	_face = _texture(_portrait, "", Rect2(854, 428, 100, 99))
	_build_weather()
	_props_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
	_props_layer.hide()
	_build_vfx()
	_build_oath_front()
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
	_hint = _label(_dialogue, "", Rect2(1240, 300, 530, 32), 21)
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
	_choices.position = Vector2((DESIGN.x - CHOICE_WIDTH) * 0.5, 440.0)
	_choices.size = Vector2(CHOICE_WIDTH, 180.0)
	_choices.custom_minimum_size = Vector2(CHOICE_WIDTH, 0.0)
	_choices.alignment = BoxContainer.ALIGNMENT_CENTER
	_choices.add_theme_constant_override("separation", 20)
	_choices.minimum_size_changed.connect(func(): call_deferred("_position_choices"))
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
	_oath_bgm = AudioStreamPlayer.new()
	_oath_bgm.name = "OathBGM"
	if AudioServer.get_bus_index("BGM") >= 0: _oath_bgm.bus = "BGM"
	elif AudioServer.get_bus_index("Music") >= 0: _oath_bgm.bus = "Music"
	add_child(_oath_bgm)
	_oath_sfx = AudioStreamPlayer.new()
	_oath_sfx.name = "OathSFX"
	if AudioServer.get_bus_index("SFX") >= 0: _oath_sfx.bus = "SFX"
	add_child(_oath_sfx)
	_oath_bell = AudioStreamPlayer.new()
	_oath_bell.name = "OathBell"
	if AudioServer.get_bus_index("SFX") >= 0: _oath_bell.bus = "SFX"
	add_child(_oath_bell)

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

func _position_choices() -> void:
	if _choices == null: return
	var min_sz: Vector2 = _choices.get_combined_minimum_size()
	var box_w: float = clampf(maxf(CHOICE_WIDTH, min_sz.x), CHOICE_WIDTH, CHOICE_MAX_WIDTH)
	_choices.size.x = box_w
	var box_h: float = _choices.get_combined_minimum_size().y
	_choices.size = Vector2(box_w, box_h)
	var cx: float = (DESIGN.x - box_w) * 0.5
	var cy: float = clampf(510.0 - box_h * 0.5, 130.0, 706.0 - box_h)
	_choices.position = Vector2(cx, cy)

func _refresh_buttons() -> void:
	for key in ["hide", "auto", "history", "mute", "skip", "exit"]:
		var active = (key == "auto" and _auto) or (key == "skip" and _skip) or (key == "mute" and _muted) or (key == "hide" and _hidden)
		_buttons[key].text = ("✓ " if active else "") + _copy(key)
	_hint.text = _copy("wear_ring_short") if _oath_wear_active else (_copy("choice") if _choosing else _copy("next"))
	if _oath_drag_hint != null: _oath_drag_hint.text = _copy("wear_ring")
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
	if line.has("weather"): _set_weather(str(line.weather))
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
	if line.has("oath_stage"): _apply_oath_stage(str(line.oath_stage))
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
	if effect_name in [
		"heavy_shake", "sakura_salvo", "crimson_slash", "dark_pact", "rift_tear",
		"thunder", "black_flame_blast", "cannon_deflect", "seal_reverse", "pact_shatter", "iai_shatter"
	]:
		_play_story_vfx(effect_name)
	_history.append({"index": index})
	_choosing = line.has("choices")
	_choices.hide()
	for child in _choices.get_children():
		_choices.remove_child(child)
		child.queue_free()
	if _choosing:
		_skip = false
		_choices.size = Vector2(CHOICE_WIDTH, 0.0)
		for option in line.choices:
			var btn := _button(_choices, _localized(option), _choose.bind(option), Vector2(CHOICE_WIDTH, 78.0))
			btn.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			btn.alignment = HORIZONTAL_ALIGNMENT_CENTER
			btn.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
			for state_key in ["normal", "hover", "pressed", "focus"]:
				var sb := btn.get_theme_stylebox(state_key)
				if sb is StyleBoxFlat:
					var dup := sb.duplicate() as StyleBoxFlat
					dup.content_margin_left = 36
					dup.content_margin_right = 36
					dup.content_margin_top = 14
					dup.content_margin_bottom = 14
					btn.add_theme_stylebox_override(state_key, dup)
		call_deferred("_position_choices")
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
	_set_weather(str(scene.get("weather", "none")))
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
	_update_weather(delta)
	_update_oath_particles(delta)
	if _history_open or _confirm_open or _hidden or _finished: return
	_elapsed += delta
	_typed += delta * (48.0 if _language == "eng" else 32.0)
	var count = _text.get_total_character_count()
	_text.visible_characters = mini(count, int(_typed))
	if _choosing:
		if _text.visible_characters >= count:
			if not _choices.visible:
				_position_choices()
				_choices.show()
		return
	if _oath_wear_active:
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
		if _choosing:
			_position_choices()
			_choices.show()
	elif _oath_wear_active:
		return
	elif not _choosing:
		_show_line(_index + 1)

func _on_surface_input(event: InputEvent) -> void:
	if _oath_wear_active and not _hidden and not _history_open and not _confirm_open and not _finished:
		if _oath_wear_completing:
			if event is InputEventMouseButton: accept_event()
			return
		if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
			var design_pos: Vector2 = _to_design_pos(event.position)
			if event.pressed:
				if design_pos.distance_to(_oath_ring_center()) <= 135.0:
					_oath_ring_dragging = true
					_oath_ring_drag_offset = _oath_ring_center() - design_pos
					_set_oath_drag_arrows_visible(false)
					accept_event()
					return
				var count = _text.get_total_character_count()
				if _text.visible_characters < count:
					_typed = count
					_text.visible_characters = count
				accept_event()
				return
			elif _oath_ring_dragging:
				_release_ring_drag()
				accept_event()
				return
	if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and event.pressed:
		accept_event()
		advance()

func _input(event: InputEvent) -> void:
	if _oath_wear_active and not _oath_wear_completing and not _hidden and not _history_open and not _confirm_open and not _finished:
		if event is InputEventMouseMotion and _oath_ring_dragging:
			_update_ring_drag(_to_design_pos(get_local_mouse_position()))
			get_viewport().set_input_as_handled()
			return
		if event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT and not event.pressed and _oath_ring_dragging:
			_release_ring_drag()
			get_viewport().set_input_as_handled()
			return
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
			if _oath_wear_active:
				var count = _text.get_total_character_count()
				if _text.visible_characters < count:
					_typed = count
					_text.visible_characters = count
				else:
					_animate_ring_wear_keyboard()
			else:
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
	if _oath_drag_guide != null:
		_oath_drag_guide.visible = not _hidden and _oath_wear_active and not _oath_wear_completing
	_refresh_buttons()

func _toggle_auto() -> void:
	_auto = not _auto
	_skip = false
	_refresh_buttons()

func _toggle_skip() -> void:
	if _choosing or _oath_wear_active: return
	_skip = not _skip
	_auto = false
	_refresh_buttons()

func _toggle_mute() -> void:
	_muted = not _muted
	_voice.volume_db = -80 if _muted else -1.5
	_replay.volume_db = -80 if _muted else -1.5
	if is_instance_valid(_oath_bgm): _oath_bgm.volume_db = -80 if _muted else -9.5
	if is_instance_valid(_oath_sfx): _oath_sfx.volume_db = -80 if _muted else -3.0
	if is_instance_valid(_oath_bell): _oath_bell.volume_db = -80 if _muted else -4.0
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
		call_deferred("_position_choices")
	var opp_label = _active_opponent_data.get("label", _chapter.get("opponent", {}).get("label", {}))
	_opponent_name.text = _localized(opp_label)
	_refresh_props()
	_refresh_buttons()

func _open_history() -> void:
	if _history_open or _finished: return
	_history_open = true
	_voice.stream_paused = true
	if is_instance_valid(_oath_bgm): _oath_bgm.stream_paused = true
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
	if is_instance_valid(_oath_bgm): _oath_bgm.stream_paused = false
	get_viewport().gui_release_focus()

func _ask_exit() -> void:
	if _finished:
		close_reader()
		return
	_confirm_open = true
	_voice.stream_paused = true
	if is_instance_valid(_oath_bgm): _oath_bgm.stream_paused = true
	_confirm.show()
	_confirm.get_node("Cancel").grab_focus()

func _cancel_exit() -> void:
	_confirm_open = false
	_confirm.hide()
	_voice.stream_paused = false
	if is_instance_valid(_oath_bgm): _oath_bgm.stream_paused = false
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
	_reset_oath_visuals()
	hide()
	closed.emit()
	queue_free()

func _exit_tree() -> void:
	if is_instance_valid(_voice): _voice.stop()
	if is_instance_valid(_replay): _replay.stop()
	if is_instance_valid(_oath_bgm): _oath_bgm.stop()
	if is_instance_valid(_oath_sfx): _oath_sfx.stop()
	if is_instance_valid(_oath_bell): _oath_bell.stop()
	if _shake != null: _shake.kill()
	if _fade != null: _fade.kill()
	if _opponent_tween != null: _opponent_tween.kill()
	if _oath_tween != null: _oath_tween.kill()

func _format_story_bbcode(raw: String) -> String:
	var safe: String = raw.replace("[", "[lb]")
	match _language:
		"zhs":
			return safe.replace("瓦库", "[color=" + VAKUU_CRIMSON_HEX + "]瓦库[/color]")
		"jpn":
			return safe.replace("ヴァクー", "[color=" + VAKUU_CRIMSON_HEX + "]ヴァクー[/color]")
		"kor":
			return safe.replace("바쿠", "[color=" + VAKUU_CRIMSON_HEX + "]바쿠[/color]")
		_:
			return safe.replace("Vakuu", "[color=" + VAKUU_CRIMSON_HEX + "]Vakuu[/color]")

# ==============================================================================
# LIVE WEATHER & ATMOSPHERE LAYER (STORM RAIN + BLACK-CRIMSON KAMUI EMBERS)
# ==============================================================================
func _build_weather() -> void:
	_weather_layer = _control(_design, Rect2(Vector2.ZERO, DESIGN))
	_weather_layer.hide()

func _set_weather(mode: String) -> void:
	if mode == _weather_mode: return
	_weather_mode = mode
	_rain_drops.clear()
	_flame_embers.clear()
	if _weather_layer == null: return
	for child in _weather_layer.get_children():
		_weather_layer.remove_child(child)
		child.queue_free()
	if mode == "none" or mode.is_empty():
		_weather_layer.hide()
		return
	_weather_layer.show()
	var rng := RandomNumberGenerator.new()
	rng.seed = 90505
	var has_rain: bool = mode in ["storm", "light_rain", "storm_flames"]
	var heavy_rain: bool = mode in ["storm", "storm_flames"]
	var has_flames: bool = mode in ["black_flames", "storm_flames"]
	if has_rain:
		var drop_count: int = 52 if heavy_rain else 26
		for i in range(drop_count):
			var drop := ColorRect.new()
			var w_px: float = 2.0 if (heavy_rain and i % 3 == 0) else 1.5
			var h_px: float = rng.randf_range(76.0, 158.0) if heavy_rain else rng.randf_range(52.0, 96.0)
			drop.size = Vector2(w_px, h_px)
			drop.rotation_degrees = 12.0 if heavy_rain else 7.0
			drop.color = Color(0.76, 0.86, 1.0, rng.randf_range(0.18, 0.42) if heavy_rain else rng.randf_range(0.12, 0.28))
			drop.mouse_filter = Control.MOUSE_FILTER_IGNORE
			var x0: float = rng.randf_range(-80.0, DESIGN.x + 220.0)
			var y0: float = rng.randf_range(-200.0, DESIGN.y)
			drop.position = Vector2(x0, y0)
			_weather_layer.add_child(drop)
			_rain_drops.append({
				"node": drop, "x": x0, "y": y0, "h": h_px,
				"vy": rng.randf_range(1250.0, 1950.0) if heavy_rain else rng.randf_range(760.0, 1180.0),
				"vx": -280.0 if heavy_rain else -110.0
			})
	if has_flames:
		var add_mat := CanvasItemMaterial.new()
		add_mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
		for i in range(30):
			var is_dark: bool = i % 3 == 0
			var e := Polygon2D.new()
			var r: float = rng.randf_range(5.0, 13.0) if is_dark else rng.randf_range(3.5, 9.5)
			e.polygon = PackedVector2Array([Vector2(0, -r * 1.4), Vector2(r * 0.75, 0), Vector2(0, r * 1.4), Vector2(-r * 0.75, 0)])
			e.color = Color(0.14, 0.02, 0.08, 0.78) if is_dark else Color(1.0, rng.randf_range(0.18, 0.42), rng.randf_range(0.20, 0.36), rng.randf_range(0.55, 0.92))
			if not is_dark: e.material = add_mat
			var ex: float = rng.randf_range(60.0, DESIGN.x - 60.0)
			var ey: float = rng.randf_range(80.0, DESIGN.y + 80.0)
			e.position = Vector2(ex, ey)
			_weather_layer.add_child(e)
			_flame_embers.append({
				"node": e, "base_x": ex, "y": ey,
				"vy": rng.randf_range(95.0, 210.0),
				"amp": rng.randf_range(18.0, 52.0),
				"freq": rng.randf_range(1.4, 2.8),
				"phase": rng.randf_range(0.0, TAU)
			})
	_next_ambient_lightning = rng.randf_range(4.2, 8.5)

func _update_weather(delta: float) -> void:
	if _weather_mode == "none" or _weather_layer == null or not _weather_layer.visible: return
	for d in _rain_drops:
		d.x += d.vx * delta
		d.y += d.vy * delta
		if d.y > DESIGN.y + 40.0:
			d.y = -d.h - fmod(d.x * 0.13 + _visual_time * 97.0, 140.0)
			d.x = fmod(absf(d.x + 413.0), DESIGN.x + 260.0) - 60.0
		d.node.position = Vector2(d.x, d.y)
	for e in _flame_embers:
		e.y -= e.vy * delta
		if e.y < -40.0:
			e.y = DESIGN.y + 30.0
		e.node.position = Vector2(e.base_x + sin(_visual_time * e.freq + e.phase) * e.amp, e.y)
		e.node.rotation = sin(_visual_time * 2.2 + e.phase) * 0.4
	if _weather_mode in ["storm", "storm_flames"]:
		_next_ambient_lightning -= delta
		if _next_ambient_lightning <= 0.0:
			_next_ambient_lightning = 5.5 + fmod(_visual_time * 3.7, 5.5)
			if _fade == null or not _fade.is_running():
				_trigger_flash(Color(0.84, 0.90, 1.0, 0.20), 0.28)

# ==============================================================================
# SAKURA EDITION INTERACTIVE OATH CEREMONY
# ==============================================================================
func _build_oath_back() -> void:
	_oath_back = _control(_design, Rect2(Vector2.ZERO, DESIGN))
	var add_mat = CanvasItemMaterial.new()
	add_mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	_oath_rays = _texture(_oath_back, "", Rect2(0, 0, DESIGN.x, DESIGN.y))
	_oath_rays.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	_oath_rays.material = add_mat
	_oath_rays.hide()
	_oath_veil = _texture(_oath_back, "", Rect2(0, 0, DESIGN.x, DESIGN.y))
	_oath_veil.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	_oath_veil.material = add_mat
	_oath_veil.hide()

func _build_oath_front() -> void:
	_oath_front = _control(_design, Rect2(Vector2.ZERO, DESIGN))
	var add_mat = CanvasItemMaterial.new()
	add_mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	_oath_petals_root = _control(_oath_front, Rect2(Vector2.ZERO, DESIGN))
	_oath_petals_root.hide()
	var halo_grad := Gradient.new()
	halo_grad.offsets = PackedFloat32Array([0.0, 0.25, 0.58, 0.84, 1.0])
	halo_grad.colors = PackedColorArray([
		Color(1.0, 0.98, 0.96, 0.96),
		Color(1.0, 0.90, 0.92, 0.80),
		Color(1.0, 0.84, 0.86, 0.36),
		Color(1.0, 0.88, 0.80, 0.12),
		Color(1.0, 0.88, 0.80, 0.0)
	])
	var halo_tex := GradientTexture2D.new()
	halo_tex.gradient = halo_grad
	halo_tex.fill = GradientTexture2D.FILL_RADIAL
	halo_tex.fill_from = Vector2(0.5, 0.5)
	halo_tex.fill_to = Vector2(0.98, 0.5)
	halo_tex.width = 512
	halo_tex.height = 512
	_oath_miracle_halo = _texture(_oath_front, "", Rect2(-440, -860, 2800, 2800))
	_oath_miracle_halo.texture = halo_tex
	_oath_miracle_halo.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_oath_miracle_halo.pivot_offset = Vector2(1400, 1400)
	_oath_miracle_halo.hide()
	_oath_ringbox = _texture(_oath_front, "", Rect2(1380, 210, 350, 350))
	_oath_ringbox.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_oath_ringbox.pivot_offset = Vector2(175, 175)
	_oath_ringbox.hide()
	_oath_wear_backdrop = ColorRect.new()
	_oath_wear_backdrop.size = DESIGN
	_oath_wear_backdrop.color = Color(0.12, 0.04, 0.08, 0.52)
	_oath_wear_backdrop.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_oath_front.add_child(_oath_wear_backdrop)
	_oath_wear_backdrop.hide()
	_oath_hand = _texture(_oath_front, "", OATH_HAND_RECT)
	_oath_hand.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_oath_hand.pivot_offset = OATH_HAND_RECT.size * 0.5
	_oath_hand.hide()
	_oath_drag_guide = _control(_oath_front, Rect2(Vector2.ZERO, DESIGN))
	_oath_drag_arrows.clear()
	for i in range(3):
		var arrow := _label(_oath_drag_guide, "▲", Rect2(OATH_RING_TARGET_CENTER.x - 28.0, 542.0 - i * 44.0, 56.0, 36.0), 28)
		arrow.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		arrow.add_theme_color_override("font_color", Color(1.0, 0.92, 0.78, 0.94))
		arrow.add_theme_color_override("font_outline_color", Color(0.28, 0.08, 0.12, 0.92))
		arrow.add_theme_constant_override("outline_size", 4)
		_oath_drag_arrows.append(arrow)
	var hint_panel := Panel.new()
	hint_panel.position = Vector2(510, 682)
	hint_panel.size = Vector2(900, 48)
	hint_panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var hint_box := _style(Color(0.16, 0.04, 0.08, 0.90), Color(1.0, 0.86, 0.72, 0.86))
	hint_box.set_corner_radius_all(22)
	hint_panel.add_theme_stylebox_override("panel", hint_box)
	_oath_drag_guide.add_child(hint_panel)
	_oath_drag_hint = _label(hint_panel, "", Rect2(16, 4, 868, 40), 22)
	_oath_drag_hint.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_oath_drag_hint.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	_oath_drag_hint.add_theme_color_override("font_color", Color(1.0, 0.96, 0.90))
	_oath_drag_guide.hide()
	var ring_grad := Gradient.new()
	ring_grad.offsets = PackedFloat32Array([0.0, 0.42, 1.0])
	ring_grad.colors = PackedColorArray([Color(1.0, 0.94, 0.86, 0.88), Color(1.0, 0.76, 0.82, 0.34), Color(1.0, 0.72, 0.62, 0.0)])
	var ring_glow_tex := GradientTexture2D.new()
	ring_glow_tex.gradient = ring_grad
	ring_glow_tex.fill = GradientTexture2D.FILL_RADIAL
	ring_glow_tex.fill_from = Vector2(0.5, 0.5)
	ring_glow_tex.fill_to = Vector2(0.95, 0.5)
	ring_glow_tex.width = 256
	ring_glow_tex.height = 256
	_oath_ring_glow = _texture(_oath_front, "", Rect2(OATH_RING_START_CENTER - Vector2(115, 115), Vector2(230, 230)))
	_oath_ring_glow.texture = ring_glow_tex
	_oath_ring_glow.pivot_offset = Vector2(115, 115)
	_oath_ring_glow.material = add_mat
	_oath_ring_glow.hide()
	_oath_ring = _texture(_oath_front, "", Rect2(OATH_RING_START_CENTER - OATH_RING_SIZE * 0.5, OATH_RING_SIZE))
	_oath_ring.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_oath_ring.pivot_offset = OATH_RING_SIZE * 0.5
	_oath_ring.hide()
	var burst_grad := Gradient.new()
	burst_grad.offsets = PackedFloat32Array([0.0, 0.28, 0.65, 1.0])
	burst_grad.colors = PackedColorArray([Color(1.0, 0.99, 0.94, 0.96), Color(1.0, 0.88, 0.84, 0.66), Color(1.0, 0.80, 0.84, 0.20), Color(1.0, 0.84, 0.72, 0.0)])
	var burst_tex := GradientTexture2D.new()
	burst_tex.gradient = burst_grad
	burst_tex.fill = GradientTexture2D.FILL_RADIAL
	burst_tex.fill_from = Vector2(0.5, 0.5)
	burst_tex.fill_to = Vector2(0.98, 0.5)
	burst_tex.width = 512
	burst_tex.height = 512
	_oath_burst = _texture(_oath_front, "", Rect2(410, -192, 1100, 1100))
	_oath_burst.texture = burst_tex
	_oath_burst.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_oath_burst.pivot_offset = Vector2(550, 550)
	_oath_burst.material = add_mat
	_oath_burst.hide()

func _ensure_oath_textures() -> void:
	if _oath_rays.texture == null:
		_oath_rays.texture = _load_optional(OATH_ART + "oath_light_rays.png")
		_oath_veil.texture = _load_optional(OATH_ART + "oath_veil.png")
		_oath_hand.texture = _load_optional(OATH_ART + "oath_hand.png")
		_oath_ring.texture = _load_optional(OATH_ART + "oath_ring.png")
	if _oath_petals.is_empty():
		var sharp_list: Array[Texture2D] = []
		var blur_list: Array[Texture2D] = []
		for idx in range(1, 5):
			var ts: Texture2D = _load_optional(OATH_ART + "oath_petal_%d.png" % idx)
			if ts != null: sharp_list.append(ts)
			var tb: Texture2D = _load_optional(OATH_ART + "oath_petal_%d_blur.png" % idx)
			if tb != null: blur_list.append(tb)
		if not sharp_list.is_empty() or not blur_list.is_empty():
			var rng = RandomNumberGenerator.new()
			rng.seed = 30505
			for i in range(28):
				var is_bokeh: bool = i >= 18 and not blur_list.is_empty()
				var pool: Array[Texture2D] = blur_list if is_bokeh else (sharp_list if not sharp_list.is_empty() else blur_list)
				var p = TextureRect.new()
				p.texture = pool[rng.randi_range(0, pool.size() - 1)]
				p.flip_h = rng.randf() < 0.5
				p.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
				p.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
				p.mouse_filter = Control.MOUSE_FILTER_IGNORE
				var s: float = rng.randf_range(68.0, 122.0) if is_bokeh else rng.randf_range(34.0, 68.0)
				p.size = Vector2(s, s)
				p.pivot_offset = p.size * 0.5
				var x0: float = rng.randf_range(20.0, DESIGN.x - 80.0)
				var y0: float = -s - rng.randf_range(20.0, 1200.0)
				p.position = Vector2(x0, y0)
				p.rotation = rng.randf_range(-1.4, 1.4)
				var alpha: float = rng.randf_range(0.42, 0.70) if is_bokeh else rng.randf_range(0.72, 0.96)
				p.modulate = Color(1.0, 0.98, 0.99, alpha)
				_oath_petals_root.add_child(p)
				_oath_petals.append({
					"node": p, "base_x": x0, "y": y0, "size": s,
					"speed": rng.randf_range(58.0, 98.0) if is_bokeh else rng.randf_range(44.0, 82.0),
					"amp": rng.randf_range(46.0, 96.0) if is_bokeh else rng.randf_range(34.0, 74.0),
					"freq": rng.randf_range(0.55, 1.15) if is_bokeh else rng.randf_range(0.78, 1.55),
					"phase": rng.randf_range(0.0, TAU),
					"rot_speed": rng.randf_range(-0.55, 0.55) if is_bokeh else rng.randf_range(-0.95, 0.95)
				})

func _reset_oath_petals_top() -> void:
	var rng = RandomNumberGenerator.new()
	rng.seed = 30505 + int(Time.get_ticks_msec() % 10000)
	for i in _oath_petals.size():
		var item: Dictionary = _oath_petals[i]
		var s: float = float(item.get("size", 56.0))
		var stagger: float = rng.randf_range(12.0, 120.0) if i < 5 else rng.randf_range(130.0, 1280.0)
		item.y = -s - stagger
		item.base_x = rng.randf_range(40.0, DESIGN.x - 80.0)
		item.node.position = Vector2(item.base_x, item.y)

func _reset_oath_visuals() -> void:
	if _oath_tween != null: _oath_tween.kill()
	_oath_petals_active = false
	_oath_bgm_active = false
	_oath_wear_active = false
	_oath_wear_completing = false
	_oath_ring_dragging = false
	if is_instance_valid(_oath_bgm): _oath_bgm.stop()
	if is_instance_valid(_oath_sfx): _oath_sfx.stop()
	if is_instance_valid(_oath_bell): _oath_bell.stop()
	if _oath_rays != null: _oath_rays.hide()
	if _oath_veil != null: _oath_veil.hide()
	if _oath_petals_root != null: _oath_petals_root.hide()
	if _oath_miracle_halo != null: _oath_miracle_halo.hide()
	if _oath_ringbox != null: _oath_ringbox.hide()
	if _oath_wear_backdrop != null: _oath_wear_backdrop.hide()
	if _oath_hand != null: _oath_hand.hide()
	if _oath_ring_glow != null: _oath_ring_glow.hide()
	if _oath_ring != null: _oath_ring.hide()
	if _oath_drag_guide != null: _oath_drag_guide.hide()
	if _oath_burst != null: _oath_burst.hide()

func _play_oath_audio(player: AudioStreamPlayer, file_name: String, vol_db: float) -> void:
	var p = OATH_AUDIO + file_name
	if ResourceLoader.exists(p):
		var stream = load(p)
		if player == _oath_bgm and stream is AudioStreamOggVorbis:
			stream.loop = true
		player.stream = stream
		player.volume_db = -80 if _muted else vol_db
		player.play()

func _to_design_pos(local_pos: Vector2) -> Vector2:
	var factor: float = maxf(0.001, _design.scale.x)
	return (local_pos - _design.position) / factor

func _oath_ring_center() -> Vector2:
	return _oath_ring.position + _oath_ring.size * 0.5

func _set_oath_ring_center(center: Vector2) -> void:
	_oath_ring.position = center - _oath_ring.size * 0.5
	if _oath_ring_glow != null:
		_oath_ring_glow.position = center - _oath_ring_glow.size * 0.5

func _set_oath_drag_arrows_visible(show_arrows: bool) -> void:
	for arrow in _oath_drag_arrows:
		if is_instance_valid(arrow): arrow.visible = show_arrows

func _update_ring_drag(design_pos: Vector2) -> void:
	var target_y: float = clampf(design_pos.y + _oath_ring_drag_offset.y, OATH_RING_TARGET_CENTER.y, OATH_RING_START_CENTER.y + 28.0)
	var target_x: float = clampf(lerpf(design_pos.x + _oath_ring_drag_offset.x, OATH_RING_TARGET_CENTER.x, 0.72), OATH_RING_TARGET_CENTER.x - 52.0, OATH_RING_TARGET_CENTER.x + 52.0)
	var progress: float = clampf((OATH_RING_START_CENTER.y - target_y) / maxf(1.0, OATH_RING_START_CENTER.y - OATH_RING_TARGET_CENTER.y), 0.0, 1.0)
	_set_oath_ring_center(Vector2(target_x, target_y))
	var s: float = lerpf(1.0, 0.74, progress)
	_oath_ring.scale = Vector2(s, s)
	if _oath_ring_glow != null:
		_oath_ring_glow.scale = Vector2.ONE * lerpf(1.0, 1.45, progress)
		_oath_ring_glow.modulate.a = lerpf(0.65, 1.0, progress)
	if target_y <= OATH_RING_TARGET_CENTER.y + 24.0:
		_complete_ring_wear()

func _release_ring_drag() -> void:
	_oath_ring_dragging = false
	if not _oath_wear_active or _oath_wear_completing: return
	_set_oath_drag_arrows_visible(true)
	var tw := create_tween().set_parallel(true)
	var start_top := OATH_RING_START_CENTER - _oath_ring.size * 0.5
	tw.tween_property(_oath_ring, "position", start_top, 0.28).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
	tw.tween_property(_oath_ring, "scale", Vector2.ONE, 0.28)
	if _oath_ring_glow != null:
		tw.tween_property(_oath_ring_glow, "position", OATH_RING_START_CENTER - _oath_ring_glow.size * 0.5, 0.28).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
		tw.tween_property(_oath_ring_glow, "scale", Vector2.ONE, 0.28)

func _animate_ring_wear_keyboard() -> void:
	if not _oath_wear_active or _oath_wear_completing: return
	_oath_wear_completing = true
	_oath_ring_dragging = false
	_set_oath_drag_arrows_visible(false)
	if _oath_drag_guide != null: _oath_drag_guide.hide()
	var tw := create_tween().set_parallel(true)
	var target_top := OATH_RING_TARGET_CENTER - _oath_ring.size * 0.5
	tw.tween_property(_oath_ring, "position", target_top, 0.65).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
	tw.tween_property(_oath_ring, "scale", Vector2(0.74, 0.74), 0.65)
	if _oath_ring_glow != null:
		tw.tween_property(_oath_ring_glow, "position", OATH_RING_TARGET_CENTER - _oath_ring_glow.size * 0.5, 0.65).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
		tw.tween_property(_oath_ring_glow, "scale", Vector2(1.45, 1.45), 0.65)
	tw.chain().tween_callback(func():
		_oath_wear_completing = false
		_complete_ring_wear()
	)

func _complete_ring_wear() -> void:
	if not _oath_wear_active or _oath_wear_completing: return
	_oath_wear_completing = true
	_oath_ring_dragging = false
	_set_oath_drag_arrows_visible(false)
	if _oath_drag_guide != null: _oath_drag_guide.hide()
	_set_oath_ring_center(OATH_RING_TARGET_CENTER)
	_oath_ring.scale = Vector2(0.74, 0.74)
	_oath_burst.position = OATH_RING_TARGET_CENTER - _oath_burst.size * 0.5
	_oath_burst.show()
	_oath_burst.scale = Vector2(0.35, 0.35)
	_oath_burst.modulate.a = 0.94
	_play_oath_audio(_oath_sfx, "sfx_oath_ring.ogg", -2.5)
	_play_oath_audio(_oath_bell, "sfx_oath_bell.ogg", -3.5)
	_spawn_sparks(OATH_RING_TARGET_CENTER, Color(1.0, 0.88, 0.92, 0.96), 24, 420.0)
	_trigger_flash(Color(1.0, 0.96, 0.94, 0.68), 0.95)
	if _oath_tween != null: _oath_tween.kill()
	_oath_tween = create_tween()
	_oath_tween.tween_property(_oath_burst, "scale", Vector2(1.85, 1.85), 1.35).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	_oath_tween.parallel().tween_property(_oath_burst, "modulate:a", 0.0, 1.45)
	if _oath_ring_glow != null:
		_oath_tween.parallel().tween_property(_oath_ring_glow, "scale", Vector2(1.32, 1.32), 1.0)
		_oath_tween.parallel().tween_property(_oath_ring_glow, "modulate:a", 0.45, 1.0)
	_oath_tween.tween_interval(2.0)
	_oath_tween.tween_property(_oath_hand, "modulate:a", 0.0, 0.75)
	_oath_tween.parallel().tween_property(_oath_ring, "modulate:a", 0.0, 0.75)
	if _oath_ring_glow != null:
		_oath_tween.parallel().tween_property(_oath_ring_glow, "modulate:a", 0.0, 0.65)
	if _oath_wear_backdrop != null:
		_oath_tween.parallel().tween_property(_oath_wear_backdrop, "modulate:a", 0.0, 0.75)
	_oath_tween.tween_callback(func():
		_oath_hand.hide()
		_oath_ring.hide()
		if _oath_wear_backdrop != null: _oath_wear_backdrop.hide()
		if _oath_ring_glow != null: _oath_ring_glow.hide()
		_oath_burst.hide()
		_oath_wear_active = false
		_oath_wear_completing = false
		_refresh_buttons()
		if not _closing:
			_show_line(_index + 1)
	)

func _update_oath_particles(delta: float) -> void:
	if _oath_rays != null and _oath_rays.visible:
		_oath_rays.modulate.a = 0.44 + 0.14 * sin(_visual_time * 1.4)
	if _oath_veil != null and _oath_veil.visible:
		_oath_veil.modulate.a = 0.30 + 0.08 * sin(_visual_time * 1.1 + 0.8)
	if _oath_wear_active and not _oath_wear_completing:
		if _oath_hand != null and _oath_hand.visible and (_oath_tween == null or not _oath_tween.is_running()):
			_oath_hand.position.y = OATH_HAND_RECT.position.y + sin(_visual_time * 1.8) * 4.5
		if not _oath_ring_dragging and _oath_ring != null and _oath_ring.visible and (_oath_tween == null or not _oath_tween.is_running()):
			var bob: float = sin(_visual_time * 2.8) * 6.0
			_set_oath_ring_center(OATH_RING_START_CENTER + Vector2(0.0, bob))
			var pulse: float = 1.0 + 0.055 * sin(_visual_time * 3.4)
			_oath_ring.scale = Vector2(pulse, pulse)
			if _oath_ring_glow != null:
				_oath_ring_glow.scale = Vector2.ONE * (0.95 + 0.16 * sin(_visual_time * 3.4))
				_oath_ring_glow.modulate.a = 0.62 + 0.24 * sin(_visual_time * 3.4)
		for i in _oath_drag_arrows.size():
			var arrow: Label = _oath_drag_arrows[i]
			var phase: float = fmod(_visual_time * 1.8 - i * 0.26, 1.0)
			if phase < 0.0: phase += 1.0
			arrow.modulate.a = 0.18 + 0.82 * sin(phase * PI)
	if _oath_petals_active:
		for item in _oath_petals:
			item.y += item.speed * delta
			var margin: float = float(item.get("size", 68.0)) + 40.0
			if item.y > DESIGN.y + margin:
				item.y = -margin
			var n: TextureRect = item.node
			n.position = Vector2(item.base_x + sin(_visual_time * item.freq + item.phase) * item.amp, item.y)
			n.rotation += item.rot_speed * delta

func _apply_oath_stage(stage: String) -> void:
	_ensure_oath_textures()
	if _oath_tween != null: _oath_tween.kill()
	_oath_tween = create_tween().set_parallel(true)
	match stage:
		"ringbox_closed":
			_oath_ringbox.texture = _load_optional(OATH_ART + "ringbox_closed.png")
			_oath_ringbox.show()
			_oath_ringbox.modulate.a = 0.0
			_oath_ringbox.scale = Vector2(0.86, 0.86)
			_oath_tween.tween_property(_oath_ringbox, "modulate:a", 1.0, 0.55)
			_oath_tween.tween_property(_oath_ringbox, "scale", Vector2.ONE, 0.55).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
		"ringbox_open":
			_oath_ringbox.texture = _load_optional(OATH_ART + "ringbox_open.png")
			_oath_ringbox.show()
			_oath_ringbox.modulate.a = 1.0
			_oath_ringbox.scale = Vector2(0.95, 0.95)
			var box_center: Vector2 = _oath_ringbox.position + _oath_ringbox.size * 0.5
			_oath_burst.position = box_center - _oath_burst.size * 0.5
			_oath_burst.show()
			_oath_burst.modulate.a = 0.88
			_oath_burst.scale = Vector2(0.45, 0.45)
			_oath_tween.tween_property(_oath_ringbox, "scale", Vector2.ONE, 0.32).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
			_oath_tween.tween_property(_oath_burst, "scale", Vector2(1.08, 1.08), 0.88)
			_oath_tween.tween_property(_oath_burst, "modulate:a", 0.0, 0.92)
			_play_oath_audio(_oath_sfx, "sfx_oath_ring.ogg", -3.0)
		"clear_ringbox":
			_oath_tween.tween_property(_oath_ringbox, "modulate:a", 0.0, 0.45)
			_oath_tween.chain().tween_callback(_oath_ringbox.hide)
		"sakura_miracle":
			_oath_ringbox.hide()
			_oath_miracle_halo.show()
			_oath_miracle_halo.modulate.a = 0.0
			_oath_miracle_halo.scale = Vector2(0.28, 0.28)
			_oath_tween.kill()
			_oath_tween = create_tween()
			_oath_tween.tween_property(_oath_miracle_halo, "modulate:a", 0.94, 0.95).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
			_oath_tween.parallel().tween_property(_oath_miracle_halo, "scale", Vector2(1.24, 1.24), 1.1).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
			_oath_tween.tween_property(_oath_miracle_halo, "modulate:a", 0.0, 1.55).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
			_oath_tween.parallel().tween_property(_oath_miracle_halo, "scale", Vector2(1.68, 1.68), 1.55).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_OUT)
			_oath_tween.tween_callback(_oath_miracle_halo.hide)
			_oath_bgm_active = true
			_play_oath_audio(_oath_bgm, "bgm_oath.ogg", -9.5)
			_play_oath_audio(_oath_bell, "sfx_oath_bell.ogg", -4.5)
		"sakura_petals":
			_oath_ringbox.hide()
			if _oath_miracle_halo.visible:
				var halo_fade := create_tween()
				halo_fade.tween_property(_oath_miracle_halo, "modulate:a", 0.0, 0.75).set_trans(Tween.TRANS_SINE)
				halo_fade.tween_callback(_oath_miracle_halo.hide)
			_oath_rays.show()
			_oath_rays.modulate.a = 0.0
			_oath_veil.show()
			_oath_veil.modulate.a = 0.0
			_reset_oath_petals_top()
			_oath_petals_root.show()
			_oath_petals_root.modulate.a = 1.0
			_oath_petals_active = true
			_oath_tween.tween_property(_oath_rays, "modulate:a", 0.45, 0.9)
			_oath_tween.tween_property(_oath_veil, "modulate:a", 0.30, 1.1)
		"ring_wear_interactive":
			_oath_ringbox.hide()
			_oath_miracle_halo.hide()
			_portrait.visible = false
			_oath_wear_active = true
			_oath_wear_completing = false
			_oath_ring_dragging = false
			_skip = false
			_set_oath_drag_arrows_visible(true)
			if _oath_wear_backdrop != null:
				_oath_wear_backdrop.show()
				_oath_wear_backdrop.modulate.a = 0.0
				_oath_tween.tween_property(_oath_wear_backdrop, "modulate:a", 1.0, 0.35)
			_oath_hand.show()
			_oath_hand.modulate.a = 0.0
			_oath_hand.position = OATH_HAND_RECT.position - Vector2(0.0, 60.0)
			_oath_hand.scale = Vector2.ONE
			_oath_ring.show()
			_oath_ring.modulate.a = 0.0
			_oath_ring.scale = Vector2(0.88, 0.88)
			_set_oath_ring_center(OATH_RING_START_CENTER + Vector2(0.0, 26.0))
			if _oath_ring_glow != null:
				_oath_ring_glow.show()
				_oath_ring_glow.modulate.a = 0.0
				_oath_ring_glow.scale = Vector2(0.75, 0.75)
			if _oath_drag_guide != null:
				_oath_drag_guide.visible = not _hidden
				_oath_drag_guide.modulate.a = 0.0
				_oath_drag_hint.text = _copy("wear_ring")
			_oath_tween.tween_property(_oath_hand, "modulate:a", 1.0, 0.42)
			_oath_tween.tween_property(_oath_hand, "position", OATH_HAND_RECT.position, 0.48).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
			_oath_tween.tween_property(_oath_ring, "modulate:a", 1.0, 0.4).set_delay(0.08)
			_oath_tween.tween_property(_oath_ring, "position", OATH_RING_START_CENTER - _oath_ring.size * 0.5, 0.45).set_delay(0.08).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
			_oath_tween.tween_property(_oath_ring, "scale", Vector2.ONE, 0.4).set_delay(0.08)
			if _oath_ring_glow != null:
				_oath_tween.tween_property(_oath_ring_glow, "modulate:a", 0.80, 0.4).set_delay(0.08)
				_oath_tween.tween_property(_oath_ring_glow, "position", OATH_RING_START_CENTER - _oath_ring_glow.size * 0.5, 0.45).set_delay(0.08)
				_oath_tween.tween_property(_oath_ring_glow, "scale", Vector2.ONE, 0.4).set_delay(0.08)
			if _oath_drag_guide != null:
				_oath_tween.tween_property(_oath_drag_guide, "modulate:a", 1.0, 0.35).set_delay(0.18)
			_refresh_buttons()
		"oath_end":
			_oath_bgm_active = false
			_oath_wear_active = false
			_oath_wear_completing = false
			_oath_ring_dragging = false
			if _oath_wear_backdrop != null: _oath_wear_backdrop.hide()
			if _oath_drag_guide != null: _oath_drag_guide.hide()
			if _oath_hand != null: _oath_hand.hide()
			if _oath_ring != null: _oath_ring.hide()
			if _oath_ring_glow != null: _oath_ring_glow.hide()
			_oath_tween.tween_property(_oath_rays, "modulate:a", 0.0, 0.9)
			_oath_tween.tween_property(_oath_veil, "modulate:a", 0.0, 0.9)
			_oath_tween.tween_property(_oath_petals_root, "modulate:a", 0.0, 1.0)
			if _oath_bgm.playing:
				_oath_tween.tween_property(_oath_bgm, "volume_db", -50.0, 1.4)
			_oath_tween.chain().tween_callback(func():
				_oath_petals_active = false
				_oath_petals_root.hide()
				_oath_petals_root.modulate.a = 1.0
				_oath_rays.hide()
				_oath_veil.hide()
				_oath_bgm.stop()
			)

# ==============================================================================
# STORY COMBAT & CLIMAX VFX (INCLUDING LIVE 5-FRAME IAI KATANA DRAW)
# ==============================================================================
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

func _spawn_seal_ring(center: Vector2, size_px: float, col: Color, duration: float = 0.75, spin_deg: float = 55.0) -> void:
	if _vfx_layer == null: return
	var tex: Texture2D = _load_optional(SEAL_RING_TEX)
	if tex == null: return
	var ring := TextureRect.new()
	ring.texture = tex
	ring.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	ring.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ring.size = Vector2(size_px, size_px)
	ring.position = center - Vector2(size_px * 0.5, size_px * 0.5)
	ring.pivot_offset = Vector2(size_px * 0.5, size_px * 0.5)
	ring.scale = Vector2(0.45, 0.45)
	ring.modulate = col
	var mat := CanvasItemMaterial.new()
	mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	ring.material = mat
	_vfx_layer.add_child(ring)
	var tw := create_tween().set_parallel(true)
	tw.tween_property(ring, "scale", Vector2(1.45, 1.45), duration).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	tw.tween_property(ring, "rotation_degrees", spin_deg, duration)
	tw.tween_property(ring, "modulate:a", 0.0, duration).set_delay(duration * 0.25)
	tw.chain().tween_callback(ring.queue_free)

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

func _spawn_lightning_bolt(p0: Vector2, p1: Vector2, col: Color, width: float = 14.0, duration: float = 0.42, seed_val: int = 7) -> void:
	if _vfx_layer == null: return
	var rng := RandomNumberGenerator.new()
	rng.seed = seed_val
	var pts := PackedVector2Array()
	var segs: int = 10
	var dir: Vector2 = (p1 - p0).normalized()
	var perp := Vector2(-dir.y, dir.x)
	for i in range(segs + 1):
		var t: float = float(i) / float(segs)
		var base_pt: Vector2 = p0.lerp(p1, t)
		var jitter: float = 0.0 if (i == 0 or i == segs) else rng.randf_range(-44.0, 44.0)
		pts.append(base_pt + perp * jitter)
	var mat := CanvasItemMaterial.new()
	mat.blend_mode = CanvasItemMaterial.BLEND_MODE_ADD
	var outer := Line2D.new()
	outer.points = pts
	outer.width = width * 2.2
	outer.default_color = Color(col.r, col.g, col.b, 0.58)
	outer.antialiased = true
	outer.material = mat
	_vfx_layer.add_child(outer)
	var core := Line2D.new()
	core.points = pts
	core.width = width * 0.65
	core.default_color = Color(1.0, 0.99, 0.95, 1.0)
	core.antialiased = true
	core.material = mat
	_vfx_layer.add_child(core)
	var tw := create_tween().set_parallel(true)
	tw.tween_property(outer, "modulate:a", 0.0, duration)
	tw.tween_property(core, "modulate:a", 0.0, duration * 0.85)
	tw.chain().tween_callback(func():
		if is_instance_valid(outer): outer.queue_free()
		if is_instance_valid(core): core.queue_free()
	)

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

func _play_iai_cutin() -> void:
	if _vfx_layer == null: return
	var frames: Array[Texture2D] = []
	for idx in range(5):
		var t: Texture2D = _load_optional(IAI_DIR + "nagato_iai_pose_%d.png" % idx)
		if t != null: frames.append(t)
	if frames.is_empty(): return
	var shade := ColorRect.new()
	shade.size = DESIGN
	shade.color = Color(0.03, 0.02, 0.06, 0.62)
	shade.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_vfx_layer.add_child(shade)
	var sprite := TextureRect.new()
	sprite.texture = frames[0]
	sprite.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	sprite.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	sprite.mouse_filter = Control.MOUSE_FILTER_IGNORE
	sprite.size = Vector2(1080, 960)
	sprite.position = Vector2(540, 40)
	sprite.modulate.a = 0.0
	_vfx_layer.add_child(sprite)
	_spawn_seal_ring(Vector2(1080, 440), 760.0, Color(1.0, 0.88, 0.72, 0.72), 0.78, 35.0)
	var tw := create_tween()
	tw.tween_property(sprite, "modulate:a", 1.0, 0.09)
	for i in range(1, frames.size()):
		var f_tex: Texture2D = frames[i]
		tw.tween_interval(0.095 if i < 3 else 0.075)
		tw.tween_callback(func():
			if is_instance_valid(sprite): sprite.texture = f_tex
			if i == 2:
				_spawn_slash_arc(Vector2(180, 560), Vector2(1820, 470), Color(1.0, 0.98, 0.94, 1.0), 42.0, 0.42)
				_spawn_slash_arc(Vector2(140, 585), Vector2(1840, 490), Color(1.0, 0.68, 0.82, 0.94), 24.0, 0.48)
				_spawn_sparks(Vector2(420, 540), Color(1.0, 0.92, 0.96, 1.0), 26, 480.0)
				_screen_shake(32.0, 0.48)
				_trigger_flash(Color(1.0, 0.97, 0.95, 0.85), 0.62)
		)
	tw.tween_interval(0.28)
	tw.tween_property(sprite, "modulate:a", 0.0, 0.28)
	tw.parallel().tween_property(shade, "modulate:a", 0.0, 0.30)
	tw.tween_callback(func():
		if is_instance_valid(sprite): sprite.queue_free()
		if is_instance_valid(shade): shade.queue_free()
	)

func _play_story_vfx(effect_name: String) -> void:
	var opp_center := Vector2(1380, 420)
	if _opponent.visible:
		opp_center = _opponent.position + _opponent.size * 0.5
	var center := Vector2(960, 440)
	match effect_name:
		"heavy_shake":
			_screen_shake(26.0, 0.45)
			_trigger_flash(Color(1.0, 0.88, 0.88, 0.35), 0.38)
		"thunder":
			_spawn_lightning_bolt(Vector2(1180, -20), Vector2(980, 540), Color(0.72, 0.84, 1.0), 16.0, 0.44, int(_visual_time * 100.0) + 13)
			_spawn_lightning_bolt(Vector2(1060, 210), Vector2(1320, 490), Color(0.82, 0.88, 1.0), 9.0, 0.36, int(_visual_time * 100.0) + 29)
			_screen_shake(22.0, 0.40)
			_trigger_flash(Color(0.92, 0.95, 1.0, 0.72), 0.50)
		"sakura_salvo":
			_spawn_glow_orb(opp_center, 220.0, Color(1.0, 0.58, 0.72, 0.85), 0.55, 2.3)
			_spawn_glow_orb(opp_center + Vector2(-90, -40), 160.0, Color(1.0, 0.88, 0.42, 0.82), 0.48, 1.9)
			_spawn_sparks(opp_center, Color(1.0, 0.68, 0.82, 0.96), 20, 420.0)
			_screen_shake(24.0, 0.42)
			_trigger_flash(Color(1.0, 0.82, 0.88, 0.55), 0.48)
		"black_flame_blast":
			_spawn_glow_orb(center, 290.0, Color(0.88, 0.12, 0.26, 0.88), 0.62, 2.5)
			_spawn_seal_ring(center, 520.0, Color(0.95, 0.16, 0.30, 0.72), 0.70, -48.0)
			_spawn_sparks(center, Color(1.0, 0.28, 0.36, 0.96), 24, 460.0)
			_screen_shake(30.0, 0.50)
			_trigger_flash(Color(0.55, 0.05, 0.16, 0.72), 0.58)
		"cannon_deflect":
			_spawn_slash_arc(Vector2(820, 320), Vector2(1940, 40), Color(1.0, 0.35, 0.48, 0.96), 54.0, 0.52)
			_spawn_slash_arc(Vector2(820, 320), Vector2(1940, 40), Color(1.0, 0.96, 0.88, 1.0), 22.0, 0.44)
			_spawn_glow_orb(Vector2(855, 315), 210.0, Color(1.0, 0.82, 0.45, 0.92), 0.58, 2.4)
			_spawn_sparks(Vector2(855, 315), Color(1.0, 0.86, 0.52, 0.98), 24, 480.0)
			_screen_shake(34.0, 0.56)
			_trigger_flash(Color(1.0, 0.82, 0.80, 0.78), 0.62)
		"seal_reverse":
			_spawn_seal_ring(Vector2(420, 460), 460.0, Color(0.58, 0.88, 1.0, 0.84), 0.76, 65.0)
			_spawn_seal_ring(Vector2(1500, 460), 460.0, Color(1.0, 0.90, 0.62, 0.84), 0.76, -65.0)
			_spawn_sparks(center, Color(0.75, 0.94, 1.0, 0.96), 22, 420.0)
			_screen_shake(20.0, 0.38)
			_trigger_flash(Color(0.86, 0.96, 1.0, 0.58), 0.50)
		"pact_shatter":
			_spawn_seal_ring(center, 660.0, Color(1.0, 0.92, 0.64, 0.88), 0.82, 48.0)
			_spawn_slash_arc(Vector2(300, 740), Vector2(1580, 160), Color(1.0, 0.94, 0.72, 0.98), 32.0, 0.46)
			_spawn_sparks(center, Color(1.0, 0.86, 0.52, 0.98), 26, 460.0)
			_screen_shake(28.0, 0.48)
			_trigger_flash(Color(1.0, 0.95, 0.80, 0.76), 0.62)
		"iai_shatter":
			_play_iai_cutin()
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
