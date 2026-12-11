shader_type canvas_item;
render_mode unshaded;

// Procedural high-resolution anime katana crescent slash with directional FBM noise erosion,
// blinding razor core, sakura-crimson plasma body, and dark sumi-ink brush outer fringe.
uniform float head_progress : hint_range(0.0, 1.4) = 0.0;
uniform float tail_progress : hint_range(0.0, 1.4) = 0.0;
uniform float erosion : hint_range(0.0, 1.0) = 0.0;
uniform float arc_radius : hint_range(0.25, 0.92) = 0.68;
uniform float arc_thickness : hint_range(0.02, 0.40) = 0.16;
uniform float arc_span : hint_range(0.5, 5.8) = 3.2;
uniform float seed = 0.0;
uniform float brightness = 1.85;
uniform float ink_fringe : hint_range(0.0, 1.0) = 0.55;
uniform vec4 core_color : source_color = vec4(1.0, 0.98, 0.95, 1.0);
uniform vec4 blade_color : source_color = vec4(1.0, 0.34, 0.56, 1.0);
uniform vec4 ink_color : source_color = vec4(0.14, 0.02, 0.08, 1.0);

varying vec4 v_tint;

void vertex() {
	v_tint = COLOR;
}

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float noise2d(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float fbm(vec2 p) {
	float v = 0.0;
	float amp = 0.52;
	for (int i = 0; i < 4; i++) {
		v += amp * noise2d(p);
		p *= 2.07;
		amp *= 0.48;
	}
	return v;
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0;
	float r = length(p);
	float ang = atan(p.y, p.x); // -PI..PI

	// Map polar angle onto normalized sweep t in [0, 1] centered around angle 0
	float t = (ang / arc_span) + 0.5;
	if (t < -0.05 || t > 1.05) {
		discard;
	}

	// Active window between tail_progress and head_progress
	float head_mask = 1.0 - smoothstep(head_progress - 0.09, head_progress + 0.015, t);
	float tail_mask = smoothstep(tail_progress - 0.02, tail_progress + 0.22, t);
	float span_mask = head_mask * tail_mask * smoothstep(0.0, 0.06, t) * (1.0 - smoothstep(0.94, 1.0, t));
	if (span_mask <= 0.001) {
		discard;
	}

	// Dynamic crescent profile: thick near the leading edge, razor-tapered at both tips
	float local_pos = clamp((t - tail_progress) / max(head_progress - tail_progress, 0.001), 0.0, 1.0);
	float tip_taper = sin(clamp(local_pos, 0.0, 1.0) * 3.14159265);
	float lead_weight = pow(local_pos, 0.55) * pow(tip_taper, 0.65);
	float width = arc_thickness * (0.14 + 0.86 * lead_weight);

	// Distance from the outer convex cutting edge (signed: 0 at outer edge, positive inward)
	float radial_in = arc_radius - r;
	float outer_cut = smoothstep(-0.018, 0.012, radial_in);
	float inner_fade = 1.0 - smoothstep(width * 0.12, width * 1.18, radial_in);

	// Stretched directional brush-stroke & plasma noise flowing along the arc
	vec2 flow_uv = vec2(t * 7.5 - head_progress * 2.6 + seed * 3.7, radial_in * 18.0 + seed * 1.9);
	float streak = fbm(flow_uv);
	float fine_noise = noise2d(vec2(t * 24.0 + seed * 5.1, radial_in * 42.0));
	float brush_field = mix(streak, fine_noise, 0.30);

	// Carve trailing inner edge with sharp anime dry-brush streaks
	float carved_inner = 1.0 - smoothstep(width * (0.22 + brush_field * 0.48), width * (0.72 + brush_field * 0.55), radial_in);
	float body_shape = outer_cut * mix(inner_fade, carved_inner, 0.78) * span_mask;

	// Progressive cel-shaded erosion (trailing dissolve into crisp sakura embers)
	float erode_threshold = erosion * 1.15 - (local_pos * 0.25);
	float eroded = smoothstep(erode_threshold - 0.08, erode_threshold + 0.08, body_shape * (0.52 + brush_field * 0.78));

	// Razor-sharp incandescent outer cutting edge (survives slightly longer during erosion)
	float razor_edge = outer_cut * (1.0 - smoothstep(0.004, width * 0.26 + 0.012, radial_in)) * span_mask;
	razor_edge *= 1.0 - smoothstep(0.65, 1.0, erosion);

	// Subtle dark sumi-ink outer rim hugging the trailing brush streaks for dramatic anime contrast
	float ink_band = outer_cut * (1.0 - smoothstep(width * 0.55, width * 1.28, radial_in)) * span_mask;
	ink_band *= smoothstep(0.28, 0.62, brush_field) * (1.0 - eroded * 0.75) * (1.0 - erosion) * ink_fringe;

	// Emissive plasma core + crisp bright rim
	float hot_core = clamp(razor_edge * 1.35 + pow(eroded, 2.2) * (0.45 + 0.55 * local_pos), 0.0, 1.0);
	vec3 glow_rgb = mix(blade_color.rgb, core_color.rgb, smoothstep(0.25, 0.85, hot_core)) * brightness;

	float total_alpha = clamp(max(eroded, razor_edge) + ink_band * 0.65, 0.0, 1.0);
	if (total_alpha <= 0.002) {
		discard;
	}

	vec3 final_rgb = mix(ink_color.rgb, glow_rgb, clamp((eroded + razor_edge * 1.4) / max(total_alpha, 0.001), 0.0, 1.0));
	COLOR = vec4(final_rgb * v_tint.rgb, total_alpha * v_tint.a);
}
