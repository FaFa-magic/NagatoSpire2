shader_type canvas_item;
render_mode unshaded;

uniform bool kamui;
uniform bool ward;
uniform bool shatter;
uniform float charge;
uniform float release;
uniform float age;
uniform float opacity;

vec2 rotate_point(vec2 point, float angle) {
    float c = cos(angle);
    float s = sin(angle);
    return mat2(vec2(c, s), vec2(-s, c)) * point;
}

float hairline(float dist, float width) {
    return 1.0 - smoothstep(width, width + 0.006, abs(dist));
}

void fragment() {
    vec2 p = (UV * 2.0 - 1.0) * (shatter ? 2.1 : 1.18);
    float edge = 0.0;
    float gloss = 0.0;
    if (shatter) {
        float sector = TAU / 8.0;
        float index = floor(atan(p.y, p.x + 0.00001) / sector + 0.5);
        float heading = index * sector;
        float seed = fract(sin(mod(index, 8.0) * 7.23) * 423.6);
        vec2 tile = rotate_point(p, -heading);
        tile.x -= release * (0.46 + seed * 0.42);
        tile = rotate_point(tile - vec2(0.58, 0.0), (seed - 0.5) * release * 1.8);
        tile.y /= 1.0 - release * (0.18 + 0.6 * seed);
        tile.x += 0.58;
        float chip = abs(fract(tile.x * (7.0 + seed * 4.0) + seed) - 0.5);
        float crack = tile.x * 0.41421 - abs(tile.y) - chip * release * 0.09;
        float split = 0.40 + seed * 0.27 + abs(tile.y + seed * 0.22) * 0.50;
        split += 0.052 * abs(fract(tile.y * 11.0 - seed) - 0.5);
        crack = min(crack, abs(tile.x - split) - release * 0.072);
        if (crack < 0.0) {
            discard;
        }
        edge = hairline(crack, 0.005 + release * 0.008);
        gloss = 1.0 - smoothstep(0.0, 0.19, abs(tile.x + tile.y * 0.36 - release * 2.0 + 0.4 * seed));
        p = rotate_point(tile, heading);
    }

    float r = length(p);
    if (r > 1.16) {
        discard;
    }
    float a = atan(p.y, p.x + 0.00001);
    vec3 gold = vec3(1.0, 0.76, 0.38);
    vec3 hue = kamui ? vec3(1.0, 0.065, 0.23) : vec3(1.0, 0.34, 0.51);
    vec3 moon = kamui ? vec3(0.71, 0.79, 1.0) : vec3(1.0, 0.95, 0.78);
    float phase = age * 1.32 + charge * 0.83;
    vec2 uv = 0.5 + rotate_point(p, phase) * 0.50;
    vec4 seal = texture(TEXTURE, clamp(uv, vec2(0.0), vec2(1.0)));
    float light = 0.5 + 0.5 * cos(a * 2.0 - phase * 4.0);
    float rim = hairline(r - 0.965, 0.003) + hairline(r - 1.0, 0.001);
    rim += hairline(r - 0.989, 0.009) * smoothstep(0.52, 0.94, cos(a * 8.0 - phase));
    float bloom = exp(-17.0 * abs(r - 0.93)) * (0.12 + 0.32 * light);
    float field = 1.0 - smoothstep(0.87, 0.966, r);
    vec2 tilt = rotate_point(p, -phase * 0.66);
    float eclipse = length(tilt + vec2(0.05 + 0.15 * charge, -0.07));
    float crescent = smoothstep(0.415, 0.435, eclipse) * (1.0 - smoothstep(0.43, 0.441, r));
    float pearl = exp(-abs(r - 0.44) * 12.0);
    float ray = pow(max(0.0, cos(a * 5.0 + phase * 1.6)), 5.0);
    float flower = hairline(r - (0.224 + 0.13 * cos(a * 5.0 + phase * 1.6)), 0.006);
    float inner = ward ? 0.0 : 1.0;
    float mark = (kamui ? crescent : flower + ray * pearl) * inner;
    float line = seal.a * (0.8 + 0.6 * light);
    vec3 color = mix(vec3(0.066, 0.018, 0.085), hue * 0.28, pearl * charge);
    color += mix(hue, gold, kamui ? 0.19 : 0.72) * (line + bloom + rim * 0.74);
    color += moon * (rim * light + line * light * 0.62 + mark * (0.52 + 0.76 * charge));
    color += (moon * edge * 1.65 + vec3(0.6, 0.74, 1.0) * gloss * 0.75) * field;
    color += hue * pearl * (0.25 + 0.22 * charge) * inner;
    float alpha = field * (ward ? 0.18 * smoothstep(0.45, 0.92, r) : 0.89);
    alpha += line + rim + bloom + mark;
    COLOR = vec4(color, min(alpha, 1.0) * opacity);
}
