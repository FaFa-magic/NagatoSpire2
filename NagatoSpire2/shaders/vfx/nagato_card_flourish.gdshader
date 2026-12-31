shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform int motif;
uniform float variation;
uniform float progress;
varying vec3 particle;

const vec3 GOLD = vec3(1.0, .72, .27);
const vec3 SAKURA = vec3(1.0, .42, .56);
const vec3 RED = vec3(.92, .075, .21);
const vec3 IVORY = vec3(1.0, .95, .79);
const vec3 INDIGO = vec3(.077, .06, .20);
const vec3 FROST = vec3(.49, .81, 1.0);

vec2 turn(vec2 p, float angle) {
    float c = cos(angle);
    float s = sin(angle);
    return vec2(p.x * c - p.y * s, p.y * c + p.x * s);
}

vec3 scatter(float n) {
    vec3 p = fract(n * vec3(.1356, .1523, .2551));
    p += dot(p, p.zxy + 27.67);
    return fract((p.yxz + p.zzx) * p.xyz);
}

void vertex() {
    float i = CUSTOM0.x;
    particle = vec3(0.0);
    if (i > .5) {
        vec3 r = scatter(i + variation * 1.7);
        float age = max(0.0, progress - .17 * r.z) * (1.22 - .18 * r.y);
        float group = mod(i, 5.0);
        float envelope = smoothstep(0.0, .052, age) * (1.0 - smoothstep(.51, .99, age));
        float a = TAU * r.x + variation;
        float spin = a + age * (r.z - .42) * 14.0;
        vec2 center;
        if (motif < 2 || motif >= 7) {
            float heading = motif == 0 && group < 3.0 ? (r.x - .5) * 1.72 : a;
            float reach = (1.0 - exp(-5.2 * age)) * (56.0 + 178.0 * r.y);
            center = turn(vec2(reach, 0.0), heading);
            center.y += 113.0 * age * age - 34.0 * age;
            if (motif == 7) center.y -= 177. * age;
            if (motif == 8 || motif == 9) {
                center = turn(center, age * 2.4);
                if (group == 2.) group = 3.;
            }
            if (motif == 10) center.y = -abs(center.y) - 146. * age;
            if (group < 2.0) spin = heading + age * .43;
        } else {
            float t = a + age * (motif == 4 ? 2.3 : -.85);
            float radius = (94.0 + 89.0 * r.y) * (.75 + .25 * smoothstep(0.0, .36, age));
            center = vec2(cos(t) * radius, 44.0 * sin(t) + 90.0 - (113.0 + 181.0 * r.z) * age);
            if (group < 2.0) spin = -1.57 + .39 * cos(t);
            if (motif == 5 && i > 24.0) envelope = 0.0;
        }
        vec2 size = vec2(2.4 + 4.6 * r.z, 1.35 + r.x);
        if (group < 2.0) size = vec2(4.0 + 21.0 * exp(-4.0 * age), 1.6);
        if (group == 3.0) size = vec2(7.0 + 6.0 * r.z, 7.2 * abs(cos(spin)));
        if (group == 4.0) size = vec2(12.0 + r.y * 7.0) * (.7 + .3 * sin(spin * 2.0));
        VERTEX = center + turn((UV * 2.0 - 1.0) * size * sqrt(envelope), spin);
        particle = vec3(group + 1.0, envelope, r.y);
    }
}

float gleam(float distance_px, float width) {
    float v = distance_px / width;
    return 1.0 / (1.0 + v * v);
}

vec4 motes(vec2 p) {
    vec2 q = abs(p);
    float d = q.x + q.y;
    vec3 color = mix(GOLD, IVORY, particle.z);
    float a = 1.0 - smoothstep(.44, 1.0, d);
    if (particle.x == 4.0) {
        float petal = length(vec2(p.x, p.y * (.85 + .31 * p.x))) + .29 * exp(-abs(p.y) * 7.0) * max(-p.x, 0.0);
        a = 1.0 - smoothstep(.75, .97, petal);
        color = mix(RED, vec3(1.0, .82, .79), .52 + .47 * p.y);
    } else if (particle.x == 5.0) {
        a = exp(-28.0 * dot(q, q)) + exp(-38.0 * min(q.x, q.y) - 3.2 * d);
    }
    return vec4(color * 1.2, .79) * (a * particle.y);
}

vec4 impact(vec2 p, float t) {
    float wake = 1.0 - smoothstep(.13, .86, t);
    float flash = exp(-10.0 * t);
    float r = length(p);
    float edge = 1.0 - smoothstep(216.0, 275.0, r);
    float hit = gleam(r, 30.0 + 72.0 * t) * flash;
    float star = gleam(p.x, 4.7) * gleam(p.y, 70.0) + gleam(p.y, 3.3) * gleam(p.x, 142.0);
    vec3 light = IVORY * (hit * 1.6 + star * flash);
    float shade = 0.0;
    if (motif == 0) {
        float u = p.x / 260.0;
        float tail = smoothstep(-1.0 + .94 * t, -.70 + 1.62 * t, u);
        float head = .07 + 1.06 * (1.0 - exp(-29.0 * t));
        float band = tail * (1.0 - smoothstep(head - .22, head, u)) * wake;
        float y = p.y + u * u * 16.0 - 4.0;
        float lace = sin(u * 6.7 + t * 4.0) * 9.0;
        float w = 1.0 - u * u;
        float slash = gleam(y, 2.2 + 4.5 * flash);
        float plume = gleam(y, 10.0 + 19.0 * max(w, 0.0));
        float echo = gleam(y + 17.0 + lace, 1.9);
        shade = plume * band * .76;
        light += band * (IVORY * slash + RED * plume * .86 + SAKURA * gleam(y, 11.0) + GOLD * echo);
        light += GOLD * gleam(y - 8.0 - lace, 1.1) * wake * gleam(p.x, 113.0);
    } else {
        float a = atan(p.y, p.x);
        float blast = 1.0 - exp(-7.0 * t);
        float wave = r - blast * (111.0 + 7.0 * sin(5.0 * a + variation));
        float curl = sin(a * 3.0 - 6.0 * t + variation) * .5 + .5;
        float ring = gleam(wave, 2.6) + .19 * gleam(wave, 13.0);
        float shards = pow(abs(cos(a * 7.0 - r * .003 + variation)), 18.0);
        float rays = shards * gleam(r - 65.0 * blast, 42.0);
        shade = (.27 * gleam(wave + 11.0, 14.0) + .21 * rays) * wake;
        light += wake * ((GOLD * .72 + SAKURA * curl) * ring + SAKURA * rays);
        light += (RED * .94 + GOLD * flash) * gleam(r, 45.0) * wake;
    }
    return vec4(light + INDIGO * shade, shade) * edge;
}

vec4 mantle(vec2 p, float t) {
    float appear = smoothstep(.0, .13, t) * (1.0 - smoothstep(.43, .97, t));
    float radius = 162.0 - 47.0 * exp(-12.0 * t);
    float x = p.x / radius;
    float arc = sqrt(max(.0, 1.0 - x * x));
    float a = asin(clamp(x, -1.0, 1.0));
    float lip = (.5 + .5 * x) - 2.15 * t;
    float show = appear * (1.0 - smoothstep(.0, .25, lip)) * (1.0 - smoothstep(.97, 1.0, abs(x)));
    float y = p.y - 13.0 - 57.0 * arc + 22.0 * x + 36.0 * t;
    float hem = abs(y) - (24.0 + 9.0 * arc);
    float u = (a - t * .74) * 4.6;
    float facet = abs(fract(u) - .5) * 2.0;
    float grid = abs(facet + abs(y) / 24.0 - 1.0);
    float shimmer = gleam(lip + .14, .09);
    float opacity = show * (1.0 - smoothstep(-1.0, .0, hem)) * (.21 + .53 * facet);
    vec3 silk = mix(INDIGO, vec3(.38, .075, .18), facet);
    vec3 trim = GOLD * (.78 * gleam(hem, 1.6) + .38 * gleam(hem + 5.0, .93));
    trim += (SAKURA + IVORY * shimmer) * gleam(hem, 8.0) * .4;
    trim += mix(GOLD, IVORY, shimmer) * (1.0 - smoothstep(.016, .095, grid)) * .65;
    float arch = length(vec2(p.x, p.y * .92)) - radius;
    float top = (1.0 - smoothstep(-42.0, 72.0, p.y)) * appear;
    vec3 halo = (FROST * gleam(arch, 2.0) + SAKURA * gleam(arch, 18.0) * .31) * top;
    return vec4(silk * opacity + trim * show + halo, opacity) * (1.0 - smoothstep(214.0, 270.0, length(p)));
}

vec4 crest(vec2 p, float t) {
    float appear = smoothstep(.0, .16, t) * (1.0 - smoothstep(.34, 1.0, t));
    bool charge = motif == 4;
    bool prayer = motif == 5;
    vec2 q = p - vec2(0.0, 99.0 - 43.0 * t);
    q.y *= charge ? 1.92 : 3.5;
    float r = length(q);
    float radius = (prayer ? 134.0 : 171.0) * (1.0 - .42 * exp(-10.0 * t));
    float a = atan(q.y, q.x) + t * 1.58;
    float flower = radius * (.73 + .16 * cos(a * 5.0) - .065 * cos(a * 10.0));
    float wave = gleam(r - radius, 2.75);
    float line = gleam(r - flower, 2.1);
    vec3 accent = charge ? vec3(1., .43, .12) : (motif == 3 ? FROST : SAKURA);
    vec3 shine = accent * (.27 * gleam(r - radius, 16.0) + line * .85);
    shine += mix(GOLD, IVORY, .5 + .5 * sin(a * 3.0)) * (wave + .46 * gleam(r - radius + 8.0, 1.5));
    if (motif == 3) {
        float n = p.x / 162.0;
        float belt = asin(clamp(n, -1.0, 1.0)) * 3.4;
        float u = abs(fract(belt + .5) - .5) * 2.0;
        float line_y = p.y + 42.0 * n * n - 12.0 - 76.0 * exp(-t * 11.0);
        float d = max((u - .89) * 21.0, abs(line_y) - 39.0 + 11.0 * u);
        float mask = (1.0 - smoothstep(.93, 1.0, abs(n))) * smoothstep(.0, .18, t - .17 * abs(n));
        float solid = (1.0 - smoothstep(-2.0, 0.0, d)) * mask;
        vec3 mail = mix(INDIGO, vec3(.135, .37, .67), .94 - .85 * u);
        float detail = gleam(abs(line_y) + u * 20.0 - 11.0, 1.3);
        shine += mail * solid * .8 + FROST * detail * solid + IVORY * gleam(d, 1.4) * mask;
        return vec4(shine, solid * .67) * appear;
    }
    if (!prayer) {
        float phase = abs(fract(a * 15.0 / TAU) - .5) * 2.0;
        float ray = (1.0 - smoothstep(.0, .23, phase)) * gleam(r - radius * .88, 20.0);
        shine += GOLD * ray;
        float x = abs(p.x);
        float h = p.y + 112.0 * t;
        float flares = gleam(x - 108.0 - h * .12, 3.4) + .5 * gleam(x - 132.0, 1.7);
        shine += (charge ? accent : GOLD) * flares * gleam(h, 68.0);
    }
    return vec4(shine, 0.0) * appear * (1.0 - smoothstep(208.0, 274.0, length(p)));
}

float jag(float t) {
    return mix(scatter(floor(t)).x, scatter(floor(t) + 1.).x, fract(t)) - .5;
}

vec4 thunder(vec2 p, float t) {
    float seed = variation * 36. + floor(min(2., t * 6.));
    float life = (1. - smoothstep(.26, .87, t)) * (1. - smoothstep(184., 267., length(p)));
    float stroke = jag(p.y * .022 + seed) * 64. + jag(p.y * .077 - seed) * 19. + jag(p.y * .01) * 53.;
    float d = p.x - stroke * smoothstep(.0, 70., abs(p.y)) + .29 * p.y;
    float spark = .33 + .67 * pow(abs(cos(18. * t)), 3.);
    vec3 blue = vec3(.36, .38, 1.);
    float forks = 0.;
    for (int i = 0; i < 3; i++) {
        float n = float(i);
        float y = p.y + 151. - 70. * n;
        float x = d + (i == 1 ? -1. : 1.) * (.77 * y + 37. * jag(.043 * y + n) * smoothstep(.0, 30., y));
        forks += (gleam(x, 1.2) + .27 * gleam(x, 6.7)) * step(.0, y) * (1. - smoothstep(49., 152., y));
    }
    float ring = length(vec2(p.x, (p.y - 48.) * 3.)) - 212. * (1. - exp(-8. * t));
    vec3 bolt = IVORY * gleam(d, 2.77) + FROST * (gleam(d, 6.) + forks) + blue * gleam(d, 31.) * .8;
    vec3 light = (FROST * .63 + SAKURA * .41) * gleam(ring, 3.2);
    float shock = gleam(length(p), 51.) * exp(-6.8 * t);
    return vec4(bolt * spark + light + IVORY * 1.6 * shock, .26 * gleam(d, 68.)) * life;
}

vec4 blossom(vec2 p, float t) {
    float r = length(p);
    float a = atan(p.y, p.x) + t * 1.61 + variation;
    float fade = (1. - smoothstep(.29, .93, t)) * (1. - smoothstep(202., 272., r));
    vec3 light = IVORY * gleam(r, 57.) * exp(-9. * t);
    float ink = .0;
    if (motif == 8) {
        float space = 1. - exp(-8. * t);
        float n = fract(a * 5. / TAU + .5) - .5;
        float tip = 1. - 2.55 * n * n - .12 * exp(-abs(n) * 29.);
        float d = r - 166. * space * tip;
        float blade = r - space * 181. + 8. * cos(a * 5.);
        float stamen = gleam(sin(a * 5.) * r, 2.9) * gleam(r - 62. * space, 45.);
        light += SAKURA * (gleam(d, 5.8) + .4 * gleam(d, 16.)) + GOLD * (gleam(blade, 1.64) + stamen);
        light += (IVORY * gleam(d + 6., 1.43) + .35 * RED * gleam(d + 42., 46.));
        ink = .27 * gleam(d, 50.);
    } else {
        vec2 v = turn(p, -.23 + t * .72);
        for (int i = 0; i < 2; i++) {
            float side = i == 0 ? 1. : -1.;
            vec2 q = vec2(side * v.x, v.y * 1.74 + side * 66.);
            float phi = atan(q.y * side, q.x) / TAU;
            float f = fract(phi + 1. - 1.18 * t);
            float edge = length(q) - 127. - 51. * t + 36. * f;
            float sweep = smoothstep(.01, .39, f) * (1. - smoothstep(.932, 1., f));
            light += (SAKURA * gleam(edge, 4.) + RED * gleam(edge - 8., 25.) * 1.14
                + GOLD * gleam(edge - 13., 1.62) + IVORY * gleam(edge, 1.77)) * sweep * f;
            ink += .37 * gleam(edge, 25.) * sweep;
        }
    }
    return vec4(light, ink) * fade;
}

vec4 embers(vec2 p, float t) {
    float scale = 1. - exp(-8. * t);
    vec2 q = p / max(.15, scale);
    float y = q.y + 188. * t;
    float bend = .023 * y - 9. * t;
    float x = q.x + 14. * sin(bend) + 5. * sin(1.74 * bend + 7. * t);
    float plume = 83. * jag(x * .022 + variation + .002 * y) + 23. * jag(x * .054 - 4. * t);
    float rise = (y + min(0., y) * .13 + plume) * .56;
    float flame = length(vec2(x * (1. + max(0., -y) * .0034), rise)) - 91.;
    float tail = 1. - smoothstep(.15, .93, t);
    float edge = 1. - smoothstep(172., 269., length(p));
    float heat = 1. - smoothstep(-42., 47., flame);
    vec3 fire = (vec3(1., .23, .055) + GOLD * gleam(flame + 23., 15.)) * heat;
    fire += (GOLD * gleam(flame, 1.8) + RED * gleam(flame, 28.) + IVORY * gleam(length(q), 51.)) * .84;
    return vec4(fire, heat * .65) * tail * edge;
}

void fragment() {
    vec2 q = UV * 2.0 - 1.0;
    vec4 col;
    if (particle.x > .5)
        col = motes(q);
    else if (motif < 2)
        col = impact(q * 280.0, progress);
    else if (motif == 7)
        col = thunder(q * 280., progress);
    else if (motif == 8 || motif == 9)
        col = blossom(q * 280., progress);
    else if (motif == 10)
        col = embers(q * 280., progress);
    else if (motif == 2)
        col = mantle(q * 280.0, progress);
    else
        col = crest(q * 280.0, progress);
    COLOR = vec4(col.rgb * COLOR.rgb, col.a) * COLOR.a;
}
