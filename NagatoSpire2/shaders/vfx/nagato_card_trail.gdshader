shader_type canvas_item;
render_mode unshaded, blend_premul_alpha;

uniform int layer : hint_range(0, 2) = 0;
varying vec4 tint;
varying flat float phase;

const vec3 VERMILION = vec3(.86, .043, .17);
const vec3 SAKURA = vec3(1., .38, .57);
const vec3 GOLD = vec3(1., .57, .13);
const vec3 PEARL = vec3(1., .94, .76);

void vertex() {
    tint = COLOR;
    phase = float(INSTANCE_ID) * 2.39;
}

float silk(float d, float width) {
    float px = max(.006, fwidth(d) * .62);
    return (1. - smoothstep(max(.0, width - px), width + px, abs(d))) * min(1., width / px);
}

void fragment() {
    vec2 p = UV * 2. - 1.;
    float age = UV.x;
    float pass = TIME * 6.;
    vec3 light;
    float cover;
    if (layer == 2) {
        float pulse = .5 + .5 * sin(phase + pass * 2.);
        float star = max(.0, 1. - sqrt(abs(p.x)) - sqrt(abs(p.y)));
        float bloom = exp(-5. * length(p));
        light = (GOLD * bloom + PEARL * star * 2.6) * (.35 + 1.32 * pulse);
        cover = .45 * star;
    } else if (layer == 0) {
        float curve = 5.5 * age - pass * .56;
        float twist = sin(curve) * .58;
        float fog = texture(TEXTURE, UV).a * (1. - smoothstep(.36, 1., abs(p.y)));
        float edge = silk(p.y - twist, .025) + silk(p.y + twist * .72, .016);
        float stream = .76 + .24 * cos(19. * age - pass);
        cover = fog * .53;
        light = VERMILION * cover + SAKURA * (.35 * fog + .70 * edge) * stream;
    } else {
        float twist = sin(8. * age - pass * .62) * .55;
        float ribbon = silk(p.y - twist, .064) + silk(p.y + twist * .95, .03);
        float flare = pow(.5 + .5 * sin(16. * age - pass * 1.65), 6.);
        float core = exp(-6. * abs(p.y)) * (.37 + .45 * flare);
        cover = .57 * ribbon + .43 * core;
        light = mix(GOLD, PEARL, .27 + .68 * flare) * ribbon + (SAKURA + .46 * GOLD) * core;
    }
    COLOR = vec4(light * tint.rgb, cover) * tint.a;
}
