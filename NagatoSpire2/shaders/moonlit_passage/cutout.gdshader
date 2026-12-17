shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, fog_disabled;

uniform sampler2D art : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 tint : source_color = vec4(1.0);
uniform vec2 crop = vec2(1.0);

uniform bool sky = false;
uniform bool flip = false;

void fragment() {
    vec2 uv = UV * crop;
    if (flip) uv.x = 1.0 - uv.x;
    if (sky) {
        float x = UV.x - 0.5;
        uv.x = 0.435 + 0.454*tanh(4.30*x);
        uv.y = max(0.0, (UV.y - 0.116)*0.744);
    }
    vec4 paper = texture(art, uv);
    if (paper.a < 0.005) discard;
    float pulse = 0.92 + 0.08 * sin(TIME * 2.8 + uv.x * 58.0) + 0.05 * cos(TIME * 5.0);
    float light = smoothstep(0.07, 0.45, paper.g) * smoothstep(0.23, 0.85, paper.r);
    vec3 ink = paper.rgb * tint.rgb;
    ink += light * paper.rgb * (pulse * 1.18 - tint.r) * (sky ? 0.0 : 1.0);
    ALBEDO = ink;
    ALPHA = paper.a * tint.a;
}
