using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // The court shares the hall's native tile scale. Coordinates are measured
    // from the top left of the 640 x 360 camera, feet on row 284.
    [ExecuteAlways]
    public sealed partial class NightYard : MonoBehaviour
    {
        [SerializeField] Texture2D sky,towers,watch,wood,stores,deck,wind;
        [SerializeField] Transform[] fighters;
        readonly List<Object> owned=new();
        readonly SpriteRenderer[] shade=new SpriteRenderer[2], lights=new SpriteRenderer[2];
        readonly SpriteRenderer[] sparks=new SpriteRenderer[24];
        readonly Transform[] lamps=new Transform[2];
        readonly Texture2D[] flags=new Texture2D[2];
        readonly Color32[] silk=new Color32[51*89];
        Color32[] cloth;
        Transform stage;
        int tick=-1;
        internal float alert;
        [SerializeField] Shader hallRim;
        readonly Material[] rim=new Material[2], original=new Material[2];
        readonly SpriteRenderer[] cast=new SpriteRenderer[2];
        readonly Color32[] clouds=new Color32[92*92];
        Texture2D disc;
        SpriteRenderer skyLayer,west,east,haze;
        int lastDrift=-1;

        internal void Reframe(float cameraX,bool report){
            if(!skyLayer)return;
            float offset=cameraX*32;
            skyLayer.transform.localPosition=At(-18+RoundToInt(offset*.61f),0);
            west.transform.localPosition=At(146+RoundToInt(offset*.29f),149);
            east.transform.localPosition=At(378+RoundToInt(offset*.15f),144);
            Color tone=report?new Color(.68f,.63f,.71f):Color.white;
            skyLayer.color=west.color=east.color=tone;
        }

        void Atmosphere(){
            disc=Canvas(92,92);
            var moon=Tile("Drifting lunar clouds",disc,0,0,92,92,274,14,-23);
            moon.transform.SetParent(skyLayer.transform,true);
            var veil=Canvas(896,52);
            for(int x=0;x<896;x++)for(int y=0;y<52;y++){
                float f=(y-26)/26f;
                float bank=PerlinNoise(x*.011f,y*.066f)+.4f*PerlinNoise(x*.024f,y*.11f);
                veil.SetPixel(x,y,Ink(0xb57596,RoundToInt(72*(1-f*f)*Max(0,bank-.33f))));
            }
            veil.Apply();
            haze=Tile("Valley mist",veil,0,0,896,52,-128,192,-21);
            if(!Application.isPlaying || !hallRim)return;
            for(int i=0;i<2;i++){
                cast[i]=fighters[i].GetComponent<SpriteRenderer>();
                original[i]=cast[i].sharedMaterial;
                rim[i]=new Material(hallRim);
                owned.Add(rim[i]);
                cast[i].sharedMaterial=rim[i];
            }
        }
        static Vector3 At(int x,int y)=>new Vector3(x-320,180-y,0)/32;
        static Color32 Ink(int c,int a=255)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)a);
        Texture2D Canvas(int w,int h){
            var t=new Texture2D(w,h,TextureFormat.RGBA32,false){
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            owned.Add(t);
            return t;
        }

        SpriteRenderer Tile(string label,Texture2D atlas,int sx,int sy,int w,int h,int x,int y,int order,bool flip=false){
            var sprite=Sprite.Create(atlas,new Rect(sx,atlas.height-sy-h,w,h),new Vector2(0,1),32,0,SpriteMeshType.FullRect);
            sprite.hideFlags=HideFlags.HideAndDontSave;
            owned.Add(sprite);
            var go=new GameObject(label){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(stage,false);
            go.transform.localPosition=At(x+(flip?w:0),y);
            var r=go.AddComponent<SpriteRenderer>();
            r.sprite=sprite;r.sortingOrder=order;r.flipX=flip;
            return r;
        }
        void OnEnable(){
            if(!sky || stage)return;
            stage=new GameObject("Moonlit drill court"){hideFlags=HideFlags.DontSave}.transform;
            stage.SetParent(transform,false);
            skyLayer=Tile("Red moon",sky,514,0,676,360,-18,0,-24);
            west=Tile("West beacon",towers,175,145,90,140,146,4+145,-23);
            east=Tile("East watch",watch,1018,138,140,148,378,144,-22);
            // A low gallery beyond the sparring area, with an open sky above.
            for(int x=-34;x<680;x+=52)
                Tile("Balustrade",wood,93,220,52,66,x,215,-19);
            Tile("Stone foundation",deck,1164,281,680,79,-20,276,-9);
            Tile("Foundation depth",deck,1164,344,680,16,-20,355,-9);
            var inlay=BuildGallery();
            Tile("Inlaid beams",inlay,0,0,640,288,0,0,-18);
            var drum=BuildDrum();
            Tile("Military drum",drum,0,0,78,93,31,187,-12);
            Tile("Weapons and archery target",stores,102,172,148,112,482,168,-14,true);
            var mote=Canvas(1,2);
            mote.SetPixel(0,0,Ink(0xf99544));mote.SetPixel(0,1,Ink(0xe35529,105));mote.Apply();
            for(int i=0;i<sparks.Length;i++)
                sparks[i]=Tile("Cinder",mote,0,0,1,2,0,0,-15);
            var shadow=Canvas(38,6);
            for(int x=0;x<38;x++)for(int y=0;y<6;y++){
                float d=Pow((x-18.5f)/19,2)+Pow((y-2.5f)/3,2);
                shadow.SetPixel(x,y,Ink(0x100919,d>1?0:d>.62f?70:150));
            }
            shadow.Apply();
            cloth=wind.GetPixels32();
            for(int i=0;i<2;i++){
                bool right=i==1;
                int pillar=right?523:117,light=right?414:226,flag=right?464:176;
                Tile("Lacquered pier",wood,207,0,164,286,pillar-82,-5,-16,right);
                Tile("Outer pier",wood,212,0,152,286,right?578:-90,-5,-16,right);
                flags[i]=Canvas(51,89);
                Tile("Company colours",flags[i],0,0,51,89,flag-25,53,-13);
                lamps[i]=Tile("Lantern",wind,36,0,17,41,light-8,84,-12).transform;
                lights[i]=Tile("Firelight",wind,0,91,82,100,light-41,54,-11);
                shade[i]=Tile("Contact",shadow,0,0,38,6,0,281,-4);
                Tile("Target footing",shadow,0,0,38,6,i==0?157:445,280,-5);
            }
            Atmosphere();
            Animate(0);
            LateUpdate();
        }

        Texture2D BuildGallery(){
            var t=Canvas(640,288);
            var p=new Color32[640*288];
            void Bar(int x,int y,int w,int h,int color){
                for(int j=Max(0,y);j<Min(288,y+h);j++)
                    for(int i=Max(0,x);i<Min(640,x+w);i++)p[(287-j)*640+i]=Ink(color);
            }
            // A bronze-capped rail, interrupted by small square posts.
            Bar(0,239,640,5,0x261222);Bar(0,239,640,1,0x672432);
            Bar(0,243,640,1,0x140f1d);
            for(int x=-20;x<640;x+=52){
                Bar(x-3,223,7,30,0x251427);Bar(x-2,224,2,24,0x3d1924);
                Bar(x-4,221,9,4,0x2f1521);Bar(x-3,220,7,2,0x65302a);
                Bar(x-1,219,3,1,0xa4542b);
            }
            for(int side=0;side<2;side++){
                int X(int x)=>side==0?x:639-x;
                for(int i=0;i<196;i++){
                    int y=35-RoundToInt(16*Pow(i/195f,4));
                    int x=X(i);
                    Bar(x,0,1,y,0x100c19);
                    Bar(x,y-17,1,11,0x2a101e);Bar(x,y-8,1,3,0x491823);
                    Bar(x,y-6,1,1,0x7e2e26);Bar(x,y-2,1,1,0x371425);
                    if(i%13<4)Bar(x,0,1,y-18,0x1e1020);
                    if(i%13==2)Bar(x,y-19,1,2,0x87382a);
                }
                for(int j=0;j<109;j++){
                    int h=RoundToInt(42*Sin(j*PI/108));
                    Bar(X(166+j),-9+h,2,3,0x170e1d);
                    if(j%4==0)Bar(X(166+j),-9+h,1,1,0x552032);
                }
                int flag=side==0?176:464,lamp=side==0?226:414;
                Bar(flag,22,1,33,0x8b4529);
                Bar(lamp,0,1,88,0x482231);
                Bar(lamp-2,78,5,4,0x1c1020);Bar(lamp-1,81,3,4,0x925135);
            }
            t.SetPixels32(p);t.Apply();return t;
        }

        // Korean barrel drum on a cross-braced trestle, studded hide and twin sticks.
        Texture2D BuildDrum(){
            var t=Canvas(78,93);var p=new Color32[78*93];
            void Dot(int x,int y,int c){if((uint)x<78&&(uint)y<93)p[(92-y)*78+x]=Ink(c);}
            void Line(int x,int y,int u,int v,int width,int c){
                int n=Max(Abs(u-x),Abs(v-y));
                for(int j=0;j<=n;j++)for(int k=0;k<width;k++)
                    Dot(x+RoundToInt((u-x)*j/(float)n)+k,y+RoundToInt((v-y)*j/(float)n),c);
            }
            for(int i=0;i<2;i++){
                int a=i==0?7:58,b=65-a;
                Line(a,90,b,44,8,0x140f1d);Line(a+1,88,b+1,45,5,0x431723);
                Line(a+2,87,b+2,46,1,0x813427);
                Line(a-4,89,a+11,89,1,0x834724);
                for(int j=90;j<93;j++)Line(a-5,j,a+12,j,1,0x221320);
            }
            for(int j=0;j<=11;j++)for(int y=-31;y<=31;y++)for(int x=-31;x<=31;x++){
                int d=x*x+y*y;if(d>961)continue;
                int c=j<11?(d>890?0x20101e:y<-19?0x872724:y<8?0x551222:0x310f20):
                    d>896?0x21111d:d>842?0x863724:d>730?0x401522:d>665?0x9c522b:
                    d>620?0x522221:y<-14?0xb16a3d:y<9?0x995034:0x7e3b2b;
                if(j==11&&d<380){
                    int curve=y+RoundToInt(8*Sin(x*.16f));
                    c=curve<0?0x801626:0x222033;
                }
                if(j==11 && d<620){
                    int grain=(x*17+y*41+x*y*3)&31;
                    int light=(grain<3?5:0)+(y< -11?7:y>10?-10:0);
                    c+=(light<<16)+(light<<8)+light;
                }
                Dot(32+j+x,33+y,c);
            }
            for(int j=0;j<28;j++){
                float a=PI*j/14;int x=43+RoundToInt(28*Cos(a)),y=33+RoundToInt(28*Sin(a));
                Dot(x,y,0xd48b42);Dot(x+1,y,0x914623);Dot(x,y+1,0x602524);
            }
            for(int j=0;j<5;j++)Line(4,65+j,74,65+j,1,j==0?0x91442b:j==1?0x542022:0x23151e);
            Line(9,77,42,54,3,0x25121f);Line(10,76,42,54,1,0xc68342);
            Line(12,81,50,62,3,0x23151e);Line(13,80,50,62,1,0xa85a31);
            t.SetPixels32(p);t.Apply();return t;
        }

        void Animate(float time){
            int drift=FloorToInt(time*3);
            if(drift!=lastDrift){
                HeadquartersHall.DrawMoon(disc,clouds,drift);
                lastDrift=drift;
            }
            haze.transform.localPosition=At(-128+RoundToInt(100*Sin(time*.087f)),192);
            haze.color=new Color(1,1,1,.75f+.23f*Sin(time*.42f));
            for(int i=0;i<sparks.Length;i++){
                float f=Repeat(i*.381966f+time*(.058f+.007f*(i%6)),1);
                int x=RoundToInt(39+i*23+24*f+7*Sin(i+f*6));
                int y=RoundToInt(239-f*(78+i%5*24));
                sparks[i].transform.localPosition=At(x,y);
                sparks[i].color=new Color(1,1,1,.68f*Sin(PI*f));
            }
            for(int i=0;i<2;i++){
                float phase=time*1.65f+i*1.9f;
                System.Array.Clear(silk,0,silk.Length);
                for(int y=0;y<89;y++){
                    float f=Max(0,y-5)/84f;
                    int shift=RoundToInt(f*(4*Sin(phase-f)+1.5f*Sin(phase*2-f*4)));
                    for(int x=0;x<35;x++)silk[(88-y)*51+8+x+shift]=cloth[(191-y)*192+x];
                }
                flags[i].SetPixels32(silk);flags[i].Apply();
                lights[i].color=Color.Lerp(new Color(1,.83f,.72f,.45f+.08f*Sin(phase*2.3f)),
                    new Color(1,.10f,.04f,1),alert);
                lamps[i].GetComponent<SpriteRenderer>().color=Color.Lerp(Color.white,new Color(1,.26f,.15f),alert);
                lamps[i].localPosition=At((i==0?218:406)+RoundToInt(Sin(phase)),84);
            }
        }
        void LateUpdate(){
            if(!stage)return;
            int now=FloorToInt(Time.time*12);
            if(tick!=now){tick=now;Animate(now/12f);}
            for(int i=0;i<2;i++){
                var actor=fighters[i];
                shade[i].enabled=actor && actor.gameObject.activeInHierarchy;
                if(!shade[i].enabled)continue;
                if(rim[i]){
                    float x=actor.position.x*32;
                    float dx=(x<0?-94:94)-x;
                    float side=Clamp(dx/55,-1,1);
                    float glow=.43f*Clamp01(1-Abs(dx)/175)+.12f+.23f*alert;
                    rim[i].SetVector("_Rim",new Vector4(1,.55f-.34f*alert,.29f-.18f*alert,glow));
                    rim[i].SetVector("_Sides",new Vector4(Clamp01(.65f-side),Clamp01(.65f+side),.82f,0));
                }
                shade[i].transform.localPosition=At(301+RoundToInt(actor.position.x*32),281);
                shade[i].color=new Color(1,1,1,1-.64f*Clamp01((actor.position.y+3.25f)/3));
            }
        }
        void OnDisable(){
            lastDrift=-1;
            for(int i=0;i<2;i++)if(cast[i])cast[i].sharedMaterial=original[i];
            if(stage)Release(stage.gameObject);
            foreach(var obj in owned)Release(obj);
            owned.Clear();
        }
        static void Release(Object item){
            if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);
        }
    }
}
