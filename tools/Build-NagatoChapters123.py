"""Build NagatoSpire2/story/chapter01..03.json from docs/story/chapter01..03_review.txt.

Preserves existing voice_seconds when rebuilding after translation updates.
"""
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs/story"
OUT_DIR = ROOT / "NagatoSpire2/story"
TRANS_DIR = ROOT / "tools/story"
OUT_DIR.mkdir(parents=True, exist_ok=True)

ART = "res://NagatoSpire2/images/story/"
PORTRAIT_DEFAULT = "res://NagatoSpire2/images/ui/battle_rewards/changmen_painting.png"
PORTRAIT_UNRIGGED = ART + "chapter02/nagato_unrigged.png"

COMMON_FACES = {
    "gentle": ART + "face_gentle.png",
    "closed": ART + "face_closed.png",
    "worried": ART + "face_worried.png",
    "surprised": ART + "face_surprised.png",
    "shy": ART + "face_shy.png",
    "smile": ART + "face_smile.png",
    "angry": ART + "face_angry.png",
    "corrupted": ART + "face_corrupted.png",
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
}

PROPS_CATALOGUE = {
    "BigShipsBigGuns": {"texture": ART + "props/big_ships_big_guns.png"},
    "LongevityCharm": {"texture": ART + "props/longevity_charm.png"},
    "FleetRegister": {"texture": ART + "props/fleet_register.png"},
    "WhiteBox": {"texture": ART + "props/white_box.png"},
    "WhisperingEarring": {"texture": ART + "props/whispering_earring.png"},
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
        "幼さのある澄んだ少女の声。大切な相手を傷つけられ激昂し、切迫して力強く叫ぶ。",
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
        "幼さのある澄んだ少女の声。予想外の事態に短く息を呑んで驚き、すぐ気を引き締める。",
    ),
    "gentle": (
        "default",
        "幼さのある澄んだ少女の声。肩の力を抜き、信頼する指揮官へ穏やかで温かく語りかける。",
    ),
    "uneasy": (
        "default",
        "幼さのある澄んだ少女の声。胸の奥の寂しさや不安をこらえながら、少し小さく控えめに話す。",
    ),
    "cold_pride": (
        "dignified",
        "幼さのある澄んだ少女の声。意地を張って少し硬く冷ややかな口調で突き放すように話す。",
    ),
    "whisper": (
        "default",
        "幼さのある澄んだ少女の声。誰もいない闇の中で、自分を責めるように小さく静かにつぶやく。",
    ),
    "corrupted": (
        "corrupted",
        "幼さのある澄んだ少女の声。静かで冷たく、暗い覚悟と微かな痛みを秘めた落ち着いた声。",
    ),
}

# Kanji -> kana substitutions used ONLY for TTS synthesis (voice_text), never altering displayed jpn subtitles!
TTS_READINGS = [
    ("重桜連合艦隊旗艦", "じゅうおうれんごうかんたいきかん"),
    ("重桜連合艦隊", "じゅうおうれんごうかんたい"),
    ("連合艦隊", "れんごうかんたい"),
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
    ("祝詞", "のりと"),
    ("勅命", "ちょくめい"),
    ("臨界斉射", "りんかいせいしゃ"),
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
    ("余は", "よは"),
    ("よ、余が", "よ、よが"),
    ("余計", "よけい"),
    ("余韻", "よいん"),
    ("余力", "よりょく"),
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
]


def make_voice_text(jpn: str) -> str:
    text = re.sub(r"^（[^）]+）\s*", "", jpn.strip())
    text = text.replace("余計", "__YOKEI__").replace("余韻", "__YOIN__")
    for src, dst in TTS_READINGS:
        if src in ("余計", "余韻", "余力"):
            continue
        text = text.replace(src, dst)
    text = text.replace("__YOKEI__", "よけい").replace("__YOIN__", "よいん")
    # Clean punctuation for natural Japanese speech prosody
    text = re.sub(r"^―+", "", text)
    text = re.sub(r"([。、！？])―+", r"\1", text)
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
            "port_sakura_dusk": {
                "background": ART + "chapter01/port_dusk.jpg",
                "profile": "default",
                "lighten": False,
                "cg": False,
            },
            "spire_rift": {
                "background": ART + "chapter01/cg_rift.jpg",
                "profile": "default",
                "lighten": False,
                "cg": True,
            },
            "spire_base": {
                "background": ART + "chapter01/spire_corridor.jpg",
                "profile": "default",
                "lighten": False,
                "cg": False,
            },
            "spire_corridor_battle": {
                "background": ART + "chapter01/spire_corridor.jpg",
                "profile": "default",
                "layout": "battle",
                "lighten": False,
                "cg": False,
            },
            "spire_map_altar": {
                "background": ART + "chapter01/spire_altar.jpg",
                "profile": "default",
                "lighten": False,
                "cg": False,
            },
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
            "spire_shrine_camp_armored": {
                "background": ART + "chapter02/shrine_camp.jpg",
                "profile": "default",
                "fire_glow": True,
                "cg": False,
            },
            "spire_shrine_camp": {
                "background": ART + "chapter02/shrine_camp.jpg",
                "profile": "unrigged",
                "fire_glow": True,
                "cg": False,
            },
            "cg_dango": {
                "background": ART + "chapter02/cg_dango.jpg",
                "profile": "unrigged",
                "fire_glow": True,
                "cg": True,
            },
            "sakura_flashback": {
                "background": ART + "chapter02/sakura_flashback.jpg",
                "profile": "unrigged",
                "cg": True,
            },
            "spire_shrine_camp_night": {
                "background": ART + "chapter02/shrine_camp_night.jpg",
                "profile": "unrigged",
                "fire_glow": True,
                "darken": False,
                "cg": False,
            },
            "spire_shrine_camp_morning": {
                "background": ART + "chapter02/shrine_camp.jpg",
                "profile": "default",
                "fire_glow": False,
                "cg": False,
            },
        },
        "line_overrides": {
            # Armored before removing rigging at ch02_014
            **{f"ch02_{n:03}": {"scene": "spire_shrine_camp_armored"} for n in range(1, 14)},
            "ch02_014": {"scene": "spire_shrine_camp", "effect": "flash"},
            # Cut to adorable custom Dango CG at ch02_029..034
            **{f"ch02_{n:03}": {"scene": "cg_dango"} for n in range(29, 35)},
            "ch02_030": {"scene": "cg_dango", "effect": "shake"},
            "ch02_035": {"scene": "spire_shrine_camp"},
            # Cut to official Azur Lane Sacred Sakura CG for her past confession ch02_038..041
            **{f"ch02_{n:03}": {"scene": "sakura_flashback"} for n in range(38, 42)},
            "ch02_042": {"scene": "spire_shrine_camp"},
            # Props: Omamori & Fleet Register
            "ch02_049": {"props": ["LongevityCharm"]},
            "ch02_050": {"props": ["LongevityCharm"]},
            "ch02_051": {"props": ["LongevityCharm"]},
            "ch02_053": {"props": ["FleetRegister"]},
            "ch02_054": {"props": ["FleetRegister"]},
            "ch02_057": {"props": ["FleetRegister"]},
            "ch02_060": {"props": ["FleetRegister"], "effect": "flash"},
            "ch02_064": {"props": ["FleetRegister", "LongevityCharm"]},
            "ch02_066": {"props": []},
            # Midnight white box foreshadow
            "ch02_071": {"props": ["WhiteBox"], "portrait": False},
            "ch02_072": {"props": ["WhiteBox"], "portrait": False},
            "ch02_073": {"props": ["WhiteBox"], "portrait": False},
            "ch02_074": {"props": [], "portrait": False},
            # Morning armored again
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
            "spire_act2_elite_battle": {
                "background": ART + "chapter03/act2_bridge.jpg",
                "profile": "default",
                "layout": "battle",
                "cg": False,
            },
            "spire_act2_elite_clash": {
                "background": ART + "chapter03/act2_elite_clash.jpg",
                "profile": "default",
                "layout": "battle",
                "cg": False,
            },
            "spire_act2_camp": {
                "background": ART + "chapter03/act2_camp.jpg",
                "profile": "default",
                "fire_glow": True,
                "cg": False,
            },
            "spire_act2_camp_midnight": {
                "background": ART + "chapter03/act2_camp_midnight.jpg",
                "profile": "default",
                "fire_glow": False,
                "cg": False,
            },
            "vakuu_shadow_alcove": {
                "background": ART + "chapter03/vakuu_chamber.jpg",
                "profile": "default",
                "cg": False,
            },
            "cg_pact_awakening": {
                "background": ART + "chapter03/cg_pact_awakening.jpg",
                "profile": "default",
                "cg": True,
            },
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
            # Climax awakening CG (Kamui crimson-eye close-up!)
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
        zh_text = raw_lines[i].strip() if i < len(raw_lines) else ""
        i += 1
        jpn_text = ""
        choices = []
        while i < len(raw_lines) and raw_lines[i].strip() != "" and not raw_lines[i].startswith("[") and not raw_lines[i].startswith("="):
            cur = raw_lines[i]
            if cur.startswith("日语："):
                jpn_text = cur[3:].strip()
            elif cur.lstrip().startswith("回应"):
                cm = re.match(r"^\s*回应\s*\d+：(.+)$", cur)
                if cm:
                    choices.append({"zhs": cm.group(1).strip()})
            i += 1

        # Build structured JSON entry
        tr_entry = translations.get("lines", {}).get(lid, {})
        text_obj = {
            "zhs": zh_text,
            "jpn": jpn_text or tr_entry.get("jpn", zh_text),
            "eng": tr_entry.get("eng", zh_text),
        }
        expression = meta.get("表情", "normal")
        if expression not in COMMON_FACES and expression != "normal":
            expression = "normal"

        entry = {
            "id": lid,
            "speaker": speaker,
            "scene": scene_key,
            "text": text_obj,
            "expression": expression,
        }
        if speaker == "narrator":
            # Hide portrait on pure scene-setting / end lines, keep visible during dialogue reactions
            if "（第" in zh_text or scene_key == "spire_rift":
                entry["portrait"] = False
            else:
                entry["portrait"] = True
        elif speaker == "vakuu":
            entry["portrait"] = False

        if "特效" in meta:
            entry["effect"] = meta["特效"]
        if "道具" in meta and meta["道具"] in PROPS_CATALOGUE:
            entry["props"] = [meta["道具"]]

        if speaker == "nagato":
            tone = meta.get("语气", "dignified")
            ref_key, caption = VOICE_STYLES.get(tone, VOICE_STYLES["dignified"])
            if tone == "corrupted":
                entry["expression"] = "corrupted"
            entry["voice"] = f"{lid}.ogg"
            entry["voice_style"] = tone
            entry["voice_reference"] = ref_key
            entry["caption"] = caption
            entry["voice_text"] = make_voice_text(jpn_text)

        if choices:
            tr_choices = tr_entry.get("choices", [])
            for idx_c, opt in enumerate(choices):
                tc = tr_choices[idx_c] if idx_c < len(tr_choices) else {}
                opt["jpn"] = tc.get("jpn", opt["zhs"])
                opt["eng"] = tc.get("eng", opt["zhs"])
            entry["choices"] = choices

        # Apply explicit storyboard overrides
        override = spec["line_overrides"].get(lid, {})
        entry.update(override)

        # Preserve voice_seconds if Japanese voice_text didn't change
        old = prev_map.get(lid, {})
        if old.get("voice_text") == entry.get("voice_text") and "voice_seconds" in old:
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
    print(f"BUILT {out_path.name}: {len(entries)} lines, {voiced} voiced Nagato lines")


if __name__ == "__main__":
    for cid in ["chapter01", "chapter02", "chapter03"]:
        parse_review(cid)
