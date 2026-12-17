shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

varying vec2 deck;
float hash(vec2 p) {
    vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.11369, 0.13787));
    q += dot(q,q.yzx + 19.19);
    return fract((q.x + q.y) * q.z);
}
float grain(vec2 p) {
    vec2 a = floor(p);
    vec2 b = fract(p);
    b = b*b*(3.0-2.0*b);
    return mix(mix(hash(a),hash(a+vec2(1,0)),b.x),mix(hash(a+vec2(0,1)),hash(a+1.0),b.x),b.y);
}
void vertex(){
    deck = (MODEL_MATRIX * vec4(VERTEX,1.0)).xz;
}
void fragment(){
    float x = deck.x * 1.18;
    float z = deck.y;
    float rnd = hash(vec2(floor(x), 9.0));
    float wood = grain(vec2(x*31.0 + 2.7 * sin(z*0.77 + rnd*10.0), z*0.9));
    float edge = min(fract(x),1.0-fract(x));
    float nail = length(vec2(abs(fract(x)-0.5)-0.37,mod(z+1.2,4.1)-2.05));
    vec3 col = mix(vec3(0.008,0.004,0.011),vec3(0.043,0.014,0.025),rnd*0.57+wood*0.4);
    float wet = grain(vec2(x*1.25, z*11.0));
    float streak = 1.0 - abs(SCREEN_UV.x - 0.49) * 3.3;
    col += vec3(0.24,0.021,0.025) * max(0.0,streak+wood*0.39+wet*0.55-0.6) * (0.28+0.72*wet);
    float lamp = (fract((deck.x+2.4)/4.8)-0.5)*4.8;
    col += vec3(0.62,0.094,0.025) * exp(-lamp*lamp*1.3) * smoothstep(11.0,18.8,-z) * (0.1+wet*0.7);
    col *= smoothstep(0.0,0.028,edge);
    col += vec3(0.16,0.037,0.03) * smoothstep(0.028,0.0,abs(fract(x)-0.031)) * wet;
    col *= 0.35 + 0.65*smoothstep(0.013,0.036,nail);
    vec2 cells = vec2(x*2.2,z*2.7);
    float seed = hash(floor(cells));
    vec2 petal = fract(cells)-vec2(0.5 + 0.32*sin(seed*96.0),0.5 + 0.32*cos(seed*79.0));
    petal.y += petal.x * sin(seed*55.0);
    col += vec3(0.55,0.018,0.037) * step(0.85,seed) * (1.0-smoothstep(0.05,0.12,length(petal*vec2(0.8,1.6))));
    ALBEDO = col * (0.19+0.81*smoothstep(6.0,17.0,-z));
}
