using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        [SerializeField] Texture2D[] practiceSheets;
        [SerializeField] Texture2D tossSheet;
        const float TossMark=52f/32, ReleaseAt=1.72f, CatchAt=2.22f, TossEnd=3.68f;
        readonly Sprite[] toss=new Sprite[40];
        static readonly float[] throwKeys={1.06f,1.21f,1.32f,1.44f,1.52f,1.59f,1.65f,ReleaseAt,1.84f,1.99f,2.13f,2.32f};
        static readonly float[] catchKeys={1.76f,1.88f,1.99f,2.11f,CatchAt,2.28f,2.35f,2.43f,2.55f,2.66f,2.78f,3.04f,3.26f,3.4f,3.53f,TossEnd};

        void ShowToss(float t){
            int g=0,h=0;
            while(g<throwKeys.Length && t>=throwKeys[g])g++;
            while(h<catchKeys.Length && t>=catchKeys[h])h++;
            if(g<throwKeys.Length)actors[0].sprite=toss[g];
            if(h<catchKeys.Length)actors[1].sprite=toss[12+h];
            if(t<ReleaseAt||t>=CatchAt)return;
            // Each flight cell already includes the arc relative to the floor.
            loose.sprite=toss[28+Min(11,FloorToInt(12*(t-ReleaseAt)/(CatchAt-ReleaseAt)))];
            loose.transform.position=new Vector3(0,Floor,0);
            loose.sortingOrder=5;
            loose.enabled=true;
        }
        readonly Sprite[,] practice=new Sprite[2,130];
        SpriteRenderer loose;
        Sprite[] blades;
        Texture2D wood;
        void CreateProps(){
            for(int j=0;j<toss.Length;j++){
                int slot=j<28?j:j+8;
                toss[j]=Sprite.Create(tossSheet,new Rect(slot%12*128,(3-slot/12)*84,128,84),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            }
            for(int i=0;i<2;i++){
                for(int j=0;j<112;j++)practice[i,j]=Sprite.Create(practiceSheets[i],
                    new Rect(j%8*144,j/8*128,144,128),new Vector2(.5f,HwandoTraining.BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                for(int j=0;j<12;j++)practice[i,112+j]=Sprite.Create(practiceSheets[2+i],
                    new Rect(j%4*256,(3+j/4)*128,256,128),new Vector2(HwandoTraining.DrawPivot/256f,.125f),32,0,SpriteMeshType.FullRect);
                for(int j=0;j<6;j++)practice[i,124+j]=Sprite.Create(practiceSheets[4],
                    new Rect(j*96,(1-i)*84,96,84),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            }
            // Pre-rasterized directions for the loose object only. The hands
            // and the armed actor are in their own full-body cels.
            loose=new GameObject("Practice sword").AddComponent<SpriteRenderer>();
            loose.transform.SetParent(runtimeRoot,false);
            blades=new Sprite[16];
            wood=new Texture2D(80*16,80,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            Color32[] sheet=new Color32[80*80*16];
            for(int n=0;n<16;n++){
                float a=n*PI/8;
                for(int y=-39;y<=39;y++)for(int x=-39;x<=39;x++){
                    int v=RoundToInt(y*Cos(a)+x*Sin(a)),u=RoundToInt(x*Cos(a)-y*Sin(a));
                    if(v< -6||v>34||Abs(u)>(v==4?4:v<4||v==34?1:2))continue;
                    int c=v==4?0xc08148:v<4?(u==0?0x944e35:0x391b27):
                        Abs(u)==2?0x381f28:u==-1?0xffcd82:u==0?0xd29351:0x925134;
                    sheet[(40+y)*1280+n*80+40+x]=new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
                }
            }
            wood.SetPixels32(sheet);wood.Apply(false,true);
            for(int n=0;n<16;n++)blades[n]=Sprite.Create(wood,new Rect(n*80,0,80,80),new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
        }
        void FreeBlade(int frame,int x,int y,int layer){
            loose.enabled=true;
            loose.sortingOrder=layer;
            loose.sprite=blades[(frame+32)%16];
            loose.transform.position=new Vector3(x/32f,Floor+y/32f,0);
        }
        void ShowProps(){
            if(!loose)CreateProps();
            loose.enabled=false;
            float t=elapsedLesson;
            for(int i=0;i<2;i++){
                if(!state[i].combat.armed)continue;
                Sprite src=training.CurrentBody(i);
                var rect=src.rect;
                int slot=rect.width==256?112+RoundToInt(rect.x/256)+(RoundToInt(rect.y/128)-3)*4:
                    RoundToInt(rect.x/144)+RoundToInt(rect.y/128)*8;
                if(slot>=0&&slot<124)training.Acting(i,practice[i,slot]);
            }
            if(lesson==Lesson.Pass&&t<TossEnd)ShowToss(t);
            if(lesson==Lesson.Warning&&t>19.42f&&t<24.1f){
                // Hold the guard, then let the recoil settle into the next breath.
                int k=t<22.63f?0:t<22.77f?1:t<23.08f?2:t<23.36f?1:0;
                training.Acting(1,practice[1,40+k]);
            }
            if(lesson!=Lesson.Victory)return;
            if(t<4.94f)training.Acting(0,practice[0,t<.07f?82:t<4.6f?39:t<4.72f?82:t<4.84f?81:80]);
            int hand=Clamp(5-FloorToInt((t-.18f)*10),0,5);
            if(t<.75f)actors[1].sprite=practice[1,124+hand];
            float p=Clamp01(t/.82f);
            int side=winningSide;
            int spin=RoundToInt(20*p);
            int height=RoundToInt(Lerp(28,3,p)+156*p*(1-p));
            if(t>.82f)height+=RoundToInt(4*Sin(Clamp01((t-.82f)/.18f)*PI));
            FreeBlade(side*spin,RoundToInt(state[1].x*32)+side*RoundToInt(Lerp(-12,38,p)),height,5);
        }
        void ReleaseProps(){
            foreach(var s in toss)if(s)Destroy(s);
            if(loose)Destroy(loose.gameObject);
            if(wood)Destroy(wood);
            if(blades!=null)foreach(var s in blades)if(s)Destroy(s);
            foreach(var s in practice)if(s)Destroy(s);
        }
    }
}
