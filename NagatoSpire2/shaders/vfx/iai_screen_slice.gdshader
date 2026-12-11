shader_type canvas_item;
render_mode unshaded;

// Full-screen Iaido post-process pass:
// 1. Atmospheric twilight ink dim + subtle cinema letterbox bars
// 2. True screen-space spatial katana slice split + RGB chromatic aberration
// 3. 2-frame high-contrast anime Impact Frame (sumi monochrome / negative flash)
// 4. Razor white-crimson spatial fracture glow along the cut line + impact shockwave warp
uniform sampler2D screen_texture : hint_screen_texture, filter_linear_mipmap;

uniform float dim_amount : hint_range(0.0, 1.0) = 0.0;
uniform float letterbox : hint_range(0.0, 0.14) = 0.0;
uniform vec2 cut_origin = vec2(0.50, 0.48);
uniform float cut_angle = -0.34;
uniform float split_amount : hint_range(0.0, 0.09) = 0.0;
uniform float aberration : hint_range(0.0, 0.04) = 0.0;
uniform float impact_flash : hint_range(0.0, 1.0) = 0.0;
uniform float invert_mix : hint_range(0.0, 1.0) = 0.0;
uniform float rift_glow : hint_range(0.0, 1.0) = 0.0;
uniform float shockwave_progress : hint_range(0.0, 1.0) = 0.0;
uniform float shockwave_strength : hint_range(0.0, 0.04) = 0.0;
uniform vec2 shockwave_center = vec2(0.58, 0.52);

void fragment() {
	vec2 uv = SCREEN_UV;
	vec2 aspect = vec2(SCREEN_PIXEL_SIZE.y / max(SCREEN_PIXEL_SIZE.x, 0.00001), 1.0);

	// Cut line basis in aspect-corrected space
	vec2 dir = vec2(cos(cut_angle), sin(cut_angle));
	vec2 perp = vec2(-dir.y, dir.x);
	vec2 rel = (uv - cut_origin) * aspect;
	float signed_dist = dot(rel, perp);
	float side = signed_dist >= 0.0 ? 1.0 : -1.0;

	// Screen-space shear split along the katana cut + slight perpendicular tear
	vec2 sample_uv = uv;
	if (split_amount > 0.0001) {
		float falloff = exp(-abs(signed_dist) * 1.15);
		vec2 shear = (dir * (split_amount * 1.35) + perp * (split_amount * 0.28)) * side * (0.45 + 0.55 * falloff);
		sample_uv += shear / aspect;
	}

	// Optional radial refractive shockwave ring on delayed detonation
	if (shockwave_strength > 0.0001 && shockwave_progress > 0.0 && shockwave_progress < 1.0) {
		vec2 to_c = (sample_uv - shockwave_center) * aspect;
		float d = length(to_c);
		float ring_r = shockwave_progress * 1.15;
		float wave = exp(-pow((d - ring_r) * 16.0, 2.0)) * (1.0 - shockwave_progress);
		sample_uv += normalize(to_c + vec2(0.0001)) * (wave * shockwave_strength) / aspect;
	}

	// RGB Chromatic Aberration (directional along cut + subtle radial)
	vec3 col;
	if (aberration > 0.0001) {
		vec2 ab_dir = normalize(dir + (uv - 0.5) * 0.65) * aberration;
		float r = texture(screen_texture, clamp(sample_uv + ab_dir, vec2(0.001), vec2(0.999))).r;
		float g = texture(screen_texture, clamp(sample_uv, vec2(0.001), vec2(0.999))).g;
		float b = texture(screen_texture, clamp(sample_uv - ab_dir, vec2(0.001), vec2(0.999))).b;
		col = vec3(r, g, b);
	} else {
		col = texture(screen_texture, clamp(sample_uv, vec2(0.001), vec2(0.999))).rgb;
	}

	// Atmospheric twilight sumi-indigo dim & slight desaturation during Iaido concentration
	if (dim_amount > 0.001) {
		float lum = dot(col, vec3(0.299, 0.587, 0.114));
		vec3 cool_tint = mix(vec3(lum), col, 1.0 - dim_amount * 0.42);
		float vig = smoothstep(0.25, 1.05, length((uv - 0.5) * vec2(1.25, 1.0)));
		vec3 night_wash = vec3(0.04, 0.02, 0.075);
		col = mix(cool_tint, night_wash, clamp(dim_amount * (0.28 + vig * 0.34), 0.0, 0.72));
	}

	// Anime 2-frame Impact Frame: stark sumi-ink monochrome + negative flash!
	if (impact_flash > 0.001) {
		float lum = dot(col, vec3(0.299, 0.587, 0.114));
		float hard_bw = smoothstep(0.26, 0.58, lum);
		vec3 sumi_impact = mix(vec3(0.03, 0.01, 0.04), vec3(1.0, 0.94, 0.96), hard_bw);
		vec3 inverted = vec3(1.0) - col;
		vec3 styled = mix(sumi_impact, inverted, invert_mix * 0.75);
		// Subtle crimson wash on high-energy silhouettes
		styled = mix(styled, vec3(1.0, 0.22, 0.42), (1.0 - hard_bw) * 0.18 * impact_flash);
		col = mix(col, styled, impact_flash);
	}

	// Glowing spatial fracture seam directly along the cut axis
	if (rift_glow > 0.001) {
		float abs_d = abs(signed_dist);
		float core_line = exp(-abs_d * 210.0) * rift_glow;
		float sakura_halo = exp(-abs_d * 34.0) * rift_glow * 0.72;
		vec3 rift_rgb = vec3(1.0, 0.28, 0.52) * sakura_halo + vec3(1.0, 0.98, 0.96) * core_line * 1.5;
		col += rift_rgb;
	}

	// Sleek cinematic top & bottom letterbox bars
	if (letterbox > 0.001) {
		float bar_mask = smoothstep(letterbox + 0.006, letterbox - 0.002, uv.y)
			+ smoothstep(1.0 - letterbox - 0.006, 1.0 - letterbox + 0.002, uv.y);
		col = mix(col, vec3(0.02, 0.012, 0.03), clamp(bar_mask, 0.0, 1.0));
	}

	COLOR = vec4(col, 1.0);
}
