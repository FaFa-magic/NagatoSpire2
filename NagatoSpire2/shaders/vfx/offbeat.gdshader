shader_type canvas_item;
render_mode unshaded;

float jag(float s, float count) {
    vec2 p = fract(mod(floor(s) + vec2(0., 1.), vec2(count)) * .1031);
    p *= p + 33.33;
    p = fract(p * (p + p));
    return mix(p.x, p.y, fract(s)) - .5;
}

float gleam(float d, float radius) {
    float x = d / radius;
    return 1. / (1. + x * x);
}

void fragment() {
    vec2 p = (UV - .5) * vec2(300., 422.);
    vec2 q = abs(p) - vec2(129., 190.);
    float edge = 21. - length(max(q, vec2(0.))) - min(max(q.x, q.y), 0.);
    float pixel = clamp(fwidth(p.x) + fwidth(p.y), 1., 5.) * .5;
    vec4 light = vec4(0.);
    if (edge < 32.) {
        float s = atan(p.y, p.x) / TAU + .5;
        float t = TIME;
        float arc = 9. + 9. * jag(s * 53. - 2.7 * t, 53.)
            + 6. * jag(s * 117. + 4.1 * t, 117.) + 3. * jag(s * 249. - 7.3 * t, 249.);
        float phase = fract(s * 3. - .81 * t);
        float wave = smoothstep(.03, .64, phase) * (1. - smoothstep(.65, .91, phase));
        float beat = fract(.8 * t);
        float pulse = gleam(beat - .19, .06) + .8 * gleam(beat - .41, .045);
        float power = .34 + .42 * wave + .42 * pulse;
        float filament = abs(edge - arc);
        float split = fract(s * 17. + .34 * t);
        float fork = abs(edge - arc - split * (14. + 12. * jag(s * 138. - 4. * t, 138.)));
        float branch = wave * (1. - smoothstep(.28, .98, split));
        float bolt = gleam(filament, .58 + .42 * pixel) + .86 * branch * gleam(fork, .36 + .28 * pixel);
        float aura = gleam(filament, 5.) + .48 * branch * gleam(fork, 3.);
        vec2 star = abs(vec2((phase - .68) * 430., edge - 10.));
        float spark = gleam(star.x, 1.) * gleam(star.y, 5.) + gleam(star.x, 6.) * gleam(star.y, 1.);
        vec3 color = mix(vec3(.44, .035, .17), vec3(1., .28, .32), min(aura, 1.));
        color = mix(color, vec3(1., .72, .29), min(bolt * 1.8, 1.));
        color = mix(color, vec3(1., .985, .82), min(bolt * power + spark, 1.));
        float alpha = .23 * gleam(edge - 7., 11.) + power * (.46 * aura + .76 * bolt) + spark;
        light = vec4(color, min(alpha, 1.) * (1. - smoothstep(17., 32., edge)));
    }
    COLOR = vec4(light.rgb * COLOR.rgb, light.a * COLOR.a);
}
