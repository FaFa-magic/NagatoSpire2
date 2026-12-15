"""Build NagatoSpire2/story/chapter01..05.json from docs/story/chapter01..05_review.txt.

Preserves existing voice_seconds when rebuilding after translation updates.
"""
import json
import re
from pathlib import Path
import soundfile as sf

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs/story"
OUT_DIR = ROOT / "NagatoSpire2/story"
TRANS_DIR = ROOT / "tools/story"
OUT_DIR.mkdir(parents=True, exist_ok=True)

ART = "res://NagatoSpire2/images/story/"
PORTRAIT_DEFAULT = "res://NagatoSpire2/images/ui/battle_rewards/changmen_painting.png"
PORTRAIT_UNRIGGED = ART + "chapter02/nagato_unrigged.png"
PORTRAIT_OATH = "res://NagatoSpire2/images/ui/battle_rewards/changmen_h_painting.png"

COMMON_FACES = {
    "gentle": ART + "face_gentle.png",
    "closed": ART + "face_closed.png",
    "worried": ART + "face_worried.png",
    "surprised": ART + "face_surprised.png",
    "shy": ART + "face_shy.png",
    "smile": ART + "face_smile.png",
    "angry": ART + "face_angry.png",
    "corrupted": ART + "face_corrupted.png",
    "sobbing": ART + "face_sobbing.png",
    "kamui_angry": ART + "face_kamui_angry.png",
}

OATH_FACES = {
    "shy": ART + "chapter05/oath_face_shy.png",
    "smile": ART + "chapter05/oath_face_smile.png",
    "oath_joy": ART + "chapter05/oath_face_oath_joy.png",
    "surprised": ART + "chapter05/oath_face_surprised.png",
    "gentle": ART + "chapter05/oath_face_smile.png",
}

PROFILES = {
    "default": {
        "body": PORTRAIT_DEFAULT,
        "size": [1799, 1184],
        "face_position": [854, 428],
        "face_size": [100, 99],
        "origin": [258, 42],
        "battle_origin": [120, 46],
        "scale": 0.78,
        "faces": COMMON_FACES,
    },
    "unrigged": {
        "body": PORTRAIT_UNRIGGED,
        "size": [1025, 1184],
        "face_position": [447, 174],
        "face_size": [138, 137],
        "origin": [529, 26],
        "battle_origin": [400, 26],
        "scale": 0.84,
        "faces": COMMON_FACES,
    },
    "oath": {
        "body": PORTRAIT_OATH,
        "size": [1800, 1211],
        "face_position": [818, 650],
        "face_size": [140, 110],
        "origin": [186, -142],
        "battle_origin": [186, -142],
        "scale": 0.86,
        "faces": OATH_FACES,
    },
}

PROPS_CATALOGUE = {
    "BigShipsBigGuns": {"texture": ART + "props/big_ships_big_guns.png"},
    "LongevityCharm": {"texture": ART + "props/longevity_charm.png"},
    "FleetRegister": {"texture": ART + "props/fleet_register.png"},
    "WhiteBox": {"texture": ART + "props/white_box.png"},
    "WhisperingEarring": {"texture": ART + "props/whispering_earring.png"},
    "ShatteredEarring": {"texture": ART + "props/shattered_earring.png"},
    "OfudaSeal": {"texture": ART + "props/ofuda_seal.png"},
    "TideReverse": {"texture": ART + "props/tide_reverse.png"},
    "Iai": {"texture": ART + "props/iai_blade.png"},
}

# Authentic Kuno Misaki / Nagato LoRA tone captions + reference routing
VOICE_STYLES = {
    "dignified": (
        "dignified",
        "幼さのある澄んだ少女の声。古風で威厳ある重桜の旗艦として、落ち着いて堂々と話す。",
    ),
    "battle": (
        "battle",
        "幼さのある澄んだ少女の声。戦場の旗艦として凛と力強く命じる。鋭く明瞭に。",
    ),
    "furious_shout": (
        "battle",
        "幼さのある澄んだ少女の声。抑えきれない感情が溢れ、切迫して力強く叫ぶ。",
    ),
    "shy": (
        "default",
        "幼さのある澄んだ少女の声。古風な威厳を保とうとしながらも照れて少し声色が柔らかくなる。自然で可愛らしく。",
    ),
    "flustered": (
        "default",
        "幼さのある澄んだ少女の声。不意を突かれて慌て、少し顔を赤らめながら強がって言い返す。短く自然に。",
    ),
    "surprised": (
        "default",
        "幼さのある澄んだ少女の声。予想外の事態に短く息を呑んで驚き、胸を高鳴らせる。",
    ),
    "gentle": (
        "default",
        "幼さのある澄んだ少女の声。肩の力を抜き、信頼する指揮官へ穏やかで温かく語りかける。",
    ),
    "uneasy": (
        "default",
        "幼さのある澄んだ少女の声。胸の奥の動揺や不安をこらえながら、少し小さく控えめに話す。",
    ),
    "cold_pride": (
        "dignified",
        "幼さのある澄んだ少女の声。意地を張って少し硬く冷ややかな口調で突き放すように話す。",
    ),
    "whisper": (
        "default",
        "幼さのある澄んだ少女の声。静かに寄り添い、心の奥の本音をそっと優しくささやく。",
    ),
    "corrupted": (
        "corrupted",
        "幼さのある澄んだ少女の声。静かで冷たく、暗い覚悟と微かな痛みを秘めた落ち着いた声。",
    ),
    "sobbing": (
        "vulnerable",
        "幼さのある澄んだ少女の声。強がりが崩れ、涙をこらえきれず声を震わせながら切なく泣きじゃくる。",
    ),
    "oath_joy": (
        "default",
        "幼さのある澄んだ少女の声。満ち足りた幸福と深い愛情を込め、穏やかに微笑みながら凛として語りかける。",
    ),
}

# Kanji -> kana substitutions used ONLY for TTS synthesis (voice_text), never altering displayed jpn subtitles!
TTS_READINGS = [
    ("重桜連合艦隊旗艦", "じゅうおうれんごうかんたいきかん"),
    ("重桜連合艦隊", "じゅうおうれんごうかんたい"),
    ("連合艦隊旗艦", "れんごうかんたいきかん"),
    ("連合艦隊", "れんごうかんたい"),
    ("重桜戦艦", "じゅうおうせんかん"),
    ("重桜最強", "じゅうおうさいきょう"),
    ("重桜", "じゅうおう"),
    ("陸奥", "むつ"),
    ("大和", "やまと"),
    ("長門", "ながと"),
    ("神子", "みこ"),
    ("御守", "おまもり"),
    ("紙垂", "しで"),
    ("焙じ茶", "ほうじちゃ"),
    ("魑魅魍魎", "ちみもうりょう"),
    ("無礼者", "ぶれいもの"),
    ("不届き者", "ふとどきもの"),
    ("執務室", "しつむしつ"),
    ("艤装", "ぎそう"),
    ("艦隊名簿", "かんたいめいぼ"),
    ("演習名簿", "えんしゅうめいぼ"),
    ("名簿の頁", "めいぼのページ"),
    ("祝詞", "のりと"),
    ("勅命", "ちょくめい"),
    ("臨界斉射", "りんかいせいしゃ"),
    ("烈火斉射", "れっかせいしゃ"),
    ("斉射", "せいしゃ"),
    ("徹甲弾", "てっこうだん"),
    ("連装主砲", "れんそうしゅほう"),
    ("全砲門", "ぜんほうもん"),
    ("万死に値する", "ばんしにあたいする"),
    ("妖め", "あやかしめ"),
    ("妖や魔", "あやかしやま"),
    ("妖が", "あやかしが"),
    ("お主", "おぬし"),
    ("余は", "よは"),
    ("余の", "よの"),
    ("余が", "よが"),
    ("余を", "よを"),
    ("余に", "よに"),
    ("余も", "よも"),
    ("余と", "よと"),
    ("余だ", "よだ"),
    ("余、", "よ、"),
    ("余一人", "よひとり"),
    ("よ、余が", "よ、よが"),
    ("鏡面海域", "きょうめんかいいき"),
    ("大艦巨砲", "たいかんきょほう"),
    ("留め具", "とめぐ"),
    ("甲冑", "かっちゅう"),
    ("毒見", "どくみ"),
    ("緋桜", "ひざくら"),
    ("寝ずの番", "ねずのばん"),
    ("傀儡", "かいらい"),
    ("邪な囁き", "よこしまなささやき"),
    ("異変", "いへん"),
    ("別状", "べつじょう"),
    ("余自身", "よじしん"),
    ("神木", "しんぼく"),
    ("戯言", "ざれごと"),
    ("掠り傷", "かすりきず"),
    ("醜態", "しゅうたい"),
    ("厄災", "やくさい"),
    ("何処", "どこ"),
    ("戟", "ほこ"),
    # Ch 4 & Ch 5 audited readings
    ("躊躇い", "ためらい"),
    ("神威", "しんい"),
    ("石廊", "せきろう"),
    ("外廊", "がいろう"),
    ("瞑想", "めいそう"),
    ("強敵四体", "きょうてきよんたい"),
    ("一手目", "いってめ"),
    ("札の順", "ふだのじゅん"),
    ("札の整理", "ふだのせいり"),
    ("札を仕込んで", "ふだをしこんで"),
    ("刻一刻", "こくいっこく"),
    ("黒炎", "こくえん"),
    ("脇腹", "わきばら"),
    ("些細", "ささい"),
    ("祭司", "さいし"),
    ("爆ぜている", "はぜている"),
    ("焼け爛れた", "やけただれた"),
    ("退け", "どけ"),
    ("掃討", "そうとう"),
    ("庇って", "かばって"),
    ("纏い", "まとい"),
    ("生身", "なまみ"),
    ("惨め", "みじめ"),
    ("譲った", "ゆずった"),
    ("母港", "ぼこう"),
    ("万人", "ばんにん"),
    ("畏れさせ", "おそれさせ"),
    ("留めて", "とどめて"),
    ("帰還の航路", "きかんのこうろ"),
    ("大馬鹿者", "おおばかもの"),
    ("馬鹿者", "ばかもの"),
    ("逸れろ", "それろ"),
    ("逸らせなかったら", "そらせなかったら"),
    ("砲身", "ほうしん"),
    ("砲口", "ほうこう"),
    ("霊力回路", "れいりょくかいろ"),
    ("違約", "いやく"),
    ("呑み込む", "のみこむ"),
    ("卑劣", "ひれつ"),
    ("邪霊", "じゃれい"),
    ("汚させる", "けがさせる"),
    ("深淵", "しんえん"),
    ("失せろ", "うせろ"),
    ("澄み渡る一閃", "すみわたるいっせん"),
    ("偽りの契り", "いつわりのちぎり"),
    ("居合", "いあい"),
    ("情けなくて", "なさけなくて"),
    ("意地っ張り", "いじっぱり"),
    ("白無垢", "しろむく"),
    ("敵わぬ", "かなわぬ"),
    ("万の敵", "まんのてき"),
    ("鼓動", "こどう"),
    ("加護", "かご"),
    ("末永く", "すえながく"),
    ("伴侶", "はんりょ"),
    ("隙を見て", "すきをみて"),
    ("跡形なく", "あとかたなく"),
    ("検めて", "あらためて"),
    ("火傷せぬ", "やけどせぬ"),
    ("攻守", "こうしゅ"),
    ("出航", "しゅっこう"),
    ("戦の果て", "いくさのはて"),
    ("石殿", "せきでん"),
    ("神殿", "しんでん"),
    ("耳飾り", "みみかざり"),
]


def clean_display(text: str) -> str:
    return text.replace("**", "").strip()


def make_voice_text(jpn: str) -> str:
    text = clean_display(jpn)
    text = re.sub(r"^（[^）]+）\s*", "", text)
    text = text.replace("余計", "__YOKEI__").replace("余韻", "__YOIN__").replace("余力", "__YORYOKU__")
    for src, dst in TTS_READINGS:
        text = text.replace(src, dst)
    text = text.replace("__YOKEI__", "よけい").replace("__YOIN__", "よいん").replace("__YORYOKU__", "よりょく")
    text = re.sub(r"^―+", "", text)
    text = re.sub(r"([。、！？])―+", r"\1", text)
    text = re.sub(r"っ―+([！？])", r"っ\1", text)
    text = re.sub(r"―+([！？])", r"っ\1", text)
    text = re.sub(r"―+", "、", text)
    text = re.sub(r"、+", "、", text)
    return text.strip()


CHAPTER_SPECS = {
    "chapter01": {
        "title": {
            "zhs": "第一章 · 神木之外，无海之塔",
            "jpn": "第一章・神木の外、海なき塔",
            "eng": "Chapter 1 · Beyond the Sacred Tree, Tower Without a Sea",
        },
        "scenes": {
            "port_sakura_dusk": {"background": ART + "chapter01/port_dusk.jpg", "profile": "default", "lighten": False, "cg": False},
            "spire_rift": {"background": ART + "chapter01/cg_rift.jpg", "profile": "default", "lighten": False, "cg": True},
            "spire_base": {"background": ART + "chapter01/spire_corridor.jpg", "profile": "default", "lighten": False, "cg": False},
            "spire_corridor_battle": {"background": ART + "chapter01/spire_corridor.jpg", "profile": "default", "layout": "battle", "lighten": False, "cg": False},
            "spire_map_altar": {"background": ART + "chapter01/spire_altar.jpg", "profile": "default", "lighten": False, "cg": False},
        },
        "line_overrides": {
            "ch01_005": {"props": ["WhiteBox"]},
            "ch01_006": {"props": []},
            "ch01_008": {"effect": "rift_tear"},
            "ch01_010": {"effect": "flash"},
            "ch01_013": {"effect": "dark", "portrait": False},
            "ch01_014": {"portrait": False},
            "ch01_022": {"props": ["BigShipsBigGuns"]},
            "ch01_023": {"props": ["BigShipsBigGuns"]},
            "ch01_025": {"props": [], "effect": "shake"},
            "ch01_038": {"props": ["BigShipsBigGuns"]},
            "ch01_039": {"props": ["BigShipsBigGuns"], "effect": "sakura_salvo"},
            "ch01_040": {"effect": "heavy_shake", "props": []},
            "ch01_073": {"props": ["WhiteBox"]},
            "ch01_074": {"props": []},
            "ch01_083": {"effect": "dark", "portrait": False},
        },
    },
    "chapter02": {
        "title": {
            "zhs": "第二章 · 卸甲之时，营火微温",
            "jpn": "第二章・甲冑を解き、焚き火の温もり",
            "eng": "Chapter 2 · Unarmored by the Warm Campfire",
        },
        "scenes": {
            "spire_shrine_camp_armored": {"background": ART + "chapter02/shrine_camp.jpg", "profile": "default", "fire_glow": True, "cg": False},
            "spire_shrine_camp": {"background": ART + "chapter02/shrine_camp.jpg", "profile": "unrigged", "fire_glow": True, "cg": False},
            "cg_dango": {"background": ART + "chapter02/cg_dango.jpg", "profile": "unrigged", "fire_glow": True, "cg": True},
            "sakura_flashback": {"background": ART + "chapter02/sakura_flashback.jpg", "profile": "unrigged", "cg": True},
            "spire_shrine_camp_night": {"background": ART + "chapter02/shrine_camp_night.jpg", "profile": "unrigged", "fire_glow": True, "darken": False, "cg": False},
            "spire_shrine_camp_morning": {"background": ART + "chapter02/shrine_camp.jpg", "profile": "default", "fire_glow": False, "cg": False},
        },
        "line_overrides": {
            **{f"ch02_{n:03}": {"scene": "spire_shrine_camp_armored"} for n in range(1, 14)},
            "ch02_014": {"scene": "spire_shrine_camp", "effect": "flash"},
            **{f"ch02_{n:03}": {"scene": "cg_dango"} for n in range(29, 35)},
            "ch02_030": {"scene": "cg_dango", "effect": "shake"},
            "ch02_035": {"scene": "spire_shrine_camp"},
            **{f"ch02_{n:03}": {"scene": "sakura_flashback"} for n in range(38, 42)},
            "ch02_042": {"scene": "spire_shrine_camp"},
            "ch02_049": {"props": ["LongevityCharm"]},
            "ch02_050": {"props": ["LongevityCharm"]},
            "ch02_051": {"props": ["LongevityCharm"]},
            "ch02_053": {"props": ["FleetRegister"]},
            "ch02_054": {"props": ["FleetRegister"]},
            "ch02_057": {"props": ["FleetRegister"]},
            "ch02_060": {"props": ["FleetRegister"], "effect": "flash"},
            "ch02_064": {"props": ["FleetRegister", "LongevityCharm"]},
            "ch02_066": {"props": []},
            "ch02_071": {"props": ["WhiteBox"], "portrait": False},
            "ch02_072": {"props": ["WhiteBox"], "portrait": False},
            "ch02_073": {"props": ["WhiteBox"], "portrait": False},
            "ch02_074": {"props": [], "portrait": False},
            **{f"ch02_{n:03}": {"scene": "spire_shrine_camp_morning"} for n in range(86, 103)},
            "ch02_100": {"scene": "spire_shrine_camp_morning", "portrait": False, "effect": "dark"},
            "ch02_101": {"scene": "spire_shrine_camp_morning", "portrait": False},
        },
    },
    "chapter03": {
        "title": {
            "zhs": "第三章 · 裂痕与低语的契约",
            "jpn": "第三章・亀裂と囁きの契約",
            "eng": "Chapter 3 · Cracks and the Whispering Pact",
        },
        "scenes": {
            "spire_act2_elite_battle": {"background": ART + "chapter03/act2_bridge.jpg", "profile": "default", "layout": "battle", "cg": False},
            "spire_act2_elite_clash": {"background": ART + "chapter03/act2_elite_clash.jpg", "profile": "default", "layout": "battle", "cg": False},
            "spire_act2_camp": {"background": ART + "chapter03/act2_camp.jpg", "profile": "default", "fire_glow": True, "cg": False},
            "spire_act2_camp_midnight": {"background": ART + "chapter03/act2_camp_midnight.jpg", "profile": "default", "fire_glow": False, "cg": False},
            "vakuu_shadow_alcove": {"background": ART + "chapter03/vakuu_chamber.jpg", "profile": "default", "cg": False},
            "cg_pact_awakening": {"background": ART + "chapter03/cg_pact_awakening.jpg", "profile": "default", "cg": True},
        },
        "line_overrides": {
            "ch03_002": {"scene": "spire_act2_elite_clash"},
            "ch03_006": {"effect": "crimson_slash"},
            "ch03_013": {"effect": "crimson_slash"},
            "ch03_017": {"effect": "heavy_shake"},
            "ch03_018": {"props": ["WhiteBox"], "portrait": False},
            "ch03_019": {"props": [], "effect": "shake"},
            "ch03_022": {"effect": "sakura_salvo", "props": ["BigShipsBigGuns"]},
            "ch03_023": {"effect": "heavy_shake", "props": []},
            "ch03_027": {"props": ["WhiteBox"]},
            "ch03_028": {"props": []},
            "ch03_048": {"props": ["WhiteBox"]},
            "ch03_049": {"props": []},
            "ch03_053": {"effect": "dark", "portrait": False},
            "ch03_054": {"portrait": False},
            "ch03_055": {"portrait": False},
            "ch03_056": {"portrait": False},
            "ch03_059": {"portrait": False},
            "ch03_060": {"portrait": False},
            "ch03_063": {"portrait": False},
            "ch03_065": {"portrait": False},
            "ch03_066": {"portrait": False, "props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch03_067": {"portrait": False, "props": ["WhisperingEarring"]},
            "ch03_069": {"portrait": False, "props": ["WhisperingEarring"]},
            "ch03_070": {"portrait": False, "props": ["WhisperingEarring"]},
            "ch03_080": {"effect": "dark_pact", "props": ["WhisperingEarring"]},
            "ch03_081": {"effect": "heavy_shake", "props": ["WhisperingEarring"]},
            "ch03_085": {"effect": "dark_pact", "props": ["WhisperingEarring"]},
            **{f"ch03_{n:03}": {"scene": "cg_pact_awakening", "props": []} for n in range(86, 94)},
            "ch03_086": {"scene": "cg_pact_awakening", "effect": "dark_pact", "props": []},
            "ch03_091": {"scene": "cg_pact_awakening", "effect": "flash", "props": []},
            "ch03_094": {"scene": "vakuu_shadow_alcove", "portrait": False, "effect": "dark"},
            "ch03_096": {"props": ["WhisperingEarring"], "expression": "corrupted"},
            "ch03_097": {"props": []},
            "ch03_102": {"expression": "corrupted"},
            "ch03_103": {"props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch03_104": {"props": ["WhisperingEarring"], "portrait": False},
            "ch03_105": {"props": [], "portrait": False, "effect": "dark"},
        },
    },
    "chapter04": {
        "title": {
            "zhs": "第四章 · 墨染神威，失控的雷雨",
            "jpn": "第四章・墨染めの神威、暴走の雷雨",
            "eng": "Chapter 4 · Ink-Stained Kamui, Storm Unbound",
        },
        "scenes": {
            "spire_act3_corridor_battle": {"background": ART + "chapter04/act3_corridor.jpg", "profile": "default", "layout": "battle", "weather": "none", "cg": False},
            "spire_act3_hallway": {"background": ART + "chapter04/act3_hallway.jpg", "profile": "default", "weather": "none", "cg": False},
            "spire_act3_shrine_ruin": {"background": ART + "chapter04/act3_shrine_ruin.jpg", "profile": "default", "weather": "none", "cg": False},
            "scarred_sakura_storm": {"background": ART + "chapter04/scarred_sakura_storm.jpg", "profile": "default", "weather": "storm", "cg": False},
            "scarred_sakura_storm_duel": {"background": ART + "chapter04/scarred_sakura_storm.jpg", "profile": "default", "weather": "storm_flames", "cg": False},
            "cg_kamui_storm_awakening": {"background": ART + "chapter04/cg_kamui_storm_awakening.jpg", "profile": "default", "weather": "storm_flames", "cg": True},
            "cg_black_cannon_lock": {"background": ART + "chapter04/cg_black_cannon_lock.jpg", "profile": "default", "weather": "storm_flames", "cg": True},
        },
        "line_overrides": {
            # Act 1: Cold black-flame sweep
            "ch04_001": {"portrait": False},
            "ch04_008": {"props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch04_010": {"effect": "black_flame_blast", "props": []},
            "ch04_011": {"effect": "black_flame_blast", "expression": "kamui_angry"},
            "ch04_014": {"effect": "heavy_shake"},
            # Act 2: Deliberate test & uncovering Whispering Earring + Fleet Register Trump Card
            "ch04_039": {"props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch04_041": {"effect": "black_flame_blast", "expression": "kamui_angry", "props": []},
            "ch04_042": {"effect": "heavy_shake"},
            "ch04_052": {"props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch04_054": {"props": ["WhisperingEarring"]},
            "ch04_056": {"props": []},
            "ch04_066": {"portrait": False},
            "ch04_067": {"portrait": False},
            "ch04_068": {"portrait": False},
            "ch04_069": {"portrait": False, "props": ["OfudaSeal", "TideReverse"]},
            "ch04_070": {"portrait": False, "props": ["OfudaSeal", "TideReverse"]},
            "ch04_071": {"portrait": False, "props": []},
            "ch04_072": {"portrait": False},
            "ch04_073": {"portrait": False, "effect": "flash", "props": ["FleetRegister", "LongevityCharm"]},
            "ch04_074": {"portrait": False, "props": ["FleetRegister", "LongevityCharm"]},
            "ch04_075": {"portrait": False, "props": ["FleetRegister", "LongevityCharm"]},
            "ch04_076": {"portrait": False, "props": ["FleetRegister", "LongevityCharm"]},
            "ch04_077": {"portrait": False, "props": ["FleetRegister"]},
            "ch04_078": {"portrait": False, "props": []},
            "ch04_079": {"portrait": False, "props": ["WhiteBox"]},
            "ch04_080": {"portrait": False, "props": []},
            # Act 3: Entering the Scarred Sacred Sakura Storm
            "ch04_083": {"portrait": False, "effect": "dark"},
            "ch04_084": {"portrait": False},
            "ch04_085": {"portrait": False, "effect": "thunder"},
            "ch04_086": {"portrait": False},
            "ch04_087": {"portrait": False},
            "ch04_090": {"props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch04_091": {"weather": "storm_flames", "props": [], "effect": "black_flame_blast"},
            "ch04_102": {"effect": "thunder"},
            # Act 4: Tears & Furious Shout -> Kamui Storm Awakening CG -> Black Cannon Lock CG
            "ch04_111": {"props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch04_114": {"props": [], "effect": "heavy_shake"},
            "ch04_115": {"effect": "heavy_shake", "expression": "kamui_angry"},
            "ch04_118": {"expression": "kamui_angry"},
            "ch04_119": {"expression": "kamui_angry"},
            "ch04_121": {"effect": "thunder", "expression": "kamui_angry"},
            "ch04_124": {"expression": "kamui_angry", "props": ["WhiteBox"]},
            "ch04_125": {"expression": "kamui_angry", "props": []},
            "ch04_127": {"effect": "black_flame_blast"},
            "ch04_128": {"effect": "heavy_shake"},
            # Cut to Centerpiece CG #1: Kamui Crimson-Eye Storm Awakening! (ch04_129..137)
            **{f"ch04_{n:03}": {"scene": "cg_kamui_storm_awakening"} for n in range(129, 138)},
            "ch04_129": {"scene": "cg_kamui_storm_awakening", "effect": "black_flame_blast"},
            "ch04_131": {"scene": "cg_kamui_storm_awakening", "effect": "thunder"},
            "ch04_135": {"scene": "cg_kamui_storm_awakening", "effect": "dark_pact"},
            # Return briefly for Nagato struggling & Commander revealing 4 control cards
            "ch04_138": {"scene": "scarred_sakura_storm_duel", "expression": "kamui_angry"},
            "ch04_139": {"effect": "heavy_shake", "expression": "kamui_angry"},
            "ch04_142": {"effect": "thunder"},
            "ch04_145": {"props": ["OfudaSeal", "TideReverse"]},
            "ch04_146": {"props": ["FleetRegister"]},
            "ch04_147": {"props": []},
            "ch04_149": {"voice_reference": "vulnerable", "expression": "kamui_angry"},
            # Cut to Centerpiece CG #2: Black Cannon Singularity Lock-On vs Commander's Seal Cards! (ch04_152..175)
            **{f"ch04_{n:03}": {"scene": "cg_black_cannon_lock"} for n in range(152, 176)},
            "ch04_152": {"scene": "cg_black_cannon_lock", "effect": "black_flame_blast"},
            "ch04_155": {"scene": "cg_black_cannon_lock", "props": ["OfudaSeal"], "effect": "seal_reverse"},
            "ch04_156": {"scene": "cg_black_cannon_lock", "props": [], "effect": "seal_reverse"},
            "ch04_164": {"scene": "cg_black_cannon_lock", "effect": "heavy_shake"},
            "ch04_169": {"scene": "cg_black_cannon_lock", "effect": "black_flame_blast"},
            "ch04_175": {"scene": "cg_black_cannon_lock", "effect": "thunder"},
            "ch04_176": {"scene": "cg_black_cannon_lock", "portrait": False},
        },
    },
    "chapter05": {
        "title": {
            "zhs": "第五章 · 破契之局，白樱誓约",
            "jpn": "第五章・破契の局、白桜の誓い",
            "eng": "Chapter 5 · Shattered Pact, White Sakura Oath",
        },
        "scenes": {
            "scarred_sakura_storm_duel": {"background": ART + "chapter04/scarred_sakura_storm.jpg", "profile": "default", "weather": "storm_flames", "cg": False},
            "cg_black_cannon_open": {"background": ART + "chapter04/cg_black_cannon_lock.jpg", "profile": "default", "weather": "storm_flames", "cg": True},
            "cg_cannon_deflect": {"background": ART + "chapter05/cg_cannon_deflect.jpg", "profile": "default", "weather": "storm_flames", "cg": True},
            "scarred_sakura_vakuu_trial": {"background": ART + "chapter05/vakuu_trial_smug.jpg", "profile": "default", "weather": "storm", "cg": False},
            "vakuu_trial_angry": {"background": ART + "chapter05/vakuu_trial_angry.jpg", "profile": "default", "weather": "storm", "cg": False},
            "cg_iai_shatter": {"background": ART + "chapter05/cg_iai_shatter.jpg", "profile": "default", "weather": "light_rain", "cg": True},
            "scarred_sakura_aftermath": {"background": ART + "chapter05/scarred_sakura_rain.jpg", "profile": "unrigged", "weather": "light_rain", "cg": False},
            "scarred_sakura_dawn": {"background": ART + "chapter05/scarred_sakura_dawn.jpg", "profile": "unrigged", "weather": "none", "cg": False},
            "oath_ceremony_sakura_pre": {"background": ART + "chapter05/sakura_oath_bloom.jpg", "profile": "unrigged", "weather": "none", "cg": False},
            "oath_ceremony_sakura": {"background": ART + "chapter05/sakura_oath_bloom.jpg", "profile": "oath", "weather": "none", "cg": False},
            "dawn_departure": {"background": ART + "chapter05/sakura_oath_bloom.jpg", "profile": "default", "weather": "none", "cg": False},
            "cg_oath_epilogue": {"background": ART + "chapter05/cg_oath_epilogue.jpg", "profile": "default", "weather": "none", "cg": True},
        },
        "line_overrides": {
            # Act 1: Point-blank muzzle standoff -> Deflected Cannon CG -> Seal & Tide Reverse!
            **{f"ch05_{n:03}": {"scene": "cg_black_cannon_open"} for n in range(1, 8)},
            "ch05_001": {"scene": "cg_black_cannon_open", "effect": "black_flame_blast"},
            "ch05_005": {"scene": "cg_black_cannon_open", "effect": "thunder"},
            # Centerpiece CG #3: Deflected Black-Flame Beam (ch05_008..016)
            **{f"ch05_{n:03}": {"scene": "cg_cannon_deflect"} for n in range(8, 17)},
            "ch05_008": {"scene": "cg_cannon_deflect", "effect": "cannon_deflect"},
            "ch05_009": {"scene": "cg_cannon_deflect", "effect": "flash"},
            "ch05_012": {"scene": "cg_cannon_deflect", "effect": "cannon_deflect"},
            # Back to storm duel for Seal + Tide Reverse!
            "ch05_017": {"scene": "scarred_sakura_storm_duel"},
            "ch05_020": {"props": ["OfudaSeal", "TideReverse"], "effect": "seal_reverse"},
            "ch05_022": {"props": [], "effect": "seal_reverse"},
            "ch05_023": {"effect": "heavy_shake", "props": ["WhisperingEarring"]},
            "ch05_024": {"props": []},
            "ch05_026": {"effect": "dark", "portrait": False},
            "ch05_027": {"portrait": False},
            # Act 2: Vakuu Courtroom Battle of Wits!
            "ch05_031": {"effect": "dark_pact", "portrait": False},
            "ch05_034": {"effect": "heavy_shake"},
            "ch05_041": {"props": ["FleetRegister", "LongevityCharm"], "effect": "pact_shatter"},
            "ch05_042": {"props": ["FleetRegister", "LongevityCharm"]},
            "ch05_046": {"effect": "thunder"},
            "ch05_047": {"effect": "pact_shatter", "props": ["LongevityCharm", "FleetRegister"]},
            # Switch to Furious Splitting-Face Vakuu! (ch05_049..070)
            **{f"ch05_{n:03}": {"scene": "vakuu_trial_angry"} for n in range(49, 71)},
            "ch05_049": {"scene": "vakuu_trial_angry", "effect": "heavy_shake", "portrait": False},
            "ch05_050": {"scene": "vakuu_trial_angry", "props": ["FleetRegister"]},
            "ch05_051": {"scene": "vakuu_trial_angry", "props": []},
            "ch05_056": {"scene": "vakuu_trial_angry", "effect": "pact_shatter"},
            "ch05_057": {"scene": "vakuu_trial_angry", "effect": "heavy_shake"},
            "ch05_059": {"scene": "vakuu_trial_angry", "props": ["WhisperingEarring"], "effect": "dark_pact"},
            "ch05_065": {"scene": "vakuu_trial_angry", "props": []},
            "ch05_068": {"scene": "vakuu_trial_angry", "effect": "flash"},
            # Centerpiece CG #4 + LIVE 5-FRAME IAI CUT-IN! (ch05_071..081)
            **{f"ch05_{n:03}": {"scene": "cg_iai_shatter"} for n in range(71, 82)},
            "ch05_071": {"scene": "cg_iai_shatter", "effect": "flash"},
            "ch05_073": {"scene": "cg_iai_shatter", "effect": "iai_shatter", "props": []},
            "ch05_074": {"scene": "cg_iai_shatter", "effect": "flash"},
            "ch05_075": {"scene": "cg_iai_shatter", "effect": "heavy_shake"},
            "ch05_076": {"scene": "cg_iai_shatter", "props": ["ShatteredEarring"]},
            "ch05_077": {"scene": "cg_iai_shatter", "props": [], "effect": "pact_shatter"},
            "ch05_079": {"scene": "cg_iai_shatter", "effect": "flash"},
            # Act 3: Rain Breakdown, Shouting & Heartfelt Crying Embrace (Unrigged + Sobbing face!)
            "ch05_082": {"scene": "scarred_sakura_aftermath", "expression": "worried"},
            "ch05_087": {"expression": "sobbing", "effect": "shake"},
            "ch05_088": {"expression": "sobbing"},
            "ch05_091": {"expression": "sobbing"},
            "ch05_092": {"expression": "sobbing"},
            "ch05_093": {"expression": "sobbing"},
            "ch05_094": {"expression": "sobbing"},
            "ch05_105": {"expression": "sobbing"},
            "ch05_110": {"expression": "sobbing"},
            # Act 4: Dawn Breaks & Ivory White Velvet Ringbox Reveal!
            "ch05_119": {"oath_stage": "ringbox_closed"},
            "ch05_122": {"oath_stage": "ringbox_open", "effect": "flash"},
            "ch05_134": {"expression": "sobbing"},
            "ch05_135": {"expression": "shy"},
            "ch05_136": {"expression": "smile"},
            "ch05_140": {"expression": "smile", "oath_stage": "clear_ringbox"},
            # Act 5: Miracle White-Sakura Bloom & Interactive Oath Ceremony!
            "ch05_141": {"scene": "oath_ceremony_sakura_pre", "oath_stage": "sakura_miracle", "effect": "flash", "portrait": False},
            "ch05_142": {"scene": "oath_ceremony_sakura_pre", "portrait": False},
            "ch05_143": {"scene": "oath_ceremony_sakura_pre", "effect": "flash", "portrait": False},
            "ch05_144": {"scene": "oath_ceremony_sakura_pre", "oath_stage": "sakura_petals", "portrait": False},
            "ch05_145": {"scene": "oath_ceremony_sakura_pre", "portrait": False},
            # Reveal Official Azur Lane Oath Skin:「【誓约】御狐的白装束」! (ch05_146..172)
            "ch05_146": {"scene": "oath_ceremony_sakura", "effect": "flash", "expression": "normal"},
            "ch05_148": {"expression": "surprised"},
            "ch05_150": {"expression": "shy"},
            "ch05_155": {"expression": "shy"},
            "ch05_157": {"expression": "smile"},
            # INTERACTIVE DRAG-THE-RING RITUAL ON CH05_160!
            "ch05_160": {"oath_stage": "ring_wear_interactive", "portrait": False},
            "ch05_161": {"effect": "flash", "expression": "oath_joy"},
            "ch05_164": {"expression": "oath_joy"},
            "ch05_166": {"expression": "oath_joy"},
            "ch05_167": {"expression": "oath_joy"},
            "ch05_169": {"expression": "shy"},
            "ch05_171": {"expression": "smile"},
            # Epilogue: Stepping into Dawn Sea Light -> Official Azur Lane Nagato Dawn Departure CG!
            "ch05_173": {"scene": "dawn_departure", "oath_stage": "oath_end", "portrait": False},
            **{f"ch05_{n:03}": {"scene": "cg_oath_epilogue"} for n in range(181, 191)},
            "ch05_181": {"scene": "cg_oath_epilogue", "effect": "flash"},
            "ch05_190": {"scene": "cg_oath_epilogue", "portrait": False},
        },
    },
}

SPEAKER_MAP = {
    "旁白": "narrator",
    "长门": "nagato",
    "指挥官": "commander",
    "瓦库": "vakuu",
}


def parse_review(chapter_id: str):
    review_path = DOCS / f"{chapter_id}_review.txt"
    raw_lines = review_path.read_text(encoding="utf-8").splitlines()
    spec = CHAPTER_SPECS[chapter_id]

    trans_path = TRANS_DIR / f"{chapter_id}_translations.json"
    translations = json.loads(trans_path.read_text(encoding="utf-8")) if trans_path.exists() else {}

    out_path = OUT_DIR / f"{chapter_id}.json"
    prev_map = {}
    if out_path.exists():
        prev_data = json.loads(out_path.read_text(encoding="utf-8"))
        prev_map = {item["id"]: item for item in prev_data.get("lines", [])}

    entries = []
    i = 0
    while i < len(raw_lines):
        line = raw_lines[i]
        m = re.match(r"^\[(ch\d{2}_\d{3})\]\s+(\S+)\s+·\s+([a-zA-Z0-9_]+)(?:（([^）]+)）)?\s*$", line)
        if not m:
            i += 1
            continue
        lid, sp_zh, scene_key, meta_str = m.group(1), m.group(2), m.group(3), m.group(4) or ""
        speaker = SPEAKER_MAP[sp_zh]
        meta = {}
        for part in meta_str.split("｜"):
            part = part.strip()
            if "：" in part:
                k, v = part.split("：", 1)
                meta[k.strip()] = v.strip()

        i += 1
        zh_text = clean_display(raw_lines[i]) if i < len(raw_lines) else ""
        i += 1
        jpn_text = ""
        choices = []
        while i < len(raw_lines) and raw_lines[i].strip() != "" and not raw_lines[i].startswith("[") and not raw_lines[i].startswith("="):
            cur = raw_lines[i]
            if cur.startswith("日语："):
                jpn_text = clean_display(cur[3:])
            elif cur.lstrip().startswith("回应"):
                cm = re.match(r"^\s*回应\s*\d+：(.+)$", cur)
                if cm:
                    choices.append({"zhs": clean_display(cm.group(1))})
            elif not cur.startswith("（长门时间线"):
                # Append continuation line if any
                zh_text += "\n" + clean_display(cur)
            else:
                zh_text += "\n" + clean_display(cur)
            i += 1

        tr_entry = translations.get("lines", {}).get(lid, {})
        text_obj = {
            "zhs": zh_text,
            "jpn": jpn_text or clean_display(tr_entry.get("jpn", zh_text)),
            "eng": clean_display(tr_entry.get("eng", zh_text)),
        }
        expression = meta.get("表情", "normal")
        if expression not in COMMON_FACES and expression not in OATH_FACES and expression != "normal":
            expression = "normal"

        entry = {
            "id": lid,
            "speaker": speaker,
            "scene": scene_key,
            "text": text_obj,
            "expression": expression,
        }
        if speaker == "narrator":
            if "（第" in zh_text or scene_key == "spire_rift":
                entry["portrait"] = False
            else:
                entry["portrait"] = True
        elif speaker == "vakuu":
            entry["portrait"] = False

        if "特效" in meta:
            ef = meta["特效"]
            if ef in ("shake", "flash", "dark", "thunder"):
                entry["effect"] = ef
        if "道具" in meta and meta["道具"] in PROPS_CATALOGUE:
            entry["props"] = [meta["道具"]]

        if speaker == "nagato":
            tone = meta.get("语气", "dignified")
            ref_key, caption = VOICE_STYLES.get(tone, VOICE_STYLES["dignified"])
            if tone == "corrupted":
                entry["expression"] = "corrupted"
            elif tone == "sobbing":
                entry["expression"] = "sobbing"
            entry["voice"] = f"{lid}.ogg"
            entry["voice_style"] = tone
            entry["voice_reference"] = ref_key
            entry["caption"] = caption
            entry["voice_text"] = make_voice_text(jpn_text)

        if choices:
            tr_choices = tr_entry.get("choices", [])
            for idx_c, opt in enumerate(choices):
                tc = tr_choices[idx_c] if idx_c < len(tr_choices) else {}
                opt["jpn"] = clean_display(tc.get("jpn", opt["zhs"]))
                opt["eng"] = clean_display(tc.get("eng", opt["zhs"]))
            entry["choices"] = choices

        override = spec["line_overrides"].get(lid, {})
        entry.update(override)

        # Populate exact voice_seconds from actual shipping .ogg if present (fallback to previous JSON value)
        if "voice" in entry:
            ogg_file = ROOT / "NagatoSpire2/audio/story" / chapter_id / entry["voice"]
            if ogg_file.exists():
                entry["voice_seconds"] = round(sf.info(ogg_file).duration, 3)
            else:
                old = prev_map.get(lid, {})
                if "voice_seconds" in old:
                    entry["voice_seconds"] = old["voice_seconds"]

        entries.append(entry)

    if entries:
        entries[-1]["end_chapter"] = True
        entries[-1]["portrait"] = False

    chapter = {
        "id": chapter_id,
        "title": spec["title"],
        "voice_root": f"res://NagatoSpire2/audio/story/{chapter_id}/",
        "portrait_profiles": PROFILES,
        "props": PROPS_CATALOGUE,
        "scenes": spec["scenes"],
        "lines": entries,
    }
    out_path.write_text(json.dumps(chapter, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    voiced = sum(1 for e in entries if "voice" in e)
    # Quick scene sanity check
    bad_scenes = [e["id"] + ":" + e["scene"] for e in entries if e["scene"] not in spec["scenes"]]
    if bad_scenes:
        raise ValueError(f"Unknown scenes in {chapter_id}: {bad_scenes}")
    print(f"BUILT {out_path.name}: {len(entries)} lines, {voiced} voiced Nagato lines")


if __name__ == "__main__":
    for cid in ["chapter01", "chapter02", "chapter03", "chapter04", "chapter05"]:
        parse_review(cid)
