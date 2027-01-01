Shader "Baekgyurok/EdictInk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Lettering", 2D) = "white" {}
        _Ash ("Seal ash", 2D) = "black" {}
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
            #pragma target 3.5
            #pragma vertex SpriteVert
            #pragma fragment InkFrag
            #include "UnitySprites.cginc"
            sampler2D _Ash;
            float4 _BrushPath[24], _BrushTime[24];
            float4 _Brush, _InkPhase, _MainTex_TexelSize;

            // Stable paper grain in lettering texels, independent of camera shake.
            float grain(float2 p)
            {
                return frac(52.982*frac(dot(p,float2(.06711,.00584))));
            }

            fixed4 InkFrag(v2f i) : SV_Target
            {
                float2 px=floor(i.texcoord*_MainTex_TexelSize.zw)+.5;
                float2 unit=_MainTex_TexelSize.xy;
                float2 local=px-float2(320,432-_InkPhase.w);
                clip(_InkPhase.z*.5+19-abs(local.x));
                clip(26-abs(local.y));
                float x=local.x/_InkPhase.z+.5;
                float4 ink=SampleSpriteTexture(px*unit);
                float seed=grain(px);
                float t=_InkPhase.y;
                if(t>0)
                {
                    // Lift neighbouring strands of the original ink at staggered speeds.
                    float strand=grain(float2(floor(px.x/3),_InkPhase.w));
                    float rise=saturate((t-.13*x-.13*strand)*1.38);
                    float lift=rise*rise*(10+strand*9);
                    float2 from=px-round(float2((strand-.5)*rise*5,lift));
                    float4 vapour=SampleSpriteTexture(from*unit);
                    float fade=smoothstep(.05,.94,rise);
                    float broken=smoothstep(fade-.19,fade+.03,grain(from));
                    vapour.a*=broken*(1-smoothstep(14,25,local.y));
                    ink.a*=1-smoothstep(0,.5,rise);
                    float frame=floor(t*35);
                    float2 cell=float2(fmod(frame,6),5-floor(frame/6));
                    float2 uv=(floor(local)+.5-float2(0,12*t))/float2(_InkPhase.z+32,50)+.5;
                    float ash=tex2D(_Ash,(cell+saturate(uv))/6).a;
                    float trail=ash*.4*smoothstep(.15,.48,t)*(1-smoothstep(.52,1,t));
                    ink.rgb=lerp(ink.rgb,float3(1,.24,.1),rise);
                    if(vapour.a>ink.a)ink=float4(lerp(vapour.rgb,float3(1,.26,.11),rise),vapour.a);
                    if(trail>ink.a)ink=float4(1,.22,.1,trail);
                    ink.a*=1-smoothstep(.8,1,t);
                }
                else if(_InkPhase.x<1 && px.x>=_Brush.x)
                {
                    clip(_Brush.y-px.x);
                    // Assign each existing ink texel to its closest pen pass.
                    // At junctions favour the earlier stroke so crossings stay inked.
                    float2 pos=float2(16*(px.x-_Brush.x)/(_Brush.y-_Brush.x),11-local.y);
                    float nearest=1000, arrival=0;
                    [loop] for(int j=0;j<(int)_Brush.w;j++)
                    {
                        float4 path=_BrushPath[j];
                        float2 axis=path.zw-path.xy;
                        float along=saturate(dot(pos-path.xy,axis)/max(.001,dot(axis,axis)));
                        float dist=length(pos-path.xy-axis*along);
                        if(dist+.35<nearest)
                        {
                            nearest=dist;
                            arrival=_BrushTime[j].x+along*_BrushTime[j].y;
                        }
                    }
                    float front=_Brush.z-arrival;
                    float wet=smoothstep(-1.2,1.4,front);
                    ink.rgb=lerp(ink.rgb,float3(1,.46,.19),.8*(1-smoothstep(0,5,front)));
                    ink.a*=wet;
                }
                return ink;
            }
            ENDCG
        }
    }
}
