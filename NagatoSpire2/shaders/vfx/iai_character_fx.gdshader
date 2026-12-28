shader_type canvas_item;
render_mode unshaded;

// High-craft anime character cut-in shader:
// - 7-tap directional motion smear during ultra-fast draw frames (eliminates frame stepping stiffness)
// - Diagonal metallic/sakura flash sweep across blade & figure on unsheathing
// - Luminous sakura rim-light separating Nagato cleanly from the darkened battlefield
// - Optional spectral afterimage silhouette mode for Vergil/Acheron speed-echoes
uniform vec2 motion_blur_vec = vec2(0.0, 0.0);
uniform float flash_sweep : hint_range(-0.6, 1.6) = -0.6;
uniform float flash_intensity : hint_range(0.0, 1.0) = 0.0;
uniform float rim_intensity : hint_range(0.0, 1.0) = 0.45;
uniform float silhouette_mix : hint_range(0.0, 1.0) = 0.0;
uniform vec4 rim_color : source_color = vec4(1.0, 0.58, 0.76, 1.0);
uniform vec4 silhouette_color : source_color = vec4(1.0, 0.36, 0.58, 1.0);

varying vec4 v_tint;

void vertex() {
	v_tint = COLOR;
}

void fragment() {
	vec4 base_col;
	float sweep = smoothstep(0.30, 0.55, UV.y);
	vec2 blur = motion_blur_vec * mix(0.10, 0.68, sweep);
	float blur_len = length(blur);
	if (blur_len > 0.0002) {
		vec4 acc = vec4(0.0);
		float weights[7] = { 0.06, 0.11, 0.18, 0.30, 0.18, 0.11, 0.06 };
		for (int i = 0; i < 7; i++) {
			float f = (float(i) - 3.0) / 3.0;
			vec2 suv = clamp(UV + blur * f, vec2(0.0), vec2(1.0));
			vec4 s = texture(TEXTURE, suv);
			acc.rgb += s.rgb * s.a * weights[i];
			acc.a += s.a * weights[i];
		}
		base_col = vec4(acc.rgb / max(acc.a, 0.0001), acc.a);
	} else {
		base_col = texture(TEXTURE, UV);
	}

	if (base_col.a <= 0.002) {
		discard;
	}

	vec3 rgb = base_col.rgb;

	// Subtle luminous rim highlight hugging silhouette edges (8-tap alpha gradient)
	if (rim_intensity > 0.001 && silhouette_mix < 0.95) {
		vec2 px = TEXTURE_PIXEL_SIZE * 5.0;
		float a_sum = 0.0;
		a_sum += texture(TEXTURE, clamp(UV + vec2(px.x, 0.0), vec2(0.0), vec2(1.0))).a;
		a_sum += texture(TEXTURE, clamp(UV - vec2(px.x, 0.0), vec2(0.0), vec2(1.0))).a;
		a_sum += texture(TEXTURE, clamp(UV + vec2(0.0, px.y), vec2(0.0), vec2(1.0))).a;
		a_sum += texture(TEXTURE, clamp(UV - vec2(0.0, px.y), vec2(0.0), vec2(1.0))).a;
		float edge = clamp((1.0 - a_sum * 0.25) * base_col.a * 2.2, 0.0, 1.0);
		rgb += rim_color.rgb * edge * rim_intensity * 0.72;
	}

	// Diagonal sakura-gold specular flash sweep on unsheathing
	if (flash_intensity > 0.001) {
		float diag = UV.x * 0.75 + UV.y * 0.55;
		float delta = (diag - flash_sweep) * 9.5;
		float band = exp(-delta * delta) * mix(0.08, 0.78, sweep);
		rgb += vec3(1.0, 0.90, 0.94) * band * flash_intensity;
	}

	// Spectral afterimage mode (for speed echoes)
	rgb = mix(rgb, silhouette_color.rgb * (0.75 + 0.55 * dot(rgb, vec3(0.3, 0.59, 0.11))), silhouette_mix);

	COLOR = vec4(rgb * v_tint.rgb, base_col.a * v_tint.a);
}
