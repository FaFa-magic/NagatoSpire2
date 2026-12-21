shader_type canvas_item;

float flare(vec2 p, float size) {
    p = abs(p) / size;
    return 1.0 - smoothstep(0.7, 1.1, p.x + p.y + 10.0 * p.x * p.y);
}

float shard(vec2 p, vec2 size) {
    return 1.0 - smoothstep(0.75, 1.1, dot(abs(p) / size, vec2(1.0)));
}

void fragment() {
    vec2 uv = (UV - 0.5) * 84.0;
    vec2 p = vec2(uv.x - uv.y, uv.x + uv.y) * 0.707107;
    float t = TIME * 1.5;
    float pulse = sin(t);
    float x = p.x / 35.0;
    float taper = max(0.0, 1.0 - abs(x));
    float wave = sin(6.0 * x + t) * taper;
    float width = (12.7 + 0.85 * pulse) * taper * (1.0 + 0.68 * abs(x));
    float y = p.y - 1.7 * sin(x * 5.0) - 0.85 * wave;
    float d = max(abs(y) - width, abs(p.x) - 35.0);
    vec3 ink = vec3(0.09, 0.025, 0.22);
    vec3 pink = vec3(1.0, 0.28, 0.63);
    vec3 frost = vec3(0.27, 0.89, 1.0);
    vec3 pearl = vec3(1.0, 0.93, 1.0);
    vec3 rim = mix(frost, pink, smoothstep(-6.0, 6.0, y + 3.0 * wave));
    vec2 core = vec2(p.x * 0.61, y);
    float r = length(core);
    float angle = atan(core.y, core.x + 0.0001) + 0.32 * r - t;
    float spiral = pow(0.5 + 0.5 * sin(angle * 2.0), 3.0);
    vec3 color = mix(ink, vec3(0.34, 0.12, 0.74), 0.45 + 0.45 * sin(r * 0.8 + t));
    color += mix(frost, pink, 0.5 + 0.5 * cos(angle)) * spiral * (1.0 - smoothstep(1.0, 15.0, r));
    color = mix(color, rim, 0.84 * smoothstep(-5.0, -1.0, d));
    color = mix(color, pearl, 0.94 * (1.0 - smoothstep(0.0, 1.3, abs(d + 0.8))));
    color = mix(color, ink, smoothstep(0.0, 1.6, d));
    float alpha = 1.0 - smoothstep(1.4, 2.8, d);
    float haze = 0.42 * (1.0 - smoothstep(0.0, 10.0, abs(d)));
    color = mix(rim, color, alpha);
    alpha = max(alpha, haze);

    float arc = abs(length(vec2(p.x * 0.51, p.y - x * 2.8)) - 17.1 - 0.6 * pulse);
    float sweep = (1.0 - smoothstep(0.0, 1.45, arc)) * smoothstep(-60.0, 130.0, p.x * p.y);
    float glass = max(shard(p - vec2(22.0, -12.5 + pulse), vec2(6.0, 2.5)),
                      shard(p - vec2(-20.0, 13.0 - pulse), vec2(5.5, 2.0)));
    color = mix(color, mix(ink, rim, 0.52), max(glass, sweep));
    alpha = max(alpha, max(glass, sweep));

    float stars = max(flare(uv, 8.5 + 1.5 * pulse), flare(uv - vec2(5.0, -25.0), 5.0 - pulse));
    stars = max(stars, flare(uv + vec2(24.0, -3.5), 3.5 + pulse));
    color = mix(color, pearl, stars);
    alpha = max(alpha, stars);
    COLOR = vec4(color, alpha * COLOR.a);
}
