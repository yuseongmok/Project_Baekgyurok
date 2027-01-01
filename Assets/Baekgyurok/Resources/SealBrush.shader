Shader "Baekgyurok/SealBrush" {
Properties { _MainTex("Brush",2D)="white"{} }
SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _Rush,_Grip,_TailFade;
 float _Frame,_Side,_Alpha,_Wind,_Ignition,_FrontShade;
 struct Out {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float depth:TEXCOORD1; float facing:TEXCOORD2;float rise:TEXCOORD3; float grip:TEXCOORD4;};
 Out vert(appdata_base v){
 Out o;
 o.grip=abs(_Grip-v.vertex.y*length(unity_ObjectToWorld._m01_m11_m21)*32);
 if(_Rush>.5){
   float fan=smoothstep(0,120,v.vertex.y);
   v.vertex.xz*=lerp(.28,1.13,fan)*lerp(1.0,_Rush,fan);
 }
 o.pos=UnityObjectToClipPos(v.vertex);
 o.uv=v.texcoord.xy;
 o.rise=saturate(v.vertex.y/250.0);
 float3 radial=mul((float3x3)unity_ObjectToWorld,float3(v.vertex.x,0,v.vertex.z));
 o.depth=radial.z;
 o.facing=radial.z/length(radial);
 return o;
 }
 fixed4 frag(Out i):SV_Target{
 clip(i.depth*_Side);
 float u=frac(i.uv.x); if(_Rush>.5)u=.1+.8*u;
 float2 cell=float2(fmod(_Frame,6),5-floor(_Frame/6));
 float v=i.uv.y;
 if(_Wind>.5){
   float taper=smoothstep(0,.26,min(u,1-u));
   v=.43+(v-.43)*lerp(2.25,1.16,taper);
 }
 float2 p=floor(float2(33+u*118,clamp(20+v*54,1,102)));
 float4 col=tex2D(_MainTex,(cell+(p+.5)/float2(184,104))/6);
 clip(col.g-.22);
 float ends=smoothstep(0,.32,min(i.uv.x,4.824-i.uv.x));
 float edge=smoothstep(0,.19,min(i.uv.y,1-i.uv.y));
 col.a=saturate(col.a*1.5)*edge*ends*smoothstep(0,.46,abs(i.facing));
 clip(col.a-.12);
 col.a*=saturate(min(u,1-u)*6)*_Alpha;
  float g=col.g;
 col.rgb=g>.92?float3(1,.98,.48):g>.74?float3(1,.87,.035):g>.52?float3(1,.60,.01):g>.36?float3(1,.37,.015):float3(.91,.17,.006);
 if(_Side>0)col.rgb*=float3(.93,.60,.43);
 if(_Wind>.5){
   float3 fireInk=col.rgb;
   col.rgb=(col.b>.76?float3(255,249,238):g>.93?float3(158,255,217):
            g>.69?float3(41,214,177):g>.42?float3(13,139,123):float3(12,73,69))/255.;
   col.a*=smoothstep(0,.23,min(v,1-v));
   if(_Side>0)col.rgb*=float3(.35,.76,.79);
   if(_Ignition>0){
      float front=1.22*_Ignition-i.rise-.085*(1-g);
      col.rgb=lerp(col.rgb,fireInk,smoothstep(-.04,.035,front));
      col.rgb=lerp(col.rgb,float3(1,.95,.67),saturate(1-abs(front)*15));
      col.a=saturate(col.a*(1+.56*smoothstep(-.07,.02,front)));
   }
 }
 if(_Rush>.5){
   col.a*=smoothstep(.19,.36,v)*(1-smoothstep(.66,.83,v));
   col.a*=1-smoothstep(.49,.91,i.rise+.48*_TailFade);
   if(_Side<0)col.a*=lerp(.12,1.,smoothstep(9.,26.,i.grip));
   col.rgb*=float3(1,.91,.68);
 }
 col.a=round(col.a*6)/6;
 col.rgb*=lerp(1.,.42,_FrontShade);
 return col;
 }
 ENDCG
 }
}
}
