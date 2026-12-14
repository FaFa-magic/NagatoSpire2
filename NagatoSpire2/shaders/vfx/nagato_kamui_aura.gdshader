shader_type canvas_item;
render_mode unshaded;

// Stylized anime ink-black cursed flame ("墨染黑炎") with incandescent crimson-vermilion rim.
// layer_mode = 0.0: Towering back mantle behind Nagato.
// layer_mode = 1.0: Foreground curling wisps wrapping lower hem and outer shoulders (hollow face center).
uniform float elapsed = 0.0;
uniform float intensity : hint_range(0.0, 2.2) = 1.0;
uniform float layer_mode = 0.0;
uniform float wind_lean = -0.24;
uniform float lightning_rim : hint_range(0.0, 1.0) = 0.0;
uniform float dark_highlight : hint_range(0.0, 1.0) = 0.0;

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

vec2 grad2(vec2 cell) {
    float a = hash21(cell) * 6.2831853;
    return vec2(cos(a), sin(a));
}

float snoise(vec2 p) {
    const float K1 = 0.366025404;
    const float K2 = 0.211324865;
    vec2 i = floor(p + (p.x + p.y) * K1);
    vec2 a = p - i + (i.x + i.y) * K2;
    vec2 o = (a.x > a.y) ? vec2(1.0, 0.0) : vec2(0.0, 1.0);
    vec2 b = a - o + K2;
    vec2 c = a - 1.0 + 2.0 * K2;
    vec3 h = max(0.5 - vec3(dot(a, a), dot(b, b), dot(c, c)), 0.0);
    vec3 n = h * h * h * h * vec3(
        dot(a, grad2(i)),
        dot(b, grad2(i + o)),
        dot(c, grad2(i + 1.0))
    );
    return clamp(0.5 + 34.0 * (n.x + n.y + n.z), 0.0, 1.0);
}

float fbm(vec2 p) {
    float v = 0.0;
    v += snoise(p) * 0.54;
    v += snoise(p * 2.07 + vec2(4.7, -3.1)) * 0.29;
    v += snoise(p * 4.19 + vec2(-6.3, 2.9)) * 0.17;
    return v;
}

void fragment() {
    vec4 tint = COLOR;
    // Normalized coordinates: x in [-1, 1], y in [0 (feet) .. 1 (above head)]
    vec2 p = vec2((UV.x - 0.5) * 2.0, 1.0 - UV.y);

    // Subtle stepped anime cadence blended with fluid motion for crisp licking tongues
    float stepped = floor(elapsed * 18.0) / 18.0;
    float t = mix(elapsed, stepped, 0.26);

    // Storm wind curves the upper flame tongues organically
    float lean = wind_lean * (0.25 + p.y * p.y * 1.15) * (0.85 + 0.15 * sin(elapsed * 2.1 + p.y * 3.0));
    vec2 fp = vec2(p.x - lean, p.y);

    // Two-stage upward domain warping for licking anime flame tendrils
    vec2 warp_uv = vec2(fp.x * 2.6, fp.y * 2.3 - t * 1.55);
    vec2 curl = vec2(
        snoise(warp_uv + vec2(1.7, t * 0.25)) - 0.5,
        snoise(warp_uv * 1.35 + vec2(7.3, -2.4 - t * 0.45)) - 0.5
    );

    float n_main = fbm(vec2(fp.x * 3.4, fp.y * 3.1 - t * 2.05) + curl * 1.45);
    float n_licks = fbm(vec2(fp.x * 6.2 + curl.x * 1.6, fp.y * 4.6 - t * 2.95));
    float n_detail = snoise(vec2(fp.x * 10.5, fp.y * 8.2 - t * 3.85) + curl * 1.1);

    // Safe outer margins so quad edges are never visible
    float bounds = (1.0 - smoothstep(0.76, 0.99, abs(p.x)))
        * smoothstep(0.0, 0.055, p.y)
        * (1.0 - smoothstep(0.88, 1.0, p.y));

    float field = 0.0;
    float smoke_halo = 0.0;

    if (layer_mode < 0.5) {
        // BACK MANTLE: broad cursed hearth around Nagato towering into sharp flame crowns
        float width_profile = mix(0.68, 0.26, pow(clamp(p.y, 0.0, 1.0), 0.72));
        float dist_x = abs(fp.x) / max(width_profile, 0.14);

        // Multi-tongue flame height modulation (taller flanks + fierce central spire)
        float crown_wave = 0.12 * sin(fp.x * 7.5 + t * 2.4) + 0.08 * cos(fp.x * 13.0 - t * 3.1);
        float max_h = clamp(0.90 - dist_x * 0.34 + crown_wave + (n_main - 0.5) * 0.34, 0.24, 0.98);
        float rise = p.y / max_h;

        float body = 1.0 - smoothstep(0.28, 1.08, dist_x);
        float vertical_mask = (1.0 - smoothstep(0.20, 1.06, rise)) * smoothstep(0.0, 0.08, p.y);

        // Combine sculpted envelope with turbulent upward licking tongues
        field = body * vertical_mask * 1.08
            + (n_main - 0.44) * 0.68 * vertical_mask
            + (n_licks - 0.48) * 0.44 * smoothstep(0.08, 0.75, p.y) * (1.0 - smoothstep(0.75, 1.15, rise))
            + (n_detail - 0.52) * 0.18 * (1.0 - smoothstep(0.55, 1.1, rise));

        // Subtle detached rising ink-flame droplets near tips
        float droplets = smoothstep(0.72, 0.86, n_licks * n_detail * 1.45)
            * smoothstep(0.35, 0.62, p.y)
            * (1.0 - smoothstep(0.72, 0.96, p.y))
            * (1.0 - smoothstep(0.32, 0.78, abs(fp.x)));
        field = max(field, droplets * 0.56);

        smoke_halo = smoothstep(0.06, 0.34, field + 0.16 * (n_main - 0.4)) * bounds * 0.55;
    } else {
        // FRONT WRAP: curling cursed flame tongues licking across lower hem & outer shoulders
        // Keep Nagato's face & upper torso unobstructed so her Spine & glowing crimson eyes pop
        vec2 face_delta = (p - vec2(0.02, 0.50)) / vec2(0.30, 0.30);
        float face_clear = smoothstep(0.45, 1.15, length(face_delta));

        float hem_band = (1.0 - smoothstep(0.08, 0.40, p.y)) * (1.0 - smoothstep(0.32, 0.74, abs(fp.x)));
        float side_ring = smoothstep(0.16, 0.44, abs(fp.x)) * (1.0 - smoothstep(0.48, 0.84, abs(fp.x)))
            * smoothstep(0.04, 0.22, p.y) * (1.0 - smoothstep(0.48, 0.86, p.y));

        float mask = max(hem_band * 0.95, side_ring * 0.92) * face_clear;
        field = mask * 0.92
            + (n_licks - 0.45) * 0.62 * mask
            + (n_detail - 0.48) * 0.28 * mask;
        smoke_halo = smoothstep(0.08, 0.36, field) * bounds * 0.36;
    }

    field *= bounds * clamp(intensity, 0.0, 2.2);

    // Inverted cel-anime cursed flame bands:
    // outer ethereal dark smoke -> incandescent crimson-vermilion rim -> smoldering blood-crimson -> pitch ink-black core
    float flame_alpha = smoothstep(0.17, 0.27, field);
    float mid_crimson = smoothstep(0.28, 0.42, field);
    float black_core = smoothstep(0.43, 0.56, field);

    // Sharp incandescent hot rim along the flame silhouette boundary
    float rim_band = smoothstep(0.16, 0.26, field) * (1.0 - smoothstep(0.35, 0.50, field));
    float hot_crest = rim_band * smoothstep(0.56, 0.84, n_detail) * (0.75 + 0.25 * sin(elapsed * 9.0 + p.y * 12.0));

    vec3 col_smoke = mix(vec3(0.04, 0.02, 0.07), vec3(0.16, 0.22, 0.34), lightning_rim * 0.45);
    vec3 col_rim = mix(vec3(0.95, 0.13, 0.30), vec3(1.0, 0.38, 0.48), n_detail);
    vec3 col_mid = vec3(0.42, 0.03, 0.11);
    vec3 col_core = vec3(0.018, 0.010, 0.026);
    vec3 col_spark = vec3(1.0, 0.84, 0.82);

    // Boost crimson radiance slightly during total blackout awakening so the black fire blazes dramatically
    float rim_boost = 1.0 + dark_highlight * 0.55 + max(0.0, intensity - 1.0) * 0.45;
    vec3 flame_rgb = mix(col_rim * rim_boost, col_mid, mid_crimson);
    flame_rgb = mix(flame_rgb, col_core, black_core);
    flame_rgb += col_spark * hot_crest * 0.65 * rim_boost;

    // Slight cold lightning highlight on the outer obsidian mantle when thunder cracks
    flame_rgb += vec3(0.28, 0.42, 0.68) * lightning_rim * (1.0 - black_core) * flame_alpha * 0.22;

    float core_opacity = layer_mode < 0.5 ? 0.94 : 0.82;
    float final_alpha = max(smoke_halo * clamp(intensity, 0.0, 1.0), flame_alpha * core_opacity);
    vec3 final_rgb = mix(col_smoke, flame_rgb, smoothstep(0.12, 0.26, field));

    COLOR = vec4(final_rgb, clamp(final_alpha, 0.0, 0.96)) * tint;
}
