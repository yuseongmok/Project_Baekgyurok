using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class VillageRite
    {
        const int SoulWidth=180,SoulHeight=160,SoulLeft=330,SoulBottom=300;
        readonly Color32[] soulPixels=new Color32[SoulWidth*SoulHeight];
        readonly Sprite[] reveal=new Sprite[57],revealLight=new Sprite[57];
        SpriteRenderer wisp;
        Texture2D soulMap;

        void BuildSoul(){
            soulMap=new Texture2D(SoulWidth,SoulHeight,TextureFormat.RGBA32,false){
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            wisp=new GameObject("Kim Shin - guiding flame").AddComponent<SpriteRenderer>();
            wisp.sprite=Sprite.Create(soulMap,new Rect(0,0,SoulWidth,SoulHeight),
                Vector2.zero,32,0,SpriteMeshType.FullRect);
            wisp.transform.position=At(SoulLeft,SoulBottom);
            wisp.sortingOrder=2;
            wisp.enabled=false;
        }

        void ReleaseSoul(){
            if(wisp){Destroy(wisp.sprite);Destroy(wisp.gameObject);}
            if(soulMap)Destroy(soulMap);
            foreach(var frame in reveal)if(frame)Destroy(frame);
            foreach(var frame in revealLight)if(frame)Destroy(frame);
        }

        // Reveal the original drawing on its foot pivot without rescaling any texels.
        static Sprite VisibleRows(Sprite original,Sprite[] cache,int rows){
            if(!cache[rows]){
                Rect rect=original.rect;
                rect.height=rows;
                cache[rows]=Sprite.Create(original.texture,rect,new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            }
            return cache[rows];
        }

        void SoulDot(int x,int y,float alpha,bool white=false){
            x-=SoulLeft;
            y=SoulBottom-y-1;
            if((uint)x>=SoulWidth || (uint)y>=SoulHeight || alpha<=0)return;
            int i=y*SoulWidth+x;
            byte a=(byte)RoundToInt(255*Clamp01(alpha));
            if(soulPixels[i].a>=a)return;
            soulPixels[i]=white?new Color32(224,255,255,a):new Color32(76,234,232,a);
        }

        static Vector2 SoulPath(float t,bool fleeing){
            if(fleeing){
                float q=SmoothStep(0,1,InverseLerp(.08f,.41f,t));
                return new Vector2(368+76*q,255-74*q-118*q*(1-q));
            }
            float lift=SmoothStep(0,1,InverseLerp(start[5],start[5]+1.24f,t));
            float move=SmoothStep(0,1,InverseLerp(start[6],start[6]+1.02f,t));
            return new Vector2(465-8*lift-89*move,226-29*lift+85*move-170*move*(1-move)
                +1.6f*Sin(5*t)*(1-move));
        }

        void SampleSoul(MortalVillage scene,float t,float now){
            float age=now-Rupture;
            bool fleeing=age>=0;
            float form=InverseLerp(start[6]+1.02f,start[6]+1.83f,t);
            float vanish=SmoothStep(0,1,InverseLerp(0,.14f,age));
            int rows=RoundToInt(56*form);
            bool visible=rows>0 && vanish<1;
            elder.enabled=elderLight.enabled=scene.soulGlow.enabled=visible;
            if(visible && rows<56){
                elder.sprite=VisibleRows(turn[0],reveal,rows);
                elderLight.sprite=VisibleRows(turnLight[0],revealLight,rows);
            }
            elder.color=elderLight.color=new Color(1,1,1,1-vanish);
            Color aura=scene.soulGlow.color;
            aura.a*=form*(1-vanish);
            scene.soulGlow.color=aura;
            wisp.enabled=fleeing?age<.61f:t>=start[4] && t<start[6]+2.10f;
            if(!wisp.enabled)return;
            System.Array.Clear(soulPixels,0,soulPixels.Length);
            float clock=fleeing?age:t;
            float gather=SmoothStep(0,1,InverseLerp(start[4],start[5]+.24f,t));
            float power=fleeing?1-SmoothStep(0,1,InverseLerp(.41f,.61f,age)):
                gather*(1-SmoothStep(0,1,InverseLerp(.08f,.96f,form)));
            Vector2 centre=SoulPath(clock,fleeing);
            int cx=RoundToInt(centre.x),cy=RoundToInt(centre.y);
            for(int i=1;i<=26;i++){
                float q=i/27f;
                var tail=SoulPath(clock-q*(fleeing?.13f:.29f),fleeing);
                int x=RoundToInt(tail.x+2*q*Sin(i+clock*6)),y=RoundToInt(tail.y);
                for(int j=-2;j<=2;j++)SoulDot(x,y+j,power*(1-q)*(.74f-.16f*Abs(j)));
            }
            for(int y=-21;y<=21;y++)for(int x=-21;x<=21;x++){
                float d=Sqrt(x*x+y*y);
                float glow=Clamp01(1-d/21);
                SoulDot(cx+x,cy+y,power*glow*glow*.7f);
                float u=x-Sin(y*.43f+clock*11)*Clamp01(-y/8f)*2;
                float fire=Abs(u)+Max(y*.95f,-y*.48f);
                if(fire<5+.55f*Sin(clock*15))SoulDot(cx+x,cy+y,power,fire<3);
            }
            for(int i=0;i<48;i++){
                float q=Repeat(i*.618f+clock*.83f,1);
                float a=i*1.73f+clock*(1+i%3*.3f);
                float dx=Cos(a),dy=Sin(a);
                float radius=(1-q)*(fleeing?17:13);
                float x=centre.x+dx*radius,y=centre.y+dy*radius;
                float opacity=power*Sin(PI*q);
                if(fleeing && age<.13f){
                    y+=dy*14*(1-age/.13f);
                }else if(!fleeing && form>0){
                    x=368+dx*(7+10*(1-q));
                    y=285-rows+dy*7*(1-q);
                    opacity=Sin(PI*q)*(1-SmoothStep(0,1,InverseLerp(16.97f,17.25f,t)));
                }else if(!fleeing && t<start[5]){
                    x=465+dx*20*(1-q);
                    y=228-q*11;
                    opacity=Sin(PI*q)*Clamp01((t-start[4])*2);
                }
                SoulDot(RoundToInt(x),RoundToInt(y),opacity,i%3==0);
            }
            soulMap.SetPixels32(soulPixels);
            soulMap.Apply(false,false);
        }
    }
}
