using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Baekgyurok.Playground;

namespace Baekgyurok.Editor
{
    public static partial class BuildTrainingLab
    {
        const string Base="Assets/Baekgyurok/";
        const string Shared=Base+"Playground/Generated/";
        const string Out=Shared+"C56/";

        // Batch rebuild: keep the original shared backdrop, pointer and dash FX.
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
            Build();
            BuildRuns();
            BuildAir();
            BuildDash();
            BuildHwando();
        }
        const string Ref="Assets/DeadRevolver/PixelPrototypePlayerSprites/Art/";
        const string ScenePath="Assets/Scenes/BaekgyurokTraining.unity";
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
        static Sprite Save(Texture2D t,string file,float ppu=32)
        {
            bool shared=file=="Festival" || file=="Pointer" || file.StartsWith("Shade");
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
            imp.spritePixelsPerUnit=ppu;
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

        static SpriteRenderer Make(string name,Sprite sprite,int order,Transform parent=null)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            var sr=go.AddComponent<SpriteRenderer>();
            sr.sprite=sprite;
            sr.sortingOrder=order;
            return sr;
        }
        static Sprite Marker()
        {
            var t=new Texture2D(11,7,TextureFormat.RGBA32,false);
            for(int y=0;y<7;y++)
            for(int x=0;x<11;x++)
            {
                int d=Math.Abs(x-5);
                t.SetPixel(x,y,d>y+1 ? Color.clear : y>0 && y<6 && d<y ? Color.white : Color.black);
            }
            t.Apply();
            return Save(t,"Pointer");
        }
        public static void Build()
        {
            Directory.CreateDirectory(Out);
            AssetDatabase.Refresh();
            var src=AssetDatabase.LoadAssetAtPath<AnimationClip>(Ref+"Animations/Idle.anim");
            var binding=AnimationUtility.GetObjectReferenceCurveBindings(src).Single(b=>b.propertyName=="m_Sprite");
            var keys=AnimationUtility.GetObjectReferenceCurve(src,binding);
            if(keys.Length!=7 || src.frameRate!=10) throw new Exception("Unexpected source idle");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var rig=new GameObject("Training controls", typeof(Fusion.NetworkObject)).AddComponent<TrainingPlayground>();
            rig.view=new GameObject("Main Camera").AddComponent<Camera>();
            rig.view.tag="MainCamera";
            rig.view.orthographic=true;
            rig.view.orthographicSize=5.625f;
            rig.view.transform.position=new Vector3(0,0,-10);
            rig.view.clearFlags=CameraClearFlags.SolidColor;
            rig.view.backgroundColor=Color.black;
            var bg=Read(Base+"Art/FestivalIdle/FestivalConcept.jpg");
            Make("Festival - concept backdrop",Save(bg,"Festival",bg.width/20f),-10).transform.position=new Vector3(0,-5.625f,0);
            var pointer=Marker();
            rig.actors=new SpriteRenderer[2];
            rig.flameRush=new Texture2D[2];
            rig.windStrike=new Texture2D[2];
            rig.drawCut=new Texture2D[2];
            rig.hwando=new Texture2D[2];
            rig.yukmo=new Texture2D[2];
            rig.eunjangdo=new Texture2D[2];
            rig.hosinbu=new Texture2D[2];
            rig.mokgung=new Texture2D[2];
            rig.jukjang=new Texture2D[2];
            rig.markers=new Transform[2];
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
                var actor=rig.actors[i]=Make(n,(Sprite)keys[0].value,2);
                rig.flameRush[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(FlameFolder+n+".png");
                rig.windStrike[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(WindFolder+n+".png");
                rig.drawCut[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(DrawCutFolder+n+".png");
                rig.hwando[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(SwordFolder+n+".png");
                rig.yukmo[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(ClubFolder+n+".png");
                rig.eunjangdo[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(KnifeFolder+n+".png");
                rig.hosinbu[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(CharmFolder+n+".png");
                rig.mokgung[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(BowFolder+n+".png");
                rig.jukjang[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(SpearFolder+n+".png");
                actor.transform.position=new Vector3(i==0?-1.75f:1.75f,-3.25f,0);
                actor.gameObject.AddComponent<Animator>().runtimeAnimatorController=ctrl;
                var mark=Make("P"+(i+1),pointer,5,actor.transform);
                mark.color=i==0?new Color32(255,186,82,255):new Color32(96,229,255,255);
                rig.markers[i]=mark.transform;
                mark.transform.localPosition=new Vector3(0,TrainingPlayground.MarkerHeight,0);
            }
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("Save failed");
            EditorSceneManager.OpenScene(ScenePath);
            var saved=UnityEngine.Object.FindFirstObjectByType<TrainingPlayground>();
            foreach(var actor in saved.actors){
                var clip=actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name==actor.name+"Idle");
                if(!clip.isLooping || Math.Abs(clip.length-.7f)>.001f)throw new Exception("Clip timing "+clip.length);
                for(int i=0;i<7;i++){
                    clip.SampleAnimation(actor.gameObject,i*.1f+.01f);
                    if(!actor.sprite || !actor.sprite.name.EndsWith((i+1).ToString("00"))) throw new Exception("Sprite key "+i);
                }
            }
            Debug.Log("IDLE LAB VERIFIED");
        }
    }
}
