Shader "Baekgyurok/MaliceFlow" {
Properties { _MainTex("Smoke Bomb",2D)="white"{} _Jet("Jet",2D)="white"{} }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 sampler2D _Jet;
 float _Rush,_Break;
 float4 _Flow;
 float _Arm,_Side,_Squeeze;
 struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float depth:TEXCOORD1;float elevation:TEXCOORD2;};
 Out vert(appdata_base v){
    Out o;
    // Remap SealHelix from its wide rim to the anchored palm.
    float u=saturate(v.texcoord.x/4.824);
    float r=1-u;
    float a=6.283185*(.29*_Flow.x+_Arm/3+u*(.69+.64*u));
    float z=sin(a);
    float radius=r*(218-34*u);
    float height=sin(u*3.14159)*(34+_Arm*6+z*42);
    float wake=sin(27*u-6*_Flow.x+_Arm*4);
    float width=(7+102*r)*(1-.16*z)*(.95+.15*wake)*(.86+.14*z);
    height+=5*r*wake;
    float3 p=float3(_Flow.w*(radius*cos(a)-r*22),height+(v.texcoord.y-.5)*width, radius*z);
    float sink=_Squeeze*(.68+.32*_Squeeze);
    p.xy=lerp(p.xy,float2((_Arm-1)*15,0),sink);
    if(_Rush>.5){
        float spin=6.283185*(_Arm/3+u*.82-_Flow.x*1.38);
        float ring=(41+30*sin(3.14159*u))*(.68+.32*_Flow.y);
        z=cos(spin);
        p=float3(_Flow.w*(82-224*u),ring*sin(spin)+(v.texcoord.y-.5)*69,z*ring);
        p.xy*=1+float2(1.55,1.1)*_Break;
        if(_Arm>2.5){
            float bend=sin(u*8-_Flow.x*8+_Arm*3)*u*12;
            p=float3(-_Flow.w*(u*(45+115*_Flow.y)-4),
                bend+(v.texcoord.y-.5)*(35-19*u)+u*(_Arm>3.5?10:-7),0);
        }
    }
    p.xy=round(p.xy);
    o.pos=UnityObjectToClipPos(float4(p,1));
    o.uv=float2(u,v.texcoord.y);
    o.depth=z;
    o.elevation=p.y+_Rush*48;
    return o;
 }
 float4 smoke(float t,float y,float frame){
    float2 cell=float2(fmod(frame,6),4-floor(frame/6));
    float2 p=floor(float2(32+196*frac(t),14+124*y));
    return tex2D(_MainTex,(cell+(p+.5)/float2(260,176))/float2(6,5));
 }
 float4 frag(Out i):SV_Target{
    float u=i.uv.x;
    float y=i.uv.y;
    if(_Arm>2.5){
        float k=floor(frac(_Flow.x*1.18+_Arm*.47)*36);
        float2 cell=float2(fmod(k,6),5-floor(k/6));
        float2 texel=floor(float2(152-111*u,44+(y-.5)*54));
        float4 jet=tex2D(_Jet,(cell+(texel+.5)/float2(184,104))/6);
        float g=jet.g;
        float alpha=jet.a*smoothstep(.26,.65,g)*(1-smoothstep(.27,1,u))*_Flow.z;
        alpha*=smoothstep(0,.18,min(y,1-y));
        float3 tint=g>.94?float3(.82,.51,1):g>.72?float3(.58,.22,.97):float3(.34,.07,.72);
        alpha*=smoothstep(0,.045,u)*(.93-.48*u);
        return float4(lerp(tint,float3(.45,.12,.87),u),round(alpha*9)/9);
    }
    clip(i.depth*_Side);
    float time=_Flow.x+.64*_Squeeze;
    // Torn edges use late Smoke Bomb cells on a slower, shorter repeat.
    float outer=1-smoothstep(.45,.96,u);
    float trail=13*u-5*u*u-time*1.16+_Arm*.33;
    float curl=sin(u*58-time*6+_Arm+y*4);
    float wisps=smoke(trail+.09*curl,y,24).a;
    float flakes=smoke(trail*1.57-time*.29+.41,1-y,26).a;
    float fog=max(wisps,flakes*.76);
    float drift=sin(u*34-time*7+_Arm)*.085+outer*(.06*curl+.07*(flakes-wisps));
    float coreY=(y-.5)*(1.23+.23*outer)+.5+drift;
    float t=5.2*u-2.31*u*u-time*.94+_Arm*.37;
    float frame=16+floor(3+2.98*sin(time*2+_Arm));
    float4 col=lerp(smoke(t+.5,saturate(coreY),frame+2),smoke(t,saturate(coreY),frame),smoothstep(.02,.28,min(frac(t),1-frac(t))));
    float center=smoothstep(0,.44,min(coreY,1-coreY));
    float body=col.a*center*lerp(1,.47+.53*fog,outer);
    float soot=fog*outer*.85;
    float edge=smoothstep(0,.18,min(y,1-y))*smoothstep(0,.16,u)*smoothstep(0,.035,1-u);
    float alpha=smoothstep(-13,-3,i.elevation)*max(body*1.26,soot)*edge*smoothstep(.01,.51,abs(i.depth))*_Flow.z*(.65+.31*_Flow.y);
    float light=(1.72+u*(1.29+1.54*_Flow.y))*(_Side>0?.9:1.18);
    col.rgb=lerp(float3(.032,.016,.065),col.rgb*float3(1,1.07,1.19)*light,saturate(body*1.87));
    col.rgb=round(col.rgb*32)/32;
    if(_Rush>.5){
        // Thread the existing jet brush through the denser smoke ridges.
        float phase=frac(1.35*u-time*.85+.31*_Arm);
        float k=floor(frac(time*.83+_Arm*.29)*36);
        float2 grid=float2(fmod(k,6),5-floor(k/6));
        float2 px=floor(float2(149-105*phase,44+(coreY-.5)*88));
        float4 brush=tex2D(_Jet,(grid+(clamp(px,float2(1,1),float2(182,102))+.5)/float2(184,104))/6);
        float streak=brush.a*smoothstep(.38,.96,brush.g)*smoothstep(0,.18,min(phase,1-phase))*center;
        col.rgb=lerp(col.rgb*float3(2.05,1.38,2.36),float3(.79,.42,1),streak*.82);
        alpha=max(alpha,streak*edge*_Flow.z*abs(i.depth));
        col.rgb+=float3(.55,.21,.78)*saturate(_Break*8)*body;
        alpha*=smoothstep(0,.13,1-u)*(_Side>0?1:.72);
        alpha*=lerp(1,smoothstep(.08,.76,fog),saturate(_Break*4));
    }
    col.a=round(alpha*10)/10;
    clip(col.a-.05);
    return col;
 }
 ENDCG
 }
}
}
