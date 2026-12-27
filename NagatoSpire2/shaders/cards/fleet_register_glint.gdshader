shader_type canvas_item;
render_mode unshaded;

instance uniform float phase = 0.0;

vec3 prism(float h) {
	return 0.77 + 0.23 * cos(TAU * (h + vec3(0.0, 0.33, 0.67)));
}

vec4 jewel(vec2 p, float radius, float t) {
	float pulse = 0.5 + 0.5 * cos(t);
	p /= radius * (0.68 + 0.32 * pulse);
	vec2 q = abs(p) * vec2(1.28, 0.86);
	float d = q.x + q.y;
	if (d > 1.35) {
		return vec4(0.0);
	}
	float facet = 1.0 - smoothstep(0.58, 0.69, d);
	float ray = 1.0 - smoothstep(0.9, 1.2, d + 9.0 * q.x * q.y);
	float halo = 1.0 - smoothstep(0.0, 1.35, d);
	vec3 tint = mix(vec3(0.32, 0.88, 1.0), vec3(1.0, 0.57, 0.84), step(0.0, p.x * p.y));
	tint *= mix(0.72, 1.0, step(0.0, p.y));
	float alpha = (0.14 * halo + 0.46 * facet + 0.62 * ray) * (0.54 + 0.46 * pulse * pulse);
	return vec4(mix(tint, vec3(1.0), ray * 0.95) * alpha, alpha);
}

void fragment() {
	float t = TIME + phase * 4.0;
	vec2 p = UV * vec2(246.0, 170.0);
	float band = UV.x + UV.y * 0.48 - (fract(t * 0.25) * 2.4 - 0.46);
	float shine = 1.0 - smoothstep(0.0, 0.2, abs(band));
	float edge = 1.0 - smoothstep(0.0, 0.03, abs(band + 0.055));
	vec2 cuts = fract(p / vec2(36.0, 48.0)) - 0.5;
	float face = step(0.5, abs(cuts.x) + abs(cuts.y));
	vec3 tint = prism(0.48 + 1.7 * band + 0.14 * face + 0.17 * UV.y);
	float mask = smoothstep(0.0, 0.12, min(min(UV.x, 1.0 - UV.x), min(UV.y, 1.0 - UV.y)));
	float gleam = mask * (shine * (0.08 + 0.09 * face) + edge * 0.13);
	vec4 star = jewel(p - vec2(211.0, 36.0), 18.0, t * 3.2);
	star += jewel(p - vec2(193.0, 51.0), 8.0, t * 3.2 - 1.3);
	star += jewel(p - vec2(33.0, 116.0), 13.0, t * 3.2 + 3.14);
	star += jewel(p - vec2(51.0, 100.0), 6.0, t * 3.2 + 1.75);
	float alpha = gleam + star.a;
	COLOR = vec4((tint * gleam + star.rgb) / max(alpha, 0.001) * COLOR.rgb, min(alpha, 1.0) * COLOR.a);
}
