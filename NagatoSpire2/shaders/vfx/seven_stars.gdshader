shader_type canvas_item;
render_mode unshaded;

uniform int rank;
uniform float phase;
uniform float release;

float gleam(float d, float width) {
    float x = d / width;
    return 1. / (1. + x * x);
}

void fragment() {
    float pulse = .5 + .5 * sin(TIME * 2.3 + phase);
    float cast = smoothstep(0., .12, release) * (1. - smoothstep(.14, 1., release));
    float focus = rank == 2 ? 1. : rank == 1 ? .54 : 0.;
    vec2 p = (UV - .5) * 96. / (.84 + .23 * focus + .14 * cast);
    float r = length(p);
    float aa = clamp(fwidth(r), .65, 2.6);
    float a = atan(p.y, p.x);
    vec3 jewel = rank == 2 ? vec3(1., .67, .19) : rank == 1 ? vec3(.39, .84, 1.) : vec3(.51, .46, .72);
    vec3 glint = mix(jewel, vec3(1., .98, .91), .7);
    float tilt = -.52 + .12 * sin(TIME * 1.25 + phase);
    vec2 q = mat2(vec2(cos(tilt), sin(tilt)), vec2(-sin(tilt), cos(tilt))) * p;
    float top = length(q + vec2(0., 6.25));
    float bottom = length(q - vec2(0., 6.25));
    float magatama = max(min(max(-q.x, r - 12.5), top - 6.25), 6.25 - bottom);
    magatama = max(magatama, 2.22 - top);
    float mask = 1. - smoothstep(-aa * .6, aa * .6, magatama);
    vec3 stone = jewel * (.75 + .19 * focus - .018 * p.y) + glint * .68 * gleam(magatama + .99, 1.1);
    float facet = gleam(length(q + vec2(2.4, 10.1)), 1.26);
    stone += vec3(.65) * facet;
    float rim = gleam(r - 16., .76);
    float orbit = gleam(r - 19.5, .55) * smoothstep(.09, .32, cos(a * 4. + TIME * 1.1 + phase));
    float rays = gleam(p.x, .65) * gleam(p.y, 29.) + gleam(p.y, .65) * gleam(p.x, 29.);
    float flare = (focus + .6 * cast) * (.5 + .45 * pulse) * rays * smoothstep(14., 19., r);
    float ring = gleam(r - 16. - 21. * release, .84) * cast;
    float sink = 1. - smoothstep(16., 18.3, r);
    float halo = gleam(r - 11., 12.) * (.17 + .14 * pulse + .24 * focus + .38 * cast);
    float shine = rim * (.52 + .33 * focus) + orbit * focus + flare + ring;
    vec3 color = mix(jewel, vec3(.058, .039, .135) + .2 * jewel * gleam(r, 10.), sink);
    color = mix(color, stone, mask) + glint * (shine + .64 * cast * sink);
    float alpha = max(sink * .94, min(1., halo + shine)) * (1. - smoothstep(35., 39., r));
    COLOR *= vec4(color, alpha);
}
