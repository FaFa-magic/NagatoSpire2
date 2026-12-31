shader_type canvas_item;
render_mode unshaded;

uniform sampler2D scene : hint_screen_texture, repeat_disable, filter_linear;
uniform vec2 origin;
uniform float progress;
uniform bool judgment;

float noise_at(float k) {
    vec2 s = fract((floor(k) + vec2(0., 1.)) * .1031);
    s *= s + 33.33;
    s = fract(s * (s + s));
    return mix(s.x, s.y, fract(k)) - .5;
}

float gleam(float d, float width) {
    float x = d / width;
    return 1. / (1. + x * x);
}

void fragment() {
    float t = progress;
    float strength = smoothstep(0., .12, t) * (1. - smoothstep(.22, 1., t));
    vec2 aspect = vec2(SCREEN_PIXEL_SIZE.y / SCREEN_PIXEL_SIZE.x, 1.);
    vec2 p = (UV - origin) * aspect;
    vec3 base = textureLod(scene, SCREEN_UV, 0.).rgb;
    float luma = dot(base, vec3(.2126, .7152, .0722));
    float edge = smoothstep(.22, .84, length((UV - .5) * aspect));
    float ink = smoothstep(.06, .95, luma) * (.88 - .36 * edge);
    vec3 color = mix(base, vec3(ink), strength * (judgment ? 1. : .91));
    float afterglow = gleam(length(p), .122) * .29;
    float shock = gleam(length(p) - .47 * t, .003) * (1. - t) * .13;
    float distance_to_path = p.x + (p.y < 0. ? .5 : 1.45) * p.y;
    float bolt = 0.;
    if (abs(distance_to_path) < .37) {
        float seed = origin.x * 40.;
        float noise = noise_at(p.y * 19. + seed) * .12
            + noise_at(p.y * 71. - seed) * .036 + noise_at(p.y * 167.) * .012;
        float d = distance_to_path + noise * smoothstep(0., .10, abs(p.y));
        float tip = 1. - smoothstep(1.46 * t, 1.46 * t + .055, abs(p.y));
        float fork = d - (p.y - .105) * (1.36 + .38 * noise_at(78. * p.y));
        float branch = smoothstep(.10, .11, p.y) * (1. - smoothstep(.13, .3, p.y));
        float line = gleam(d, judgment ? .0038 : .0024) + .27 * gleam(d, .018);
        bolt = tip * (line + .7 * branch * gleam(fork, .0018)) * (1. - smoothstep(.19, .67, t));
    }
    color += vec3(.88, .929, 1.) * (shock + afterglow + bolt) * strength;
    COLOR = vec4(color, 1.);
}
