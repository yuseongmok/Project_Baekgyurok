using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Baekgyurok.Playground;

namespace Baekgyurok.Editor
{
    public static class BuildHeadquarters
    {
        const string Art="Assets/Baekgyurok/Art/Headquarters/";
        const string Gen="Assets/Baekgyurok/Playground/Generated/";
        const string Scene="Assets/Scenes/BaekgyurokHeadquarters.unity";
        const int Width=HeadquartersHall.Width,H=360;
        const int SourceLanding=HeadquartersHall.LandingY-HeadquartersHall.CommandOffset,SourceGate=SourceLanding-58;
        static readonly string[] Names={"Sky","Mountains","Guimun","Hanok","Command","Walkway","Rafters"};
        // Only the scenery visible through the courtyard openings moves relative to the floor.
        static readonly float[] Rates={1,.965f,1,1,1,1,1};
        static int Depth(int x,int y){
            int u=x-HeadquartersHall.Pan;
            if(y>=275 && (u<220 || u>=420 || y>=280))return 5;
            if(y<18)return 6;
            if(x>=180 && x<364 && y>=138 && y<189 && (y<165 || x<319))return 1;
            if(y>=146 && y<197 && x>=419 && x<523)return 1;
            if(u<0 || u>=640)return y<175?3:4;
            int side=Math.Min(u,639-u);
            int dx=u-319,dy=y-SourceGate;
            if(dx*dx+dy*dy<=69*69)return 2;
            if(side>=145 && side<265 && y>=102 && y<193 &&
                side+y>263 && !(side>=188 && side<=201 && y<=115)
                && !(side<170 && y>=174) && !(side>=216 && side<=238 && y>=149)
                && !(side>=241 && y>=182))return 1;
            if(y>=175)return 4;
            if(side<119 || side+y<=263 && y>=76)return 3;
            return 0;
        }
        static Color32[][] Split(){
            var tex=new Texture2D(2,2);
            if(!tex.LoadImage(File.ReadAllBytes("Docs/Art/Forge_v02/HallSource.png")) || tex.width!=Width || tex.height!=H)
                throw new IOException("Expected 2304 x 360 headquarters");
            var src=tex.GetPixels32();UnityEngine.Object.DestroyImmediate(tex);
            // Replace only the old disc, keeping overhead cords and surrounding roofs fixed.
            var original=(Color32[])src.Clone();
            for(int x=(Width/2-1)-85;x<=(Width/2-1)+85;x++)for(int y=26;y<=SourceLanding+8;y++){
                int dx=x-(Width/2-1),index=(H-1-y)*Width+x;
                float oldR=Mathf.Sqrt(dx*dx+(y-96)*(y-96));
                float newR=Mathf.Sqrt(dx*dx+(y-SourceGate)*(y-SourceGate));
                if(oldR<85 && newR>66 && Math.Abs(dx)<83){
                    int side=dx<0?-1:1;
                    int sample=(Width/2-1)+side*(77+Math.Abs(dx/5)%5);
                    var sky=original[(H-1-y)*Width+sample];
                    var tint=Color32.Lerp(sky,new Color32(174,33,40,255),.45f*(1-Math.Abs(dx)/83f));
                    src[index]=Color32.Lerp(src[index],tint,Mathf.InverseLerp(85,78,oldR)*Mathf.InverseLerp(83,77,Math.Abs(dx)));
                }
                if(newR<=74){
                    var frame=original[index+(SourceGate-96)*Width];
                    src[index]=Color32.Lerp(src[index],frame,Mathf.InverseLerp(74,67,newR));
                }
            }
            var result=Names.Select(n=>new Color32[Width*H]).ToArray();
            int bleed=Mathf.CeilToInt(HeadquartersHall.Pan*(1-Rates[1]));
            for(int y=0;y<H;y++){
                int row=(H-1-y)*Width;
                for(int x=0;x<Width;x++){
                    int n=Depth(x,y);
                    result[n][row+x]=src[row+x];
                }
                // Fill the concealed margin from the same mountain opening. Never
                // mirror a structural pixel into the moving background.
                for(int x=0;x<Width;x++){
                    if(result[1][row+x].a!=0)continue;
                    for(int d=1;d<=bleed;d++){
                        int dir=x>=d && Depth(x-d,y)==1?-1:x+d<Width && Depth(x+d,y)==1?1:0;
                        if(dir==0)continue;
                        int sample=x+dir*d;
                        for(int j=1;j<d && Depth(sample+dir,y)==1;j++)sample+=dir;
                        result[1][row+x]=src[row+sample];break;
                    }
                }
                for(int x=0;x<Width;x++){
                    int n=Depth(x,y);
                    int visible=6;
                    while(visible>0 && (visible==1 || result[visible][row+x].a==0))visible--;
                    if(visible==0 && result[0][row+x].a==0)visible=1;
                    if(visible!=n || !result[visible][row+x].Equals(src[row+x]))throw new Exception("HQ pixel changed");
                    if(n==1)for(int shift=-bleed;shift<=bleed;shift++)
                        if(result[1][row+x+shift].a!=255)throw new Exception("Missing mountain overscan");
                }
            }
            Debug.Log("HQ full-width mask verified");
            return result;
        }
        static void Stairs(Color32[] pixels){
            const int top=SourceLanding, rise=HeadquartersHall.Rise;
            void Dot(int x,int y,int c){
                pixels[(H-1-y)*Width+Width/2+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            }
            for(int y=top;y<=282;y++){
                int row=(y-top)/rise,k=(y-top)%rise;
                int half=54+(y-top)*42/(282-top);
                for(int x=-half;x<=half;x++){
                    int u=Math.Abs(x),d=half-u;
                    int shade=k==0?0xa56a60:k==1?0x784449:k==2?0x572c39:k==3?0xd59368:k==4?0x3e1e2a:k==8?0x210f21:0x512837;
                    if((u+row%2*14)%29==0 && k!=3)shade=0x391d2a;
                    int border=half*2/5-u;
                    if(border>=0){
                        shade=k==3?0xde5840:k<3?0x992335:k==8?0x420e24:0x70172a;
                        if(border==0 || border==3)shade=k<4?0xffba65:0xad5838;
                        if(border==1 || border==2)shade=0x461528;
                        if(row%3==1 && u+Math.Abs(k-3)==3)shade=0xe17c45;
                    }
                    if(d<10)shade=d==0 || d==9?0x190d1f:d==1?0x8f4137:d<4?0x471624:d==4?0xe49358:d==5?0xffbe73:d==8?0x5a1622:0x99262a;
                    Dot(x,y,shade);
                }
            }
            for(int side=-1;side<=1;side+=2)for(int i=0;i<3;i++){
                int y=top+2+i*38,x=side*(51+i*19);
                for(int h=0;h<=22;h++)for(int u=-7;u<=7;u++){
                    int d=Math.Abs(u);
                    if(d>(h==0||h==2||h==17?7:h>=19?22-h:h>=9?5:4))continue;
                    int c=0x261020;
                    if(h==2 || h==17 || h==20)c=d<5?0xf5ac56:0x934433;
                    if(h>2 && h<9 && d<4)c=u==-3?0xb5533d:0x651b29;
                    if(h>9 && h<16 && d<4)c=d==3?0xff792a:d==2?0xffc252:0xfff3b7;
                    Dot(x+u,y-h,c);
                }
            }
        }

        // Paired command standards and a reading lamp on the registry desk.
        static void CommandDetails(Color32[] pixels){
            void Dot(int x,int y,int c){
                pixels[(H-1-y)*Width+Width/2+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            }
            foreach(int side in new[]{-1,1}){
                int cx=side*196;
                for(int y=0;y<37;y++)for(int x=-9;x<=9;x++){
                    int u=Math.Abs(x);
                    if(y>35-u)continue;
                    int d=u+Math.Abs(y-18);
                    int c=u==9?0x210e21:u==8?0x8a4736:u==7?0xe4a255:
                        y>=33-u?0xd69751:d==6||d<=2?0xffcb70:
                        u<=2?0x9d2231:u<=4?0x7b182c:0x540f23;
                    Dot(cx+x,106+y,c);
                }
                for(int x=-12;x<=12;x++){
                    Dot(cx+x,104,0x351023);
                    Dot(cx+x,105,Math.Abs(x)>=10?0xffcb74:0xb87043);
                    Dot(cx+x,106,0x4f2024);
                }
            }
            for(int y=-10;y<=10;y++)for(int x=-6;x<=6;x++){
                int d=Math.Abs(x),h=Math.Abs(y);
                if(d>4 && h!=7 || h>8 && d>1)continue;
                Dot(208+x,235+y,h==7?0xe19a50:h>=6||d==4?0x331321:
                    d==3||h==5?0xcf4a29:d==2||h==4?0xff9f41:0xffedaf);
            }
        }

        // Reproject the original hall once on the integer grid. The rendered portal
        // stays separate so that the editor preview is never baked into the sky.
        static void Garrison(Color32[][] planes){
            const int center=HeadquartersHall.Pan;
            for(int x=0;x<Width;x++){
                int d=Math.Abs(x-Width/2);
                int shift=d<320?HeadquartersHall.CommandOffset:d<768?9:d<992?10:11;
                for(int y=288;y>=0;y--){
                    int from=y<60?y-y*shift/60:y-shift;
                    if(y>=275+shift && d>=104)from=275+(y-275-shift)*14/(14-shift);
                    foreach(var plane in planes)plane[(H-1-y)*Width+x]=plane[(H-1-from)*Width+x];
                }
            }
            Color32[] LoadArt(string path,int w,int h){
                var t=new Texture2D(2,2);
                if(!t.LoadImage(File.ReadAllBytes("Docs/Art/"+path+".png"))||t.width!=w||t.height!=h)
                    throw new IOException(path);
                var colors=t.GetPixels32();
                UnityEngine.Object.DestroyImmediate(t);
                return colors;
            }
            var front=planes[4];
            void Set(int x,int y,Color32 c){
                int k=(H-1-y)*Width+x;
                if(c.a==0)return;
                front[k]=c;
                planes[5][k]=planes[6][k]=default;
            }
            // Only the approved added pixels. Keep the moving mountain gaps open.
            var before=LoadArt("CourtyardE/Courtyard",Width,H);
            var after=LoadArt("CommandF/Backdrop",640,H);
            for(int y=0;y<H;y++)for(int x=0;x<640;x++){
                var c=after[(H-1-y)*640+x];
                if(!c.Equals(before[(H-1-y)*Width+center+x]))Set(center+x,y,c);
            }
            var crate=LoadArt("CommandF/Supplies",40,23);
            var guard=LoadArt("CommandF/Guard",31,59);
            var banner=LoadArt("CommandF/Banner",41,106);
            void Stamp(Color32[] art,int w,int x,int y,bool flip=false){
                int h=art.Length/w;
                for(int j=0;j<h;j++)for(int i=0;i<w;i++)
                    Set(x+i,y+j,art[(h-1-j)*w+(flip?w-1-i:i)]);
            }
            void Rect(int x,int y,int w,int h,int rgb){
                var c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
                for(int j=0;j<h;j++)for(int i=0;i<w;i++)Set(x+i,y+j,c);
            }
            // Short squad pennants share the command seal. The full standards
            // are reserved for the gate.
            void Pennant(int cx,int top,bool medic=false){
                Rect(cx-13,top,27,3,0x21182e);
                Rect(cx-13,top+1,27,1,0xb56643);
                for(int i=-10;i<=10;i++){
                    int h=39-Math.Abs(i)/2;
                    Rect(cx+i,top+3,1,h,Math.Abs(i)==10?0x191326:Math.Abs(i)==9?0xd98a4a:
                        Math.Abs(i)>=7?(medic?0x08555e:0x76102a):0x21182e);
                    Rect(cx+i,top+h+1,1,1,0xd98a4a);
                }
                for(int j=-5;j<=5;j++)for(int i=-5;i<=5;i++)
                    Set(cx+i,top+20+j,banner[(105-50-j)*41+20+i]);
            }
            Stamp(guard,31,103,225);
            Pennant(270,94);
            Pennant(779,100);
            Stamp(crate,40,703,261);
            Stamp(crate,40,1483,261);
            Stamp(crate,40,1648,261);
            Stamp(crate,40,1648,240);
            Pennant(1590,94);
            Pennant(1802,94,true);
            Stamp(crate,40,1873,262);
            // Jade field dressing case and a pair of bound linen rolls.
            Rect(1886,263,14,18,0x073640);
            Rect(1891,266,4,11,0xe0c4cb);
            Rect(1888,270,10,3,0xe0c4cb);
            for(int i=0;i<2;i++){
                int x=1877+i*15;
                Rect(x,255,15,8,0x21182e);
                Rect(x+1,256,13,6,0xbb96ac);
                Rect(x+2,256,11,2,0xf2e2de);
                Rect(x+6,256,3,6,0x08555e);
            }
            Stamp(guard,31,1950,225,true);
            Debug.Log("Garrison layout applied");
        }


        // Restore the wall and horizontal beam behind the painted steam.
        // The live overlay supplies the new steam and rising embers.
        static void ClearBakedEffects(Color32[] command){
            for(int y=190;y<=216;y++){
                int row=(H-1-y)*Width;
                for(int x=1736;x<=1753;x++){
                    if(y<199 && x<1745)continue;
                    command[row+x]=Color32.Lerp(command[row+1735],command[row+1755],(x-1735)/20f);
                }
            }
            for(int y=191;y<=201;y++){
                int row=(H-1-y)*Width;
                for(int x=580;x<=627;x++){
                    Color32 c=command[row+x];
                    if(c.r>240 && c.g>155 && command[row+x-1].g<110)
                        command[row+x]=command[row+x-1];
                }
            }
        }

        static Texture2D Vista(){
            var source=new Texture2D(2,2);
            if(!source.LoadImage(File.ReadAllBytes(Gen+"Festival.png")))throw new IOException("Festival.png");
            var tile=new Texture2D(128,128,TextureFormat.RGBA32,false);
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                Color c=source.GetPixelBilinear(.793f+(x-64)*.00495f,.616f+(y-64)*.00880f);
                float Q(float v)=>Mathf.Round(v*31)/31;
                tile.SetPixel(x,y,new Color(Q(c.r),Q(c.g),Q(c.b),1));
            }
            string path=Art+"FestivalVista.png";
            File.WriteAllBytes(path,tile.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tile);UnityEngine.Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.isReadable=true;imp.mipmapEnabled=false;imp.filterMode=FilterMode.Point;
            imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Sprite Import(string name,Color32[] pixels){
            string path=Art+name+".png";
            var t=new Texture2D(Width,H,TextureFormat.RGBA32,false);
            t.SetPixels32(pixels);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
            var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);
            settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Center;
            imp.SetTextureSettings(settings);
            imp.maxTextureSize=4096;imp.spritePixelsPerUnit=32;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.wrapMode=TextureWrapMode.Clamp;
            imp.npotScale=TextureImporterNPOTScale.None;imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        static T Load<T>(string name) where T:UnityEngine.Object {
            var a=AssetDatabase.LoadAssetAtPath<T>(Gen+name);
            if(!a)throw new IOException(name);
            return a;
        }
        [MenuItem("Baekgyurok/Rebuild Headquarters scene")]
        public static void Build(){
            if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            Directory.CreateDirectory(Art);
            AssetDatabase.Refresh();
            var data=Split();
            Stairs(data[4]);
            CommandDetails(data[4]);
            Garrison(data);
            ClearBakedEffects(data[4]);
            var sprites=Names.Select((name,n)=>Import(name,data[n])).ToArray();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var hall=new GameObject("Headquarters").AddComponent<HeadquartersHall>();
            hall.gameObject.AddComponent<HeadquartersAmbience>();
            hall.view=new GameObject("Main Camera").AddComponent<Camera>();
            hall.view.tag="MainCamera";hall.view.orthographic=true;hall.view.orthographicSize=5.625f;
            hall.view.transform.position=new Vector3(0,0,-10);hall.view.clearFlags=CameraClearFlags.SolidColor;
            hall.view.backgroundColor=Color.black;hall.view.allowMSAA=false;hall.view.allowHDR=false;
            hall.view.gameObject.AddComponent<AudioListener>();
            SpriteRenderer Make(string name,Sprite sprite,int order,Transform parent){
                var r=new GameObject(name).AddComponent<SpriteRenderer>();
                r.sharedMaterial=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
                if(!r.sharedMaterial)throw new IOException("Sprites-Default.mat");
                r.transform.SetParent(parent,false);r.sprite=sprite;r.sortingOrder=order;return r;
            }
            hall.scroll=Rates;hall.planes=new Transform[Names.Length];
            for(int n=0;n<Names.Length;n++)
                hall.planes[n]=Make(Names[n],sprites[n],n==1?-14:n==6?8:n-12,hall.transform).transform;
            hall.players=new SpriteRenderer[2];hall.markers=new Transform[2];
            hall.smoke=Enumerable.Range(1,11).Select(n=>Load<Sprite>($"ShadeSmoke_{n:00}.png")).ToArray();
            hall.dust=Enumerable.Range(1,7).Select(n=>Load<Sprite>($"ShadeDust_{n:00}.png")).ToArray();
            for(int i=0;i<2;i++){
                string name=i==0?"Gangrim":"Ihyeon";
                var actor=hall.players[i]=Make(name,Load<Sprite>("C56/"+name+"_Idle_01.png"),3-i,hall.transform);
                actor.flipX=i==1;actor.transform.position=new Vector3((i==0?-53:53)/32f,HeadquartersHall.Floor,0);
                actor.gameObject.AddComponent<Animator>().runtimeAnimatorController=Load<RuntimeAnimatorController>("C56/"+name+"Idle.controller");
                var mark=Make("P"+(i+1),Load<Sprite>("Pointer.png"),5,actor.transform);
                mark.color=i==0?new Color32(255,186,82,255):new Color32(96,229,255,255);
                hall.markers[i]=mark.transform;mark.transform.localPosition=Vector3.up*(63/32f);
            }
            Transform Anchor(string name,int x,int y){
                var a=new GameObject(name).transform;a.SetParent(hall.transform,false);
                a.localPosition=new Vector3((x-Width/2)/32f,(180-y)/32f,0);
                return a;
            }
            hall.stations=new[]{
                Anchor("Mucheol - Training yard",251,286),
                Anchor("Cheolsan - Hellfire forge",608,285),
                Anchor("Seogyeom - Registry",900,283),
                Anchor("Taegyeom - Command",1018,283),
                Anchor("Deoksu - Administration",1584,285),
                Anchor("Yeonhwa - Infirmary",1808,285)
            };
            Anchor("Gate approach",1152,289);
            Anchor("Gate landing",1152,HeadquartersHall.LandingY);
            var gate=Make("Guimun - festival reflection",null,-2,hall.transform);
            gate.transform.localPosition=new Vector3(-1/32f,(180-HeadquartersHall.GateY)/32f,0);
            hall.portal=gate.gameObject.AddComponent<GuimunPortal>();
            hall.portal.vista=Vista();
            if(!EditorSceneManager.SaveScene(scene,Scene))throw new IOException(Scene);
            Debug.Log("HQ SAVED");
        }
    }
}
