using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// BuildRunClips.cs, BuildAirClips.cs, BuildDashClips.cs와 무기별 생성기가 공유하는 C56 캐릭터 에셋 제작
    /// </summary>
    public static partial class BuildTrainingLab
    {
        const string Base="Assets/Baekgyurok/";
        const string Shared=Base+"Playground/Generated/";
        const string Out=Shared+"C56/";

        // 공용 캐릭터와 무기 에셋 일괄 생성
        public static void Build56()
        {
            BuildClub();
            BuildSpear();
            BuildBow();
            BuildCharm();
            BuildKnife();
            BuildDrawCut();
            BuildWindStrike();
            BuildFlameRush();
            BuildIdleClips();
            BuildRuns();
            BuildAir();
            BuildDash();
            BuildHwando();
        }
        const string Ref="Assets/DeadRevolver/PixelPrototypePlayerSprites/Art/";
        static Texture2D Read(string path)
        {
            var t=new Texture2D(2,2);
            if(!t.LoadImage(File.ReadAllBytes(path))) throw new IOException(path);
            return t;
        }
        static int Top(string part,int index)
        {
            var t=Read(Ref+"Sprites/SpritesSeparated/Idle/"+part+"/Idle"+(index+1).ToString("00")+".png");
            var p=t.GetPixels32();
            int row=83-Array.FindLastIndex(p,c=>c.a!=0)/96;
            UnityEngine.Object.DestroyImmediate(t);
            return row;
        }
        static Sprite Save(Texture2D t,string file)
        {
            bool shared=file=="Pointer" || file.StartsWith("Shade");
            string path=(shared?Shared:Out)+file+".png";
            if(shared && AssetDatabase.LoadAssetAtPath<Sprite>(path) is Sprite existing){
                UnityEngine.Object.DestroyImmediate(t);
                return existing;
            }
            File.WriteAllBytes(path,t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType=TextureImporterType.Sprite;
            imp.spriteImportMode=SpriteImportMode.Single;
            imp.spritePixelsPerUnit=32;
            imp.mipmapEnabled=false;
            imp.filterMode=FilterMode.Point;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency=true;
            imp.npotScale=TextureImporterNPOTScale.None;
            var settings=new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment=(int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType=SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // Integer pixel poses. Sample head and shoulder timing from separate DeadRevolver layers.
        // Coordinates below use the top left of the approved 96x84 frame.
        // Work on the body alone, before compositing blades, wakes and sparks.
        // Eight-connected diagonal lines survive. Only remove isolated dots or
        // pairs, and close single transparent pixels enclosed on four sides.
        static void CleanBody(Color32[] pixels)
        {
            const int width=96;
            int[] around={-97,-96,-95,-1,1,95,96,97};
            bool Solid(int p)=>pixels[p].a!=0;
            for(int i=width+1;i<pixels.Length-width-1;i++){
                if(i%width==0 || i%width==95)continue;
                if(!Solid(i)){
                    if(Solid(i-1) && Solid(i+1) && Solid(i-width) && Solid(i+width)){
                        var shade=pixels[i-1];
                        foreach(int step in around){
                            var c=pixels[i+step];
                            if(c.a!=0 && c.r+c.g+c.b<shade.r+shade.g+shade.b)shade=c;
                        }
                        pixels[i]=shade;
                    }
                    continue;
                }
                int other=-1;
                foreach(int d in around)if(Solid(i+d)){
                    if(other>=0){other=-2;break;}
                    other=i+d;
                }
                if(other==-2)continue;
                if(other>=0){
                    if(other<=width || other>=pixels.Length-width-1)continue;
                    bool attached=false;
                    foreach(int d in around)
                        if(other+d!=i && Solid(other+d)){attached=true;break;}
                    if(attached)continue;
                    pixels[other]=default;
                }
                pixels[i]=default;
            }
        }

        [MenuItem("Baekgyurok/Rebuild unarmed idle only")]
        public static void RebuildUnarmedIdle()
        {
            foreach(var name in new[]{"Gangrim","Ihyeon"})
                UnarmedIdle(name);
        }

        static Sprite[] UnarmedIdle(string name)
        {
            var texture=Read(Base+"Art/TeamIdle56/"+name+"_Idle56_01.png");
            if(texture.width!=96 || texture.height!=84) throw new InvalidDataException(name);
            var pixels=texture.GetPixels32();
            UnityEngine.Object.DestroyImmediate(texture);
            var frames=new Sprite[7];
            for(int k=0;k<frames.Length;k++)
            {
                var pose=IdleBody(name,pixels,k,Top("Torso",k)-52);
                frames[k]=Save(pose,name+"_Idle_"+(k+1).ToString("00"));
            }
            return frames;
        }
        static Texture2D IdleBody(string name,Color32[] pixels,int k,int shoulder,bool carrying=false)
        {
            var frame=new Texture2D(96,84,TextureFormat.RGBA32,false);
            var dst=new Color32[pixels.Length];
            bool veteran=name=="Gangrim";
            int wind=new[]{0,1,2,1,0,-1,-1}[k];
            for(int y=0;y<84;y++)
            for(int x=0;x<96;x++)
            {
                // Translate the complete upper body together; absorb the breath in the hem.
                int dy=y<66 ? shoulder : y<72 ? shoulder/2 : 0;
                int dx=0;
                if(veteran && x<36 && y>=51 && y<76)
                {
                    dx=wind*(36-x)/16;
                    dy+=new[]{0,0,-1,-1,-1,0,1}[k]*(36-x)/13;
                }
                if(!veteran && x<42 && y>=42 && y<54 && pixels[(83-y)*96+x].g>pixels[(83-y)*96+x].r+30)
                {
                    dy=shoulder+wind*(42-x)/10;
                    dx=wind*(42-x)/12;
                }

                int sx=x-dx,sy=y-dy;
                if(sx<0 || sx>=96 || sy<0 || sy>=84) continue;
                dst[(83-y)*96+x]=pixels[(83-sy)*96+sx];
            }
            if(carrying) CleanBody(dst);
            frame.SetPixels32(dst);
            frame.Apply();
            return frame;
        }


        // 여러 씬에서 공유하는 플레이어 표식 생성
        static void BuildMarker()
        {
            var t=new Texture2D(11,7,TextureFormat.RGBA32,false);
            for(int y=0;y<7;y++)
            for(int x=0;x<11;x++)
            {
                int d=Math.Abs(x-5);
                t.SetPixel(x,y,d>y+1 ? Color.clear : y>0 && y<6 && d<y ? Color.white : Color.black);
            }
            t.Apply();
            Save(t,"Pointer");
        }


        // 대기 클립과 컨트롤러만 갱신하고 현재 열린 씬 유지
        static void BuildIdleClips()
        {
            Directory.CreateDirectory(Out);
            AssetDatabase.Refresh();
            var src=AssetDatabase.LoadAssetAtPath<AnimationClip>(Ref+"Animations/Idle.anim");
            var binding=AnimationUtility.GetObjectReferenceCurveBindings(src).Single(b=>b.propertyName=="m_Sprite");
            var keys=AnimationUtility.GetObjectReferenceCurve(src,binding);
            if(keys.Length!=7 || src.frameRate!=10) throw new Exception("Unexpected source idle");
            BuildMarker();
            for(int i=0;i<2;i++)
            {
                string n=i==0?"Gangrim":"Ihyeon";
                var frames=UnarmedIdle(n);
                for(int k=0;k<keys.Length;k++)
                    keys[k].value=frames[k];
                var clip=new AnimationClip {name=n+"Idle",frameRate=src.frameRate};
                AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
                var loop=AnimationUtility.GetAnimationClipSettings(clip);
                loop.loopTime=true;
                loop.stopTime=src.length;
                AnimationUtility.SetAnimationClipSettings(clip,loop);
                string path=Out+n+"Idle";
                var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path+".anim");
                if(old){EditorUtility.CopySerialized(clip,old);clip=old;}
                else AssetDatabase.CreateAsset(clip,path+".anim");
                var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(path+".controller");
                if(!ctrl){
                    ctrl=AnimatorController.CreateAnimatorControllerAtPath(path+".controller");
                    ctrl.AddMotion(clip);
                }
            }
            AssetDatabase.SaveAssets();
        }
    }
}
