shader_type canvas_item;
render_mode unshaded;

varying float distance_to_knot;

void vertex() {
    if (UV.y < .0) {
        float sway = sin(TIME * 1.52 + .016 * VERTEX.x);
        VERTEX.x -= (1. + UV.y) * .12 * sway;
    }
    distance_to_knot = length(VERTEX - vec2(150., 151.));
}

void fragment() {
    float x = UV.x;
    float s = UV.y;
    bool tassel = s < .0;
    float width = tassel ? 4.3 - .046 * s : 3.46;
    float d = abs(x);
    float pixel = clamp(fwidth(x), .48, 2.6);
    float face = 1. - smoothstep(width - .62 * pixel, width + .46 * pixel, d);
    float edge = 1. - smoothstep(width + .14, width + .14 + pixel, d);
    float braid = tassel ? x * 3.4 : 1.31 * s - 1.07 * x;
    float twine = .42 + .36 * cos(braid) + .19 * cos(braid + .68 * x);
    float rim = exp(-abs(x + 1.12) * .85);
    vec3 red = mix(vec3(.44, .013, .057), vec3(1., .155, .182), clamp(.52 + .33 * twine - .19 * x, .0, 1.));
    float running = fract(TIME * .315 - distance_to_knot * .00265);
    float ray = exp(-abs(running - .26) * 29.);
    float light = exp(-abs(running - .256) * 192.);
    vec3 gold = vec3(1., .75, .35);
    red += (.28 + .66 * ray) * rim * vec3(1., .56, .33);
    red += gold * (.7 * light + .5 * ray * twine);
    if (tassel && s > -4.6) {
        red = gold * (.87 + .17 * cos(x * .65));
    }
    float halo = (1. - smoothstep(3.3, 10.8, d)) * (.19 + .27 * ray);
    vec3 shadow = mix(vec3(.89, .07, .14), vec3(.118, .012, .025), edge);
    COLOR = vec4(mix(shadow, red, face), max(halo, edge)) * COLOR;
}
