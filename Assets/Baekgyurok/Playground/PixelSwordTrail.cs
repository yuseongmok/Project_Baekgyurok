using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    sealed class PixelSwordTrail : PixelTrailLayer
    {
        internal static readonly Color32[] steel={
            new(15,14,22,255),new(51,54,65,255),new(105,116,132,255),
            new(194,198,205,255),new(227,235,242,255),new(255,255,255,255),
            new(174,35,54,255),new(246,71,68,255)
        };
        // Cubic segments through the projected blade tips of SwordCuts.FollowCut.
        static readonly Vector2[][] paths={
            new Vector2[]{new(-3,74),new(26,78),new(58,68),new(57,49),new(60,32),new(44,20),new(22,12),new(0,4),new(-29,4),new(-44,7)},
            new Vector2[]{new(-40,2),new(-4,10),new(42,1),new(57,10),new(72,27),new(50,74),new(25,84),new(5,92),new(-21,95),new(-30,80)},
            new Vector2[]{new(-42,48),new(-10,88),new(26,86),new(41,71),new(60,52),new(73,29),new(61,4),new(61,4),new(62,4),new(63,4)},
            new Vector2[]{new(-42,60),new(-8,78),new(54,60),new(58,44),new(62,28),new(49,20),new(26,13),new(3,6),new(-35,9),new(-52,15)}
        };
        float timer,drawStart,drawY;
        int last=-1,tick;
        public PixelSwordTrail(Transform root,string name):base(root,name+" steel",name+" filings",200){}
        public void Clear(){
            if(last<0 && !layer.enabled && sparks.particleCount==0)return;
            sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            layer.enabled=false;
            last=-1;
            timer=0;
        }
        void Put(int x,int y,int ink){
            if(x>=-Origin && x<W-Origin && y>=0 && y<H-Base)
                pixels[(Base+y)*W+x+Origin]=steel[ink];
        }
        void Scatter(int x,int y,int vx,int vy,int count){
            if(!sparks.isPlaying)sparks.Play();
            int dir=layer.flipX?-1:1;
            for(int j=0;j<count;j++){
                int n=(j*19+tick*7)%53;
                sparks.Emit(new ParticleSystem.EmitParams{
                    position=layer.transform.position+new Vector3((x+n%7-3)*dir/32f,(y+n%5)/32f,0),
                    velocity=new Vector3(dir*(vx+(n%13-6)*.3f),vy+(n%9-4)*.33f,0),
                    startColor=steel[j%6==1?7:3+j%3],startSize=(1+j%2)/32f,startLifetime=.09f+.0025f*n
                },1);
            }
        }
        public void Render(SpriteRenderer actor,HwandoTraining.Combat c,bool draw,bool enabled,float dt){
            if(!enabled){Clear();return;}
            int k=draw?c.frame:c.frame%8;
            if(!c.hwando || c.move<0 || c.frame>=32 || (draw?k<2 || k>9:k<3 || k>6)){
                layer.enabled=false;
                last=-1;
                if(sparks.isPlaying && sparks.particleCount==0)sparks.Stop();
                return;
            }
            layer.sortingOrder=actor.sortingOrder-1;
            layer.flipX=actor.flipX;
            int id=c.move*16+k;
            bool first=last!=id;
            int dir=actor.flipX?-1:1;
            Vector3 pos=actor.transform.position;
            if(draw && (last<64 || id<last)){
                drawStart=pos.x-dir*HwandoTraining.DrawOffset(c.clock)/32f;
                drawY=pos.y;
            }
            if(draw && k>=6)pos.y=drawY;
            layer.transform.position=pos;
            timer+=dt;
            if(!first && timer<Step)return;
            timer%=Step;
            last=id;
            tick=(tick+1)%4096;
            System.Array.Clear(pixels,0,pixels.Length);
            if(draw)DrawCut(k,c.clock,Clamp(RoundToInt((pos.x-drawStart)*32*dir),0,144),first);
            else Slash(c.move,k,c.clock/c.Length,first);
            layer.enabled=true;
            texture.SetPixels32(pixels);
            texture.Apply(false,false);
        }

        void Slash(int move,int k,float phase,bool first){
            var path=paths[move];
            bool heavy=move==2,up=move==1;
            int head=Min(k-3,heavy?1:2);
            float decay=InverseLerp(heavy?.42f:.44f,heavy?.88f:.75f,phase);
            float span=heavy?1.92f:1.86f;
            float tail=Max(0,head+1-span+decay*(span-.08f));
            for(int segment=0;segment<=head;segment++){
                int i=segment*3;
                Vector2 a=path[i],b=path[i+1],c=path[i+2],d=path[i+3];
                for(int n=0;n<=240;n++){
                    float t=n/240f,u=1-t;
                    if(segment+t<tail)continue;
                    float f=(segment+t-tail)/(head+1-tail);
                    var p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
                    var tangent=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized;
                    var inside=new Vector2(tangent.y,-tangent.x)*(up?-1:1);
                    float w=effectSize*(heavy?14:10)*(1-decay*.84f)*Pow(Max(0,Sin(PI*f)),.75f)*(.55f+.84f*f);
                    void Line(float offset,int ink){
                        var q=p+inside*offset;
                        Put(RoundToInt(q.x),RoundToInt(q.y),ink);
                    }
                    float tear=Sin(f*17+tick*.83f);
                    if(decay>.63f && tear<-.75f)continue;
                    for(float v=0;v<w;v+=.42f){
                        float q=v/w;
                        if(q>.64f && tear<-.22f && q<.82f)continue;
                        Line(v,q<.13f?3:q<.38f?5:q<.56f?4:q<.75f?2:q<.9f?1:0);
                    }
                    if(w>3 && f>.21f && f<.64f)Line(w+1,6);
                    if(w>4 && f>.42f && f<.88f)Line(-2-1.4f*tear,3);
                    if(w>6 && f>.69f && f<.82f)Line(w+2,7);
                }
            }
            var tip=path[3*(head+1)];
            int x=RoundToInt(tip.x),y=RoundToInt(tip.y);
            if(k<=5)Glow(x,y,heavy?21:14,steel[3],first?104:52);
            if(first && k<=5)Scatter(x,y,up?-2:heavy?1:-3,up?3:heavy?2:1,heavy?12:6);
        }

        void DrawCut(int k,float time,int travel,bool first){
            if(k==2){
                for(int j=-8;j<=8;j++){
                    Put(1+j,25,Abs(j)<4?5:3);
                    Put(1+j/4,25+j,Abs(j)<3?5:2);
                }
                Glow(1,25,12,steel[4],138);
                return;
            }
            float fade=InverseLerp(.274f,.465f,time);
            int start=-travel-18+RoundToInt(98*fade);
            int end=k==3?16:64-RoundToInt(52*fade);
            for(int x=start;x<=end;x++){
                float t=(x-start)/(float)(end-start);
                int y=RoundToInt(20+9*t+16*Pow(Max(0,x/64f),2));
                float pulse=Sin(PI*t);
                int width=RoundToInt(effectSize*(k==3?3:6)*pulse*(1-fade));
                if(fade>.18f && Sin(x*.21f+tick*.3f)<fade*1.8f-1)continue;
                for(int j=-width;j<=width;j++)
                    Put(x,y+j,j==0?5:j==1?4:j<0?0:j==width?1:2);
                if(t>.14f && t<.76f)Put(x,y-width-1,fade>.5f?6:7);
                if(pulse>.5f && fade<.66f){
                    Put(x,y+width+3,3);
                    if(t<.6f)Put(x,y-width-5,1);
                }
                if(k<=6 && x>0)Put(x,21+x/7,4);
            }
            if(k<7){
                Glow(end-10,31,21,steel[3],96);
                Scatter(end-11,30,-4,1,first?10:4);
                Scatter(-Min(travel,80),21,-2,1,3);
            }
        }
    }
}
