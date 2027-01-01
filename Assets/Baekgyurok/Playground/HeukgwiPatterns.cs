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
        public const float RoarStart=.37f, RoarRest=1.30f;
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
        // 마지막 발 이후 호흡으로 넘어가는 시각. 공격 판정과 다음 패턴 시각은 별개다.
        public static float BreathStart(HeukgwiMove move)=>Last(move)+(move switch
        {
            HeukgwiMove.Rake=>.70f,
            HeukgwiMove.Slam=>.94f,
            HeukgwiMove.Slash=>.52f,
            _=>1.71f
        });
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
        // 속도의 smoothstep을 적분해 렌더링과 틱 사이의 이동 거리를 동일하게 계산한다.
        const float Drift=.10f, Ramp=.20f;
        public static float WaveRamp(float age)=>Clamp01((age-Drift)/Ramp);
        // 발사 키의 손끝. 3타는 위쪽 손과 아래쪽 손이 같은 전방 거리에 있다.
        public static Vector2Int LaunchTip(int shot)=>shot switch
        {
            0=>new(88,74), 1=>new(70,64), 2=>new(49,99), _=>new(70,68)
        };
        public const int LowerTipHeight=45;
        public const float GroundContact=.10f, Unfold=.16f;
        public static float Front(float age,int shot)
            => LaunchTip(shot).x/32f+Travel(age,shot!=0);

        public static float Travel(float age,bool empowered)
        {
            float u=WaveRamp(age);
            float fastTime=Ramp*u*u*u*(1-.5f*u)+Max(0,age-Drift-Ramp);
            const float slow=2.4f;
            return slow*Max(0,age)+((empowered?25f:19.5f)-slow)*fastTime;
        }
        public static float Flight(float time)
        {
            float u=InverseLerp(Leap,Apex,time);
            return 1-(1-u)*(1-u);
        }
        public static int Height(float time)
        {
            float drop=InverseLerp(Drop,Land,time);
            return RoundToInt(58*Flight(time)*(1-drop*drop*drop));
        }
    }

    public sealed partial class TrainingPlayground
    {
        // 호스트와 로컬 전투에서만 선택한다. 거리 기준은 할퀴기 전진 거리와 판정 폭의 합이다.
        HeukgwiMove ChooseAttack()
        {
            float near=float.PositiveInfinity, far=0;
            for(int i=0;i<2;i++)
            {
                if(state[i].combat.fighter.Down)continue;
                float distance=Abs(state[i].x-fight.x);
                near=Min(near,distance);
                far=Max(far,distance);
            }
            bool close=near<=2.65f+.78f;
            if(fight.completedMoves==0)
                return close?HeukgwiMove.Rake:far>7?HeukgwiMove.Slash:HeukgwiMove.Slam;

            var boss=training.Models[0];
            float pressure=1-Clamp01(boss.Health/Max(1,boss.MaxHealth));
            // 연격 직후에는 일반 공격을 두 번 이상 준다. 체력이 줄면 연격의 가중치를 높인다.
            float rake=close?6:0;
            float slam=far>12?1:far>4?5:2;
            float slash=far>7?6:close?2:4;
            float howl=fight.movesSinceHowl<2?0:(1+pressure*6)*(fight.movesSinceHowl-1);
            if(fight.movesSinceHowl>=5 || (pressure>=.5f && fight.movesSinceHowl>=3))
                return HeukgwiMove.Barrage;

            float Weight(HeukgwiMove candidate,float score)
            {
                if(candidate==fight.pattern)return 0;
                return fight.completedMoves>=2 && candidate==fight.previousPattern?score*.25f:score;
            }
            rake=Weight(HeukgwiMove.Rake,rake);
            slam=Weight(HeukgwiMove.Slam,slam);
            slash=Weight(HeukgwiMove.Slash,slash);
            // 전투 시각과 공격 번호로 가중치를 표본화해 전역 난수와 프레임 속도에 의존하지 않는다.
            float pick=Repeat(fight.completedMoves*.618034f+Floor(fight.time*4)*.137f,1)
                *(rake+slam+slash+howl);
            if(pick<rake)return HeukgwiMove.Rake;
            if(pick<rake+slam)return HeukgwiMove.Slam;
            if(howl>0 && pick>=rake+slam+slash)return HeukgwiMove.Barrage;
            return HeukgwiMove.Slash;
        }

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

        void AttackParty(float dt,Vector2 previousX)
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
                Claw(0,ref fight.first,age,dt,previousX.x);
                Claw(1,ref fight.second,age,dt,previousX.y);
            }
            // 호흡 첫 장에 맞춘 뒤 다음 패턴 전까지 기존 동기화 시계를 유지한다.
            float breath=HeukgwiTiming.BreathStart(move);
            if(before<breath && t>=breath)fight.poseTime=t-breath;
            if(t<HeukgwiTiming.Rest(move))return;
            fight.completedMoves++;
            fight.movesSinceHowl=barrage?0:fight.movesSinceHowl+1;
            fight.pattern=ChooseAttack();
            fight.previousPattern=move;
            fight.phase=training.Models[0].Health<heukgwiHealth*.5f?-.18f:-.42f;
        }
    }

    public sealed partial class VillageRite
    {
        const int LinkStart=20, SlamStart=36, VolleyStart=45, RecoveryStart=57, RecoveryCount=16;
        readonly Sprite[] attackFrames=new Sprite[RecoveryStart+RecoveryCount];
        readonly Vector2Int[] attackEyes=new Vector2Int[RecoveryStart+RecoveryCount];
        readonly Color32[][] clawInk=new Color32[4][];

        SpriteRenderer roarLayer;
        Texture2D roarMap;
        readonly Color32[] pressurePixels=new Color32[CutWidth*CutHeight*9/4];

        void ReleaseClaws()
        {
            ReleaseAttackDepth();
            if(castLayer)
            {
                Destroy(castLayer.sprite);
                Destroy(castLayer.gameObject);
            }
            if(castMap)Destroy(castMap);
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
            vapor=Resources.Load<Texture2D>("HeukgwiMist").GetPixels32();
            flightSheet=Resources.Load<Texture2D>("ClawFlight").GetPixels32();
            barrageSheet=Resources.Load<Texture2D>("ClawBarrageFlight").GetPixels32();
            gatherSheet=Resources.Load<Texture2D>("ClawGather").GetPixels32();
            castLayer=new GameObject("Heukgwi claw ink").AddComponent<SpriteRenderer>();
            castLayer.transform.SetParent(cutLayer.transform.parent,false);
            castLayer.enabled=false;
            castLayer.sortingOrder=11;
            castMap=new Texture2D(CastWidth,CastHeight,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            castLayer.sprite=Sprite.Create(castMap,new Rect(0,0,CastWidth,CastHeight),
                new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            roarLayer=new GameObject("Heukgwi pressure").AddComponent<SpriteRenderer>();
            roarLayer.transform.SetParent(cutLayer.transform.parent,false);
            roarLayer.enabled=false;
            roarLayer.sortingOrder=-1;
            roarMap=new Texture2D(CutWidth*3/2,CutHeight*3/2,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            roarLayer.sprite=Sprite.Create(roarMap,new Rect(0,0,roarMap.width,roarMap.height),
                Vector2.zero,32,0,SpriteMeshType.FullRect);
            var sheet=Resources.Load<Texture2D>("HeukgwiE/VillageClaws");
            var accents=Resources.Load<Texture2D>("HeukgwiE/VillageClawAccents");
            var links=Resources.Load<Texture2D>("HeukgwiE/VillageClawLinks");
            var slam=Resources.Load<Texture2D>("HeukgwiE/VillageSlam");
            var volley=Resources.Load<Texture2D>("HeukgwiE/VillageBarrage");
            var recovery=Resources.Load<Texture2D>("HeukgwiE/VillageRecovery");
            for(int i=0;i<attackFrames.Length;i++)
            {
                var source=i>=RecoveryStart?recovery:i>=VolleyStart?volley:i>=SlamStart?slam:i>=LinkStart?links:i<12?sheet:accents;
                int slot=i>=RecoveryStart?i-RecoveryStart:i>=VolleyStart?i-VolleyStart:i>=SlamStart?i-SlamStart:i>=LinkStart?i-LinkStart:i%12;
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
            LoadAttackDepth();
        }

        static bool WarningFlash(TrainingPlayground.Encounter f)
        {
            float age=HeukgwiTiming.Age(f);
            return f.phase>=0 && age>=-.09f && age<0;
        }

        // 각 키는 완성된 전신 한 장이다. 공격 시각을 공유해 스냅샷을 건너뛰어도
        // 별도 애니메이션 타이머 없이 같은 자세와 눈 신호를 복원한다.
        // 0~11 기본, 12~19 강조, 20~35 연결, 36~44 내리찍기, 45~56 연격, 57~72 복귀(58은 손이 가려져 제외). 포효 전용 시트는 별도 참조한다.
        static readonly (float start,int pose)[] rakeKeys=
        {
            (-.75f,0),(-.65f,20),(-.54f,12),(-.42f,1),(-.13f,21),(-.055f,13),
            (0,2),(.05f,22),(.105f,3),(.20f,23),(.29f,57),(.40f,27),(.49f,59),(.59f,60)
        };

        // 내리찍기는 도약, 정점, 낙하, 착지 시각을 기준으로 한다.
        static readonly (float start,int pose)[] slamKeys=
        {
            (0,31),(.09f,4),(.20f,36),(HeukgwiTiming.Leap-.08f,24),
            (HeukgwiTiming.Leap,37),(.51f,25),(.60f,38),
            (HeukgwiTiming.Apex-.07f,39),(HeukgwiTiming.Drop+.045f,40),
            (HeukgwiTiming.Land-.105f,41),(HeukgwiTiming.Land,42),
            (HeukgwiTiming.Land+.033f,43),(HeukgwiTiming.Land+.33f,61),
            (HeukgwiTiming.Land+.465f,44),(HeukgwiTiming.Land+.58f,62),
            (HeukgwiTiming.Land+.70f,63),(HeukgwiTiming.Land+.82f,64)
        };

        // 재장전 때는 뒤로 쏠린 무게를 되받아 다음 공격의 어깨 회전으로 연결한다.
        static readonly (float start,int pose)[] castKeys=
        {
            (-.80f,0),(-.66f,8),(-.49f,28),(-.36f,18),(-.22f,29),(-.14f,9),
            (-.05f,30),(0,10),(.095f,65),(.19f,66),(.30f,67),(.41f,68)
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
            (1.09f,69),(1.27f,70),(1.42f,71),(1.56f,72)
        };

        Sprite SampleAttack((float start,int pose)[] keys,float time)
        {
            int i=keys.Length-1;
            while(i>0 && time<keys[i].start)i--;
            return attackFrames[keys[i].pose];
        }

        Sprite AttackPose(TrainingPlayground.Encounter f,Sprite idle)
        {
            if(DrawingMalice(f))
            {
                if(f.joint.step==TrainingPlayground.JointStep.Brief)
                {
                    float elapsed=f.joint.age;
                    if(elapsed<.10f)return attackFrames[RecoveryStart+6];
                    if(elapsed<.21f)return attackFrames[RecoveryStart+5];
                    if(elapsed<.42f)return attackFrames[SlamStart+7];
                    if(elapsed<.58f)return attackFrames[SlamStart+6];
                }
                float breath=Repeat(f.poseTime*.63f,1);
                return attackFrames[SlamStart+(breath<.38f?0:breath<.54f||breath>.85f?8:6)];
            }
            float t=f.phase;
            if(t<0 || f.result!=0 || t>=HeukgwiTiming.BreathStart(f.pattern))return idle;
            float a=HeukgwiTiming.Age(f);
            switch(f.pattern)
            {
                case HeukgwiMove.Rake:
                    return SampleAttack(rakeKeys,a);
                case HeukgwiMove.Slam:
                    return SampleAttack(slamKeys,t);
                case HeukgwiMove.Barrage when t<HeukgwiTiming.Howl:
                    if(t<.22f)return roar[t<.12f?1:2];
                    if(t<.37f)return attackFrames[32];
                    if(t<.54f)return roar[3];
                    if(t<1.04f)return roar[4];
                    if(t<1.14f)return roar[3];
                    if(t<1.25f)return attackFrames[33];
                    if(t<HeukgwiTiming.RoarRest)return attackFrames[32];
                    return roar[5];
                case HeukgwiMove.Barrage:
                    int shot=HeukgwiTiming.BarrageShot(f);
                    return SampleAttack(shot==1?overhandKeys:shot==2?underhandKeys:spentKeys,a);
                default:
                    return SampleAttack(castKeys,a);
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

        void StampClaw(int frame,int x,int y,int dir,float opacity)
        {
            var ink=clawInk[frame];
            for(int i=0;i<ink.Length;i++)
            {
                var c=ink[i];
                if(c.a==0)continue;
                c.a=(byte)(c.a*opacity);
                // 칼날의 앞쪽은 고정하고 실제 높이를 넘는 잔광은 흐리게 처리한다.
                int dx=i%192-96, h=i/192;
                int pivot=frame==2?-39:0;
                const float scale=1.5f;
                int u=FloorToInt((dx-pivot)*scale)+pivot;
                int end=FloorToInt((dx+1-pivot)*scale)+pivot;
                int v=FloorToInt(h*scale);
                int top=frame==2?110:92;
                if(v>top-8)c.a=(byte)(c.a*Lerp(1,.18f,InverseLerp(top-8,top+18,v)));
                for(int j=v;j<FloorToInt((h+1)*scale);j++)
                for(int k=u;k<end;k++)Fleck(x-dir*k,y-j,c);
            }
        }

        // 전신 프레임의 손톱 접점. 피벗에서 공격 방향, 위쪽으로 잰 월드 픽셀이다.
        // 자세는 건드리지 않고 전경의 먹선만 손끝에 연결한다.
        static Vector2 ClawTip(int pose, bool lower) => pose switch
        {
            28 => new(-18, 60), 18 => new(-62, 66), 29 => new(-9, 97),
            9 => new(-35, 100), 30 => new(82, 66), 10 => HeukgwiTiming.LaunchTip(0),
            20 => new(43, 48), 46 => new(28, 98), 21 => new(54, 101),
            47 => HeukgwiTiming.LaunchTip(1),
            49 => new(47, 30), 50 => new(51, 26), 52 => HeukgwiTiming.LaunchTip(2),
            54 => lower ? new(41, 47) : new(46, 60),
            55 => lower ? new Vector2(HeukgwiTiming.LaunchTip(3).x,HeukgwiTiming.LowerTipHeight) : HeukgwiTiming.LaunchTip(3),
            _ => default
        };

        const int CastWidth=240, CastHeight=144;
        readonly Color32[] castInk=new Color32[CastWidth*CastHeight];
        SpriteRenderer castLayer;
        Texture2D castMap;

        Color32[] flightSheet, barrageSheet, gatherSheet;

        void ChargeClaw(Vector2 tip,float age,float power)
        {
            int frame=Clamp(FloorToInt((age+HeukgwiTiming.Lock)*16/HeukgwiTiming.Lock),0,15);
            int start=(3-frame/4)*32*128+frame%4*32;
            int left=CastWidth/2+RoundToInt(tip.x)-16;
            int low=RoundToInt(tip.y)-15;
            for(int v=0;v<32;v++)
            for(int u=0;u<32;u++)
            {
                if((uint)(left+u)>=CastWidth || (uint)(low+v)>=CastHeight)continue;
                Color32 c=gatherSheet[start+v*128+u];
                c.a=(byte)(c.a*power);
                int index=(low+v)*CastWidth+left+u;
                if(c.a>castInk[index].a)castInk[index]=c;
            }
        }
        void CastFromClaws(float age,int shot,int dir)
        {
            int pose=System.Array.IndexOf(attackFrames,fiend.sprite);
            Vector2 tip=ClawTip(pose,false);
            if(tip==default)return;
            System.Array.Clear(castInk,0,castInk.Length);
            bool paired=shot==3;
            float gather=SmoothStep(0,1,InverseLerp(-HeukgwiTiming.Lock,-.035f,age));
            float release=1-SmoothStep(0,1,age/(paired?.16f:.095f));
            Vector2 lower=ClawTip(pose,true);
            if (paired && age > 0)
            {
                // 양손의 응축광은 이동하는 앞날을 따라가며 하나로 모인다.
                float push = RoundToInt(32 * HeukgwiTiming.Travel(age, true));
                float join = SmoothStep(0, 1, age / HeukgwiTiming.GroundContact);
                float middle = (tip.y + lower.y) * .5f;
                tip = new Vector2(tip.x + push, Lerp(tip.y, middle, join));
                lower = new Vector2(lower.x + push, Lerp(lower.y, middle, join));
            }
            ChargeClaw(tip,age,gather*release);
            if(paired)ChargeClaw(lower,age,gather*release);
            InkViolet(castInk);
            castMap.SetPixels32(castInk);
            castMap.Apply(false,false);
            castLayer.transform.position=fiend.transform.position;
            castLayer.flipX=dir<0;
            castLayer.enabled=true;
        }


        // Smoke Bomb 시트의 19번부터 4칸 간격으로 추출한 6열 5행. 전투 시각만 사용한다.
        Color32[] vapor;
        void Mist(float fraction,int x,int y,int width,int height,float alpha,int direction=-1)
        {
            if(fraction<0 || fraction>=1)return;
            int frame=Clamp((int)(fraction*30),0,29);
            float fade=Clamp01((1-fraction)*5);
            int start=(4-frame/6)*176*1560+frame%6*260;
            for(int j=0;j<height;j++)for(int i=0;i<width;i++){
                int xx=x-direction*(i-width/2)-CutLeft, yy=CutBottom-y+j;
                if((uint)xx>=CutWidth||(uint)yy>=CutHeight)continue;
                var c=vapor[start+(18+j*156/height)*1560+i*260/width];
                if(c.a<12||c.r>c.b)continue;
                int at=yy*CutWidth+xx;
                float a=c.a*alpha*(1-cutPixels[at].a/255f)*fade;
                if(a<6)continue;
                var old=cutPixels[at];
                cutPixels[at]=Color32.Lerp(old,new Color32((byte)(5+c.r/10),4,(byte)(12+c.b/6),255),a/(old.a+a));
                cutPixels[at].a=(byte)(old.a+a);
            }
        }

        static void InkViolet(Color32[] data, bool flight = false)
        {

            for(int j=0;j<data.Length;j++){
                var c=data[j];if(c.a==0)continue;
                // 참격 F안의 흙먼지 색인 (0, 51/102/153, 254)은 요기와 분리한다.
                if (flight && c.r == 0 && c.b == 254 && (c.g == 51 || c.g == 102 || c.g == 153))
                {
                    data[j] = Color32.Lerp(new Color32(58,36,50,c.a), new Color32(170,122,108,c.a), c.g / 153f);
                    continue;
                }
                float shade=(c.r*.66f+c.g*.34f)/255;
                Color32 v=shade<.35f?Color32.Lerp(new Color32(4,3,12,c.a),new Color32(35,15,57,c.a),shade/.35f):
                    shade<.72f?Color32.Lerp(new Color32(35,15,57,c.a),new Color32(147,64,244,c.a),(shade-.35f)/.37f):
                    Color32.Lerp(new Color32(147,64,244,c.a),new Color32(251,237,255,c.a),(shade-.72f)/.28f);
                data[j]=v;
            }
        }
        void DrawClaws(TrainingPlayground.Encounter f)
        {
            castLayer.enabled=false;
            cutLayer.enabled=false;
            signalActive=false;
            roarLayer.enabled=false;
            HideAttackDepth();
            impactInk.enabled=false;
            if(f.joint.step>=TrainingPlayground.JointStep.Advance && f.joint.step<=TrainingPlayground.JointStep.Cut)
            {
                float fade=f.joint.step==TrainingPlayground.JointStep.Advance?
                    SmoothStep(0,1,(f.joint.age-.38f)/.42f):f.joint.step==TrainingPlayground.JointStep.Cut?
                    1-SmoothStep(0,1,f.joint.age/TrainingPlayground.BladeRelease):1;
                // Drift in the wake without covering the reaching hand or either key prompt.
                for(int i=0;i<5;i++)
                {
                    float u=Repeat(f.poseTime*.55f+i*.2f,1);
                    var part=malice[i];
                    float size=.4f+.42f*u;
                    part.transform.localScale=new Vector3(size,size*.45f,1);
                    int wakeX=320+RoundToInt(f.x*32)-f.dir*RoundToInt(12+76*u);
                    int bottom=279-RoundToInt(28*u);
                    float opacity=fade*Sin(PI*u);
                    if(i%2==0)DepthKey(part,veilKeys,12+FloorToInt(u*16),wakeX,bottom,opacity*.83f,f.dir);
                    else DepthKey(part,rakeMistKeys,FloorToInt(u*17),wakeX,bottom,opacity*.63f,f.dir);
                }
                if(f.joint.step!=TrainingPlayground.JointStep.Advance)RushMalice(f);
                if(f.joint.step!=TrainingPlayground.JointStep.Advance)return;
            }
            if(f.joint.step==TrainingPlayground.JointStep.Advance)
            {
                float t=f.joint.age;
                if(t<.38f)GatherStrike(f,TrainingPlayground.BriefEnd+t,1-SmoothStep(0,1,t/.38f));
                RushMalice(f);
                int plume=FloorToInt(TrainingPlayground.ClashStride(t)*46);
                DepthKey(leftDust,dustKeys,plume,320-f.joint.facing*150,302,.63f,f.joint.facing);
                DepthKey(rightDust,dustKeys,plume,320+f.joint.facing*119,302,.74f,f.dir);
                return;
            }
            if(f.joint.step==TrainingPlayground.JointStep.Lightning)
            {
                BreakMalice(f);
                return;
            }
            if(f.joint.step==TrainingPlayground.JointStep.Stunned)
            {
                float fall=f.joint.age-TrainingPlayground.KneeContact;
                int ground=320+RoundToInt(f.x*32);
                DepthKey(lowDust,dustKeys,FloorToInt(fall*53),ground+f.dir*13,301,.84f,f.dir);
                if(fall>=0 && fall<.46f)
                {
                    float land=1-fall/.46f;
                    int dx=RoundToInt(18+46*(1-land*land));
                    DepthKey(leftDust,dustKeys,FloorToInt(fall*65),ground-dx,298,.72f*land,-1);
                    DepthKey(rightDust,dustKeys,FloorToInt(fall*65),ground+dx,298,.72f*land,1);
                }
                return;
            }
            if(f.joint.step==TrainingPlayground.JointStep.Assault)
            {
                float t=f.joint.age;
                float hit=t-TrainingPlayground.GuardContact;
                float release=t-TrainingPlayground.GuardBreak;
                float flash=release>=0?release:hit;
                if(flash>=0 && flash<.092f)
                    DepthKey(impactInk,impactKeys,(release>=0?2:0)+(flash<.045f?0:1),
                        320+f.joint.facing*(release>=0?17:25),251,1,f.dir);
                if(hit>=0 && hit<.54f)
                    DepthKey(leftDust,dustKeys,FloorToInt(hit*60),320+f.joint.facing*83,298,.77f,f.dir);
                if(t>1.12f)
                    DepthKey(lowDust,dustKeys,FloorToInt((t-1.12f)*59),320-f.joint.facing*119,300,.92f,f.dir);
                return;
            }
            if(f.joint.step==TrainingPlayground.JointStep.Burn || f.joint.step==TrainingPlayground.JointStep.Finish)
            {
                ScatterMalice(f);
                return;
            }
            if(DrawingMalice(f))
            {
                DrawMalice(f);
                float untilRush=TrainingPlayground.BriefEnd-f.joint.age;
                if(f.joint.step==TrainingPlayground.JointStep.Brief && untilRush<=HeukgwiTiming.Signal)
                {
                    System.Array.Clear(cutPixels,0,cutPixels.Length);
                    SignalEyes(336,f.dir,-untilRush);
                    cutLayer.sortingOrder=13;
                    cutLayer.transform.position=At(CutLeft+320+RoundToInt(f.x*32)-336,CutBottom);
                    cutTexture.SetPixels32(cutPixels);
                    cutTexture.Apply(false,false);
                    cutLayer.enabled=signalActive;
                }
                return;
            }
            if(f.phase<0 || f.result!=0)return;
            int x=320+RoundToInt(f.x*32);
            int dir=f.dir;
            float age=HeukgwiTiming.Age(f);
            bool strong=f.pattern==HeukgwiMove.Barrage;
            System.Array.Clear(cutPixels,0,cutPixels.Length);
            AttackDepth(f,x,age);
            // 연격의 파동은 뻗은 손 뒤에서 출발해 팔의 교대가 보이도록 한다.
            cutLayer.sortingOrder=age<0?13:strong?-1:6;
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
                        Fleck(336+j,289,new Color32(10,2,18,225));
                        Fleck(336+j,288,new Color32(255,(byte)(98+100*q*q),82,(byte)(165+90*q)));
                        for(int v=1;v<=5;v++)
                            Fleck(336+j,288-v,new Color32(255,28,47,(byte)((6-v)*25)));
                        if(h>=64)Fleck(336+j,284-(67-h)*2,new Color32(255,176,107,240));
                        if(h>60 || h==RoundToInt(67*(1-q)))Fleck(336+j,287,new Color32(255,194,125,240));
                        // 판정 폭 안에서 양 끝을 마지막에 찍어 바닥 잔광에 덮이지 않게 한다.
                        if(h>=65)
                            for(int rise=0;rise<=6+RoundToInt(5*q);rise++)
                                Fleck(336+j,288-rise,h==66?new Color32(255,221,170,255):new Color32(35,6,36,224));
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
                if(f.phase<HeukgwiTiming.RoarStart || f.phase>=HeukgwiTiming.RoarRest)return;
                float roarProgress=(f.phase-HeukgwiTiming.RoarStart)/(HeukgwiTiming.RoarRest-HeukgwiTiming.RoarStart);
                RoarPressure(roarProgress*1.14f);
                InkViolet(cutPixels);
                Mist(roarProgress,356,292,245,103,.84f);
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
                if(!rake && age<(shot==3?.16f:.115f))
                    CastFromClaws(age,shot,dir);
                if(age<0 && rake)
                {
                    int cx=336+dir*29;
                    int cy=185;
                    for(int j=0;j<18;j++)
                    {
                        float r=2+Repeat(j*.293f-age*3,1)*23;
                        int u=cx+RoundToInt(Cos(j*2.4f)*r);
                        int y=cy+RoundToInt(Sin(j*2.4f)*r);
                        Fleck(u,y,new Color32(255,50,73,(byte)(255-r*7)));
                    }
                }
                else if(age>=0 && rake)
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
                else if(age>=0)
                {
                    x+=dir*RoundToInt(32*HeukgwiTiming.Front(age,shot));
                    DrawInkRift(age,dir,shot);
                    if(age<UnfoldDuration(shot))UnfurlRift(age,shot,dir);
                }
            }
            InkViolet(cutPixels, age >= 0 && (strong || f.pattern == HeukgwiMove.Slash));
            if(f.pattern==HeukgwiMove.Slam)Mist(age/.72f,336,294,336,105,.87f,dir);
            else if(f.pattern==HeukgwiMove.Rake)Mist((age+.06f)/.34f,336+dir*44,290,160,92,.79f,dir);
            else Mist((age-.095f)/.79f,336-dir*65,293,170,85,.92f,dir);
            SplitAttackInk(f.pattern==HeukgwiMove.Slam,strong||f.pattern==HeukgwiMove.Slash,x,age);
            // 붉은 눈은 공격색 변환 뒤에 그린다.
            if(age>=-HeukgwiTiming.Signal && age<0)
                SignalEyes(336+320+RoundToInt(f.x*32)-x,dir,age);
            cutLayer.transform.position=At(CutLeft+x-336,CutBottom);
            cutTexture.SetPixels32(cutPixels);
            cutTexture.Apply(false,false);
            cutLayer.enabled=true;
        }

        const int ClawFloor=291;
        readonly Color32[] openingInk=new Color32[CutWidth*CutHeight];

        // 3타만 몸에서 멀어질 때까지 뒷날을 좁게 유지한다. 앞날과 접지 시각은 판정과 공유한다.
        static float UnfoldDuration(int shot) => shot == 3 ? .32f : HeukgwiTiming.Unfold;

        // 세 날이 손끝에서 분리된 뒤에만 원래 폭으로 벌어진다. 발사 준비나 몸 위치를 누적하지 않는다.
        void UnfurlRift(float age,int shot,int dir)
        {
            System.Array.Copy(cutPixels,openingInk,cutPixels.Length);
            System.Array.Clear(cutPixels,0,cutPixels.Length);
            int top=HeukgwiTiming.LaunchTip(shot).y+ClawFloor-289;
            int bottom=shot==3?HeukgwiTiming.LowerTipHeight+ClawFloor-289:top;
            float spread=SmoothStep(0,1,age/UnfoldDuration(shot));
            float drop=SmoothStep(0,1,age/HeukgwiTiming.GroundContact);
            float lift=SmoothStep(0,1,age/(shot==3?.255f:shot==2?.06f:.14f));
            int start=age<HeukgwiTiming.GroundContact?RoundToInt(bottom*(1-drop)):-7;
            int end=RoundToInt(Lerp(top,shot==3?152:shot==0?94:112,lift));
            int width=RoundToInt(4+spread*179);
            for(int h=start;h<=end;h++)
            {
                float anchor=Clamp(h,bottom,top);
                float scale=h<bottom?drop:lift;
                int sourceY=RoundToInt(anchor+(h-anchor)/Max(.01f,scale));
                int row=CutBottom-1-ClawFloor+sourceY;
                if((uint)row>=CutHeight)continue;
                if(shot==3 && age<.055f && h>bottom && h<top &&
                   Min(h-bottom,top-h)>1+age*220)continue;
                for(int x=-10;x<width;x++)
                {
                    int sourceX=RoundToInt(x/Max(.06f,spread));
                    if(Abs(sourceX)>190)continue;
                    Color32 ink=openingInk[row*CutWidth+336-CutLeft-dir*sourceX];
                    Fleck(336-dir*x,ClawFloor-h,ink);
                }
            }
            // 폭이 한 픽셀보다 작을 때도 각 손끝에서 첫 불씨가 보인다.
            if(age<.04f)
            {
                var spark=new Color32(255,159,114,255);
                Fleck(336,ClawFloor-top,spark);
                if(shot==3)Fleck(336,ClawFloor-bottom,spark);
            }
        }
        // PixelFX. 단발과 연격 각 타격별 30칸, 시트는 위에서 아래로, Unity는 아래에서 위로 읽는다.
        void DrawInkRift(float age,int dir,int shot)
        {
            const int width=192, height=176, stride=10*width;
            var sheet=shot==0?flightSheet:barrageSheet;
            int frame=Max(0,shot-1)*30+Clamp(FloorToInt(age*30),0,29);
            int start=sheet.Length-(1+frame/10)*height*stride+frame%10*width;
            for(int v=0;v<height;v++)
            for(int u=0;u<width;u++)
            {
                Color32 c=sheet[start+v*stride+u];
                if(c.a!=0)Fleck(336-dir*(u-32),ClawFloor+15-v,c);
            }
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
            }
        }
    }
}
