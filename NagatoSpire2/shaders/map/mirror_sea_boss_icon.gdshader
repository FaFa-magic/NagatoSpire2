shader_type canvas_item;

uniform vec4 boss_aura : source_color = vec4(1.0, 0.24, 0.58, 1.0);
uniform float pulse_speed = 2.6;
uniform float boss_active = 1.0;

void fragment() {
	vec4 tex = texture(TEXTURE, UV);
	vec2 centered = UV - vec2(0.5);
	float dist = length(centered) * 2.0;
	float pulse = 0.5 + 0.5 * sin(TIME * pulse_speed);
	// Highlight the outer medallion ring (dist ~ 0.78..0.98) with a crimson-magenta Boss pulse while keeping face crisp.
	float rim_mask = smoothstep(0.72, 0.90, dist) * (1.0 - smoothstep(0.96, 1.03, dist));
	vec3 tinted = mix(tex.rgb, mix(tex.rgb, boss_aura.rgb * 1.25, 0.65 + 0.25 * pulse), rim_mask * boss_active);
	// Subtle warm crimson sheen across lower shadow areas in Boss phase.
	tinted += boss_aura.rgb * (0.06 + 0.05 * pulse) * rim_mask * boss_active;
	COLOR = vec4(tinted, tex.a * COLOR.a);
}
