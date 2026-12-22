using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // Spark IDs travel in the existing replicated hit, independently of later weapon swaps.
        const int GustHit=50,SmashHit=51,WaveHit=52,ThrustHit=53,PierceHit=54,RushHit=55;
        const int CrossHit=56,DrawHit=60,PoisonHit=61,VolleyHit=62,SealHit=63,BreakHit=64,WardHit=65,KnifeHit=66,BoltHit=67,FinisherHit=68;
        const int ImpactSize=96,ImpactFrames=8,Types=FinisherHit-GustHit+1;
        readonly Sprite[,] bursts=new Sprite[Types,ImpactFrames];
        readonly Texture2D burstSheet=new Texture2D(ImpactFrames*ImpactSize,Types*ImpactSize,TextureFormat.RGBA32,false)
            {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};

        void BuildBursts(){
            for(int type=0;type<Types;type++)for(int k=0;k<ImpactFrames;k++){
                var pixels=DrawBurst(type,k);
                burstSheet.SetPixels32(k*ImpactSize,type*ImpactSize,ImpactSize,ImpactSize,pixels);
            }
            burstSheet.Apply(false,false);
            for(int type=0;type<Types;type++)for(int k=0;k<ImpactFrames;k++)
                bursts[type,k]=Sprite.Create(burstSheet,new Rect(k*ImpactSize,type*ImpactSize,ImpactSize,ImpactSize),
                    new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
        }

        static Color32[] DrawBurst(int type,int k){
            var p=new Color32[ImpactSize*ImpactSize];
            if(type>=KnifeHit-GustHit)return PixelVoltTrail.Burst(p,type+GustHit-KnifeHit,k);
            if(type>=SealHit-GustHit)return PixelFrostSeal.Burst(p,type+GustHit-SealHit,k);
            if(type>=PoisonHit-GustHit)return DrawPoisonBurst(p,type==VolleyHit-GustHit,k);
            if(type>=CrossHit-GustHit)return DrawSteelBurst(p,type+GustHit-CrossHit,k);
            bool flame=type>=3;
            int grade=type%3;
            var ink=flame?PixelFireTrail.fire:PixelWindTrail.windInks;
            int white=ink.Length-1;
            float scale=.72f+grade*.19f;
            float age=k/8f;
            int floor=type==1?-10:type==2?-19:-16;
            void Put(int x,int y,Color32 color){
                if(y>=floor && y<48 && x>=-48 && x<48)p[(48+y)*96+48+x]=color;
            }
            // Separate hot core, broken pressure ring and directional fragments.
            if(k<3){
                float radius=(18+grade*6)*(1-age);
                for(int y=-30;y<=30;y++)for(int x=-30;x<=30;x++){
                    float f=1-Sqrt(x*x+y*y)/radius;
                    if(f<=0)continue;
                    Color32 c=ink[2];c.a=(byte)(145*f*f*(1-2*age));Put(x,y,c);
                }
            }
            if(!flame && k>=1 && k<=5){
                float radius=(9+k*5)*scale;
                for(int n=0;n<240;n++){
                    if((n*7+type*29)%240<k*24)continue;
                    float a=n*PI/120;
                    for(int w=0;w<(k<3?3:1);w++)
                        Put(RoundToInt(Cos(a)*(radius-w)),RoundToInt(Sin(a)*(radius-w)*(type==1?.67f:1)),
                            ink[w==1?4:k<4?3:2]);
                }
            }
            for(int n=0;n<12+grade*4;n++){
                float angle=n*2.4f+type*.7f;
                float speed=13+n*17%23;
                float d=(.12f+age)*speed*scale;
                float vx=flame?.58f+.72f*Cos(angle):Cos(angle);
                float vy=flame?.59f*Sin(angle):Sin(angle);
                int length=Max(1,RoundToInt((1-age)*(n%3+2)));
                for(int j=0;j<length;j++){
                    int x=RoundToInt((d-j)*vx);
                    int y=RoundToInt((d-j)*vy+(flame?age*age*16:age*9-age*age*15));
                    Put(x,y,ink[Clamp(white-j-k/2,1,white)]);
                    if(j==1 && k<5)Put(x,y+1,ink[2]);
                }
            }
            if(k<4){
                for(int n=0;n<8;n++){
                    float a=n*PI/4+(flame?0:type==1?.1f:.32f);
                    float length=(flame && n==0?40:flame && n==4?24:n%2==0?22:13)*scale;
                    float end=Min(46,length*(k==0?.77f:1+.08f*k));
                    for(float d=k<2?0:length*(k-1)*.38f;d<end;d+=.5f){
                        int w=RoundToInt((k==0?5:k==1?3:1)*scale*(1-d/end));
                        for(int v=-w;v<=w;v++){
                            int x=RoundToInt(d*Cos(a)-v*Sin(a)),y=RoundToInt(d*Sin(a)+v*Cos(a));
                            Put(x,y,ink[k>=2?white-k+1:Abs(v)==w && w>0?2:white]);
                        }
                    }
                }
            }
            return p;
        }

        static Color32[] DrawSteelBurst(Color32[] pixels,int move,int frame){
            var ink=PixelSwordTrail.steel;
            float angle=move switch {0=>-.63f,1=>.88f,2=>-1.23f,3=>-.91f,_=>.12f};
            Vector2 axis=new Vector2(Cos(angle),Sin(angle)),normal=new Vector2(-axis.y,axis.x);
            float power=move==4?1.3f:move==2?1.12f:.87f;
            void Mark(float u,float v,int index){
                Vector2 point=u*axis+v*normal;
                int x=RoundToInt(point.x),y=RoundToInt(point.y);
                if(x>=-47 && x<=47 && y>=(move==2?-19:-25) && y<=47)
                    pixels[(48+y)*96+x+48]=ink[index];
            }
            for(int side=-1;side<=1;side+=2){
                if(frame<4){
                    float length=power*(frame==0?23:34);
                    for(float d=frame<2?0:(frame-1)*length*.31f;d<length;d+=.4f){
                        float w=(1-d/length)*(frame==0?6:frame==1?4:1.6f);
                        for(float j=-w;j<=w;j+=.4f)
                            Mark(side*d,j,Abs(j)<w*.5f?5:j>0?3:0);
                        if(d>4 && d<length*.78f)Mark(side*d,-w-1,frame<2?7:6);
                        if(frame<2 && d<length*.38f)Mark(0,side*d,4);
                    }
                }
                for(int n=0;n<8;n++){
                    float a=n*2.39f+.3f;
                    float dist=(frame+1)*(1.7f+(n*11%19)*.16f)*power;
                    float u=dist*Cos(a),v=side*dist*(.32f+Abs(Sin(a))*.56f);
                    for(int j=0;j<5-frame/2;j++)
                        Mark(u-j,v+side*j*.26f,n%4==0?(frame<4?7:6):j==0?0:Max(1,5-frame/2));
                }
            }
            return pixels;
        }

        static Color32[] DrawPoisonBurst(Color32[] p,bool volley,int k){
            var ink=PixelVenomTrail.violet;
            void Dot(int x,int y,int color){
                if(x>=-47 && x<=47 && y>=-20 && y<48)p[(y+48)*96+x+48]=ink[color];
            }
            for(int i=0;i<12;i++){
                float a=i*2.4f+.17f*k;
                int r=(volley?6:3)+k*(2+i%3);
                int x=RoundToInt(r*Cos(a)),y=RoundToInt(r*.7f*Sin(a))+k*k/3;
                int size=Max(0,(volley?5:4)-k/2-i%3);
                for(int u=-size;u<=size;u++)for(int v=-size;v<=size;v++){
                    int d=u*u+v*v;
                    if(d<=size*size)Dot(x+u,y+v,d>=size*size-1?2:v>0?4:3);
                }
                if(k<6)Dot(x,y+size,5);
            }
            if(k<4)for(int i=-24;i<=32;i++){
                float span=(volley?31:22)*(1-k*.18f);
                if(Abs(i)>span)continue;
                int w=RoundToInt((1-Abs(i)/span)*(4-k));
                for(int j=-w;j<=w;j++)Dot(i,j,Abs(j)==w?4:6);
                Dot(i/3,i/2,5);
            }
            return p;
        }

        public Vector3 ImpactKick(){
            if(!showWake)return Vector3.zero;
            Vector3 strongest=Vector3.zero;
            foreach(var hit in impacts){
                if(hit.spark<GustHit || hit.spark>FinisherHit || hit.flash<=.26f)continue;
                int grade=hit.spark>=KnifeHit?hit.spark-KnifeHit:hit.spark>=SealHit?hit.spark-SealHit:hit.spark>=PoisonHit?(hit.spark==VolleyHit?1:0):hit.spark>=CrossHit?(hit.spark==DrawHit?2:hit.spark==CrossHit+2?1:0):(hit.spark-GustHit)%3;
                int phase=FloorToInt((.36f-hit.flash)*30);
                int amount=phase==0?grade+1:phase==1?-1:0;
                Vector3 v=hit.spark<=WaveHit || hit.spark==CrossHit+2?Vector3.down*amount:Vector3.right*(amount*hit.facing);
                if(v.sqrMagnitude>strongest.sqrMagnitude)strongest=v;
            }
            return strongest/32f;
        }
    }
}
