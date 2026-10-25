"""Build/verify the seamless 420px Nagato liquid-sakura animated WebP.

Illustration and petal textures are built-in-imagegen assets. This script only
resamples, animates/composites those assets and encodes the delivery format.
Inspired by the read-only Janus feather and Tashkent snow animation builders.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import math
import random
import struct
import time
from dataclasses import dataclass
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, _webp

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "art_sources/mod_image_sakura_20261024"
FINAL = ROOT / "NagatoSpire2/mod_image.webp"
SIZE, SCALE, LIMIT = 420, 2, 1_000_000
TAU = 2 * math.pi


@dataclass(frozen=True)
class Petal:
    x: float
    phase: float
    height: int
    alpha: float
    sway: float
    wobble: float
    sprite: int
    spin: int


def smooth(value: float) -> float:
    value = max(0., min(1., value))
    return value * value * (3. - 2. * value)


class SakuraLoop:
    def __init__(self, duration_ms: int, fps: int, quality: int, count: int) -> None:
        self.duration_ms, self.fps = duration_ms, fps
        self.source = Image.open(ASSETS / "base_master.png").convert("RGB").resize((SIZE, SIZE), Image.Resampling.LANCZOS)
        stream = io.BytesIO()
        self.source.save(stream, format="WEBP", quality=quality, method=6)
        self.base_bitstream = stream.getvalue()
        self.base = Image.open(io.BytesIO(self.base_bitstream)).convert("RGB")
        sheet = Image.open(ASSETS / "petals_master.png").convert("RGBA")
        assert sheet.getchannel("A").getextrema() == (0, 255), "Petal sheet must have real transparency"
        self.sprites = []
        for row in range(2):
            for col in range(2):
                tile = sheet.crop((col * sheet.width//2, row * sheet.height//2,
                                   (col+1)*sheet.width//2, (row+1)*sheet.height//2))
                bounds = tile.getchannel("A").point(lambda a: 255 if a > 12 else 0).getbbox()
                assert bounds
                self.sprites.append(tile.crop(bounds))
        rng = random.Random(10241927)
        self.petals = []
        for index in range(count):
            depth = index / count
            height = rng.randint(4, 6) if depth < .32 else rng.randint(8, 12) if depth < .82 else rng.randint(16, 20)
            self.petals.append(Petal(rng.uniform(8, 412), (index+rng.random())/count,
                                    height, rng.uniform(.50, .70) if depth < .32 else rng.uniform(.72, .94),
                                    rng.uniform(10, 26), rng.random()*TAU, index % 4, 1 if index%3 else -1))
        self.glitter = [(rng.uniform(0,SIZE), rng.random(), rng.uniform(.55,1.1), rng.random()*TAU) for _ in range(8)]
        self.cache: dict[tuple, Image.Image] = {}

    def transformed(self, petal: Petal, q: float) -> Image.Image:
        wave = TAU*q + petal.wobble
        angle = round((math.degrees(petal.wobble) + petal.spin*360*q + 17*math.sin(wave))*2)/2
        # Side-on/back/front tumbling gives a slow suspended-in-liquid feeling.
        squash = round((.22 + .78*abs(math.cos(wave)))*25)/25
        key = (petal.sprite, petal.height, angle % 360, squash)
        if key not in self.cache:
            source = self.sprites[petal.sprite]
            height = petal.height*SCALE
            width = max(2, round(source.width/source.height*height*squash))
            self.cache[key] = source.resize((width,height),Image.Resampling.LANCZOS).rotate(
                angle, resample=Image.Resampling.BICUBIC, expand=True)
        return self.cache[key]

    def frame(self, timestamp_ms: float) -> Image.Image:
        u = (timestamp_ms % self.duration_ms)/self.duration_ms
        edge = min(u,1-u)*self.duration_ms/1000
        # A brief, smooth settling interval makes the encoded endpoints exactly
        # the canonical lossy base. The illustration itself never fades or moves.
        edge_guard = 1/self.fps + 1e-7
        opacity = smooth((edge-edge_guard)/.22)
        if opacity == 0:
            return self.base.copy()
        layer = Image.new("RGBA", (SIZE*SCALE,SIZE*SCALE))
        for petal in self.petals:
            q = (u + petal.phase) % 1
            wave = TAU*q + petal.wobble
            x = petal.x + petal.sway*math.sin(wave) + 4*math.sin(2*wave)
            y = -34 + (SIZE+68)*q + 5*math.sin(wave)
            distance = ((x-202)/(53+petal.height))**2 + ((y-200)/(44+petal.height))**2
            face_fade = .16 + .84*smooth(distance-.15)
            alpha = petal.alpha*opacity*face_fade*(.91+.09*math.cos(2*wave))
            sprite = self.transformed(petal,q).copy()
            sprite.putalpha(sprite.getchannel("A").point(lambda a: round(a*alpha)))
            left, top = round(x*SCALE-sprite.width/2), round(y*SCALE-sprite.height/2)
            layer.alpha_composite(sprite,(left,top))
        draw = ImageDraw.Draw(layer)
        for x0, phase, radius, wobble in self.glitter:
            q = (u+phase)%1
            x = x0+9*math.sin(TAU*q+wobble)
            y = -10+(SIZE+20)*q
            clear_face = smooth(((x-202)/65)**2+((y-200)/55)**2-.3)
            alpha = round(opacity*clear_face*(110+75*math.cos(TAU*q+wobble)**8))
            radius *= SCALE
            cx,cy=x*SCALE,y*SCALE
            draw.ellipse((cx-radius,cy-radius,cx+radius,cy+radius),fill=(255,226,205,alpha))
        layer = layer.resize((SIZE,SIZE),Image.Resampling.LANCZOS)
        return Image.alpha_composite(self.base.convert("RGBA"),layer).convert("RGB")


def riff_chunks(data: bytes):
    offset = 12
    while offset+8 <= len(data):
        tag,length = data[offset:offset+4],struct.unpack_from("<I",data,offset+4)[0]
        end=offset+8+length+(length&1)
        yield tag,data[offset+8:offset+8+length],data[offset:end]
        offset=end
    assert offset == len(data)


def reuse_lossy_base(animation: bytes, static: bytes) -> bytes:
    # All later lossless delta frames were encoded against these exact decoded
    # pixels. Reuse their original VP8 keyframe, rather than a larger VP8L copy.
    source=static[12:]
    assert source[:4] == b"VP8 "
    chunks,replaced=[],False
    for tag,payload,raw in riff_chunks(animation):
        if tag == b"ANMF" and not replaced:
            header=payload[:16]
            assert int.from_bytes(header[0:3],"little")==0 and int.from_bytes(header[3:6],"little")==0
            assert int.from_bytes(header[6:9],"little")+1==SIZE and int.from_bytes(header[9:12],"little")+1==SIZE
            payload=header+source
            chunks.append(tag+struct.pack("<I",len(payload))+payload+(b"\0" if len(payload)&1 else b""))
            replaced=True
        else:
            chunks.append(raw)
    assert replaced
    payload=b"WEBP"+b"".join(chunks)
    return b"RIFF"+struct.pack("<I",len(payload))+payload


def inspect(path: Path) -> dict:
    data=path.read_bytes()
    assert data[:4]==b"RIFF" and data[8:12]==b"WEBP"
    assert struct.unpack_from("<I",data,4)[0]+8==len(data)
    durations,lossy,lossless=[],0,0
    for tag,payload,_ in riff_chunks(data):
        if tag != b"ANMF":
            continue
        durations.append(int.from_bytes(payload[12:15],"little"))
        offset=16
        while offset+8<=len(payload):
            subtag=payload[offset:offset+4]
            length=struct.unpack_from("<I",payload,offset+4)[0]
            lossy+=subtag==b"VP8 "
            lossless+=subtag==b"VP8L"
            offset+=8+length+(length&1)
    return dict(frames=len(durations),duration_ms=sum(durations),frame_durations_ms=sorted(set(durations)),
                lossy_frames=lossy,lossless_delta_frames=lossless,bytes=len(data))


def validate(loop: SakuraLoop, path: Path, timestamps: list[int], frames: list[Image.Image] | None=None) -> dict:
    info=inspect(path)
    assert info["duration_ms"]==loop.duration_ms and info["lossy_frames"]==1
    image=Image.open(path)
    assert image.size==(SIZE,SIZE) and image.info.get("loop")==0
    assert loop.frame(0).tobytes()==loop.frame(loop.duration_ms).tobytes()
    first=previous=None
    steps,unique=[],set()
    timestamp=0
    for index in range(image.n_frames):
        image.seek(index)
        actual=image.convert("RGB")
        source_index=min(range(len(timestamps)-1),key=lambda j: abs(timestamps[j]-timestamp))
        expected=frames[source_index] if frames is not None else loop.frame(timestamps[source_index])
        assert actual.tobytes()==expected.tobytes(),f"Decoded pixels differ at {index} ({timestamp}ms)"
        unique.add(hashlib.sha256(actual.tobytes()).digest())
        array=np.asarray(actual,dtype=np.int16)
        if first is None:
            first=array
        if previous is not None:
            steps.append(float(np.abs(array-previous).mean()))
        previous=array
        timestamp+=image.info["duration"]
    assert timestamp==loop.duration_ms
    assert np.array_equal(first,previous),"Decoded first and last frames must be identical"
    assert len(unique)>=image.n_frames-1,"Do not inflate FPS using repeated frames"
    source=np.asarray(loop.source,dtype=np.float64)
    base=np.asarray(loop.base,dtype=np.float64)
    def psnr(a,b):
        error=float(((a-b)**2).mean())
        return round(10*math.log10(255**2/max(error,1e-12)),2)
    return {**info,"width":SIZE,"height":SIZE,"loop":0,"decoded_unique_frames":len(unique),
            "effective_fps":round(image.n_frames/(loop.duration_ms/1000),3),
            "unique_fps":round(len(unique)/(loop.duration_ms/1000),3),
            "first_last_decoded_identical":True,"source_periodic_endpoints_identical":True,
            "all_decoded_pixels_match_canonical_composite":True,"base_psnr_db":psnr(source,base),
            "base_face_psnr_db":psnr(source[155:248,145:256],base[155:248,145:256]),
            "mean_frame_difference":round(float(np.mean(steps)),5),
            "loop_seam_difference":0.0}


def main() -> None:
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--fps",type=int,default=30)
    parser.add_argument("--duration",type=float,default=5.)
    parser.add_argument("--quality",type=int,default=96)
    parser.add_argument("--particles",type=int,default=22)
    parser.add_argument("--method",type=int,choices=range(7),default=4)
    parser.add_argument("--output",type=Path,default=FINAL)
    parser.add_argument("--preview-only",action="store_true")
    parser.add_argument("--validate-existing",type=Path)
    args=parser.parse_args()
    assert 5<=args.duration<=8 and 15<=args.fps<=90 and 12<=args.particles<=40
    duration_ms=round(args.duration*1000)
    count=round(args.fps*args.duration)
    timestamps=[round(i*duration_ms/count) for i in range(count+1)]
    assert min(b-a for a,b in zip(timestamps,timestamps[1:]))>10
    loop=SakuraLoop(duration_ms,args.fps,args.quality,args.particles)
    ASSETS.mkdir(parents=True,exist_ok=True)
    if args.validate_existing:
        print(json.dumps(validate(loop,args.validate_existing,timestamps),indent=2),flush=True)
        return
    sheet=Image.new("RGB",(SIZE*3,SIZE*2))
    for i in range(6):
        sheet.paste(loop.frame(i*duration_ms/6),((i%3)*SIZE,(i//3)*SIZE))
    sheet.save(ASSETS/"contact_sheet.png")
    loop.source.save(ASSETS/"base_420.png")
    loop.frame(1800).save(ASSETS/"preview.png")
    if args.preview_only:
        return
    frames=[]
    print(f"Rendering {count} frames, {args.fps}fps, {duration_ms}ms, {len(loop.petals)} petals",flush=True)
    for i,stamp in enumerate(timestamps[:-1]):
        frames.append(loop.frame(stamp))
        if i%90==0:
            print(f"  rendered {i}/{count}",flush=True)
    print("Encoding stable Q%d lossy base + lossless motion patches"%args.quality,flush=True)
    start=time.monotonic()
    encoder=_webp.WebPAnimEncoder((SIZE,SIZE),0,0,True,9,17,False,False)
    for i,frame in enumerate(frames):
        encoder.add(frame.convert("RGBA").getim(),timestamps[i],True,80,100,args.method)
        if i%30==0:
            print(f"  encoded {i}/{count}, {time.monotonic()-start:.1f}s",flush=True)
    encoder.add(None,duration_ms,True,80,100,0)
    encoded=reuse_lossy_base(encoder.assemble("","",""),loop.base_bitstream)
    if args.output.resolve()==FINAL.resolve() and len(encoded)>=LIMIT:
        raise ValueError(f"{len(encoded)} bytes exceeds strict {LIMIT}-byte limit; final not overwritten")
    args.output.parent.mkdir(parents=True,exist_ok=True)
    args.output.write_bytes(encoded)
    metrics={"quality":args.quality,"requested_fps":args.fps,"petals":args.particles,"glitter":len(loop.glitter),
             "method":args.method,"encoding_seconds":round(time.monotonic()-start,2),
             "compression":"one Q%d lossy VP8 base; lossless incremental motion to keep background stable"%args.quality,
             **validate(loop,args.output,timestamps,frames)}
    report=ASSETS/"final_metrics.json" if args.output.resolve()==FINAL.resolve() else args.output.with_suffix(".metrics.json")
    report.write_text(json.dumps(metrics,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(metrics,indent=2),flush=True)


if __name__=="__main__":
    main()
