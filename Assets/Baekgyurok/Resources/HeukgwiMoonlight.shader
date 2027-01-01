Shader "Baekgyurok/HeukgwiMoonlight"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _ArcSheet ("Discharge", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Lighting Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment LitGhost
            #include "UnitySprites.cginc"
            float4 _MainTex_TexelSize, _Gaze, _Moon, _PoseTone;
            float4 _DetailGain, _Cell;
            sampler2D _ArcSheet;
            float4 _Shock;
            float _Disperse;
            float _HitWhite, _Silhouette;
            float4 _JointRadiance, _JointSource;

            float4 LitGhost(v2f i):SV_Target
            {
                float2 uv=i.texcoord;
                float4 c=SampleSpriteTexture(uv);
                float2 pixel=floor(uv*_MainTex_TexelSize.zw);
                float2 d=pixel-_Gaze.xy;
                float2 dx=float2(_MainTex_TexelSize.x,0);
                float2 dy=float2(0,_MainTex_TexelSize.y);
                // Keep adjacent atlas rows out of the light samples at the foot line.
                float4 l=tex2D(_MainTex,uv-dx),r=tex2D(_MainTex,uv+dx);
                float4 b=tex2D(_MainTex,uv-dy),t=tex2D(_MainTex,uv+dy);
                float4 coverage=float4(l.a,r.a,b.a,t.a)*
                    step(1,float4(pixel.x-_Cell.x,_Cell.z-1-pixel.x,pixel.y-_Cell.y,_Cell.w-1-pixel.y));
                float side=coverage.x-coverage.y;
                float top=coverage.z-coverage.w;
                float facing=saturate(dot(float2(side,top),_Moon.xy));
                float2 ray=round(_Moon.xy*2)*_MainTex_TexelSize.xy;
                float4 neighbor=tex2D(_MainTex,uv+ray);
                float edge=max(facing,.24*(1-neighbor.a));
                float area=length((d-float2(17,3))/float2(47,26));
                float upper=lerp(smoothstep(42,80,pixel.y-_Gaze.w),1-smoothstep(.6,1.12,area),_Gaze.z);
                // Pick up the lit shoulder plane even where it overlaps dark hair.
                float shoulder=saturate(1-length((d-float2(31,1))/float2(18,15)))*_Gaze.z;
                // Classify the unlit E palette before tinting or adding the eye halo.
                float body=1-step(.55,c.r);
                float cool=step(.06,c.b-c.r)*body;
                float pale=step(.23,c.r)*body*(1-cool);
                float plane=smoothstep(.055,.16,c.b)*body;
                // Match local contrast to idle without sampling across eyes or finger gaps.
                float4 valid=coverage*(1-step(.55,float4(l.r,r.r,b.r,t.r)));
                float4 delta=clamp(c.g-float4(l.g,r.g,b.g,t.g),-.055,.055);
                float contrast=dot(delta,valid)/max(1,dot(valid,float4(1,1,1,1)));
                float gain=lerp(_DetailGain.x,_DetailGain.y,step(.0295,c.g));
                gain=lerp(_DetailGain.z,gain,step(2.5,dot(coverage,float4(1,1,1,1))));
                c.rgb*=1+body*clamp(gain*contrast/max(.009,c.g),-.22,.22);
                edge+=shoulder*plane*(.20+.32*saturate((c.b-neighbor.b)*6));
                c.rgb*=1+body*_PoseTone.x;
                c.rgb=lerp(c.rgb,float3(.041,.029,.066),cool*(.10+.52*_PoseTone.y));
                c.rgb=lerp(c.rgb,float3(.171,.091,.165),pale*(.12+.50*_PoseTone.z));

                // Painted glints and directional light share one highlight budget.
                float relief=1-.45*cool-.25*pale;
                float rim=upper*saturate(edge)*_Moon.z*body*relief;
                c.rgb+=float3(.106,.135,.238)*rim*(1-.22*_PoseTone.y);

                // The two hot centres remain the original eye pixels, never a painted pair.
                float halo=saturate(1-length(d/float2(9,5)));
                float red=step(.58,c.r)*step(c.g,.28)*step(c.b,.21);
                float glow=_Gaze.z*_Moon.w*halo;
                c.rgb+=float3(.19,.004,.003)*glow*glow*(1-red);
                c.rgb+=float3(.11,.026,.006)*red*glow;
                float facingRim=1-lerp(coverage.x,coverage.y,.5+.5*_JointSource.x);
                float bounce=.045*plane+.32*max(facingRim,.65*(1-coverage.w));
                c.rgb+=_JointRadiance.rgb*(_JointRadiance.w*_JointSource.y*bounce*(1-red));
                if(_Shock.y>0)
                {
                    // Sprite-local atlas projection follows the pose and facing, including mirrored play.
                    float2 local=pixel-_Cell.xy-_Shock.zw;
                    float2 coord=float2(local.x+local.y*.46,local.y-local.x*.22);
                    float phase=frac(_Shock.x*3.3+coord.x*.002);
                    float key=7+floor(phase*16);
                    float2 tile=float2(fmod(key,6),5-floor(key/6));
                    float2 cell=frac((coord+float2(8,_Shock.x*102))/float2(66,53));
                    float4 arc=tex2D(_ArcSheet,(tile+clamp(cell,.015,.985))/6);
                    float drain=smoothstep(.64,1.42,_Shock.x);
                    float heightFade=1-smoothstep(lerp(78,9,drain),lerp(103,39,drain),local.y);
                    float face=smoothstep(6,21,length(d));
                    float current=arc.a*_Shock.y*(1-red)*heightFade*face*lerp(.42,1,arc.g);
                    c.rgb=lerp(c.rgb,arc.rgb,current);
                }
                if(_Disperse>0)
                {
                    float2 block=floor((pixel-_Cell.xy)/3);
                    float noise=frac(52.982*frac(dot(block,float2(.06711,.00584))));
                    float loss=_Disperse*1.38+saturate((pixel.y-_Gaze.w)/40)*.26;
                    c.rgb=lerp(c.rgb,float3(.008,.003,.018),saturate(_Disperse*5));
                    c.a*=step(loss,.38+noise);
                }
                float3 ink=lerp(float3(.009,.004,.017)+float3(.72,.008,.002)*glow*glow,
                    float3(1,.15,.035),red);
                c.rgb=lerp(c.rgb,ink,_Silhouette);
                c*=i.color;
                c.rgb=lerp(c.rgb,float3(1,.98,.94),saturate(_HitWhite)*(1-red));
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
