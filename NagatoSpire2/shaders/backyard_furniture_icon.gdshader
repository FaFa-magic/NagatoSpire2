shader_type canvas_item;
render_mode unshaded;

// The extra padding around a furniture icon leaves room for a small,
// downward-biased soft silhouette. Furniture on the floor uses no material.
varying vec4 tint;
void vertex() {
	tint = COLOR;
}

void fragment() {
	vec4 item = texture(TEXTURE, UV);
	vec2 d = TEXTURE_PIXEL_SIZE * 4.0;
	vec2 pos = UV - vec2(0.0, d.y);
	float shade = texture(TEXTURE, pos + vec2(d.x, 0.0), 0.9).a
		+ texture(TEXTURE, pos - vec2(d.x, 0.0), 0.9).a
		+ texture(TEXTURE, pos + vec2(0.0, d.y), 0.9).a
		+ texture(TEXTURE, pos - vec2(0.0, d.y), 0.9).a;
	float under = shade * 0.16 * (1.0 - item.a);
	float a = item.a + under;
	vec3 ink = vec3(0.17, 0.07, 0.075);
	COLOR = tint * vec4((item.rgb * item.a + ink * under) / max(a, 0.00001), a);
}
