using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // Top-left world coordinates, bottom-up Color32 storage (Texture2D).
    // Evaluate shots from the presentation clock, never from the previous frame.
    public sealed class PixelCinema
    {
        readonly int width,height;
        readonly Color32[] crop;
        public int Left { get; private set; }
        public int Top { get; private set; }
        public int Scale { get; private set; }=1;

        public PixelCinema(int width,int height)
        {
            if(width<=0 || height<=0)throw new ArgumentOutOfRangeException();
            this.width=width;
            this.height=height;
            crop=new Color32[width*height];
        }

        public static float Pan(float t,float start,float end,float from,float to)
        {
            if(end<=start)return t<start?from:to;
            return Lerp(from,to,SmoothStep(0,1,InverseLerp(start,end,t)));
        }

        public static float Kick(float t,float impact,float amplitude,float duration=.21f)
        {
            float age=t-impact;
            return age<0 || age>=duration?0:amplitude*(1-age/duration)*Cos(age*75);
        }

        public void Focus(float x,float y,int scale)
        {
            if(scale<1)throw new ArgumentOutOfRangeException(nameof(scale));
            Scale=scale;
            int w=(width-1)/scale+1,h=(height-1)/scale+1;
            Left=Clamp(RoundToInt(x-w*.5f),0,width-w);
            Top=Clamp(RoundToInt(y-h*.5f),0,height-h);
        }

        public int ScreenX(int x)=>(x-Left)*Scale+Scale/2;
        public int ScreenY(int y)=>(y-Top)*Scale+Scale/2;

        // Draw world first, reframe in place, then draw native-resolution UI.
        public void Compose(Color32[] pixels)
        {
            if(Scale==1)return;
            int w=(width-1)/Scale+1,h=(height-1)/Scale+1;
            for(int y=0;y<h;y++)
                Array.Copy(pixels,(height-1-Top-y)*width+Left,crop,y*w,w);
            for(int y=0;y<h;y++){
                int row=(height-1-y*Scale)*width;
                for(int x=0;x<w;x++){
                    Color32 c=crop[y*w+x];
                    int end=Min(width,(x+1)*Scale);
                    for(int i=x*Scale;i<end;i++)pixels[row+i]=c;
                }
                for(int j=1;j<Scale && y*Scale+j<height;j++)
                    Array.Copy(pixels,row,pixels,row-j*width,width);
            }
        }
    }
}
