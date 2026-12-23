using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class HeadquartersHall
    {
        [SerializeField] Texture2D windSheet;
        static readonly int[] Banners = {98,696,1074,1230,1380,1606,2190};
        // Left anchor, top, span and sag in hall pixels.
        static readonly RectInt[] Spans = {
            new(326,-3,118,89),new(444,-3,77,55),new(1440,-1,131,44),new(1982,0,172,80),
            new(810,-5,185,84),new(1317,-5,187,99)
        };
        static readonly Color32 Cord = new(49,31,45,255);
        readonly int[] lampShift = new int[Lamps.Length];
        readonly SpriteRenderer[] halos = new SpriteRenderer[Lamps.Length];
        readonly WindPanel[] flags = new WindPanel[Banners.Length], lanterns = new WindPanel[Lamps.Length], chains = new WindPanel[Spans.Length];
        Color32[] windPixels;
        int windWidth,windHeight;
        int windFrame=-1;

        // A small point-filtered canvas per fixture keeps every edge on the same grid as the actors.
        sealed class WindPanel {
            public readonly Texture2D texture;
            readonly Color32[] pixels;
            readonly int width,height;
            public WindPanel(HeadquartersHall hall,string label,int x,int w,int h,float depth){
                width=w;height=h;
                texture=new Texture2D(w,h,TextureFormat.RGBA32,false){
                    name=label,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                pixels=new Color32[w*h];
                var sprite=hall.Slice(texture,0,0,w,h,Vector2.zero);
                var r=hall.Place(label,sprite,x,h,-10);
                r.transform.localPosition+=Vector3.back*depth;
            }
            public void Clear()=>System.Array.Clear(pixels,0,pixels.Length);
            public void Dot(int x,int y,Color32 c){
                if(c.a!=0 && (uint)x<width && (uint)y<height)pixels[(height-1-y)*width+x]=c;
            }
            public void Upload(){texture.SetPixels32(pixels);texture.Apply(false,false);}
        }

        void BuildWind(){
            if(!windSheet)return;
            windPixels=windSheet.GetPixels32();
            windWidth=windSheet.width;windHeight=windSheet.height;
            for(int i=0;i<flags.Length;i++)
                flags[i]=new WindPanel(this,"Silk standard",Banners[i]-28,56,162,.04f);
            for(int i=0;i<chains.Length;i++){
                var span=Spans[i];
                chains[i]=new WindPanel(this,"Suspended chain",span.x-3,span.width+7,span.height+10,.01f);
            }
            var amber=Slice(windSheet,0,1,82,100,Vector2.one*.5f);
            var jade=Slice(windSheet,90,1,82,100,Vector2.one*.5f);
            for(int i=0;i<Lamps.Length;i++){
                int x=Lamps[i];
                halos[i]=Place("Lantern bloom",x==1748||x==1894?jade:amber,x,98+x%36,-10);
                lanterns[i]=new WindPanel(this,"Hanging lamp",x-20,40,162,.03f);
            }
            BuildAtmosphere();
            UpdateWind();
        }

        // Slow gusts travel left to right. Each material responds at a different delay.
        static float Breeze(float t,int x){
            float u=t-x*.0027f;
            return .64f*Sin(u*1.68f)+.26f*Sin(u*2.81f+.7f)+.1f*Sin(u*.73f);
        }
        Color32 SampleWind(int x,int y)=>windPixels[(windHeight-1-y)*windWidth+x];

        void WaveBanner(int index,float t){
            int x=Banners[index],top=x==696?54:70;
            var p=flags[index];
            p.Clear();
            for(int y=0;y<top;y++)p.Dot(28,y,Cord);
            for(int row=0;row<89;row++){
                float u=Max(0,row-5)/83f;
                float flutter=Sin(t*4.3f-u*5.2f-x*.013f);
                int dx=RoundToInt(u*(9*Breeze(t-.49f*u,x)+2.4f*flutter));
                for(int i=0;i<35;i++){
                    var c=SampleWind(i,row);
                    if(c.a==0)continue;
                    float fold=1+u*(.13f*flutter+.09f*Sin(i*.42f+t*3-u*4));
                    c.r=(byte)Min(255,c.r*fold);
                    c.g=(byte)Min(255,c.g*fold);
                    c.b=(byte)Min(255,c.b*fold);
                    p.Dot(11+i+dx,top+row,c);
                }
            }
            p.Upload();
        }

        void SwingLamp(int i,float t){
            int x=Lamps[i],y=98+x%36;
            int shift=RoundToInt(5.5f*Breeze(t-.26f,x)+1.45f*Sin(t*2.2f+x*.02f));
            lampShift[i]=shift;
            var p=lanterns[i];
            p.Clear();
            for(int h=0;h<y-16;h++){
                int dx=RoundToInt(shift*h/(float)(y-17));
                p.Dot(19+dx,h,Cord);p.Dot(20+dx,h,Cord);
            }
            int source=x==1748||x==1894?54:36;
            for(int row=0;row<41;row++){
                int tassel=row<33?0:RoundToInt((row-33)*.29f*Breeze(t-.53f,x));
                for(int j=0;j<17;j++)p.Dot(12+j+shift+tassel,y-17+row,SampleWind(source+j,row));
            }
            p.Upload();
            halos[i].transform.localPosition=new Vector3((x+shift-1152)/32f,(180-y)/32f,-.02f);
        }

        void SwayChain(int index,float t){
            var a=Spans[index];
            var p=chains[index];
            p.Clear();
            float swing=Breeze(t-.58f,a.x);
            int prev=0;
            for(int i=0;i<=a.width;i++){
                float u=i/(float)a.width,weight=4*u*(1-u);
                int y=a.y+RoundToInt(weight*(a.height+1.7f*swing+2.6f*(2*u-1)*Sin(t*1.8f-a.x*.01f)));
                if(i==0)prev=y;
                for(int h=Min(prev,y);h<=Max(prev,y);h++){
                    for(int k=-1;k<=1;k++){
                        p.Dot(i+3,h+k,new Color32(21,12,30,255));
                        p.Dot(i+2,h+k,new Color32(24,14,33,255));
                    }
                }
                if(i%4==0)p.Dot(i+2,y-1,new Color32(97,48,57,255));
                prev=y;
            }
            p.Upload();
        }

        void UpdateWind(){
            if(windPixels==null)return;
            int frame=FloorToInt(Time.time*16);
            if(frame==windFrame && !AtmosphereMoved())return;
            DrawWind(frame);
        }
        void DrawWind(int frame){
            DrawAtmosphere(frame);
            windFrame=frame;
            float t=frame/16f;
            for(int i=0;i<flags.Length;i++)WaveBanner(i,t);
            for(int i=0;i<chains.Length;i++)SwayChain(i,t);
            for(int i=0;i<lanterns.Length;i++)SwingLamp(i,t);
        }
        void DisposeWind(){
            if(windPixels==null)return;
            DisposeAtmosphere();
            foreach(var p in flags)Destroy(p.texture);
            foreach(var p in chains)Destroy(p.texture);
            foreach(var p in lanterns)Destroy(p.texture);
        }
    }
}

