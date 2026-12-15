"""Offline chapter voice generation for NagatoSpire2 using local Azur Lane LoRA TTS.

WAV masters & metadata stay in temp/story/voice; only mono 32kHz Ogg/Vorbis ships in NagatoSpire2/audio/story/.
Existing successful segments are reused automatically so interrupted batches resume cleanly.
"""
import argparse
import json
import sys
from math import gcd
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("--lora-root", default="D:/GitClone/LoRA")
parser.add_argument("--chapter", nargs="+", default=["chapter01", "chapter02", "chapter03"])
parser.add_argument("--steps", type=int, default=40)
args = parser.parse_args()

LORA_ROOT = Path(args.lora_root)
sys.path.insert(0, str(LORA_ROOT))

REF_DIR = ROOT / "temp/story/references"
REF_DIR.mkdir(parents=True, exist_ok=True)


def ensure_ref_wav(src_mp3: Path, dst_wav: Path):
    if dst_wav.exists():
        return
    data, sr = sf.read(src_mp3, dtype="float32", always_2d=True)
    data = data.mean(axis=1)
    if sr != 48000:
        g = gcd(sr, 48000)
        data = resample_poly(data, 48000 // g, sr // g)
    peak = float(np.max(np.abs(data)))
    if peak > 0.92:
        data = data * (0.92 / peak)
    sf.write(dst_wav, data, 48000, subtype="PCM_16")


ensure_ref_wav(ROOT / "FMOD/Assets/Nagato_character_select.mp3", REF_DIR / "nagato_dignified.wav")
ensure_ref_wav(ROOT / "FMOD/Assets/Nagato_opensfx.mp3", REF_DIR / "nagato_battle.wav")
ensure_ref_wav(ROOT / "FMOD/Assets/Nagato_deathsfx.mp3", REF_DIR / "nagato_vulnerable.wav")

REF_MAP = {
    "default": str(LORA_ROOT / "voices/azurlane-references/al-ship-30505-ja.flac"),
    "dignified": str(REF_DIR / "nagato_dignified.wav"),
    "battle": str(REF_DIR / "nagato_battle.wav"),
    "vulnerable": str(REF_DIR / "nagato_vulnerable.wav"),
    "corrupted": str(LORA_ROOT / "voices/azurlane-references/al-ship-970506-ja.flac"),
}

from app import AzurLaneTTS
from irodori_tts.inference_runtime import SamplingRequest, save_wav

tts = AzurLaneTTS()
tts._load()

for chapter_name in args.chapter:
    chapter_path = ROOT / f"NagatoSpire2/story/{chapter_name}.json"
    chapter = json.loads(chapter_path.read_text(encoding="utf-8"))
    master = ROOT / f"temp/story/voice/{chapter_name}"
    out = ROOT / f"NagatoSpire2/audio/story/{chapter_name}"
    master.mkdir(parents=True, exist_ok=True)
    out.mkdir(parents=True, exist_ok=True)
    report = []
    chap_num = int("".join(c for c in chapter_name if c.isdigit()) or "1")
    base_seed = 30500 + chap_num * 1000

    for i, line in enumerate(chapter["lines"]):
        if "voice" not in line:
            continue
        lid = line["id"]
        wav = master / f"{lid}.wav"
        info = wav.with_suffix(".json")
        synth_text = line.get("voice_text") or line["text"]["jpn"]
        caption = line.get("caption", "")
        ref_key = line.get("voice_reference", "default")
        if ref_key not in REF_MAP:
            raise ValueError(f"Unknown voice_reference: {ref_key}")
        ref_wav = REF_MAP[ref_key]
        prev = json.loads(info.read_text(encoding="utf-8")) if info.exists() else {}

        needs_synth = (
            not wav.exists()
            or prev.get("synth_text") != synth_text
            or prev.get("caption") != caption
            or prev.get("voice_reference") != ref_key
        )
        if needs_synth:
            print(f"GENERATING {lid} [{ref_key}/{line.get('voice_style','')}]: {synth_text}", flush=True)
            req = SamplingRequest(
                text=synth_text,
                caption=caption or None,
                ref_wav=ref_wav,
                lora_adapter=str(LORA_ROOT / "models/azurlane/adapter"),
                num_steps=args.steps,
                seed=base_seed + i,
                num_candidates=1,
                decode_mode="sequential",
            )
            res = tts.runtime.synthesize(req, log_fn=lambda msg: None)
            save_wav(wav, res.audio, res.sample_rate)
            info.write_text(
                json.dumps(
                    {
                        "id": lid,
                        "synth_text": synth_text,
                        "display_jpn": line["text"]["jpn"],
                        "caption": caption,
                        "voice_reference": ref_key,
                        "ref_wav": ref_wav,
                        "seed": res.used_seed,
                        "steps": args.steps,
                        "voice": "al-ship-30505-ja",
                        "sample_rate": res.sample_rate,
                    },
                    ensure_ascii=False,
                    indent=2,
                ),
                encoding="utf-8",
            )

        data, sr = sf.read(wav, dtype="float32", always_2d=True)
        data = data.mean(axis=1)
        if len(data) < sr * 0.3 or not np.isfinite(data).all() or np.max(np.abs(data)) < 0.001:
            raise RuntimeError(f"Invalid/silent audio: {wav}")

        active = np.flatnonzero(np.abs(data) > 0.0012)
        if len(active):
            start = max(0, active[0] - int(sr * 0.25))
            if start < int(sr * 0.65):
                start = 0
            data = data[start : min(len(data), active[-1] + int(sr * 0.32))]

        peak = float(np.max(np.abs(data)))
        if peak > 0.94:
            data = data * (0.94 / peak)

        # Resample 48kHz -> 32kHz mono Ogg Vorbis (exact JanusSpire2 shipping format)
        if sr != 32000:
            g = gcd(sr, 32000)
            data = resample_poly(data, 32000 // g, sr // g)

        dest = out / line["voice"]
        partial = dest.with_suffix(".ogg.partial")
        with sf.SoundFile(partial, "w", samplerate=32000, channels=1, format="OGG", subtype="VORBIS") as stream:
            for pos in range(0, len(data), 4096):
                stream.write(data[pos : pos + 4096])
        if sf.info(partial).frames != len(data):
            raise RuntimeError(f"Incomplete Vorbis file: {partial}")
        partial.replace(dest)

        secs = round(len(data) / 32000.0, 3)
        line["voice_seconds"] = secs
        report.append({"id": lid, "seconds": secs, "bytes": dest.stat().st_size, "peak": round(peak, 4), "text": synth_text})
        chapter_path.write_text(json.dumps(chapter, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"READY {lid}: {secs}s ({dest.stat().st_size}B)", flush=True)

    (master / "report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(
        f"COMPLETE {chapter_name}: {len(report)} segments; {sum(x['seconds'] for x in report):.2f}s; {sum(x['bytes'] for x in report)}B",
        flush=True,
    )
