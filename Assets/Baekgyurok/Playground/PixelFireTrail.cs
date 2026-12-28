using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // Presentation only. No simulation or network state is advanced here.
    sealed class PixelFireTrail : PixelTrailLayer
    {
        readonly System.Action<int,int,int> paint;
        struct Puff { public int x,y,age,life,size,seed; }
        readonly Puff[] trail=new Puff[64];
        int cursor,tick,dir,ox,oy,lastX,lastY,lastFrame;
        float elapsed;
        bool emitting,hasTrail;

        // Native-pixel spearhead offsets from the feet, keys 3..5 per thrust.
        static readonly Vector2Int[] tips={
            new(53,27),new(75,27),new(64,27),new(53,30),new(77,40),new(64,36),
            new(55,25),new(84,20),new(70,20),new(53,26),new(77,21),new(65,22)
        };
        static readonly Vector2Int[] rushTips={
            new(42,39),new(35,26),new(31,26),new(60,22),new(84,22),new(84,21),
            new(84,21),new(84,22),new(70,22),new(70,20),new(50,30),new(42,39),
            new(43,28),new(37,27),new(34,28),new(60,26),new(81,26),new(81,25),
            new(81,25),new(81,26),new(68,26),new(65,22),new(47,29),new(43,30)
        };

        public PixelFireTrail(Transform root,string name):base(root,name+" fire",name+" embers",192){
            paint=Dot;
        }

        public void Clear(){
            if(!emitting && !hasTrail && !layer.enabled && sparks.particleCount==0)return;
            sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            layer.enabled=emitting=hasTrail=false;
            System.Array.Clear(trail,0,trail.Length);
            elapsed=0;
        }
        void Dot(int x,int y,int ink){
            if(x>=-Origin && x<W-Origin && y>=-Base && y<H-Base)
                pixels[(y+Base)*W+x+Origin]=fire[ink];
        }
        void Shed(int x,int y,int size,int life){
            trail[cursor]=new Puff{x=ox+x*dir,y=oy+y,life=life,size=size,seed=tick+cursor*13};
            cursor=(cursor+1)%trail.Length;
        }
        void Ember(int x,int y,int n){
            int s=(tick*37+n*73)%101;
            sparks.Emit(new ParticleSystem.EmitParams{
                position=new Vector3((ox+x*dir)/32f,(oy+y)/32f,0),
                velocity=new Vector3(-dir*(.4f+s*.023f),.8f+(s%17)*.16f,0),
                startColor=fire[2+s%3],startSize=(1+s%2)/32f,startLifetime=.14f+s*.002f
            },1);
        }

        public void Render(SpriteRenderer actor,HwandoTraining.Combat c,bool rush,bool enabled,float dt){
            if(!enabled){Clear();return;}
            int key=rush?c.frame%12:c.frame%8;
            bool active=c.spear && c.move>=0 && (rush?key>=1 && key<=8:key>=3 && key<=5);
            if(!active && !hasTrail && !emitting)return;
            int facing=actor.flipX?-1:1;
            int x=RoundToInt(actor.transform.position.x*32),y=RoundToInt(actor.transform.position.y*32);
            elapsed+=dt;
            bool start=active && (!emitting || facing!=dir);
            if(!start && active==emitting && elapsed<Step && (!active || c.frame==lastFrame))return;
            lastFrame=c.frame;
            if(active){
                if(!sparks.isPlaying)sparks.Play();
                layer.transform.position=actor.transform.position;
                layer.flipX=actor.flipX;
                layer.sortingOrder=actor.sortingOrder-1;
            }
            int steps=Clamp(FloorToInt(elapsed/Step),1,6);
            elapsed%=Step;
            tick=(tick+steps)%100000;
            if(active){
                ox=x;oy=y;dir=facing;
                if(start){lastX=x;lastY=y;}
            }
            emitting=active;
            System.Array.Clear(pixels,0,pixels.Length);
            hasTrail=false;
            for(int j=0;j<trail.Length;j++){
                ref var p=ref trail[j];
                if(p.life==0 || p.age>=p.life)continue;
                float fade=1-p.age/(float)p.life;
                int u=(p.x-ox)*dir,v=p.y-oy+p.age*(1+p.seed%3);
                int radius=CeilToInt(p.size*fade*effectSize);
                for(int h=0;h<radius*3;h++){
                    int center=u+RoundToInt(Sin(h*.4f+p.seed+tick*.6f)*h*.24f);
                    int w=RoundToInt(radius*(1-h/(radius*3f))*.73f);
                    for(int a=-w;a<=w;a++)
                        Dot(center+a,v+h,Clamp(RoundToInt(4*fade)-Abs(a)-h/5,0,4));
                }
                p.age+=steps;
                hasTrail=true;
            }
            if(active){
                var tip=rush?rushTips[c.frame]:tips[c.move*3+key-3];
                int tx=tip.x,ty=tip.y;
                bool drive=rush && key>=3 && key<=7;
                if(drive){
                    float power=Clamp01(Min((c.clock-.13f)*14,(.405f-c.clock)*12));
                    FlameDrill(paint,tick,power,tx+20,ty);
                    Glow(tx-8,ty,33,fire[2],key==3?164:98);
                    Glow(tx+12,ty,16,fire[3],132);
                    // Break the launch flare into short, swept-back streaks.
                    for(int j=0;j<9;j++){
                        int h=(j*13+tick*7)%39-19;
                        int head=tx-12-(tick*17+j*29)%89;
                        for(int d=0;d<14-j;d++)
                            Dot(head-d,ty+h+d/7,d<3?4:2);
                    }
                    int samples=Clamp(Abs(x-lastX)/5+1,1,12);
                    for(int j=0;j<samples;j++){
                        float t=j/(float)samples;
                        int seed=(tick*47+j*31+cursor*cursor*7)%127;
                        int height=(seed%11)+(c.frame>=12?7:0);
                        Shed((RoundToInt(Lerp(lastX,x,t))-x)*dir-9+seed%7-3,
                            RoundToInt(Lerp(lastY,y,t))-y+height,3+seed%7,5+seed%8);
                    }
                    for(int j=0;j<4;j++)
                        Tongue(paint,9,6+j*8,37+(tick*13+j*21)%47,5,7+(tick+j)%9,tick+j);
                }else{
                    int size=rush?key==2?7:4:key==4?c.move==2?10:7:key==3?4:2;
                    size=RoundToInt(size*effectSize);
                    Tongue(paint,tx+2,ty,size*5,size,4,tick);
                    for(int d=0;d<size;d++){
                        int half=(size-d)/3;
                        for(int v=-half;v<=half;v++)Dot(tx+d,ty+v,Abs(v)==half?3:5);
                    }
                    for(int sign=-1;sign<=1;sign+=2)
                        Tongue(paint,tx-3,ty+sign*3,size*4,size*.46f,sign*(size+tick%4)+3,tick+sign);
                }
                if(!drive){
                    bool peak=key==4 || rush && key==2;
                    Glow(tx,ty,peak?19:11,fire[2],peak?135:72);
                    if(peak)for(int sign=-1;sign<=1;sign+=2){
                        int length=RoundToInt((c.move==2?39:28)*effectSize);
                        for(int d=0;d<length;d++){
                            float t=d/(float)length;
                            int h=RoundToInt(sign*(4+7*Sin(t*PI))+t*Sin(tick)*3);
                            Dot(tx-d,ty+h,t<.55f?4:2);
                            if(t<.48f)Dot(tx-d,ty+h+sign,3);
                        }
                    }
                }
                Shed(tx-7,ty-3,drive?6:3,drive?7:5);
                for(int n=0;n<(drive?7:3);n++)
                    Ember(tx-(n*23+tick*3)%(drive?114:24),ty+(n*11+tick*5)%19-8,n);
                lastX=x;lastY=y;
            }
            layer.enabled=active || hasTrail;
            if(!layer.enabled)return;
            texture.SetPixels32(pixels);
            texture.Apply(false,false);
        }

        internal static readonly Color32[] fire={
            new Color32(134,28,48,255),new Color32(214,46,37,255),
            new Color32(255,99,28,255),new Color32(255,174,44,255),
            new Color32(255,231,127,255),new Color32(255,249,238,255)
        };


        // Tapered tongues rise away from the shaft and break into flying embers.
        static void Tongue(System.Action<int,int,int> dot,int x,int y,int length,float width,int lift,int seed){
            for(int d=0;d<length;d++){
                float t=d/(float)length;
                float curve=lift*t*t+width*t*Sin(8*t+seed);
                float radius=width*Pow(1-t,.72f)*(.82f+.18f*Cos(t*15+seed))*Min(1,(d+1)*.32f);
                int cy=y+RoundToInt(curve);
                int r=RoundToInt(radius);
                for(int v=-r;v<=r;v++){
                    float heat=1-Abs(v)/(radius+1)-.73f*t+.09f*Sin(d*.41f+seed);
                    dot(x-d,cy+v,Clamp(RoundToInt(heat*5),0,5));
                }
            }
        }

        // The outer flame opens behind a single point. Two incandescent
        // bands travel around the cone, disappearing on its far side.
        void FlameDrill(System.Action<int,int,int> dot,int key,float power,int x,int y){
            float spin=key*1.13f;
            int length=RoundToInt(104*power*effectSize);
            for(int d=0;d<=length;d++){
                float t=d/(float)length;
                float r=.32f*d;
                float phase=.115f*d+spin;
                float split=SmoothStep(0,1,InverseLerp(.4f,1,t));
                float edge=r*(1+.08f*Sin(phase*1.7f)*split);
                for(int v=-CeilToInt(edge);v<=CeilToInt(edge);v++){
                    float q=v/Max(1,edge);
                    float depth=t+.12f*Sin(8*q+spin)+.07f*Sin(19*q-spin);
                    if(Abs(v)>edge || depth>.91f || (t>.55f && Abs(q)<.42f*split))continue;
                    float heat=1-Abs(q)*.77f-t*.47f+.13f*Sin(phase+q*5);
                    int ink=Clamp(RoundToInt(heat*5),0,5);
                    if(Abs(v)<1+d*.065f && t<.52f)ink=5;
                    dot(x-d,y+v,ink);
                }
                for(int sign=-1;sign<=1;sign+=2){
                    int rim=RoundToInt(sign*r);
                    if(t<.69f)dot(x-d,y+rim,t<.36f?4:2);
                    if(t>.22f && t<.74f)
                        dot(x-d,y+RoundToInt(sign*(r+Sin((t-.22f)*6)*4)),3);
                    if(sign*Cos(phase)<-.12f)continue;
                    float band=sign*Sin(phase)*r;
                    int w=RoundToInt((1+3*power)*Sin(t*PI));
                    for(int a=-w;a<=w;a++)
                        dot(x-d,y+RoundToInt(band)+a,Abs(a)==w?3:Abs(a)<=1?5:4);
                }
            }
            for(int n=0;n<8;n++){
                int d=RoundToInt(length*(.42f+.065f*n));
                int sign=n%2==0?1:-1;
                Tongue(dot,x-d,y+sign*RoundToInt(d*.27f),26+(n*13+key*9)%38,
                    3+power*2,sign*(5+(n*7+key*3)%11)+5,key+n);
            }
            for(int d=0;d<24;d++)dot(x-d,y,5);
        }


    }
}
