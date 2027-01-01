Shader "Baekgyurok/CourtSheet"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sheet",2D)="white"{}
        _Color ("Tint",Color)=(1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer",Color)=(1,1,1,1)
        [HideInInspector] _Flip ("Flip",Vector)=(1,1,1,1)
        _Grid ("Columns, rows, horizontal and vertical feather",Vector)=(6,12,.28,.22)
    }
    SubShader
    {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False"}
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment SheetFrag
            #include "UnitySprites.cginc"
            float4 _Grid;
            fixed4 SheetFrag(v2f i):SV_Target
            {
                float2 uv=frac(i.texcoord*_Grid.xy);
                float2 fade=smoothstep(0,_Grid.zw,min(uv,1-uv));
                return SpriteFrag(i)*(fade.x*fade.y);
            }
            ENDCG
        }
    }
}
