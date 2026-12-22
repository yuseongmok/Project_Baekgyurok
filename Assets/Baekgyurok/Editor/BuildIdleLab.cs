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
    public static partial class BuildIdleLab
    {
        const string Base="Assets/Baekgyurok/";
        const string Out=Base+"Playground/Generated/";
        const string Ref="Assets/DeadRevolver/PixelPrototypePlayerSprites/Art/";
        const string ScenePath="Assets/Scenes/BaekgyurokIdle.unity";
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
            string path=Out+file+".png";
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
        static Sprite Pose(string name, Color32[] pixels,int k,int head,int shoulder)
        {
            var frame=new Texture2D(96,84,TextureFormat.RGBA32,false);
            var dst=new Color32[pixels.Length];
            bool veteran=name=="Gangrim";
            int wind=new[]{0,1,2,1,0,-1,-1}[k];
            for(int y=0;y<84;y++)
            for(int x=0;x<96;x++)
            {
                int dy=y<36 ? head : y<46 ? shoulder : y<55 ? shoulder/2 : 0;
                if(y==36) dy=Math.Min(head,shoulder);
                int dx=0;
                if(veteran && x<36 && y>=45 && y<76)
                {
                    dx=wind*(36-x)/16;
                    dy+=new[]{0,0,-1,-1,-1,0,1}[k]*(36-x)/13;
                }
                if(!veteran && x<42 && y>=32 && y<43)
                {
                    dy=head+wind*(42-x)/10;
                    dx=wind*(42-x)/12;
                }
                if(!veteran && x>=57 && y>=35 && y<49)
                    dy=new[]{0,0,1,1,1,0,0}[k];
                int sx=x-dx,sy=y-dy;
                if(sx<0 || sx>=96 || sy<0 || sy>=84) continue;
                dst[(83-y)*96+x]=pixels[(83-sy)*96+sx];
            }
            frame.SetPixels32(dst);
            frame.Apply();
            return Save(frame,name+"_Idle_"+(k+1).ToString("00"));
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
            var rig=new GameObject("Room controls", typeof(Fusion.NetworkObject)).AddComponent<IdlePlayground>();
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
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            rig.actorPrefabs=new SpriteRenderer[2];
            for(int i=0;i<2;i++)
            {
                string n=i==0?"Gangrim":"Ihyeon";
                var baseTex=Read(Base+"Art/FestivalSturdy/"+n+"_Idle64_01.png");
                var pixels=baseTex.GetPixels32();
                for(int k=0;k<keys.Length;k++)
                    keys[k].value=Pose(n,pixels,k,Top("Head",k)-44,Top("Torso",k)-52);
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
                var actor=Make(n,(Sprite)keys[0].value,2);
                actor.gameObject.AddComponent<Animator>().runtimeAnimatorController=ctrl;
                var mark=Make("P"+(i+1),pointer,5,actor.transform);
                mark.color=i==0?new Color32(255,186,82,255):new Color32(96,229,255,255);
                mark.transform.localPosition=new Vector3(0,2.22f,0);
                var prefab=PrefabUtility.SaveAsPrefabAsset(actor.gameObject,"Assets/Prefabs/"+n+".prefab");
                rig.actorPrefabs[i]=prefab.GetComponent<SpriteRenderer>();
                UnityEngine.Object.DestroyImmediate(actor.gameObject);
            }
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,ScenePath)) throw new Exception("Save failed");
            EditorSceneManager.OpenScene(ScenePath);
            var saved=UnityEngine.Object.FindFirstObjectByType<IdlePlayground>();
            foreach(var prefab in saved.actorPrefabs){
                var actor=UnityEngine.Object.Instantiate(prefab);
                try {
                    var clip=actor.GetComponent<Animator>().runtimeAnimatorController.animationClips.Single(c=>c.name==prefab.name+"Idle");
                    if(!clip.isLooping || Math.Abs(clip.length-.7f)>.001f)throw new Exception("Clip timing "+clip.length);
                    for(int i=0;i<7;i++){
                        clip.SampleAnimation(actor.gameObject,i*.1f+.01f);
                        if(!actor.sprite || !actor.sprite.name.EndsWith((i+1).ToString("00"))) throw new Exception("Sprite key "+i);
                    }
                } finally {
                    UnityEngine.Object.DestroyImmediate(actor.gameObject);
                }
            }
            Debug.Log("IDLE LAB VERIFIED");
        }
    }
}
