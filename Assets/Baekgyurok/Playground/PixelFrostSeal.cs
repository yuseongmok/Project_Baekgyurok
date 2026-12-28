using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    sealed class PixelFrostSeal : PixelTrailLayer
    {
        internal static readonly Color32[] ice={
            new(28,45,106,255),new(49,88,200,255),new(71,159,255,255),
            new(134,213,255,255),new(209,243,255,255),new(255,249,238,255)
        };
        readonly SpriteRenderer[] papers;
        float elapsed;
        int tick,last=-1;
        public PixelFrostSeal(Transform root,string name,SpriteRenderer[] papers)
            :base(root,name+" frost",name+" snow",160){this.papers=papers;}

        public void Clear(){
            layer.enabled=false;
            if(sparks.isPlaying || sparks.particleCount>0)sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            last=-1;elapsed=0;
        }
        void Mote(Vector3 at,float x,float y,int size,int color){
            if(!sparks.isPlaying)sparks.Play();
            sparks.Emit(new ParticleSystem.EmitParams{
                position=at,velocity=new Vector3(x,y,0),startSize=size/32f,
                startLifetime=.12f+(tick%5)*.02f,startColor=ice[color]
            },1);
        }
        void Dot(int x,int y,int ink){
            if(x+Origin>=0 && x+Origin<W && y+Base>=0 && y+Base<H)
                pixels[x+Origin+(Base+y)*W]=ice[ink];
        }
        void Ring(int x,int y,int rx,int ry,float turn,float fill,int ink){
            int steps=Max(72,rx*7);
            for(int j=0;j<steps;j++){
                if(j*6%steps>fill*steps)continue;
                float a=turn+j*2*PI/steps;
                Dot(x+RoundToInt(rx*Cos(a)),y+RoundToInt(ry*Sin(a)),ink);
            }
        }
        void Rune(int x,int y,int size,int ink){
            for(int j=-size;j<=size;j++){
                Dot(x+j,y+size-Abs(j),ink);
                Dot(x+j,y-size+Abs(j),ink);
            }
            Dot(x,y,5);
        }
        public void Render(SpriteRenderer actor,HwandoTraining.Combat c,bool ward,bool enabled,float dt){
            if(!enabled){Clear();return;}
            elapsed+=dt;
            bool step=elapsed>=Step;
            if(step){elapsed%=Step;tick=(tick+1)%3600;}
            // Paper sprites remain readable without their world-space frost trails.
            if(step)for(int n=0;n<papers.Length;n++){
                var r=papers[n];
                if(!r.enabled)continue;
                int dir=r.flipX?-1:1;
                var v=n<3?c.volley:c.previousVolley;
                var shot=n%3==0?v.first:n%3==1?v.second:v.third;
                for(int j=0;j<6;j++){
                    float d=(6+j*2)/32f;
                    Mote(r.transform.position+new Vector3(-dir*d,-shot.slope*d+Sin(tick+j)*.045f,0),
                        -dir*.6f,.22f*(j-2),j<2?3:1,j<2?4:1+j%3);
                }
            }
            bool shield=c.shieldTime>0;
            int frame=c.charm && c.move>=0?c.frame:-1;
            bool change=last!=frame;
            last=frame;
            bool was=layer.enabled;
            layer.enabled=shield || frame>=0;
            if(!layer.enabled){
                if(sparks.isPlaying && sparks.particleCount==0)sparks.Stop();
                return;
            }
            layer.transform.position=actor.transform.position;
            layer.flipX=actor.flipX;
            layer.sortingOrder=actor.sortingOrder-1;
            if(!step && !change && was)return;
            System.Array.Clear(pixels,0,pixels.Length);
            float a=tick*.045f;
            if(shield){
                float fade=Clamp01(c.shieldTime*3);
                Ring(0,27,28,31,a,.77f*fade,2);
                Ring(0,27,30,33,-a,.32f*fade,3);
                for(int j=0;j<6;j++){
                    float angle=a+j*PI/3;
                    Rune(RoundToInt(Cos(angle)*28),27+RoundToInt(Sin(angle)*31),2,4);
                }
                Glow(0,24,35,ice[1],42);
            }
            int k=frame%8;
            if(ward && k>=4){
                float t=Clamp01((c.clock-.27f)/.41f);
                int radius=RoundToInt(31+65*(1-(1-t)*(1-t)));
                Ring(0,25,radius,radius/2,a,.96f-t*.91f,k==4?5:3);
                Ring(0,25,radius-4,radius/2-3,a+.05f,.8f-t*.8f,2);
                for(int j=0;j<12;j++){
                    float angle=j*PI/6;
                    int x=RoundToInt(radius*Cos(angle)),y=25+RoundToInt(radius*.5f*Sin(angle));
                    int h=RoundToInt((1-t)*(j%2==0?16:8));
                    if(h<=0)continue;
                    for(int n=-h;n<=h;n++){
                        int width=(h-Abs(n))/4;
                        for(int u=-width;u<=width;u++)Dot(x+u+n/4,y+n,u==0?5:u<0?2:4);
                    }
                    if(step && k<6)Mote(actor.transform.position+new Vector3(x/32f,y/32f),x*.02f,1+j%3,2,3+j%3);
                }
                Glow(0,27,50,ice[2],RoundToInt(175*(1-t)));
            }else if(k>=1 && k<=5){
                int x=ward?10: k<4?13:22;
                int y=ward?22+8*k:c.move==3 && k>=4?24:33;
                int r=ward?6+k*3:k==4?12:7;
                Ring(x,y,r,r,a*5,.65f,3);
                Rune(x,y,r-2,4);
                if(k==4)for(int j=-13;j<=13;j++)Dot(x+j,y,Abs(j)<7?5:2);
                Glow(x,y,r+7,ice[2],150);
            }
            texture.SetPixels32(pixels);texture.Apply(false,false);
        }

        // The first two samples carry the white contact. The open ring then sheds shards.
        public static Color32[] Burst(Color32[] p,int grade,int k){
            void Put(int x,int y,int ink){
                if(Abs(x)<48 && Abs(y)<48)p[48+x+(48+y)*96]=ice[ink];
            }
            float t=k/7f;
            int r=RoundToInt((grade==0?15:grade==1?34:40)*(.24f+1.52f*t-.76f*t*t));
            for(int j=0;j<240;j++){
                if(j%40>37-5*k)continue;
                float a=j*PI/120+k*.09f;
                for(int d=0;d<3-k/3;d++)
                    Put(RoundToInt((r-d)*Cos(a)),RoundToInt((r-d)*Sin(a)),d==0 && k<4?4:2);
            }
            for(int j=0;j<(grade==0?6:12);j++){
                float a=j*PI/(grade==0?3:6)+.22f;
                float x=Cos(a),y=Sin(a);
                int length=(8-k)*(grade==0?1:j%2==0?3:2);
                for(int n=0;n<length;n++){
                    int w=Min(n,length-n)/3;
                    float d=r+3-n;
                    for(int u=-w;u<=w;u++)
                        Put(RoundToInt(x*d-y*u),RoundToInt(y*d+x*u)-k*k/7,u==0 && k<4?5:u<0?1:3);
                }
            }
            if(k<2)for(int n=-r-6;n<=r+6;n++){
                Put(n,0,5);Put(0,n,5);
                if(Abs(n)<6)for(int j=Abs(n)-6;j<=6-Abs(n);j++)Put(n,j,5);
            }
            return p;
        }
    }
}
