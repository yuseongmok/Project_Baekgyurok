Shader "Baekgyurok/VillageFooting"
{
    Properties
    {
        [PerRendererData] _MainTex ("Strip", 2D) = "white" {}
        _Body ("Current pose", 2D) = "black" {}
        _Road ("Wet road", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Body, _Road;
            float4 _Body_TexelSize, _Rect, _Pose, _Clock, _Recent, _Older;

            struct Varying { float4 pos:SV_POSITION; float2 cell:TEXCOORD0; };
            Varying vert(float4 p:POSITION)
            {
                Varying o;
                o.pos=UnityObjectToClipPos(p);
                o.cell=p.xy*float2(32,-32)+float2(320,0);
                return o;
            }

            float4 pose(float x,float h)
            {
                float2 q=floor(_Pose.zw+float2((x+.5)*_Clock.y,h+.5));
                if(any(q<0) || any(q>=_Rect.zw))return 0;
                return tex2D(_Body,(_Rect.xy+q+.5)*_Body_TexelSize.xy);
            }

            float3 road(float x,float y)
            {
                return tex2D(_Road,(float2(x,359-y)+.5)/float2(640,360)).rgb;
            }

            float wet(float x)
            {
                float3 c=max(road(x,281),max(road(x,285),road(x,288)));
                return smoothstep(.051,.23,max(c.b,c.r));
            }

            void over(inout float4 ink,float3 rgb,float a)
            {
                ink=ink*(1-a)+float4(rgb,1)*a;
            }

            void splash(inout float4 ink,float2 p,float4 stamp)
            {
                float age=_Clock.x-stamp.y;
                float x=p.x-stamp.x;
                if(stamp.w==0 || age<0 || age>.38 || abs(x)>27)return;
                float w=max(wet(stamp.x),.6*wet(stamp.x+stamp.z*4))*stamp.w;
                if(w<.04)return;
                float t=age/.38;
                float boss=_Clock.z;
                float3 light=stamp.x>470 && _Clock.w==0?float3(.96,.57,.23):float3(.42,.65,.97);
                float y=p.y+1;
                float radius=round((16+boss*9)*(1-(1-t)*(1-t)));
                float ring=length(float2(x,y*4));
                if(abs(ring-radius)<1.5 && abs(x)>radius*.24)
                    over(ink,light,w*.74*(1-t));
                if(age>.24)return;
                float u=age/.24;
                [unroll] for(int k=0;k<5;k++)
                {
                    if(k>=3 && boss==0)break;
                    float speed=k==0?12:k==1?-7:k==2?5:k==3?-15:18;
                    float2 drop=float2(round(-stamp.z*(2+speed*u)), -round((k==1?4:k==2?9:6)*(1+boss*.56)*w*4*u*(1-u)));
                    if(abs(x-drop.x)<.51 && abs(y-drop.y)<.51)
                        over(ink,light,w*(1-u*.7));
                }
            }

            float4 frag(Varying i):SV_Target
            {
                float2 p=floor(i.cell);
                float4 ink=0;
                float x=p.x-_Pose.x;
                float y=p.y;
                float boss=_Clock.z;
                float ground=1-smoothstep(0,17,_Pose.y);
                if(y>=-3 && y<=5 && abs(x)<(boss>0?76:37) && ground>0)
                {
                    float d=abs(y);
                    float foot=max(pose(x,1).a,max(pose(x,3).a,pose(x,5).a));
                    float spread=max(pose(x-2,3).a,pose(x+2,3).a);
                    float baseShade=saturate(1-length(float2(x/(boss>0?49:16),d/3.6)));
                    float shadow=.39*baseShade+(.55*foot+.18*spread)*saturate(1-d/2.7);
                    over(ink,float3(.006,.003,.015),ground*saturate(shadow));
                    if(y>=1)
                    {
                        float sheen=max(wet(p.x),.65*wet(_Pose.x));
                        float ripple=round(sin(y*3.8+floor(_Clock.x*9)*.65+x*.09)*y*.48);
                        float4 echo=pose(x+ripple,y*(boss>0?11:7)-5);
                        float mask=(y==3?.38:1)*sheen*ground*echo.a*(1-y/6);
                        float3 tint=p.x>470 && _Clock.w==0?float3(.33,.14,.058):float3(.10,.15,.32);
                        float3 glint=lerp(echo.rgb,tint,.28);
                        over(ink,glint,.78*mask);
                    }
                }
                splash(ink,p,_Older);
                splash(ink,p,_Recent);
                return ink;
            }
            ENDCG
        }
    }
}