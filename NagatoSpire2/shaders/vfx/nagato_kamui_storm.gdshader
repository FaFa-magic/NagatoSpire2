shader_type canvas_item;
render_mode unshaded;

// Foreground thunderstorm color-grade, wind-gusting multi-depth slanted downpour,
// water-level spray mist, and dramatic lightning exposure crest (in CombatVfxContainer).
uniform float elapsed = 0.0;
uniform float strength : hint_range(0.0, 1.0) = 0.0;
uniform float lightning : hint_range(0.0, 1.0) = 0.0;
uniform vec2 light_origin = vec2(0.22, 0.16);
uniform vec2 canvas_size = vec2(1920.0, 1080.0);

float hash21(vec2 cell) {
    cell = fract(cell * vec2(127.1, 311.7));
    cell += dot(cell, cell + 31.4);
    return fract(cell.x * cell.y);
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

float rain_layer(vec2 pixels, float lane_width, float row_height, float speed, float wind, float thickness, float min_len, float max_len, float seed) {
    vec2 flow = vec2(
        (pixels.x - pixels.y * wind) / lane_width,
        (pixels.y - elapsed * speed) / row_height
    );
    vec2 cell = floor(flow);
    vec2 local = fract(flow);
    float r = hash21(cell + seed);
    float cx = 0.14 + hash21(cell + seed + 19.7) * 0.72;
    float dx = abs(local.x - cx) * lane_width;
    float dy = (local.y - (0.16 + r * 0.62)) * row_height;
    float line = 1.0 - smoothstep(thickness * 0.22, thickness + 0.65, dx);
    float len = mix(min_len, max_len, r);
    // Sharp tapered droplet head fading smoothly into motion-blurred tail
    float trail = smoothstep(-len, -len * 0.35, dy) * (1.0 - smoothstep(-1.2, 2.4, dy));
    return line * trail * mix(0.40, 1.0, r);
}

void fragment() {
    vec4 tint = COLOR;
    vec2 pixels = UV * canvas_size;

    // Breathing storm squall wind tilt
    float gust = 0.22 + 0.048 * sin(elapsed * 0.62) + 0.018 * sin(elapsed * 1.9);

    // Directional lightning exposure falloff
    vec2 light_delta = (UV - light_origin) / vec2(0.85, 0.90);
    float exposure = exp(-dot(light_delta, light_delta) * 0.95);
    float directional_flash = lightning * mix(0.55, 1.0, exposure);
    float restored_light = mix(directional_flash, lightning, smoothstep(0.72, 1.0, lightning));

    // Dramatic dark storm-night grading + cinematic edge vignette (stronger at edges, readable center)
    vec2 vig_d = (UV - vec2(0.5, 0.52)) * vec2(1.18, 1.12);
    float vignette = smoothstep(0.28, 0.92, dot(vig_d, vig_d));
    float base_dark = mix(0.38, 0.68, vignette);
    float shade = strength * base_dark * (1.0 - restored_light * 0.92);
    vec3 shade_color = vec3(0.016, 0.030, 0.068);

    // Two foreground rain depths: sharp midground needles + fast bokeh near-camera streaks
    float mid_rain = rain_layer(pixels + vec2(37.0, 11.0), 34.0, 168.0, 1180.0, gust, 0.72, 24.0, 56.0, 3.1) * 0.34
        + rain_layer(pixels + vec2(-61.0, 73.0), 48.0, 210.0, 1420.0, gust * 1.06, 0.95, 34.0, 74.0, 7.9) * 0.32;
    float near_rain = rain_layer(pixels + vec2(119.0, -49.0), 96.0, 310.0, 1980.0, gust * 1.14, 1.55, 58.0, 118.0, 13.4) * 0.24;

    float rain = mid_rain + near_rain;
    // Slight attenuation near very bottom so hand cards stay crisp
    float bottom_relief = mix(1.0, 0.60, smoothstep(0.76, 1.0, UV.y));
    float rain_alpha = clamp(rain * strength * bottom_relief * (0.95 + directional_flash * 1.35), 0.0, 0.74);

    // Subtle blowing water-spray mist hugging the pond floor
    float spray_zone = smoothstep(0.68, 0.98, UV.y);
    float spray_n = vnoise(vec2(UV.x * 5.0 - elapsed * 0.28, UV.y * 4.5));
    float spray_alpha = spray_zone * smoothstep(0.36, 0.85, spray_n) * strength * (0.11 + directional_flash * 0.14);

    // Cold silver-blue lightning exposure pulse (high contrast without whiteout wash)
    float flash_alpha = strength * 0.16 * pow(lightning, 1.45) * mix(0.70, 1.15, exposure);

    vec3 rain_color = mix(vec3(0.62, 0.76, 0.94), vec3(0.96, 0.99, 1.0), clamp(directional_flash * 1.15, 0.0, 1.0));
    vec3 spray_color = mix(vec3(0.32, 0.46, 0.64), vec3(0.76, 0.88, 1.0), directional_flash);
    vec3 flash_color = vec3(0.84, 0.92, 1.0);

    // Premultiplied front-to-back clean blend
    vec3 rgb = shade_color * shade;
    float a = shade;

    rgb = rgb * (1.0 - spray_alpha) + spray_color * spray_alpha;
    a = spray_alpha + a * (1.0 - spray_alpha);

    rgb = rgb * (1.0 - flash_alpha) + flash_color * flash_alpha;
    a = flash_alpha + a * (1.0 - flash_alpha);

    rgb = rgb * (1.0 - rain_alpha) + rain_color * rain_alpha;
    a = rain_alpha + a * (1.0 - rain_alpha);

    COLOR = vec4(rgb / max(a, 0.0001), clamp(a, 0.0, 0.92)) * tint;
}
