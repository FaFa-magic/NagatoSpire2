shader_type canvas_item;
render_mode unshaded, blend_add;

// Procedural anime radial speed lines (shū-to lines) converging toward focal point.
uniform vec2 focus_uv = vec2(0.68, 0.50);
uniform float intensity : hint_range(0.0, 1.0) = 0.0;
uniform float time_offset = 0.0;
uniform float density = 88.0;
uniform vec4 line_color : source_color = vec4(1.0, 0.76, 0.86, 1.0);
uniform vec4 core_color : source_color = vec4(1.0, 0.98, 0.95, 1.0);

float hash11(float p) {
	p = fract(p * 0.1031);
	p *= p + 33.33;
	p *= p + p;
	return fract(p);
}

void fragment() {
	if (intensity <= 0.001) {
		discard;
	}
	vec2 aspect = vec2(1.777, 1.0);
	vec2 d = (UV - focus_uv) * aspect;
	float dist = length(d);
	float ang = atan(d.y, d.x);

	// High-frequency radial angular needles with slight animated pulse
	float sector = (ang + 3.14159265) / 6.2831853 * density;
	float id = floor(sector);
	float local = abs(fract(sector) - 0.5) * 2.0;

	float r1 = hash11(id + floor(time_offset * 18.0) * 13.7);
	float r2 = hash11(id * 2.31 + 19.4);
	float start_dist = 0.24 + r1 * 0.42;
	float width = 0.06 + r2 * 0.24;

	float needle = (1.0 - smoothstep(0.0, width, local)) * smoothstep(start_dist, start_dist + 0.32, dist);
	float outer_boost = smoothstep(0.32, 0.95, dist);
	float alpha = needle * outer_boost * intensity * (0.45 + 0.55 * r1);
	if (alpha <= 0.002) {
		discard;
	}

	vec3 rgb = mix(line_color.rgb, core_color.rgb, smoothstep(0.4, 0.9, needle));
	COLOR = vec4(rgb * 1.35, alpha);
}
