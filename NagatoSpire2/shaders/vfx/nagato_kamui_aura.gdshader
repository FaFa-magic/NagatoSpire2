shader_type canvas_item;
render_mode unshaded;

uniform bool wisps = false;
uniform float elapsed = 0.0;

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

vec2 gradient(vec2 cell) {
    float angle = hash(cell) * 6.2831853;
    return vec2(cos(angle), sin(angle));
}

// Triangular gradient noise avoids the square value-noise cells becoming
// visible in the translucent, slowly curling black aura.
float flow_noise(vec2 p) {
    const float skew = 0.3660254;
    const float unskew = 0.2113249;
    vec2 cell = floor(p + (p.x + p.y) * skew);
    vec2 a = p - cell + (cell.x + cell.y) * unskew;
    vec2 step_corner = a.x > a.y ? vec2(1.0, 0.0) : vec2(0.0, 1.0);
    vec2 b = a - step_corner + unskew;
    vec2 c = a - 1.0 + 2.0 * unskew;
    vec3 weights = max(vec3(0.5) - vec3(dot(a, a), dot(b, b), dot(c, c)), vec3(0.0));
    weights *= weights;
    weights *= weights;
    vec3 slopes = vec3(dot(gradient(cell), a), dot(gradient(cell + step_corner), b),
        dot(gradient(cell + 1.0), c));
    return clamp(0.5 + 35.0 * dot(weights, slopes), 0.0, 1.0);
}

float turbulence(vec2 p) {
    return flow_noise(p) * 0.58 + flow_noise(p * 2.03 + vec2(5.3, -2.7)) * 0.28
        + flow_noise(p * 4.13 + vec2(-8.1, 3.4)) * 0.14;
}

void fragment() {
    vec4 tint = COLOR;
    vec2 p = vec2((UV.x - 0.5) * 2.0, 1.0 - UV.y);
    float t = elapsed;
    vec2 flow = vec2(p.x * 3.0, p.y * 3.7 - t * 0.65);
    vec2 curl = vec2(flow_noise(flow * 0.68 + vec2(2.1, t * 0.12)),
        flow_noise(flow * 0.72 + vec2(7.4, -3.2))) - 0.5;
    float n = turbulence(flow + curl * 1.35);
    float edge = (1.0 - smoothstep(0.76, 0.99, abs(p.x))) * smoothstep(0.0, 0.065, p.y);
    if (wisps) {
        // An ink-dark spiritual presence, not combustion: broad soft curls,
        // no incandescent core, sparks, emissive rim or warm flame palette.
        float bent_x = p.x + curl.x * (0.10 + p.y * 0.23);
        float side = smoothstep(0.18, 0.62, abs(bent_x));
        float height = mix(0.34, 0.84, side) + 0.10 * (n - 0.35);
        float rise = p.y / max(height, 0.12);
        float filaments = flow_noise(vec2(bent_x * 6.0 + curl.x, p.y * 3.8 - t * 0.95));
        float density = 0.62 - rise * 0.46 + (n - 0.5) * 0.55 + (filaments - 0.5) * 0.18;
        float wisp = smoothstep(0.08, 0.52, density)
            * (1.0 - smoothstep(0.62, 1.20, rise));
        wisp *= mix(0.22, 1.0, side) * (1.0 - smoothstep(0.58, 0.94, abs(bent_x)));
        vec3 color = mix(vec3(0.009, 0.013, 0.020), vec3(0.048, 0.055, 0.067), n);
        COLOR = vec4(color, wisp * edge * 0.54) * tint;
    } else {
        float silhouette = 1.0 - smoothstep(0.52, 1.06, length(vec2(p.x, (p.y - 0.39) * 1.35)));
        float hollow = mix(0.32, 1.0, smoothstep(0.12, 0.6, abs(p.x)));
        float smoke = smoothstep(0.23, 0.77, n) * silhouette * hollow * edge;
        vec3 color = mix(vec3(0.012, 0.017, 0.024), vec3(0.052, 0.059, 0.071), n);
        COLOR = vec4(color, smoke * 0.32) * tint;
    }
}
