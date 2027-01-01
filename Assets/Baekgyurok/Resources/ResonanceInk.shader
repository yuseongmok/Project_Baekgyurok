Shader "Baekgyurok/ResonanceInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Spell sheet", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment InkFrag
            #include "UnitySprites.cginc"
            fixed4 InkFrag(v2f i) : SV_Target
            {
                // Both approved sheets are 6 x 6. Fade inside each frame, before its cut edge.
                float2 cell = frac(i.texcoord * 6);
                float2 edge = min(cell, 1-cell);
                fixed4 sampleInk = SampleSpriteTexture(i.texcoord);
                fixed a = sampleInk.a * i.color.a * smoothstep(0,.23,edge.x) * smoothstep(0,.18,edge.y);
                fixed3 rgb = sampleInk.rgb * i.color.rgb;
                if (i.color.b > .8)
                    rgb = lerp(fixed3(.17,.43,1),fixed3(.88,1,1),sampleInk.b);
                return fixed4(rgb,a);
            }
            ENDCG
        }
    }
}