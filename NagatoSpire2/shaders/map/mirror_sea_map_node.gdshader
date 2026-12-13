shader_type canvas_item;

uniform vec3 initial_color : source_color = vec3(0.705882, 0.615686, 0.537255);
uniform vec4 map_color : source_color = vec4(0.95, 0.91, 1.0, 1.0);
uniform vec4 ink_tint : source_color = vec4(1.0, 0.99, 1.0, 1.0);
uniform vec4 fill_tint : source_color = vec4(0.14, 0.08, 0.26, 0.72);
uniform vec4 glow_tint : source_color = vec4(0.94, 0.80, 1.0, 1.0);

varying vec4 v_modulate;

void vertex() {
	// Capture pure node self_modulate/modulate before texture multiplication.
	v_modulate = COLOR;
}

void fragment() {
	vec4 tex = texture(TEXTURE, UV);
	// Match vanilla normal_map_point.gdshader's separation:
	// - distance < ~0.5 from initial_color is the interior parchment fill -> dark translucent Mirror Sea plum
	// - distance >= ~0.5 is the drawn dark-ink icon silhouette -> crisp bright pure white!
	float dist_to_paper = distance(tex.rgb, initial_color);
	float is_ink = smoothstep(0.32, 0.52, dist_to_paper);
	float lum = dot(tex.rgb, vec3(0.299, 0.587, 0.114));
	float ink_core = smoothstep(0.42, 0.08, lum);
	vec3 white_stroke = mix(glow_tint.rgb, ink_tint.rgb, clamp(ink_core * 0.85 + 0.15, 0.0, 1.0));

	vec3 final_rgb = mix(fill_tint.rgb, white_stroke, is_ink) * v_modulate.rgb;
	float final_a = tex.a * mix(fill_tint.a, 1.0, is_ink) * v_modulate.a;
	COLOR = vec4(final_rgb, final_a);
}
