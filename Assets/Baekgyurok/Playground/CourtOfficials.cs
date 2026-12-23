using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // Native 64px cast cells, 56px standing height. Resolve the complete
    // silhouette before the court samples its rim lighting and camera crop.
    public sealed class CourtOfficials
    {
        const int Ink=0x100c19, Shade=0x191326, Silk=0x392941, Fold=0x503853,
            Skin=0xf6b67f, Palm=0xd37a60, Light=0xffd58e, Edge=0xbb96ac,
            Paper=0xe0c4cb, White=0xf2e2de, Wood=0x875044, Gold=0xd98a4a,
            Dark=0x3a081d, Red=0x76102a, Scarlet=0x961531, Wine=0x550d22;
        readonly Color32[] clerk=new Color32[4096],judge=new Color32[4096];
        Color32[] cell;
        public Color32 Sample(int id,int u,int v)=>(id==6?clerk:judge)[v*64+u];

        static int R(float x)=>RoundToInt(x);
        static float S(float t,float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
        static float Hold(float t,float a,float b,float fade)=>S(t,a,a+fade)*(1-S(t,b-fade,b));
        void Pixel(int x,int y,int rgb)
        {
            if((uint)x<64 && (uint)y<64)
                cell[y*64+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
        }
        void Line(int x,int y,int u,int v,int color)
        {
            int n=Max(1,Max(Abs(u-x),Abs(v-y)));
            for(int i=0;i<=n;i++)Pixel(x+R((u-x)*i/(float)n),y+R((v-y)*i/(float)n),color);
        }
        void Hand(int x,int y)
        {
            Line(x-1,y-2,x+1,y-2,Ink);
            for(int j=-1;j<=1;j++)Line(x-2,y+j,x+2,y+j,Ink);
            Line(x-1,y+2,x+1,y+2,Ink);
            Line(x-1,y-1,x+1,y-1,Light);
            Line(x-1,y,x+1,y,Skin);
            Line(x-1,y+1,x+1,y+1,Palm);
            Pixel(x+1,y,Wood);
        }

        static readonly (float impact,float release)[] orders={
            (4.68f,5.79f),(13.43f,14.93f),(30.65f,31.99f),
            (35.16f,36.03f),(38.02f,39.93f),(47.78f,50.08f)
        };
        void Pronounce(Color32[] atlas,float t)
        {
            cell=judge;
            float lift=0,stroke=0,settle=0;
            foreach(var order in orders){
                float d=t-order.impact;
                if(d<-.88f || t>=order.release+.4f)continue;
                float down=1-S(t,order.release,order.release+.4f);
                lift=S(d,-.88f,-.41f)*down;
                stroke=S(d,-.16f,.015f)*down;
                settle=Hold(d,0,.29f,.11f);
                break;
            }
            int lean=R(stroke);
            for(int y=0;y<64;y++){
                int dx=y<=25?lean:0;
                Array.Copy(atlas,(127-y)*384+128+dx,cell,y*64,64-dx);
                if(dx!=0)cell[y*64+63]=default;
            }
            // Cut out the original outstretched tablet and sleeve, keeping
            // the shoulder clasp and the hand resting across the belt.
            for(int y=16;y<=36;y++)Array.Clear(cell,y*64,y<25?13:24);
            int x=R(16-lift-5*stroke);
            int yGrip=R(39-16*lift+6*stroke+2*settle);
            float angle=Lerp(2.03f,.24f,S(lift,0,.86f))+.44f*stroke+.18f*settle;
            int tipX=Max(3,x-R(12*Sin(angle)));
            int tipY=yGrip-R(12*Cos(angle));
            // A heavy hanging cuff lags the wrist, then drops into place.
            for(int u=24;u>=x+2;u--){
                float p=(24-u)/(float)(24-x-2);
                int top=R(Lerp(26,yGrip-4,p)+Sin(p*PI)-3*(1-lift)*p);
                int bottom=R(Lerp(36,yGrip+6,p)+Sin(p*PI)*(3+settle));
                Line(u,top,u,bottom,Ink);
                Line(u,top+1,u,bottom-1,Dark);
                Line(u,top+2,u,bottom-3,Red);
                Pixel(u,top+2,Scarlet);
                if(u==x+4 || u==x+5)Line(u,top+1,u,bottom-2,u==x+4?Edge:Wine);
                if(u==x+7)Line(u,top+3,u,bottom-4,Dark);
                if(u%5==0)Line(u,bottom-4,u,bottom-2,Wine);
                if(u==x+2 || u==x+3)Line(u,top+1,u,bottom-1,u==x+2?Ink:Wine);
            }
            // Fill along the minor axis so diagonal tablets never develop holes.
            bool vertical=Abs(tipY-yGrip)>=Abs(tipX-x);
            for(int j=-2;j<=2;j++){
                int dx=vertical?j:0,dy=vertical?0:j;
                Line(x+dx,yGrip+dy,tipX+dx,tipY+dy,Abs(j)==2?Ink:j==1?Edge:j==0?White:Paper);
            }
            Hand(x,yGrip);
        }

        static readonly float[] turns={2.04f,8.21f,22.56f,40.8f,53.98f};
        static readonly (float start,float end)[] notes={
            (2.98f,4.36f),(6.31f,7.97f),(9.39f,11.55f),(14.09f,15.49f),
            (19.68f,21.37f),(24.43f,26.8f),(28.12f,29.84f),(38.48f,40.58f),
            (44.37f,46.53f),(48.26f,50.13f),(54.92f,56f)
        };
        void Record(Color32[] atlas,float t)
        {
            cell=clerk;
            float turn=0,writing=0,progress=0;
            float page=LatestTurn(t);
            if(page>=0 && t<page+.92f){
                turn=S(t,page+.09f,page+.79f);
                progress=1-turn;
            }
            foreach(var n in notes){
                if(t<n.start)break;
                if(t>=n.end){
                    if(n.end>page)progress=1;
                    continue;
                }
                writing=Hold(t,n.start,n.end,.18f);
                progress=S(t,n.start+.14f,n.end-.14f);
            }
            int nod=R(writing);
            for(int y=0;y<64;y++){
                Array.Copy(atlas,(127-y)*384,cell,y*64,64);
                if(y>=22 && y<=40)Array.Clear(cell,y*64,y<26?21:y<30?22:27);
            }
            // Downcast gaze and chin, with the hat crown and collar pinned.
            if(nod!=0)for(int y=26;y>=20;y--)
                Array.Copy(cell,(y-1)*64+23,cell,y*64+23,14);
            for(int y=30;y<=40;y++)Line(24,y,27,y,Shade);
            // Two stacks of folded leaves sit on the desktop, not on the coat.
            for(int y=35;y<=41;y++){
                int left=11-(y-35)/3;
                Line(left,y,33,y,Ink);
                if(y==41)continue;
                Line(left+1,y,32,y,y==40?Wood:y==39?Edge:Paper);
                Pixel(21,y,Wood);Pixel(22,y,Edge);
            }
            for(int i=0;i<4;i++)Line(24+i*2,36,24+i*2,37+i%2,Wood);
            int written=R(12*progress);
            for(int i=0;i<written;i++)Pixel(19-i/3*2,36+i%3,Shade);
            float arc=Sin(PI*turn);
            int edgeX=21-R(10*Cos(PI*turn)),edgeY=35-R(10*arc);
            if(turn>0 && turn<1){
                for(int j=0;j<=5;j++){
                    int y=edgeY+j;
                    Line(21,35+j,edgeX,y,j==0 || j==5?Wood:j==1?White:Paper);
                    Pixel(edgeX,y,Edge);
                }
            }
            int tipX=19-Min(3,written/3)*2,tipY=36+written%3;
            int wrist=R(Lerp(21,tipX+2,writing));
            int height=R(Lerp(31,tipY-5,writing));
            if(turn>0 && turn<1){
                wrist=R(Lerp(21,Max(16,edgeX+1),Hold(turn,0,.73f,.22f)));
                height=31-R(3*arc);
            }
            for(int x=wrist+1;x<=37;x++){
                float p=(x-wrist-1)/(float)(37-wrist);
                int y=R(Lerp(height,32,p)+Sin(p*PI)*2);
                Line(x,y-2,x,y+3,Ink);
                Line(x,y-1,x,y+2,Silk);
                Pixel(x,y-1,Fold);
                if(x==wrist+2)Line(x,y-1,x,y+2,Wood);
            }
            int px=wrist-2,py=height+5-R(3*(1-writing));
            int tail=wrist-4-R(6*arc);
            Line(px,py,wrist,height,Ink);
            Line(wrist,height,tail,height-10,Wood);
            Line(wrist-1,height,tail-1,height-10,Ink);
            Line(tail,height-9,tail-1,height-10,Gold);
            Pixel(px+1,py-2,Edge);
            Hand(wrist,height);
        }
        static float LatestTurn(float t){
            float last=-1;
            foreach(float start in turns)if(t>=start)last=start;
            return last;
        }
        public void Evaluate(Color32[] atlas,float t){
            Record(atlas,t);
            Pronounce(atlas,t);
        }
    }
}
