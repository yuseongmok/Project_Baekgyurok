Shader "Baekgyurok/PixelStageLight"
{
    Properties {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _PassageImage ("Passage", 2D) = "black" {}
        [PerRendererData] _PassageDepth ("Depth", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _PassageImage;
            float _PassageDepth;
            float4 _MainTex_TexelSize, _StageLight, _StageShape, _StageBounds, _StageTint;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; };
            Varyings vert(float4 p:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                p.x *= _StageShape.w;
                if (_StageShape.x > 3.5)
                {
                    p.x += _StageShape.z*p.y;
                    p.y *= -.18;
                }
                o.pos = UnityObjectToClipPos(p);
                o.world = mul(unity_ObjectToWorld,p).xy;
                o.uv = uv;
                return o;
            }
            float4 sampleCell(float2 uv)
            {
                float2 inside = step(_StageBounds.xy,uv)*(1-step(_StageBounds.zw,uv));
                return tex2D(_MainTex,uv)*inside.x*inside.y;
            }
            float4 frag(Varyings i):SV_Target
            {
                float2 cell = (floor(i.world*_StageShape.y)+.5)/_StageShape.y;
                float2 delta = _StageLight.xy-cell;
                float fall = saturate(1-length(delta)*_StageLight.z);
                float energy = fall*fall*(3-2*fall)*_StageLight.w;
                float2 texel = _MainTex_TexelSize.xy;
                if (_StageShape.x > 3.5)
                {
                    // Undo the ground projection at the centre of each world pixel.
                    float2 d = (cell-i.world)*_StageShape.y;
                    d.y /= -.18;
                    d.x = (d.x-_StageShape.z*d.y)*_StageShape.w;
                    float2 uv = i.uv+d*texel;
                    float a = max(sampleCell(uv).a, .7*sampleCell(uv+float2(0,2*texel.y)).a);
                    return float4(.007,.004,.018, saturate(.73*energy*a));
                }
                float4 c = sampleCell(i.uv);
                float2 dir = delta/max(.001,length(delta));
                float2 dx = float2(sign(dir.x)*_StageShape.w*texel.x,0);
                float2 dy = float2(0,sign(dir.y)*texel.y);
                float4 side = sampleCell(i.uv+dx);
                float4 top = sampleCell(i.uv+dy);
                float rim = saturate(dot(abs(dir),1-float2(side.a,top.a)));
                float gain;
                if (_StageShape.x < .5)
                {
                    float inset = 1-min(sampleCell(i.uv+2*dx).a,sampleCell(i.uv+2*dy).a);
                    gain = .48*rim+.085*inset+.035*saturate(5*c.r);
                    if (_PassageDepth > 0)
                    {
                        // Sample the actual 192px portal at 32 PPU, including its rippling lip.
                        float2 uv = .5 - delta/6;
                        float contact = tex2Dlod(_PassageImage,float4(saturate(uv),0,0)).a;
                        float shadow = smoothstep(.14,.84,contact)*smoothstep(0,.55,_PassageDepth);
                        float edge = 4*contact*(1-contact);
                        float3 ink = lerp(float3(.045,.006,.019),float3(1,.19,.035),.65*rim);
                        float3 tint = lerp(_StageTint.rgb,ink,shadow);
                        float alpha = max(gain*energy,max(edge*_PassageDepth,shadow*.97));
                        return float4(tint,saturate(alpha*c.a)*saturate(_StageLight.w*3));
                    }
                }
                else
                {
                    // Broken highlights follow existing stone joints, wood grain and roof tiles.
                    float detail = saturate(8*abs(c.r-side.r)+6*abs(c.b-top.b));
                    float grain = saturate(c.r*3+c.b);
                    gain = .17*rim+.065*detail+.046*grain;
                    if (_StageShape.x < 1.5)
                        gain *= .35+1.45*saturate(1-abs(delta.x)*.48);
                    if (_StageShape.x > 2.5) gain *= .62;
                }
                return float4(_StageTint.rgb, saturate(gain*energy*c.a));
            }
            ENDCG
        }
    }
}
