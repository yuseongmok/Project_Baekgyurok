using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// VillageBattle.cs의 확정 명중을 두 독립 슬롯에 재생한다.
    /// HwandoTraining.cs의 피격 렌더러와 ElementalImpact.cs의 셀 규격을 공유한다.
    /// </summary>
    public sealed partial class HwandoTraining
    {
        // 각 무기마다 평타 3종, 공중 공격, 고유 기술을 한 번만 구워 둔다.
        internal const int ContactMoves = 5;
        const int ContactSize=144, ContactRows=ContactMoves*2+2;
        Texture2D contactAtlas;
        Sprite[,] contacts;


        internal void SetVillageTrailSize()
        {
            foreach(var fighter in fighters)
            {
                fighter.steel.effectSize=1.5f;
                if(fighter.fire!=null)fighter.fire.effectSize=1.5f;
            }
        }

        // 현세 마을 진입 시에만 32 PPU, 30Hz 전용 프레임을 만든다.
        internal void BuildContacts()
        {
            contactAtlas = new Texture2D(ContactSize*ImpactFrames, ContactSize*ContactRows,
                TextureFormat.RGBA32, false) { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
            contacts = new Sprite[ContactRows,ImpactFrames];
            var pixels = new Color32[ContactSize*ContactSize];
            for(int row=0; row<ContactRows; row++)
            for(int frame=0; frame<ImpactFrames; frame++)
            {
                System.Array.Clear(pixels,0,pixels.Length);
                if(row<ContactMoves) CutContact(pixels,row,frame);
                else if(row<ContactMoves*2)PierceContact(pixels,row-ContactMoves,frame);
                else
                {
                    // 회오리와 불길도 32 PPU를 유지한 채 전용 셀에 확장한다.
                    int type=row==ContactMoves*2?WaveHit:RushHit;
                    var original=DrawBurst(type-GustHit,frame);
                    for(int y=0;y<ContactSize;y++)
                    for(int x=0;x<ContactSize;x++)
                        pixels[y*ContactSize+x]=original[y*2/3*ImpactSize+x*2/3];
                }
                contactAtlas.SetPixels32(frame*ContactSize,row*ContactSize,ContactSize,ContactSize,pixels);
            }
            contactAtlas.Apply(false,false);
            for(int row=0; row<ContactRows; row++)
            for(int frame=0; frame<ImpactFrames; frame++)
            {
                var rect = new Rect(frame*ContactSize,row*ContactSize,ContactSize,ContactSize);
                contacts[row,frame]=Sprite.Create(contactAtlas,rect,Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            }
        }


        // 훈련장에는 이 시트가 없다.
        void ReleaseContacts()
        {
            foreach(var material in battleRims)if(material)Object.Destroy(material);
            if(contacts==null)return;
            foreach(var sprite in contacts)if(sprite)Object.Destroy(sprite);
            Object.Destroy(contactAtlas);
            contacts=null;
        }


        // 현재 장비나 현재 몬스터 위치를 다시 읽지 않는다.
        internal void ShowContact(int slot,HitCue hit,int move,float now,float opacity)
        {
            var spark=targets[slot].spark;
            int frame=FloorToInt((now-hit.time)*30);
            spark.enabled=showWake && hit.weight!=HitWeight.None && frame>=0 && frame<ImpactFrames;
            if(!spark.enabled)return;
            spark.sprite=contacts[slot*ContactMoves+move,frame];
            spark.flipX=hit.direction<0;
            spark.color=new Color(1,1,1,(frame<2?.86f:.72f)*opacity);
            spark.sortingOrder=slot==0?7:6;
            spark.transform.position=new Vector3(Round(hit.point.x*32)/32,Round(hit.point.y*32)/32,0);
        }


        // 셀 가장자리와 3타의 낮은 접점에서 지면 아래로 새는 빛을 잘라낸다.
        static void ContactPixel(Color32[] pixels,int x,int y,Color32 color)
        {
            // 적중점은 고정하고 잔광과 파편만 3:2 비율로 정수 격자에 확장한다.
            if(x< -47 || x>47 || y< -19 || y>47)return;
            int u=(48+x)*3/2, v=(48+y)*3/2;
            for(int j=Max(v,72-19);j<(49+y)*3/2;j++)
            for(int i=u;i<(49+x)*3/2;i++)pixels[j*ContactSize+i]=color;
        }


        // 환도: 베기 축의 양끝을 시간차로 벌리고 잔광은 끝으로 보낸다.
        static void CutContact(Color32[] pixels,int move,int frame)
        {
            var ink=PixelSwordTrail.steel;
            float angle=move switch {0=>-.63f,1=>.88f,2=>-1.23f,3=>-.91f,_=>.40f};
            var axis=new Vector2(Cos(angle),Sin(angle));
            var normal=new Vector2(-axis.y,axis.x);
            float strength=move==4?1.4f:move==2?1.18f:1;
            void Mark(float u,float v,int tone)
            {
                var point=u*axis+v*normal;
                ContactPixel(pixels,RoundToInt(point.x),RoundToInt(point.y),ink[tone]);
            }

            // 검은 음영과 붉은 절단 흔적 위로 얇은 백색 검선을 통과시킨다.
            for(int side=-1;side<=1;side+=2)
            {
                float extent=(frame==0?23:frame==1?31:34)*strength*(side<0?.76f:1);
                float gap=frame<2?0:(frame-1)*extent*.26f;
                for(float d=gap;d<extent;d+=.45f)
                {
                    float width=(frame<2?(move==4?2.25f:3.5f):1.2f)*strength*(1-d/extent);
                    Mark(side*d,-width-1,0);
                    if(d>4 && d<extent*.8f)Mark(side*d,width+1,frame<2?7:6);
                    for(float v=-width;v<=width;v+=.45f)
                        Mark(side*d,v,frame<2?Abs(v)<width*.55f?5:3:frame==2?4:2);
                    if(frame<2 && d<extent*.4f)Mark(0,d*side,4);
                }

                // 금속 파편은 절단면을 따라 엇갈려 날아간다.
                for(int n=0;n<5;n++)
                {
                    float u=side*(frame+1)*(2+n*.86f)*strength;
                    float v=(n%2==0?1:-1)*(3+n+frame*(n%3+1))-.18f*frame*frame;
                    for(int j=0;j<8-frame;j++)
                        Mark(u-side*j,v+j*.22f,n==1?6:Max(1,4-frame/2));
                }
            }
        }


        // 죽장창: 불꽃이 뚫고 나오는 축과 양쪽으로 벗겨지는 불길을 분리한다.
        static void PierceContact(Color32[] pixels,int move,int frame)
        {
            var ink=PixelFireTrail.fire;
            float power=move==4?1.36f:move==2?1.16f:1;
            float slope=move==1?.12f:move==3?-.24f:0;
            void Mark(int x,float y,int tone)
            {
                ContactPixel(pixels,x,RoundToInt(y+x*slope),ink[tone]);
            }

            // 첫 두 표본만 뜨거운 중심을 밝히고 세 번째부터 관통 방향으로 비운다.
            int tip=Min(46,RoundToInt((22+frame*8)*power));
            for(int x=frame<2?-9:(frame-1)*10;x<tip;x++)
            {
                float w=(frame<2?6:3)*power*(1-Abs(x)/(float)tip);
                for(int y=-CeilToInt(w);y<=CeilToInt(w);y++)
                {
                    float ratio=Abs(y)/Max(.1f,w);
                    Mark(x,y,frame<2?ratio<.34f?5:ratio<.77f?4:2:ratio<.6f?3:1);
                }
            }

            // 초승달 모양 화염과 뒤로 휘어 올라가는 불씨.
            for(int side=-1;side<=1;side+=2)
            {
                for(int n=0;n<3;n++)
                {
                    float length=power*(16+n*5);
                    for(float t=frame*.16f;t<1;t+=.022f)
                    {
                        int x=RoundToInt(5+frame*3+n*3-length*t*t);
                        float y=side*(3+length*t*.73f)+frame*frame*.26f+n;
                        int width=CeilToInt((1-t)*(4-frame*.5f));
                        for(int j=0;j<width;j++)Mark(x-j,y,j==0 && frame<3?4:j==1?3:1);
                    }
                }
                for(int n=0;n<7;n++)
                {
                    int x=RoundToInt((frame+1)*(1+n*.67f)*power);
                    float y=side*(2+n%3+frame*(1+n%4))+.29f*frame*frame;
                    for(int j=0;j<4-frame/2;j++)Mark(x-j,y-j*.4f,j==0?4:2);
                }
            }
        }
    }
}
