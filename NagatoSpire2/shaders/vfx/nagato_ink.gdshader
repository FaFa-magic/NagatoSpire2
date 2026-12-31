shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

void fragment() {
    vec3 tint = COLOR.rgb;
    float a = COLOR.a;
    float cover = 1.0;
    float edge = max(0.001, fwidth(UV.y) * 0.60);
    if (UV.x < 1.0) {
        tint *= 0.99;
    } else if (UV.x < 3.5) {
        float w = UV.x - 2.0;
        a *= (1.0 - smoothstep(w-edge, w+edge, abs(UV.y))) * min(1., w / edge);
    } else if (UV.x < 6.5) {
        float r = length(UV - vec2(5., 0.));
        a *= 1.0 - smoothstep(1.0 - edge * 1.65, 1.0, r);
    } else if (UV.x < 9.5) {
        vec2 p = UV - vec2(8., 0.);
        float r2 = dot(p,p);
        a *= max(0., exp(-5.6 * r2) - .004);
        cover = .12;
    } else if (UV.x < 12.5) {
        vec2 p = abs(UV - vec2(11., 0.));
        float core = exp(-72. * dot(p, p));
        float rays = exp(-min(p.x,p.y) * 62.) * pow(max(0., 1.0 - max(p.x,p.y)), 1.6);
        tint = mix(tint, vec3(1.,.992,.92), core);
        a *= min(1., core + 1.8 * rays + .26 * exp(-7.5 * dot(p,p)));
        cover = .38;
    } else {
        vec2 p = UV - vec2(14., 0.);
        float notch = .34 * max(0., 1. - abs(p.y) * 3.3) * smoothstep(.32, .78, p.x);
        float r = length(vec2(p.x + notch, (p.y + .06 * p.x) / (.83 + p.x * .3)));
        a *= 1. - smoothstep(.97 - edge, .97 + edge, r);
        tint *= mix(vec3(.78,.43,.58), vec3(1.), smoothstep(-1., .33, p.x));
        tint = mix(tint, vec3(1.,.93,.86), .42 * smoothstep(-.12,.75,p.x) + .18 * smoothstep(-.2,.7,-p.y));
    }
    COLOR = vec4(tint * a, a * cover);
}
