shader_type canvas_item;
render_mode unshaded;

uniform float outline_strength : hint_range(0.0, 1.0) = 0.0;
uniform float outline_radius : hint_range(0.0, 8.0) = 4.0;
uniform vec4 outline_color : source_color = vec4(1.0, 0.955, 0.84, 1.0);
varying vec4 item_tint;

void vertex() {
	item_tint = COLOR;
}

void fragment() {
	vec4 pixel = texture(TEXTURE, UV);
	float edge_alpha = 0.0;
	if (outline_strength > 0.001) {
		// A fine silhouette stroke, using the original icon without repainting it.
		for (int sample_index = 0; sample_index < 16; sample_index++) {
			float angle = float(sample_index) * 0.3926990817;
			vec2 sample_uv = UV + vec2(cos(angle), sin(angle)) * TEXTURE_PIXEL_SIZE * outline_radius;
			if (all(greaterThanEqual(sample_uv, vec2(0.0))) && all(lessThanEqual(sample_uv, vec2(1.0)))) {
				edge_alpha = max(edge_alpha, texture(TEXTURE, sample_uv).a);
			}
		}
	}
	float stroke_alpha = edge_alpha * outline_strength * outline_color.a * (1.0 - pixel.a);
	float alpha = pixel.a + stroke_alpha;
	vec3 rgb = (pixel.rgb * pixel.a + outline_color.rgb * stroke_alpha) / max(alpha, 0.00001);
	COLOR = vec4(rgb, alpha) * item_tint;
}
