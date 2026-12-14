shader_type canvas_item;
render_mode unshaded;

// Back-layer thunderstorm atmosphere (rendered behind combatants in BackCombatVfxContainer):
// - Rolling bruised-indigo storm clouds & drifting wet horizon mist
// - Distant parallax slanted downpour curtain
// - Animated perspective raindrop splash rings & micro-crowns across the Sacred Sakura pond water
// - Dramatic behind-cloud sheet lightning billowing illumination
uniform float elapsed = 0.0;
uniform float strength : hint_range(0.0, 1.0) = 0.0;
uniform float lightning : hint_range(0.0, 1.0) = 0.0;
uniform float sky_peak : hint_range(0.0, 1.0) = 0.0;
uniform vec2 light_origin = vec2(0.22, 0.16);
uniform float cloud_seed = 0.0;
uniform vec2 canvas_size = vec2(1920.0, 1080.0);

float hash21(vec2 p) {
    p = fract(p * vec2(234.34, 435.345));
    p += dot(p, p + 34.23);
    return fract(p.x * p.y);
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

float cloud_fbm(vec2 p) {
    return vnoise(p) * 0.56 + vnoise(p * 2.09 + vec2(5.1, -2.7)) * 0.29 + vnoise(p * 4.21 + vec2(-3.8, 6.4)) * 0.15;
}

float far_rain(vec2 px, float lane_w, float row_h, float speed, float wind, float seed) {
    vec2 flow = vec2((px.x - px.y * wind) / lane_w, (px.y - elapsed * speed) / row_h);
    vec2 cell = floor(flow);
    vec2 loc = fract(flow);
    float r = hash21(cell + seed);
    float cx = 0.15 + hash21(cell + seed + 17.3) * 0.70;
    float dx = abs(loc.x - cx) * lane_w;
    float dy = (loc.y - (0.14 + r * 0.65)) * row_h;
    float line = 1.0 - smoothstep(0.18, 1.15, dx);
    float len = mix(18.0, 42.0, r);
    float trail = smoothstep(-len, -len * 0.45, dy) * (1.0 - smoothstep(-1.5, 2.0, dy));
    return line * trail * mix(0.35, 1.0, r);
}

// Perspective elliptical raindrop ripple + micro vertical splash crown on pond surface
float water_ripples(vec2 uv, vec2 grid, float rate, float seed) {
    // Perspective scaling: closer to bottom = larger ripples
    float depth = smoothstep(0.56, 0.98, uv.y);
    vec2 p = vec2(uv.x * grid.x, uv.y * grid.y);
    vec2 cell = floor(p);
    vec2 loc = fract(p);

    float rnd = hash21(cell + seed);
    float rnd2 = hash21(cell + seed + 29.7);
    float cycle = fract(elapsed * rate * mix(0.75, 1.35, rnd) + rnd2);

    // Sparse active drops per cell
    if (rnd < 0.28) {
        return 0.0;
    }

    vec2 center = vec2(0.25 + rnd * 0.50, 0.25 + rnd2 * 0.50);
    vec2 d = loc - center;
    // Foreshorten vertically for water plane perspective (wide flat ovals)
    float radius = mix(0.05, 0.44, cycle) * mix(0.65, 1.15, depth);
    float dist = length(vec2(d.x, d.y * 2.65));

    float ring_w = mix(0.030, 0.015, cycle);
    float ring = 1.0 - smoothstep(0.0, ring_w, abs(dist - radius));
    // Subtle inner secondary ripple
    float ring2 = (1.0 - smoothstep(0.0, ring_w * 0.9, abs(dist - radius * 0.58))) * 0.48 * smoothstep(0.18, 0.45, cycle);

    // Tiny vertical water-crown splash tick right at drop impact
    float splash_t = 1.0 - smoothstep(0.0, 0.16, cycle);
    float splash_x = 1.0 - smoothstep(0.0, 0.045, abs(d.x));
    float splash_y = smoothstep(0.0, 0.03, -d.y) * (1.0 - smoothstep(0.05, 0.16, -d.y));
    float splash = splash_t * splash_x * splash_y * 1.45;

    float fade = smoothstep(0.0, 0.08, cycle) * (1.0 - smoothstep(0.45, 1.0, cycle));
    return (ring + ring2) * fade + splash;
}

void fragment() {
    vec2 px = UV * canvas_size;
    float gust = 0.21 + 0.04 * sin(elapsed * 0.62);

    // 1. Dark rolling upper storm clouds (y < 0.46)
    float sky_zone = 1.0 - smoothstep(0.24, 0.54, UV.y);
    vec2 cloud_uv = vec2(UV.x * 4.5 + elapsed * 0.032 + cloud_seed, UV.y * 3.8 + elapsed * 0.008);
    float clouds = cloud_fbm(cloud_uv);
    float dark_clouds = sky_zone * smoothstep(0.22, 0.78, clouds) * 0.48 * strength;

    // 2. Drifting storm mist over the flooded pond horizon (y = 0.42..0.78)
    float mist_band = smoothstep(0.36, 0.56, UV.y) * (1.0 - smoothstep(0.68, 0.94, UV.y));
    float mist_n = cloud_fbm(vec2(UV.x * 3.4 - elapsed * 0.085, UV.y * 5.2));
    float mist_alpha = mist_band * smoothstep(0.34, 0.80, mist_n) * (0.20 + lightning * 0.14) * strength;

    // 3. Distant atmospheric sheet rain curtain
    float distant_rain = far_rain(px, 19.0, 118.0, 690.0, gust, 2.1) * 0.24
        + far_rain(px + vec2(57.0, 31.0), 31.0, 165.0, 920.0, gust, 6.4) * 0.20;
    float rain_alpha = clamp(distant_rain * strength * (0.72 + lightning * 0.95), 0.0, 0.48);

    // 4. Pond surface raindrop ripples & micro-splashes (y = 0.57..0.98)
    float water_mask = smoothstep(0.57, 0.67, UV.y) * (1.0 - smoothstep(0.95, 1.0, UV.y));
    float rip = water_ripples(UV, vec2(15.0, 14.0), 1.55, 1.7) * 0.58
        + water_ripples(UV + vec2(0.031, 0.019), vec2(23.0, 20.0), 2.10, 8.3) * 0.42;
    float ripple_alpha = clamp(rip * water_mask * strength * (0.58 + lightning * 0.72), 0.0, 0.78);

    // 5. Dramatic behind-cloud sheet lightning glow illuminating cloud billows
    vec2 halo_d = (UV - light_origin) / vec2(0.44, 0.30);
    float cloud_reach = exp(-dot(halo_d, halo_d) * 1.45);
    float cloud_billow = mix(0.45, 1.0, clouds);
    float sky_glow = clamp(sky_peak * strength * sky_zone * cloud_reach * cloud_billow * 0.92, 0.0, 0.88);

    // Composite premultiplied layers cleanly
    vec3 col_dark = vec3(0.025, 0.042, 0.095);
    vec3 col_mist = mix(vec3(0.28, 0.38, 0.54), vec3(0.68, 0.80, 0.96), lightning);
    vec3 col_rain = mix(vec3(0.46, 0.58, 0.78), vec3(0.86, 0.93, 1.0), lightning);
    vec3 col_rip = mix(vec3(0.56, 0.76, 0.92), vec3(0.95, 0.98, 1.0), lightning);
    vec3 col_bolt = vec3(0.76, 0.87, 1.0);

    vec3 accum_rgb = col_dark * dark_clouds;
    float accum_a = dark_clouds;

    accum_rgb = accum_rgb * (1.0 - mist_alpha) + col_mist * mist_alpha;
    accum_a = mist_alpha + accum_a * (1.0 - mist_alpha);

    accum_rgb = accum_rgb * (1.0 - sky_glow) + col_bolt * sky_glow;
    accum_a = sky_glow + accum_a * (1.0 - sky_glow);

    accum_rgb = accum_rgb * (1.0 - rain_alpha) + col_rain * rain_alpha;
    accum_a = rain_alpha + accum_a * (1.0 - rain_alpha);

    accum_rgb = accum_rgb * (1.0 - ripple_alpha) + col_rip * ripple_alpha;
    accum_a = ripple_alpha + accum_a * (1.0 - ripple_alpha);

    COLOR = vec4(accum_rgb / max(accum_a, 0.0001), clamp(accum_a, 0.0, 0.94)) * COLOR;
}
