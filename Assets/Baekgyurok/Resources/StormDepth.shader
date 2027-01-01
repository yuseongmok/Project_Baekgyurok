Shader "Baekgyurok/StormDepth"
{
    Properties { _MainTex ("PixelFX sheet", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Storm; // sheet cell, opacity, hemisphere (-front/+rear, 0 blade), intensity
            float4 _Orbit; // repeats, vertical UV scale, origin height, radius
            struct Out
            {
                float4 position:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 local:TEXCOORD1;
                float3 normal:TEXCOORD2;
            };
            Out vert(appdata_base v)
            {
                Out o;
                o.position=UnityObjectToClipPos(v.vertex);
                o.uv=v.texcoord.xy;
                o.local=v.vertex.xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(Out i):SV_Target
            {
                float3 n=normalize(i.normal);
                float2 uv;
                bool blade=_Storm.z==0;
                if(blade)
                {
                    clip(-n.z);
                    uv=i.local.xy+.5;
                }
                else
                {
                    clip(n.z*_Storm.z);
                    clip(_Orbit.z+n.y*_Orbit.w);
                    uv=float2(frac(i.uv.x*_Orbit.x),.5+(i.uv.y-.5)*_Orbit.y);
                    clip(min(uv.y,1-uv.y));
                }
                float2 size=round(_MainTex_TexelSize.zw/6);
                float2 cell=float2(fmod(_Storm.x,6),5-floor(_Storm.x/6));
                float2 pixel=clamp(floor(uv*size),0,size-1);
                float4 col=tex2D(_MainTex,(cell+(pixel+.5)/size)/6);
                clip(col.a-.09);
                float key=dot(n,float3(-.32,.68,-.65));
                float level=col.g*.56+col.b*.27+key*.23+_Storm.w*.12;
                col.rgb=(level>.86?float3(255,252,221):level>.65?float3(255,228,92):
                         level>.46?float3(255,175,32):level>.29?float3(222,103,19):float3(136,59,38))/255.;
                float alpha=col.a;
                if(!blade)
                {
                    alpha*=smoothstep(.12,.65,col.a)*smoothstep(0,.23,abs(n.z))*(_Storm.z>0?.64:1);
                    alpha*=smoothstep(0,.10,min(uv.x,1-uv.x));
                }
                col.a=round(alpha*8)/8*_Storm.y;
                return col;
            }
            ENDCG
        }
    }
}
