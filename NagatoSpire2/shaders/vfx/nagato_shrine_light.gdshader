shader_type canvas_item;
render_mode unshaded;

float seed(float x) {
    float h = fract(x * .1181);
    return fract((h + 7.71) * (h + 9.34) * h);
}

float noise(float x) {
    float t = fract(x);
    return mix(seed(floor(x)), seed(floor(x) + 1.), t * t * (3. - 2. * t));
}

float lantern(vec2 p, float size, float t) {
    p *= vec2(1., .82) / size;
    float dim = .62 + .18 * sin(t * 1.2) + .2 * noise(t * 4.);
    return exp(-dot(p, p)) * dim;
}

vec3 gilding(vec2 p, float t) {
    vec2 d = p - vec2(931., -96.);
    float phi = atan(d.x, d.y);
    float veil = noise(19. * phi + .47 * sin(.43 * t));
    float shaft = noise(42. * phi + 1.24 * sin(t * .27)) * (.22 + .78 * veil);
    float sun = length(d * vec2(1.82, .87));
    float haze = exp(-sun * .0027);
    float beam = (veil * .36 + shaft * .76 + .13 * noise(127. * phi + t * .4)) * haze;
    float lamp = lantern(p - vec2(1418., 547.), 49., t)
        + lantern(p - vec2(1633., 490.), 33., t + 1.6)
        + lantern(p - vec2(1235., 705.), 24., t + 3.8)
        + lantern(p - vec2(532., 601.), 20., t + 4.1);
    return vec3(1., .76, .45) * (beam * .64 + lamp * .42);
}

float firefly(vec2 p, float t) {
    vec2 grid = p / vec2(102., 113.);
    vec2 cell = floor(grid);
    float n = cell.x + cell.y * 47.;
    float k = seed(n + 4.);
    vec2 pos = vec2(seed(n + 1.), seed(n + 22.)) * .42 + .29;
    pos += vec2(sin(t + 18. * k), cos(.75 * t + 32. * k)) * .13;
    vec2 d = abs(fract(grid) - pos) * 79.;
    float b = .5 + .5 * sin(4. * t + 37. * k);
    float fire = exp(-dot(d, d) * .64) + .42 * exp(-length(d) * .28);
    float spark = exp(-min(d.x, d.y) * 1.2 - max(d.x, d.y) * .19);
    return mix(fire, spark + fire, smoothstep(.76, .99, k)) * b * b;
}

void fragment() {
    float t = TIME * .72;
    vec2 p = UV * vec2(1672., 941.);
    vec3 base = COLOR.rgb;
    float mask = smoothstep(.3, .53, UV.y);
    vec3 glints = gilding(p, t);
    float motes = firefly(p + vec2(-7., 18.) * t, t);
    float shade = 1. - smoothstep(.67, .97, UV.y);
    float balance = .034 * (sin(t * 1.8) + sin(t * .54 + 1.4));
    COLOR.rgb = base * (1. - balance * (1. - mask)) + (glints * (1. - .54 * base) + vec3(1., .88, .6) * motes) * shade;
}
