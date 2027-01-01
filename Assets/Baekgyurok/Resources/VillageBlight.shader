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
            float4 _DriftLeaf;
            float4 _HouseLight;
            float _Sweep;
            float4 _BattleImpact; // source x, travelled pixels, pressure, kind
            float4 _BattleGust;   // age, facing, lantern swing, flicker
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
            float4 villageInk(Varyings i)
            {
                float2 size=float2(640,360);
                float2 cell=floor(i.uv*size);
                float2 uv=(cell+.5)/size;
                float x=cell.x, y=359-cell.y;
                float t=_Age;
                float4 ink=0;
                float sway=clamp(_HouseLight.x+_BattleGust.z,-9,9);
                float cord=round(sway*saturate((y-158)/17));
                float dx=abs(x-444-cord),dy=abs(y-181+round(abs(sway)*.14));
                float kind=_BattleImpact.w;
                float delta=x-_BattleImpact.x;
                float along=(kind==1 || kind==3)?delta*_BattleGust.y:abs(delta);
                float behind=_BattleImpact.y-along;
                float pressure=_BattleImpact.z*smoothstep(-20,0,along);
                float pulse=pressure*(1-smoothstep(0,kind==3?86:55,abs(behind)));
                float wake=pressure*(1-smoothstep(0,kind==3?175:92,abs(behind-24)));
                float wick=(1-smoothstep(.05,.18,t))*_HouseLight.y;
                float halo=saturate(1-length(float2(x-444-sway,dy))*.035);
                over(ink,float3(1,.22,.024),halo*halo*.26*wick);
                if((dx==0 && y>=158 && y<176) || (dx<=5 && dy<=7 && dy>=6))
                    ink=float4(.022,.008,.014,1);
                if(dx<=4 && dy<6){
                    float grain=dx==4?.12:dx==3?.48:dy==3?.65:1;
                    ink=float4(float3(.038,.009,.021)+float3(.98,.42,.085)*grain*wick,1);
                }
                // Two low banks drifting behind the actors give way to the rupture.
                if(t<.65 && y>186 && y<284){
                    float bank=245+6*sin(x*.021+t*.45)+4*sin(x*.037-t*.26);
                    float w=sin(x*.033+t*.53+y*.12)+.55*sin(x*.071-t*.4+y*.18);
                    float low=saturate(1-abs(y-bank)/24)*(.65+.22*w);
                    float high=saturate(1-abs(y-bank+19+6*sin(x*.018-t*.3))/11)*(.36-.16*w);
                    float veil=floor(saturate(low+high)*15)/15;
                    // Keep the foreground porch and step above the river mist.
                    if(x>=390 && y<270)veil*=1-.54*tex2D(_Cottage,uv).a;
                    over(ink,float3(.16,.21,.39),veil*.21*(1-smoothstep(-.35,.65,t)));
                }
                // Pick a leaf directly from the existing lane palette and silhouette.
                float2 leafDelta=float2(x,y)-_DriftLeaf.xy;
                if(_DriftLeaf.w>0 && abs(leafDelta.x)<=6 && abs(leafDelta.y)<=6)
                {
                    float flip=_DriftLeaf.z;
                    float u=round(leafDelta.x*(1.45+abs(flip)*1.5));
                    float v=leafDelta.y-round(leafDelta.x*flip*.82);
                    float2 sampleUV=(float2(129,72)+float2(u,-v)+.5)/size;
                    float3 leafColor=tex2D(_Lane,sampleUV).rgb;
                    if(abs(u)<=8 && abs(v)<=2 && leafColor.r>leafColor.b*1.5)
                        over(ink,leafColor*1.34,_DriftLeaf.w*.94);
                }
                if(t<0)return ink;
                // Repaint the warm texels only. Retain the lattice, stone joints and fog.
                if(x>407 && y>=157 && y<296)
                {
                    float4 c=y>=270?tex2D(_Lane,uv):tex2D(_Cottage,uv);
                    float warmth=saturate((c.r-c.b)*13);
                    float power=smoothstep(.16,.32,t)*smoothstep(408,440,x);
                    float l=sqrt(max(0,c.r));
                    float3 cold=lerp(float3(.007,.004,.015),float3(.026,.022,.058),l);
                    // Preserve cool material highlights after extinguishing the window.
                    float pottery=max(1-smoothstep(9,14,abs(x-608)),smoothstep(207,215,y))*
                        smoothstep(571,578,x)*(1-smoothstep(628,634,x))*
                        smoothstep(194,196,y)*(1-smoothstep(232,238,y));
                    float stepLight=smoothstep(246,252,y)*(1-smoothstep(258,263,y))*
                        (1-smoothstep(9,18,abs(x-501)));
                    cold+=float3(.072,.063,.11)*saturate(c.g*2.6)*(pottery+stepLight);
                    over(ink,cold,c.a*warmth*power*(y>=270?.65:1));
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
                over(ink,lerp(float3(.009,.002,.023),float3(.073,.004,.038),horizon*horizon),stain*(.39+.15*horizon)*(1-smoothstep(286,310,y)));
                // Only the lantern that received Kim Shin relights after the blackout.
                if(t>.33 && halo>0){
                    float arrival=smoothstep(.33,.45,t);
                    float soul=(1-.64*_BattleGust.w)*arrival*(.62+.07*sin(3.6*t)+.32*(1-smoothstep(.52,1.12,t)));
                    over(ink,float3(.055,.75,.82),halo*halo*.42*soul);
                    if(dx<=4 && dy<6){
                        float glass=dx==4?.11:dx==3?.43:dy==3?.58:1;
                        over(ink,float3(.32,1,1)*soul,glass*arrival);
                    }
                }
                // 창호, 항아리, 마루의 밝은 면에만 지나가는 검붉은 빛을 남긴다.
                if(kind>0 && x>345 && y>=158 && y<270)
                {
                    float4 wall=tex2D(_Cottage,uv);
                    float rim=saturate(wall.r*2.6+.12)*wall.a;
                    float falloff=saturate((y-156)/94);
                    over(ink,float3(.92,.086,.14),pulse*rim*falloff*(kind==3?.52:.28));
                    // 포효와 착지 충격이 닿은 처마 아래에서 마른 볏짚이 떨어진다.
                    if((kind==2 || kind==4) && x>425 && y<235)
                    {
                        float id=floor(x/16);
                        float seed=frac(id*.618);
                        float p=saturate((behind-12*seed)/190);
                        float strawX=id*16+3+floor(seed*7+4*p);
                        float strawY=160+floor((40+31*seed)*p*p);
                        float strand=step(abs(y-strawY),1+seed)*step(abs(x-strawX-round((y-strawY)*.53)),.5);
                        over(ink,float3(.79,.49,.28),strand*pressure*step(0,behind)*(1-p)*.76);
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
                gust=max(gust,wake*(kind==4?1:.76));
                drift-=round(wake*22)*((kind==1 || kind==3)?_BattleGust.y:sign(delta));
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
                over(ink,float3(.002,.0004,.007),band*lerp(.87,.36,smoothstep(265,285,y)));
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
                if(kind>0 && y>=270 && y<=294)
                {
                    // 물기 있는 돌길 위에서 빛이 끊어지며 파면을 따라간다.
                    float4 lane=tex2D(_Lane,uv);
                    float wet=saturate(max(lane.r,lane.b)*3+.085);
                    float streak=step(.36,frac(floor(x/9)*.38+y*.61));
                    float ripple=step(abs(y-284-round(3*sin(.14*behind))),.6);
                    float3 tint=float3(.51,.13,1);
                    over(ink,tint,pulse*wet*(.22+.48*streak)+wake*ripple*.33);
                }
                // 바닥의 낙엽은 지나간 바람에만 들린다. 원경과 고정 시설은 움직이지 않는다.
                if(kind>0 && kind!=4 && y>=248 && y<290)
                {
                    float id=floor(x/32);
                    float seed=frac(id*.731);
                    float center=id*32+16;
                    float dir=(kind==1 || kind==3)?_BattleGust.y:sign(center-_BattleImpact.x);
                    float d=(center-_BattleImpact.x)*dir;
                    float p=saturate((_BattleImpact.y-d)/(kind==3?160:98));
                    float hop=4*p*(1-p);
                    float leafX=center+round(dir*21*(p-.5));
                    float leafY=287-round(hop*(9+seed*19)*(kind==1?1.34:1));
                    float u=x-leafX;
                    float v=y-leafY-round(u*sin(8*p+id)*.56);
                    float edge=step(abs(u)+abs(v)*2,2+seed*1.5);
                    float3 leaf=v<0?float3(.89,.43,.19):float3(.42,.13,.096);
                    over(ink,leaf,edge*step(0,d)*_BattleImpact.z*saturate(hop*3)*.92);
                }
                return ink;
            }
            float4 frag(Varyings i):SV_Target
            {
                float4 ink=villageInk(i);
                if(_BattleImpact.w!=4) return ink;
                float2 size=float2(640,360);
                float2 cell=floor(i.uv*size);
                float x=cell.x, y=359-cell.y, age=_BattleGust.x;
                float origin=_BattleImpact.x;
                float distanceFromBoss=length(float2(x-origin,(y-234)*1.35));
                float dim=smoothstep(0,.065,age)*(1-smoothstep(.19,.86,age));
                over(ink,float3(.002,.001,.007),dim*(.23+.42*smoothstep(36,224,distanceFromBoss)));
                // 진행 방향의 반대쪽 셀까지 확인해 낙엽이 구간 경계에서 끊기지 않게 한다.
                if(y>=226 && y<=290)
                {
                    float side=x<origin?-1:1;
                    [unroll] for(int j=0;j<4;j++)
                    {
                        float id=floor(x/36)-side*j;
                        float seed=frac(id*.731+.31);
                        float startX=id*36+10+floor(seed*16);
                        float d=(startX-origin)*side;
                        float p=saturate((age-d/640-seed*.034)/(.38+seed*.19));
                        float hop=4*p*(1-p);
                        float u=x-startX-side*round((52+seed*36)*p*(2-p));
                        float v=y-286+round(hop*(22+seed*34));
                        float spin=sin(p*11+id);
                        float2 local=float2(round(u*(1.35+abs(spin)*1.7)),round(v-u*spin*.84));
                        float3 leaf=tex2Dlod(_Lane,float4((float2(129,72)+local+.5)/size,0,0)).rgb;
                        if(d>=0 && abs(local.x)<=8 && abs(local.y)<=2 && leaf.r>leaf.b*1.5)
                            over(ink,leaf*1.44,_BattleImpact.z*saturate(hop*4));
                    }
                }
                return ink;
            }
            ENDCG
        }
    }
}
