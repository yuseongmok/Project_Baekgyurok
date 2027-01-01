Shader "Baekgyurok/RushSmoke" {
Properties{
 [PerRendererData] _MainTex("Source",2D)="white"{}
 _Color("Tint",Color)=(1,1,1,1)
 [HideInInspector] _RendererColor("RendererColor",Color)=(1,1,1,1)
 [HideInInspector] _Flip("Flip",Vector)=(1,1,1,1)
 }
SubShader{
 Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
 Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 CGPROGRAM
 #pragma vertex SpriteVert
 #pragma fragment flame
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 fixed4 _Color, _RendererColor;
 struct RushVaryings {float4 pos:SV_POSITION;float2 texcoord:TEXCOORD0;fixed4 color:COLOR;};
 RushVaryings SpriteVert(appdata_full v){
   RushVaryings o;
   o.pos=UnityObjectToClipPos(v.vertex);
   o.texcoord=v.texcoord.xy;
   o.color=v.color*_Color*_RendererColor;
   return o;
 }
 fixed4 flame(RushVaryings i):SV_Target{
 float4 c=tex2D(_MainTex,i.texcoord);
 float heat=c.r*.65+c.b*.35;
 clip(heat-.13);
 c.rgb=heat>.85?float3(1,.94,.58):heat>.68?float3(1,.67,.12):heat>.47?float3(1,.32,.035):heat>.29?float3(.88,.12,.02):float3(.45,.045,.07);
 c.a=round(5*saturate(c.a*1.45)*i.color.a)/5;
 return c;
 }
 ENDCG
 }
}
}
