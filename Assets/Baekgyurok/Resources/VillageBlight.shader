Shader "Baekgyurok/VillageBlight"
{
    Properties {
        [PerRendererData] _MainTex ("Coverage", 2D) = "white" {}
        _Cottage ("House", 2D) = "black" {}
        _Hamlet ("Village", 2D) = "black" {}
        _Lane ("Road", 2D) = "black" {}
        _Age ("Time since breach", Float) = 0
        _Sweep ("Time since counter", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Cottage, _Hamlet, _Lane;
            float _Age;
            float _Sweep;
            struct Varyings {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
            Varyings vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(p);
                o.uv=uv;
                return o;
            }
            void over(inout float4 layer,float3 tint,float amount)
            {
                layer=lerp(layer,float4(tint,1),saturate(amount));
            }
            // World cells keep highlights and smoke independent of cinematic zoom.
            float4 frag(Varyings i):SV_Target
            {
                float2 size=float2(640,360);
                float2 cell=floor(i.uv*size);
                float2 uv=(cell+.5)/size;
                float x=cell.x, y=359-cell.y;
                float t=_Age;
                float4 ink=0;
                float dx=abs(x-444),dy=abs(y-181);
                float wick=(1-smoothstep(.05,.18,t))*(.94+.06*sin(t*9));
                float halo=saturate(1-length(float2(dx,dy))*.035);
                over(ink,float3(1,.22,.024),halo*halo*.26*wick);
                if((dx==0 && y>=158 && y<176) || (dx<=5 && dy<=7 && dy>=6))
                    ink=float4(.022,.008,.014,1);
                if(dx<=4 && dy<6){
                    float grain=dx==4?.12:dx==3?.48:dy==3?.65:1;
                    ink=float4(float3(.038,.009,.021)+float3(.98,.42,.085)*grain*wick,1);
                }
                if(t<0)return ink;
                // Repaint the warm texels only. Retain the lattice, stone joints and fog.
                if(x>438 && x<605 && y>=157 && y<296)
                {
                    float4 c=y>=270?tex2D(_Lane,uv):tex2D(_Cottage,uv);
                    float warmth=saturate((c.r-c.b)*13);
                    float power=smoothstep(.16,.32,t);
                    float l=sqrt(max(0,c.r));
                    float3 cold=lerp(float3(.007,.004,.015),float3(.026,.022,.058),l);
                    over(ink,cold,c.a*warmth*power);
                }
                if(y>198 && y<222 && x<375)
                {
                    float4 c=tex2D(_Hamlet,uv);
                    float delay=x>300?.34:.67;
                    over(ink,float3(.008,.011,.04),saturate((c.r-c.b)*60)*c.a*smoothstep(delay,delay+.12,t));
                }
                float distanceX=abs(x-360);
                float stain=smoothstep(0,1.55,t-distanceX*.002);
                float horizon=saturate(1-abs(y-222)*.008);
                over(ink,lerp(float3(.009,.002,.023),float3(.073,.004,.038),horizon*horizon),stain*(.39+.15*horizon));
                // Only the lantern that received Kim Shin relights after the blackout.
                if(t>.33 && halo>0){
                    float arrival=smoothstep(.33,.45,t);
                    float soul=arrival*(.62+.07*sin(3.6*t)+.32*(1-smoothstep(.52,1.12,t)));
                    over(ink,float3(.055,.75,.82),halo*halo*.42*soul);
                    if(dx<=4 && dy<6){
                        float glass=dx==4?.11:dx==3?.43:dy==3?.58:1;
                        over(ink,float3(.32,1,1)*soul,glass*arrival);
                    }
                }
                if(y<229 || y>302 || t<.13)return ink;

                // Two unequal fronts emanate from the portal's foot.
                float age=t-.13;
                float radius=(x<360?370:290)*(1-exp(-age*1.32));
                float drift=distanceX-age*15;
                float gust=0;
                if(_Sweep>=0 && _Sweep<.65){
                    float travel=abs(x-339)-_Sweep*(x<339?290:425);
                    gust=(1-smoothstep(0,46,abs(travel)))*(1-smoothstep(.25,.65,_Sweep));
                    drift-=floor(gust*19);
                }
                float curl=sin(drift*.083)+.53*sin(drift*.21+age)+.23*sin(drift*.49);
                float reach=radius-distanceX+4*curl;
                if(reach< -12)return ink;
                float depth=smoothstep(-4,35,reach);
                float height=285-y;
                float crest=14+7*curl+5*sin(x*.039+age)+3*sin(x*.13);
                float root=height-(crest+gust*14)*depth;
                float ribbon=sin(height*.53+curl*2+sin(x*.08-age*2));
                float density=saturate((12-root+3*ribbon)*.05)*depth*(1-.72*gust);
                density*=smoothstep(-13,-2,height);
                float band=floor(density*6+.5)/6;
                over(ink,float3(.002,.0004,.007),band*.94);
                // Low, torn streamers and stray violet ash, with gaps of clear ground.
                float wisp=height-crest*.68-5*sin(drift*.09+height*.15)-5;
                float trace=saturate((curl+.5)*.77)*depth;
                over(ink,float3(.003,.001,.008),step(abs(wisp),1.7)*trace*.82);
                over(ink,float3(.18,.013,.069),step(abs(wisp-2),.56)*trace*.55);
                float ground=y-286+2*sin(x*.07)+curl*1.3;
                over(ink,float3(.008,.002,.015),step(abs(ground),1.3)*depth*saturate(.5+ribbon)*.75);
                float id=floor((x+3*sin(height*.13+t))/19);
                float cycle=frac(t*.54+id*.618);
                float fleck=abs(x-(id*19+9+3*sin(height*.13+t)));
                float ash=step(fleck,.76)*step(abs(height-8-32*cycle),1.3)*depth*(1-cycle);
                over(ink,float3(.25,.015,.068),ash);
                return ink;
            }
            ENDCG
        }
    }
}
