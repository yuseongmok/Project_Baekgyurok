using UnityEditor;
using UnityEngine;
using Baekgyurok.Playground;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string FlameFolder=Out+"JukjangFlameRush/";
        [MenuItem("Baekgyurok/Rebuild Jukjang flame rush")]
        public static void BuildFlameRush()=>BakeEquipment(FlameFolder,RunDrawing.BakeFlameRush,1024,768);

        partial class RunDrawing
        {
            public static void BakeFlameRush(Texture2D atlas,string name,Color32[] pixels){
                var body=SwordBase(name,pixels,false);
                int[] poses={0,1,2,3,4,4,4,4,5,5,6,7};
                for(int a=0;a<2;a++)for(int k=0;k<poses.Length;k++){
                    int m=a==0?2:3;
                    int p=poses[k];
                    var keys=ThrustKeys(m);
                    if(k>=3 && k<=8){
                        int bob=k==5 || k==6?1:0;
                        keys[p,5]=k==3?69:k==8?71:75;
                        keys[p,8]=keys[p,5]-16;
                        keys[p,6]=keys[p,9]=(a==0?61:57)+bob;
                        keys[p,7]=0;
                        keys[p,14]=18+(k*3)%6;
                    }
                    var pose=new RunDrawing(name,body,p,46+keys[p,3]-57){spear=true};
                    var actor=pose.PoseCut(keys,m,p,p);
                    var card=new Color32[256*128];
                    int slot=k+a*HwandoTraining.FlameFrames;
                    for(int n=0;n<actor.Length;n++)
                        if(actor[n].a!=0)card[n/144*256+n%144+56+HwandoTraining.SpearPadding]=actor[n];
                    atlas.SetPixels32(slot%4*256,slot/4*128,256,128,card);
                }
            }
        }
    }
}
