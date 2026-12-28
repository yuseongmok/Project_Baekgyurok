Shader "Baekgyurok/VillageRim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Rim ("Reflected light", Color) = (1,1,1,0)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Lighting Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment RimFrag
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize;
            fixed4 _Rim;
            fixed4 RimFrag(v2f i) : SV_Target
            {
                fixed4 c = SampleSpriteTexture(i.texcoord) * i.color;
                float2 stepUV = _MainTex_TexelSize.xy;
                // 원래 불투명한 도트 안에서 윗면과 옆면에만 빛을 받는다.
                half top = tex2D(_MainTex,i.texcoord+float2(0,stepUV.y)).a;
                half left = tex2D(_MainTex,i.texcoord-float2(stepUV.x,0)).a;
                half right = tex2D(_MainTex,i.texcoord+float2(stepUV.x,0)).a;
                half edge = max(1-top,(1-min(left,right))*.65);
                c.rgb = lerp(c.rgb,_Rim.rgb,edge*_Rim.a);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}