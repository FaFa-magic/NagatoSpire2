shader_type canvas_item;

uniform vec4 map_color : source_color = vec4(0.95, 0.91, 1.0, 1.0);
uniform vec4 ink_tint : source_color = vec4(0.98, 0.96, 1.0, 1.0);
uniform vec4 glow_tint : source_color = vec4(0.91, 0.62, 1.0, 1.0);

void fragment() {
	vec4 tex = texture(TEXTURE, UV);
	vec4 mod_col = COLOR;
	// Vanilla STS2 map icons are dark ink lines with light paper/transparent interiors.
	// Invert dark ink into crisp luminous white/pale-lavender so every icon reads vividly on dark Mirror Sea.
	float lum = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
	float ink_strength = smoothstep(0.75, 0.12, lum);
	vec3 white_icon = mix(glow_tint.rgb, ink_tint.rgb, clamp(ink_strength * 0.85 + 0.15, 0.0, 1.0));
	// Preserve alpha from texture and allow modulate alpha/color from NNormalMapPoint states (Traveled/Travelable/Untravelable).
	float out_alpha = tex.a * mod_col.a;
	COLOR = vec4(white_icon * max(mod_col.rgb, vec3(0.72)), out_alpha);
}
