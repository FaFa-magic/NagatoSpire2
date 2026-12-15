"""Build & stage high-craft visual & audio assets for NagatoSpire2 Timeline Story Chapters 4 & 5.

Features finely composed multi-layer CGs, pixel-aligned Oath & crying expressions,
custom white-sakura Oath ceremony visuals, and Oath audio staging.
"""
from pathlib import Path
import math
import shutil
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "NagatoSpire2" / "images" / "story"
CH4 = OUT / "chapter04"
CH5 = OUT / "chapter05"
PROPS = OUT / "props"
AUDIO5 = ROOT / "NagatoSpire2" / "audio" / "story" / "chapter05"
SCRATCH = Path(r"C:\Users\15832\.gemini\antigravity\brain\408a52d5-9dad-4109-a91d-88f94c442615\scratch")

AZUR = Path(r"D:\GitClone\AzurLane\data")
STS2 = Path(r"D:\GitClone\Slay the Spire 2_114")
JANUS_STORY = Path(r"D:\GitClone\JanusSpire2\JanusSpire2\images\story")
JANUS_AUDIO5 = Path(r"D:\GitClone\JanusSpire2\JanusSpire2\audio\story\chapter05")

for d in (CH4, CH5, PROPS, AUDIO5, SCRATCH):
    d.mkdir(parents=True, exist_ok=True)


def cover_resize(img: Image.Image, size=(1920, 1080), focus=(0.5, 0.5)) -> Image.Image:
    tw, th = size
    sw, sh = img.size
    scale = max(tw / sw, th / sh)
    nw, nh = int(round(sw * scale)), int(round(sh * scale))
    resized = img.resize((nw, nh), Image.Resampling.LANCZOS)
    left = int(round((nw - tw) * focus[0]))
    top = int(round((nh - th) * focus[1]))
    left = max(0, min(nw - tw, left))
    top = max(0, min(nh - th, top))
    return resized.crop((left, top, left + tw, top + th))


def grade_rgb(img: Image.Image, brightness=1.0, contrast=1.0, color=1.0, tint=None, vignette=0.0) -> Image.Image:
    out = img.convert("RGB")
    if brightness != 1.0:
        out = ImageEnhance.Brightness(out).enhance(brightness)
    if contrast != 1.0:
        out = ImageEnhance.Contrast(out).enhance(contrast)
    if color != 1.0:
        out = ImageEnhance.Color(out).enhance(color)
    arr = np.asarray(out, dtype=np.float32)
    if tint is not None:
        arr[:, :, 0] *= tint[0]
        arr[:, :, 1] *= tint[1]
        arr[:, :, 2] *= tint[2]
    if vignette > 0.0:
        h, w = arr.shape[:2]
        yy, xx = np.mgrid[0:h, 0:w]
        nx = (xx - w * 0.5) / (w * 0.5)
        ny = (yy - h * 0.5) / (h * 0.5)
        dist = np.sqrt(nx * nx + ny * ny)
        v = 1.0 - vignette * np.clip((dist - 0.52) / 0.85, 0.0, 1.0) ** 1.7
        arr *= v[:, :, None]
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")


def add_screen(base: Image.Image, overlay: Image.Image, strength=1.0) -> Image.Image:
    b = np.asarray(base.convert("RGB"), dtype=np.float32) / 255.0
    o = np.asarray(overlay.convert("RGB"), dtype=np.float32) / 255.0 * strength
    res = 1.0 - (1.0 - b) * (1.0 - np.clip(o, 0.0, 1.0))
    return Image.fromarray(np.clip(res * 255.0, 0, 255).astype(np.uint8), "RGB")


def add_linear(base: Image.Image, overlay_rgb: np.ndarray, strength=1.0) -> Image.Image:
    b = np.asarray(base.convert("RGB"), dtype=np.float32)
    res = b + overlay_rgb * strength
    return Image.fromarray(np.clip(res, 0, 255).astype(np.uint8), "RGB")


def draw_rain_streaks(size=(1920, 1080), count=220, seed=42, color=(190, 215, 255), alpha_range=(28, 86), slant=-0.24) -> Image.Image:
    rng = np.random.default_rng(seed)
    w, h = size
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    for _ in range(count):
        x0 = float(rng.uniform(-120, w + 160))
        y0 = float(rng.uniform(-120, h))
        length = float(rng.uniform(95, 280))
        x1 = x0 + length * slant
        y1 = y0 + length
        a = int(rng.integers(alpha_range[0], alpha_range[1]))
        width = 1 if rng.random() < 0.72 else 2
        draw.line([(x0, y0), (x1, y1)], fill=(color[0], color[1], color[2], a), width=width)
    return layer.filter(ImageFilter.GaussianBlur(radius=0.6))


def add_optical_embers(base: Image.Image, count=85, seed=99, palette=None, radius_range=(3.0, 14.0), exclude_rect=None, strength=1.0) -> Image.Image:
    """Render pure additive optical bokeh & glowing embers (zero dark rings or hard edges)."""
    if palette is None:
        palette = [(255, 72, 62), (255, 138, 78), (225, 42, 88), (255, 206, 132)]
    rng = np.random.default_rng(seed)
    arr = np.asarray(base.convert("RGB"), dtype=np.float32).copy()
    h, w = arr.shape[:2]
    for _ in range(count):
        for _try in range(12):
            cx = float(rng.uniform(20, w - 20))
            cy = float(rng.uniform(20, h - 20))
            if exclude_rect is None or not (exclude_rect[0] <= cx <= exclude_rect[2] and exclude_rect[1] <= cy <= exclude_rect[3]):
                break
        r = float(rng.uniform(radius_range[0], radius_range[1]))
        col = palette[int(rng.integers(0, len(palette)))]
        intensity = float(rng.uniform(0.42, 0.95)) * strength
        pad = int(math.ceil(r * 3.8))
        x0, x1 = max(0, int(cx) - pad), min(w, int(cx) + pad + 1)
        y0, y1 = max(0, int(cy) - pad), min(h, int(cy) + pad + 1)
        if x1 <= x0 or y1 <= y0:
            continue
        yy, xx = np.mgrid[y0:y1, x0:x1]
        d2 = (xx - cx) ** 2 + (yy - cy) ** 2
        halo = np.exp(-d2 / (2.0 * (r * 1.45) ** 2)) * 0.55
        core = np.exp(-d2 / (2.0 * (r * 0.42) ** 2)) * 0.95
        arr[y0:y1, x0:x1, 0] += (col[0] * halo + min(255.0, col[0] + 65.0) * core) * intensity
        arr[y0:y1, x0:x1, 1] += (col[1] * halo + min(255.0, col[1] + 65.0) * core) * intensity
        arr[y0:y1, x0:x1, 2] += (col[2] * halo + min(255.0, col[2] + 65.0) * core) * intensity
    return Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")


def build_new_faces():
    face_dir = AZUR / "paintingface/changmen"
    f3 = Image.open(face_dir / "3.png").convert("RGBA")
    fh, fw = 99, 100
    yy, xx = np.mgrid[0:fh, 0:fw]
    edge_x = np.minimum(xx, fw - 1 - xx) / 8.0
    edge_y = np.minimum(yy, fh - 1 - yy) / 8.0
    soft_alpha = np.clip(np.minimum(edge_x, edge_y), 0.0, 1.0)

    def save_feathered(pil_img: Image.Image, dst_path: Path):
        a = np.asarray(pil_img.convert("RGBA"), dtype=np.float32)
        a[:, :, 3] *= soft_alpha
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(dst_path)

    # 1. Heartfelt crying / sobbing expression (100x99) compatible with both armored & unrigged Nagato!
    sob = np.asarray(f3, dtype=np.float32).copy()
    # Warm flushed pink-red cheeks & nose bridge from crying
    flush_l = np.exp(-(((xx - 26) / 14.5) ** 2 + ((yy - 60) / 9.5) ** 2))
    flush_r = np.exp(-(((xx - 74) / 14.5) ** 2 + ((yy - 60) / 9.5) ** 2))
    rim_l = np.exp(-(((xx - 26.5) / 10.0) ** 2 + ((yy - 54.5) / 4.5) ** 2))
    rim_r = np.exp(-(((xx - 72.5) / 10.0) ** 2 + ((yy - 54.5) / 4.5) ** 2))
    flush = np.clip((flush_l + flush_r) * 0.44 + (rim_l + rim_r) * 0.30, 0.0, 0.62)
    sob[:, :, 0] = sob[:, :, 0] * (1.0 - flush) + 248.0 * flush
    sob[:, :, 1] = sob[:, :, 1] * (1.0 - flush) + 122.0 * flush
    sob[:, :, 2] = sob[:, :, 2] * (1.0 - flush) + 132.0 * flush
    sob_img = Image.fromarray(np.clip(sob, 0, 255).astype(np.uint8), "RGBA")
    # Paint delicate glossy translucent tear pools on lower eyelids + gentle falling tear streams
    tears = Image.new("RGBA", (fw, fh), (0, 0, 0, 0))
    td = ImageDraw.Draw(tears)
    # Lower-lid glistening tear pools
    td.ellipse([19, 51, 33, 56], fill=(228, 244, 255, 195))
    td.ellipse([66, 51, 80, 56], fill=(228, 244, 255, 195))
    # Specular white sparkle inside tear meniscus
    td.ellipse([22, 52, 26, 54], fill=(255, 255, 255, 240))
    td.ellipse([70, 52, 74, 54], fill=(255, 255, 255, 240))
    # Twin shimmering tear streaks running gently down flushed cheeks
    td.line([(23, 55), (21, 66), (22, 75)], fill=(215, 238, 255, 175), width=2)
    td.line([(76, 55), (78, 67), (77, 77)], fill=(215, 238, 255, 175), width=2)
    td.ellipse([20, 74, 24, 79], fill=(238, 250, 255, 215))
    td.ellipse([75, 76, 79, 81], fill=(238, 250, 255, 215))
    sob_img.alpha_composite(tears.filter(ImageFilter.GaussianBlur(radius=0.45)))
    save_feathered(sob_img, OUT / "face_sobbing.png")

    # 2. Intense crimson-eye Kamui angry expression (100x99) for Ch 4 Act 4 & Ch 5 Act 1
    kam = np.asarray(f3, dtype=np.float32).copy()
    iris_l = np.exp(-(((xx - 26.5) / 6.8) ** 2 + ((yy - 49.5) / 5.5) ** 2))
    iris_r = np.exp(-(((xx - 72.5) / 6.8) ** 2 + ((yy - 49.5) / 5.5) ** 2))
    iris_glow = np.clip(iris_l + iris_r, 0.0, 1.0)
    not_white = ((kam[:, :, 0] + kam[:, :, 1] + kam[:, :, 2]) < 690).astype(np.float32)
    blend = iris_glow * not_white * 0.94
    kam[:, :, 0] = np.clip(kam[:, :, 0] * (1.0 - blend) + 255.0 * blend, 0, 255)
    kam[:, :, 1] = np.clip(kam[:, :, 1] * (1.0 - blend) + 28.0 * blend, 0, 255)
    kam[:, :, 2] = np.clip(kam[:, :, 2] * (1.0 - blend) + 52.0 * blend, 0, 255)
    # Dramatic storm shadow over brow + subtle glowing crimson light spill under eyes
    top_shade = np.clip((44.0 - yy) / 26.0, 0.0, 1.0) * 0.36
    kam[:, :, :3] *= (1.0 - top_shade[:, :, None])
    eye_spill = np.clip(np.exp(-(((xx - 26.5) / 11.0) ** 2 + ((yy - 50.0) / 7.5) ** 2)) +
                        np.exp(-(((xx - 72.5) / 11.0) ** 2 + ((yy - 50.0) / 7.5) ** 2)), 0.0, 1.0) * 0.24
    kam[:, :, 0] = np.clip(kam[:, :, 0] + 190.0 * eye_spill, 0, 255)
    kam[:, :, 1] = np.clip(kam[:, :, 1] + 18.0 * eye_spill, 0, 255)
    kam[:, :, 2] = np.clip(kam[:, :, 2] + 35.0 * eye_spill, 0, 255)
    save_feathered(Image.fromarray(np.clip(kam, 0, 255).astype(np.uint8), "RGBA"), OUT / "face_kamui_angry.png")

    # 3. Seamless Oath Skin expressions cropped directly from changmen_h_painting.png!
    # Exact face region on changmen_h_painting.png (1800x1211): x=818..958 (140), y=650..760 (110)
    oath_body = Image.open(ROOT / "NagatoSpire2/images/ui/battle_rewards/changmen_h_painting.png").convert("RGBA")
    ox, oy, ow, oh = 818, 650, 140, 110
    base_face = oath_body.crop((ox, oy, ox + ow, oy + oh))
    oyy, oxx = np.mgrid[0:oh, 0:ow]
    o_edge = np.clip(np.minimum(np.minimum(oxx, ow - 1 - oxx), np.minimum(oyy, oh - 1 - oyy)) / 10.0, 0.0, 1.0)

    def save_oath_face(pil_img: Image.Image, name: str):
        a = np.asarray(pil_img.convert("RGBA"), dtype=np.float32)
        a[:, :, 3] *= o_edge
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA").save(CH5 / name)

    # Oath Shy: deeper rosy sakura blush across both cheeks
    bf = np.asarray(base_face, dtype=np.float32).copy()
    bl = np.exp(-(((oxx - 36) / 18.0) ** 2 + ((oyy - 68) / 11.0) ** 2))
    br = np.exp(-(((oxx - 104) / 18.0) ** 2 + ((oyy - 68) / 11.0) ** 2))
    bmask = np.clip(bl + br, 0.0, 1.0) * 0.45
    bf[:, :, 0] = bf[:, :, 0] * (1.0 - bmask) + 255.0 * bmask
    bf[:, :, 1] = bf[:, :, 1] * (1.0 - bmask) + 124.0 * bmask
    bf[:, :, 2] = bf[:, :, 2] * (1.0 - bmask) + 138.0 * bmask
    save_oath_face(Image.fromarray(np.clip(bf, 0, 255).astype(np.uint8), "RGBA"), "oath_face_shy.png")

    # Oath Smile: radiant warm glow + brighter golden eyes + cheerful rosy blush
    sm = bf.copy()
    eg = np.clip(np.exp(-(((oxx - 40) / 10.0) ** 2 + ((oyy - 45) / 8.0) ** 2)) +
                 np.exp(-(((oxx - 100) / 10.0) ** 2 + ((oyy - 45) / 8.0) ** 2)), 0.0, 1.0) * 0.16
    sm[:, :, 0] = np.clip(sm[:, :, 0] + 55.0 * eg, 0, 255)
    sm[:, :, 1] = np.clip(sm[:, :, 1] + 45.0 * eg, 0, 255)
    sm[:, :, 2] = np.clip(sm[:, :, 2] + 15.0 * eg, 0, 255)
    sm_img = Image.fromarray(np.clip(sm, 0, 255).astype(np.uint8), "RGBA")
    save_oath_face(sm_img, "oath_face_smile.png")

    # Oath Joy (happy tear at corner of eye + luminous smile!)
    joy = sm_img.copy()
    jt = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))
    jd = ImageDraw.Draw(jt)
    jd.ellipse([30, 52, 37, 56], fill=(235, 248, 255, 210))
    jd.ellipse([104, 52, 111, 56], fill=(235, 248, 255, 210))
    jd.ellipse([32, 53, 34, 55], fill=(255, 255, 255, 245))
    jd.ellipse([106, 53, 108, 55], fill=(255, 255, 255, 245))
    jd.ellipse([31, 59, 34, 64], fill=(235, 248, 255, 195))
    joy.alpha_composite(jt.filter(ImageFilter.GaussianBlur(radius=0.4)))
    save_oath_face(joy, "oath_face_oath_joy.png")

    # Oath Surprised: soft rosy blush + bright wide sparkle + tiny cute 'o' mouth
    sur = bf.copy()
    sur_img = Image.fromarray(np.clip(sur, 0, 255).astype(np.uint8), "RGBA")
    sd = ImageDraw.Draw(sur_img)
    # Soft skin patch over tiny smile, then paint dainty pink 'o' mouth
    skin_col = tuple(int(v) for v in np.median(bf[76:86, 62:78, :3].reshape(-1, 3), axis=0))
    sd.ellipse([63, 77, 77, 86], fill=(*skin_col, 255))
    sd.ellipse([66, 78, 74, 85], fill=(218, 128, 128, 235), outline=(148, 72, 74, 235), width=1)
    # Bright eye sparkle
    sd.ellipse([37, 40, 41, 44], fill=(255, 255, 255, 235))
    sd.ellipse([97, 40, 101, 44], fill=(255, 255, 255, 235))
    save_oath_face(sur_img, "oath_face_surprised.png")

    # Verify composite preview on oath body & unrigged body in scratch
    prev = oath_body.copy()
    prev.alpha_composite(Image.open(CH5 / "oath_face_oath_joy.png"), (ox, oy))
    prev.crop((680, 460, 1100, 900)).save(SCRATCH / "verify_oath_face_joy.png")
    unr = Image.open(OUT / "chapter02/nagato_unrigged.png").convert("RGBA")
    unr.alpha_composite(Image.open(OUT / "face_sobbing.png").resize((138, 137), Image.Resampling.LANCZOS), (447, 174))
    unr.crop((240, 40, 760, 560)).save(SCRATCH / "verify_unrigged_sobbing.png")
    print("Built new Ch4-5 & Oath faces.")


def build_ch4_scenes_and_cgs():
    # 1. Act 3 Sulfur Corridor (glory_boss graded dark sulfur-obsidian)
    src_corr = JANUS_STORY / "chapter04/glory_boss.jpg"
    corr = grade_rgb(cover_resize(Image.open(src_corr)), brightness=0.86, contrast=1.14, color=0.92, tint=(1.08, 0.90, 0.88), vignette=0.32)
    corr.save(CH4 / "act3_corridor.jpg", "JPEG", quality=92, optimize=True)

    # 2. Act 3 Broken Bridge / Hallway (abyss graded eerie violet-slate)
    src_hall = JANUS_STORY / "chapter04/abyss.jpg"
    hall = grade_rgb(cover_resize(Image.open(src_hall)), brightness=0.94, contrast=1.16, color=0.95, tint=(0.98, 0.90, 1.14), vignette=0.30)
    hall.save(CH4 / "act3_hallway.jpg", "JPEG", quality=92, optimize=True)

    # 3. Act 3 Ruined Stone Shrine (STS2 shrine_of_the_warlord graded moody slate-amber)
    src_ruin = STS2 / "images/events/shrine_of_the_warlord.png"
    ruin = grade_rgb(cover_resize(Image.open(src_ruin)), brightness=1.06, contrast=1.12, color=0.85, tint=(0.92, 0.95, 1.08), vignette=0.28)
    ruin.save(CH4 / "act3_shrine_ruin.jpg", "JPEG", quality=92, optimize=True)

    # 4. Scarred Sacred Sakura — Heavy Thunderstorm Night (based on sakura_tree_battle_scarred.png)
    scarred_raw = cover_resize(Image.open(ROOT / "NagatoSpire2/images/backgrounds/sakura_tree_battle_scarred.png"))
    storm_bg = grade_rgb(scarred_raw, brightness=0.58, contrast=1.24, color=0.72, tint=(0.76, 0.84, 1.16), vignette=0.38)
    # Add brooding thundercloud top gradient + pale lightning cloud rim + subtle diagonal rain mist
    sb_rgba = storm_bg.convert("RGBA")
    w, h = sb_rgba.size
    yy, xx = np.mgrid[0:h, 0:w]
    cloud = np.zeros((h, w, 4), dtype=np.uint8)
    top_dark = np.clip((380.0 - yy) / 380.0, 0.0, 1.0) ** 1.35 * 145.0
    cloud[:, :, 0] = 10
    cloud[:, :, 1] = 14
    cloud[:, :, 2] = 28
    cloud[:, :, 3] = top_dark.astype(np.uint8)
    sb_rgba.alpha_composite(Image.fromarray(cloud, "RGBA"))
    # Subtle pale-blue lightning glow behind canopy top-center
    bolt_glow = np.exp(-(((xx - 980.0) / 560.0) ** 2 + ((yy - 110.0) / 210.0) ** 2))
    bolt_arr = np.zeros((h, w, 3), dtype=np.float32)
    bolt_arr[:, :, 0] = 95.0 * bolt_glow
    bolt_arr[:, :, 1] = 128.0 * bolt_glow
    bolt_arr[:, :, 2] = 195.0 * bolt_glow
    storm_final = add_linear(sb_rgba.convert("RGB"), bolt_arr, 0.65)
    # Add faint distant rain veil
    rain_veil = draw_rain_streaks((w, h), count=190, seed=404, color=(175, 205, 245), alpha_range=(18, 52))
    storm_comp = storm_final.convert("RGBA")
    storm_comp.alpha_composite(rain_veil)
    storm_comp.convert("RGB").save(CH4 / "scarred_sakura_storm.jpg", "JPEG", quality=93, optimize=True)

    # 5. FINELY COMPOSED CG #1: Kamui Crimson-Eye Black-Flame Storm Awakening (ch04_129..135)
    # Layered: Depth-blurred Storm Sakura + Crimson Divine Seal Ring + Seamlessly blended Kamui Cut-in + Rain + Embers + Eye Rim Flare!
    cg1 = storm_final.filter(ImageFilter.GaussianBlur(radius=3.8))
    cg1 = grade_rgb(cg1, brightness=0.72, contrast=1.18, tint=(0.96, 0.78, 0.92), vignette=0.45).convert("RGBA")
    # Layer 2: Crimson-gold Divine Seal Halo behind Nagato's head
    seal = Image.open(ROOT / "NagatoSpire2/images/vfx/boss/nagato_divine_seal_ring.png").convert("RGBA").resize((920, 920), Image.Resampling.LANCZOS)
    s_arr = np.asarray(seal, dtype=np.float32)
    # Shift seal into ominous dark-crimson & molten gold
    s_arr[:, :, 0] = np.clip(s_arr[:, :, 0] * 1.15, 0, 255)
    s_arr[:, :, 1] = np.clip(s_arr[:, :, 1] * 0.28, 0, 255)
    s_arr[:, :, 2] = np.clip(s_arr[:, :, 2] * 0.36, 0, 255)
    s_arr[:, :, 3] *= 0.62
    seal_red = Image.fromarray(s_arr.astype(np.uint8), "RGBA").filter(ImageFilter.GaussianBlur(radius=1.2))
    cg1.alpha_composite(seal_red, (500, -40))
    # Layer 3: Full-res Kamui cut-in feathered seamlessly so black letterbox disappears into the storm!
    cutin = cover_resize(Image.open(ROOT / "NagatoSpire2/images/vfx/boss/nagato_kamui_cutin.png").convert("RGB"))
    c_arr = np.asarray(cutin, dtype=np.float32)
    lum = 0.299 * c_arr[:, :, 0] + 0.587 * c_arr[:, :, 1] + 0.114 * c_arr[:, :, 2]
    # Keep character figure opaque in center & luminous flame wisps bright, fade outer pure-black edges smoothly
    nx = (xx - 960.0) / 760.0
    ny = (yy - 500.0) / 480.0
    oval = np.clip(1.22 - np.sqrt(nx * nx * 0.85 + ny * ny * 1.05), 0.0, 1.0)
    lum_alpha = np.clip((lum - 8.0) / 34.0, 0.0, 1.0)
    mask = np.clip(np.maximum(oval * 1.15 * np.clip((lum - 3.0) / 14.0, 0.0, 1.0), lum_alpha * 0.92), 0.0, 1.0)
    # Slight smooth feather
    mask_img = Image.fromarray((mask * 255).astype(np.uint8), "L").filter(ImageFilter.GaussianBlur(radius=8.0))
    cutin_rgba = cutin.convert("RGBA")
    cutin_rgba.putalpha(mask_img)
    cg1.alpha_composite(cutin_rgba)
    # Layer 4: Atmospheric Crimson Flame Aura, Storm Rain & Glowing Embers
    glow_bg = np.zeros((h, w, 3), dtype=np.float32)
    aura_l = np.exp(-(((xx - 560.0) / 360.0) ** 2 + ((yy - 780.0) / 260.0) ** 2))
    aura_r = np.exp(-(((xx - 1360.0) / 360.0) ** 2 + ((yy - 780.0) / 260.0) ** 2))
    eye_bar = np.exp(-(((xx - 960.0) / 520.0) ** 2 + ((yy - 498.0) / 14.0) ** 2))
    glow_bg[:, :, 0] = 175.0 * (aura_l + aura_r) + 190.0 * eye_bar
    glow_bg[:, :, 1] = 28.0 * (aura_l + aura_r) + 38.0 * eye_bar
    glow_bg[:, :, 2] = 48.0 * (aura_l + aura_r) + 64.0 * eye_bar
    cg1_rgb = add_linear(cg1.convert("RGB"), glow_bg, 0.56)
    cg1_comp = cg1_rgb.convert("RGBA")
    cg1_comp.alpha_composite(draw_rain_streaks((w, h), count=250, seed=412, color=(195, 215, 255), alpha_range=(26, 70)))
    cg1_final = add_optical_embers(cg1_comp.convert("RGB"), count=85, seed=413, exclude_rect=(730, 300, 1190, 690), radius_range=(3.0, 12.0))
    grade_rgb(cg1_final, contrast=1.08, vignette=0.26).save(CH4 / "cg_kamui_storm_awakening.jpg", "JPEG", quality=93, optimize=True)

    # 6. FINELY COMPOSED CG #2: Black Cannon Singularity Lock-On vs Commander's Seal Cards (ch04_152..175)
    cg2 = storm_final.copy().convert("RGBA")
    nagato = Image.open(ROOT / "NagatoSpire2/images/ui/battle_rewards/changmen_painting.png").convert("RGBA")
    kam_face = Image.open(OUT / "face_kamui_angry.png").convert("RGBA")
    nagato.alpha_composite(kam_face, (854, 428))
    # Dramatic storm-night dark rim lighting on Nagato (never blown out!)
    n_arr = np.asarray(nagato, dtype=np.float32)
    n_arr[:, :, 0] *= 0.86
    n_arr[:, :, 1] *= 0.74
    n_arr[:, :, 2] *= 0.90
    nagato_lit = Image.fromarray(np.clip(n_arr, 0, 255).astype(np.uint8), "RGBA")
    nw, nh = int(1799 * 0.72), int(1184 * 0.72)
    nagato_lit = nagato_lit.resize((nw, nh), Image.Resampling.LANCZOS)
    # Brooding crimson Kamui pressure aura behind Nagato's silhouette
    aura = np.zeros((h, w, 4), dtype=np.uint8)
    na = np.exp(-(((xx - 840.0) / 500.0) ** 2 + ((yy - 490.0) / 390.0) ** 2))
    aura[:, :, 0] = 165
    aura[:, :, 1] = 14
    aura[:, :, 2] = 42
    aura[:, :, 3] = (na * 145).astype(np.uint8)
    cg2.alpha_composite(Image.fromarray(aura, "RGBA"))
    cg2.alpha_composite(nagato_lit, (200, 108))
    # Flank golden-blue Ofuda seal rings intercepting the side cannons (Commander's first move!)
    seal_blue = Image.open(ROOT / "NagatoSpire2/images/vfx/boss/nagato_divine_seal_ring.png").convert("RGBA").resize((430, 430), Image.Resampling.LANCZOS)
    sb_a = np.asarray(seal_blue, dtype=np.float32)
    sb_a[:, :, 0] = np.clip(sb_a[:, :, 0] * 0.60, 0, 255)
    sb_a[:, :, 1] = np.clip(sb_a[:, :, 1] * 0.95, 0, 255)
    sb_a[:, :, 2] = np.clip(sb_a[:, :, 2] * 1.28, 0, 255)
    sb_a[:, :, 3] *= 0.74
    seal_blue_img = Image.fromarray(sb_a.astype(np.uint8), "RGBA")
    cg2.alpha_composite(seal_blue_img, (75, 250))
    cg2.alpha_composite(seal_blue_img, (1395, 240))
    # Terrifying concentrated Black-Crimson Singularity Core right at her upper-right 41cm turret muzzle (1110, 275)!
    cx_s, cy_s = 1110.0, 275.0
    dx, dy = xx - cx_s, yy - cy_s
    dist_c = np.sqrt(dx * dx + dy * dy)
    outer_ring = np.exp(-((dist_c - 92.0) / 34.0) ** 2)
    inner_flare = np.exp(-(dist_c / 175.0) ** 1.6)
    anamorphic = np.exp(-((dx / 660.0) ** 2 + (dy / 11.0) ** 2))
    cg2_arr = np.asarray(cg2.convert("RGB"), dtype=np.float32)
    void_mask = np.clip(1.0 - np.exp(-(dist_c / 52.0) ** 3.4), 0.08, 1.0)
    cg2_arr *= void_mask[:, :, None]
    core = np.zeros((h, w, 3), dtype=np.float32)
    core[:, :, 0] = 255.0 * (outer_ring * 1.05 + inner_flare * 0.58 + anamorphic * 0.85)
    core[:, :, 1] = 255.0 * (outer_ring * 0.22 + inner_flare * 0.12 + anamorphic * 0.30)
    core[:, :, 2] = 255.0 * (outer_ring * 0.42 + inner_flare * 0.25 + anamorphic * 0.50)
    # Subtle second charged crimson glint on her upper-left turret (625, 275)
    d2 = np.sqrt((xx - 625.0) ** 2 + (yy - 275.0) ** 2)
    g2 = np.exp(-(d2 / 85.0) ** 1.5)
    core[:, :, 0] += 210.0 * g2 * 0.55
    core[:, :, 1] += 36.0 * g2 * 0.55
    core[:, :, 2] += 72.0 * g2 * 0.55
    cg2_out = Image.fromarray(np.clip(cg2_arr + core, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    # Crisp crimson-violet energy tendrils converging into the main singularity muzzle
    arc_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ad = ImageDraw.Draw(arc_layer)
    rng = np.random.default_rng(452)
    for _ in range(26):
        ang = rng.uniform(0, math.tau)
        r0 = rng.uniform(62, 108)
        r1 = rng.uniform(220, 440)
        p0 = (cx_s + math.cos(ang) * r0, cy_s + math.sin(ang) * r0)
        p1 = (cx_s + math.cos(ang) * r1, cy_s + math.sin(ang) * r1)
        ad.line([p0, p1], fill=(255, 95, 125, int(rng.integers(95, 195))), width=int(rng.integers(2, 4)))
    cg2_out.alpha_composite(arc_layer.filter(ImageFilter.GaussianBlur(radius=2.0)))
    cg2_out.alpha_composite(draw_rain_streaks((w, h), count=240, seed=455, color=(190, 215, 255), alpha_range=(24, 64)))
    cg2_final = add_optical_embers(cg2_out.convert("RGB"), count=75, seed=456, exclude_rect=(730, 350, 960, 560), radius_range=(2.5, 10.0))
    grade_rgb(cg2_final, contrast=1.08, vignette=0.28).save(CH4 / "cg_black_cannon_lock.jpg", "JPEG", quality=93, optimize=True)
    print("Built Chapter 4 scenes & CGs.")


def build_ch5_scenes_and_cgs():
    w, h = 1920, 1080
    yy, xx = np.mgrid[0:h, 0:w]
    storm_bg = Image.open(CH4 / "scarred_sakura_storm.jpg").convert("RGB")

    # 1. FINELY COMPOSED CG #3: Deflected Black-Flame Cannon Beam (ch05_008..014)
    # Kinetic tilted storm frame -> Crisp storm-lit Nagato on left -> Colossal diagonal black-crimson beam
    # ripping UP-RIGHT directly from her upper-right 41cm cannon barrel (875, 290) -> (1980, 15) with true tilted 3D shockwaves!
    cg3 = storm_bg.copy().rotate(2.2, resample=Image.Resampling.BICUBIC, expand=False).crop((36, 20, w - 36, h - 20)).resize((w, h), Image.Resampling.LANCZOS)
    cg3 = grade_rgb(cg3, brightness=0.80, contrast=1.18, vignette=0.34).convert("RGBA")
    nagato = Image.open(ROOT / "NagatoSpire2/images/ui/battle_rewards/changmen_painting.png").convert("RGBA")
    nagato.alpha_composite(Image.open(OUT / "face_angry.png").convert("RGBA"), (854, 428))
    n3 = np.asarray(nagato, dtype=np.float32)
    n3[:, :, 0] *= 0.90
    n3[:, :, 1] *= 0.80
    n3[:, :, 2] *= 0.92
    nw, nh = int(1799 * 0.68), int(1184 * 0.68)
    nagato_d = Image.fromarray(np.clip(n3, 0, 255).astype(np.uint8), "RGBA").resize((nw, nh), Image.Resampling.LANCZOS)
    cg3.alpha_composite(nagato_d, (25, 160))
    # Colossal diagonal black-crimson beam launching straight from her right upper turret muzzle (855, 315) to (1980, 35)!
    x0, y0, x1, y1 = 855.0, 315.0, 1980.0, 35.0
    vx, vy = x1 - x0, y1 - y0
    L = math.hypot(vx, vy)
    ux, uy = vx / L, vy / L
    proj = (xx - x0) * ux + (yy - y0) * uy
    perp = np.abs(-(xx - x0) * uy + (yy - y0) * ux)
    along = np.clip((proj + 45.0) / 140.0, 0.0, 1.0)
    bw = 36.0 + np.clip(proj / L, 0.0, 1.0) * 90.0
    beam_core = np.exp(-((perp / (bw * 0.42)) ** 2)) * along
    beam_mid = np.exp(-((perp / (bw * 1.05)) ** 2)) * along
    beam_halo = np.exp(-((perp / (bw * 2.4)) ** 2)) * along
    cg3_arr = np.asarray(cg3.convert("RGB"), dtype=np.float32)
    dark_band = np.exp(-(((perp - bw * 0.72) / (bw * 0.40)) ** 2)) * along * 0.68
    cg3_arr *= (1.0 - dark_band[:, :, None])
    beam_rgb = np.zeros((h, w, 3), dtype=np.float32)
    beam_rgb[:, :, 0] = 255.0 * (beam_core * 1.15 + beam_mid * 0.92 + beam_halo * 0.44)
    beam_rgb[:, :, 1] = 255.0 * (beam_core * 0.96 + beam_mid * 0.22 + beam_halo * 0.07)
    beam_rgb[:, :, 2] = 255.0 * (beam_core * 0.88 + beam_mid * 0.34 + beam_halo * 0.14)
    # Focused golden-crimson muzzle flash right at barrel deflection point (855, 315) — well clear of her face!
    muzzle = np.exp(-(((xx - x0) ** 2 + (yy - y0) ** 2) / (135.0 ** 2)))
    beam_rgb[:, :, 0] += 255.0 * muzzle * 0.90
    beam_rgb[:, :, 1] += 220.0 * muzzle * 0.72
    beam_rgb[:, :, 2] += 130.0 * muzzle * 0.48
    # True 3D-tilted elliptical shockwave rings aligned perpendicular to beam axis (ux, uy)!
    for t, rad, col_r in [(0.16, 125.0, (255, 224, 150)), (0.42, 185.0, (255, 92, 118)), (0.72, 245.0, (240, 58, 96))]:
        cx_r = x0 + vx * t
        cy_r = y0 + vy * t
        # Local coordinates aligned to beam axis
        la = (xx - cx_r) * ux + (yy - cy_r) * uy
        lp = -(xx - cx_r) * uy + (yy - cy_r) * ux
        r_ell = np.sqrt((la / (rad * 0.34)) ** 2 + (lp / rad) ** 2)
        ring_m = np.exp(-(((r_ell - 1.0) / 0.085) ** 2)) * 0.78
        beam_rgb[:, :, 0] += col_r[0] * ring_m
        beam_rgb[:, :, 1] += col_r[1] * ring_m
        beam_rgb[:, :, 2] += col_r[2] * ring_m
    cg3_out = Image.fromarray(np.clip(cg3_arr + beam_rgb, 0, 255).astype(np.uint8), "RGB").convert("RGBA")
    cg3_out.alpha_composite(draw_rain_streaks((w, h), count=210, seed=509, color=(210, 225, 255), alpha_range=(20, 56)))
    cg3_final = add_optical_embers(cg3_out.convert("RGB"), count=95, seed=508, palette=[(255, 226, 132), (255, 92, 96), (255, 168, 112)], exclude_rect=(520, 390, 740, 590), radius_range=(2.5, 10.5))
    grade_rgb(cg3_final, contrast=1.08, vignette=0.26).save(CH5 / "cg_cannon_deflect.jpg", "JPEG", quality=93, optimize=True)

    # 2. Vakuu Storm Courtroom — Smug (official vakuu_placeholder blended dramatically into the storm!)
    vk_smug = cover_resize(Image.open(STS2 / "images/ancients/vakuu_placeholder.png").convert("RGB"), focus=(0.5, 0.45))
    vk_smug = grade_rgb(vk_smug, brightness=0.96, contrast=1.14, color=1.06, tint=(1.04, 0.88, 1.12), vignette=0.38).convert("RGBA")
    vk_smug.alpha_composite(draw_rain_streaks((w, h), count=180, seed=528, color=(190, 185, 240), alpha_range=(20, 52)))
    vk_smug.convert("RGB").save(CH5 / "vakuu_trial_smug.jpg", "JPEG", quality=92, optimize=True)

    # 3. Vakuu Storm Courtroom — Furious Splitting Face + Golden Law-Shattering Rays! (ch05_049..064)
    vk_ang = cover_resize(Image.open(STS2 / "images/ancients/vakuu_angry.png").convert("RGB"), focus=(0.45, 0.38))
    vk_ang = grade_rgb(vk_ang, brightness=1.02, contrast=1.18, color=1.10, tint=(1.08, 0.90, 1.06), vignette=0.36)
    judg = np.zeros((h, w, 3), dtype=np.float32)
    jx0, jy0, jx1, jy1 = 240.0, 920.0, 1180.0, 240.0
    jl = math.hypot(jx1 - jx0, jy1 - jy0)
    jux, juy = (jx1 - jx0) / jl, (jy1 - jy0) / jl
    jperp = np.abs(-(xx - jx0) * juy + (yy - jy0) * jux)
    jray = np.exp(-((jperp / 160.0) ** 2)) * 0.45 + np.exp(-((jperp / 38.0) ** 2)) * 0.72
    judg[:, :, 0] = 255.0 * jray
    judg[:, :, 1] = 236.0 * jray
    judg[:, :, 2] = 175.0 * jray
    vk_ang_lit = add_linear(vk_ang, judg, 0.55)
    vk_ang_lit = add_optical_embers(vk_ang_lit, count=65, seed=555, palette=[(255, 232, 150), (255, 195, 115), (255, 110, 130)], radius_range=(2.5, 9.5))
    vk_ang_lit.save(CH5 / "vakuu_trial_angry.jpg", "JPEG", quality=92, optimize=True)

    # 4. FINELY COMPOSED CG #4: Pure Sakura「居合」Shattering the Whispering Earring & Pact! (ch05_071..080)
    # Nagato's peacefully closed-eye face stays 100% crisp & unobstructed while the blinding white-gold sakura crescent
    # sweeps gracefully ALONG her drawn katana level (y~560..600) cleanly cleaving the crimson Whispering Earring on the left!
    cg4 = grade_rgb(storm_bg.filter(ImageFilter.GaussianBlur(radius=3.2)), brightness=0.62, contrast=1.22, tint=(0.74, 0.80, 1.18), vignette=0.45).convert("RGBA")
    seal_gold = Image.open(ROOT / "NagatoSpire2/images/vfx/boss/nagato_divine_seal_ring.png").convert("RGBA").resize((960, 960), Image.Resampling.LANCZOS)
    sg = np.asarray(seal_gold, dtype=np.float32)
    sg[:, :, 0] = np.clip(sg[:, :, 0] * 1.18, 0, 255)
    sg[:, :, 1] = np.clip(sg[:, :, 1] * 1.12, 0, 255)
    sg[:, :, 2] = np.clip(sg[:, :, 2] * 1.05, 0, 255)
    sg[:, :, 3] *= 0.70
    cg4.alpha_composite(Image.fromarray(sg.astype(np.uint8), "RGBA"), (740, -18))
    iai_pose = Image.open(ROOT / "NagatoSpire2/images/vfx/iai/nagato_iai_pose_2.png").convert("RGBA")
    ih = 1020
    iw = int(round(iai_pose.width * (ih / iai_pose.height)))
    iai_pose = iai_pose.resize((iw, ih), Image.Resampling.LANCZOS)
    halo4 = np.zeros((h, w, 3), dtype=np.float32)
    hb = np.exp(-(((xx - 1220.0) / 480.0) ** 2 + ((yy - 460.0) / 420.0) ** 2))
    halo4[:, :, 0] = 255.0 * hb * 0.44
    halo4[:, :, 1] = 220.0 * hb * 0.40
    halo4[:, :, 2] = 232.0 * hb * 0.42
    cg4 = add_linear(cg4.convert("RGB"), halo4, 0.85).convert("RGBA")
    cg4.alpha_composite(iai_pose, (615, 58))
    # Crisp 165x165 Whispering Earring on left-mid (395, 560) cleanly split in two by the sweeping blade!
    ear_sz = 168
    ear = Image.open(STS2 / "images/relics/whispering_earring.png").convert("RGBA").resize((ear_sz, ear_sz), Image.Resampling.LANCZOS)
    ea_t = np.asarray(ear, dtype=np.uint8).copy()
    ea_b = np.asarray(ear, dtype=np.uint8).copy()
    ey, ex = np.mgrid[0:ear_sz, 0:ear_sz]
    cut_line = (ear_sz * 0.52) - (ex - ear_sz * 0.5) * 0.16
    ea_t[ey > cut_line, 3] = 0
    ea_b[ey <= cut_line, 3] = 0
    eglow = np.zeros((h, w, 4), dtype=np.uint8)
    eg_m = np.exp(-(((xx - 405.0) / 160.0) ** 2 + ((yy - 565.0) / 150.0) ** 2))
    eglow[:, :, 0] = 220
    eglow[:, :, 1] = 32
    eglow[:, :, 2] = 95
    eglow[:, :, 3] = (eg_m * 140).astype(np.uint8)
    cg4.alpha_composite(Image.fromarray(eglow, "RGBA"))
    cg4.alpha_composite(Image.fromarray(ea_t, "RGBA").rotate(12, expand=True), (298, 446))
    cg4.alpha_composite(Image.fromarray(ea_b, "RGBA").rotate(-14, expand=True), (336, 512))
    # Flying crimson crystal shards erupting from the cut point!
    shard_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shard_layer)
    rng_s = np.random.default_rng(574)
    for _ in range(18):
        ang = rng_s.uniform(0, math.tau)
        dist_s = rng_s.uniform(45, 195)
        sx = 405 + math.cos(ang) * dist_s
        sy = 565 + math.sin(ang) * dist_s
        sz = rng_s.uniform(6, 16)
        pts = [(sx + math.cos(ang) * sz * 1.4, sy + math.sin(ang) * sz * 1.4),
               (sx + math.cos(ang + 2.1) * sz * 0.7, sy + math.sin(ang + 2.1) * sz * 0.7),
               (sx + math.cos(ang - 2.1) * sz * 0.7, sy + math.sin(ang - 2.1) * sz * 0.7)]
        sd.polygon(pts, fill=(255, 68, 108, int(rng_s.integers(170, 245))))
    cg4.alpha_composite(shard_layer.filter(ImageFilter.GaussianBlur(radius=0.8)))
    # Razor-sharp white-gold-sakura crescent slash sweeping ALONG her katana draw level (y~565 on left -> 615 mid -> 510 right),
    # completely BELOW Nagato's serene face (y~280..410)!
    slash_y = 605.0 - (xx - 960.0) * 0.045 - 52.0 * np.cos(((xx - 960.0) / 960.0) * math.pi * 0.65) + 46.0
    # Wait: let's shape a clean graceful upward-curving crescent passing through (405, 565) & (1040, 585) & (1860, 505):
    t_x = (xx - 405.0) / 1455.0
    slash_y = 565.0 + 42.0 * np.sin(t_x * math.pi) - 60.0 * t_x
    sdist = np.abs(yy - slash_y)
    # Taper gently near right edge, blazing razor bright across blade & earring
    s_core = np.exp(-((sdist / 5.5) ** 2))
    s_sakura = np.exp(-((sdist / 26.0) ** 2))
    s_wide = np.exp(-((sdist / 88.0) ** 2))
    s_rgb = np.zeros((h, w, 3), dtype=np.float32)
    s_rgb[:, :, 0] = 255.0 * (s_core * 1.15 + s_sakura * 0.85 + s_wide * 0.30)
    s_rgb[:, :, 1] = 255.0 * (s_core * 1.12 + s_sakura * 0.68 + s_wide * 0.22)
    s_rgb[:, :, 2] = 255.0 * (s_core * 1.04 + s_sakura * 0.76 + s_wide * 0.28)
    # Starburst glint right where the blade splits the earring (405, 565)
    star = np.exp(-(((xx - 405.0) ** 2 + (yy - 565.0) ** 2) / (95.0 ** 2)))
    s_rgb[:, :, 0] += 255.0 * star * 0.90
    s_rgb[:, :, 1] += 248.0 * star * 0.86
    s_rgb[:, :, 2] += 240.0 * star * 0.84
    cg4_out = add_linear(cg4.convert("RGB"), s_rgb, 0.94)
    cg4_final = add_optical_embers(cg4_out, count=90, seed=573, palette=[(255, 252, 245), (255, 198, 220), (255, 232, 165)], exclude_rect=(1020, 210, 1400, 445), radius_range=(2.2, 8.5))
    grade_rgb(cg4_final, contrast=1.06, vignette=0.22).save(CH5 / "cg_iai_shatter.jpg", "JPEG", quality=93, optimize=True)

    # 5. Post-Pact Gentle Rain over Scarred Sakura (ch05_082..112)
    scarred_raw = cover_resize(Image.open(ROOT / "NagatoSpire2/images/backgrounds/sakura_tree_battle_scarred.png"))
    after_rain = grade_rgb(scarred_raw, brightness=0.68, contrast=1.08, color=0.64, tint=(0.82, 0.90, 1.14), vignette=0.30).convert("RGBA")
    after_rain.alpha_composite(draw_rain_streaks((w, h), count=135, seed=582, color=(190, 212, 242), alpha_range=(16, 44)))
    after_rain.convert("RGB").save(CH5 / "scarred_sakura_rain.jpg", "JPEG", quality=92, optimize=True)

    # 6. Golden Dawn Breaking Over Scarred Sakura (ch05_113..140 — White Velvet Box Reveal!)
    dawn_base = grade_rgb(scarred_raw, brightness=0.92, contrast=1.05, color=0.90, tint=(1.08, 0.98, 0.92), vignette=0.18)
    sun = np.exp(-(((xx - 960.0) / 680.0) ** 2 + ((yy - 40.0) / 480.0) ** 2))
    ray_angle = np.sin((xx - 960.0) / 115.0 + yy / 420.0) * 0.5 + 0.5
    dawn_glow = np.zeros((h, w, 3), dtype=np.float32)
    dmask = sun * (0.65 + 0.35 * ray_angle)
    dawn_glow[:, :, 0] = 255.0 * dmask * 0.58
    dawn_glow[:, :, 1] = 212.0 * dmask * 0.48
    dawn_glow[:, :, 2] = 162.0 * dmask * 0.34
    add_linear(dawn_base, dawn_glow, 0.90).save(CH5 / "scarred_sakura_dawn.jpg", "JPEG", quality=93, optimize=True)

    # 7. FINELY COMPOSED OATH MIRACLE BLOOM BACKGROUND: Pure White-Pink Radiant Sacred Sakura! (ch05_141..172)
    bloom_raw = cover_resize(Image.open(ROOT / "NagatoSpire2/images/backgrounds/sakura_tree.png"))
    bloom = grade_rgb(bloom_raw, brightness=1.10, contrast=1.04, color=0.92, tint=(1.04, 1.01, 1.02), vignette=0.10)
    hollow_glow = np.exp(-(((xx - 960.0) / 145.0) ** 2 + ((yy - 415.0) / 175.0) ** 2))
    canopy_sun = np.exp(-(((xx - 960.0) / 860.0) ** 2 + ((yy - 160.0) / 460.0) ** 2))
    b_arr = np.asarray(bloom, dtype=np.float32)
    veil_alpha = np.clip(hollow_glow * 0.92, 0.0, 0.94)
    b_arr[:, :, 0] = b_arr[:, :, 0] * (1.0 - veil_alpha) + 255.0 * veil_alpha
    b_arr[:, :, 1] = b_arr[:, :, 1] * (1.0 - veil_alpha) + 244.0 * veil_alpha
    b_arr[:, :, 2] = b_arr[:, :, 2] * (1.0 - veil_alpha) + 246.0 * veil_alpha
    b_arr[:, :, 0] = np.clip(b_arr[:, :, 0] + 62.0 * canopy_sun, 0, 255)
    b_arr[:, :, 1] = np.clip(b_arr[:, :, 1] + 52.0 * canopy_sun, 0, 255)
    b_arr[:, :, 2] = np.clip(b_arr[:, :, 2] + 48.0 * canopy_sun, 0, 255)
    bloom_out = Image.fromarray(b_arr.astype(np.uint8), "RGB")
    bloom_out = add_optical_embers(bloom_out, count=65, seed=590, palette=[(255, 250, 252), (255, 224, 236), (255, 240, 200)], radius_range=(3.5, 13.0), strength=0.72)
    bloom_out.save(CH5 / "sakura_oath_bloom.jpg", "JPEG", quality=93, optimize=True)

    # 8. FINELY COMPOSED EPILOGUE CG: Official Azur Lane Nagato Dawn Departure (bg_story_nagato4.png)! (ch05_180..189)
    epi_src = AZUR / "bg/bg_story_nagato4/bg_story_nagato4.png"
    epi = cover_resize(Image.open(epi_src).convert("RGB"))
    # Slight dreamy sunrise luminance lift & subtle warm golden bloom around edges
    epi_blur = epi.filter(ImageFilter.GaussianBlur(radius=14.0))
    epi_bloom = add_screen(epi, epi_blur, strength=0.22)
    epi_final = grade_rgb(epi_bloom, brightness=1.03, contrast=1.05, color=1.06, tint=(1.02, 1.00, 0.99), vignette=0.12)
    epi_final.save(CH5 / "cg_oath_epilogue.jpg", "JPEG", quality=94, optimize=True)
    print("Built Chapter 5 scenes & CGs.")


def build_oath_ceremony_assets_and_props():
    # 1. Ivory-white velvet ringbox_closed.png & ringbox_open.png (re-graded cleanly from JanusSpire2's painterly boxes!)
    def convert_velvet_box(src_path: Path, dst_path: Path, is_open: bool):
        rb = Image.open(src_path).convert("RGBA").resize((360, 360), Image.Resampling.LANCZOS)
        arr = np.asarray(rb, dtype=np.float32)
        r, g, b, a = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2], arr[:, :, 3]
        # Identify navy velvet (blue noticeably dominant over red, not bright white diamond/silver ring)
        lum = 0.299 * r + 0.587 * g + 0.114 * b
        is_gold = (r > b + 28) & (g > b + 10)
        is_ring = is_open & (lum > 145) & (np.abs(r - b) < 42)
        is_velvet = (a > 18) & (~is_gold) & (~is_ring)
        if is_open:
            # Make exterior ivory-white velvet & inner ring cushion deep sakura-crimson velvet!
            # Outer walls/lid have higher blue-grey value; deep cushion sits around center-bottom & inner lid
            # Actually making the whole box warm pearl-ivory with rich sakura-rose interior tint looks super classy!
            ivory = np.clip(lum * 1.25 + 116.0, 0, 250)
            arr[is_velvet, 0] = np.clip(ivory[is_velvet] * 1.01, 0, 255)
            arr[is_velvet, 1] = np.clip(ivory[is_velvet] * 0.975, 0, 255)
            arr[is_velvet, 2] = np.clip(ivory[is_velvet] * 0.955, 0, 255)
            # Warm gold lettering on inner lid stays golden & legible by deepening gold slightly
            arr[is_gold, 0] = np.clip(arr[is_gold, 0] * 0.92, 0, 255)
            arr[is_gold, 1] = np.clip(arr[is_gold, 1] * 0.78, 0, 255)
            arr[is_gold, 2] = np.clip(arr[is_gold, 2] * 0.50, 0, 255)
        else:
            ivory = np.clip(lum * 1.20 + 118.0, 0, 252)
            arr[is_velvet, 0] = np.clip(ivory[is_velvet] * 1.01, 0, 255)
            arr[is_velvet, 1] = np.clip(ivory[is_velvet] * 0.985, 0, 255)
            arr[is_velvet, 2] = np.clip(ivory[is_velvet] * 0.96, 0, 255)
        Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA").save(dst_path)

    convert_velvet_box(JANUS_STORY / "chapter05/ringbox_closed.png", CH5 / "ringbox_closed.png", is_open=False)
    convert_velvet_box(JANUS_STORY / "chapter05/ringbox_open.png", CH5 / "ringbox_open.png", is_open=True)

    # 2. Copy & warm-sakura tint Oath hand, ring, light rays, veil, burst
    shutil.copy2(JANUS_STORY / "chapter05/oath_hand.png", CH5 / "oath_hand.png")
    shutil.copy2(JANUS_STORY / "chapter05/oath_ring.png", CH5 / "oath_ring.png")
    for fname, tint in [
        ("oath_light_rays.png", (1.06, 0.94, 0.92)),
        ("oath_veil.png", (1.06, 0.95, 0.97)),
        ("oath_light_burst.png", (1.06, 0.95, 0.92)),
    ]:
        src = JANUS_STORY / "chapter05" / fname
        im = Image.open(src).convert("RGBA")
        arr = np.asarray(im, dtype=np.float32)
        arr[:, :, 0] = np.clip(arr[:, :, 0] * tint[0], 0, 255)
        arr[:, :, 1] = np.clip(arr[:, :, 1] * tint[1], 0, 255)
        arr[:, :, 2] = np.clip(arr[:, :, 2] * tint[2], 0, 255)
        Image.fromarray(arr.astype(np.uint8), "RGBA").save(CH5 / fname)

    # 3. Craft 4 silky-smooth painterly White-Sakura & Pale-Blush Petals + soft bokeh blur variants!
    def draw_sakura_petal(idx: int, tilt_deg: float, tint_rgb, size=128):
        ss = size * 2  # 2x supersampling for silky anti-aliased edges
        yy, xx = np.mgrid[0:ss, 0:ss]
        cx, cy = ss * 0.5, ss * 0.52
        nx = (xx - cx) / (ss * 0.28)
        ny = (yy - cy) / (ss * 0.36)
        # Smooth organic sakura petal implicit field:
        # Rounded heart-like ovoid narrowed softly at base (ny=+1), smoothly lobing at top (ny=-0.75) with delicate notch
        taper = np.clip(1.0 - 0.34 * ny - 0.14 * ny * ny, 0.25, 1.35)
        u = nx / taper
        # Smooth rounded lobes at top via gentle y-lift near center x=0 for upper half (ny < 0)
        notch = 0.34 * np.exp(-((nx / 0.22) ** 2)) * np.clip(-ny, 0.0, 1.0)
        v = ny - notch * 0.95
        r2 = u * u + v * v
        # Crisp anti-aliased signed distance inside smooth unit contour r2 <= 0.82
        sdf = 0.90 - np.sqrt(r2 + 1e-6)
        alpha = np.clip(sdf * 16.0, 0.0, 1.0)
        grad = np.clip((ny + 0.85) / 1.75, 0.0, 1.0)
        vein = np.exp(-((nx / 0.12) ** 2)) * 0.10 * (1.0 - grad * 0.5)
        arr = np.zeros((ss, ss, 4), dtype=np.float32)
        arr[:, :, 0] = 255.0 - (255.0 - tint_rgb[0]) * grad * 0.55
        arr[:, :, 1] = 255.0 - (255.0 - tint_rgb[1]) * grad * 0.62 - vein * 16.0
        arr[:, :, 2] = 255.0 - (255.0 - tint_rgb[2]) * grad * 0.52
        arr[:, :, 3] = alpha * 244.0
        petal = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
        petal = petal.rotate(tilt_deg, resample=Image.Resampling.BICUBIC, expand=False)
        petal = petal.resize((size, size), Image.Resampling.LANCZOS)
        petal.save(CH5 / f"oath_petal_{idx}.png")
        petal.filter(ImageFilter.GaussianBlur(radius=4.8)).save(CH5 / f"oath_petal_{idx}_blur.png")

    draw_sakura_petal(1, -22, (255, 224, 236))
    draw_sakura_petal(2, 18, (255, 238, 245))
    draw_sakura_petal(3, -44, (255, 208, 225))
    draw_sakura_petal(4, 34, (255, 246, 248))

    # 4. Copy Oath Audio into NagatoSpire2/audio/story/chapter05/
    for af in ("bgm_oath.ogg", "sfx_oath_ring.ogg", "sfx_oath_bell.ogg"):
        shutil.copy2(JANUS_AUDIO5 / af, AUDIO5 / af)

    # 5. Build New Story Props (Shattered Earring, Control Seal Cards, Iai Blade)
    # Shattered Whispering Earring prop
    ear = Image.open(STS2 / "images/relics/whispering_earring.png").convert("RGBA").resize((240, 240), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (280, 280), (0, 0, 0, 0))
    ea_t = np.asarray(ear, dtype=np.uint8).copy()
    ea_b = np.asarray(ear, dtype=np.uint8).copy()
    ey, ex = np.mgrid[0:240, 0:240]
    cut = 124 - (ex - 120) * 0.25
    ea_t[ey > cut, 3] = 0
    ea_b[ey <= cut, 3] = 0
    canvas.alpha_composite(Image.fromarray(ea_t, "RGBA").rotate(8, expand=False), (10, 8))
    canvas.alpha_composite(Image.fromarray(ea_b, "RGBA").rotate(-10, expand=False), (30, 32))
    # Bright white-gold katana fracture line across split
    cd = ImageDraw.Draw(canvas)
    cd.line([(24, 168), (256, 108)], fill=(255, 248, 225, 235), width=5)
    canvas.save(PROPS / "shattered_earring.png")

    # Framed crisp card-art props for Commander's Control Seals & Nagato's Iai
    def make_framed_prop(card_file: str, dst_name: str, border_col=(235, 192, 118, 255)):
        src = ROOT / "NagatoSpire2/images/cards" / card_file
        im = Image.open(src).convert("RGBA").resize((240, 184), Image.Resampling.LANCZOS)
        c = Image.new("RGBA", (280, 280), (0, 0, 0, 0))
        d = ImageDraw.Draw(c)
        d.rounded_rectangle([12, 40, 268, 240], radius=14, fill=(28, 16, 24, 238), outline=border_col, width=5)
        c.alpha_composite(im, (20, 48))
        c.save(PROPS / dst_name)

    make_framed_prop("Ofuda.png", "ofuda_seal.png", (165, 212, 255, 255))
    make_framed_prop("TideExchange.png", "tide_reverse.png", (150, 215, 255, 255))
    make_framed_prop("Iai.png", "iai_blade.png", (255, 226, 175, 255))
    print("Built Oath ceremony assets, audio, and Ch4-5 props.")


if __name__ == "__main__":
    build_new_faces()
    build_ch4_scenes_and_cgs()
    build_ch5_scenes_and_cgs()
    build_oath_ceremony_assets_and_props()
    print("ALL CHAPTER 4 & 5 STORY ASSETS BUILT SUCCESSFULLY!")
