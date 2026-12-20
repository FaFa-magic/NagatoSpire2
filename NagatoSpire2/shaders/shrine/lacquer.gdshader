shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;
varying vec3 point;

void vertex() {
    point = (MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}

void fragment() {
    vec3 col=COLOR.rgb;
    float brush=sin(32.*point.x+7.*sin(2.2*point.y)) + sin(41.*point.y+.6*point.x);
    vec2 uv=point.xy+point.z*vec2(.39,.81);
    float light=sin(3.7*uv.x+sin(uv.y*1.8))+sin(1.9*uv.y+1.1*uv.x)+.24*brush;
    float band=smoothstep(.44,.67,light);
    col*=.87+.23*band+.026*brush;
    if(COLOR.a<.8){
        col*=1.2+.07*sin(TIME*3.+point.x)+.08*band;
    } else {
        col*=mix(vec3(.56,.51,.73),vec3(1.08,1.,1.),smoothstep(7.,15.,-point.z));
    }
    ALBEDO=mix(col,vec3(.39,.28,.45),.42*smoothstep(20.,46.,-point.z));
}
