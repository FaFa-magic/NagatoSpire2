shader_type canvas_item;
render_mode unshaded;

uniform sampler2D portrait : source_color, filter_linear, repeat_disable;
uniform sampler2D lashes : source_color, filter_linear, repeat_disable;
uniform sampler2D palm : source_color, filter_linear, repeat_disable;
uniform float age;
uniform float decision;

float noise1(float n) {
    vec3 t = fract(n * vec3(.1381, .1137, .1521));
    t += dot(t.yzx, t.zxy + 45.31);
    return fract((t.x + t.z) * t.y);
}

vec2 rot(vec2 p, float angle) {
    float s = sin(angle);
    float c = cos(angle);
    return vec2(p.x * c - p.y * s, p.x * s + p.y * c);
}

float wave(float t, float period) {
    return sin(t * TAU / period);
}

uniform vec3 lacquer;
uniform vec3 silk;
uniform float chapter;

float paper_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f *= f * (3. - 2. * f);
    float h = i.x + 163. * i.y;
    return mix(mix(noise1(h), noise1(h + 1.), f.x), mix(noise1(h + 163.), noise1(h + 164.), f.x), f.y);
}

float brush(vec2 p) {
    return .53 * paper_noise(p) + .3 * paper_noise(p * 2.17 + 2.) + .17 * paper_noise(p * 6.3);
}

vec3 moon(vec2 v, float radius, float phase, float age_ink) {
    float wobble = sin(phase * TAU * 3. + .3 * chapter) * 1.8;
    float d = radius - 360. + wobble;
    float haze = exp(-abs(d) / 135.);
    float radiance = 1. - smoothstep(-1., 1., d);
    float rim = .5 + .5 * sin(phase * TAU - .47 * chapter + .6);
    float ragged = paper_noise(vec2(phase * 140., 31. + d * .55));
    float edge = (.5 + ragged) * (.52 + .48 * rim);
    float breadth = 4. + 27. * rim;
    float outer = 1. - smoothstep(-2., 2., d + 1.9 * ragged);
    float inner = smoothstep(-breadth - 1., -breadth + 2., d + 5. * ragged);
    float rough = paper_noise(vec2(phase * 19., d * 1.37));
    float ring = outer * inner * smoothstep(.22, .63, rough + .25 * edge);
    float gilt = exp(-abs(d) * .54) + .71 * exp(-abs(d + 4. * ragged + breadth * .87) * .94);
    float wisp = 1. - smoothstep(.0, 2., abs(d - 9. + 4.2 * sin(phase * TAU * 2.)));
    float grain = brush(v * .013 + vec2(age_ink * .027, 1.8));
    vec3 tint = mix(lacquer, silk, .15 + .58 * grain);
    vec3 globe = tint * (radiance * (.23 + .28 * grain) + haze * (.08 + .31 * edge));
    vec3 foil = mix(vec3(1., .71, .36), vec3(1., .95, .72), ragged);
    return globe + foil * edge * (.49 * ring + .76 * gilt + wisp * .59) + silk * .16 * exp(-.048 * abs(d));
}

vec3 firmament(vec2 point, float exposure) {
    float cut = smoothstep(.5, 1.36, decision) - smoothstep(1.68, 2.26, decision);
    float time = age + .31 * smoothstep(.7, 1.87, decision);
    vec2 p = point;
    float horizon = p.y - 548.;
    float water = max(.0, horizon);
    float current = 0.;
    float crest = .0;
    if (water > .0) {
        vec2 ripple = vec2(p.x * .014, 54. * log(1. + .079 * water));
        current = paper_noise(ripple + time * vec2(.27, -1.07)) - .5;
        float small = paper_noise(vec2(p.x * .038 - time * .3, water * .56 + .82 * time));
        p.y -= 2. * water + (.66 * current + .27 * small) * (8. + water * .46);
        p.x += (.21 * current - .08 * small) * water;
        crest = smoothstep(.26, .63, current + small * .27);
    }
    vec2 v = p - vec2(960., 337.);
    float radius = length(v);
    float phase = atan(v.y, v.x) / TAU;
    float far = smoothstep(160., 430., radius);
    float px = max(.85, min(1.55, fwidth(radius) * .67));
    float shutter = 1. - pow(1. - exposure, 2.3);
    float cloud = brush(p * vec2(.0049, .013) + vec2(.023 * time, chapter * 4.)) * .9;
    float down = smoothstep(172., 565., p.y);
    vec3 col = vec3(.021, .025, .071) + lacquer * (.064 + cloud * (.18 + .69 * down));
    col += moon(v, radius, phase, time);
    col += silk * (.21 * cloud + .18) * exp(-abs(p.y - 544.) * .016);
    float eddy = smoothstep(.84, 1.9, decision);
    for (int i = 0; i < 3; i++) {
        float stride = 5.45 + float(i) * 4.1;
        float j = radius / stride;
        float key = floor(j) + 381. * float(i);
        float k = noise1(key + 14.);
        float density = noise1(key + 503.);
        float track = phase - noise1(key) - age * (.008 + .026 * k) - (.07 + .09 * k) * eddy;
        float offset = (fract(j) - .25 - k * .5) * stride;
        float width = .4 + 1.26 * pow(density, 7.);
        float line = (1. - smoothstep(.0, width + px, abs(offset))) * min(1., width / px);
        float delta = fract(3. * track + shutter * (.64 + .35 * density)) * radius * (TAU / 3.);
        float head = length(vec2(delta * .86, offset));
        float trail = exp(-delta / (87. + 325. * k));
        float flare = (1. - smoothstep(.64, 3.9, head)) + .23 * exp(-head * .095);
        float pulse = .56 + .44 * sin(TAU * (track * 9. + 27. * k) + .9 * age);
        float veins = smoothstep(.21, .76, .5 + .53 * cos(7. * TAU * phase + 27. * k) + .21 * sin(17. * TAU * phase + key));
        float reveal = smoothstep(.12, .89, exposure);
        vec3 tint = mix(silk, vec3(1., .84, .54), k);
        float steady = line * (.24 + .76 * pulse) * (.19 + .81 * veins) * (.048 + .64 * density * density);
        float comet = (flare + trail * line * 1.2) * smoothstep(.42, .53, density);
        col += tint * (steady * reveal + comet * (.93 - .79 * reveal + .32 * cut) * far);
    }
    float thread = exp(-abs(horizon) * .32) * (.09 + .62 * cloud);
    vec3 mirror = col * (.45 + .32 * current) + mix(silk, vec3(1., .8, .58), crest) * crest * .51;
    col = mix(col, mirror, smoothstep(.0, 6., water)) + vec3(1., .71, .43) * thread;
    float vignette = 1. - .84 * smoothstep(.53, 1.24, length((point - vec2(960., 515.)) / vec2(1024., 781.)));
    col *= vignette * (1. - smoothstep(621., 980., point.y)) * (1. - cut * .69);
    return col;
}

float develop(vec2 p, vec3 light, float x) {
    if (x >= 1.) {
        return 1.;
    }
    vec2 u = p - vec2(939., 316.);
    float r = length(u);
    float a = atan(u.y, u.x) / TAU;
    float paper = smoothstep(117., 407., r);
    float below = smoothstep(.1, .72, u.y / max(1., r));
    float brightness = clamp(max(max(light.r, light.g), light.b), .0, 1.);
    float delay = .46 * pow(1. - brightness, 1.65);
    float row = r / 3.4;
    float band = floor(row);
    float flare = mix(fract(3. * a - noise1(band)), fract(3. * a - noise1(band + 1.)), smoothstep(.12, .88, fract(row)));
    float wall = mix(.14 + .00044 * r, mix(flare, .21 * flare + .00032 * r, below), paper);
    return smoothstep(delay, delay + .17, 1.68 * x - wall);
}

vec4 shrine_maiden(vec2 p, float near, float bow, float breath) {
    float scale = mix(1., 1.115, near);
    float eye = 404. - near * 23. + bow * 11. + breath;
    vec2 q = rot(p - vec2(960., eye), -.022 * bow) / scale + vec2(768., 480.);
    float top = (18. - eye) / scale + 480.;
    if (q.y < 235.) {
        q.y = 235. - (235. - q.y) * (235. / (235. - top * (1. - near * .66)));
    }
    float side = abs(q.x - 768.);
    float hair = smoothstep(156., 287., side) * smoothstep(470., 900., q.y);
    q.x += hair * (14. * sin(1.76 * age - .0103 * q.y) + 6. * sin(3.01 * age - .018 * q.y));
    q.x += smoothstep(160., 187., side) * (1. - smoothstep(224., 257., side))
        * smoothstep(387., 558., q.y) * 4.6 * sin(age * 3.1 - q.y * .005);
    q.y += smoothstep(570., 920., q.y) * breath * .23;
    vec2 uv = q / vec2(1536., 1024.);
    vec4 art = texture(portrait, uv);
    art.a = smoothstep(.035, .94, art.a) * step(0., q.y) * (1. - smoothstep(900., 1024., q.y));
    float cycle = floor(age / 12.);
    float blink_age = mod(age, 12.) - 5.5 - noise1(12. * cycle + 4.) * 3.;
    float blink = smoothstep(0., .05, blink_age) - smoothstep(.11, .20, blink_age);
    float lids = max(blink * step(decision, blink_age), smoothstep(.66, .74, decision) - smoothstep(1.96, 2.07, decision));
    if (side < 137. && abs(q.y - 480.) < 47.) {
        float mask = (1. - smoothstep(121., 137., side)) * (1. - smoothstep(32., 47., abs(q.y - 480.)));
        float across = clamp((side - 72.) / 44., -1., 1.);
        float arch = across * across;
        float edge = mix(455. + 10. * arch, 494. - 10. * arch, lids);
        float wipe = (1. - smoothstep(edge + 4., edge + 7., q.y)) * smoothstep(.0, .13, lids);
        vec2 lash_uv = uv + vec2(0., (494. - 10. * arch - edge) / 1024.);
        float lid_band = smoothstep(edge - 13., edge - 5., q.y);
        vec3 upper = texture(lashes, vec2(uv.x, min(uv.y, 469. / 1024.))).rgb;
        vec3 moving = mix(upper, texture(lashes, lash_uv).rgb, lid_band);
        float shut = smoothstep(.81, 1., lids);
        art.rgb = mix(art.rgb, mix(moving, texture(lashes, uv).rgb, shut), mask * max(wipe, shut));
    }
    float shade = smoothstep(246., 476., q.y) * (1. - smoothstep(580., 850., q.y));
    vec3 winter = vec3(.71, .85, .98) * mix(1.12, .72, shade);
    float rim = smoothstep(236., 336., side) * (1. - smoothstep(412., 811., q.y));
    art.rgb *= mix(vec3(.99, .96, .94), winter, near);
    art.rgb += (rim * (.05 + .14 * near) + .085 * (1. - smoothstep(180., 325., q.y))) * vec3(.96, .92, .9);
    return art;
}

vec4 offer(vec2 p, float side, float near, float rise) {
    float sway = wave(age + .37, 3.7) * 9. + wave(age, 6.1) * 2.5;
    float bent = side > 0. ? rise : 0.;
    float lifted = 1. - smoothstep(.04, .75, age);
    vec2 anchor = vec2(186. + near * 14., 714. + sway + near * 90. - 68. * bent);
    vec2 arm = rot(vec2((p.x - 960.) * side, p.y) - anchor, -.215 - .39 * lifted - .19 * near + .59 * bent);
    vec2 size = mix(vec2(.395, .435), vec2(.408, .455), near);
    vec2 uv = (arm / size + vec2(190., 256.)) / vec2(1536., 1024.);
    vec4 palm_art = texture(palm, uv);
    palm_art.a = smoothstep(.05, .91, palm_art.a) * smoothstep(-51., 54., arm.x);
    palm_art.rgb *= mix(vec3(.82, .82, .84), vec3(.48, .56, .64), near);
    return palm_art;
}

void fragment() {
    vec2 p = UV * vec2(1920., 1080.);
    float exposure = clamp(age / .8, .0, 1.);
    float lean = smoothstep(.16, .81, decision) - smoothstep(1.48, 2.15, decision);
    float dip = smoothstep(.55, .83, decision) - smoothstep(1.55, 2.21, decision);
    float breath = 10. * (.84 * wave(age, 4.7) + .16 * wave(age + 1.63, 7.9));
    vec3 color = firmament(p, exposure);
    vec4 actor = shrine_maiden(p, lean, dip, breath);
    float side = p.x > 960. ? 1. : -1.;
    float turn = smoothstep(.716, .802, decision) - smoothstep(1.58, 1.80, decision);
    vec4 hand = offer(p, side, lean, smoothstep(.2, .62, decision) - smoothstep(.69, .97, decision));
    if (side > 0.) {
        float sleeve_root = 1. - smoothstep(245., 310., p.x - 960.);
        hand.a *= mix(1., sleeve_root, turn);
    }
    float overlap = smoothstep(176., 265., abs(p.x - 960.));
    color = mix(color, actor.rgb, actor.a);
    color = mix(color, hand.rgb, hand.a * overlap);
    float foot = 1. - smoothstep(812., 1041., p.y);
    float fall = mix(1., .71, smoothstep(515., 820., p.y));
    float reveal = develop(p, color, exposure);
    color *= 1. - .16 * (smoothstep(.27, .86, decision) - smoothstep(1.72, 2.18, decision));
    COLOR = vec4(color * foot * foot * fall * reveal, 1.) * COLOR;
}
