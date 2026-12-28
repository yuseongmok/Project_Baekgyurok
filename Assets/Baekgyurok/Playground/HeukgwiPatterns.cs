using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public enum HeukgwiMove { Rake, Slam, Slash, Barrage }

    // 판정과 표시가 같은 전투 시각과 발사 지점을 참조한다.
    static class HeukgwiTiming
    {
        public const float Leap=.42f, Apex=.78f, Drop=.90f, Land=1.15f, Rake=.75f, Howl=1.50f;
        public const float Interval=1.32f, Launch=.80f, Lock=.39f, Signal=.30f;
        public static float Release(HeukgwiMove move)=>move switch
        {
            HeukgwiMove.Rake=>Rake,
            HeukgwiMove.Slam=>Land,
            HeukgwiMove.Slash=>Launch,
            _=>Howl+Launch
        };
        public static float Last(HeukgwiMove move)=>Release(move)+(move==HeukgwiMove.Barrage?2*Interval:0);
        public static float Active(HeukgwiMove move)=>move switch
        {
            HeukgwiMove.Rake=>.12f,
            HeukgwiMove.Slam=>.14f,
            HeukgwiMove.Slash=>1.13f,
            _=>.90f
        };
        public static float Rest(HeukgwiMove move)=>Last(move)+(move switch
        {
            HeukgwiMove.Rake=>.77f,
            HeukgwiMove.Slam=>1.10f,
            HeukgwiMove.Slash=>Active(move),
            _=>1.8f
        });

        // 앞 파동이 맵 끝을 통과한 뒤에만 다음 예고로 전환한다.
        public static float Age(TrainingPlayground.Encounter f)
        {
            float age=f.phase-Release(f.pattern);
            if(f.pattern==HeukgwiMove.Barrage)
                for(int i=0;i<2 && age>=Interval-Lock;i++)age-=Interval;
            return age;
        }
        // 다음 발의 조준이 잠기는 순간에 모션과 음색도 같이 전환한다.
        public static int BarrageShot(TrainingPlayground.Encounter f)
        {
            if(f.pattern!=HeukgwiMove.Barrage)return 0;
            if(Finale(f))return 3;
            return f.phase>=Release(f.pattern)+Interval-Lock?2:1;
        }

        public static bool Finale(TrainingPlayground.Encounter f)=>
            f.pattern==HeukgwiMove.Barrage && f.phase>=Last(f.pattern)-Lock;
        public static bool Committed(TrainingPlayground.Encounter f)=>f.phase>=.18f && f.phase<Last(f.pattern)+.35f;
        public static float Front(float age,bool empowered)=>.48f+Max(0,age)*(empowered?19:15);
        public static float Flight(float time)
        {
            float u=InverseLerp(Leap,Apex,time);
            return 1-(1-u)*(1-u);
        }
        public static int Height(float time)
        {
            float drop=InverseLerp(Drop,Land,time);
            return RoundToInt(58*Flight(time)*(1-drop*drop));
        }
    }

    public sealed partial class TrainingPlayground
    {
        void AimClaws(bool far)
        {
            float a=Abs(state[0].x-fight.x), b=Abs(state[1].x-fight.x);
            int target=state[0].combat.fighter.Down || (!state[1].combat.fighter.Down && (far?b>a:b<a))?1:0;
            float distance=state[target].x-fight.x;
            fight.dir=distance>0?1:-1;
            fight.origin=fight.x;
            float reach=fight.pattern==HeukgwiMove.Slam?10:.78f;
            float gap=fight.pattern==HeukgwiMove.Slam?.28f:1.25f;
            fight.target=Clamp(fight.x+fight.dir*Clamp(Abs(distance)-gap,0,reach),-8,8);
            fight.struck=0;
        }

        void AttackParty(float dt)
        {
            float before=fight.phase;
            float t=fight.phase+=dt;
            if(t<0)return;
            var move=fight.pattern;
            bool barrage=move==HeukgwiMove.Barrage;
            if(before<0)AimClaws(move==HeukgwiMove.Slam || move==HeukgwiMove.Slash);
            float release=HeukgwiTiming.Release(move);
            if(move==HeukgwiMove.Rake)
                fight.x=SmoothStep(fight.origin,fight.target,InverseLerp(release-.10f,release+.035f,t));
            else if(move==HeukgwiMove.Slam)
                fight.x=Lerp(fight.origin,fight.target,HeukgwiTiming.Flight(t));
            else if(barrage)
            {
                // 한 발이 전장을 완전히 벗어난 후에만 다음 발의 방향을 고정한다.
                for(int j=0;j<3;j++)
                {
                    float lockAt=release+j*HeukgwiTiming.Interval-HeukgwiTiming.Lock;
                    if(before<lockAt && t>=lockAt)AimClaws(j!=1);
                }
            }
            float age=HeukgwiTiming.Age(fight);
            if(age>=0 && age<HeukgwiTiming.Active(move))
            {
                Claw(0,ref fight.first,age,dt);
                Claw(1,ref fight.second,age,dt);
            }
            if(t<HeukgwiTiming.Rest(move))return;
            fight.pattern=(HeukgwiMove)(((int)move+1)%4);
            fight.phase=training.Models[0].Health<heukgwiHealth*.5f?-.18f:-.42f;
        }
    }

    public sealed partial class VillageRite
    {
        const int LinkStart=20, SlamStart=36, VolleyStart=45, VolleyCount=12;
        readonly Sprite[] attackFrames=new Sprite[VolleyStart+VolleyCount];
        readonly Vector2Int[] attackEyes=new Vector2Int[VolleyStart+VolleyCount];
        readonly Color32[][] clawInk=new Color32[4][];

        SpriteRenderer roarLayer;
        Texture2D roarMap;
        readonly Color32[] pressurePixels=new Color32[CutWidth*CutHeight*9/4];

        void ReleaseClaws()
        {
            foreach(var s in attackFrames)if(s)Destroy(s);
            if(roarLayer)
            {
                Destroy(roarLayer.sprite);
                Destroy(roarLayer.gameObject);
            }
            if(roarMap)Destroy(roarMap);
        }

        void LoadClaws()
        {
            roarLayer=new GameObject("Heukgwi pressure").AddComponent<SpriteRenderer>();
            roarLayer.transform.SetParent(cutLayer.transform.parent,false);
            roarLayer.enabled=false;
            roarLayer.sortingOrder=-1;
            roarMap=new Texture2D(CutWidth*3/2,CutHeight*3/2,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            roarLayer.sprite=Sprite.Create(roarMap,new Rect(0,0,roarMap.width,roarMap.height),
                Vector2.zero,32,0,SpriteMeshType.FullRect);
            var sheet=Resources.Load<Texture2D>("VillageClaws");
            var accents=Resources.Load<Texture2D>("VillageClawAccents");
            var links=Resources.Load<Texture2D>("VillageClawLinks");
            var slam=Resources.Load<Texture2D>("VillageSlam");
            var volley=Resources.Load<Texture2D>("VillageBarrage");
            for(int i=0;i<attackFrames.Length;i++)
            {
                var source=i>=VolleyStart?volley:i>=SlamStart?slam:i>=LinkStart?links:i<12?sheet:accents;
                int slot=i>=VolleyStart?i-VolleyStart:i>=SlamStart?i-SlamStart:i>=LinkStart?i-LinkStart:i%12;
                int columns=source.width/192;
                int row=source.height/144-1-slot/columns;
                var cell=new Rect(slot%columns*192,row*144,192,144);
                attackFrames[i]=Sprite.Create(source,cell,new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
                attackFrames[i].name="HeukgwiAttack"+i;
                // 원화에서 붉은 눈을 찾아 섬광 중심을 정한다.
                var pixels=source.GetPixels((int)cell.x,(int)cell.y,192,144);
                int count=0,x=0,y=0;
                for(int j=0;j<pixels.Length;j++)
                {
                    Color32 c=pixels[j];
                    if(c.a<128 || c.r<210 || c.b>100)continue;
                    x+=j%192-96;
                    y+=j/192;
                    count++;
                }
                if(count>0)attackEyes[i]=new Vector2Int(x/count,y/count);
            }
            var atlas=accents.GetPixels32();
            for(int i=0;i<4;i++)
            {
                clawInk[i]=new Color32[192*144];
                for(int y=0;y<144;y++)
                    System.Array.Copy(atlas,y*accents.width+i*192,clawInk[i],y*192,192);
            }
        }

        static bool WarningFlash(TrainingPlayground.Encounter f)
        {
            float age=HeukgwiTiming.Age(f);
            return f.phase>=0 && age>=-.09f && age<0;
        }

        // 각 키는 완성된 전신 한 장이다. 공격 시각을 공유해 스냅샷을 건너뛰어도
        // 별도 애니메이션 타이머 없이 같은 자세와 눈 신호를 복원한다.
        // 0~11 기본, 12~19 강조, 20~35 연결, 36~44 내리찍기, 45~56 연격. 포효 전용 시트는 별도 참조한다.
        static readonly (float start,int pose)[] rakeKeys=
        {
            (-.75f,0),(-.65f,20),(-.54f,12),(-.42f,1),(-.13f,21),(-.055f,13),
            (0,2),(.05f,22),(.105f,3),(.22f,23),(.32f,14),(.41f,27),(.51f,4),(.6f,31)
        };

        // 내리찍기는 도약, 정점, 낙하, 착지 시각을 기준으로 한다.
        static readonly (float start,int pose)[] slamKeys=
        {
            (0,31),(.09f,4),(.20f,36),(HeukgwiTiming.Leap-.08f,24),
            (HeukgwiTiming.Leap,37),(.51f,25),(.60f,38),
            (HeukgwiTiming.Apex-.07f,39),(HeukgwiTiming.Drop+.02f,40),
            (HeukgwiTiming.Land-.13f,41),(HeukgwiTiming.Land,42),
            (HeukgwiTiming.Land+.05f,43),(HeukgwiTiming.Land+.26f,44),
            (HeukgwiTiming.Land+.40f,26),(HeukgwiTiming.Land+.56f,27),
            (HeukgwiTiming.Land+.68f,4),(HeukgwiTiming.Land+.79f,31)
        };

        // 재장전 때는 뒤로 쏠린 무게를 되받아 다음 공격의 어깨 회전으로 연결한다.
        static readonly (float start,int pose)[] castKeys=
        {
            (-.80f,0),(-.66f,8),(-.49f,28),(-.36f,18),(-.22f,29),(-.14f,9),
            (-.05f,30),(0,10),(.105f,30),(.17f,11),(.25f,31),(.38f,0),(.52f,28)
        };

        // 앞팔을 내리긋고 반대 팔을 아래에서 올린다. 51번은 앞팔이 겹쳐 제외했다.
        static readonly (float start,int pose)[] overhandKeys=
        {
            (-.8f,31),(-.64f,45),(-.45f,20),(-.33f,46),(-.055f,21),
            (0,47),(.105f,48),(.26f,23),(.39f,27),(.53f,45),(.72f,49)
        };
        static readonly (float start,int pose)[] underhandKeys=
        {
            (-.39f,49),(-.28f,50),(0,52),(.17f,49),(.32f,45),(.50f,53),(.79f,54)
        };
        static readonly (float start,int pose)[] spentKeys=
        {
            (-.39f,54),(0,55),(.19f,56),(.38f,23),(.50f,34),(.62f,17),(.78f,35),
            (1.12f,17),(1.26f,34),(1.37f,27),(1.47f,4),(1.58f,31)
        };

        Sprite SampleAttack((float start,int pose)[] keys,float time)
        {
            int i=keys.Length-1;
            while(i>0 && time<keys[i].start)i--;
            return attackFrames[keys[i].pose];
        }

        Sprite AttackPose(TrainingPlayground.Encounter f,Sprite idle)
        {
            float t=f.phase;
            if(t<0 || f.result!=0)return idle;
            float a=HeukgwiTiming.Age(f);
            switch(f.pattern)
            {
                case HeukgwiMove.Rake:
                    return a<.70f?SampleAttack(rakeKeys,a):idle;
                case HeukgwiMove.Slam:
                    return a<.94f?SampleAttack(slamKeys,t):idle;
                case HeukgwiMove.Barrage when t<HeukgwiTiming.Howl:
                    if(t<.22f)return roar[t<.12f?1:2];
                    if(t<.37f)return attackFrames[32];
                    if(t<.54f)return roar[3];
                    if(t<1.04f)return roar[4];
                    if(t<1.14f)return roar[3];
                    if(t<1.25f)return attackFrames[33];
                    if(t<1.36f)return attackFrames[32];
                    return roar[5];
                case HeukgwiMove.Barrage:
                    if(a>=1.71f)return idle;
                    int shot=HeukgwiTiming.BarrageShot(f);
                    return SampleAttack(shot==1?overhandKeys:shot==2?underhandKeys:spentKeys,a);
                default:
                    return a>=.52f?idle:SampleAttack(castKeys,a);
            }
        }

        Vector3 signalPosition;
        bool signalActive;
        internal bool SignalNear(Vector3 marker)=>signalActive &&
            Abs(marker.x-signalPosition.x)<.50f && Abs(marker.y-signalPosition.y)<.31f;

        void SignalEyes(int x,int dir,float age)
        {
            int index=System.Array.IndexOf(attackFrames,fiend.sprite);
            if(index<0)return;
            var eye=attackEyes[index];
            signalActive=true;
            signalPosition=fiend.transform.position+new Vector3(-dir*eye.x,eye.y+1)/32;
            int cx=x-dir*eye.x, cy=288-eye.y-RoundToInt((fiend.transform.position.y-At(320,289).y)*32);
            float p=1+age/HeukgwiTiming.Signal;
            // 선행 점광이 번진 뒤 접촉 0.13초 전에 가장 밝아진다.
            float intensity=Clamp01(1-Abs(p-.57f)*1.75f);
            int width=5+RoundToInt(37*intensity);
            for(int u=-7;u<=7;u++)
            for(int v=-4;v<=4;v++)
            {
                float light=1-u*u/50f-v*v/20f;
                if(light>0)Fleck(cx+u,cy+v,new Color32(255,9,30,(byte)(200*light*intensity)));
            }
            for(int j=-width;j<=width;j++)
            {
                float falloff=1-Abs(j)/(float)width;
                Fleck(cx+j,cy,new Color32(255,47,51,(byte)(250*falloff*intensity)));
                if(Abs(j)<6)Fleck(cx,cy+j,new Color32(255,70,65,(byte)(130*falloff)));
            }
            int core=1+RoundToInt(5*intensity);
            for(int j=-core;j<=core;j++)Fleck(cx+j,cy,new Color32(255,(byte)(80+165*intensity),144,255));
            for(int j=0;j<10;j++)
            {
                float angle=j*2.4f;
                float r=3+24*Repeat(j*.213f-p,1);
                Fleck(cx+RoundToInt(Cos(angle)*r),cy+RoundToInt(Sin(angle)*r),
                    new Color32(255,71,88,(byte)(255-7*r)));
            }
        }

        void StampClaw(int frame,int x,int y,int dir,float opacity,bool giant=false)
        {
            var ink=clawInk[frame];
            for(int i=0;i<ink.Length;i++)
            {
                var c=ink[i];
                if(c.a==0)continue;
                if(frame==0 && c.r>128)
                {
                    c.g=(byte)Min(204,c.g+(c.r-128)*.82f);
                    c.r=(byte)Min(255,c.r*1.28f);
                }
                c.a=(byte)(c.a*opacity);
                // 칼날의 앞쪽은 고정하고 실제 높이를 넘는 잔광은 흐리게 처리한다.
                int dx=i%192-96, h=i/192;
                int pivot=frame==0?-36:frame==1?-41:frame==2?-39:0;
                float scale=giant?1.9f:1.5f;
                int u=FloorToInt((dx-pivot)*scale)+pivot;
                int end=FloorToInt((dx+1-pivot)*scale)+pivot;
                int v=FloorToInt(h*scale);
                int top=frame==0?72:frame==1?(giant?113:88):frame==2?110:92;
                if(v>top-8)c.a=(byte)(c.a*Lerp(1,.18f,InverseLerp(top-8,top+18,v)));
                for(int j=v;j<FloorToInt((h+1)*scale);j++)
                for(int k=u;k<end;k++)Fleck(x-dir*k,y-j,c);
            }
        }

        void DrawClaws(TrainingPlayground.Encounter f)
        {
            cutLayer.enabled=false;
            signalActive=false;
            roarLayer.enabled=false;
            if(f.phase<0 || f.result!=0)return;
            int x=320+RoundToInt(f.x*32);
            int dir=f.dir;
            float age=HeukgwiTiming.Age(f);
            bool strong=f.pattern==HeukgwiMove.Barrage;
            System.Array.Clear(cutPixels,0,cutPixels.Length);
            // 연격의 파동은 뻗은 손 뒤에서 출발해 팔의 교대가 보이도록 한다.
            cutLayer.sortingOrder=age<0?12:strong?-1:6;
            if(f.pattern==HeukgwiMove.Slam)
            {
                int height=HeukgwiTiming.Height(f.phase);
                fiend.transform.position=At(x,289-height);
                int landing=320+RoundToInt(f.target*32)+dir*18;
                if(age<0)
                {
                    float q=InverseLerp(0,HeukgwiTiming.Drop,f.phase);
                    for(int j=-67;j<=67;j++)
                    {
                        int h=Abs(j);
                        Fleck(336+j,288,new Color32(255,70,57,(byte)(100+140*q)));
                        for(int v=1;v<=5;v++)
                            Fleck(336+j,288-v,new Color32(255,28,47,(byte)((6-v)*25)));
                        if(h>=64)Fleck(336+j,284-(67-h)*2,new Color32(255,176,107,240));
                        if(h>60 || h==RoundToInt(67*(1-q)))Fleck(336+j,287,new Color32(255,194,125,240));
                    }
                    if(f.phase>=HeukgwiTiming.Drop)
                        for(int i=0;i<11;i++)
                        {
                            int u=336+x-landing+i*7-35;
                            int start=259-height-i*11%35;
                            for(int j=0;j<31;j++)Fleck(u,start-j,new Color32(218,138,174,(byte)(136-4*j)));
                        }
                }
                else if(age<.72f)
                {
                    if(age<.26f)
                    {
                        float opacity=.31f*(1-age/.26f);
                        StampClaw(3,386,289,-1,opacity);
                        StampClaw(3,286,289,1,opacity);
                    }
                    SlamDebris(age);
                    StoneBurst(age);
                    // 착지점에서 돌바닥을 따라 번지는 균열
                    for(int side=-1;side<=1;side+=2)
                    for(int j=0;j<Min(64,FloorToInt(age*720));j++)
                    {
                        int u=336+side*j;
                        int v=290+(j/6*13+j/9*5+(side+1))%4;
                        Fleck(u,v,new Color32(30,10,29,(byte)(245*(1-age/.72f))));
                        if(age<.34f)Fleck(u,v-1,new Color32(255,63,76,(byte)(235*(1-age/.34f))));
                    }
                    for(int i=0;i<2;i++)
                    for(int j=0;j<62;j++)
                    {
                        int u=336+(i==0?1:-1)*(j+RoundToInt(87*age));
                        int y=288-RoundToInt((1-age)*5*Abs(Sin(j*.15f)));
                        Fleck(u,y,new Color32(255,160,139,(byte)(200*(1-age/.72f))));
                    }
                }
                else return;
                x=landing;
            }
            else if(strong && f.phase<HeukgwiTiming.Howl)
            {
                if(f.phase<.37f)return;
                RoarPressure(f.phase-.37f);
                // 포효의 중심은 (356,238). 지면 밑으로 넘친 먼지는 감쇠한다.
                int bottom=238+(CutBottom-238)*3/2;
                roarLayer.transform.position=At(x-(356-CutLeft)*3/2,bottom);
                for(int v=0;v<roarMap.height;v++)
                {
                    float fade=Clamp01((v-bottom+318)/23f);
                    int source=v*2/3*CutWidth;
                    for(int u=0;u<roarMap.width;u++)
                    {
                        var c=cutPixels[source+u*2/3];
                        c.a=(byte)(c.a*fade);
                        pressurePixels[v*roarMap.width+u]=c;
                    }
                }
                roarMap.SetPixels32(pressurePixels);
                roarMap.Apply(false,false);
                roarLayer.enabled=true;
                return;
            }
            else
            {
                bool rake=f.pattern==HeukgwiMove.Rake;
                if(age<-HeukgwiTiming.Lock || age>(rake?.28f:HeukgwiTiming.Active(f.pattern)))return;
                int shot=HeukgwiTiming.BarrageShot(f);
                if(age<0 && strong)
                {
                    // 양손이 모이는 위치로 두 가닥이 수렴한다. 눈의 회피 신호는 마지막에 그린다.
                    float p=InverseLerp(-HeukgwiTiming.Lock,0,age);
                    int cx=336+dir*(shot==3?40:shot==2?48:25);
                    int cy=shot==3?233:shot==2?255:192;
                    for(int i=0;i<(shot==3?42:16);i++)
                    {
                        float q=Repeat(i*.317f-p*1.3f,1);
                        float angle=i*2.4f+p*(shot==2?-2:2);
                        int r=RoundToInt(q*(shot==3?34:20));
                        int u=cx+RoundToInt(r*Cos(angle));
                        int v=cy+RoundToInt(r*Sin(angle));
                        Fleck(u,v,new Color32(255,59,78,(byte)(240-170*q)));
                    }
                    if(shot==3)
                    {
                        for(int side=-1;side<=1;side+=2)
                        for(int j=0;j<32;j++)
                        {
                            float q=j/32f;
                            int u=cx+side*RoundToInt((1-q)*(26-14*p));
                            int v=cy+side*RoundToInt((1-q)*(16-10*p)+3*Sin(q*6+p*5));
                            Fleck(u,v,new Color32(255,(byte)(54+160*q),119,(byte)(128+120*q)));
                        }
                    }
                }
                else if(age<0)
                {
                    int cx=336+dir*(rake?29:age<-.14f?-54:-40);
                    int cy=rake?185:age<-.14f?217:190;
                    for(int j=0;j<18;j++)
                    {
                        float r=2+Repeat(j*.293f-age*3,1)*23;
                        int u=cx+RoundToInt(Cos(j*2.4f)*r);
                        int y=cy+RoundToInt(Sin(j*2.4f)*r);
                        Fleck(u,y,new Color32(255,50,73,(byte)(255-r*7)));
                    }
                }
                else if(rake)
                {
                    float sweep=SmoothStep(0,1,age/.12f);
                    StampClaw(2,336+dir*(27+RoundToInt(14*sweep)),276+RoundToInt(20*sweep),dir,
                        1-SmoothStep(0,1,InverseLerp(.07f,.28f,age)));
                    for(int j=0;j<23;j++)
                    {
                        float p=Clamp01(age/.28f);
                        int u=336+dir*(34+j*13%49+RoundToInt(30*p));
                        int y=204+j*17%64+RoundToInt(29*p);
                        Fleck(u,y,new Color32(255,91,94,(byte)(225*(1-p))));
                    }
                }
                else
                {
                    x+=dir*RoundToInt(32*HeukgwiTiming.Front(age,strong));
                    bool last=HeukgwiTiming.Finale(f);
                    if(last)StampClaw(1,336-dir*50,286,dir,.42f,true);
                    int lift=strong&&!last?RoundToInt(13*(1-Clamp01(age/.14f))):0;
                    int baseY=288+(shot==1?-lift:lift/2);
                    StampClaw(strong?1:0,336-dir*27,baseY,dir,1,last);
                    for(int i=0;i<(last?56:strong?36:24);i++)
                    {
                        float p=Repeat(age*4+i*.317f,1);
                        int y=baseY-2-i*17%(last?105:strong?82:68);
                        for(int j=0;j<1+(1-p)*7;j++)
                            Fleck(336-dir*(20+RoundToInt(145*p)+j),y,new Color32(238,52,91,(byte)(170*(1-p))));
                    }
                }
            }
            if(age>=-HeukgwiTiming.Signal && age<0)
                SignalEyes(336+320+RoundToInt(f.x*32)-x,dir,age);
            cutLayer.transform.position=At(CutLeft+x-336,CutBottom);
            cutTexture.SetPixels32(cutPixels);
            cutTexture.Apply(false,false);
            cutLayer.enabled=true;
        }

        // 전투 시각에 고정한 두 갈래 균열과 바깥으로 구르는 먼지. 중앙은 비워 둔다.
        void SlamDebris(float age)
        {
            float fade=1-age/.72f;
            for(int side=-1;side<=1;side+=2)
            {
                int seed=side+1;
                for(int j=0;j<Min(85,8+(int)(age*680));j++)
                {
                    int x=336+side*j;
                    int y=294+RoundToInt(2*Sin(j*.21f+seed)+1.4f*Sin(j*.5f));
                    byte a=(byte)(240*fade);
                    Fleck(x,y,new Color32(24,12,35,a));
                    Fleck(x,y+1,new Color32(19,9,31,a));
                    Fleck(x,y+2,new Color32(177,114,130,(byte)(155*fade)));
                    if(j%24<13)Fleck(x,y+2+j%24/2,new Color32(36,16,39,a));
                    if(age<.16f)Fleck(x,y,new Color32(255,111,92,(byte)(245*(1-age/.16f))));
                }
                for(int i=0;i<13;i++)
                {
                    float p=(age-i*.009f)/(.38f+i%4*.057f);
                    if(p<0 || p>=1)continue;
                    int x=336+side*(21+i*5+RoundToInt(63*p*(2-p)));
                    int r=3+i*7%6+RoundToInt(5*p);
                    int y=288-r/3-RoundToInt(p*(8+i*13%18));
                    for(int v=-r;v<=r;v++)
                    for(int u=-r-3;u<=r+3;u++)
                    {
                        if(2*u*u+4*v*v>3*r*r+((u+19)*7+i)%17)continue;
                        byte a=(byte)((1-p)*(v< -r/2?162:113));
                        Fleck(x+u,y+v,v< -r/2?new Color32(191,143,149,a):
                            v<0?new Color32(129,94,119,a):new Color32(88,66,95,a));
                    }
                }
            }
        }

        void StoneBurst(float age)
        {
            for(int i=0;i<30;i++)
            {
                float p=age/(.30f+i*19%41*.01f);
                if(p>=1)continue;
                int x=336+(i%2==0?-1:1)*RoundToInt(9+(40+i*37%89)*1.25f*p);
                int y=288-RoundToInt((12+i*23%58)*5*p*(1-p));
                int size=i%7==0?6:1+i%4;
                byte alpha=(byte)(210*(1-p*p));
                for(int v=-size;v<=size;v++)
                for(int u=-size;u<=size;u++)
                {
                    int facet=(i+FloorToInt(age*12))%4;
                    int edge=(facet<2?u:-u)+(facet%2==0?v:-v);
                    if(Abs(u)+Abs(v)>size+size/2 || edge>size || (i%3==0 && v>size/2))continue;
                    Fleck(x+u,y+v,v==-size?new Color32(191,139,143,alpha):
                        u+v>0?new Color32(42,29,51,alpha):new Color32(95,70,91,alpha));
                }
            }
        }
    }
}