using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // Coordinates are integer pixels from the top left of the 2304 x 360 hall.
    [DisallowMultipleComponent]
    public sealed class HeadquartersAmbience : MonoBehaviour
    {
        sealed class Patch
        {
            readonly int left,top,w,h;
            readonly Color32[] pixels;
            readonly Texture2D texture;
            readonly SpriteRenderer layer;
            public Patch(Transform parent,string label,int x,int y,int width,int height){
                left=x;top=y;w=width;h=height;
                pixels=new Color32[w*h];
                texture=new Texture2D(w,h,TextureFormat.RGBA32,false){
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name=label
                };
                layer=new GameObject(label).AddComponent<SpriteRenderer>();
                layer.transform.SetParent(parent,false);
                layer.transform.localPosition=new Vector3((x+w/2-HeadquartersHall.Width/2)/32f,(180-y-h/2)/32f,0);
                layer.sortingOrder=-4;
                layer.sprite=Sprite.Create(texture,new Rect(0,0,w,h),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            }
            public void Clear()=>System.Array.Clear(pixels,0,pixels.Length);
            public void Dot(int x,int y,int rgb,int alpha=255){
                x-=left;y-=top;
                if((uint)x>=w||(uint)y>=h||alpha<=0)return;
                pixels[(h-1-y)*w+x]=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)Min(alpha,255));
            }
            public void Mist(int x,int y,int rgb,int alpha){
                if((uint)(x-left)<w && (uint)(y-top)<h && pixels[(h-1-y+top)*w+x-left].a<alpha)Dot(x,y,rgb,alpha);
            }
            public void Upload(){texture.SetPixels32(pixels);texture.Apply(false,false);}
            public void Dispose(){
                if(layer){Destroy(layer.sprite);Destroy(layer.gameObject);}
                Destroy(texture);
            }
        }

        [SerializeField] bool nightWorkshops;
        Patch forge,pot;
        int last=-1;
        float elapsed;
        void OnEnable(){
            forge=new Patch(transform,"Hellfire and reflected light",nightWorkshops?368:488,136,nightWorkshops?360:240,160);
            pot=new Patch(transform,"Medicine steam",1714,152,64,nightWorkshops?136:68);
            elapsed=0;last=-1;Draw(0);
        }
        void OnDisable(){
            forge?.Dispose();pot?.Dispose();
            forge=pot=null;
        }
        void Update(){
            elapsed+=Time.deltaTime;
            Draw(nightWorkshops?FloorToInt(Time.time*24):FloorToInt(elapsed*16));
        }
        void Draw(int frame){
            if(frame==last)return;
            last=frame;
            float t=nightWorkshops?frame/24f:frame/16f;
            forge.Clear();pot.Clear();
            float pulse=.55f+.22f*Sin(t*7)+.14f*Sin(t*13.1f)+.09f*Sin(t*24);
            Fire(t,pulse);
            if(nightWorkshops)NightDetails(t,pulse);
            Steam(t);
            forge.Upload();pot.Upload();
        }

        void Fire(float t,float pulse){
            // Quantised light pools, confined to masonry and the walkable stone.
            for(int y=171;y<=293;y++){
                bool floor=y>=284;
                int width=floor?112:76;
                float falloff=floor?(294-y)*.10f:Max(0,1-Abs(y-245)/74f);
                int strength=RoundToInt((floor?118:82)*(.25f+pulse)*falloff);
                if(y==253||y==254||y==262||y==285)strength+=RoundToInt(52*pulse);
                for(int x=-width;x<=width;x++){
                    float u=(float)x/width;
                    int a=(int)(strength*(1-u*u)*(1-u*u));
                    forge.Dot(608+x,y,floor?0xff963b:0xff6519,a/5*5);
                }
            }
            // Rising, laterally curling lobes clipped to the arched opening.
            int radius=nightWorkshops?42:31;
            int spring=nightWorkshops?37:16;
            int baseY=nightWorkshops?249:248;
            for(int h=0;h<=spring+radius;h++){
                float drift=Sin(h*.21f-t*5)*2.6f+Sin(t*3.7f+h*.1f)*1.6f;
                for(int x=-radius;x<=radius;x++){
                    if(h>spring && x*x+(h-spring)*(h-spring)>radius*radius)continue;
                    float u=x+drift;
                    float noise=PerlinNoise(11+u*.108f,25+h*.064f-t*2.1f);
                    float fine=PerlinNoise(50+u*.25f,100+h*.118f-t*3.6f);
                    float heat=31+8*pulse-h-Abs(u)*.58f+36*(noise-.5f)+15*(fine-.5f);
                    if(nightWorkshops){
                        heat+=14+6*pulse-.10f*h+8*Sin(.28f*u+t*4+h*.07f);
                        if(heat < -6)continue;
                    }
                    int c=heat>31?0xfff3ad:heat>23?0xffdf62:heat>14?0xffaf19:
                          heat>6?0xff7410:heat>0?0xe64a0d:heat>-8?0xb32a14:0x821725;
                    forge.Dot(608+x,baseY-h,c);
                }
            }
            for(int i=0;i<21;i++){
                float q=Repeat(t*(.54f+.12f*(i%5))+i*.618034f,1);
                int x=608+RoundToInt(Sin(i*71f)*21+q*(Sin(t*4+i)*7+Cos(i*13)*16));
                int y=244-RoundToInt(q*(52+i%4*14));
                int a=RoundToInt(255*Min(1,(1-q)*4));
                if(i%4==0)forge.Dot(x,y+2,0xff7410,a/2);
                forge.Dot(x,y+1,0xff6c16,a/2);
                forge.Dot(x,y,i%3==0?0xffec89:0xffac26,a);
            }
        }

        void NightDetails(float t,float pulse){
            // The night forge lip, glowing coals and the anvil share a light pulse.
            for(int i=-41;i<=41;i++){
                int y=249-RoundToInt(1.4f+Sin(i*7.3f)+Sin(t*6+i*.3f));
                int a=RoundToInt(151+65*Sin(i*14+t*5)+38*pulse);
                forge.Dot(608+i,y,0xffda62,a);
                forge.Dot(608+i,251,0xff9634,RoundToInt(135*pulse));
            }
            for(int i=0;i<20;i++)forge.Dot(409-i,251,0xffcb55,RoundToInt((20-i)*pulse*10));
            HeadquartersHall.SmithPose(t+.0001f,out int impact);
            if(impact>=0){
                for(int k=0;k<12;k++){
                    int dx=RoundToInt((impact+1)*(k-5.5f)*.52f);
                    int dy=RoundToInt((impact+1)*(1.6f+k%5*.77f)-impact*impact*.49f);
                    if(dy<0)continue;
                    int a=255-26*impact;
                    forge.Dot(395+dx,251-dy,impact<2?0xfff4ba:0xffac31,a);
                    forge.Dot(395+dx,252-dy,0xff5514,a/2);
                }
                if(impact==0)for(int k=-6;k<=6;k++)forge.Dot(395+k,251,0xfff7ce);
            }
            for(int i=0;i<12;i++){
                int x=431+(i*13)%27,y=260+(i*7)%16;
                forge.Dot(x,y,0xff972a,RoundToInt(104+82*Sin(t*5+i)));
            }

            // Simmer just inside the elliptical lip. Bubbles collapse into the steam.
            for(int i=0;i<4;i++){
                float q=Repeat(t*(1.1f+.17f*i)+i*.31f,1);
                int x=1736+i*6+RoundToInt(Sin(i*5+t*3));
                int a=RoundToInt(206*Sin(q*PI));
                pot.Dot(x,216,0xffdf88,a);
                pot.Dot(x+1,216,0xffb847,a);
                if(q>.48f){
                    pot.Dot(x,215,0xfff4bb,a);
                    pot.Dot(x+1,215,0xffdc86,a);
                }
            }
            // Copper underbelly, stone sill and the inside edge of the low arch.
            float coals=.62f+.18f*Sin(t*5.4f)+.13f*Sin(t*12.3f)+.07f*pulse;
            for(int x=-19;x<=19;x++){
                float weight=1-x*x/400f;
                int y=251-RoundToInt(x*x*.009f);
                pot.Mist(1745+x,y,0xff8128,RoundToInt(92*weight*coals));
                pot.Mist(1745+x,y-1,0xffae4b,RoundToInt(54*weight*coals));
                pot.Mist(1745+x,253,0xff6425,RoundToInt(58*weight*coals));
                if(Abs(x)<=11){
                    int arch=279-RoundToInt(Sqrt(144-x*x));
                    pot.Mist(1745+x,arch,0xff5520,RoundToInt(74*weight*coals));
                }
            }
            for(int x=-9;x<=9;x++){
                if((x+9)%5==0)continue;
                int h=RoundToInt(3+2*Sin(x*.63f+t*6)+Sin(x+t*3));
                for(int j=0;j<h;j++)pot.Dot(1745+x,280-j,0xff8a24,185-25*j);
            }
        }

        void Steam(float t){
            for(int i=0;i<3;i++){
                for(int h=0;h<54;h++){
                    float q=h/54f,age=t-h*.044f;
                    float phase=age*3.7f+i*2.1f;
                    float x=1745+(i-1)*4+q*5+(2+q*8)*Sin(phase)+q*4*Sin(phase*1.8f+i);
                    float density=.58f+.42f*Cos(age*4.6f+i*2);
                    if(nightWorkshops){
                        x+=(i-1)*2*Sin(t*2.7f)+q*3*Sin(age*2);
                        density*=.82f+.18f*Sin(t*3-h*.1f);
                    }
                    int a=RoundToInt((i==1?220:148)*(1-q)*(1-q*.55f)*density);
                    int w=RoundToInt((1.6f+3*q)*density);
                    for(int k=-w;k<=w;k++)
                        pot.Mist(RoundToInt(x)+k,(nightWorkshops?215:216)-h,h<8?0xffdda0:0xffebdb,
                            Abs(k)==w?a/2:a);
                }
            }
        }
    }
}

