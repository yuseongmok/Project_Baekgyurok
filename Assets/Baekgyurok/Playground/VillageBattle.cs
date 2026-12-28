using Fusion;
using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class VillageRite
    {
        internal void ApplyHitCamera(Vector3 offset)
        {
            lens.transform.position=Vector3.back*10+offset;
            playerHud.FollowShake(offset);
            bossGauge.FollowShake(offset);
        }


        // 공격과 같은 전투 시각으로 샘플링해 재접속과 반복 렌더에서도 같은 자세를 사용한다.
        static int RecoilFrame(TrainingPlayground.Encounter fight)
        {
            // 반복 피해와 유효 기간이 지난 반동은 원래 동작에 맡긴다.
            var hit=fight.recoil;
            float age=fight.time-hit.time;
            if(hit.weight<=HitWeight.Pulse || age<0)return -1;
            if(hit.weight==HitWeight.Finish)
                return age<.04f?2:age<.26f?3:age<.33f?2:age<.39f?1:4;

            if(HeukgwiTiming.Committed(fight))return -1;

            // 등 쪽에서 맞으면 정면으로 숙여 충격을 받는다.
            if(hit.direction==fight.dir)
            {
                if(hit.weight<=HitWeight.Follow)return age<.10f?5:-1;
                return age<.045f?0:age<.16f?4:age<.24f?5:-1;
            }

            // 어깨 움찔 → 상체 반동 → 땅을 짚고 회복. 강한 공격만 최대 자세를 쓴다.
            if(hit.weight==HitWeight.Light)return age<.065f?0:age<.12f?5:-1;
            if(hit.weight==HitWeight.Follow)return age<.07f?1:age<.12f?0:age<.17f?5:-1;
            if(hit.weight<=HitWeight.Critical)
                return age<.035f?1:age<.12f?2:age<.18f?1:age<.235f?0:age<.285f?5:-1;

            // 공명은 무게중심이 돌아오기까지 더 길게 버틴다.
            float t=age/(hit.weight==HitWeight.Resonance?1.22f:1);
            return t<.035f?1:t<.08f?2:t<.155f?3:t<.21f?2:t<.255f?1:t<.295f?0:t<.365f?4:t<.435f?5:-1;
        }


        internal static bool ReadyForCombat(float elapsed) => StoryTime(elapsed) >= Cry + 3.03f;
        internal void DrawFight(MortalVillage scene, TrainingPlayground.Encounter fight,
            TrainingPlayground.Motion[] players, MonsterState boss, int local)
        {
            // 대기와 공격은 같은 월드 픽셀 기준점을 공유한다.
            Sprite idle=BreathPose(fight.poseTime);
            if (boss.Defeated && fight.endTime>=fight.finishHold) idle=heukgwi[44];
            // 공격 예고와 발톱 판정 중에는 실제 공격 실루엣을 유지한다.
            int reaction=RecoilFrame(fight);
            fiend.sprite = reaction<0 ? AttackPose(fight,idle) : recoilFrames[reaction];
            fiend.flipX = fight.dir > 0;
            fiend.transform.position = At(320 + Round(fight.x * 32), 289);
            shade.transform.position = fiend.transform.position + Vector3.down * (3f / 32);
            DrawClaws(fight);
            float alpha = boss.Defeated ? Clamp01(1 - Max(0,fight.endTime-fight.finishHold) * 1.6f) : 1;
            shade.color = new Color(1,1,1,.86f * alpha);
            // 눈의 발광과 피격이 겹치면 공격 예고를 우선한다.
            float age=HeukgwiTiming.Age(fight);
            bool warning=fight.phase>=0 && age>=-HeukgwiTiming.Lock && age<0;
            float flash=SmoothStep(0,1,Clamp01(fight.flash/.095f));
            if(warning)flash*=.16f;
            else if(fight.phase>=0 && age>=0 && age<.18f)flash*=.48f;
            fiend.color=new Color(1+flash*.96f+(WarningFlash(fight)?.18f:0),
                1-flash*.17f,1-flash*.09f,alpha);
            for(int i=0;i<2;i++)
            {
                var actor = scene.reapers[i];
                actor.body.forceRenderingOff = actor.light.forceRenderingOff = true;
                actor.body.transform.parent.position = At(320 + Round(players[i].x * 32),289);
                var fighter = players[i].combat.fighter;
                SetPlayerHealth(i==1, fighter.Health, fighter.MaxHealth);
            }
            bossGauge.Health = boss.Health / boss.MaxHealth;
            bossGauge.Sample(4);
            var c = players[local].combat;
            playerHud.Cooldowns(local==0 ? c.drawCooldown : c.flameCooldown, local==0 ? fight.windCD : fight.fireCD);
            playerHud.Sample(scene,4,local);
        }
    }

    public sealed partial class HwandoTraining
    {
        readonly Material[] battleRims=new Material[2];
        static readonly int RimId=Shader.PropertyToID("_Rim");

        internal void SetupRims()
        {
            var shader=Resources.Load<Shader>("VillageRim");
            if(!shader || !shader.isSupported)return;
            for(int i=0;i<2;i++)
                fighters[i].overlay.sharedMaterial=battleRims[i]=new Material(shader);
        }

        internal void BattleTint(int i,Color color,float light)
        {
            var body=fighters[i].overlay;
            body.color=color;
            body.sortingOrder=fighters[i].actor.sortingOrder+6;
            if(!battleRims[i])return;
            var rim=i==0?new Color(1,.71f,.24f,light):new Color(.28f,.94f,1,light);
            battleRims[i].SetColor(RimId,rim);
        }
        internal Sprite BattleEffect(bool fire, int frame) => contacts[ContactMoves*2+(fire?1:0),frame];
    }

    public sealed partial class TrainingPlayground
    {
        [SerializeField] MortalVillage village;
        [SerializeField, Min(1)] float heukgwiHealth = 600;
        [SerializeField, Min(1)] float heukgwiAttack = 16;

        public struct Encounter : INetworkStruct
        {
            public float time, x, phase, target, flash, endTime, origin;
            public HeukgwiMove pattern;
            // 각 공격의 마지막 접점을 스냅샷에 보존한다.
            public HitCue blade, spear, magic, clawA, clawB;
            public SwingCue bladeSwing, spearSwing;
            // 확정 시점의 공격 종류. 이후의 콤보 입력과 무관하게 재생한다.
            public int bladeMove, spearMove;
            // 공격자별 이펙트와 독립적으로 호스트가 선택한 흑귀 피격 자세.
            public HitCue recoil;
            public float pause, poseTime, finishHold;
            public int dir, struck, result;
            public float windCD, fireCD, windTime, windX, trailTime, trailStart, trailEnd;
            public int windDir, pulses, fireDir;
            public NetworkBool combined, fireHit, fireDashing, started;
            public Survivor first, second;
        }

        public struct Survivor : INetworkStruct
        {
            public float grace, rescue, remaining, stun, buffer, link;
            public int direction, nextStrike;
            public SwingCue leap, evade;
            public int action;
            public int falls;
        }

        [Networked] Encounter SharedFight { get; set; }
        Encounter fight;
        internal float VillageClock => fight.time;
        internal bool Fighting => fight.started;
        [SerializeField,Range(0,1)] float impactShake=1;
        HitFeedback feedback;
        readonly SpriteRenderer[] spells = new SpriteRenderer[10];


        void BindVillage()
        {
            village.battle = this;
            feedback?.Dispose();
            feedback=new HitFeedback(runtimeRoot,5);
            training.lessonActive = training.villageBattle = true;
            training.BuildContacts();
            training.SetupRims();
            training.SetVillageTrailSize();
            foreach(var marker in markers)marker.GetComponent<SpriteRenderer>().sortingOrder=14;
            runtimeRoot.gameObject.SetActive(false);
            PrepareCombatAudio();
            foreach(var a in actors) a.gameObject.SetActive(false);
            for(int i=0;i<spells.Length;i++)
            {
                var fx = spells[i] = new GameObject(i<3?"Whirlwind":"Embers").AddComponent<SpriteRenderer>();
                fx.transform.SetParent(runtimeRoot,false);
                fx.sortingOrder = 1;
            }
        }


        void NetworkBattle(float dt)
        {
            if (!HasStateAuthority || Guest == PlayerRef.None || readyGuest != Guest) return;
            fight = SharedFight;
            Runner.TryGetInputForPlayer(Runner.LocalPlayer,out PlayerCommand host);
            Runner.TryGetInputForPlayer(Guest,out PlayerCommand guest);
            AdvanceBattle(dt,host,guest);
            SharedFight = fight;
            Gangrim = state[0];
            Ihyeon = state[1];
            PublishTraining();
        }


        internal static PlayerCommand ReadBattle(Keyboard k, bool main)
        {
            if(k==null)return default;
            var jumpKey = main?k.spaceKey:k.iKey;
            var attackKey = main?k.aKey:k.kKey;
            return new PlayerCommand {
                Direction=((main?k.rightArrowKey:k.lKey).isPressed?1:0)-((main?k.leftArrowKey:k.jKey).isPressed?1:0),
                Jump=jumpKey.wasPressedThisFrame, Hold=jumpKey.isPressed,
                Dash=(main?k.shiftKey:k.uKey).wasPressedThisFrame,
                Attack=attackKey.wasPressedThisFrame, HoldingAttack=attackKey.isPressed,
                Skill=(main?k.sKey:k.oKey).wasPressedThisFrame, Spell=(main?k.dKey:k.pKey).wasPressedThisFrame,
                Reset=k.rKey.wasPressedThisFrame
            };
        }


        void LocalBattle(Keyboard k)
        {
            if(k!=null && k.tabKey.wasPressedThisFrame) selected=1-selected;
            AdvanceBattle(Time.deltaTime, ReadBattle(k,selected==0), ReadBattle(k,selected==1));
        }


        void BeginBattle()
        {
            fight = new Encounter { time=fight.time, started=true, x=125f/32, dir=-1, phase=-1.15f };
            training.ClearTrails();
            // Use the existing boss rank for status resolution only. No regional loot or progression.
            training.Models[0] = MonsterState.Create(training.Database,4013);
            ref var boss = ref training.Models[0];
            boss.Health=boss.MaxHealth=heukgwiHealth;
            boss.Attack=heukgwiAttack;
            boss.Defense=0;
            training.Models[1]=default;
            for(int i=0;i<2;i++)
            {
                state[i]=Initial(i);
                state[i].x=(i==0?-26:-67)/32f;
                training.Equip(ref state[i].combat,i==0?1:5);
                training.combat[i]=state[i].combat;
                training.impacts[i]=default;
            }
        }


        void AdvanceBattle(float dt,PlayerCommand host,PlayerCommand guest)
        {
            fight.time+=dt;
            if(!Fighting)
            {
                if(VillageRite.ReadyForCombat(fight.time)) BeginBattle();
                return;
            }
            if(fight.result!=0)
            {
                fight.endTime+=dt;
                if(fight.endTime<fight.finishHold)return;
                if(fight.endTime-dt<fight.finishHold)SettleBattle();
                for(int i=0;i<2;i++)
                {
                    ref var m=ref state[i];
                    m.vy=Min(0,m.vy)-gravity*dt;
                    m.y=Max(0,m.y+m.vy*dt);
                }
                fight.flash=Max(0,fight.flash-dt);
                AgeImpacts(dt);
                if(host.Reset) BeginBattle();
                return;
            }
            dt=Min(.05f,dt);
            AgeImpacts(dt);
            training.bossX=fight.x;
            fight.pause=Max(0,fight.pause-dt);
            fight.flash=Max(0,fight.flash-dt);
            fight.windCD=Max(0,fight.windCD-dt);
            fight.fireCD=Max(0,fight.fireCD-dt);
            StepFighter(0,host,ref fight.first,ref fight.second,dt);
            StepFighter(1,guest,ref fight.second,ref fight.first,dt);
            TickSpells(dt);
            if(fight.pause<=0)fight.poseTime+=dt;
            if(training.Models[0].Defeated) fight.result=1;
            else if(fight.pause<=0 || HeukgwiTiming.Committed(fight))AttackParty(dt);
            if(state[0].combat.fighter.Down && state[1].combat.fighter.Down) fight.result=-1;
            if(fight.result!=0 && fight.finishHold<=0)SettleBattle();
        }


        void SettleBattle()
        {
            for(int i=0;i<2;i++)
            {
                training.Cancel(i);
                state[i].combat=training.combat[i];
                state[i].moving=false;
                state[i].dashSample=-1;
                state[i].dash=0;
            }
            fight.phase=-1;
        }


        // GDD-005. 한 칸의 예약 입력에 짧게 누른 방향도 함께 보관한다.
        const float CommandWindow=.15f;
        void BufferAction(int i,ref PlayerCommand input,ref Survivor self,float dt)
        {
            ref var m=ref state[i];
            int action=input.Dash?1:input.Skill?2:input.Spell?3:input.Attack?4:input.Jump?5:0;
            self.buffer-=dt;
            if(self.buffer<.00001f)self.buffer=0;
            self.link=Max(0,self.link-dt);
            // 타격 정지 중 예약한 회피를 연타로 덮어쓰지 않는다.
            if(action!=0 && !(self.buffer>0 && self.action==1 && m.charges>0))
            {
                // 이미 연계로 넘긴 평타도 새 명령이 들어오면 같은 한 칸으로 취급한다.
                if(action!=4 && m.combat.queued)
                {
                    training.combat[i].queued=m.combat.queued=false;
                    training.combat[i].queuedFacing=m.combat.queuedFacing=0;
                }
                self.action=action;
                self.direction=Clamp(input.Direction,-1,1);
                self.buffer=CommandWindow;
            }
            input.Dash=input.Skill=input.Spell=input.Attack=input.Jump=false;
            if(self.stun>0)
            {
                self.stun=Max(0,self.stun-dt);
                input=default;
                return;
            }
            if(self.buffer<=0 || m.combat.stop>0)return;
            if(m.dash>0)
            {
                if(i!=1 || !fight.fireDashing || self.action!=1 || m.charges<=0)return;
                fight.fireDashing=false;
                m.dash=0;
            }
            bool free=!training.Attacking(i);
            switch(self.action)
            {
                case 1 when m.charges>0:
                    input.Dash=true;
                    break;
                case 2 when free && Max(m.combat.drawCooldown,m.combat.flameCooldown)<=dt: input.Skill=true; break;
                case 3 when free && (i==0?fight.windCD:fight.fireCD)<=0: input.Spell=true; break;
                case 4 when free || (m.combat.move<2 && m.combat.Length-m.combat.clock<=CommandWindow):
                    input.Attack=true; break;
                case 5 when free && m.jumps<2: input.Jump=true; break;
                default:return;
            }
            if(input.Direction==0 && !input.Jump)input.Direction=self.direction;
            self.buffer=0;
        }


        void StepFighter(int i,PlayerCommand input,ref Survivor self, ref Survivor partner,float dt)
        {
            ref var m=ref state[i];
            self.grace=Max(0,self.grace-dt);
            if(m.combat.fighter.Down)
            {
                self.remaining-=dt;
                if(self.remaining<=0)fight.result=-1;
                return;
            }
            input.Drop=false;
            BufferAction(i,ref input,ref self,dt);
            ref var other=ref state[1-i];
            if(other.combat.fighter.Down && input.HoldingAttack && Abs(m.x-other.x)<1.45f && m.y==0 &&
                !training.Attacking(i) && m.dash<=0 && input.Direction==0 && !input.Jump && !input.Dash)
            {
                input=default;
                self.buffer=0;
                self.rescue+=dt;
                if(self.rescue>=3)
                {
                    ref var ally=ref other.combat.fighter;
                    ally.Health=ally.MaxHealth*.3f;
                    training.combat[1-i]=other.combat;
                    partner.grace=2;
                    self.rescue=0;
                }
            }
            else self.rescue=0;
            if(input.Spell && !training.Attacking(i) && m.dash<=0 && !input.Dash)
            {
                if(i==0 && fight.windCD<=0)
                {
                    fight.windCD=StatCalculator.CooldownSeconds(9,m.combat.fighter.CooldownReductionPercent);
                    fight.windTime=4;
                    fight.windDir=input.Direction==0?m.facing:input.Direction;
                    fight.windX=m.x+fight.windDir*.8f;
                    fight.pulses=0;
                    fight.combined=false;
                }
                if(i==1 && fight.fireCD<=0)
                {
                    fight.fireCD=StatCalculator.CooldownSeconds(8,m.combat.fighter.CooldownReductionPercent);
                    fight.fireDir=input.Direction==0?m.facing:input.Direction;
                    fight.trailTime=3;
                    fight.trailStart=fight.trailEnd=m.x;
                    fight.fireHit=false;
                    fight.fireDashing=true;
                    m.facing=fight.fireDir;
                    m.dash=DashTime;
                    m.dashCount++;
                }
            }
            // 실제로 적 체력이 줄어든 공격만 연출한다.
            float before=training.Models[0].Health;
            int previousMove=m.combat.move;
            int jumps=m.jumps, dashes=m.dashCount;
            // 명중 후 회피한 경우에만 다음 지상타를 보존한다. 재입력 없이는 공격하지 않는다.
            if(input.Dash)
            {
                self.nextStrike=previousMove+1;
                self.link=m.y==0 && (previousMove==0 || previousMove==1) && m.combat.hits!=0
                    ? DashTime+CommandWindow : 0;
            }
            else if(input.Attack || input.Jump || input.Skill || input.Spell)
            {
                if(input.Attack && self.link>0 && m.y==0 && previousMove<0)
                {
                    if(input.Direction!=0)m.facing=input.Direction;
                    training.ResumeStrike(i,self.nextStrike);
                    input.Attack=false;
                }
                self.link=0;
            }
            Simulate(i,input,dt);
            if(m.jumps>jumps && input.Jump)self.leap=new SwingCue{time=fight.time,x=m.x,move=m.jumps};
            if(m.dashCount!=dashes)self.evade=new SwingCue{time=fight.time,x=m.x};
            // 승인된 동작이 시작될 때만 기록한다. 콤보 각 타와 헛스윙도 포함한다.
            if(m.combat.move>=0 && previousMove!=m.combat.move)
            {
                var swing=new SwingCue{time=fight.time,x=m.x,move=training.UsingSkill(i)?4:m.combat.move};
                if(i==0)fight.bladeSwing=swing;
                else fight.spearSwing=swing;
            }
            if(training.Models[0].Health>=before)return;
            ref var attack=ref training.combat[i];
            var weight=training.UsingSkill(i)?HitWeight.Skill:attack.fighter.LastCritical?HitWeight.Critical:
                attack.move==2?HitWeight.Heavy:attack.move==1?HitWeight.Follow:HitWeight.Light;
            int contactMove=training.UsingSkill(i)?HwandoTraining.ContactMoves-1:attack.move;
            if(i==0)fight.bladeMove=contactMove;
            else fight.spearMove=contactMove;
            ref var cue=ref (i==0?ref fight.blade:ref fight.spear);
            BossImpact(ref cue,weight,m.facing,attack.spear?Element.화염:Element.검기,
                Min(2.1f,training.impacts[0].height+.5f));
            attack.stop=cue.Stop;
            m.combat=attack;
        }

        void BossImpact(ref HitCue cue,HitWeight weight,int facing,Element element,float height)
        {
            if(training.Models[0].Defeated)
            {
                weight=HitWeight.Finish;
                fight.finishHold=.2f;
            }
            cue.Record(fight.time,new Vector2(fight.x-facing*.25f,Floor+height),facing,element,weight);
            // 슈퍼아머 구간에 들어온 타격은 나중에 뒤늦게 재생하지 않는다.
            bool committed=HeukgwiTiming.Committed(fight);
            if(weight==HitWeight.Finish || (!committed && weight>HitWeight.Pulse &&
                (weight>fight.recoil.weight || fight.time-fight.recoil.time>=fight.recoil.Stop+.055f)))
                fight.recoil=cue;
            fight.pause=Max(fight.pause,cue.Stop);
            fight.flash=Max(fight.flash,cue.Flash);
        }


        void MagicHit(int i,Element element,float power,HitWeight weight=HitWeight.Pulse)
        {
            ref var fighter=ref training.combat[i].fighter;
            float damage=training.Models[0].ReceiveHit(training.Database,ref fighter,element,power,0,0);
            if(damage>0)
            {
                BossImpact(ref fight.magic,weight,i==0?fight.windDir:fight.fireDir,element,1.2f);
                // 직접 돌진만 시전자 정지. 설치형 회오리는 이후 행동을 방해하지 않는다.
                if(i==1 && weight==HitWeight.Skill)
                    state[i].combat.stop=training.combat[i].stop=fight.magic.Stop;
            }
            state[i].combat.fighter=fighter;
        }


        void TickSpells(float dt)
        {
            var spear=state[1];
            if(fight.trailTime>0)
            {
                fight.trailTime=Max(0,fight.trailTime-dt);
                if(fight.fireDashing)
                {
                    fight.trailEnd=spear.x;
                    if(spear.dash<=0)fight.fireDashing=false;
                    if(!fight.fireHit && spear.y<2 && (fight.x-fight.trailStart)*fight.fireDir>=-.4f &&
                        (fight.x-spear.x)*fight.fireDir<=.7f)
                    {
                        MagicHit(1,Element.화염,200,HitWeight.Skill);
                        fight.fireHit=true;
                    }
                }
            }
            if(fight.windTime<=0)return;
            fight.windX=Clamp(fight.windX+fight.windDir*dt*.6f,-Limit,Limit);
            float ahead=(fight.windX-spear.x)*spear.facing;
            var c=spear.combat;
            bool thrust=c.move>=0 && c.move<=3 && c.frame%8==4;
            bool rush=training.FlameRush(1) && c.clock>=.16f && c.clock<=.32f;
            if(!fight.combined && (rush || thrust) && spear.y<2 && ahead>=-1 && ahead<=(rush?3.5f:3.1f))
            {
                fight.combined=true;
                fight.windTime=5;
                fight.pulses=0;
            }
            fight.windTime=Max(0,fight.windTime-dt);
            float range=fight.combined?1.95f:1.5f;
            if((fight.combined?5:4)-fight.windTime>=(fight.pulses+1)*.5f)
            {
                fight.pulses++;
                if(Abs(fight.windX-fight.x)<=range)
                    MagicHit(0,fight.combined?Element.화염:Element.바람,fight.combined?80:50);
            }
            if(fight.windTime==0 && fight.combined && Abs(fight.windX-fight.x)<=range)
                MagicHit(0,Element.화염,400,HitWeight.Resonance);
        }


        void Claw(int i,ref Survivor survivor,float age,float dt)
        {
            ref var m=ref state[i];
            if((fight.struck&(1<<i))!=0 || survivor.grace>0 || m.combat.fighter.Down)return;
            float ahead=(m.x-fight.x)*fight.dir;
            bool empowered=fight.pattern==HeukgwiMove.Barrage;
            switch(fight.pattern)
            {
                case HeukgwiMove.Rake:
                    if(ahead<-.28f || ahead>2.65f || m.y>1.45f)return;
                    break;
                case HeukgwiMove.Slam:
                    if(Abs(ahead-.55f)>2.1f || m.y>1.05f)return;
                    break;
                default:
                    // 한 틱 사이에 지나간 칼날도 판정한다. 회피한 파동은 재접촉하지 않는다.
                    if(m.y>(empowered?2.45f:2.05f) ||
                        ahead<HeukgwiTiming.Front(age-dt,empowered)-.66f ||
                        ahead>HeukgwiTiming.Front(age,empowered)+.38f)return;
                    break;
            }
            if(m.dash>0 || m.dashSample>=0)
            {
                fight.struck|=1<<i;
                return;
            }
            fight.struck|=1<<i;
            ref var claw=ref (i==0?ref fight.clawA:ref fight.clawB);
            int push=fight.pattern==HeukgwiMove.Slam && ahead<.55f?-fight.dir:fight.dir;
            claw.Record(fight.time,new Vector2(m.x,Floor+m.y+.85f),push,Element.검기,HitWeight.Heavy);
            fight.pause=Max(fight.pause,claw.Stop);
            survivor.grace=.8f;
            survivor.stun=.2f;
            survivor.buffer=survivor.link=0;
            training.Cancel(i);
            m.combat=training.combat[i];
            survivor.rescue=0;
            ref var fighter=ref m.combat.fighter;
            fighter.TakeDamage(DamageCalculator.Hit(training.Models[0].Attack,empowered?125:100,fighter.Defense));
            m.x=Clamp(m.x+push*.38f,-Limit,Limit);
            if(fighter.Down)
            {
                survivor.remaining=Max(5,20-5*survivor.falls++);
                m.y=m.vy=0;
                m.moving=false;
                survivor.stun=0;
            }
            training.combat[i]=m.combat;
        }


        internal void ShowBattle()
        {
            if(!Fighting)return;
            if(!runtimeRoot.gameObject.activeSelf)
            {
                runtimeRoot.gameObject.SetActive(true);
                foreach(var a in actors)a.gameObject.SetActive(true);
            }
            training.bossX=fight.x;
            DrawActors();
            training.Sync();
            training.RenderTrails(Time.deltaTime);
            for(int i=0;i<2;i++)
            {
                float grace=i==0?fight.first.grace:fight.second.grace;
                // 화면에서 실제로 가까운 순서대로 표식을 벌려, 서로 교차할 때도 위치가 뒤집히지 않는다.
                float dx=state[1].x-state[0].x;
                float dy=Abs(state[0].y-state[1].y);
                float crowd=Clamp01((1.75f-Abs(dx))/.92f)*Clamp01(2-dy);
                float near=Clamp01((3.25f-Abs(fight.x-state[i].x))/1.6f);
                float rim=state[i].combat.fighter.Down?0:Max(.50f*crowd,.34f*near);
                int side=(dx<0?-1:1)*(i==0?-1:1);
                float spread=dy<.5f?Max(0,(18-Abs(dx)*32)*.5f):0;
                markers[i].localPosition=new Vector3(side*Ceil(spread),64+Round(5*near),0)/32;
                training.BattleTint(i,state[i].combat.fighter.Down ? new Color(.46f,.53f,.7f,.62f) :
                    grace>.68f && grace<=.8f ? new Color(1,.74f,.70f) :
                    grace>0 && FloorToInt(grace*12)%2==1 ? new Color(1,1,1,.82f) : Color.white,rim);
            }
            village.rite.DrawFight(village,fight,state,training.Models[0],selected);
            // 표식 바로 아래에 눈이 겹치는 경우에만 두 표식을 함께 올린다.
            if(village.rite.SignalNear(markers[0].position) || village.rite.SignalNear(markers[1].position))
                for(int i=0;i<2;i++)markers[i].localPosition+=Vector3.up*(14f/32);
            RenderImpacts();
            MixCombatAudio();
            for(int i=0;i<spells.Length;i++)
            {
                bool wind=i<3;
                var fx=spells[i];
                fx.enabled=training.showWake && (wind?fight.windTime:fight.trailTime)>0 && fight.result==0;
                if(!fx.enabled)continue;
                float x=wind?fight.windX:Lerp(fight.trailStart,fight.trailEnd,(i-3)/6f);
                float y=wind?.45f+i*.54f:.2f;
                fx.transform.position=new Vector3(Round(x*32)/32,Floor+Round(y*32)/32,0);
                fx.sprite=training.BattleEffect(!wind || fight.combined,1+(FloorToInt(fight.time*18)+i*2)%6);
                fx.flipX=wind?i%2==0:fight.fireDir<0;
                fx.color=new Color(1,1,1,wind?.9f:.55f*Clamp01(fight.trailTime*2));
            }
        }


        void RenderImpacts()
        {
            // 동시 타격 시 가장 강한 진동 하나만 카메라에 반영한다.
            training.ShowContact(0,fight.blade,fight.bladeMove,fight.time);
            training.ShowContact(1,fight.spear,fight.spearMove,fight.time);
            Vector2 kick=default;
            if(fight.result==0 && fight.phase>=0)
            {
                bool slam=fight.pattern==HeukgwiMove.Slam;
                bool howl=fight.pattern==HeukgwiMove.Barrage && fight.phase<HeukgwiTiming.Howl;
                float age=howl?fight.phase-.37f:HeukgwiTiming.Age(fight);
                bool last=HeukgwiTiming.Finale(fight);
                float duration=slam?.32f:howl?.68f:last?.21f:.15f;
                if(age>=0 && age<duration)
                {
                    float decay=1-age/duration;
                    float pulse=Cos(age*72)*decay;
                    if(slam)kick=new Vector2(2*Sin(age*58)*decay,6*pulse*decay);
                    else if(howl)kick=new Vector2(Sin(age*45)*decay,3*pulse);
                    else if(fight.pattern==HeukgwiMove.Rake)kick=new Vector2(fight.dir*3*pulse,-2*pulse);
                    else kick=new Vector2(-fight.dir*(last?4:2)*pulse,pulse);
                }
            }
            for(int i=0;i<5;i++)
            {
                var cue=i switch {0=>fight.blade,1=>fight.spear,2=>fight.magic,3=>fight.clawA,_=>fight.clawB};
                var delta=feedback.Render(i,training.showWake?cue:default,fight.time,i<2,1.5f);
                // 두 플레이어의 파편은 공유하고, 피격 반동은 조작 중인 쪽만 합산한다.
                if(i>=3)
                {
                    if(i-3!=selected || cue.weight==HitWeight.None)continue;
                    float age=fight.time-cue.time;
                    if(age>=0 && age<.18f)
                    {
                        float decay=1-age/.18f;
                        kick.x+=cue.direction*4*Cos(age*83)*decay;
                        kick.y+=2*Sin(age*68)*decay;
                    }
                }
                else if(delta.sqrMagnitude>kick.sqrMagnitude)kick=delta;
            }
            kick=Vector2.ClampMagnitude(kick,7);
            var shift=new Vector3(Round(kick.x*impactShake),Round(kick.y*impactShake),0)/32;
            village.rite.ApplyHitCamera(shift);
        }


        void BattleNotice()
        {
            if(!Fighting)return;
            if(fight.result==0 && !state[0].combat.fighter.Down && !state[1].combat.fighter.Down)return;
            var rect=view.pixelRect;
            int down=state[0].combat.fighter.Down?0:1;
            float left=down==0?fight.first.remaining:fight.second.remaining;
            float progress=down==0?fight.second.rescue:fight.first.rescue;
            string message=fight.result==0 ? $"{(down==0?"강림":"이현")} 구조  {CeilToInt(left)}초   ·   A 유지  {FloorToInt(progress*100/3)}%" :
                (fight.result==1?"흑귀 처치":"전투 실패") + (online && selected==1?"   ·   방장 대기":"   ·   R 다시 도전");
            if(noticeStyle==null)
            {
                noticeFont=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},24);
                noticeStyle=new GUIStyle(GUI.skin.box){font=noticeFont,alignment=TextAnchor.MiddleCenter};
            }
            noticeStyle.fontSize=Max(12,(int)(rect.height/32));
            GUI.Box(new Rect(rect.x+rect.width*.32f,rect.y+rect.height*.17f,rect.width*.36f,rect.height*.065f),message,noticeStyle);
        }
    }
}
