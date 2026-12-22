using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string KnifeFolder=Out+"Eunjangdo/";
        [MenuItem("Baekgyurok/Rebuild Eunjangdo frames")]
        public static void BuildKnife()=>BakeEquipment(KnifeFolder,RunDrawing.BakeKnife);

        partial class RunDrawing
        {
            bool knife;
            static Color32[] KnifeBody(string name,Color32[] src){
                var p=new RunDrawing(name,SwordBase(name,src,false),0,46);
                p.source.CopyTo(p.image,0);
                p.CutSleeve(52,51,54,58,59,57);
                p.CutSleeve(42,52,38,57,47,58);
                return p.image;
            }

            void CarryKnife(float spin,bool smoke,bool dash=false){
                var pivot=new Vector2(48,55);
                var hand=belt+Rotate(new Vector2(11,-1),leanAngle);
                // Keep the edge parallel to the ground through the low dash.
                RenderKnife(pivot+Rotate(hand-pivot,spin),dash?-.12f:spin+leanAngle+.51f,-1,smoke);
            }

            // Silver edge, gold crossguard and dark cord. Quantize after rotation.
            void Dagger(Vector2 hand,float pitch,bool smoke=false){
                for(int y=-15;y<=15;y++)for(int x=-15;x<=15;x++){
                    var p=new Vector2(x,y);
                    var local=Rotate(p,-pitch);
                    int u=RoundToInt(local.x),v=RoundToInt(local.y);
                    if(u< -4 || u>14)continue;
                    int width=u< -2?2:u<2?1:u<4?3:u<9?2:u<12?1:0;
                    if(Abs(v)>width)continue;
                    int ink=u>=12?32:Abs(v)==width?4:
                        u< -2?25:u<2?16:u<4?v<=0?30:25:
                        v<0?32:v>0?20:u<6?7:u<=7?29:32;
                    GearPixel(hand+p,smoke?6:ink);
                }
            }

            void RenderKnife(Vector2 hand,float angle,int key,bool smoke){
                for(int n=0;n<image.Length;n++)
                    if(image[n].a!=0)cell[n%96+24+(bottomPadding+n/96)*144]=image[n];
                bool release=key==1 || key==3 || key==5;
                if(!release && key!=6)Dagger(hand,angle,smoke);
                if(!smoke)Fingers(RoundToInt(hand.x),RoundToInt(hand.y),0);
                if(!release || !effects)return;
                // Each flick leaves an open crescent. Reverse the second stroke
                // and let the third extend past the other two.
                int sign=key==3?-1:1;
                int radius=key==5?15:11;
                for(int i=0;i<=64;i++){
                    float t=i/64f;
                    float a=Lerp(-1.72f,1.05f,t);
                    var p=hand+new Vector2(9*Cos(a)-2*t,sign*radius*Sin(a));
                    GearPixel(p+Vector2.right,6);
                    GearPixel(p,t<.14f?15:20);
                    if(t>.12f && t<.92f)GearPixel(p-Vector2.right,26);
                    if(t>.3f && t<.79f)GearPixel(p-Vector2.right*2,32);
                    if(t>.2f && t<.58f)GearPixel(p+new Vector2(3,-sign*3),29);
                }
                var glint=hand+new Vector2(7,-sign*3);
                for(int d=-5;d<=5;d++){
                    GearPixel(glint+new Vector2(d,-sign*d),Abs(d)<3?32:30);
                    if(Abs(d)<4)GearPixel(glint+new Vector2(d,sign*d),32);
                }
                for(int d=0;d<radius;d++)
                    GearPixel(glint+Vector2.right*d,d<7?32:23);
            }

            void KnifeTrail(Vector2 tip,int phase){
                // Dark tapered silhouette, silver center and a broken arc
                // of electricity. Keep the blade itself in front of the wake.
                for(int d=5;d<=48;d++){
                    float t=(d-5)/43f;
                    int width=RoundToInt(4*Min(1,t*6)*(1-t));
                    var p=tip+new Vector2(-d,0);
                    for(int y=-width;y<=width;y++)
                        GearPixel(p+Vector2.up*y,Abs(y)==width?6:Abs(y)==1?20:15);
                    if(d<35)GearPixel(p,d<24?32:26);
                    int wave=RoundToInt(Abs(Repeat(d+phase*5,12)-6)*.65f);
                    if(d>10 && d<40){
                        int side=phase==0?-1:1;
                        GearPixel(p+Vector2.up*side*(width+wave),d<26?30:25);
                        if(d<27)GearPixel(p-Vector2.up*side*(width+1),23);
                    }
                    if(d>20 && d<33)GearPixel(p+Vector2.up*(phase==0?-5:5),11);
                }
            }

            void KnifeProp(int slot){
                var tip=new Vector2(48,83);
                if(slot==32){
                    Dagger(new Vector2(41,77),-.26f);
                    Dagger(new Vector2(42,79),.12f);
                }else if(slot<=35){
                    if(slot!=33)KnifeTrail(tip,slot-34);
                    Dagger(tip-Vector2.right*14,0);
                }else{
                    int phase=slot-36;
                    for(int ray=0;ray<6;ray++){
                        var axis=Rotate(Vector2.right,ray*PI/3+.35f);
                        for(int j=0;j<5-phase;j++){
                            var p=tip+axis*(phase*2+j+1);
                            if(j==2)p+=Vector2.up;
                            GearPixel(p,phase==0?32:j<2?29:25);
                        }
                    }
                }
            }

            public static void BakeKnife(Texture2D atlas,string name,Color32[] pixels){
                var body=SwordBase(name,pixels,false);
                foreach(int m in new[]{0,3}){
                    // Three wrist snaps at different heights, feet planted.
                    int[,] keys={
                        {46,48,47,59,-2,55,55, 12,45,59,56,68,55,37,3},
                        {51,47,49,58,-3,69,50,  0,40,60,57,68,57,36,8},
                        {47,49,48,60,-1,54,58, 27,49,55,57,69,57,36,6},
                        {52,50,49,61,-3,70,56,  0,41,54,58,70,58,35,9},
                        {46,49,47,60,-2,54,53,-22,44,59,57,69,58,35,7},
                        {54,49,50,60,-3,72,52,  0,37,58,60,69,60,34,13},
                        {52,50,50,60,-3,65,57, 12,41,59,59,69,59,35,9},
                        {48,47,48,58,-2,59,57, 29,47,58,56,68,55,37,4}
                    };
                    for(int k=0;k<8;k++){
                        if(m==3){
                            for(int c=10;c<=13;c++)keys[k,c]=aerial[k,c];
                            keys[k,14]+=4;
                        }
                        FitStrike(keys,k);
                        foreach(bool fx in new[]{true,false}){
                            var p=new RunDrawing(name,body,k,46+keys[k,3]-57){knife=true,effects=fx};
                            atlas.SetPixels32(k*144,(m+(fx?0:10))*128,144,128,p.PoseCut(keys,m,k,k));
                        }
                    }
                }
                for(int k=0;k<8;k++){
                    var p=new RunDrawing(name,pixels,0,46);
                    p.KnifeProp(32+k);
                    atlas.SetPixels32(k*144,512,144,128,p.cell);
                }
                // Cross the wrists, raise the dagger and open the palm to launch the fan.
                foreach(int m in new[]{0,3}){
                    int[,] bolt={
                        {46,49,47,60,-2,55,56, 18,45,59,56,68,55,37,3},
                        {44,51,46,62, 1,50,52,-42,54,56,56,69,55,36,5},
                        {46,46,47,57, 2,57,43,-65,52,51,57,69,56,35,7},
                        {53,47,50,58,-3,72,48,  0,37,58,59,69,59,34,13},
                        {52,49,50,60,-3,69,54,  0,36,55,59,70,59,34,11},
                        {50,46,49,57,-2,68,47,  0,40,59,58,69,58,35,9},
                        {53,49,50,60,-3,71,52,  0,38,58,60,69,60,34,12},
                        {48,47,48,58,-2,59,57, 29,47,58,56,68,55,37,4}
                    };
                    for(int k=0;k<8;k++){
                        if(m==3)for(int c=10;c<=13;c++)bolt[k,c]=aerial[k,c];
                        FitStrike(bolt,k);
                        int grip=k<3?0:k<7?5:7;
                        var pose=new RunDrawing(name,body,grip,46+bolt[k,3]-57){knife=true,effects=false};
                        atlas.SetPixels32(k*144,(m==3?11:1)*128,144,128,pose.PoseCut(bolt,m,grip,k));
                    }
                }
                BakeMovement(atlas,name,pixels,knife:true);
            }
        }
    }
}
