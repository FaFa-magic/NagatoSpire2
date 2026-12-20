shader_type canvas_item;
render_mode unshaded;

uniform float progress : hint_range(0.0, 1.0);
uniform bool flowers = false;
varying float edge;

void vertex() {
    if (flowers) {
        float phase = UV.x * 61.0;
        edge = COLOR.a * 2.0 - 1.0;
        if (UV.y < 0.0) {
            float t = fract(TIME * (0.068 + 0.085 * UV.x) + phase);
            VERTEX.x += 70.0 * sin(phase + t * 8.0) - 320.0 * t;
            VERTEX.y -= t * (390.0 + 345.0 * UV.x);
            COLOR.a = sin(t * PI) * smoothstep(0.2, 0.9, progress);
            COLOR.rgb *= 1.0 + 0.28 * sin(TIME * 2.2 + phase);
        } else {
            float growth = smoothstep(0.0, 0.36, progress - 0.12 - abs(UV.x - 0.61) * 0.58);
            float wind = sin(TIME * 1.27 + phase) * 1.3 + sin(TIME * 0.82 + UV.x * 22.0) * 3.7;
            VERTEX.x += UV.y * wind;
            VERTEX.y += UV.y * (1.0 - growth) * 29.0;
            COLOR.a = growth * smoothstep(0.0, 0.64, UV.y);
            COLOR.rgb *= 0.98 + 0.11 * sin(TIME * 2.3 + phase) + (1.0 - growth);
        }
    }
}

void fragment() {
    if (flowers) {
        COLOR.a *= 1.0 - smoothstep(clamp(1.0 - 1.4*fwidth(edge),0.0,0.99),1.0,abs(edge));
    } else {
        vec2 p = (UV * vec2(2560.0,1440.0) - vec2(346.0,229.0)) / vec2(1920.0,1080.0);
        vec3 base = COLOR.rgb;
        float l = dot(base, vec3(0.29,0.54,0.17));
        float glow = exp(-abs(UV.y - 0.25) * 11.0);
        vec3 tide = mix(vec3(0.034,0.013,0.062), vec3(0.33,0.012,0.08), smoothstep(0.01,0.34,l));
        tide = mix(tide, vec3(0.88,0.045,0.085), smoothstep(0.25,0.72,l));
        tide = mix(tide, vec3(1.0,0.63,0.32), smoothstep(0.54,0.94,l));
        tide += vec3(0.38,0.035,0.054) * glow * smoothstep(0.08,0.40,l);
        tide += base * vec3(0.22,0.06,0.11);
        vec2 delta = (p - vec2(0.5,0.63)) * vec2(1.0,2.85);
        float ring = length(delta);
        float ripple = sin(88.0 * p.x + 9.0 * p.y + TIME) * 0.002 + sin(226.0 * p.x + TIME * 1.7) * 0.001;
        float rim = abs(ring - 0.54 + ripple);
        tide *= 1.0 - 0.48 * smoothstep(0.30,0.60,abs(p.x - 0.5));
        tide *= 1.0 - 0.55 * smoothstep(0.62,1.0,p.y);
        tide += vec3(0.31,0.026,0.018) * exp(-10.0 * rim);
        tide += vec3(0.57,0.12,0.05) * exp(-260.0 * rim) * (0.53 + 0.47 * sin(185.0 * p.x + 9.0 * p.y + TIME));
        float reveal = length((p - vec2(0.735,0.59))*vec2(1.0,0.56)) + 0.06 * l;
        float wave = smoothstep(-0.17,0.14,progress * 1.44 - 0.17 - reveal);
        tide += vec3(0.95,0.065,0.04) * (1.0-wave);
        COLOR.rgb = mix(base,tide,wave);
    }
}
