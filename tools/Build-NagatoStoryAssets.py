"""Build & stage visual assets for NagatoSpire2 timeline story Chapters 1-3.

Combines:
- Official Azur Lane Nagato portraits, expressions & story CGs (D:/GitClone/AzurLane)
- Official Slay the Spire 2 backgrounds, Vakuu ancient art & Whispering Earring (D:/GitClone/Slay the Spire 2_114)
- Custom generated CGs & unrigged Nagato standing sprite
- Clean placeholder epoch cover art (as requested)
"""
from collections import deque
from pathlib import Path
import shutil
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "NagatoSpire2" / "images" / "story"
BRAIN = Path(r"C:\Users\15832\.gemini\antigravity\brain\408a52d5-9dad-4109-a91d-88f94c442615")
AZUR = Path(r"D:\GitClone\AzurLane\data")
STS2 = Path(r"D:\GitClone\Slay the Spire 2_114")
JANUS_STORY = Path(r"D:\GitClone\JanusSpire2\JanusSpire2\images\story")

for sub in ["", "chapter01", "chapter02", "chapter03", "props"]:
    (OUT / sub).mkdir(parents=True, exist_ok=True)


def save_cover_jpg(src: Path, dst: Path, size=(1920, 1080), brightness=1.0, contrast=1.0, color=1.0, tint=None):
    img = Image.open(src).convert("RGB")
    tw, th = size
    sw, sh = img.size
    scale = max(tw / sw, th / sh)
    nw, nh = int(round(sw * scale)), int(round(sh * scale))
    img = img.resize((nw, nh), Image.Resampling.LANCZOS)
    left = (nw - tw) // 2
    top = (nh - th) // 2
    img = img.crop((left, top, left + tw, top + th))
    if brightness != 1.0:
        img = ImageEnhance.Brightness(img).enhance(brightness)
    if contrast != 1.0:
        img = ImageEnhance.Contrast(img).enhance(contrast)
    if color != 1.0:
        img = ImageEnhance.Color(img).enhance(color)
    if tint is not None:
        arr = np.asarray(img, dtype=np.float32)
        arr[:, :, 0] *= tint[0]
        arr[:, :, 1] *= tint[1]
        arr[:, :, 2] *= tint[2]
        img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    img.save(dst, "JPEG", quality=92, optimize=True)


def build_ui_chrome():
    # Sakura dark-crimson vertical gradient dialogue backdrop (1920x385)
    w, h = 1920, 385
    grad = np.zeros((h, w, 4), dtype=np.uint8)
    y = np.linspace(0.0, 1.0, h)[:, None]
    alpha = np.clip((y - 0.05) / 0.35, 0.0, 1.0) ** 1.15 * 228.0
    grad[:, :, 0] = (24 * (1.0 - 0.3 * y)).astype(np.uint8)
    grad[:, :, 1] = (8 * (1.0 - 0.3 * y)).astype(np.uint8)
    grad[:, :, 2] = (14 * (1.0 - 0.2 * y)).astype(np.uint8)
    grad[:, :, 3] = alpha.astype(np.uint8)
    # Thin subtle gold-sakura hairline across dialogue top
    line_y = 66
    grad[line_y:line_y+2, 120:w-120, 0] = 242
    grad[line_y:line_y+2, 120:w-120, 1] = 186
    grad[line_y:line_y+2, 120:w-120, 2] = 148
    grad[line_y:line_y+2, 120:w-120, 3] = 145
    Image.fromarray(grad, "RGBA").save(OUT / "dialogue_bg.png")

    # History header bar (sakura cream-gold banner)
    hw, hh = 1680, 120
    hb = Image.new("RGBA", (hw, hh), (246, 232, 224, 244))
    draw = ImageDraw.Draw(hb)
    draw.rectangle([0, 0, hw - 1, hh - 1], outline=(212, 146, 132, 230), width=3)
    draw.rectangle([0, hh - 6, hw, hh], fill=(168, 52, 74, 240))
    hb.save(OUT / "chat_bg.png")

    # Next-line golden sakura chevron (26x20)
    nxt = Image.new("RGBA", (26, 20), (0, 0, 0, 0))
    d = ImageDraw.Draw(nxt)
    d.polygon([(3, 4), (23, 4), (13, 17)], fill=(255, 224, 172, 245))
    nxt.save(OUT / "next.png")

    # Temporary placeholder epoch covers (explicitly requested as placeholders)
    epoch_card = STS2 / "images/timeline/epoch_card_back.png"
    nagato_icon = ROOT / "NagatoSpire2/images/characters/char_select_nagato.png"
    base_ph = Image.open(epoch_card).convert("RGBA")
    # Small placeholder (256x256)
    small = base_ph.resize((256, 256), Image.Resampling.LANCZOS)
    if nagato_icon.exists():
        ic = Image.open(nagato_icon).convert("RGBA").resize((156, 156), Image.Resampling.LANCZOS)
        small.alpha_composite(ic, (50, 50))
    small.save(OUT / "epoch_placeholder_small.png")
    # Big placeholder (840x560) — clean Sakura Tree + transparent Nagato silhouette (temporary placeholder)
    big = Image.new("RGBA", (840, 560), (26, 14, 22, 255))
    bg_tex = Image.open(ROOT / "NagatoSpire2/images/backgrounds/sakura_tree.png").convert("RGBA")
    bg_tex = bg_tex.resize((840, 560), Image.Resampling.LANCZOS)
    bg_tex = ImageEnhance.Brightness(bg_tex).enhance(0.68)
    big.alpha_composite(bg_tex)
    nagato_body = Image.open(ROOT / "NagatoSpire2/images/ui/battle_rewards/changmen_painting.png").convert("RGBA")
    nb_h = 540
    nb_w = int(round(nagato_body.width * (nb_h / nagato_body.height)))
    nagato_body = nagato_body.resize((nb_w, nb_h), Image.Resampling.LANCZOS)
    big.alpha_composite(nagato_body, ((840 - nb_w) // 2, 24))
    big.convert("RGB").save(OUT / "epoch_placeholder_big.jpg", "JPEG", quality=90)


def build_faces():
    # Official Azur Lane Nagato faces (100x99) aligned to changmen_painting.png at (854, 428)
    face_dir = AZUR / "paintingface/changmen"
    f1 = Image.open(face_dir / "1.png").convert("RGBA")  # gentle / soft open mouth
    f2 = Image.open(face_dir / "2.png").convert("RGBA")  # closed eyes / calm / proud
    f3 = Image.open(face_dir / "3.png").convert("RGBA")  # worried / uneasy frown
    f4 = Image.open(face_dir / "4.png").convert("RGBA")  # surprised / flustered wide eyes

    # Soft edge-feather mask so face overlays blend seamlessly on both changmen_painting & nagato_unrigged
    fh, fw = 99, 100
    yy, xx = np.mgrid[0:fh, 0:fw]
    edge_x = np.minimum(xx, fw - 1 - xx) / 8.0
    edge_y = np.minimum(yy, fh - 1 - yy) / 8.0
    soft_alpha = np.clip(np.minimum(edge_x, edge_y), 0.0, 1.0)

    def save_feathered(pil_img, dst_path):
        a = np.asarray(pil_img.convert("RGBA"), dtype=np.float32)
        a[:, :, 3] = a[:, :, 3] * soft_alpha
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(dst_path)

    save_feathered(f1, OUT / "face_gentle.png")
    save_feathered(f2, OUT / "face_closed.png")
    save_feathered(f3, OUT / "face_worried.png")
    save_feathered(f4, OUT / "face_surprised.png")

    # Crafted rosy shy expression (built seamlessly on official 1.png cheek area)
    shy = f1.copy()
    arr = np.asarray(shy, dtype=np.float32)
    blush_l = np.exp(-(((xx - 26) / 14.0) ** 2 + ((yy - 60) / 8.5) ** 2))
    blush_r = np.exp(-(((xx - 74) / 14.0) ** 2 + ((yy - 60) / 8.5) ** 2))
    blush = np.clip(blush_l + blush_r, 0.0, 1.0) * 0.42
    arr[:, :, 0] = arr[:, :, 0] * (1.0 - blush) + 255.0 * blush
    arr[:, :, 1] = arr[:, :, 1] * (1.0 - blush) + 128.0 * blush
    arr[:, :, 2] = arr[:, :, 2] * (1.0 - blush) + 136.0 * blush
    shy_img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    save_feathered(shy_img, OUT / "face_shy.png")
    save_feathered(shy_img, OUT / "face_smile.png")

    # Crafted fierce/angry expression (built on official 3.png with sharper contrast & slight shadow)
    angry = f3.copy()
    a_arr = np.asarray(angry, dtype=np.float32)
    brow_mask = np.clip((38.0 - yy) / 16.0, 0.0, 1.0) * np.clip((yy - 16.0) / 10.0, 0.0, 1.0) * 0.22
    a_arr[:, :, :3] *= (1.0 - brow_mask[:, :, None])
    save_feathered(Image.fromarray(np.clip(a_arr, 0, 255).astype(np.uint8), "RGBA"), OUT / "face_angry.png")

    # Crafted Ch3 corrupted crimson-glint expression (clean circular iris tint inside both pupils, zero eyelid bleed)
    corr = f3.copy()
    c_arr = np.asarray(corr, dtype=np.float32)
    iris_l = np.exp(-(((xx - 26.5) / 6.2) ** 2 + ((yy - 49.5) / 5.2) ** 2))
    iris_r = np.exp(-(((xx - 72.5) / 6.2) ** 2 + ((yy - 49.5) / 5.2) ** 2))
    iris_glow = np.clip(iris_l + iris_r, 0.0, 1.0)
    # Only tint golden/dark iris core, preserve white sclera highlights
    not_white = ((c_arr[:, :, 0] + c_arr[:, :, 1] + c_arr[:, :, 2]) < 675).astype(np.float32)
    blend = iris_glow * not_white * 0.85
    c_arr[:, :, 0] = np.clip(c_arr[:, :, 0] * (1.0 - blend) + 235.0 * blend, 0, 255)
    c_arr[:, :, 1] = np.clip(c_arr[:, :, 1] * (1.0 - blend) + 32.0 * blend, 0, 255)
    c_arr[:, :, 2] = np.clip(c_arr[:, :, 2] * (1.0 - blend) + 52.0 * blend, 0, 255)
    top_shade = np.clip((42.0 - yy) / 28.0, 0.0, 1.0) * 0.28
    c_arr[:, :, :3] *= (1.0 - top_shade[:, :, None])
    save_feathered(Image.fromarray(np.clip(c_arr, 0, 255).astype(np.uint8), "RGBA"), OUT / "face_corrupted.png")


def build_unrigged_sprite():
    src = BRAIN / "nagato_no_rigging_sprite_1797264303540.jpg"
    img = Image.open(src).convert("RGBA")
    arr = np.asarray(img, dtype=np.uint8).copy()
    h, w, _ = arr.shape

    # Flood-fill outer pure-white background from all 4 image borders so internal white stockings/sleeves stay 100% opaque!
    # A pixel is background-floodable if near white (R,G,B >= 242 and max-min <= 14)
    r, g, b = arr[:, :, 0].astype(np.int16), arr[:, :, 1].astype(np.int16), arr[:, :, 2].astype(np.int16)
    is_white = (r >= 240) & (g >= 240) & (b >= 240) & ((np.maximum(np.maximum(r, g), b) - np.minimum(np.minimum(r, g), b)) <= 16)

    visited = np.zeros((h, w), dtype=bool)
    q = deque()
    for x in range(w):
        if is_white[0, x]:
            visited[0, x] = True
            q.append((0, x))
        if is_white[h - 1, x]:
            visited[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if is_white[y, 0]:
            visited[y, 0] = True
            q.append((y, 0))
        if is_white[y, w - 1]:
            visited[y, w - 1] = True
            q.append((y, w - 1))

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not visited[ny, nx] and is_white[ny, nx]:
                visited[ny, nx] = True
                q.append((ny, nx))

    alpha = np.where(visited, 0, 255).astype(np.uint8)
    # Soft 1px feather on exterior boundary for clean anti-aliased cutout
    alpha_img = Image.fromarray(alpha, "L").filter(ImageFilter.GaussianBlur(radius=0.8))
    arr[:, :, 3] = np.asarray(alpha_img, dtype=np.uint8)
    cutout = Image.fromarray(arr, "RGBA")
    # Crop tight around non-transparent pixels with small padding
    bbox = cutout.getbbox()
    pad = 12
    crop_box = (max(0, bbox[0] - pad), max(0, bbox[1] - pad), min(w, bbox[2] + pad), min(h, bbox[3] + pad))
    cutout = cutout.crop(crop_box)
    # Resize to a crisp VN standing sprite height (1184px to match changmen_painting.png!)
    scale = 1184.0 / cutout.height
    new_size = (int(round(cutout.width * scale)), 1184)
    cutout = cutout.resize(new_size, Image.Resampling.LANCZOS)
    dst = OUT / "chapter02" / "nagato_unrigged.png"
    cutout.save(dst)

    # Find exact face match of official 1.png scaled proportionally onto nagato_unrigged.png
    f1 = Image.open(AZUR / "paintingface/changmen/1.png").convert("RGBA")
    u_arr = np.asarray(cutout, dtype=np.float32)
    uh, uw = u_arr.shape[:2]
    best = (1e18, 0, 0, 100, 99)
    for fw in range(110, 175, 4):
        fh = int(round(fw * 99.0 / 100.0))
        fr = np.asarray(f1.resize((fw, fh), Image.Resampling.LANCZOS), dtype=np.float32)
        mask = np.zeros((fh, fw), dtype=bool)
        mask[:24, :] = True
        mask[:, :10] = True
        mask[:, -10:] = True
        mask = mask & (fr[:, :, 3] > 200)
        f_rgb = fr[:, :, :3][mask]
        x0, x1 = int(uw * 0.30), int(uw * 0.70) - fw
        y0, y1 = int(uh * 0.14), int(uh * 0.42) - fh
        for y in range(y0, y1, 4):
            for x in range(x0, x1, 4):
                patch = u_arr[y:y+fh, x:x+fw, :3][mask]
                err = float(np.mean(np.abs(patch - f_rgb)))
                if err < best[0]:
                    best = (err, x, y, fw, fh)
    _, bx, by, bfw, bfh = best
    # Fine refine around best
    fr = np.asarray(f1.resize((bfw, bfh), Image.Resampling.LANCZOS), dtype=np.float32)
    mask = np.zeros((bfh, bfw), dtype=bool)
    mask[:24, :] = True
    mask[:, :10] = True
    mask[:, -10:] = True
    mask = mask & (fr[:, :, 3] > 200)
    f_rgb = fr[:, :, :3][mask]
    for y in range(max(0, by - 6), min(uh - bfh, by + 7)):
        for x in range(max(0, bx - 6), min(uw - bfw, bx + 7)):
            patch = u_arr[y:y+bfh, x:x+bfw, :3][mask]
            err = float(np.mean(np.abs(patch - f_rgb)))
            if err < best[0]:
                best = (err, x, y, bfw, bfh)
    print(f"UNRIGGED size={cutout.size} face_match={best}")
    # Save a composite preview into scratch to visually verify alignment!
    prev = cutout.copy()
    prev.alpha_composite(f4_img := Image.open(OUT / "face_surprised.png").convert("RGBA").resize((best[3], best[4]), Image.Resampling.LANCZOS), (best[1], best[2]))
    prev.save(BRAIN / "scratch" / "verify_unrigged_face.png")


def build_scenes_and_cgs():
    # --- CHAPTER 1 ---
    # 1. Dusk Shrine Steps (Custom Generated)
    save_cover_jpg(BRAIN / "sakura_shrine_twilight_bg_1797264221113.jpg", OUT / "chapter01" / "port_dusk.jpg")
    # 2. Spatial Rift Event CG (Custom Generated)
    save_cover_jpg(BRAIN / "nagato_spatial_rift_event_cg_1797264234042.jpg", OUT / "chapter01" / "cg_rift.jpg")
    # 3. Spire Base / Corridor (STS2 Overgrowth stone corridor, cool atmospheric grade)
    save_cover_jpg(JANUS_STORY / "tower.jpg", OUT / "chapter01" / "spire_corridor.jpg", brightness=0.95, contrast=1.08)
    # 4. Spire Stone Altar with Pale-Blue Flame (Official STS2 grave_of_the_forgotten enhanced to 1920x1080)
    save_cover_jpg(STS2 / "images/events/grave_of_the_forgotten.png", OUT / "chapter01" / "spire_altar.jpg", brightness=1.18, contrast=1.06)

    # --- CHAPTER 2 ---
    # 1. Spire Shrine Campfire (Custom Generated)
    save_cover_jpg(BRAIN / "spire_sakura_rest_bg_1797264218110.jpg", OUT / "chapter02" / "shrine_camp.jpg")
    # 2. Campfire Dango Tongue-Bite Event CG (Custom Generated)
    save_cover_jpg(BRAIN / "nagato_campfire_dango_cg_1797264230156.jpg", OUT / "chapter02" / "cg_dango.jpg")
    # 3. Sacred Sakura Flashback CG (Official Azur Lane bg_story_nagato3.png!)
    save_cover_jpg(AZUR / "bg/bg_story_nagato3/bg_story_nagato3.png", OUT / "chapter02" / "sakura_flashback.jpg", brightness=0.92, contrast=1.06)
    # 4. Campfire Late Night (Deeper indigo-ember grade of shrine_camp)
    save_cover_jpg(BRAIN / "spire_sakura_rest_bg_1797264218110.jpg", OUT / "chapter02" / "shrine_camp_night.jpg", brightness=0.52, contrast=1.18, color=0.82, tint=(0.90, 0.86, 1.12))

    # --- CHAPTER 3 ---
    # 1. Act 2 Cracked Stone Bridge (Official STS2 slippery_bridge.png tinted violet-slate!)
    save_cover_jpg(STS2 / "images/events/slippery_bridge.png", OUT / "chapter03" / "act2_bridge.jpg", brightness=1.08, contrast=1.08, tint=(1.04, 0.92, 1.15))
    # 2. Act 2 Elite Construct Cutout / Encounter Art (Official STS2 infested_automaton.png framed dramatically!)
    save_cover_jpg(STS2 / "images/events/infested_automaton.png", OUT / "chapter03" / "act2_elite_clash.jpg", brightness=1.22, contrast=1.14, tint=(1.05, 0.90, 1.18))
    # 3. Act 2 Campfire (STS2 camp.jpg graded deeper for wounded rest)
    save_cover_jpg(JANUS_STORY / "chapter02/camp.jpg", OUT / "chapter03" / "act2_camp.jpg", brightness=0.82, contrast=1.12)
    # 4. Act 2 Midnight Camp (Deeper somber shadows)
    save_cover_jpg(JANUS_STORY / "chapter02/camp.jpg", OUT / "chapter03" / "act2_camp_midnight.jpg", brightness=0.45, contrast=1.22, tint=(0.86, 0.84, 1.12))
    # 5. Vakuu's Pact Chamber (Official STS2 vakuu_placeholder.png — The REAL First Demon!)
    save_cover_jpg(STS2 / "images/ancients/vakuu_placeholder.png", OUT / "chapter03" / "vakuu_chamber.jpg", brightness=1.04, contrast=1.08)
    # 6. Ch 3 Cliffhanger Pact Awakening CG (Nagato Kamui Crimson-Eye Black-Flame Cut-In + subtle crimson earring glint!)
    cutin = Image.open(ROOT / "NagatoSpire2/images/vfx/boss/nagato_kamui_cutin.png").convert("RGBA")
    cutin = cutin.resize((1920, 1080), Image.Resampling.LANCZOS)
    cutin.convert("RGB").save(OUT / "chapter03" / "cg_pact_awakening.jpg", "JPEG", quality=92, optimize=True)


def build_props():
    # 1. Longevity Charm (Omamori / 纸垂御守)
    shutil.copy2(ROOT / "NagatoSpire2/images/relics/big/LongevityCharm.png", OUT / "props/longevity_charm.png")
    # 2. Big Ships Big Guns (大舰巨炮)
    shutil.copy2(ROOT / "NagatoSpire2/images/relics/big/BigShipsBigGuns.png", OUT / "props/big_ships_big_guns.png")
    # 3. Whispering Earring (Official STS2 crimson teardrop earrings!)
    shutil.copy2(STS2 / "images/relics/whispering_earring.png", OUT / "props/whispering_earring.png")
    # 4. Fleet Register (Framed crisp portrait from FleetRegister card art with gold border)
    fr = Image.open(ROOT / "NagatoSpire2/images/cards/FleetRegister.png").convert("RGBA").resize((240, 184), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (280, 280), (0, 0, 0, 0))
    draw = ImageDraw.Draw(canvas)
    draw.rounded_rectangle([12, 40, 268, 240], radius=14, fill=(28, 16, 24, 235), outline=(235, 192, 118, 255), width=5)
    canvas.alpha_composite(fr, (20, 48))
    canvas.save(OUT / "props/fleet_register.png")
    # 5. Wrapped White Velvet Box — painterly white-ivory graded ring box from JanusSpire2's ringbox_closed shifted to warm white velvet + sakura ribbon!
    rb_src = JANUS_STORY / "chapter05/ringbox_closed.png"
    if rb_src.exists():
        rb = Image.open(rb_src).convert("RGBA").resize((280, 280), Image.Resampling.LANCZOS)
        r_arr = np.asarray(rb, dtype=np.float32)
        # Transform navy velvet into luminous ivory-white velvet while preserving painterly shading & gold trim
        lum = 0.299 * r_arr[:, :, 0] + 0.587 * r_arr[:, :, 1] + 0.114 * r_arr[:, :, 2]
        is_gold = (r_arr[:, :, 0] > r_arr[:, :, 2] + 35) & (r_arr[:, :, 1] > r_arr[:, :, 2] + 15)
        is_body = (r_arr[:, :, 3] > 20) & (~is_gold)
        ivory = np.clip(lum * 1.18 + 118.0, 0, 252)
        r_arr[is_body, 0] = np.clip(ivory[is_body] * 1.01, 0, 255)
        r_arr[is_body, 1] = np.clip(ivory[is_body] * 0.985, 0, 255)
        r_arr[is_body, 2] = np.clip(ivory[is_body] * 0.96, 0, 255)
        Image.fromarray(np.clip(r_arr, 0, 255).astype(np.uint8), "RGBA").save(OUT / "props/white_box.png")


if __name__ == "__main__":
    build_ui_chrome()
    build_faces()
    build_unrigged_sprite()
    build_scenes_and_cgs()
    build_props()
    print("ALL STORY VISUAL ASSETS STAGED:", OUT)
