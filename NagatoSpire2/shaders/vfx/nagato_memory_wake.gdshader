shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform sampler2D sleeve : source_color, filter_linear, repeat_disable;
uniform float tip_x;
uniform float decision;

float seed(float n) {
    return fract(sin(n * 171.817 + 9.45) * 413.67);
}

vec2 rot(vec2 p, float angle) {
    float s = sin(angle);
    float c = cos(angle);
    return vec2(p.x * c - p.y * s, p.x * s + p.y * c);
}

vec4 sweep(vec2 p) {
    float x = tip_x;
    float u = clamp((1470. - x) / 1020., 0., 1.);
    float settle = smoothstep(1.18, 1.74, decision);
    vec2 tip = vec2(x + 276. * settle, 632. + 134. * u - 57. * sin(PI * u) + 467. * settle);
    vec2 elbow = vec2(1440. - 285. * smoothstep(.22, .84, u), 854. - 58. * sin(PI * u) + 152. * settle);
    vec2 aim = elbow - tip;
    float length_x = max(250., length(aim));
    float angle = atan(aim.y, max(56., aim.x)) + .137;
    vec2 arm = rot(p - tip, -angle);
    vec2 uv = (arm / vec2(length_x / 1470., .354) + vec2(103., 483.)) / vec2(1893., 831.);
    uv.y += .078 * sin(uv.x * 5. + decision * 7.) * smoothstep(.49, .92, uv.x);
    vec4 tex = texture(sleeve, uv);
    tex.a *= smoothstep(.0, .37, tex.a) * (1. - smoothstep(.76, .999, uv.x)) * step(0., uv.y) * step(uv.y, 1.);
    tex.rgb *= vec3(.89, .83, .86);
    return tex;
}

void fragment() {
    if (decision < .58 || decision > 1.63) {
        discard;
    }
    vec2 p = UV * vec2(1920., 1080.);
    float u = (1470. - p.x) / 1020.;
    float d = p.x - tip_x;
    float mid = 632. + 134. * u - 57. * sin(PI * u);
    float h = p.y - mid;
    float lit = smoothstep(-24., 16., d) * (1. - smoothstep(1435., 1580., p.x));
    float fade = 1. - smoothstep(1.05, 1.57, decision);
    float t = max(0., d) * .002;
    float peak = exp(-abs(h) * .57) + exp(-abs(h) * .09) * .31;
    float thread = exp(-abs(h - 11. * t * sin(6. * u + 1.2)) * .66);
    vec3 light = vec3(1., .82, .52) * peak + vec3(.51, .21, .12) * thread;
    light += vec3(.15, .19, .22) * exp(-abs(h) * .031);
    light *= lit * exp(-t * 1.35);
    light += vec3(1., .88, .66) * exp(-.035 * length(vec2(d * .48, h)));
    float lane = floor(p.x / 15.);
    float r = seed(lane);
    float drift = t + 2.4 * max(0., decision - 1.12);
    float v = h - (r - .56) * 220. * drift + 32. * drift * drift;
    float radius = length(vec2(mod(p.x, 15.) - 6. - 4. * sin(lane * 31. + drift), v * .7));
    light += vec3(1., .77, .41) * exp(-radius * (.47 + .8 * r)) * lit;
    float turn = smoothstep(.716, .802, decision) - smoothstep(1.32, 1.63, decision);
    vec4 hand = sweep(p);
    float opacity = hand.a * turn * (1. - smoothstep(820., 1000., p.y));
    vec3 glow = light * fade * smoothstep(.58, .72, decision);
    glow *= 1. - .8 * opacity;
    COLOR = vec4((hand.rgb * opacity + glow) * COLOR.rgb, opacity) * COLOR.a;
}
