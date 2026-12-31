shader_type canvas_item;
render_mode unshaded;

const vec3 VERMILION = vec3(.70, .075, .165);
const vec3 HONEY = vec3(1., .65, .26);
const vec3 PEARL = vec3(1., .97, .74);

float glint(vec2 p) {
    vec2 d = abs(p);
    return exp(-.12 * (max(d.x, d.y) + 6. * min(d.x, d.y)));
}

void fragment() {
    vec2 p = (UV - .5) * vec2(390., 506.);
    vec2 q = abs(p);
    vec2 edge = q - vec2(160., 218.);
    float rim = max(max(edge.x, edge.y), (edge.x + edge.y + 16.) * .707);
    float corners = smoothstep(302., 355., q.x + q.y);
    float pulse = .5 + .5 * sin(3.1 * TIME);
    float shine = exp(-.022 * abs(p.x + .72 * p.y - 490. * sin(TIME * 1.6)));
    float stroke = 1. - smoothstep(1., 2.3, abs(rim));
    float trim = corners * (1. - smoothstep(.5, 1.5, abs(rim - 6.)));
    vec2 tip = q - vec2(158., 216.);
    float gem = 1. - smoothstep(4., 5.5, abs(tip.x) + abs(tip.y));
    vec3 tint = mix(VERMILION, HONEY, .19 + .34 * pulse);
    vec3 ink = mix(tint, VERMILION, stroke + trim);
    ink = mix(ink, PEARL, clamp(gem + stroke * (.4 + shine) + glint(tip) * pulse, 0., 1.));
    float opacity = (.31 + .13 * pulse) * exp(-.084 * abs(rim)) + .065 * step(rim, 0.);
    opacity += .97 * (stroke + trim + gem);
    if (q.x > 140.) {
        float lane = (p.y + 250.) / 74. + TIME * .57 + sign(p.x) * .31;
        float seed = floor(lane) * 23.7 + sign(p.x);
        float phase = fract(lane);
        vec2 flake = vec2(q.x - 172. - 9. * sin(seed + 5. * phase), (phase - .5) * 74.);
        float a = phase * 4. + seed;
        vec2 petal = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * flake;
        float size = 4.2 + 1.6 * sin(seed);
        float d = length(petal * vec2(.62, 1.)) + max(0., .42 * petal.x - abs(petal.y) * 1.7);
        float mask = 1. - smoothstep(size - .8, size + .6, d);
        float glitter = step(.35, cos(seed));
        float fade = sin(PI * phase) * (1. - smoothstep(194., 238., q.y));
        float alpha = mix(mask, glint(flake), glitter) * fade;
        vec3 blossom = mix(VERMILION, vec3(1., .69, .79), smoothstep(-size, size, petal.y));
        ink = mix(ink, mix(blossom, PEARL, glitter), min(alpha * 2., 1.));
        opacity += alpha;
    }
    COLOR = vec4(ink, clamp(opacity, 0., 1.) * COLOR.a);
}
