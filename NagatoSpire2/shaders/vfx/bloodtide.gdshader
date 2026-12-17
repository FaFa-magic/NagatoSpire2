shader_type canvas_item;
render_mode unshaded;

void fragment() {
    vec2 p = UV;
    float t = TIME * 1.45;
    float edge = min(p.x, 1.0 - p.x);
    float swell = sin(19.0 * p.x + t) * 0.009 + sin(34.0 * p.x - t * 1.5) * 0.004;
    float pool = p.y - 0.942 + swell + 0.084 * exp(-edge * 15.0);
    float rim = 0.03 + 0.008 * sin(p.y * 26.0 - t * 1.7) - edge;
    float border = max(pool, rim);
    float foam = 1.0 - smoothstep(0.0, 0.005, abs(border));
    float glow = exp(-abs(border) * 48.0);
    float flow = sin(27.0 * (p.x + p.y) - t * 2.0);
    vec3 ink = mix(vec3(0.24, 0.015, 0.22), vec3(0.86, 0.025, 0.23), 0.5 + flow * 0.5);
    ink = mix(ink, vec3(1.0, 0.62, 0.76), foam * 0.9);
    float alpha = max(0.83 * smoothstep(-0.002, 0.004, border), glow * 0.72);
    if (edge < 0.115) {
        float lane = (p.y + t * 0.081) * 5.0 + step(0.5, p.x) * 0.5;
        vec2 q = vec2(edge - 0.065 - 0.015 * sin(t + floor(lane) * 7.0), (fract(lane) - 0.5) * 0.28);
        float bead = length(q * vec2(1.0, 0.65)) + min(q.y, 0.0) * 0.31;
        float drop = 1.0 - smoothstep(0.009, 0.013, bead);
        ink = mix(ink, vec3(1.0, 0.12, 0.31) + vec3(0.0, 0.6, 0.42) * (1.0 - smoothstep(0.0, 0.007, bead)), drop);
        alpha = max(alpha, drop);
    }
    float pulse = 0.5 + 0.5 * sin(t * 2.7);
    float crest = length((p - vec2(0.79, 0.389)) * vec2(1.0, 1.407));
    float halo = (1.0 - smoothstep(0.05, 0.116, crest)) * (0.34 + pulse * 0.25);
    float eddy = abs(crest - 0.094 - 0.014 * pulse);
    halo += (1.0 - smoothstep(0.0, 0.004, eddy)) * (1.0 - pulse) * 0.5;
    ink = mix(ink, vec3(1.0, 0.07, 0.26), halo);
    alpha = max(halo, alpha * smoothstep(0.12, 0.27, p.y));
    COLOR = vec4(ink, alpha * texture(TEXTURE, UV).a * COLOR.a);
}
