using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    sealed class PixelVenomTrail : PixelTrailLayer
    {
        internal static readonly Color32[] violet={
            new(30,14,49,255),new(68,28,108,255),new(115,53,185,255),
            new(174,86,246,255),new(220,158,255,255),new(246,222,255,255),new(255,249,238,255)
        };
        readonly SpriteRenderer[] wakes=new SpriteRenderer[5];
        readonly Sprite[] phases=new Sprite[12];
        readonly Texture2D sheet=new Texture2D(384,64,TextureFormat.RGBA32,false)
            {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        int last=-1,tick;
        float elapsed;

        public PixelVenomTrail(Transform root,string name,SpriteRenderer[] arrows):base(root,name+" venom",name+" motes",96){
            for(int i=0;i<wakes.Length;i++){
                var r=wakes[i]=new GameObject(name+" poison wake").AddComponent<SpriteRenderer>();
                r.transform.SetParent(arrows[i].transform,false);
                r.sortingOrder=4;
                r.enabled=false;
            }
            for(int i=0;i<12;i++){
                int offsetX=i%6*64,offsetY=i/6*32;
                sheet.SetPixels32(offsetX,offsetY,64,32,ArrowMist(i%6,i>=6));
            }
            sheet.Apply(false,false);
            for(int i=0;i<12;i++)phases[i]=Sprite.Create(sheet,new Rect(i%6*64,i/6*32,64,32),
                new Vector2(56/64f,.5f),32,0,SpriteMeshType.FullRect);
        }

        static Color32[] ArrowMist(int phase,bool volley){
            var p=new Color32[64*32];
            int length=volley?54:40;
            for(int d=-3;d<length;d++){
                float t=Max(0,d)/(float)length;
                float angle=d*.29f-phase*PI/3;
                for(int side=-1;side<=1;side+=2){
                    float h=side*(2+Sin(angle)*t*5)*(volley?1.6f:1);
                    int w=RoundToInt((volley?3:2)*(1-t));
                    if(t>.6f && Cos(angle*2+side)>.54f)continue;
                    for(int j=-w;j<=w;j++){
                        int y=16+RoundToInt(h)+j;
                        p[y*64+56-d]=violet[Clamp(5-Abs(j)-RoundToInt(t*4),1,5)];
                    }
                }
                if(d<7)p[16*64+56-d]=violet[6];
            }
            return p;
        }
        public void Clear(){
            layer.enabled=false;
            foreach(var r in wakes)r.enabled=false;
            if(sparks.isPlaying || sparks.particleCount>0)sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            last=-1;
            elapsed=0;
        }
        public new void Dispose(){
            foreach(var r in wakes)Object.Destroy(r.gameObject);
            foreach(var sp in phases)Object.Destroy(sp);
            Object.Destroy(sheet);
            base.Dispose();
        }
        void Puff(Vector3 at,int dir,int count){
            if(!sparks.isPlaying)sparks.Play();
            for(int n=0;n<count;n++){
                int seed=(n*29+tick*13)%43;
                sparks.Emit(new ParticleSystem.EmitParams{
                    position=at+new Vector3(0,(seed%7-3)/32f,0),
                    velocity=new Vector3(-dir*(seed%11)*.22f,.5f+(seed%15)*.15f,0),
                    startSize=(1+seed%3)/32f,startLifetime=.12f+.004f*seed,startColor=violet[2+seed%4]
                },1);
            }
        }
        public void Render(SpriteRenderer actor,HwandoTraining.Combat c,bool volley,bool enabled,float dt){
            if(!enabled){Clear();return;}
            int frame=c.bow && c.move>=0?c.frame:-1;
            bool changed=frame!=last;
            last=frame;
            elapsed+=dt;
            bool update=elapsed>=Step;
            if(update){elapsed%=Step;tick=(tick+1)%3600;}
            bool flying=false;
            for(int i=0;i<5;i++){
                var shot=HwandoTraining.BowShot(c,i);
                var r=wakes[i];
                r.enabled=shot.dir!=0;
                if(!r.enabled)continue;
                flying=true;
                r.flipX=shot.dir<0;
                r.sprite=phases[(tick+i*2)%6+(i>=2?6:0)];
                if(update)Puff(r.transform.position-r.transform.right*(shot.dir*.56f),shot.dir,i<2?1:3);
            }
            int k=volley?frame-8:frame%8;
            bool release=volley?k==4 || k==7 || k==10:k==4;
            layer.enabled=frame>=0 && k>=1 && k<=(volley?11:5);
            if(!layer.enabled){
                if(!flying && sparks.isPlaying && sparks.particleCount==0)sparks.Stop();
                return;
            }
            layer.transform.position=actor.transform.position;
            layer.flipX=actor.flipX;
            layer.sortingOrder=actor.sortingOrder-1;
            if(!update && !changed)return;
            System.Array.Clear(pixels,0,pixels.Length);
            int dir=actor.flipX?-1:1;
            int x=volley?18:20,y=volley?(k<8?28:31):c.move==3?27:32;
            int radius=volley?14:9;
            void Dot(int u,int v,int color)=>pixels[(Base+y+v)*W+Origin+x+u]=violet[color];
            if(release){
                for(int i=-radius;i<=radius;i++){
                    Dot(i,0,Abs(i)<6?6:4);
                    Dot(i/4,i,Abs(i)<4?6:3);
                    if(Abs(i)<5)Dot(i,1,5);
                }
                if(changed)Puff(actor.transform.position+new Vector3(x*dir/32f,y/32f),dir,volley?12:6);
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<=48;j++){
                    float t=j/48f;
                    float a=t*2.45f+tick*.38f;
                    float r=radius*(release?1.45f:.9f)*(1-.55f*t);
                    int u=side*RoundToInt(Cos(a)*r),v=side*RoundToInt(Sin(a)*r);
                    Dot(u,v,j<20?2:4);
                    if(j>25)Dot(u+1,v,5);
                }
            }
            Glow(x,y,radius+5,violet[3],release?180:106);
            texture.SetPixels32(pixels);texture.Apply(false,false);
        }
    }
}
