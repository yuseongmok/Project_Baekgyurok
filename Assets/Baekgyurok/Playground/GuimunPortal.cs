using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    // World-locked 32 PPU surface. The reflected scene is sampled in integer pixels.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class GuimunPortal : MonoBehaviour
    {
        public Texture2D vista;
        const int Size=192,Half=96;
        Texture2D output;
        Sprite screen;
        Color32[] source;
        readonly Color32[] pixels=new Color32[Size*Size];
        const float OpenSeconds=1.15f, CloseSeconds=.7f, PulseSeconds=.8f;
        float time,step,proximity,pulse,opening;
        public bool IsOpen => opening>=1;
        static readonly Color32 ember=new Color32(252,51,38,255),gold=new Color32(255,177,77,255),
            ivory=new Color32(255,246,208,255),mist=new Color32(146,82,155,255);

        public void ResetGate(){
            time=step=proximity=opening=0;pulse=PulseSeconds;
            if(!screen){
                source=vista.GetPixels32();
                output=new Texture2D(Size,Size,TextureFormat.RGBA32,false){
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
                };
                screen=Sprite.Create(output,new Rect(0,0,Size,Size),new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
                GetComponent<SpriteRenderer>().sprite=screen;
            }
            Paint();
        }
        void OnDestroy(){
            if(screen)Destroy(screen);
            if(output)Destroy(output);
        }
        public void Advance(float a,float b,float dt){
            bool both=a>=1 && b>=1;
            bool wasOpen=IsOpen;
            opening=MoveTowards(opening,both?1:0,dt/(both?OpenSeconds:CloseSeconds));
            proximity=MoveTowards(proximity,Max(a,b),dt*2);
            time+=dt;step+=dt;
            pulse=!both?PulseSeconds:!wasOpen && IsOpen?0:pulse+dt;
            if(step<1f/30)return;
            step%=1f/30;
            Paint();
        }
        void Dot(int x,int y,Color32 c){
            if(Abs(x)<Half && Abs(y)<Half)pixels[(y+Half)*Size+x+Half]=c;
        }
        // Draw one mirrored half in door-local pixels so the fittings move with the wood.
        static Color32 Door(int u,int y,float charge){
            int h=Abs(y), plank=u%12;
            Color32 bronze=new Color32(183,104,46,255), iron=new Color32(41,25,37,255);
            Color32 c=plank==0?iron:plank==1?new Color32(141,53,38,255):
                new Color32((byte)(88+u%7*3),29,32,255);
            if(h>=26 && h<=33){
                c=h==33?bronze:iron;
                int dx=u%12-6,dy=h-30;
                if(dx*dx+dy*dy<=4)c=dy>0?gold:bronze;
            }
            if(u<=4)c=u==4?bronze:iron;
            int diamond=u+h;
            if(diamond<=21){
                c=diamond>=19?bronze:iron;
                if(diamond==15 || diamond<=6)c=Color32.Lerp(ember,ivory,charge);
            }
            if(u<=1)c=Color32.Lerp(bronze,ivory,charge);
            return c;
        }
        public void SampleRite(float age){
            time=age;
            proximity=1;
            opening=Clamp01((age-.65f)/OpenSeconds);
            pulse=IsOpen?age-.65f-OpenSeconds:PulseSeconds;
            Paint(false);
            for(int y=-63;y<=63;y++)for(int x=-63;x<=63;x++){
                float r=Sqrt(x*x+y*y);
                if(r>=56 && r<=63)
                    Dot(x,y,r<57||r>62?gold:r>59&&r<61?new Color32(166,79,38,255):new Color32(69,23,38,255));
            }
            output.SetPixels32(pixels);
            output.Apply(false);
        }

        void Paint(bool upload=true){
            System.Array.Clear(pixels,0,pixels.Length);
            float t=time,calm=1-proximity;
            float charge=SmoothStep(0,1,opening/.2f);
            int gap=RoundToInt(53*SmoothStep(0,1,(opening-.2f)/.8f));
            for(int y=-74;y<=74;y++){
                float ripple=Sin(y*.27f+t*3)*1.35f+Sin(y*.086f-t*2.4f)*2;
                for(int x=-74;x<=74;x++){
                    float r=Sqrt(x*x+y*y);
                    if(r>74)continue;
                    if(r<56){
                        int uDoor=Abs(x)-gap;
                        if(r<53 && uDoor>=0){
                            Dot(x,y,Door(uDoor,y,charge));
                            continue;
                        }
                        float rim=Clamp01((r-38)/18);
                        float flow=Sin(.40f*r-t*4+y*.08f);
                        int u=RoundToInt(64+x+ripple*(.12f+calm*.74f)+rim*flow*3);
                        int v=RoundToInt(64+y+rim*Cos(.24f*x+t*3)*2+calm*Sin(.1f*x+t));
                        var c=source[v*128+u];
                        c=Color32.Lerp(c,mist,calm*(.21f+.07f*flow));
                        c=Color32.Lerp(c,ember,rim*rim*.79f);
                        if(gap<53 && uDoor<0 && uDoor>=-5)
                            c=Color32.Lerp(c,gold,(6+uDoor)*.14f);
                        if(r>52+flow)c=Color32.Lerp(c,r>54?ivory:gold,.84f);
                        Dot(x,y,c);
                    }else if(r>63){
                        float glow=Clamp01((74-r)/11);
                        Dot(x,y,new Color32(255,68,37,(byte)(glow*glow*(74+25*Sin(3*t)+proximity*46))));
                    }
                }
            }
            // Thin counter-rotating bands leave the four bronze clasps exposed.
            for(int i=0;i<6;i++){
                float a=i*PI/3+t*(i%2==0?.65f:-.45f);
                for(int n=0;n<52;n++){
                    float angle=a+n*.014f;
                    float r=(i%2==0?50:67)+1.5f*Sin(angle*4-t*2);
                    var c=n>43?ivory:n>24?gold:ember;
                    c.a=(byte)(50+4*n);
                    Dot(RoundToInt(Cos(angle)*r),RoundToInt(Sin(angle)*r),c);
                }
            }
            for(int i=0;i<48;i++){
                float q=Repeat(i*.618034f+t*(.21f+.04f*(i%5)),1);
                float a=i*2.4f+q*1.8f;
                float r=84-q*37;
                int x=RoundToInt(r*Cos(a)),y=RoundToInt(r*Sin(a));
                var c=i%3==0?ivory:gold;c.a=(byte)(255*Sin(PI*q));
                Dot(x,y,c);
                if(i%4==0){Dot(x,y+1,c);Dot(x,y-1,c);Dot(x+1,y,c);Dot(x-1,y,c);}
            }
            if(pulse<PulseSeconds){
                float q=pulse/PulseSeconds,r=52+39*(2*q-q*q);
                var c=ivory;c.a=(byte)(255*(1-q));
                for(int i=0;i<720;i++)Dot(RoundToInt(r*Cos(i*PI/360)),RoundToInt(r*Sin(i*PI/360)),c);
            }
            if(!upload)return;
            output.SetPixels32(pixels);output.Apply(false,false);
        }
    }
}
