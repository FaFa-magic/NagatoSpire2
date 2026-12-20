shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

varying vec2 world;

float hash(vec2 p) {
    vec3 v = fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));
    v += dot(v, v.yzx+33.33);
    return fract((v.x+v.y)*v.z);
}

float noise2(vec2 p) {
    vec2 a = floor(p);
    vec2 f = fract(p);
    f = f*f*(3.0-2.0*f);
    return mix(mix(hash(a),hash(a+vec2(1,0)),f.x),mix(hash(a+vec2(0,1)),hash(a+1.0),f.x),f.y);
}

void vertex() {
    world = (MODEL_MATRIX*vec4(VERTEX,1.)).xz;
}

void fragment() {
    vec2 uv = world*vec2(.63,.88);
    uv.x += mod(floor(uv.y),2.)*.5;
    float seed = hash(floor(uv));
    vec2 cell = fract(uv);
    float n = noise2(world*6.2);
    float grit = noise2(world*31.);
    vec2 d = .5-abs(cell-.5);
    float bevel = min(min(d.x*1.44,d.y), (d.x+d.y-.053)*.72) - (grit*.016+n*.011);
    float aa = max(fwidth(bevel),.002);
    vec3 col = mix(vec3(.095,.094,.165), vec3(.235,.232,.32), seed*.54+.2*grit+.26*n);
    float shadow = noise2(world*.43+vec2(TIME*.03,0.))+.21*n;
    col *= mix(vec3(.59,.64,.85),vec3(1.4,1.24,1.28),smoothstep(.56,.64,shadow));
    col += vec3(.27,.19,.19)*smoothstep(.78,.90,shadow);
    col *= .78+.22*smoothstep(.0,.10,bevel);
    col += vec3(.15,.16,.2)*(1.-smoothstep(.0,aa+.004,abs(bevel-.025)))*step(.47,cell.x+cell.y*.4);
    col = mix(vec3(.024,.019,.046),col,smoothstep(-aa,aa,bevel-.002));
    float side = smoothstep(15.,19.,-world.y);
    float lightx = mod(world.x+5.7,11.4)-5.7;
    col += vec3(.14,.042,.012)*exp(-pow(abs(lightx-2.85),2.)*1.2)*side;
    col *= .97-.39*side-smoothstep(-12.,-5.,world.y)*.49;
    vec2 field = world*vec2(2.4,2.9);
    float h = hash(floor(field));
    vec2 p = fract(field)-vec2(.28+.44*fract(h*14.),.26+.48*fract(h*63.));
    float a=h*6.28;
    p=mat2(vec2(cos(a),sin(a)),vec2(-sin(a),cos(a)))*p;
    float petal=length(p*vec2(1.,1.64))+.12*max(0.,1.-abs(p.y)*30.)*step(.06,p.x);
    float amount = step(.76-side*.29,h)*(1.-smoothstep(.087,.132,petal));
    col=mix(col,mix(vec3(.62,.16,.28),vec3(1.,.68,.74),fract(h*23.)),amount);
    ALBEDO = col;
}
