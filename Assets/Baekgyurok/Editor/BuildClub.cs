using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string ClubFolder=Out+"Yukmo/";
        [MenuItem("Baekgyurok/Rebuild Yukmo club frames")]
        public static void BuildClub()
            =>BakeEquipment(ClubFolder,RunDrawing.BakeClub);

        static void BakeEquipment(string folder,System.Action<Texture2D,string,Color32[]> render,int width=1152,int height=1792)
        {
            Directory.CreateDirectory(folder);
            foreach(string name in new[]{"Gangrim","Ihyeon"}){
                var src=Read(Base+"Art/TeamIdle56/"+name+"_Idle56_01.png");
                var atlas=new Texture2D(width,height,TextureFormat.RGBA32,false);
                atlas.SetPixels32(new Color32[width*height]);
                render(atlas,name,src.GetPixels32());
                string file=folder+name+".png";
                File.WriteAllBytes(file,atlas.EncodeToPNG());
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(atlas);
                AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
                var imp=(TextureImporter)AssetImporter.GetAtPath(file);
                imp.textureType=TextureImporterType.Default;
                imp.spritePixelsPerUnit=32;
                imp.filterMode=FilterMode.Point;
                imp.npotScale=TextureImporterNPOTScale.None;
                imp.mipmapEnabled=false;
                imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.wrapMode=TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
        }

        partial class RunDrawing
        {
            bool club;
            // Neck, belt, shoulder turn, main grip and pitch, counterweight hand,
            // knee, heels, cloth lift. Angles are measured from the horizontal.
            static readonly int[,] sweepClub={
                {48,47,48,58,-1,58,60,-22,43,56,56,68,55,37,2},
                {42,50,45,61, 3,46,54, 64,60,55,57,69,59,35,4},
                {35,52,43,62, 8,27,48,144,58,50,58,70,61,33,7},
                {46,53,45,64, 6,29,59,189,66,53,61,70,65,30,12},
                {68,54,55,63, 0,78,57,  5,40,57,68,71,72,29,20},
                {68,56,56,64,-7,73,49, 54,42,64,69,72,72,29,22},
                {57,51,52,61,-5,65,48, 63,45,59,63,69,65,33,13},
                {49,48,48,59,-1,59,58, -8,44,56,57,68,56,37,4}
            };
            static readonly int[,] smashClub={
                {49,48,48,59,-1,59,58, -8,44,56,57,68,56,37,4},
                {46,48,46,59, 1,61,46, 56,55,54,58,69,59,35,6},
                {36,49,44,59, 6,32,38,157,53,46,56,68,62,33,8},
                {46,46,48,57, 3,49,30,100,55,41,61,69,66,30,13},
                {71,59,56,65, 0,78,65,-26,69,61,70,73,74,28,21},
                {72,62,56,67,-2,76,69,-18,68,66,70,74,74,28,19},
                {62,55,52,63, 0,69,63,-28,59,59,65,71,67,32,11},
                {49,48,48,59,-1,59,60,-22,44,55,56,68,56,37,3}
            };
            static readonly int[,] diveClub={
                {52,47,48,58, 0,59,55,  8,44,54,60,57,71,73,6},
                {44,47,46,58, 3,50,38, 92,54,47,63,54,66,65,9},
                {36,47,45,58, 6,34,36,153,55,44,60,52,64,60,15},
                {63,51,51,60, 0,72,54,-39,60,51,64,60,69,58,20}
            };
            public static void BakeClub(Texture2D atlas,string name,Color32[] pixels)
            {
                var body=SwordBase(name,pixels,false);
                foreach(int m in new[]{0,1,3}){
                    var track=(int[,])(m==0?sweepClub:smashClub).Clone();
                    if(m==3)System.Array.Copy(diveClub,track,diveClub.Length);
                    for(int k=0;k<8;k++){
                        FitStrike(track,k);
                        var pose=new RunDrawing(name,body,k,46+track[k,3]-57){club=true};
                        var frame=pose.PoseCut(track,m==3 && k>=4?1:m,k,k);
                        atlas.SetPixels32(k*144,m*128,144,128,frame);
                    }
                }
                var prop=new RunDrawing(name,pixels,0,46){club=true};
                atlas.SetPixels32(0,512,144,128,prop.Prop(0));
                BakeMovement(atlas,name,pixels,true);
            }
            // Dark lacquer, three lit planes of the hexagonal shaft, bronze collars.
            void DrawClub(int x,int y,float angle,bool smoke)
            {
                float c=Cos(angle*Deg2Rad),s=Sin(angle*Deg2Rad);
                for(int i=-33;i<=33;i++)
                for(int j=-33;j<=33;j++){
                    float u=i*c+j*s,v=j*c-i*s;
                    if(u< -7 || u>31)continue;
                    float r=u< -5?2.4f:u<6?1.95f:u<10?3.15f:u<14?4.6f:u<25?4.12f:4.9f;
                    if(u>29)r-=(u-29)*.88f;
                    if(Abs(v)>r)continue;
                    bool band=u< -5 || u>=6 && u<8 || u>=11 && u<13 || u>=26 && u<29;
                    int p=Abs(v)>r-.94f || u>30 || u< -6?0:
                        band?v>1?18:v>=-1?13:7:u<6?v>0?5:2:
                        v>1.4f?8:v>=-1.3f?3:1;
                    if(u>=14 && u<25){
                        float stamp=Abs(u-19)+Abs(v)*1.48f;
                        if(stamp<4.32f)p=stamp>2.35f?18:stamp<1.08f?13:23;
                        else if(Abs(v)<.54f)p=13;
                    }
                    Ink(x+i,y+j,smoke?(p==0?0:2):p);
                }
                if(!smoke){
                    int cx=x+RoundToInt(19*c),cy=y+RoundToInt(19*s);
                    for(int dx=-3;dx<=3;dx++)for(int dy=-3;dy<=3;dy++){
                        int d=Abs(dx)+Abs(dy);
                        if(d<=3)Ink(cx+dx,cy+dy,d==3?7:d==2?18:d==0?13:23);
                    }
                }
            }
        }
    }
}
