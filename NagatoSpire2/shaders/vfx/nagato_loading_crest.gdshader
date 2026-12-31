shader_type canvas_item;
render_mode unshaded, blend_add;

uniform float phase;
uniform bool seal;
uniform bool impact;

const vec3 GOLD = vec3(1.0, .63, .17);
const vec3 SAKURA = vec3(1., .22, .43);
const vec3 JADE = vec3(.19, .93, .73);
const vec3 PEARL = vec3(1., .9, .66);

float grain(float k) {
    vec3 z = fract(k * vec3(.113, .187, .149));
    z += dot(z.yzx, z + 24.62);
    return fract(z.x * z.y + z.z);
}

vec3 shoal(vec2 p, float wave, float angle, float count, float seed) {
    float lane = (atan(p.y, p.x) + angle) * count / TAU;
    float index = mod(floor(lane), count) + seed;
    float r = grain(index + 1.);
    float g = grain(index + 13.);
    float t = clamp((wave - r * .22) * 1.38, 0., 1.);
    float travel = impact ? t * (2. - t) : 1. - t * t;
    float radius = 12. + (46. + 50. * g) * travel;
    float theta = (fract(lane) - .5) * TAU / count;
    vec2 leaf = vec2(length(p) - radius, radius * theta);
    float shine = sin(PI * t) * smoothstep(10., 36., radius);
    float tilt = seed + 9. * g + t * 4.;
    leaf = mat2(vec2(cos(tilt), sin(tilt)), vec2(-sin(tilt), cos(tilt))) * leaf;
    float w = 1.1 + r * 2.2;
    float glint = abs(leaf.x) * (1.7 - .9 * abs(sin(tilt))) + abs(leaf.y) * .51;
    float petal = length(leaf * vec2(1., .62)) + max(0., leaf.y * .38 - abs(leaf.x) * 1.2);
    float d = mix(glint, petal, step(.73, g));
    float fleck = 1. - smoothstep(w - .8, w + .65, d);
    float light = exp(-.047 * dot(leaf, leaf));
    return (mix(PEARL, SAKURA, step(.73, g)) * fleck + GOLD * light * .44) * shine;
}

vec3 halo(vec2 p, float radius, float spin) {
    float heading = atan(p.y, p.x) * 3. + spin;
    float edge = abs(length(p) - radius);
    float rib = .52 + .48 * cos(heading);
    float ray = .55 * exp(-edge * .38) + .92 * exp(-edge * 1.8);
    return mix(seal ? SAKURA : JADE, PEARL, rib * rib) * ray * rib;
}

void fragment() {
    vec2 p = (UV - .5) * 240.;
    float fade = smoothstep(0., .13, phase) * (1. - smoothstep(.72, 1., phase));
    float turn = smoothstep(.03, .77, phase);
    float peak = exp(-abs(phase - (impact ? .24 : .68)) * 9.);
    float radius = impact ? 12. + 70. * (1. - pow(1. - phase, 3.)) : mix(91., 19., turn);
    vec2 plane = vec2(p.x, (p.y + .22 * p.x) * (impact ? 1. : 1.84));
    vec3 light = halo(plane, radius, phase * 8.) + .56 * halo(plane, radius + 5.6, phase * 8. + 1.4);
    light += shoal(p, phase, phase * 1.8, 14., 3.);
    light += shoal(p, phase - .08, -1.12 * phase, 11., 32.);
    if (!impact) {
        float y = p.y - (57. - 122. * turn + 2.5 * sin(.16 * p.x + 8. * phase));
        vec2 q = abs(p) - vec2(17., 51.);
        float frame = length(max(q, vec2(0.))) + min(max(q.x, q.y), 0.) - 7.;
        float edge = exp(-abs(frame) * .74) + .25 * exp(-abs(frame) * .119);
        float hatch = 1. - smoothstep(-1., 1., frame);
        float crest = exp(-abs(y) * .65) + .26 * exp(-abs(y) * .12);
        light += mix(seal ? SAKURA : JADE, GOLD, turn) * (hatch * .25 + edge) * smoothstep(-4., 4., y);
        light += PEARL * crest * hatch;
        if (seal)
            light += SAKURA * exp(-abs(p.x) * .075 - abs(p.y) * .021) * 1.2;
    }
    light += (GOLD * exp(-length(p) * .042) + PEARL * exp(-abs(p.y) * .66 - abs(p.x) * .025)) * peak;
    COLOR = vec4(light * fade * (seal || impact ? 1.04 : .84), 1.) * COLOR;
}
