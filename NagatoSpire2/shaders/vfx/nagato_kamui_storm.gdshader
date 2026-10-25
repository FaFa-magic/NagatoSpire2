shader_type canvas_item;
render_mode unshaded;

uniform float elapsed = 0.0;
uniform float strength : hint_range(0.0, 1.0) = 0.0;
uniform float lightning : hint_range(0.0, 1.0) = 0.0;
uniform float sky_peak : hint_range(0.0, 1.0) = 0.0;
uniform float front_flash : hint_range(0.0, 1.0) = 0.0;
uniform vec2 light_origin = vec2(0.17, 0.17);
uniform float cloud_seed = 0.0;
uniform vec2 canvas_size = vec2(1920.0, 1080.0);

float rain_hash(vec2 cell) {
    return fract(sin(dot(cell, vec2(127.1, 311.7))) * 43758.5453);
}

float cloud_noise(vec2 p) {
    vec2 cell = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(rain_hash(cell), rain_hash(cell + vec2(1.0, 0.0)), f.x),
        mix(rain_hash(cell + vec2(0.0, 1.0)), rain_hash(cell + vec2(1.0, 1.0)), f.x), f.y);
}

float rain_sheet(vec2 pixels, float lane_width, float row_height, float speed, float seed) {
    vec2 flow = vec2((pixels.x - pixels.y * 0.19) / lane_width,
        (pixels.y - elapsed * speed) / row_height);
    vec2 cell = floor(flow);
    vec2 local = fract(flow);
    float random = rain_hash(cell + seed);
    float center = 0.16 + rain_hash(cell + seed + 13.7) * 0.68;
    float dx = abs(local.x - center) * lane_width;
    float dy = (local.y - (0.18 + random * 0.60)) * row_height;
    float width = mix(0.58, 1.02, seed / 10.0);
    float line = 1.0 - smoothstep(width * 0.20, width + 0.55, dx);
    float length = mix(12.0, 38.0, random) * (0.7 + seed * 0.06);
    float trail = smoothstep(-length, -length * 0.65, dy) * (1.0 - smoothstep(-1.5, 2.0, dy));
    return line * trail * mix(0.42, 1.0, random);
}

void fragment() {
    vec4 tint = COLOR;
    vec2 pixels = UV * canvas_size;
    // The long pulse removes darkness and briefly lifts the whole scene above
    // its original brightness; the separate sky flare is stronger and shorter.
    vec2 light_delta = (UV - light_origin) / vec2(0.75, 0.85);
    float exposure = exp(-dot(light_delta, light_delta) * 1.1);
    float directional_flash = lightning * mix(0.60, 1.0, exposure);
    // The direction is visible on the leading/trailing edges of the pulse.
    // At the crest remove darkness everywhere before the restrained exposure lift.
    float restored_light = mix(directional_flash, lightning, smoothstep(0.75, 1.0, lightning));
    float shade = strength * 0.48 * (1.0 - restored_light);
    vec3 shade_color = vec3(0.014, 0.027, 0.058);
    float rain = rain_sheet(pixels, 25.0, 142.0, 780.0, 1.3) * 0.23
        + rain_sheet(pixels + vec2(83.0, 27.0), 41.0, 195.0, 1130.0, 5.7) * 0.29
        + rain_sheet(pixels + vec2(-42.0, 91.0), 69.0, 255.0, 1490.0, 9.2) * 0.28;
    float depth_fade = mix(1.0, 0.62, smoothstep(0.74, 1.0, UV.y));
    float rain_alpha = clamp(rain * strength * depth_fade * (0.90 + directional_flash * 1.20), 0.0, 0.66);
    // A small scene-wide exposure pulse, not a white-out. Its higher power
    // keeps the extra brightness near the crest while the long tail returns dark.
    float scene_flash_alpha = strength * 0.10 * pow(lightning, 1.5);
    float sky_alpha = 0.0;
    if (sky_peak > 0.001 && UV.y < 0.49) {
        // Side openings in the canopy are sky; keep the central trunk and
        // stone combat terrace out of the stronger sky-only flare.
        float side_sky = smoothstep(0.18, 0.34, abs(UV.x - 0.5));
        float sky_mask = side_sky * (1.0 - smoothstep(0.27, 0.49, UV.y));
        vec2 halo = (UV - light_origin) / mix(vec2(0.35, 0.27), vec2(0.28, 0.23), front_flash);
        float reach = exp(-dot(halo, halo) * 1.4);
        vec2 clouds = UV * vec2(8.0, 5.0) + vec2(cloud_seed, cloud_seed * 0.37);
        float mass = cloud_noise(clouds) * 0.68 + cloud_noise(clouds * 2.07 + 7.3) * 0.32;
        // Behind clouds: broad illuminated billows. In front: sharper brighter
        // highlights and a short sky-only forked bolt drawn by the room node.
        float cloud_form = mix(0.55 + mass * 0.45, 0.92 - mass * 0.22, front_flash);
        sky_alpha = clamp(sky_peak * strength * sky_mask * reach * cloud_form
            * mix(0.78, 0.96, front_flash), 0.0, 0.82);
    }
    float flash_alpha = 1.0 - (1.0 - scene_flash_alpha) * (1.0 - sky_alpha);
    float light_alpha = 1.0 - (1.0 - rain_alpha) * (1.0 - flash_alpha);
    vec3 rain_color = mix(vec3(0.60, 0.72, 0.89), vec3(0.93, 0.97, 1.0), directional_flash);
    // Rain is in front of the illumination, so bright clouds cannot wash away
    // its specular streaks. Keep the existing single weather draw pass.
    vec3 light_color = (rain_color * rain_alpha
        + vec3(0.89, 0.94, 1.0) * flash_alpha * (1.0 - rain_alpha)) / max(light_alpha, 0.0001);
    float alpha = light_alpha + shade * (1.0 - light_alpha);
    vec3 premultiplied = light_color * light_alpha + shade_color * shade * (1.0 - light_alpha);
    COLOR = vec4(premultiplied / max(alpha, 0.0001), alpha) * tint;
}
