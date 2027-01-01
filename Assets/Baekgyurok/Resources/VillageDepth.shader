Shader "Baekgyurok/VillageDepth"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        _Grade ("RGB offset and contrast", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="False" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment GradeSprite
            #include "UnitySprites.cginc"
            float4 _Grade;
            float4 _JointRadiance, _JointSource;
            float _EdictGrade, _EdictSky;
            float _RiverEdge, _Persimmon;
            float4 _Breeze;
            float4 _HouseLight; // lantern offset, wick, screen variation, blackout
            float _Porch;
            // Pixel centres on the 640 x 360 cottage plate, measured from top left.
            float contact(float2 p,float x,float y,float rx,float ry)
            {
                float2 d=(p-float2(x,y))/float2(rx,ry);
                return saturate(1-dot(d,d));
            }

            float3 porchLight(float3 rgb,float2 p)
            {
                float x=p.x, y=p.y;
                float occlusion=0;
                if(y<196)
                {
                    float eave=1-smoothstep(158,191,y);
                    float brace=1-smoothstep(2,14,min(abs(x-452),abs(x-552)));
                    occlusion=eave*(.32+.14*brace);
                }
                if(y>=180 && y<241)
                {
                    // Earthenware: cast shadows away from the door, then darken the feet.
                    float wall=contact(p,618,213,28,30)+contact(p,599,222,24,21);
                    float gap=contact(p,605,224,7,14)+contact(p,629,221,6,17);
                    float foot=contact(p,588,235,18,3)+contact(p,620,235,16,3);
                    float cast=contact(p,610,236,39,4);
                    occlusion+=.18*wall+.28*gap+.52*foot+.21*cast;
                    // The mat starts at x=422 and the door must keep its pool of light.
                    occlusion+=.38*contact(p,458,237,47,2.8)+.18*contact(p,437,232,27,7);
                    occlusion+=.25*contact(p,528,236,27,1.6);
                }
                if(y>=241)
                {
                    occlusion+=.32*(1-smoothstep(244,256,y));
                    float sandals=contact(p,496,257,5.8,1.9)+contact(p,505,257,5.8,1.9);
                    occlusion+=.57*sandals+.27*contact(p,498,258,16,2.5);
                    occlusion+=.36*contact(p,431,252,13,2)+.35*contact(p,607,252,13,2);
                    occlusion+=.28*contact(p,476,260,7,8)+.28*contact(p,552,260,7,8);
                    occlusion+=.32*smoothstep(265,270,y);
                }
                float shade=round(saturate(occlusion)*24)/24;
                return lerp(rgb,rgb*float3(.32,.34,.48),shade);
            }

            float4 GradeSprite(v2f i) : SV_Target
            {
                float4 c=tex2D(_MainTex,i.texcoord);
                float4 tone=_Grade;
                float2 cell=floor(i.texcoord*float2(640,360));
                float row=359-cell.y;
                // Whole columns bend from the trunk outwards; no filtering between pixels.
                float x=cell.x;
                if(_Persimmon>0 && x>53 && row<133)
                {
                    float bend=smoothstep(53,233,x);
                    float offset=round(bend*lerp(_Breeze.x,_Breeze.y,bend)*2.35);
                    c=tex2D(_MainTex,i.texcoord+float2(0,offset/360));
                }
                // Detached silhouettes at the ends of the wall and porch.
                if((_RiverEdge==1 && x>178 && x<220 && row>=240 && row<269) ||
                   (_Porch==1 && ((x>=336 && x<368) || x>=624) && row>=246 && row<269) ||
                   (_RiverEdge==2 && x>72 && x<124 && row>185 && row<212))
                {
                    float root=_RiverEdge==2?212:269;
                    float wind=x<220?_Breeze.y:x<400?_Breeze.z:_Breeze.w;
                    float offset=round(wind*smoothstep(0,20,root-row)*1.8);
                    c=tex2D(_MainTex,i.texcoord-float2(offset/640,0));
                }
                if(tone.w<0 && row>=302 && row<324)
                {
                    // Only move warm blades against the violet stone. Keep mortar fixed.
                    float wind=x<140?_Breeze.x:x<315?_Breeze.y:x<480?_Breeze.z:_Breeze.w;
                    float dx=round(wind*smoothstep(0,18,324-row)*1.6);
                    float4 bent=tex2D(_MainTex,i.texcoord-float2(dx/640,0));
                    if(bent.r>bent.b || c.r>c.b)c=bent;
                }
                if(tone.w<0 && row>=284 && row<=291)
                {
                    // An occasional gust catches loose leaves, never the puddle highlights.
                    float wind=x<146?_Breeze.x:x<335?_Breeze.y:x<465?_Breeze.z:_Breeze.w;
                    float shift=round(3*smoothstep(.65,1.4,wind));
                    float gap=min(min(abs(x-31),abs(x-129)),min(abs(x-287),min(abs(x-389),abs(x-612))));
                    if(gap<=12 && shift>0)
                    {
                        float4 moved=tex2D(_MainTex,i.texcoord-float2(shift/640,0));
                        if(moved.r>moved.b*1.35 || c.r>c.b*1.35)c=moved;
                    }
                }
                // Mirror the missing river behind the wall before masking its baked sky.
                if(_RiverEdge==2 && row>=212 && row<240 && cell.x<177)
                    c=tex2D(_MainTex,float2((353.5-cell.x)/640,i.texcoord.y));
                if(_RiverEdge==1 && row<236 && cell.x<177){
                    float3 rgb=c.rgb;
                    #ifndef UNITY_COLORSPACE_GAMMA
                    rgb=LinearToGammaSpace(rgb);
                    #endif
                    if(rgb.b-rgb.r>.083 && rgb.g>rgb.r && rgb.r<.21)c.a=0;
                }
                // Lane uses the original 360-row sprite, independent of camera zoom.
                if(tone.w<0)
                {
                    float y=row;
                    // The original course (including grass) ends at row 325.
                    // Sample complete stones, with the mortar outside each footprint.
                    if(y>=326){
                        bool lower=y>=343;
                        float column=cell.x+(lower?26:12);
                        float group=floor(column/80);
                        float u=fmod(column,80);
                        float v=y-(lower?343:326);
                        if(fmod(group+(lower?1:0),3)==1)u=79-u;
                        if(u>=30 && u<51)v+=fmod(group,3)-1;
                        if(u<30 && fmod(group,2)==0)v-=1;
                        float2 src;
                        if(u<30) src=float2(288+u,306+v);
                        else if(u<51) src=float2(244+u-30,310+v-1);
                        else src=float2(320+u-51,308+v);
                        float4 stone=tex2D(_MainTex,(float2(src.x,359-src.y)+.5)/float2(640,360));
                        bool small=u>=30 && u<51;
                        if(small ? (v>=1 && v<=13) : (v>=0 && v<16))c=stone;
                    }
                    float4 masonry=lerp(float4(7,6,10,1.38),float4(2,2,4,1.15),smoothstep(300,334,y));
                    tone=y<291?float4(15,17,22,1.35):masonry;
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb=LinearToGammaSpace(c.rgb);
                #endif
                float reflection=smoothstep(.36,.53,max(c.r,c.b));
                c.rgb=saturate(round(round(c.rgb*255)*tone.w+tone.rgb)/255);
                if(_EdictGrade>0)
                {
                    float2 moonDelta=float2(cell.x-237,row-59);
                    float distancePx=length(moonDelta);
                    float halo=1-smoothstep(22,118,distancePx);
                    if(_EdictSky>1.5)
                    {
                        // Keep crater contrast while the outer rim reddens ahead of the centre.
                        float edge=saturate(distancePx/25);
                        float red=smoothstep(0,.58,_EdictGrade-.31*(1-edge));
                        float3 moon=float3(.34,.015,.028)+c.g*float3(.98,.32,.145);
                        c.rgb=lerp(c.rgb,saturate(moon),red);
                    }
                    else
                    {
                        float sky=1-smoothstep(95,285,row);
                        float spread=smoothstep(.08,.98,_EdictGrade+.16*halo-.08*(1-sky));
                        float3 dusk=c.rgb*float3(.78,.49,.64);
                        float3 blood=float3(.023+.74*c.b,.018+.23*c.g,.045+.36*c.b);
                        float3 cast=lerp(dusk,blood,sky);
                        if(_EdictSky>0)cast+=float3(.32,.034,.01)*halo*halo;
                        c.rgb=lerp(c.rgb,cast,spread);
                    }
                }
                if(_Porch==1 && cell.x>=390)
                    c.rgb=porchLight(c.rgb,float2(cell.x,row));
                if(_Porch==2)
                {
                    float2 mat=floor(float2(i.texcoord.x,1-i.texcoord.y)*float2(78,12));
                    float body=contact(mat,30,5,32,3.2);
                    float pillow=contact(mat,62,4,13,3.4);
                    c.rgb*=1-.39*saturate(body+pillow);
                }
                // Retain the original lattice, material shadows and broken puddle highlights.
                if(_HouseLight.w>0 && x>408 && row>=155 && row<295 && (_Porch==1 || _Grade.w<0))
                {
                    float warmth=smoothstep(.025,.26,c.r-c.b);
                    float paper=contact(float2(x,row),519,198,46,57);
                    float lamp=contact(float2(x,row),444+_HouseLight.x,187,41,59);
                    float reach=contact(float2(x,row),520,231,125,63);
                    float pool=contact(float2(x,row),516,281,69,23);
                    float flicker=_HouseLight.y-.94;
                    float bounce=_HouseLight.z*(.54*reach+paper+.8*pool);
                    float3 amber=float3(1,.84,.45);
                    c.rgb+=amber*_HouseLight.w*(warmth*bounce+lamp*flicker*.30);
                    if(_Grade.w<0 && row>=270)
                    {
                        float stripe=contact(float2(x,row),444+_HouseLight.x,284,17,11);
                        c.rgb+=amber*stripe*reflection*_HouseLight.w*(.041+.18*flicker);
                    }
                    c.rgb=saturate(c.rgb);
                }
                // Native plate coordinates keep wet highlights anchored through camera cuts.
                if (_JointRadiance.w>0 && _Porch!=2)
                {
                    float2 d=float2(x,row)-_JointSource.xy;
                    float fall=saturate(1-length(d)*_JointSource.z);
                    float energy=fall*fall*(3-2*fall)*_JointRadiance.w;
                    float gain=.034+.11*saturate(c.r+c.b);
                    if(_Grade.w<0)
                    {
                        float stripe=saturate(1-abs(d.x)/104);
                        gain=(.064+.36*stripe*stripe*(.24+reflection))*(1-smoothstep(288,296,row));
                    }
                    c.rgb=saturate(c.rgb+_JointRadiance.rgb*energy*gain);
                }
                // Keep the walkable lip distinct, then lose light rapidly under the coping.
                if(_Grade.w<0 && row>=291)
                {
                    float rim=smoothstep(291,295,row)*(1-smoothstep(296,302,row));
                    float shade=exp2(-max(row-298,0)*.112);
                    c.rgb=lerp(float3(.009,.005,.018),saturate(c.rgb*(1+.32*rim)),shade);
                }
                // Loose earth occupies the last five road rows only. Leave lit pools clear.
                if(_Grade.w<0 && row>=290 && row<295)
                {
                    float x=cell.x;
                    float patchId=floor(x/31);
                    float seed=fmod(patchId*17+patchId*patchId*3,29);
                    float dx=abs(fmod(x,31)-8-fmod(seed,15));
                    float grain=floor(fmod(floor(x/3)*7+seed,11)/4);
                    float depth=floor(2.8+grain*.65-dx*.32);
                    float h=294-row;
                    float3 dirt=float3(.34,.228,.255);
                    float keep=1-reflection;
                    float3 surface=c.rgb;
                    if(h<depth)
                        surface=lerp(surface,dirt, h==0?.78:.55);
                    float px=fmod(x,31)-4-fmod(seed*7,22);
                    float py=h-1-fmod(seed,3);
                    if(abs(px)<=1 && seed>4)
                    {
                        if(py==-1)surface=float3(.165,.102,.157);
                        if(py==0)surface=float3(.32,.23,.26);
                        if(py==1 && px==0)surface=float3(.56,.414,.373);
                        if(py==1 && px==1 && seed>15)surface=float3(.45,.328,.32);
                    }
                    if(px==-4 && py==0 && seed>12)surface=float3(.51,.37,.32);
                    c.rgb=lerp(c.rgb,surface,keep);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb=GammaToLinearSpace(c.rgb);
                #endif

                c*=i.color;
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
}
