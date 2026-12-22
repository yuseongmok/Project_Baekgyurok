using UnityEditor;
using UnityEngine;
using Baekgyurok.Playground;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string DrawCutFolder=Out+"HwandoDrawCut/";
        [MenuItem("Baekgyurok/Rebuild Hwando draw cut")]
        public static void BuildDrawCut()=>BakeEquipment(DrawCutFolder,RunDrawing.BakeDrawCut,1024,768);

        partial class RunDrawing
        {
            bool drawCut;
            public static void BakeDrawCut(Texture2D atlas,string name,Color32[] pixels){
                var body=SwordBase(name,pixels,false);
                // Grip closes at the hip, edge crosses the body, coat catches up.
                int[,] keys={
                    {49,48,48,59,-2,57,57,-23,45,57,56,68,55,37,3},
                    {50,51,47,61, 2,48,58,194,42,58,59,69,59,34,4},
                    {53,54,46,63, 4,46,59,191,41,59,61,71,62,31,6},
                    {59,57,50,64, 3,54,58,172,42,59,67,72,66,26,14},
                    {63,58,53,65,-2,76,60, -7,43,63,69,72,70,24,19},
                    {64,57,54,64,-4,75,52, 18,41,63,70,72,72,23,20},
                    {62,55,53,63,-5,72,47, 32,40,62,68,72,71,24,18},
                    {59,53,52,62,-4,69,46, 37,39,61,67,71,69,26,15},
                    {56,51,51,61,-3,67,49, 25,40,60,64,70,66,29,11},
                    {53,50,50,60,-3,64,53,  6,41,59,61,69,63,32,8},
                    {51,48,49,59,-2,60,56,-12,43,59,58,69,59,35,5},
                    {48,47,48,58,-2,58,57,-23,45,58,56,68,55,37,3}
                };
                for(int k=0;k<HwandoTraining.DrawFrames;k++){
                    FitStrike(keys,k);
                    foreach(bool fx in new[]{true,false}){
                        var pose=new RunDrawing(name,body,k,46+keys[k,3]-57){drawCut=true,effects=fx};
                        var actor=pose.PoseCut(keys,0,k,k);
                        var wide=new Color32[256*128];
                        if(fx)DrawStreak(wide,k,false);
                        for(int n=0;n<actor.Length;n++)
                            if(actor[n].a!=0)wide[n/144*256+n%144+HwandoTraining.DrawPivot-72]=actor[n];
                        if(fx)DrawStreak(wide,k,true);
                        atlas.SetPixels32(k%4*256,(k/4+(fx?0:3))*128,256,128,wide);
                    }
                }
            }

            static void DrawStreak(Color32[] dst,int k,bool front){
                void Put(int x,int y,int ink){
                    x+=HwandoTraining.DrawPivot;y+=16;
                    if(x>0 && x<255 && y>0 && y<127)dst[x+y*256]=colors[ink];
                }
                void Star(int x,int y,int size){
                    for(int d=-size;d<=size;d++){
                        Put(x+d,y,Abs(d)<size*.6f?32:26);
                        Put(x+RoundToInt(d*.25f),y+d,Abs(d)<size*.6f?32:23);
                        if(Abs(d)<3){Put(x+d,y+1,32);Put(x+1,y+d,32);}
                    }
                }
                if(k==2 && front){Star(1,25,6);return;}
                if(k<3 || k>9)return;
                float reach=HwandoTraining.DrawDistance/112f;
                int start=Max(2-HwandoTraining.DrawPivot,RoundToInt(
                    new[]{0,0,0,-52,-108,-133,-130,-116,-92,-60}[k]*reach));
                int end=k==3?14:k==4?64:k==5?61:k==6?54:12-(k-7)*12;
                // The black back edge cuts through the warm background. The
                // leading edge lifts into a crescent, leaving a broken red seam.
                for(int x=start;x<=end;x++){
                    float t=(x-start)/(float)(end-start);
                    float lift=Clamp01((x+4)/64f);
                    float y=20+5*t+lift*(k==4?-5:k==5?17:k==6?29:10);
                    float w=Sin(PI*t)*Max(.45f,5.5f-Abs(k-4)*1.4f);
                    if(!front){
                        if(k<=6 && (x<18 || k==4))for(int d=-CeilToInt(w+1);d<=CeilToInt(w+1);d++)
                            Put(x,RoundToInt(y)+d,Abs(d)>w?4:d<0?7:11);
                        for(int line=0;line<4;line++){
                            float u=t+.065f*line;
                            if(u<.10f || u>.75f || x>2 || (x+250+line*13)%39>28-(k-3)*3)continue;
                            float offset=(line%2==0?1:-1)*(6+line*3)*(1.2f-u*u);
                            Put(x,RoundToInt(y+offset),line==1?21:line==2?26:6);
                        }
                    }else{
                        if(k>=7 && (x+160)%31>Max(3,22-(k-7)*8))continue;
                        int cy=RoundToInt(y);
                        if(x< -11 || x>14 || k==4){
                            Put(x,cy,k<7?32:k==7?26:21);
                            if(w>2)Put(x,cy-1,26);
                            if(w>3)Put(x,cy+1,32);
                            if(k<=6 && t>.15f && t<.85f)Put(x,cy-CeilToInt(w)-2,21);
                        }
                    }
                }
                if(front && k>=4 && k<=6){
                    Star(k==4?46:52,k==4?21:k==5?39:49,k==4?10:k==5?7:4);
                    for(int j=0;j<13;j++){
                        int x=36+j*17%35-(k-4)*5;
                        int y=17+j*23%29+(k-4)*(j%5-1);
                        Put(x,y,j%3==0?21:32);
                        Put(x-1,y-1,23);
                    }
                }
            }
        }
    }
}
