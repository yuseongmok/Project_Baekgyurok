using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    sealed class PixelWindTrail : PixelTrailLayer
    {
        internal static readonly Color32[] windInks={
            new Color32(12,73,69,255),new Color32(13,139,123,255),
            new Color32(41,214,177,255),new Color32(158,255,217,255),new Color32(255,249,238,255)
        };
        static Color32[] wind;
        int tick,last=-1;
        float elapsed;
        public PixelWindTrail(Transform root,string name):base(root,name+" wind",name+" gusts",92){
            if(wind!=null)return;
            var asset=Resources.Load<TextAsset>("BaekgyurokWind");
            var tex=new Texture2D(2,2);
            if(asset && tex.LoadImage(asset.bytes) && tex.width==588 && tex.height==128)
                wind=tex.GetPixels32();
            else Debug.LogError("Rebuild Yukmo wind strike to restore the PVFX sheet.");
            if(Application.isPlaying)Object.Destroy(tex);
            else Object.DestroyImmediate(tex);
        }
        public void Clear(){
            if(last<0 && !layer.enabled && sparks.particleCount==0)return;
            sparks.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            layer.enabled=false;
            elapsed=0;
            last=-1;
        }
        void DotAt(int x,int y,int ink){
            if(x>=-Origin && x<W-Origin && y>=0 && y<H-Base)
                pixels[(y+Base)*W+x+Origin]=windInks[ink];
        }
        // A moving section of a quadratic curve, with tapered ends.
        void Arc(int ax,int ay,int bx,int by,int cx,int cy,float width,int rim,int core,float start=0,float end=1){
            for(int j=0;j<=160;j++){
                float f=j/160f,t=Lerp(start,end,f),u=1-t;
                float x=u*u*ax+2*t*u*bx+t*t*cx,y=u*u*ay+2*t*u*by+t*t*cy;
                float dx=u*(bx-ax)+t*(cx-bx),dy=u*(by-ay)+t*(cy-by);
                float norm=Max(1,Sqrt(dx*dx+dy*dy));
                int w=RoundToInt(width*Sin(f*PI));
                for(int a=-w;a<=w;a++)
                    DotAt(RoundToInt(x-a*dy/norm),RoundToInt(y+a*dx/norm),a==w?rim:core);
            }
        }
        void Air(int x,int y,float vx,float vy,int count){
            if(!sparks.isPlaying)sparks.Play();
            int dir=layer.flipX?-1:1;
            for(int j=0;j<count;j++){
                int s=(tick*31+j*17)%47;
                sparks.Emit(new ParticleSystem.EmitParams{
                    position=layer.transform.position+new Vector3((x+s%9-4)*dir/32f,(y+s%6)/32f,0),
                    velocity=new Vector3(dir*(vx+(s%13-6)*.36f),vy+s%9*.27f,0),
                    startSize=(1+s%2)/32f,startColor=windInks[2+s%3],startLifetime=.13f+.003f*s
                },1);
            }
        }
        public void Render(SpriteRenderer actor,HwandoTraining.Combat c,bool skill,bool enabled,float dt){
            if(!enabled){Clear();return;}
            int k=skill?c.frame:c.frame%8;
            if(!c.club || c.move<0 || k<3 || (!skill && k>6)){
                last=-1;
                layer.enabled=false;
                if(sparks.isPlaying && sparks.particleCount==0)sparks.Stop();
                return;
            }
            layer.transform.position=actor.transform.position;
            layer.flipX=actor.flipX;
            layer.sortingOrder=actor.sortingOrder-1;
            int id=c.move*16+k;
            elapsed+=dt;
            if(last==id && elapsed<Step)return;
            bool first=last!=id;
            last=id;
            elapsed%=Step;
            tick=(tick+1)%10000;
            System.Array.Clear(pixels,0,pixels.Length);
            if(skill)Strike(k,c.clock,first);
            else Swing(c.move,k,c.clock/c.Length,first);
            layer.enabled=true;
            texture.SetPixels32(pixels);
            texture.Apply(false,false);
        }

        void Swing(int move,int k,float phase,bool first){
            bool sweep=move==0, dive=move==3;
            float t=InverseLerp(.4f,.49f,phase);
            float drift=Sin(tick*.86f);
            if(k==3 && !dive){
                if(sweep)Arc(-44,51,-62,31,-47,19,2,3,2,.48f*t,1);
                else Arc(-42,56,-36,86,-4,80,2,3,2,.5f*t,1);
                return;
            }
            bool airborne=dive && k==3;
            float age=airborne?t*.62f:InverseLerp(.49f,.74f,phase);
            float start=Min(.94f,age*1.22f);
            if(k<6 && start<.93f){
                for(int j=-1;j<=1;j++){
                    int off=j*6+RoundToInt(drift*2);
                    float width=(j==0?5.2f:1.2f)*(1-age);
                    float from=Min(.94f,start+.09f*Abs(j)+.035f*(1+drift));
                    int light=j==0?4:3;
                    if(sweep)Arc(-46,19,-1,-9+off,58,29+off,width,light,2,from,1);
                    else if(airborne)Arc(-38,58,25,112+off,46+off,12,width,light,2,from,1);
                    else Arc(dive?34:-4,dive?65:80,67+off,54,55+off,3,width,light,2,from,1);
                }
            }
            if(k==4){
                Glow(54,sweep?29:3,18,windInks[2],first?132:68);
                Air(54,sweep?29:2,sweep?1.8f:0,1.2f,first?10:2);
                if(!sweep)Ground(53,age,false);
            }
            if(k>=5){
                float f=InverseLerp(.60f,.87f,phase);
                int d=RoundToInt(f*12+drift*2);
                if(sweep)Arc(55,26,71+d,49,29,65,1.6f*(1-f),3,2,f,1);
                else{
                    Arc(50,2,73+d,2,61+d,16,1.5f*(1-f),3,2,f,1);
                    Arc(50,3,25-d,0,32-d,12,1,2,1,f,1);
                }
            }
        }

        void Ground(int x,float t,bool heavy){
            if(t>=1)return;
            int radius=RoundToInt((heavy?44:24)*Sqrt(t+.04f));
            for(int side=-1;side<=1;side+=2){
                Arc(x,1,x+side*radius,1,x+side*(radius+3),5,2*(1-t),3,2,t,1);
                for(int j=0;j<8;j++){
                    int dx=RoundToInt(radius*(.36f+j*.09f));
                    int y=RoundToInt((heavy?78:43)*t*(1-t)*(1-j%3*.25f));
                    if(t>.96f-j*.05f)continue;
                    DotAt(x+side*dx,y,1);
                    DotAt(x+side*dx,y+1,3);
                    if(t<.4f)DotAt(x+side*(dx-1),y,2);
                }
            }
        }

        void Strike(int k,float time,bool first){
            int wobble=RoundToInt(3*Sin(tick*.84f));
            if(k<5){
                int y=(k==3?53:60)+wobble;
                Arc(-45,y,-55,y+18,-18,y+8,1,2,1);
                Arc(-48,y-5,-21,y-12,-12,y+1,1,4,2);
                return;
            }
            if(k<=6){
                Arc(-43,62,13,108+wobble,39,61,4,1,2,k==5?0:.56f,1);
                Arc(-30,70,22,93,43,58,2,4,3,k==5?0:.48f,1);
                if(k==5){
                    // During an airborne plunge the swing is held until contact.
                    if(time>=.38f)Air(37,59,-.6f,2.5f,2);
                    return;
                }
            }
            int age=k-6;
            int front=HwandoTraining.WindFront(Min(k,13));
            Ground(52,InverseLerp(.38f,.58f,time),true);
            if(k<14)Glow(front-8,17,26,windInks[2],94);
            if(age<3){
                Glow(52,4,29,windInks[3],age==0?184:76);
                float f=InverseLerp(.38f,.515f,time);
                Arc(11,82,71,69,52,5,8*(1-f),2,1,f,1);
                Arc(21,78,67,51,51,5,4*(1-f),4,3,f,1);
                Arc(26,76,65,53,51,4,2*(1-f),4,4,f,1);
                Arc(36,75,80+wobble,42,58,9,2*(1-f),3,2,f,1);
                Arc(52,2,35,27+age*6,26-age*5,18+age*5,3-age,2,3,f,1);
                Arc(52,1,23,9,14-age*7,3+age*4,2,4,2,f,1);
                if(first && k==6)Air(52,3,0,2,20);
            }
            if(k<14)Air(front-5,3,-1,1,3);
            if(wind==null)return;
            // PVFX Strict, 3:2 nearest-neighbour. Keep the wave grounded and pin its
            // leading edge to the sweep instead of adding the clip's own travel.
            // Preserve the crescent through the final damaging sample.
            int sample=k<14?Clamp(FloorToInt((time-.38f)*20),0,7):
                Clamp(8+FloorToInt((time-.74f)*50),8,13);
            int start=sample%7*84+(1-sample/7)*64*588;
            int right=-1;
            for(int y=0;y<64;y++)
                for(int x=83;x>right;x--)
                    if(wind[start+y*588+x].a!=0)right=x;
            if(k<14){
                int tail=front-Min(94,14+age*14);
                Arc(tail,1,front-18,6,front,1,2,1,2);
                Arc(tail+6,2,front-10,1,front-3,12,1,4,3);
                if(age>=2){
                    Arc(tail,8,front-31,2,front-6,20,1,3,2);
                    Arc(tail+19,17,front-28,7,front-13,24,1,2,1);
                    for(int j=0;j<9;j++){
                        int x=front-11-(age*9+j*17)%54;
                        int y=6+(tick*5+j*13)%49;
                        Arc(x-5-j%4,y-1,x-3,y-1,x,y,0,j%2+2,3);
                        DotAt(x,y,4);
                    }
                }
            }
            for(int y=0;y<64;y++){
                for(int x=0;x<=right;x++){
                    Color32 p=wind[start+y*588+x];
                    if(p.a==0)continue;
                    int ink=p.r switch {15=>0,29=>1,63=>2,149=>3,_=>4};
                    int d=right-x;
                    for(int u=d*3/2;u<(d+1)*3/2;u++)
                        for(int v=y*3/2;v<(y+1)*3/2;v++)
                            DotAt(front-u,v-14,ink);
                }
            }
        }
    }
}
