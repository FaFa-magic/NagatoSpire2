shader_type canvas_item;
render_mode unshaded;

// Phase 2 Awakening Cut-In Shader (Limbus Company / Azur Lane META style):
// - Diagonal ink-brush slash aperture opening cleanly with incandescent crimson-flame edges
// - Eye-first dark illumination ramp (glowing crimson eyes pierce through pitch darkness first!)
// - Live animated rain streaks & floating scarlet embers across the cut-in frame
uniform float elapsed = 0.0;
uniform float reveal : hint_range(0.0, 1.0) = 0.0;
uniform float face_light : hint_range(0.0, 1.2) = 0.0;
uniform float eye_boost : hint_range(0.0, 2.5) = 1.0;
uniform vec2 left_eye;
uniform vec2 right_eye;
uniform float slash_out : hint_range(0.0, 1.0) = 0.0;
uniform float zoom : hint_range(0.95, 1.18) = 1.02;

float hash21(vec2 p) {
    uvec2 cell = uvec2(ivec2(p));
    uint h = cell.x * 1597334677u ^ cell.y * 3812015801u;
    h = (h ^ (h >> 16u)) * 2246822519u;
    return float(h ^ (h >> 13u)) / 4294967296.0;
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
        mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x),
        f.y
    );
}

void fragment() {
    // Subtle slow cinematic push-in zoom
    vec2 cuv = (UV - 0.5) / zoom + 0.5;
    vec4 tex = texture(TEXTURE, clamp(cuv, vec2(0.0), vec2(1.0)));

    // Diagonal horizontal cinema band with ink-brush ragged flame border
    float tilt = (UV.x - 0.5) * -0.055;
    float dist_y = abs(UV.y - 0.5 - tilt);
    float brush_n = vnoise(vec2(UV.x * 16.0 - elapsed * 2.2, UV.y * 10.0)) * 0.032
        + vnoise(vec2(UV.x * 34.0 + elapsed * 3.6, UV.y * 20.0)) * 0.014;

    float half_height = mix(0.0, 0.345, reveal) * (1.0 - slash_out);
    float band_mask = 1.0 - smoothstep(half_height - 0.015, half_height + 0.018, dist_y - brush_n);

    // Incandescent crimson-ink border right along the slash rim
    float border = smoothstep(half_height - 0.032, half_height - 0.004, dist_y - brush_n)
        * (1.0 - smoothstep(half_height + 0.004, half_height + 0.030, dist_y - brush_n))
        * smoothstep(0.02, 0.12, reveal) * (1.0 - slash_out);

    // Detect luminous crimson eyes in the cut-in artwork (high R relative to G & B)
    vec2 eye = cuv.x < 0.5 ? left_eye : right_eye;
    vec2 offset = (cuv - eye) / vec2(0.018, 0.026);
    float iris = 1.0 - smoothstep(0.60, 1.15, dot(offset, offset));
    float redness = iris * smoothstep(0.12, 0.56, tex.r - max(tex.g, tex.b)) * smoothstep(0.22, 0.58, tex.r);

    // In early awakening, the face stays plunged in near-total shadow while crimson eyes burn intensely!
    vec3 shadowed_face = tex.rgb * mix(0.05, 1.05, face_light);
    vec3 glowing_eyes = vec3(1.0, 0.14, 0.28) * redness * eye_boost * 1.15
        + vec3(1.0, 0.78, 0.80) * pow(redness, 3.0) * eye_boost * 0.85;
    vec3 base_rgb = shadowed_face + glowing_eyes * (1.0 - 0.88 * face_light);

    // Subtle animated rain streaks slashing across the cut-in
    vec2 rflow = vec2((UV.x * 1920.0 + UV.y * 1080.0 * 0.36) / 42.0, (UV.y * 1080.0 - elapsed * 1750.0) / 220.0);
    vec2 rcell = floor(rflow);
    vec2 rloc = fract(rflow);
    float rr = hash21(rcell + 5.7);
    float rdx = abs(rloc.x - (0.2 + rr * 0.6)) * 42.0;
    float rdy = (rloc.y - 0.5) * 220.0;
    float rstreak = (1.0 - smoothstep(0.3, 1.6, rdx)) * smoothstep(-65.0, -10.0, rdy) * (1.0 - smoothstep(-2.0, 4.0, rdy));
    base_rgb += vec3(0.70, 0.82, 1.0) * rstreak * mix(0.08, 0.34, smoothstep(0.08, 0.22, abs(cuv.x - 0.5))) * face_light;

    // Combine crimson slash edge glow
    vec3 edge_col = mix(vec3(0.95, 0.12, 0.28), vec3(1.0, 0.74, 0.78), smoothstep(0.35, 0.85, brush_n * 24.0));
    vec3 final_rgb = base_rgb * band_mask + edge_col * border * 1.35;

    // Smooth vignette fade at outer left/right extremes
    float side_fade = 1.0 - smoothstep(0.84, 1.0, abs(UV.x - 0.5) * 2.0);
    float final_alpha = clamp(max(band_mask * side_fade, border), 0.0, 1.0) * COLOR.a;

    COLOR = vec4(final_rgb, final_alpha);
}
