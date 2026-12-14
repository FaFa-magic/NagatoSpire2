shader_type canvas_item;
render_mode unshaded, blend_add;

// Phase 1 "Divine Miko Advent" descending golden-sakura light pillar & water-surface ripples.
uniform float elapsed = 0.0;
uniform float pillar_alpha : hint_range(0.0, 1.5) = 0.0;
uniform float ripple_progress : hint_range(0.0, 1.0) = 0.0;

float hash11(float x) {
    return fract(sin(x * 127.1) * 43758.5453);
}

float ray_noise(float x) {
    float i = floor(x);
    float f = fract(x);
    f = f * f * (3.0 - 2.0 * f);
    return mix(hash11(i), hash11(i + 1.0), f);
}

void fragment() {
    vec2 p = vec2((UV.x - 0.5) * 2.0, UV.y);

    // Soft cascading sacred sunbeams descending from above toward Nagato's standing point (y ~ 0.84)
    float beam_width = mix(0.56, 0.34, UV.y);
    float radial = 1.0 - smoothstep(0.0, beam_width, abs(p.x));
    float core_beam = 1.0 - smoothstep(0.0, beam_width * 0.42, abs(p.x));

    float rays = ray_noise(p.x * 11.0 + elapsed * 0.45) * 0.55
        + ray_noise(p.x * 23.0 - elapsed * 0.72) * 0.45;
    float vertical_fade = smoothstep(0.0, 0.14, UV.y) * (1.0 - smoothstep(0.78, 0.96, UV.y));

    float pillar = (radial * (0.42 + 0.58 * rays) + core_beam * 0.65) * vertical_fade * pillar_alpha;

    // Radiant water-surface splash halo & expanding golden-cyan concentric ripples at feet (UV.y ~ 0.84)
    vec2 foot = vec2(p.x, (UV.y - 0.84) * 4.4);
    float d = length(foot);
    float pool_glow = exp(-d * d * 4.5) * pillar_alpha * 0.75;

    float r1 = mix(0.06, 0.86, ripple_progress);
    float r2 = mix(0.02, 0.62, max(0.0, ripple_progress - 0.18) / 0.82);
    float ring1 = (1.0 - smoothstep(0.0, 0.045, abs(d - r1))) * (1.0 - smoothstep(0.55, 1.0, ripple_progress));
    float ring2 = (1.0 - smoothstep(0.0, 0.038, abs(d - r2))) * smoothstep(0.18, 0.28, ripple_progress)
        * (1.0 - smoothstep(0.68, 1.0, ripple_progress));

    vec3 gold_col = vec3(1.0, 0.88, 0.56);
    vec3 sakura_col = vec3(1.0, 0.64, 0.78);
    vec3 ripple_col = vec3(0.76, 0.95, 1.0);

    vec3 rgb = mix(sakura_col, gold_col, clamp(core_beam + 0.35, 0.0, 1.0)) * (pillar + pool_glow)
        + mix(gold_col, ripple_col, 0.45) * (ring1 * 0.95 + ring2 * 0.65);

    float alpha = clamp(pillar + pool_glow + ring1 + ring2, 0.0, 1.0);
    COLOR = vec4(rgb, alpha) * COLOR;
}
