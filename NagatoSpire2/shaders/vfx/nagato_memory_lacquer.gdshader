shader_type canvas_item;
render_mode unshaded;

uniform float age;
uniform float decision;
uniform float slot;
uniform bool chosen;

float hash(float n) {
    float x = fract(n * .18371 + slot * .2718);
    x *= 48. + x;
    return fract(x * (x + 16.291));
}

float noise(float p) {
    return mix(hash(floor(p)), hash(floor(p) + 1.), fract(p));
}

float vein(vec2 v, float seed) {
    float t = v.x + seed * 247.;
    float y = (noise(t * .018) - .5) * 31. + (noise(t * .064) - .5) * 10. + (noise(t * .23) - .5) * 3.;
    return v.y - y;
}

vec3 kintsugi(vec2 p, float run, float strength) {
    float slope = .22 + .23 * slot;
    vec2 v = vec2(p.x, p.y + p.x * slope) * vec2(1., .92);
    float crack = abs(vein(v, 1.));
    float weight = 1.;
    float reach = abs(p.x);
    for (int i = 0; i < 4; i++) {
        float index = float(i);
        float x = -112. + 71. * index + 33. * hash(index + 10.);
        float sign_y = mod(index, 2.) * 2. - 1.;
        vec2 w = vec2(p.x - x, v.y + vein(vec2(x, .0), 1.));
        float h = w.y * sign_y;
        float spread = (.72 * hash(index + 5.) - .36) * h;
        float error = vein(vec2(0.), index + 4.);
        float branch = abs(vein(vec2(h, w.x - spread), index + 4.) - error);
        if (h > 0. && branch < crack) {
            reach = abs(x) + h * .63;
            crack = branch;
            weight = .67 * (1. - smoothstep(166., 219., h));
        }
    }
    float on = 1. - smoothstep(run - 24., run + 4., reach);
    float line = .72 + 1.16 * noise((p.x + 2. * p.y) * .064);
    float core = 1. - smoothstep(0., .78 + weight * line, crack);
    vec3 metal = mix(vec3(.99, .54, .13), vec3(1., .96, .76), core * core);
    vec3 light = vec3(1., .64, .21) * (.35 * exp(-.22 * crack) + .15 * exp(-.052 * crack));
    return (metal * core + light) * on * weight * strength;
}

void fragment() {
    vec2 p = (UV - .5) * 328. * vec2(1., TEXTURE_PIXEL_SIZE.x / TEXTURE_PIXEL_SIZE.y);
    float time = age - .07 * slot;
    vec3 original = COLOR.rgb;
    if (time < 1.08) {
        float close = smoothstep(.28, 1.08, time);
        COLOR.rgb += kintsugi(p, mix(278., -27., close), .86 - .66 * close);
    }
    if (chosen) {
        float shine = smoothstep(.02, .18, decision) - smoothstep(.18, .65, decision);
        float mend = smoothstep(1.29, 1.68, decision) - smoothstep(1.68, 2.33, decision);
        float y = p.y + .38 * p.x;
        float path = abs(y - mix(-354., 354., smoothstep(1.46, 2.13, decision)));
        float veil = exp(-path * .020) * mend;
        float frame = max(abs(p.x) / 149., abs(p.y) / 212.);
        float edge = smoothstep(.78, 1., frame);
        COLOR.rgb += vec3(1., .79, .42) * (veil * .38 + (shine + .42 * mend) * edge * (.26 + .52 * original.r));
    }
}
