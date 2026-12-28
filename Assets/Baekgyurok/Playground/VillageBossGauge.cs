using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{

    internal sealed class VillageBossGauge
    {
        internal float Health = 1;
        internal void FollowShake(Vector3 offset) => surface.transform.position=Vector3.up*5.5f+offset;
        const int Width=420,Height=42,Inset=68,Length=289,Top=23,Thickness=5;
        readonly Texture2D texture;
        readonly SpriteRenderer surface;
        readonly Color32[] pixels=new Color32[Width*Height];
        readonly Color32[] frame=new Color32[Width*Height];
        int lastFill=-1,lastFlash=-1;
        Color32[] painted;
        // Galmuri11, U+D751 and U+ADC0. See Docs/Art/Conscription/Galmuri/LICENSE.txt.
        static readonly int[] NameRows={
            0x0400,0xffe0,0x4040,0x3f80,0,0xffe0,0,0x7fc0,0x0040,0x0040,0x0040,
            0x7e40,0x0240,0x0240,0x0240,0x0040,0xff40,0x0840,0x0840,0x0840,0x0840,0x0840
        };


        public VillageBossGauge(){
            texture=new Texture2D(Width,Height,TextureFormat.RGBA32,false){
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            surface=new GameObject("Heukgwi - boss health").AddComponent<SpriteRenderer>();
            surface.sprite=Sprite.Create(texture,new Rect(0,0,Width,Height),new Vector2(.5f,1),
                32,0,SpriteMeshType.FullRect);
            surface.sortingOrder=30;
            surface.enabled=false;
            DrawFrame();
            pixels.CopyTo(frame,0);
        }

        static int Index(int x,int y)=>(Height-1-y)*Width+x;

        static bool IsViolet(Color32 c)=>c.b>c.g+35 && c.b>c.r+12;

        void DrawFrame(){
            painted=Resources.Load<Texture2D>("VillageBossGauge").GetPixels32();
            painted.CopyTo(pixels,0);
            // Keep the illustrated claws in front of the liquid, even when nearly empty.
            for(int x=Inset;x<Inset+Length;x++)for(int y=Top;y<Top+Thickness;y++){
                int i=Index(x,y);
                if(IsViolet(painted[i]))pixels[i]=new Color32(31,17,41,255);
            }
            for(int pass=0;pass<2;pass++)
                for(int i=0;i<NameRows.Length;i++)for(int j=0;j<11;j++){
                    if((NameRows[i]&(0x8000>>j))==0)continue;
                    int x=Width/2-13+i/11*15+j,y=6+i%11;
                    if(pass==0){
                        for(int u=-1;u<=1;u++)for(int v=-1;v<=2;v++)
                            pixels[Index(x+u,y+v)]=new Color32(15,8,28,240);
                    }else pixels[Index(x,y)]=i%11<7?new Color32(255,238,215,255):new Color32(227,190,179,255);
                }
        }

        public bool Sample(float roarAge){
            float t=roarAge-1.23f;
            surface.enabled=t>=0;
            if(!surface.enabled)return false;
            float appear=SmoothStep(0,1,t/.26f);
            surface.transform.position=new Vector3(0,(180-4+Round(6*(1-appear)))/32,0);
            surface.color=new Color(1,1,1,appear);
            int fill=t>=1.8f ? RoundToInt(Length*Clamp01(Health)) : RoundToInt(Length*SmoothStep(0,1,InverseLerp(.27f,1.57f,t)));
            int flash=t<1.57f?0:RoundToInt(8*(1-SmoothStep(0,1,(t-1.57f)/.23f)));
            if(fill!=lastFill||flash!=lastFlash){
                lastFill=fill;lastFlash=flash;
                frame.CopyTo(pixels,0);
                for(int x=0;x<fill;x++)for(int y=0;y<Thickness;y++){
                    int i=Index(Inset+x,Top+y);
                    if(!IsViolet(painted[i]))continue;
                    float gleam=fill<Length?Clamp01(1-(fill-x-1)/8f):flash*.07f;
                    pixels[i]=Color32.Lerp(painted[i],new Color32(255,240,255,255),gleam*gleam);
                }
                texture.SetPixels32(pixels);
                texture.Apply(false,false);
            }
            return t>=1.8f;
        }

        public void Release(){
            if(surface){Object.Destroy(surface.sprite);Object.Destroy(surface.gameObject);}
            if(texture)Object.Destroy(texture);
        }
    }
}
