shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform float age;
uniform float decision;
uniform float slot;
uniform vec2 heart;
uniform vec3 silk;
varying flat vec4 glow;
varying flat float petal;

float hash(float v) {
    vec3 u = fract(vec3(.173, .126, .137) * v);
    u += dot(u.yzx, u.zxy + 32.14);
    return fract((u.x + u.z) * u.y);
}

void vertex() {
    float i = float(INSTANCE_ID);
    float k = hash(i + 91.);
    float j = hash(i + 190.);
    float z = hash(i + 777.);
    float l = hash(i + 12.);
    float spin = age * (.56 + j) + k * 19.;
    float t = smoothstep(.71, 1.75, decision);
    float a = k * TAU + age * (.041 + j * .085) - .72 * t;
    float r = 308. + 775. * j;
    vec2 home = vec2(960., 330.) + vec2(cos(a), sin(a)) * r;
    float bright = .57 + .43 * sin(age * (1.62 + j) + 6.28 * z);
    float alpha = smoothstep(.18, .86, age) * (.21 + .76 * bright);
    float size = 2.3 + 7. * z * z;
    vec3 gold = vec3(1., .81, .46);
    vec3 tone = mix(silk, gold, l);
    petal = .0;
    if (i < 48.) {
        petal = 1.;
        spin += 9. * z - 1.54 * t;
        size = mix(5., 17., l);
        home = vec2(960. + (k < .5 ? -1. : 1.) * (310. + 716. * j), mod(z * 1080. + age * (21. + 64. * l), 1080.));
        home += vec2(69. * sin(spin) - 176. * t, 47. * sin(spin * .5) - 58. * t);
        tone = mix(vec3(1., .27, .47), vec3(1., .87, .83), j);
        alpha *= .58 + .41 * z;
    }
    alpha *= (1. - smoothstep(600., 925., home.y)) * smoothstep(215., 380., abs(home.x - 960.));
    if (i >= 295.) {
        float side = mod(i, 2.);
        float col = side + step(slot, side);
        vec2 base = vec2(610. + 350. * col, 706.);
        float impact = 1.045 - .161 * col;
        float x = max(0., decision - impact - .16 * l);
        float outward = 1. - exp(-x * 5.6);
        vec2 dir = vec2(cos(k * TAU), sin(k * TAU));
        vec2 p = base + vec2(96., 21.) * dir + outward * (dir * (182. + 252. * z) - vec2(102., 55.)) + vec2(0., 121. * x * x);
        float pull = smoothstep(1.30 + .32 * z, 1.93 + .26 * z, decision);
        vec2 ray = p - heart;
        float phi = atan(ray.y, ray.x) + (1. + 2.7 * l) * pull;
        vec2 normal = vec2(cos(phi), sin(phi));
        float end = min(118. / max(.001, abs(normal.x)), 167. / max(.001, abs(normal.y)));
        home = heart + normal * mix(length(ray), end, pull);
        size = (3. + 9. * j * j) * (1. + .62 * pull);
        spin = 16. * x + l;
        alpha = smoothstep(.0, .063, x) * (1. - smoothstep(.85, 1., pull)) * (.25 + .81 * pow(abs(sin(spin + z * 3.)), 3.));
        alpha *= 1. - .9 * (1. - smoothstep(144., 253., length(home - vec2(960., 368.))));
        tone = mix(tone, vec3(1., .98, .89), .46 * pull + .17);
    }
    vec2 q = UV * 2. - 1.;
    float flutter = mix(1., .18 + .64 * abs(sin(spin + l * TAU)), petal);
    q.x *= flutter;
    float c = cos(spin);
    float s = sin(spin);
    VERTEX = home + vec2(c * q.x - s * q.y, s * q.x + c * q.y) * size;
    glow = vec4(tone, alpha);
}

void fragment() {
    vec2 q = UV * 2. - 1.;
    float rho = length(q);
    float star = max(.0, 1. - 1.14 * (abs(q.x) + abs(q.y)) - 8. * abs(q.x * q.y));
    float halo = exp(-3.65 * rho) * (1. - smoothstep(.79, 1., rho));
    float leaf = 1. - smoothstep(-.06, .06, length(q * vec2(1. + .46 * q.y, 1.)) + .18 * exp(-9. * abs(q.x)) * step(q.y, .0) - .84);
    float h = glow.a * COLOR.a;
    vec3 color = mix(vec3(star * .95 + .65 * halo), vec3(leaf * (.6 + .28 * q.y) + halo), petal) * glow.rgb;
    COLOR = vec4(color * h, h * petal * leaf * .62);
}
