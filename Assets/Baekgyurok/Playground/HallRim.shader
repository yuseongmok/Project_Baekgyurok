Shader "Baekgyurok/Hall Rim"
{
 Properties {
  [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
  _Color ("Tint", Color) = (1,1,1,1)
  [HideInInspector] _RendererColor ("RendererColor",Color) = (1,1,1,1)
  [HideInInspector] _Flip ("Flip",Vector) = (1,1,1,1)
  [HideInInspector] _Rim ("Rim",Vector) = (0,0,0,0)
  [HideInInspector] _Sides ("Sides",Vector) = (0,0,0,0)
 }
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma vertex SpriteVert
   #pragma fragment LitSprite
   #include "UnitySprites.cginc"
   float4 _MainTex_TexelSize, _Rim, _Sides;
   fixed4 LitSprite(v2f i):SV_Target {
     fixed4 c = SampleSpriteTexture(i.texcoord)*i.color;
     float2 d = _MainTex_TexelSize.xy;
     float2 dx = float2(d.x*_Flip.x,0);
     float left = 1-tex2D(_MainTex,i.texcoord-dx).a;
     float right = 1-tex2D(_MainTex,i.texcoord+dx).a;
     float up = 1-tex2D(_MainTex,i.texcoord+float2(0,d.y)).a;
     float edge = max(max(left*_Sides.x,right*_Sides.y),up*_Sides.z);
     float3 base = c.rgb;
     #ifndef UNITY_COLORSPACE_GAMMA
     base = LinearToGammaSpace(base);
     #endif
     float amount = _Rim.w*(.035+.965*edge)*(1-.75*smoothstep(.56,.92,max(base.r,max(base.g,base.b))));
     base = lerp(base,max(base,_Rim.rgb),amount);
     #ifndef UNITY_COLORSPACE_GAMMA
     base = GammaToLinearSpace(base);
     #endif
     return fixed4(base*c.a,c.a);
   }
   ENDCG
  }
 }
}
