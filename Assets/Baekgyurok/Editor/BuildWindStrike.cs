using UnityEditor;
using UnityEngine;
using Baekgyurok.Playground;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string WindFolder=Out+"YukmoWindStrike/";
        [MenuItem("Baekgyurok/Rebuild Yukmo wind strike")]
        public static void BuildWindStrike(){
            const string resource="Assets/Baekgyurok/Resources/BaekgyurokWind.bytes";
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(resource));
            System.IO.File.Copy("Docs/Art/Sources/PVFX/WindSlashWave.png",resource,true);
            AssetDatabase.ImportAsset(resource,ImportAssetOptions.ForceSynchronousImport);
            BakeEquipment(WindFolder,RunDrawing.BakeWindStrike,1024,512);
        }

        partial class RunDrawing
        {
            bool windStrike;
            public static void BakeWindStrike(Texture2D atlas,string name,Color32[] pixels){
                var body=SwordBase(name,pixels,false);
                // Counter-turn, overhead hold, accelerate down, compress and recover.
                int[,] keys={
                    {48,47,48,58,-1,58,60,-22,43,56,56,68,55,37,2},
                    {46,50,47,61, 1,60,54, 24,53,56,57,69,57,35,4},
                    {44,49,46,60, 2,59,41, 71,54,47,57,69,60,33,7},
                    {38,46,44,57, 6,33,37,151,45,44,57,68,62,32,9},
                    {40,45,45,56, 6,35,34,139,46,42,59,68,64,31,10},
                    {53,48,49,59, 2,62,38, 52,57,44,62,69,66,30,14},
                    {68,60,55,65, 0,76,65,-26,68,62,70,73,74,28,21},
                    {70,62,56,67,-2,76,69,-18,68,66,70,74,74,28,20},
                    {68,61,56,66,-2,76,68,-20,68,65,70,73,74,28,17},
                    {67,60,55,65,-1,75,68,-20,67,65,69,73,73,28,14},
                    {64,58,54,64, 0,73,67,-22,65,64,67,72,71,29,11},
                    {60,56,53,63, 0,71,65,-23,63,62,65,71,69,30,9},
                    {56,54,52,62, 0,68,63,-26,60,60,63,71,66,31,7},
                    {53,52,51,61,-1,65,62,-24,55,59,61,70,63,33,6},
                    {50,49,49,59,-1,61,60,-23,48,57,58,69,59,35,4},
                    {48,47,48,58,-1,58,60,-22,43,56,56,68,55,37,2}
                };
                for(int k=0;k<HwandoTraining.WindFrames;k++){
                    FitStrike(keys,k);
                    var pose=new RunDrawing(name,body,k,46+keys[k,3]-57){club=true,windStrike=true};
                    var actor=pose.PoseCut(keys,1,k,k);
                    var card=new Color32[256*128];
                    for(int n=0;n<actor.Length;n++){
                        if(actor[n].a!=0)card[n/144*256+n%144]=actor[n];
                    }
                    atlas.SetPixels32(k%4*256,k/4*128,256,128,card);
                }
            }
        }
    }
}
