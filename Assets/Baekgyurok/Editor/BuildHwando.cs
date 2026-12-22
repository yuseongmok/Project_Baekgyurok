using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Baekgyurok.Playground;
using System.IO;
using static UnityEngine.Mathf;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        partial class RunDrawing
        {
            // Bottom-centred 96x84 body, padded to leave room for the blade.
            readonly Color32[] cell=new Color32[144*128];
            int bottomPadding=16;
            void Ink(int x,int y,int p)
            {
                x+=72; y+=bottomPadding;
                if(x>=0 && x<144 && y>=0 && y<128)cell[y*144+x]=p<HwandoFx.Rim?weaponColors[p]:HwandoFx.Colors[p-HwandoFx.Rim];
            }

            readonly struct SwordShape
            {
                public readonly float length,width,curve;
                public SwordShape(float length,float width,float curve){
                    this.length=length;this.width=width;this.curve=curve;
                }
            }
            // Weapon-only indices stay outside both character palettes.
            static class HwandoFx
            {
                public const int Rim=32, Fill=33, Glow=34, Edge=35;
                // Dark inner edge against lanterns and white cutting edge against dark coats.
                public static readonly Color32[] Colors={
                    new Color32(17,17,21,255),new Color32(69,71,78,255),
                    new Color32(194,198,205,255),new Color32(255,255,255,255)
                };
            }
            static readonly SwordShape Hwando=new SwordShape(37,2.3f,2.645f);
            void Blade(int x,int y,float angle,bool smoke=false)
            {
                if(club) DrawClub(x,y,angle,smoke);
                else DrawSword(ProjectedBlade,x,y,angle,smoke);
            }

            void DrawSword(SwordShape shape,int x,int y,float angle,bool smoke)
            {
                float c=Cos(angle*Deg2Rad),s=Sin(angle*Deg2Rad);
                int extent=CeilToInt(shape.length+shape.curve+shape.width);
                for(int i=-extent;i<=extent;i++)
                for(int j=-extent;j<=extent;j++){
                    float u=i*c+j*s,v=j*c-i*s;
                    if(u< -11 || u>shape.length)continue;
                    float cross=v-Pow(Clamp01((u/shape.length-.38f)/.62f),2)*shape.curve;
                    float d=Abs(cross);
                    int color=-1;
                    if(u<2 && d<2.1f)color=d>1.25f?0:v>0?23:1;
                    float ring=Sqrt((u+9)*(u+9)+v*v);
                    if(u< -6.8f && ring<=2.5f)color=ring<1f?0:v>0?18:13;
                    if(u>=2){
                        float w=Min(shape.width+.18f,(shape.length+1-u)*.61f);
                        if(d<w)color=d>w-.88f && w>1?0:cross<.42f?21:11;
                        if(u<6 && d<w-.8f)color=v>0?18:12;
                        if(u>=6 && u<shape.length*.64f && cross>.47f && cross<w-.88f)
                            color=u<8?13:4;
                    }
                    if(brightEdge && u>6 && u<=shape.length){
                        float halo=Sin(PI*(u-6)/(shape.length-6));
                        if(d<shape.width+1.9f*halo)
                            color=d<1.8f+halo?HwandoFx.Edge:HwandoFx.Glow;
                    }
                    float guard=Abs(u-2-.065f*v*v);
                    if(guard<1.85f && Abs(v)<5)color=guard>1.2f?0:Abs(v)<1?23:v>0?18:13;
                    if(color>=0)Ink(x+i,y+j,smoke?(d>1?0:u>28?HwandoFx.Rim:2):color);
                }
            }

            public Color32[] Prop(int index)
            {
                if(index==0)Blade(-13,5,7);
                if(index==1 || index==3){
                    int sign=index==1?1:-1;
                    for(int x=-20;x<=20;x++){
                        int y=20+RoundToInt(x*.82f)*sign;
                        int radius=Abs(x)<4?2:Abs(x)<11?1:0;
                        for(int j=-radius;j<=radius;j++)
                            Ink(x,y+j,j==0?HwandoFx.Edge:HwandoFx.Glow);
                        if(x>=-13 && x<0)Ink(x,y+4*sign,HwandoFx.Glow);
                        if(x>=5 && x<=14)Ink(x,y-3*sign,HwandoFx.Edge);
                    }
                }
                if(index==2){
                    for(int y=0;y<60;y++)
                    for(int x=-16;x<=16;x++){
                        int a=Abs(x);
                        if(a<=3 || y<6 && a<15-y || y>=34 && y<=38)
                            Ink(x,y,a==3 || y==0?0:x<0?12:7);
                        if(y<15 || y>56 || a>10)continue;
                        int p=a==10 || y==56 || y==15?0:a>7?5:x%4==0?7:12;
                        if(y%16<4)p=a>7?2:3;
                        int ring=a+Abs(y-40);
                        if(ring<=9)p=ring==9?0:ring>=6?18:ring>=3?23:21;
                        Ink(x,y,p);
                    }
                }
                return cell;
            }

        }

        [MenuItem("Baekgyurok/Rebuild Hwando in open training scene")]
        public static void BuildHwando()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!=ScenePath){
                if(!Application.isBatchMode)throw new System.InvalidOperationException("Open "+ScenePath);
                scene=EditorSceneManager.OpenScene(ScenePath);
            }
            var lab=Object.FindFirstObjectByType<TrainingPlayground>();
            lab.hwando=new Texture2D[2];
            string folder=SwordFolder;
            Directory.CreateDirectory(folder);
            for(int i=0;i<2;i++){
                string name=i==0?"Gangrim":"Ihyeon";
                var src=Read(Base+"Art/TeamIdle56/"+name+"_Idle56_01.png");
                var pixels=src.GetPixels32();
                Object.DestroyImmediate(src);
                var atlas=new Texture2D(1152,1792,TextureFormat.RGBA32,false);
                atlas.SetPixels32(new Color32[1152*1792]);
                var combatBody=RunDrawing.SwordBase(name,pixels,false);
                for(int m=0;m<4;m++){
                    Color32[] Render(int k,bool release,bool show=true)=>RunDrawing.FollowCut(name,combatBody,m,k,release,show);
                    for(int k=0;k<8;k++){
                        atlas.SetPixels32(k*144,m*128,144,128,Render(k,false));
                        atlas.SetPixels32(k*144,(10+m)*128,144,128,Render(k,false,false));
                        if(m<2 && k>=6)atlas.SetPixels32((3+m*2+k-6)*144,512,144,128,Render(k,true));
                    }
                }
                for(int p=0;p<3;p++)
                    atlas.SetPixels32(144*p,512,144,128,new RunDrawing(name,pixels,0,46).Prop(p));
                atlas.SetPixels32(7*144,512,144,128,new RunDrawing(name,pixels,0,46).Prop(3));
                RunDrawing.BakeMovement(atlas,name,pixels);
                string file=folder+name+".png";
                File.WriteAllBytes(file,atlas.EncodeToPNG());
                Object.DestroyImmediate(atlas);
                AssetDatabase.ImportAsset(file);
                var imp=(TextureImporter)AssetImporter.GetAtPath(file);
                imp.textureType=TextureImporterType.Default;
                imp.spritePixelsPerUnit=32;
                imp.filterMode=FilterMode.Point;
                imp.npotScale=TextureImporterNPOTScale.None;
                imp.mipmapEnabled=false;
                imp.textureCompression=TextureImporterCompression.Uncompressed;
                imp.wrapMode=TextureWrapMode.Clamp;
                imp.SaveAndReimport();
                lab.hwando[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            }
            EditorUtility.SetDirty(lab);
            if(Application.isBatchMode)EditorSceneManager.SaveScene(scene);
            else EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("HWANDO generated");
        }
    }
}
