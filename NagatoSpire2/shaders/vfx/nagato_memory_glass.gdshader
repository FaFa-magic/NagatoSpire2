shader_type canvas_item;
render_mode unshaded;

uniform float elapsed;
const vec3 ICE = vec3(0.62, 0.82, 1.0);
const vec3 ROSE = vec3(1.0, 0.41, 0.46);
const vec3 PEARL = vec3(1.0, 0.88, 0.66);
const vec3 INK = vec3(0.044, 0.036, 0.095);

varying vec3 facet;
varying vec4 rim;
varying vec4 motion;
varying vec2 edge_axis;

vec3 rotate_about(vec3 v, vec3 axis, float ang) {
    float c = cos(ang);
    return c * v + sin(ang) * cross(axis, v) + axis * (1.0 - c) * dot(v, axis);
}

void vertex() {
    vec2 pivot = CUSTOM0.xy;
    float k = abs(CUSTOM0.z) - 1.0;
    float side = sign(CUSTOM0.z);
    float layer = CUSTOM0.w;
    vec3 r = fract(k * vec3(23.71, 9.37, 59.71));
    float lag = 0.093 * (0.5 - pivot.x / 262.4);
    float split = smoothstep(lag + 0.06, lag + 0.185, elapsed);
    float t = max(0.0, elapsed - 0.172 - lag * 0.60 - r.y * 0.037);
    float lift = 1.0 - exp(-t * 5.6);
    float travel = 0.45 * lift + t * 0.40;
    float twist = travel * mix(-6.2, 6.2, k);
    vec3 axis = normalize(vec3(2.0 * r.xy - 1.0, 0.68 * r.z + 0.12));
    vec2 dir = normalize(pivot + vec2(82.0, 75.0) * (r.xy - 0.5));
    vec2 drift = dir * mix(157.0, 394.0, r.z) + vec2(-125.0, -106.0 + 28.0 * side);
    vec3 flight = vec3(drift * travel, (r.x * 625.0 - 317.0) * lift);
    flight.y += 360.0 * t * t;
    float hinge = -0.091 * split * (1.0 - lift) * side;
    vec3 fold = vec3(1.0, 0.0, 0.0);
    float width = mix(2.7, 6.2, CUSTOM1.w);
    vec2 offset = layer == 1.0 ? CUSTOM1.xy * width : vec2(0.0);
    vec3 point = vec3(VERTEX + offset - pivot, layer == 3.0 ? -4.0 : 0.0);
    vec3 local = rotate_about(point, axis, twist) + vec3(pivot, 0.0);
    vec3 place = rotate_about(local, fold, hinge) + flight;
    place.y += 1.7 * split * side;
    float zoom = 1080.0 / (1080.0 - place.z);
    VERTEX = place.xy * zoom;
    facet = rotate_about(rotate_about(vec3(0.0, 0.0, 1.0), axis, twist), fold, hinge);
    float fade = 1.0 - smoothstep(0.61 + k * 0.15, 1.01 + k * 0.31, elapsed);
    float blink = 1.0 - smoothstep(0.0, 0.10, abs(t - 0.08 - 0.56 * r.z));
    if (layer == 4.0) {
        VERTEX += CUSTOM1.xy * (5.0 + 12.0 * blink * r.x) * zoom;
    }
    rim = vec4(layer, elapsed - CUSTOM1.z, CUSTOM1.w, blink);
    motion = vec4(fade, lift, split, k);
    edge_axis = CUSTOM1.xy;
}

void fragment() {
    if (rim.x > 3.5) {
        vec2 d = abs(edge_axis);
        float crosscut = exp(-43.0 * min(d.x, d.y) - 3.8 * max(d.x, d.y));
        float fleck = exp(-dot(d, d) * 35.0) + crosscut;
        vec3 tint = mix(PEARL, ICE, step(0.61, motion.w));
        COLOR = vec4(tint + 0.14, min(1.0, 1.75 * fleck) * rim.w * motion.x * COLOR.a);
    } else {
        vec3 normal = facet * sign(facet.z);
        vec3 ray = reflect(normalize(vec3((UV - 0.5) * 0.55, -1.0)), normal);
        float band = ray.x - 0.43 * ray.y - 0.37;
        float shine = exp(-55.0 * band * band) + 0.35 * exp(-530.0 * (band + 0.3) * (band + 0.3));
        float bounce = exp(-19.0 * pow(abs(ray.y + 0.52 * ray.x - 0.63), 2.0));
        float fresnel = pow(max(0.0, 1.0 - abs(facet.z)), 2.7);
        float turn = motion.y;
        float glint = turn + 0.28 * motion.z * (1.0 - turn);
        vec3 gloss = (ICE * (shine * 0.62 + fresnel * 0.48) + ROSE * bounce * 0.49) * glint;
        vec3 art = facet.z < 0.0 ? INK + 0.18 * COLOR.rgb : COLOR.rgb;
        vec3 light = art * (0.55 + 0.18 * motion.z - 0.23 * turn) + gloss;
        float opacity = motion.x;
        if (rim.x > 0.5) {
            float gap = abs(2.0 - rim.x);
            float lip = 1.0 - smoothstep(0.0, 0.48, gap);
            float hot = 1.0 - smoothstep(0.005, 0.105, rim.y);
            float lit = clamp(0.5 + 0.46 * dot(edge_axis, vec2(0.7, 0.71)) + 0.16 * shine, 0.0, 1.0);
            vec3 edge = mix(INK + ICE * 0.15, PEARL, lit);
            edge += mix(ROSE, PEARL, lip) * (hot * 0.84 + lip * 0.31);
            if (rim.x <= 2.0) {
                float lens = (1.0 - gap) * rim.z;
                vec2 offset = edge_axis * TEXTURE_PIXEL_SIZE * (10.0 + 6.0 * hot) * lens;
                vec3 bent = texture(TEXTURE, UV + offset).rgb;
                bent.r = texture(TEXTURE, UV + offset * 1.36).r;
                light = mix(light, bent * 0.72 + gloss, lens);
                light += mix(ROSE, PEARL, lit) * lens * (0.26 + 0.62 * hot);
                light = mix(light, edge, lip);
            } else {
                float rib = 0.88 + 0.12 * sin(dot(UV, vec2(493.0, 741.0)) + gap * 3.0);
                light = mix(edge, (edge * 0.71 + ICE * 0.16) * rib, gap);
            }
            opacity *= smoothstep(-0.008, 0.015, rim.y);
        }
        COLOR = vec4(light, COLOR.a * opacity);
    }
}
