shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform float reserve : hint_range(0., 1.5) = 0.;
uniform float rush : hint_range(-1., 1.) = 0.;

const vec3 SAKURA = vec3(1., .33, .48);
const vec3 GOLD = vec3(1., .66, .23);
const vec3 PEARL = vec3(1., .9, .75);

float glimmer(vec2 p, float angle, float radius) {
    vec2 v = vec2(cos(angle), sin(angle));
    vec2 d = p - radius * v;
    float core = length(d);
    float ring = abs(length(p) - radius);
    float tail = exp(-.047 * core - .85 * ring) * smoothstep(-1., 3., dot(d, vec2(v.y, -v.x)));
    float rays = exp(-.28 * core - 1.9 * min(abs(d.x), abs(d.y)));
    return .84 * tail + .92 * rays + 1.3 * exp(-.48 * core);
}

float waves(vec2 p) {
    vec2 q = vec2(mod(p.x + 12., 24.) - 12., mod(p.y, 16.) - 12.);
    float radius = length(q);
    float band = 1. - smoothstep(.16, .85, abs(mod(radius, 3.) - 1.5));
    return band * smoothstep(3., 8., radius) * (1. - smoothstep(11., 12., radius)) * step(q.y, 0.);
}

void fragment() {
    vec2 p = (UV - .5) * 128.;
    float r = length(p);
    if (r > 56. || reserve <= .0) {
        discard;
    }
    float t = TIME * 1.6;
    float fullness = min(reserve, 1.);
    float excess = smoothstep(1., 1.32, reserve);
    float gain = max(.0, rush);
    float pulse = abs(rush);
    float swell = (2.7 + pulse * 4.) * sin(.083 * p.x + t) + 1.7 * sin(.149 * p.x - t * 1.27);
    float height = p.y + 120. * (fullness - .5) - swell;
    float water = smoothstep(-.8, 1.1, height);
    float rim = smoothstep(22., 50., r);
    float coverage = smoothstep(.0, .12, reserve) * (1. - smoothstep(52., 56., r));
    float crest = exp(-1.67 * abs(height)) + .28 * exp(-.28 * abs(height));
    float rings = waves(p + vec2(t * 2., .28 * swell)) + waves(p + vec2(t * 2. + 12., .28 * swell + 8.));
    vec3 surface = mix(SAKURA, GOLD, .19 + .65 * excess);
    float reflections = .11 * rings + .077 * sin(.35 * height + 2. * sin(.076 * p.x - t));
    float band = exp(-.21 * abs(r - 49.));
    float arc = glimmer(p, .68 * TIME, 50.);
    if (excess > .0) {
        arc += excess * glimmer(p, 2.1 - 1.25 * TIME, 44.);
    }
    vec3 shine = water * surface * (.14 + reflections + gain * .26 + band * .24);
    shine += crest * mix(SAKURA, PEARL, .61 + .25 * rush);
    shine += (band * .27 * fullness + arc) * mix(GOLD, PEARL, .77 * fullness);
    shine += gain * exp(-.4 * abs(r - (61. - 38. * gain))) * PEARL;
    float shade = (1. - water) * .55 + .088 * water;
    vec3 base = mix(vec3(.072, .017, .089), vec3(.51, .02, .17), water);
    COLOR = vec4((base * shade + shine * (.19 + .81 * rim)) * COLOR.rgb, shade) * coverage * COLOR.a;
}
