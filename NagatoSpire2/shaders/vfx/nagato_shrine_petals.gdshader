shader_type particles;
render_mode disable_velocity, disable_force;

uniform float depth;

float seed(float n) {
    vec3 h = fract(n * vec3(.1175, .1607, .1881));
    h += dot(h.zxy, h.yxz + 28.34);
    return fract((h.y + h.z) * h.x);
}

void process() {
    float id = float(INDEX) + depth * 148.;
    float k = seed(id + 11.);
    float z = seed(id + 8.);
    float angle = seed(id + 14.) * TAU;
    float cycle = TIME * (.056 + .022 * k) * (1. + 1.13 * depth);
    float y = fract(cycle + seed(id + 27.));
    float swing = 1.54 * TIME + angle;
    float swirl = sin(swing + .28 * cos(angle + .7 * TIME));
    float drift = .92 * sin(.48 * TIME) + .2 * cos(.79 * TIME);
    float x = fract(z - cycle * (.26 + .24 * z) + .024 * swirl + .037 * drift);
    float spin = angle + TIME * (k - .51) * 3.9 + .53 * swirl;
    float size = (.078 + .079 * z) * (1. + 1.18 * depth);
    float turn = (.24 + .76 * abs(sin(1.44 * swing + 1.22 * drift))) * size;
    TRANSFORM[0].xy = vec2(cos(spin), sin(spin)) * size;
    TRANSFORM[1].xy = vec2(-sin(spin), cos(spin)) * turn;
    TRANSFORM[3].xy = vec2(2260. * x - 170., y * 1290. - 106. + 44. * cos(swing));
    float alpha = smoothstep(.0, .19, y) * (1. - smoothstep(.72, 1., y));
    COLOR = vec4(1., .8 + .18 * k, .89 + .11 * k, alpha * (.92 - .21 * depth));
}
