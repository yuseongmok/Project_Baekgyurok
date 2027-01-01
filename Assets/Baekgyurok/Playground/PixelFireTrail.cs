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

        internal static Vector2Int RushTip(int frame)=>rushTips[frame];

        public PixelFireTrail(Transform root,string name):base(root,name+" fire",name+" embers",192){
            paint=Dot;
        }

        // Only widen the outer coil toward the tail.
        const float RushFanWidth=1.5f;
        readonly MeshRenderer[] drill=new MeshRenderer[4];
        readonly MaterialPropertyBlock inkBlock=new MaterialPropertyBlock();
        Material jet;
        readonly SpriteRenderer[] wakes=new SpriteRenderer[6];
        readonly Sprite[] flames=new Sprite[72];
        Material smoke;
        void Wake(SpriteRenderer actor,HwandoTraining.Combat c,bool active){
            if(!active){foreach(var w in wakes)if(w)w.enabled=false;return;}
            if(!smoke){
                smoke=new Material(Resources.Load<Shader>("RushSmokeInk"));
                var sheet=Resources.Load<Texture2D>("RushSmoke");
                for(int n=0;n<72;n++)
                    flames[n]=Sprite.Create(sheet,new Rect(n%9*104,(7-n/9)*112,104,112),new Vector2(.5f,15f/112),32,0,SpriteMeshType.FullRect);
                for(int n=0;n<wakes.Length;n++){
                    var w=wakes[n]=new GameObject("Wake").AddComponent<SpriteRenderer>();
                    w.transform.SetParent(layer.transform.parent,false);w.sharedMaterial=smoke;
                }
            }
            float time=c.clock;
            int sign=actor.flipX?-1:1;
            var tip=RushTip(c.frame);
            for(int n=0;n<wakes.Length;n++){
                var w=wakes[n];
                bool core=n==0;
                float born=core?.105f:.158f+.036f*(n-1);
                float u=InverseLerp(born,born+(core?.30f:.25f),time);
                w.enabled=u>0 && u<1;
                if(!w.enabled)continue;
                float fade=SmoothStep(0,1,u*6)*(1-SmoothStep(0,1,InverseLerp(.45f,1,u)));
                float gap=Clamp01((time-.16f)/.2f);
                float start=Clamp01((born-.16f)/.2f);
                float dx=core?tip.x-3:9-HwandoTraining.FlameDistance*(gap*(2-gap)-start*(2-start))-u*14;
                float y=core?tip.y:16+n%2*9+u*u*26;
                w.gameObject.layer=actor.gameObject.layer;
                w.sortingLayerID=actor.sortingLayerID;
                w.sortingOrder=actor.sortingOrder-2;
                w.transform.SetPositionAndRotation(actor.transform.position+new Vector3(sign*Round(dx),Round(y),0)/32,Quaternion.Euler(0,0,sign*(core?90:102+28*u)));
                w.transform.localScale=new Vector3((core?.55f:.66f)*(.62f+.38f*fade),core?1.25f:1.4f-.95f*u,1);
                w.color=new Color(1,1,1,fade*layer.color.a*.56f);
                w.sprite=flames[(FloorToInt(time*49)+n*13)%72];
            }
        }
        void ShowDrill(SpriteRenderer actor,HwandoTraining.Combat c,bool active){
            if(!active){foreach(var part in drill)if(part)part.enabled=false;return;}
            if(!jet){
                jet=new Material(Resources.Load<Shader>("SealBrush")){mainTexture=Resources.Load<Texture2D>("SealJet")};
                var mesh=Resources.Load<Mesh>("SealHelix");
                for(int j=0;j<4;j++){
                    var node=new GameObject("Rush fire");
                    node.transform.SetParent(layer.transform.parent,false);
                    node.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var m=drill[j]=node.AddComponent<MeshRenderer>();
                    m.sharedMaterial=jet;
                    m.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    m.receiveShadows=false;
                }
            }
            var tip=RushTip(c.frame);
            int sign=actor.flipX?-1:1;
            float time=c.clock;
            float drive=SmoothStep(0,1,InverseLerp(.105f,.195f,time));
            float power=SmoothStep(0,1,InverseLerp(.115f,.20f,time))*(1-SmoothStep(0,1,InverseLerp(.32f,.44f,time)));
            for(int j=0;j<4;j++){
                var m=drill[j];
                bool rear=j%2==0,inner=j>=2;
                float radius=(inner?.097f:.28f)*power;
                float length=(inner?.65f:1.45f)*(.33f+.67f*drive);
                m.enabled=power>0;
                m.gameObject.layer=actor.gameObject.layer;
                m.sortingLayerID=actor.sortingLayerID;
                // Only the short spearhead coil crosses the actor layer.
                m.sortingOrder=actor.sortingOrder+(inner && !rear?1:rear?-3:-2);
                var pos=actor.transform.position+new Vector3(sign*(tip.x-12*drive),tip.y,0)/32;
                var spin=Quaternion.Euler(0,0,90*sign)*Quaternion.Euler(0,time*(inner?480:1048)+(inner?120:0),0);
                m.transform.SetPositionAndRotation(pos,spin);
                m.transform.localScale=new Vector3(radius,length,radius)/32;
                inkBlock.SetFloat("_Rush",inner?1f:RushFanWidth);
                inkBlock.SetFloat("_Grip",tip.x-12*drive);
                inkBlock.SetFloat("_TailFade",InverseLerp(.29f,.44f,time));
                inkBlock.SetFloat("_Side",rear?1:-1);
                inkBlock.SetFloat("_Frame",Floor(Repeat(time*42+j/2*14,36)));
                inkBlock.SetFloat("_Alpha",layer.color.a*power*(inner?.53f:(rear?.74f:1f)));
                m.SetPropertyBlock(inkBlock);
            }
        }

        public new void Dispose(){
            foreach(var w in wakes)if(w)Object.Destroy(w.gameObject);
            foreach(var part in drill)if(part)Object.Destroy(part.gameObject);
            foreach(var frame in flames)if(frame)Object.Destroy(frame);
            if(smoke)Object.Destroy(smoke);
            if(jet)Object.Destroy(jet);
            base.Dispose();
        }

        public void Clear(){
            foreach(var w in wakes)if(w)w.enabled=false;
            foreach(var part in drill)if(part)part.enabled=false;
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
            bool casting=rush && c.spear && c.move>=0;
            ShowDrill(actor,c,casting && c.clock<.44f);
            Wake(actor,c,casting);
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
                var tip=rush?RushTip(c.frame):tips[c.move*3+key-3];
                int tx=tip.x,ty=tip.y;
                bool drive=rush && key>=3 && key<=7;
                if(drive){
                    Glow(tx-8,ty,33,fire[2],key==3?164:98);
                    Glow(tx+12,ty,16,fire[3],132);
                    int samples=Clamp(Abs(x-lastX)/5+1,1,12);
                    for(int j=0;j<samples;j++){
                        float t=j/(float)samples;
                        int seed=(tick*47+j*31+cursor*cursor*7)%127;
                        int height=(seed%11)+(c.frame>=12?7:0);
                        Shed((RoundToInt(Lerp(lastX,x,t))-x)*dir-9+seed%7-3,
                            RoundToInt(Lerp(lastY,y,t))-y+height,3+seed%7,5+seed%8);
                    }
                }else if(!rush){
                    int size=key==4?c.move==2?10:7:key==3?4:2;
                    size=RoundToInt(size*effectSize);
                    Tongue(paint,tx+2,ty,size*5,size,4,tick);
                    for(int d=0;d<size;d++){
                        int half=(size-d)/3;
                        for(int v=-half;v<=half;v++)Dot(tx+d,ty+v,Abs(v)==half?3:5);
                    }
                    for(int sign=-1;sign<=1;sign+=2)
                        Tongue(paint,tx-3,ty+sign*3,size*4,size*.46f,sign*(size+tick%4)+3,tick+sign);
                }
                if(!rush){
                    bool peak=key==4;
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

    }
}
