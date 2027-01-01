using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public abstract partial class PixelStorySequence
    {
        protected Color32[] lettering;
        protected virtual bool Shout(int id)=>false;
        protected virtual bool Nervous(int id)=>false;
        protected virtual Color32 SpeakerColor(int speaker)=>Paper;
        (float start,float end,int id,int x)[] dialogue;
        int[] widths;
        int[,] revealed;
        protected readonly System.Collections.Generic.List<float> keyTimes=new System.Collections.Generic.List<float>();
        // The top 16 rows of each 56-row block contain Galmuri glyphs at 1:1.
        const int AtlasWidth=768;
        int Row(int id,int y)=>lettering.Length-(id*56+y+1)*AtlasWidth;
        static readonly Color32 Plum=new Color32(39,22,41,255);
        protected void Bubble(int id,int x,int y,float t)
        {
            var cue=dialogue[id];
            float age=t-cue.start;
            int count=revealed[id,Clamp(R(t*24)-CeilToInt(cue.start*24),0,63)];
            PaintSpeech(frame,lettering,id,x,y,age,cue.end-t,widths[id],count,
                SpeakerColor(cue.x),Shout(id),Nervous(id)||(id==7 && age>.2f));
        }

        // Story frames and live gameplay use the same native-resolution lettering and trim.
        internal static void PaintSpeech(Color32[] pixels,Color32[] lettering,int id,int x,int y,
            float age,float remaining,int width,int count,Color32 accent,bool shout,bool nervous)
        {
            int height=pixels.Length/W;
            int Row(int slot,int line)=>lettering.Length-(slot*56+line+1)*AtlasWidth;
            void Dot(int u,int v,Color32 c){
                if((uint)u<W && (uint)v<height)pixels[(height-1-v)*W+u]=c;
            }
            void Box(int u,int v,int length,int rows,Color32 c){
                for(int j=0;j<rows;j++)for(int i=0;i<length;i++)Dot(u+i,v+j,c);
            }
            void Plate(int x,int y,int w,int h,int cut,Color32 color)
            {
                for(int j=0;j<h;j++){
                    int d=Max(0,cut-Min(j,h-1-j));
                    Box(x+d,y+j,w-2*d,1,color);
                }
            }
            void Diamond(int x,int y,int r,Color32 color)
            {
                for(int i=-r;i<=r;i++)Box(x-r+Abs(i),y+i,2*(r-Abs(i))+1,1,color);
            }
            float enter=1-Ease(age,0,.135f);
            int dy=R(4*enter+3*Ease(-remaining,-.09f,0));
            if(shout)dy-=R(5*Pulse(age,0,.26f,.105f));
            if(nervous)x+=R(.9f*Sin(age*32));
            y=Max(48,y+dy);
            if(id==0)accent=Gold;
            int half=width/2+20+R((shout?5:-3)*enter);
            int cx=Clamp(x,half+4,W-half-4),left=cx-half,w=2*half+1,top=y-30;
            Plate(left-2,top-4,w+4,40,6,Ink);
            Plate(left,top-3,w,36,5,Color32.Lerp(Plum,accent,.65f));
            Plate(left+1,top-2,w-2,34,4,Plum);
            for(int side=-1;side<=1;side+=2){
                int u=cx+side*(half-7);
                Box(u,top+3,1,24,Color32.Lerp(Plum,accent,.38f));
                Diamond(u,y-15,5,Plum);Diamond(u,y-15,3,accent);Diamond(u,y-15,1,Plum);
                Box(u-3,top+1,7,1,accent);Box(u-3,y-1,7,1,accent);
                if(shout && age<.27f){
                    int edge=cx+side*(half+6+R(12*age));
                    for(int k=0;k<5;k++)Box(edge+side*k,top+6-k,2,2,accent);
                    Box(edge-2,top+12,6,1,accent);
                }
            }
            if(id!=0){
                int tab=width<52?cx:left+36;
                Plate(tab-25,top-16,50,17,3,Ink);
                Plate(tab-24,top-15,48,15,2,accent);
                int n=lettering[Row(id,20)].a;
                for(int j=0;j<12;j++)for(int i=0;i<n;i++)
                    if(lettering[Row(id,j)+384+i].a!=0)Dot(tab-n/2+i,top-13+j,Ink);
                Diamond(x,y+3,5,Ink);Diamond(x,y+3,3,accent);
            }
            for(int j=0;j<16;j++){
                int row=Row(id,j);
                for(int i=0;i<count;i++){
                    Color32 p=lettering[row+i];
                    if(p.a!=0)Dot(cx-width/2+i,y-23+j,p.r==0?accent:Paper);
                }
            }
        }
        protected static readonly Color32 SoulTint=new Color32(218,183,227,255);
        // Keep glyph timing independent of the audio tracks.
        protected void PrepareLettering((float start,float end,int id,int x)[] entries)
        {
            dialogue=entries;
            widths=new int[entries.Length];
            revealed=new int[entries.Length,64];
            keyTimes.Clear();
            foreach(var cue in entries)
                ScheduleSpeech(lettering,cue,Shout(cue.id),TypingRate(cue.x),ReadingHold,widths,revealed,keyTimes);
        }

        internal static void ScheduleSpeech(Color32[] atlas,(float start,float end,int id,int x) cue,
            bool shout,float rate,Func<int,int,int> holdFrames,int[] widths,int[,] revealed,
            System.Collections.Generic.List<float> keyTimes)
        {
            int id=cue.id,adv=atlas.Length-(id*56+19)*AtlasWidth,pause=adv-AtlasWidth;
            int length=0,units=0;
            widths[id]=0;
            while(length<64 && atlas[adv+length].a!=0){
                units+=atlas[pause+length].a;
                widths[id]+=atlas[adv+length].a;
                length++;
            }
            if(length==0)throw new InvalidOperationException("Rebuild the story lettering atlas.");
            int frames=FloorToInt((cue.end-cue.start)*24);
            // Reserve a readable hold after the last glyph, even for quick replies.
            int hold=holdFrames(id,length);
            float speed=Min(shout ? .93f:rate,Max(1,frames-1-hold)/(float)units);
            int weight=0,visible=0,lastKey=-3;
            for(int i=0;i<length;i++){
                int kind=atlas[pause+i].a;
                int at=id==0?0:1+R(weight*speed);
                visible+=atlas[adv+i].a;
                for(int f=at;f<64;f++)revealed[id,f]=visible;
                if(id!=0 && kind==2 && at-lastKey>=3){
                    keyTimes.Add((CeilToInt(cue.start*24)+at)/24f);
                    lastKey=at;
                }
                weight+=kind;
            }
        }

        protected virtual int ReadingHold(int id,int length)=>DefaultHold(id,length);
        internal static int DefaultHold(int id,int length)=>Clamp(18+length/2,20,34);
        protected virtual float TypingRate(int speaker)=>1.02f;
    }
}
