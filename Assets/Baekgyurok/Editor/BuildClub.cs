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
        {
            Directory.CreateDirectory(ClubFolder);
            foreach(string name in new[]{"Gangrim","Ihyeon"}){
                var src=Read(Base+"Art/TeamIdle56/"+name+"_Idle56_01.png");
                var atlas=new Texture2D(1152,1792,TextureFormat.RGBA32,false);
                atlas.SetPixels32(new Color32[1152*1792]);
                RunDrawing.BakeClub(atlas,name,src.GetPixels32());
                string file=ClubFolder+name+".png";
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
            int clubMove;
            // Neck, belt, shoulder turn, main grip and pitch, counterweight hand,
            // knee, heels, cloth lift. Angles are measured from the horizontal.
            static readonly int[,] sweepClub={
                {48,47,48,58,-1,58,60,-22,43,56,56,68,55,37,2},
                {43,50,45,61, 2,47,56, 60,58,56,57,69,59,35,4},
                {40,51,44,62, 6,34,53,159,60,56,58,70,61,33,7},
                {48,50,47,61, 5,42,59,198,63,51,61,69,65,30,10},
                {59,51,52,61, 1,73,57,  6,40,54,67,70,70,29,17},
                {62,54,53,62,-4,70,55, 26,43,60,67,70,70,29,19},
                {56,50,51,60,-3,65,52, 32,46,58,62,69,65,33,10},
                {49,48,48,59,-1,59,58, -8,44,56,57,68,56,37,4}
            };
            static readonly int[,] smashClub={
                {49,48,48,59,-1,59,58, -8,44,56,57,68,56,37,4},
                {46,48,46,59, 1,61,46, 56,55,54,58,69,59,35,6},
                {41,48,45,58, 4,43,35,126,55,49,56,68,62,33,7},
                {48,47,48,58, 2,56,34, 86,59,44,61,69,66,30,12},
                {65,57,53,64, 1,73,65,-26,65,61,68,72,72,28,19},
                {66,59,53,66, 2,72,68,-20,64,64,68,72,72,28,16},
                {58,53,51,62, 0,67,62,-29,58,58,64,70,66,32,10},
                {49,48,48,59,-1,59,60,-22,44,55,56,68,56,37,3}
            };
            static readonly int[,] diveClub={
                {52,47,48,58, 0,59,55,  8,44,54,60,57,71,73,6},
                {44,47,46,58, 3,50,38, 92,54,47,63,54,66,65,9},
                {42,47,46,58, 5,43,34,133,57,46,60,52,64,60,14},
                {58,50,50,59, 1,66,53,-46,58,50,64,60,69,58,18}
            };
            public static void BakeClub(Texture2D atlas,string name,Color32[] pixels)
            {
                var body=SwordBase(name,pixels,false);
                foreach(int m in new[]{0,1,3}){
                    var track=(int[,])(m==0?sweepClub:smashClub).Clone();
                    if(m==3)System.Array.Copy(diveClub,track,diveClub.Length);
                    for(int k=0;k<8;k++){
                        FitStrike(track,k);
                        foreach(bool fx in new[]{false,true}){
                            var pose=new RunDrawing(name,body,k,46+track[k,3]-57){club=true,effects=fx,clubMove=m};
                            var frame=pose.PoseCut(track,m==3 && k>=4?1:m,k,k);
                            atlas.SetPixels32(k*144,(m+(fx?0:10))*128,144,128,frame);
                        }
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
                    float radius=u< -5?2.6f:u<6?1.9f:u<10?2.9f:3.6f+(u-10)*.044f;
                    if(u>29)radius-=.65f*(u-29);
                    if(Abs(v)>radius)continue;
                    bool band=u< -5 || (u>=6 && u<8) || (u>=11 && u<13) || (u>=26 && u<29);
                    int p=Abs(v)>radius-1 || u>30 || u< -6?0:
                        band?v>1?18:v>=-1?13:7:
                        u<6?((FloorToInt(u)&1)==0?5:2):
                        v>1.4f?8:v>=-.8f?4:2;
                    if(u>15 && u<23 && Abs(u-19)+Abs(v)*1.6f<3.1f)p=Abs(u-19)+Abs(v)<1?2:13;
                    Ink(x+i,y+j,smoke?(p==0?0:2):p);
                }
            }
            // Sample a rounded pressure wave behind the striking head. The broad
            // shadow leads into a short bright crest, then breaks into eddies.
            void ClubWake(int[,] track,int k)
            {
                if(k<3 || k>6)return;
                Vector2 Head(int i){
                    float a=track[i,7]*Deg2Rad;
                    return new Vector2(track[i,5]-48,83-track[i,6])+28*new Vector2(Cos(a),Sin(a));
                }
                void Dust(Vector2 p,int color){
                    int x=RoundToInt(p.x)+72,y=RoundToInt(p.y);
                    if(x>0 && x<143 && y>=0 && y+bottomPadding<127)
                        cell[x+144*(y+bottomPadding)]=gangrimWeapon[color];
                }
                void Swell(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float width,float from=0,float to=1){
                    bool fading=k>=5;
                    for(int i=0;i<=240;i++){
                        float f=i/240f,t=Lerp(from,to,f),u=1-t;
                        var p=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;
                        var v=(u*u*(b-a)+2*u*t*(c-b)+t*t*(d-c)).normalized;
                        var n=new Vector2(-v.y,v.x);
                        float w=width*Pow(Max(0,Sin(PI*f)),.65f)*(.45f+.85f*f);
                        if(!fading){
                            // A blunt head pushes a short, split plume. Each lobe
                            // peels off at a different point along the swing.
                            float pressure=SmoothStep(0,1,InverseLerp(.28f,.88f,f));
                            float radius=width*(.66f+.44f*pressure);
                            for(float r=-radius;r<=radius;r+=.42f){
                                float q=r/radius;
                                float tail=.53f+.105f*Sin(9*q+1.1f)+.035f*Sin(17*q);
                                if(f<tail || f>.94f+.06f*Sqrt(Max(0,1-q*q)))continue;
                                int color=Abs(q)>.87f?6:f<tail+.08f || q<-.4f?10:
                                    q<-.18f || f<.64f?14:16;
                                if(f>.72f && q>-.05f && q<.58f && f>.77f+.06f*Sin(q*18))color=21;
                                Dust(p+n*r,color);
                            }
                            if(f>.48f && f<.84f)Dust(p+n*(radius+2),14);
                            if(f>.62f && f<.81f)Dust(p-n*(radius+3),10);
                            continue;
                        }
                        for(float r=-w;r<=w;r+=.45f){
                            if(f>.37f && f<.47f || f>.72f && f<.78f)continue;
                            Dust(p+n*r,r<0?8:14);
                        }
                        if(f>.26f && f<.56f)Dust(p+n*(w+2),10);
                    }
                }
                Vector2 V(float x,float y)=>new Vector2(x,y);
                if(clubMove==0){
                    if(k==3)Swell(Head(2),V(-51,35),V(-51,20),Head(3),3);
                    if(k==4)Swell(Head(3),V(-28,6),V(45,3),Head(4),8);
                    if(k==5)Swell(V(7,11),V(40,9),V(57,22),Head(5),3.5f);
                    if(k==6)Swell(V(36,18),V(46,24),V(52,31),V(53,40),1.1f,.35f,.85f);
                    return;
                }
                bool air=clubMove==3;
                if(k==3 && !air)Swell(Head(2),V(-17,86),V(1,87),Head(3),3);
                if(k==3 && air)Swell(V(-6,81),V(41,85),V(60,43),Head(3),6);
                if(k==4){
                    if(air)Swell(V(37,64),V(55,54),V(56,18),Head(4),7);
                    else Swell(Head(3),V(42,78),V(67,36),Head(4),8);
                }
                if(k==5){
                    Swell(V(55,43),V(61,30),V(58,11),V(47,4),3,.16f);
                    Swell(V(46,2),V(55,3),V(64,2),V(68,9),2.4f);
                    Swell(V(48,2),V(41,1),V(32,2),V(28,6),1.6f);
                }
                if(k==6){
                    Swell(V(54,3),V(61,3),V(65,5),V(68,12),1.3f,.23f);
                    Swell(V(35,3),V(30,3),V(26,5),V(24,9),1);
                }
            }
            void ClubImpact(int move,int k,int hand,int h)
            {
                if(k!=4 && k!=5)return;
                bool ground=move!=0;
                int x=hand-48+RoundToInt(28*Cos(swordAngle*Deg2Rad));
                int y=ground?1:83-h+RoundToInt(28*Sin(swordAngle*Deg2Rad));
                for(int n=0;n<7;n++){
                    float a=(ground?12+26*n: -75+25*n)*Deg2Rad;
                    int length=7+n*7%9;
                    for(int d=k==4?2:length;d<length+(k==4?0:3);d++){
                        int u=x+RoundToInt(d*Cos(a)),v=y+RoundToInt(d*Sin(a));
                        if(Abs(u)>=71)continue;
                        Ink(u,v,k==5?12:d<6?21:18);
                        if(k==4 && d<6)Ink(u,v+1,18);
                    }
                }
            }
        }
    }
}
