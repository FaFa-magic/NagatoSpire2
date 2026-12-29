shader_type canvas_item;
render_mode unshaded;

uniform vec4 frame = vec4(338.0, 177.0, 1592.0, 847.0);
uniform vec4 panes[4];
uniform bool submerged = false;
uniform vec4 lamps = vec4(-1.0);
varying vec4 tint;

void vertex() {
    tint = COLOR;
}

vec3 lantern(vec3 color, vec2 pixel, vec4 pane, float lit) {
    vec2 offset = pixel - pane.xy;
    vec2 p = vec2(offset.x + 0.16 * offset.y, offset.y - 0.13 * offset.x) / pane.zw;
    if (max(abs(p.x), abs(p.y)) > 1.65)
        return color;

    float mask = 1.0 - smoothstep(0.89, 1.08, max(abs(p.x), abs(p.y)));
    float pulse = 0.88 + sin(TIME * 3.4 + pane.x) * 0.12;
    float light = dot(color, vec3(0.29, 0.57, 0.14));
    vec3 gold = mix(vec3(0.5,0.14,0.025), vec3(1.0,0.94,0.47), sqrt(light));
    vec3 blue = mix(vec3(0.017,0.052,0.18),vec3(0.15,0.57,0.82), light);
    vec3 rim = mix(vec3(0.47,0.92,1.0),vec3(1.0,0.83,0.32),lit);
    color = mix(color, mix(blue, gold, lit), mask * 0.95);
    color += rim * pulse * (0.10 + 0.4 * lit) * exp(-dot(p,p) * 1.5);
    float seal = abs(offset.x) + abs(offset.y);
    color = mix(color, mix(vec3(0.012,0.092,0.30),vec3(0.29,0.07,0.02),lit), 1.0 - smoothstep(36.0,38.0,seal));
    return mix(color, rim, 1.0 - smoothstep(1.0,2.8,abs(seal-35.0)));
}

vec3 drift(vec3 color, vec2 p) {
    vec2 grid = (p - vec2(32.0, 42.0) * TIME) / vec2(246.0, 223.0);
    vec2 id = floor(grid);
    vec2 seed = fract(vec2(0.75487767, 0.56984029) * dot(id, vec2(19.0, 83.0)));
    vec2 q = (fract(grid) - 0.5) * vec2(246.0, 223.0) + 124.0 * (seed - 0.5);
    float phase = seed.y * TAU + TIME;
    q.x += 26.0 * sin(phase * 1.3);
    q.y += 13.0 * sin(phase * 1.7);
    if (dot(q, q) > 324.0)
        return color;

    float angle = 0.9 + 1.6 * sin(phase);
    vec2 axis = vec2(cos(angle), sin(angle));
    q = vec2(dot(q, axis), dot(q, vec2(-axis.y, axis.x))) / (5.0 + 9.0 * seed.x);
    q.y = (q.y + 0.26 * q.x * q.x) / (0.2 + 0.32 * abs(sin(phase * 2.1)));
    float shape = length(q) + 0.24 * abs(q.y) + smoothstep(0.86, 1.0, q.x) * 0.22;
    float alpha = 1.0 - smoothstep(0.78, 1.08, shape);
    vec3 petal = mix(vec3(0.89, 0.24, 0.36), vec3(1.0, 0.78, 0.75), clamp(seed.y + q.y * 0.31, 0.0, 1.0));
    return mix(color, petal, alpha * mix(0.36, 0.88, seed.x));
}

void fragment() {
    vec2 position = UV * vec2(2560.0, 1200.0);
    vec2 uv = (position - frame.xy) / frame.zw;
    bool procession = panes[0].z > 0.0;
    vec2 sample_uv = uv;
    if (submerged) {
        float current = sin(uv.y * 32.0 + TIME * 1.13) + 0.5 * sin(uv.y * 54.0 - TIME);
        sample_uv.x += 0.0017 * current * smoothstep(0.08, 0.23, distance(uv, vec2(0.25,0.35)));
    } else if (procession && uv.y > 0.86) {
        sample_uv.x += 0.003 * sin(uv.y * 229.0 - TIME * 2.5) * smoothstep(0.86,1.0,uv.y);
    }
    vec3 color = texture(TEXTURE, clamp(sample_uv, vec2(0.0), vec2(1.0))).rgb;
    vec3 ink = mix(vec3(0.034, 0.032, 0.09), vec3(0.124, 0.071, 0.135), sin(UV.y * PI));
    if (procession) {
        ink = vec3(0.062,0.035,0.036) + vec3(0.089,0.053,0.025) * sin(UV.y * PI);
        if (lamps.x >= 0.0 && uv.x < 0.78) {
            vec2 pixel = uv * vec2(1774.0,887.0);
            for (int i = 0; i < 4; i++) {
                color = lantern(color, pixel, panes[i], lamps[i]);
            }
        }
    } else if (submerged) {
        ink = vec3(0.017,0.033,0.088) + vec3(0.023,0.06,0.096) * sin(UV.y * PI);
        float beam = sin(uv.x * 45.0 - uv.y * 19.0 + TIME * 0.72);
        color += vec3(0.055,0.15,0.23) * smoothstep(0.3,1.0,beam) * (1.0 - UV.y) * 0.47;
    } else {
        color = drift(color, position);
        ink += vec3(0.08, 0.035, 0.035) * (1.0 - smoothstep(0.22, 0.85, length(uv - vec2(0.24, 0.5))));
    }

    float side = smoothstep(procession ? 1160.0 : 1000.0, 1270.0, position.x + 8.0 * sin(uv.y * 9.0));
    vec2 edge = min(uv, 1.0 - uv);
    float fade = smoothstep(0.0, 0.08 + 0.18 * side + (submerged ? 0.08 : 0.0), edge.y) * smoothstep(0.0, 0.06 + 0.38 * side, edge.x);
    COLOR = vec4(mix(ink, color, fade * (1.0 - side * (submerged ? 0.95 : 0.86))), 1.0) * tint;
}
