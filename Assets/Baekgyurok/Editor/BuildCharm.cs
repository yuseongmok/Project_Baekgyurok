using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string CharmFolder=Out+"Hosinbu/";
        [MenuItem("Baekgyurok/Rebuild Hosinbu frames")]
        public static void BuildCharm()=>BakeEquipment(CharmFolder,RunDrawing.BakeCharm);

        partial class RunDrawing
        {
            bool charm;
            static Color32[] CharmBody(string name,Color32[] src){
                var p=new RunDrawing(name,SwordBase(name,src,false),0,46);
                p.source.CopyTo(p.image,0);
                p.CutSleeve(52,51,58,58,62,51);
                p.CutSleeve(42,52,37,57,45,59);
                return p.image;
            }
            void CarryCharm(float spin,bool smoke){
                var pivot=new Vector2(48,55);
                var hand=belt+Rotate(new Vector2(14,-7),leanAngle);
                RenderCharm(pivot+Rotate(hand-pivot,spin),spin+leanAngle+.18f,-1,smoke);
            }

            // A vermilion seal on warm paper, tied with a jade thread.
            static int SealInk(int x,int row){
                if(Abs(x)==3 || row==0 || row==12)return 4;
                if(row==1 || row==9)return Abs(x)<2?30:25;
                if(row>=10)return x==0?12:row==10?1:3;
                if(Abs(x)==2)return x<0?30:28;
                bool rune=row==3 || row==6 || x==0 && row>=4 && row<=8;
                return rune?19:31;
            }
            void Paper(Vector2 center,float angle,bool smoke=false){
                for(int v=-7;v<=7;v++)for(int u=-7;u<=7;u++){
                    var offset=new Vector2(u,v);
                    var local=Rotate(offset,-angle);
                    int x=RoundToInt(local.x),y=RoundToInt(local.y);
                    if(Abs(x)>3 || Abs(y)>6)continue;
                    if(Abs(y)==6 && Abs(x)==3)continue;
                    int ink=SealInk(x,y+6);
                    GearPixel(center+offset,smoke?6:ink);
                }
            }
            void RenderCharm(Vector2 hand,float angle,int k,bool smoke){
                for(int n=0;n<image.Length;n++)
                    if(image[n].a!=0)cell[n%96+24+(bottomPadding+n/96)*144]=image[n];
                if(k<4 || k==7){
                    Paper(hand+Rotate(new Vector2(1,-5),angle),angle,smoke);
                    if(!smoke)Fingers(RoundToInt(hand.x),RoundToInt(hand.y),0);
                }
                if(k==4 || k==5){
                    // Open palm follows the seal, including the downward release.
                    float pitch=angle>1.4f?.62f:0;
                    for(int u=-1;u<=3;u++)for(int v=-2;v<=2;v++){
                        if(u==3 && v>0 || u==-1 && v==-2)continue;
                        int ink=v==2 || u==3 || v==-2 && u<2?4:v==1?24:v==0?28:31;
                        GearPixel(hand+Rotate(new Vector2(u,v),pitch),ink);
                    }
                }else if(k==6)Fingers(RoundToInt(hand.x),RoundToInt(hand.y),0);
                if(effects && (k==3 || k==4)){
                    for(int i=1;i<=9;i++){
                        var p=hand+Rotate(new Vector2(i,-3+i*i*.035f),angle-.9f);
                        GearPixel(p,i<4?32:i<7?12:2);
                    }
                }
            }

            // Keep the leading edge pointed at the target. Only the trailing
            // paper curls, with a phase delay along its length.
            void Glide(int phase,bool air){
                var origin=new Vector2(48,83);
                for(int v=-13;v<=13;v++)for(int u=-24;u<=9;u++){
                    var p=new Vector2(u,v);
                    var local=air?Rotate(p,-.624f):p;
                    float t=6-local.x;
                    float wave=Sin(t*.35f-phase*PI/2)*Min(t/6,2.2f);
                    int d=RoundToInt(t),y=RoundToInt(local.y-wave);
                    if(d<0 || Abs(y)>3)continue;
                    if(d>13)continue;
                    int ink=SealInk(y,Min(d,12));
                    GearPixel(origin+p,ink);
                }
            }

            public static void BakeCharm(Texture2D atlas,string name,Color32[] pixels){
                var body=SwordBase(name,pixels,false);
                foreach(int m in new[]{0,3}){
                    int[,] keys={
                        {48,47,48,58,-2,62,51,10,45,59,56,68,55,37,2},
                        {47,48,48,59,-2,59,53,12,48,58,56,68,55,36,3},
                        {46,49,47,60,-2,56,54,18,51,57,57,69,56,36,4},
                        {48,48,48,59,-2,60,52,46,51,56,57,69,57,35,5},
                        {51,48,49,59,-3,69,51,52,47,58,58,69,58,35,8},
                        {51,48,49,59,-3,68,52,62,46,58,58,69,58,35,7},
                        {49,48,48,59,-2,63,55,30,45,59,57,69,56,36,4},
                        {48,47,48,58,-2,62,51,10,45,59,56,68,55,37,3}
                    };
                    for(int k=0;k<8;k++){
                        if(m==3){
                            for(int c=10;c<=13;c++)keys[k,c]=aerial[k,c];
                            if(k==4 || k==5){
                                keys[k,5]-=4;keys[k,6]+=9;keys[k,7]+=32;
                                keys[k,0]+=3;
                            }
                        }
                        FitStrike(keys,k);
                        foreach(bool fx in new[]{true,false}){
                            var pose=new RunDrawing(name,body,k,46+keys[k,3]-57){charm=true,effects=fx};
                            atlas.SetPixels32(k*144,(m+(fx?0:10))*128,144,128,pose.PoseCut(keys,m,k,k));
                        }
                    }
                }
                // Ward: gather at the sternum, lift the seal, spread both arms, settle.
                foreach(int m in new[]{0,3}){
                    int[,] ward={
                        {48,48,48,59,-2,61,52,12,46,58,56,68,55,37,2},
                        {46,50,47,61,-1,56,55, 3,52,56,57,69,56,36,3},
                        {45,48,47,59, 1,56,48, 0,53,53,57,69,56,36,4},
                        {46,45,48,56, 2,59,40,16,51,50,56,68,55,37,6},
                        {50,46,49,57, 2,69,46,15,33,52,58,69,58,35,9},
                        {50,47,49,58, 2,68,49,30,34,54,58,69,58,35,8},
                        {49,49,48,60, 0,64,55,24,40,59,57,69,56,36,6},
                        {48,47,48,58,-2,62,51,10,45,59,56,68,55,37,3}
                    };
                    for(int k=0;k<8;k++){
                        if(m==3)for(int c=10;c<=13;c++)ward[k,c]=aerial[k,c];
                        FitStrike(ward,k);
                        var pose=new RunDrawing(name,body,k,46+ward[k,3]-57){charm=true,effects=false};
                        atlas.SetPixels32(k*144,(m==3?11:1)*128,144,128,pose.PoseCut(ward,m,k,k));
                    }
                }
                for(int k=0;k<5;k++){
                    var p=new RunDrawing(name,pixels,0,46);
                    if(k==0){
                        p.Paper(new Vector2(44,76),-.45f);
                        p.Paper(new Vector2(50,76),.22f);
                    }else{
                        p.Glide(k-1,false);
                        var air=new RunDrawing(name,pixels,0,46);
                        air.Glide(k-1,true);
                        atlas.SetPixels32((k-1)*144,256,144,128,air.cell);
                    }
                    atlas.SetPixels32(k*144,512,144,128,p.cell);
                }
                BakeMovement(atlas,name,pixels,charm:true);
            }
        }
    }
}
