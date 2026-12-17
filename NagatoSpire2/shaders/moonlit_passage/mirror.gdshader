shader_type canvas_item;
render_mode unshaded;
uniform float travel = 0.0;
uniform float dash = 0.0;

float random(vec2 uv) {
    vec3 p = fract(uv.xyx * vec3(0.1031,0.1099,0.1378));
    p += dot(p, p.yzx + 33.33);
    return fract((p.x+p.y)*p.z);
}

void fragment() {
    vec2 uv = UV;
    vec4 scene = texture(TEXTURE,uv);
    vec3 rgb = scene.rgb;
    if (scene.a < 0.999) {
        float h = max(uv.y - 0.5,0.0);
        float flow = uv.x + travel*0.00015;
        float line = random(vec2(floor(uv.y*575.0),floor(flow*6.0+sin(uv.y*2000.0))));
        float ripple = sin(h*658.0 + TIME*2.0 + sin(flow*42.0+TIME)*1.3);
        float wave = ripple*0.37 + sin(h*1124.0-TIME*3.0+flow*17.0)*0.18 + line-0.5;
        vec2 reflection = vec2(uv.x+wave*(0.003+h*0.18),0.499-h*2.75+wave*(h*0.42+0.005));
        vec3 water = texture(TEXTURE,clamp(reflection,vec2(0.0),vec2(1.0,0.498))).rgb;
        water *= vec3(0.63,0.49,0.65) * (0.89 + wave*0.46);
        water += vec3(0.034,0.035,0.070) + vec3(0.56,0.16,0.1)*smoothstep(0.62,0.97,wave);
        rgb += water * (1.0-scene.a);
    }
    float mist = exp(-abs(uv.y-0.50)*19.0) * (0.78+0.21*sin(uv.x*15.0+TIME*0.31));
    rgb += vec3(0.115,0.026,0.054)*mist;
    float corner = length((uv-0.5)*vec2(1.32,1.42));
    rgb *= 1.0 - 0.64*smoothstep(0.35,0.90,corner);
    rgb *= 1.0-0.68*smoothstep(0.66,0.91,uv.y);
    rgb += vec3(0.15,0.017,0.026)*dash*corner*(1.0+sin(uv.y*1160.0)*0.24);
    COLOR = vec4(rgb,1.0);
}
