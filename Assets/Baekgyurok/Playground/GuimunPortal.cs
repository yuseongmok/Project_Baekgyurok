using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // World-locked 32 PPU surface. The reflected scene is sampled in integer pixels.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class GuimunPortal : MonoBehaviour
    {
        public Texture2D vista;
        const int Size=192,Half=96;
        Texture2D output;
        Sprite screen;
        Color32[] source;
        readonly Color32[] pixels=new Color32[Size*Size];
        const float OpenSeconds=1.15f, CloseSeconds=.7f, PulseSeconds=.8f;
        float time,step,proximity,pulse,opening;
        public bool IsOpen => opening>=1;
        static readonly Color32 ember=new Color32(252,51,38,255),gold=new Color32(255,177,77,255),
            ivory=new Color32(255,246,208,255),mist=new Color32(146,82,155,255);

        public void ResetGate(){
            time=step=proximity=opening=0;pulse=PulseSeconds;
            PrepareSurface();
            Paint();
        }
        void PrepareSurface(){
            if(!screen){
                source=vista.GetPixels32();
                output=new Texture2D(Size,Size,TextureFormat.RGBA32,false){
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                screen=Sprite.Create(output,new Rect(0,0,Size,Size),new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
                GetComponent<SpriteRenderer>().sprite=screen;
            }
        }
        void OnDestroy(){
            if(debris)Destroy(debris.gameObject);
            if(debrisSprite)Destroy(debrisSprite);
            if(debrisMap)Destroy(debrisMap);
            if(screen)Destroy(screen);
            if(output)Destroy(output);
        }
        // HallNetwork.cs의 권한 틱과 로컬 미리보기에서 공유하는 개폐 속도
        internal static float Progress(float value,bool both,float dt) =>
            MoveTowards(value,both?1:0,dt/(both?OpenSeconds:CloseSeconds));


        public void Advance(float a,float b,float dt,float? synced=null){
            bool both=a>=1 && b>=1;
            bool wasOpen=IsOpen;
            opening=synced ?? Progress(opening,both,dt);
            proximity=MoveTowards(proximity,Max(a,b),dt*2);
            time+=dt;step+=dt;
            pulse=!both?PulseSeconds:!wasOpen && IsOpen?0:pulse+dt;
            if(step<1f/30)return;
            step%=1f/30;
            Paint();
        }
        void Dot(int x,int y,Color32 c){
            if(Abs(x)<Half && Abs(y)<Half)pixels[(y+Half)*Size+x+Half]=c;
        }
        // Draw one mirrored half in door-local pixels so the fittings move with the wood.
        static Color32 Door(int u,int y,float charge){
            int h=Abs(y), plank=u%12;
            Color32 bronze=new Color32(183,104,46,255), iron=new Color32(41,25,37,255);
            Color32 c=plank==0?iron:plank==1?new Color32(141,53,38,255):
                new Color32((byte)(88+u%7*3),29,32,255);
            if(h>=26 && h<=33){
                c=h==33?bronze:iron;
                int dx=u%12-6,dy=h-30;
                if(dx*dx+dy*dy<=4)c=dy>0?gold:bronze;
            }
            if(u<=4)c=u==4?bronze:iron;
            int diamond=u+h;
            if(diamond<=21){
                c=diamond>=19?bronze:iron;
                if(diamond==15 || diamond<=6)c=Color32.Lerp(ember,ivory,charge);
            }
            if(u<=1)c=Color32.Lerp(bronze,ivory,charge);
            return c;
        }
        // Village only. The headquarters still uses Advance and the wooden doors.
        internal const float FirstStop=-1.35f, SecondStop=-.67f;
        int portalFrame=int.MinValue;
        readonly Color32[] hell=new Color32[128*128];
        internal void PrepareRite(Texture2D ghost){
            PrepareSurface();
            for(int k=0;k<5;k++){
                int left=(k+2)*176+20;
                var patch=ghost.GetPixels(left,gripHeight[k]-12,28,24);
                breachPoses[k]=System.Array.ConvertAll(patch,c=>(Color32)c);
            }
            // Keep the distant tiled roofs, grade the valley into a river of fire.
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                int i=y*128+x;
                Color32 c=source[i];
                float l=(c.r*2+c.g*2+c.b)/5f;
                float glow=Clamp01((l-15)/95);
                var shade=Color32.Lerp(new Color32(24,9,34,255),new Color32(196,43,36,255),glow);
                if(c.r>c.b+18)shade=Color32.Lerp(ember,gold,Clamp01(c.g/160f));
                hell[i]=shade;
            }
            portalFrame=int.MinValue;
            opening=0;
        }
        static float Pulse(float t)=>t<0?0:1-SmoothStep(0,1,t/.29f);
        internal static float WardPulse(float t)=>.73f*Pulse(t-FirstStop)+Pulse(t-SecondStop);

        internal void ResetRiteOpening(){
            opening=0;
            portalFrame=int.MinValue;
        }

        internal void SampleRite(float age,float t){
            // Anchor sampling to the crossing so the captive and released poses never overlap.
            int key=FloorToInt(t*30);
            if(key==portalFrame)return;
            portalFrame=key;
            age+=key/30f-t;
            t=key/30f;
            opening=SmoothStep(0,1,InverseLerp(.05f,1.52f,age));
            System.Array.Clear(pixels,0,pixels.Length);
            float push=WardPulse(t);
            float broken=SmoothStep(0,1,InverseLerp(0,.23f,t));
            float sink=SmoothStep(0,1,InverseLerp(-.89f,-.44f,t));
            float radius=opening*(54-9*broken+8*Pulse(t));
            float darkness=SmoothStep(0,1,InverseLerp(-2.27f,-1.77f,t))*(1-broken);
            float width=SmoothStep(.055f,1,InverseLerp(.22f,1.46f,age));
            float flicker=age*3;
            int dx=RoundToInt(-6*push*Cos(44*t)),dy=RoundToInt(3*push*Sin(52*t));
            for(int y=-78;y<=78;y++){
                float curl=Sin(y*.12f-flicker)*2+Sin(y*.49f+age*5);
                float stream=Sin(y*1.65f+age*4);
                for(int x=-78;x<=78;x++){
                    float u=(x-curl*(1.4f-opening))/width;
                    float r=Sqrt(u*u+y*y);
                    if(r>radius+16)continue;
                    float ripple=Sin(x*.24f+flicker)+Sin((x+y)*.42f-age*4);
                    float d=r-radius-curl-ripple*(.75f+broken+push*2);
                    if(d>10)continue;
                    Color32 c;
                    if(d>0){
                        c=new Color32(210,24,47,(byte)(124*Pow(1-d*.1f,2)));
                    }else if(d> -4){
                        c=d> -1.5f?new Color32(68,9,34,255):
                            ripple+curl*.47f>.85f?new Color32(255,128,56,255):ember;
                    }else{
                        float warp=1-.22f*push*Clamp01(1-r/54f);
                        int sx=Clamp(64+RoundToInt(x*warp+curl*.37f),0,127);
                        int sy=Clamp(64+RoundToInt(y*warp),0,127);
                        c=hell[sy*128+sx];
                        float river=Abs(x-13*Sin(y*.14f)-6*stream);
                        if(y< -19 && river<3+(-y-19)*.55f)
                            c=Color32.Lerp(ember,gold,Clamp01(.4f+stream*.44f+ripple*.18f));
                        c=Color32.Lerp(c,new Color32(14,4,25,255),darkness*.75f);
                        if(d> -12)c=Color32.Lerp(c,ember,.48f*(1+d/12f));
                    }
                    if(sink>0){
                        float coverage=Clamp01((sink*77-r+2*ripple)/13);
                        if(coverage>0)c=Color32.Lerp(c,Hollow(x,y,d,ripple,t),coverage);
                    }
                    Dot(x+dx,y+dy,c);
                }
            }
            // Tangential sparks trace the moving rim without a solid frame.
            for(int i=0;i<38-RoundToInt(34*sink);i++){
                float a=i*2.4f+age*(.6f+i%4*.17f);
                float r=radius+2+7*Sin(age*3+i);
                int len=2+i%7;
                for(int j=0;j<len;j++){
                    float p=a-.018f*j;
                    var c=Color32.Lerp(i%4==0?gold:ember,new Color32(110,7,33,35),j/(float)len);
                    Dot(dx+RoundToInt(Cos(p)*r*width),dy+RoundToInt(Sin(p)*r),c);
                }
            }
            if(sink>0)Leak(t,radius,sink);
            if(t>=-1.54f&&t<0)Tear(t,dx,dy);
            if(t>=FirstStop&&t<.12f)Seal(t,dx,dy);
            // Fracture from the centre out. Detached pieces live on the debris layer.
            if(t>=0){
                opening=0;
                for(int i=0;i<pixels.Length;i++){
                    int px=i%Size-Half,py=i/Size-Half;
                    int chip=((px>>2)*73^(py>>2)*151)&31;
                    float front=broken*152-chip;
                    if(front>0 && px*px+py*py<front*front)pixels[i]=default;
                }
            }
            output.SetPixels32(pixels);
            output.Apply(false);
        }

        // Recessed, off-centre throat. The torn outer lip and the deeper folds
        // move at different rates while the centre stays completely opaque.
        static Color32 Hollow(int x,int y,float d,float ripple,float t){
            if(d>0)return new Color32(105,18,64,(byte)(95*(1-d*.1f)));
            float seam=Sin(.17f*x+.09f*y-t*1.6f)+ripple*.45f;
            if(d> -2)return seam>.35f?new Color32(211,49,64,255):new Color32(48,12,44,255);
            if(d> -5+seam)return new Color32(15,6,28,255);
            float u=x+4, v=y-4;
            float fold=Sqrt(u*u+v*v)+Sin(.19f*y+t)*2+Sin(.15f*x-t*.8f);
            if(fold<19)return new Color32(3,2,9,255);
            if(fold<25+seam)return new Color32(14,8,27,255);
            if(fold<30+seam*2)return new Color32(38,15,49,255);
            if(fold<34-seam)return new Color32(23,10,37,255);
            if(d> -8 && seam>.2f)return new Color32(146,31,63,255);
            return new Color32(69,18,53,255);
        }

        // Ink billows peel off the lip. The two lower leaks fall to the road
        // (73 cells below centre); side wisps curl upward and break apart.
        void Leak(float t,float radius,float sink){
            for(int i=0;i<12;i++){
                int side=(i&1)==0?-1:1;
                int band=i/2;
                float a=-1.24f+band*.47f+.09f*side+.14f*Sin(i*4.1f);
                float phase=t*(1.7f+.17f*(i%3))+i*4.39f;
                float vent=band==0?1:SmoothStep(0,1,.45f+.57f*Sin(phase*.71f));
                float reach=(12+15*vent+4*Cos(phase*.6f))*sink;
                if(band==0)reach=(35+4*Sin(phase))*sink;
                for(int j=0;j<reach;j++){
                    float q=j/reach;
                    float bend=Sin(phase-j*.29f)+.43f*Sin(j*.56f-phase*1.7f);
                    float x=Cos(a)*(radius-4)+j*(band==0?.45f:1-.43f*q*q);
                    float y=Sin(a)*(radius-4)+j*(band==0?-1:band==1?-.65f:.35f+q*.46f);
                    if(band<2)x+=bend*(2+q*3);
                    else y+=bend*(2+q*3);
                    int cx=side*RoundToInt(x),cy=RoundToInt(y);
                    if(q>.65f && (bend<-.55f || j%3!=0))continue;
                    int w=Max(1,RoundToInt(4-3*q+1.3f*bend));
                    float density=sink*(1-q*q)*vent;
                    var ink=new Color32(10,5,22,(byte)(255*density));
                    var fringe=new Color32(61,18,57,(byte)(145*density));
                    for(int sy=-w;sy<=w;sy++)
                        for(int sx=-w;sx<=w;sx++){
                            int rr=sx*sx+sy*sy;
                            if(rr>w*w)continue;
                            int px=cx+sx,py=cy+sy;
                            if(Abs(px)>=Half||Abs(py)>=Half)continue;
                            int index=(py+Half)*Size+px+Half;
                            if(pixels[index].a>=ink.a)continue;
                            pixels[index]=rr>w*(w-1)&&sy>0&&bend>.65f?fringe:ink;
                        }
                }
            }
        }

        // Full-body keys behind the ward; the opening reveals only the fingers and wrist.
        readonly Color32[][] breachPoses=new Color32[5][];
        // Window into each full pose, measured from its baseline.
        static readonly int[] gripHeight={44,59,66,56,51};

        void Tear(float t,int dx,int dy){
            float rake=SmoothStep(0,1,InverseLerp(-1.54f,-1.03f,t));
            float pull=SmoothStep(0,1,InverseLerp(-.86f,-.51f,t));
            float gape=SmoothStep(0,1,InverseLerp(-.79f,-.44f,t));
            float flash=SmoothStep(0,1,InverseLerp(-.38f,-.30f,t));
            int grip=RoundToInt(-13-12*rake-6*pull);
            int offset=RoundToInt(18-10*rake-13*pull);
            int length=RoundToInt(9+16*rake+19*pull);
            for(int y=-length;y<=length;y++){
                float taper=1-Abs(y)/(float)length;
                int centre=dx-12+y/3+RoundToInt(1.6f*Sin(y*.45f)+12*gape);
                int width=RoundToInt((2+6*rake+9*pull+29*gape)*Sqrt(taper));
                for(int x=-width;x<=width;x++){
                    int u=x+centre,v=dy+y;
                    if((u-dx)*(u-dx)+y*y>50*50)continue;
                    int rim=width-Abs(x);
                    Dot(u,v,rim==0?new Color32(176,29,55,255):rim<3?new Color32(80,9,38,255):
                        rim<7?new Color32(28,5,26,255):new Color32(3,2,9,255));
                }
            }
            int key=t< -1.44f?0:t< -1.34f?1:t< -1.13f?2:t< -.91f?1:t< -.76f?2:t< -.64f?3:4;
            var hand=breachPoses[key];
            for(int j=0;j<24;j++)for(int i=0;i<10+key*4;i++){
                Color32 c=hand[j*28+i];
                if(c.a==0)continue;
                float shade=1-SmoothStep(0,1,InverseLerp(5+key*4,10+key*4,i));
                int u=dx+grip+i-5,v=dy+offset+j-12;
                int p=(v+Half)*Size+u+Half;
                pixels[p]=Color32.Lerp(pixels[p],c,shade);
            }
            if(flash<=0)return;
            float flare=flash*(1-SmoothStep(0,1,InverseLerp(-.29f,-.10f,t)));
            for(int side=-1;side<=1;side+=2){
                int cx=dx+11+side*4,cy=dy+8;
                for(int y=-9;y<=9;y++)for(int x=-15;x<=15;x++){
                    // Keep each pupil clear of the other eye's halo.
                    if(side*x < (side<0 ? -4 : -3))continue;
                    int h=y-RoundToInt(side*x*.33f);
                    float glow=Clamp01(1-(x*x*.006f+y*y*.012f));
                    float strength=glow*glow*(.4f+.6f*flare)*flash;
                    if(y==0&&Abs(x)<14)strength=Max(strength,flare*.76f*(1-Abs(x)/15f));
                    int p=(cy+y+Half)*Size+cx+x+Half;
                    Color32 col=Color32.Lerp(pixels[p],new Color32(241,0,24,255),strength);
                    if(Abs(x)<=2*flash&&h<=1&&h>=-1)
                        col=Abs(x)<1&&h==0?new Color32(255,165,105,255):new Color32(255,14,29,255);
                    pixels[p]=col;
                }
            }
        }

        void Seal(float t,int dx,int dy){
            float wave=WardPulse(t);
            float final=InverseLerp(-.08f,0,t);
            float shine=Max(wave,final);
            int cx=dx-26,cy=dy+7;
            float fade=1-SmoothStep(0,1,t/.12f);
            void Mark(int x,int y,float strength){
                if((x-dx)*(x-dx)+(y-dy)*(y-dy)>54*54)return;
                if(t>=-.44f&&t<-.06f)strength*=.12f;
                if(t<0&&x>dx-6&&y>dy-4&&y<dy+20)return;
                int index=(y+Half)*Size+x+Half;
                pixels[index]=Color32.Lerp(pixels[index],shine>.6f?ivory:gold,Clamp01(strength*fade));
            }
            // The first four cracks stay dimly visible when the membrane springs back.
            for(int i=0;i<14;i++){
                float start=i<4?FirstStop:i<9?SecondStop:-.13f;
                if(t<start)continue;
                int length=RoundToInt((i<4?28:50)*SmoothStep(0,1,(t-start)/.11f));
                float a=2.4f*i+.24f;
                float px=cx,py=cy;
                for(int j=0;j<length;j++){
                    float angle=a+.58f*Sin(i*8+j/6*2.6f)+.19f*Cos(j*.5f);
                    px+=Cos(angle); py+=Sin(angle);
                    int x=RoundToInt(px),y=RoundToInt(py);
                    Mark(x,y,.28f+.7f*shine);
                    if(j%12==6)for(int n=1;n<7;n++)
                        Mark(x+RoundToInt(n*Cos(a+.86f)),y+RoundToInt(n*Sin(a+.86f)),.17f+.55f*shine);
                }
            }
            if(shine<.03f)return;
            for(int j=0;j<320;j++){
                float a=j*PI/160;
                float radius=13+6*(1-shine);
                if(j%80<70)Mark(cx+RoundToInt(radius*Cos(a)),cy+RoundToInt(radius*Sin(a)),shine*.88f);
                if(j%40<16)Mark(cx+RoundToInt((radius+4)*Cos(a)),cy+RoundToInt((radius+4)*Sin(a)),shine*.66f);
            }
            for(int n=-8;n<=8;n++){
                Mark(cx+n,cy+8-Abs(n),shine);Mark(cx+n,cy-8+Abs(n),shine);
                Mark(cx+n,cy,shine*.75f);Mark(cx,cy+n,shine*.75f);
            }
        }

        const int FieldW=352,FieldH=224;
        SpriteRenderer debris;
        Sprite debrisSprite;
        Texture2D debrisMap;
        Color32[] field;
        int debrisFrame=-1;

        // Separate from the tinted portal so chips can travel beyond the brass rim.
        internal void SampleDebris(float age,float groundY){
            if(age<0||age>=1.34f){
                if(debris)debris.enabled=false;
                debrisFrame=-1;
                return;
            }
            if(!debris){
                debrisMap=new Texture2D(FieldW,FieldH,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
                debrisSprite=Sprite.Create(debrisMap,new Rect(0,0,FieldW,FieldH),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
                debris=new GameObject("Guimun pressure and debris").AddComponent<SpriteRenderer>();
                debris.transform.SetParent(transform,false);
                debris.sprite=debrisSprite;
                debris.sortingLayerID=GetComponent<SpriteRenderer>().sortingLayerID;
                debris.sortingOrder=-1;
                field=new Color32[FieldW*FieldH];
            }
            int frame=FloorToInt(age*30);
            if(frame==debrisFrame)return;
            debrisFrame=frame;
            debris.enabled=true;
            System.Array.Clear(field,0,field.Length);
            int floor=RoundToInt((groundY-transform.position.y)*32);
            float t=frame/30f;
            Pressure(t,floor);
            Dust(t-.20f,floor);
            Fragments(t,floor);
            debrisMap.SetPixels32(field);
            debrisMap.Apply(false);
        }

        void Chip(int x,int y,Color32 color){
            x+=FieldW/2;y+=FieldH/2;
            if(x>=0&&x<FieldW&&y>=0&&y<FieldH)field[y*FieldW+x]=color;
        }

        void Pressure(float age,int floor){
            if(age>=.48f)return;
            float q=age/.48f;
            float radius=16+134*q*(2-q);
            for(int i=0;i<960;i++){
                float a=i*PI/480;
                float weight=Sin(7*a+q)+.54f*Sin(16*a)+.26f*Cos(39*a);
                if(weight<-.52f+q)continue;
                float r=radius+weight*2;
                int x=RoundToInt(9+Cos(a)*r),y=RoundToInt(Sin(a)*r*.79f);
                if(y<floor||y>100)continue;
                byte alpha=(byte)(Clamp01(.66f+weight*.4f)*(1-q)*185*Clamp01((100-y)/18f));
                Chip(x,y,new Color32(255,188,116,alpha));
                if(weight>.42f)Chip(x,y-(y<0?-1:1),new Color32(247,82,49,(byte)(alpha/2)));
            }
        }

        void Dust(float age,int floor){
            for(int i=0;i<38;i++){
                int side=i%2==0?-1:1;
                float q=(age-.014f*(i%13))/(.63f+.034f*(i%11));
                if(q<=0||q>=1)continue;
                int x=RoundToInt(7+side*(5+i*17%30+(55+i*29%62)*q*(2-q)));
                int y=floor+i%4-2+RoundToInt((3+i*13%10)*q);
                int h=1+RoundToInt((2+i%5)*Sin(PI*q));
                int w=h+2+i%4;
                byte alpha=(byte)(165*(1-q));
                for(int dy=-h;dy<=h;dy++)for(int dx=-w;dx<=w;dx++){
                    if(y+dy<floor-3||dx*dx*h*h+dy*dy*w*w>w*w*h*h)continue;
                    var c=dy>=h-1&&dx*side<2?new Color32(238,169,115,alpha):
                        dy>0?new Color32(165,109,94,alpha):new Color32(92,67,76,alpha);
                    Chip(x+dx,y+dy,c);
                }
                Chip(x+side*6,y+h+3+i%6,new Color32(241,171,107,alpha));
            }
        }

        void Fragments(float age,int floor){
            // Translucent seal facets: broad faces turn edge-on before the embers fall.
            for(int i=0;i<19;i++){
                float t=age-.009f*(i%6);
                if(t<0||t>.62f)continue;
                float a=i*2.4f;
                float distance=8+i*11%24+(110+i*31%95)*t;
                int x=RoundToInt(-14+Cos(a)*distance);
                int y=RoundToInt(7+Sin(a)*distance*.72f-135*t*t);
                if(y<floor+4)continue;
                float spin=a+t*(i%2==0?9:-7);
                float u=Cos(spin),v=Sin(spin),fade=1-t/.62f;
                int len=RoundToInt((11+i%7)*fade);
                for(int j=0;j<len;j++){
                    int w=RoundToInt((len-j)*.55f*Abs(Cos(spin*1.31f)));
                    for(int k=0;k<=w;k++){
                        int sx=x+RoundToInt(u*j-v*k),sy=y+RoundToInt(v*j+u*k);
                        Chip(sx,sy,k==0?new Color32(255,231,169,(byte)(242*fade)):
                            k==w?new Color32(249,128,47,(byte)(214*fade)):
                            new Color32(241,146,76,(byte)(114*fade)));
                    }
                }
            }
            for(int i=0;i<62;i++){
                float t=age-.016f*(i%7)-(i%3==0?.19f:0);
                if(t<0)continue;
                int side=(i&1)==0?-1:1;
                int origin=31-(i*23)%58;
                float speed=92+i*31%132,up=i*47%135-25;
                float land=(up+Sqrt(up*up+960*(origin-floor)))/480;
                float bounce=Max(0,t-land);
                if(bounce>.25f)continue;
                int x=-18+i*19%40+side*RoundToInt(3+speed*(1-Exp(-1.7f*t))/1.7f);
                int y=bounce>0?floor+RoundToInt(220*bounce*(.25f-bounce)):
                    origin+RoundToInt(up*t-240*t*t);
                float angle=i*2.4f+side*t*(6+i%9);
                bool shard=i%3!=0;
                int size=Max(1,RoundToInt((shard?6+i%5:2+i%3)*(1-.5f*t)*(1-4*bounce)));
                for(int j=0;j<size;j++){
                    int u=x+RoundToInt(Cos(angle)*j),v=y+RoundToInt(Sin(angle)*j);
                    if(v<floor-2)continue;
                    if(shard&&j>0&&j<size-1){
                        int nx=Abs(Sin(angle))>.7f?side:0,ny=nx==0?1:0;
                        Chip(u+nx,v+ny,new Color32(239,136,61,220));
                        if(j<size/2+1)Chip(u+2*nx,v+2*ny,new Color32(122,40,54,185));
                    }
                    Chip(u,v,t<.22f&&shard?ivory:t<.47f?gold:bounce>0?new Color32(152,68,49,255):ember);
                }
            }
        }

        // FestivalGates.cs의 동기화된 개방률과 지면 아래 픽셀 가림
        internal void ShowMarket(float age, int ground, float progress)
        {
            PrepareSurface();
            pulse = progress < 1 ? PulseSeconds : IsOpen ? pulse + Max(0, age - time) : 0;
            opening = proximity = progress;
            time = age;
            Paint(false, true);
            System.Array.Clear(pixels, 0, (Half + ground) * Size);
            output.SetPixels32(pixels);
            output.Apply(false, false);
        }


        // 본부에서는 배경에 그려진 문틀을 사용하고 야시장에서는 청동 테두리를 함께 표시
        void Paint(bool upload=true, bool freestanding=false){
            System.Array.Clear(pixels,0,pixels.Length);
            float t=time,calm=1-proximity;
            float charge=SmoothStep(0,1,opening/.2f);
            int gap=RoundToInt(53*SmoothStep(0,1,(opening-.2f)/.8f));
            for(int y=-74;y<=74;y++){
                float ripple=Sin(y*.27f+t*3)*1.35f+Sin(y*.086f-t*2.4f)*2;
                for(int x=-74;x<=74;x++){
                    float r=Sqrt(x*x+y*y);
                    if(r>74)continue;
                    if(r<56){
                        int uDoor=Abs(x)-gap;
                        if(r<53 && uDoor>=0){
                            Dot(x,y,Door(uDoor,y,charge));
                            continue;
                        }
                        float rim=Clamp01((r-38)/18);
                        float flow=Sin(.40f*r-t*4+y*.08f);
                        int u=RoundToInt(64+x+ripple*(.12f+calm*.74f)+rim*flow*3);
                        int v=RoundToInt(64+y+rim*Cos(.24f*x+t*3)*2+calm*Sin(.1f*x+t));
                        var c=source[v*128+u];
                        c=Color32.Lerp(c,mist,calm*(.21f+.07f*flow));
                        c=Color32.Lerp(c,ember,rim*rim*.79f);
                        if(gap<53 && uDoor<0 && uDoor>=-5)
                            c=Color32.Lerp(c,gold,(6+uDoor)*.14f);
                        if(r>52+flow)c=Color32.Lerp(c,r>54?ivory:gold,.84f);
                        Dot(x,y,c);
                    }else if(r>63){
                        float glow=Clamp01((74-r)/11);
                        Dot(x,y,new Color32(255,68,37,(byte)(glow*glow*(74+25*Sin(3*t)+proximity*46))));
                    }else if(freestanding){
                        // 어두운 철제 띠와 사방의 금색 고정쇠
                        bool clasp=Min(Abs(x),Abs(y))<5 || Abs(Abs(x)-Abs(y))<4;
                        var metal=clasp?gold:r<57 || r>61?new Color32(183,104,46,255):
                            new Color32(45,24,38,255);
                        Dot(x,y,metal);
                    }
                }
            }
            // Thin counter-rotating bands leave the four bronze clasps exposed.
            for(int i=0;i<6;i++){
                float a=i*PI/3+t*(i%2==0?.65f:-.45f);
                for(int n=0;n<52;n++){
                    float angle=a+n*.014f;
                    float r=(i%2==0?50:67)+1.5f*Sin(angle*4-t*2);
                    var c=n>43?ivory:n>24?gold:ember;
                    c.a=(byte)(50+4*n);
                    Dot(RoundToInt(Cos(angle)*r),RoundToInt(Sin(angle)*r),c);
                }
            }
            for(int i=0;i<48;i++){
                float q=Repeat(i*.618034f+t*(.21f+.04f*(i%5)),1);
                float a=i*2.4f+q*1.8f;
                float r=84-q*37;
                int x=RoundToInt(r*Cos(a)),y=RoundToInt(r*Sin(a));
                var c=i%3==0?ivory:gold;c.a=(byte)(255*Sin(PI*q));
                Dot(x,y,c);
                if(i%4==0){Dot(x,y+1,c);Dot(x,y-1,c);Dot(x+1,y,c);Dot(x-1,y,c);}
            }
            if(pulse<PulseSeconds){
                float q=pulse/PulseSeconds,r=52+39*(2*q-q*q);
                var c=ivory;c.a=(byte)(255*(1-q));
                for(int i=0;i<720;i++)Dot(RoundToInt(r*Cos(i*PI/360)),RoundToInt(r*Sin(i*PI/360)),c);
            }
            if(!upload)return;
            output.SetPixels32(pixels);output.Apply(false,false);
        }
    }
}
