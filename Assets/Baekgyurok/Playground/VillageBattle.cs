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
        internal static bool ReadyForCombat(float elapsed) => StoryTime(elapsed) >= Cry + 3.03f;
        internal void DrawFight(MortalVillage scene, TrainingPlayground.Encounter fight,
            TrainingPlayground.Motion[] players, MonsterState boss, int local)
        {
            float t = fight.phase;
            int pose = breathing[FloorToInt(fight.time * 4) % breathing.Length];
            if (t >= 0 && t < .64f) pose = Min(1, (int)(t * 4));
            else if (t >= .64f && t < .94f) pose = Min(13, 2 + (int)((t - .64f) * 40));
            else if (t >= .94f) pose = Min(45, 40 + (int)((t - .94f) * 9));
            if (boss.Defeated) pose = 44;
            fiend.sprite = heukgwi[pose];
            fiend.flipX = fight.dir > 0;
            fiend.transform.position = At(320 + Round(fight.x * 32), 289);
            shade.transform.position = fiend.transform.position + Vector3.down * (3f / 32);
            float alpha = boss.Defeated ? Clamp01(1 - fight.endTime * 1.6f) : 1;
            shade.color = new Color(1,1,1,.86f * alpha);
            fiend.color = fight.flash > 0 ? new Color(3.5f,.16f,.22f,alpha) :
                t >= .42f && t < .64f ? new Color(1.8f,.81f,.83f,alpha) : new Color(1,1,1,alpha);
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
        internal void BattleTint(int i, Color color) => fighters[i].overlay.color = color;
        internal Sprite BattleEffect(bool fire, int frame) => bursts[(fire ? RushHit : WaveHit)-GustHit, frame];
    }

    public sealed partial class TrainingPlayground
    {
        [SerializeField] MortalVillage village;
        [SerializeField, Min(1)] float heukgwiHealth = 600;
        [SerializeField, Min(1)] float heukgwiAttack = 16;

        public struct Encounter : INetworkStruct
        {
            public float time, x, phase, target, flash, endTime;
            public int dir, struck, result;
            public float windCD, fireCD, windTime, windX, trailTime, trailStart, trailEnd;
            public int windDir, pulses, fireDir;
            public NetworkBool combined, fireHit, started;
            public Survivor first, second;
        }

        public struct Survivor : INetworkStruct
        {
            public float grace, rescue, remaining, stun, buffer;
            public int action;
            public int falls;
        }

        [Networked] Encounter SharedFight { get; set; }
        Encounter fight;
        internal float VillageClock => fight.time;
        internal bool Fighting => fight.started;
        readonly SpriteRenderer[] spells = new SpriteRenderer[10];


        void BindVillage()
        {
            village.battle = this;
            training.lessonActive = training.villageBattle = true;
            runtimeRoot.gameObject.SetActive(false);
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


        static PlayerCommand ReadBattle(Keyboard k, bool main)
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
            float before=training.Models[0].Health;
            fight.flash=Max(0,fight.flash-dt);
            fight.windCD=Max(0,fight.windCD-dt);
            fight.fireCD=Max(0,fight.fireCD-dt);
            StepFighter(0,host,ref fight.first,ref fight.second,dt);
            StepFighter(1,guest,ref fight.second,ref fight.first,dt);
            TickSpells(dt);
            if(training.Models[0].Health<before) fight.flash=.125f;
            if(training.Models[0].Defeated) fight.result=1;
            else AttackParty(dt);
            if(state[0].combat.fighter.Down && state[1].combat.fighter.Down) fight.result=-1;
            if(fight.result!=0)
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
        }


        // GDD-005. Only the last combat command survives a short lockout.
        void BufferAction(int i,ref PlayerCommand input,ref Survivor self,float dt)
        {
            ref var m=ref state[i];
            int action=input.Dash?1:input.Skill?2:input.Spell?3:input.Attack?4:input.Jump?5:0;
            self.buffer=Max(0,self.buffer-dt);
            if(action!=0)
            {
                self.action=action;
                self.buffer=.15f;
            }
            input.Dash=input.Skill=input.Spell=input.Attack=input.Jump=false;
            if(self.stun>0)
            {
                self.stun=Max(0,self.stun-dt);
                input=default;
                return;
            }
            if(self.buffer<=0 || m.dash>0)return;
            bool free=!training.Attacking(i);
            switch(self.action)
            {
                case 1 when m.charges>0: input.Dash=true; break;
                case 2 when free && Max(m.combat.drawCooldown,m.combat.flameCooldown)<=dt: input.Skill=true; break;
                case 3 when free && (i==0?fight.windCD:fight.fireCD)<=0: input.Spell=true; break;
                case 4 when free || (m.combat.move<2 && m.combat.Length-m.combat.clock<=.15f):
                    input.Attack=true; break;
                case 5 when free && m.jumps<2: input.Jump=true; break;
                default:return;
            }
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
                    m.facing=fight.fireDir;
                    m.dash=DashTime;
                    m.dashCount++;
                }
            }
            Simulate(i,input,dt);
        }

        void MagicHit(int i,Element element,float power)
        {
            ref var fighter=ref training.combat[i].fighter;
            training.Models[0].ReceiveHit(training.Database,ref fighter,element,power,0,0);
            state[i].combat.fighter=fighter;
        }


        void TickSpells(float dt)
        {
            var spear=state[1];
            if(fight.trailTime>0)
            {
                fight.trailTime=Max(0,fight.trailTime-dt);
                if(fight.trailTime>=3-DashTime-dt)
                {
                    fight.trailEnd=spear.x;
                    if(!fight.fireHit && spear.y<2 && (fight.x-fight.trailStart)*fight.fireDir>=-.4f &&
                        (fight.x-spear.x)*fight.fireDir<=.7f)
                    {
                        MagicHit(1,Element.화염,200);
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
                MagicHit(0,Element.화염,400);
        }


        void AttackParty(float dt)
        {
            float previous=fight.phase;
            fight.phase+=dt;
            if(previous<0 && fight.phase>=0)
            {
                int target=state[0].combat.fighter.Down || (!state[1].combat.fighter.Down &&
                    Abs(state[1].x-fight.x)<Abs(state[0].x-fight.x)) ? 1:0;
                float distance=state[target].x-fight.x;
                fight.dir=distance>0?1:-1;
                fight.target=Clamp(fight.x+fight.dir*Clamp(Abs(distance)-1,0,6),-8,8);
                fight.struck=0;
            }
            if(fight.phase>=.64f && previous<.94f)
                fight.x=MoveTowards(fight.x,fight.target,dt*24);
            if(fight.phase>=.76f && previous<1.02f)
            {
                Claw(0,ref fight.first);
                Claw(1,ref fight.second);
            }
            if(fight.phase>=1.62f)fight.phase=training.Models[0].Health<heukgwiHealth*.5f?-.35f:-.9f;
        }


        void Claw(int i,ref Survivor survivor)
        {
            ref var m=ref state[i];
            float ahead=(m.x-fight.x)*fight.dir;
            if((fight.struck&(1<<i))!=0 || m.dash>0 || survivor.grace>0 || m.y>1.05f ||
                ahead<-.42f || ahead>2.25f || m.combat.fighter.Down)return;
            fight.struck|=1<<i;
            survivor.grace=.8f;
            survivor.stun=.2f;
            survivor.buffer=0;
            training.Cancel(i);
            m.combat=training.combat[i];
            survivor.rescue=0;
            ref var fighter=ref m.combat.fighter;
            fighter.TakeDamage(DamageCalculator.Hit(training.Models[0].Attack,100,fighter.Defense));
            m.x=Clamp(m.x+fight.dir*.38f,-Limit,Limit);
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
                training.BattleTint(i,state[i].combat.fighter.Down ? new Color(.46f,.53f,.7f,.62f) :
                    grace>.68f && grace<=.8f ? new Color(1,.47f,.46f) :
                    grace>0 && FloorToInt(grace*12)%2==1 ? new Color(1,1,1,.5f) : Color.white);
            }
            village.rite.DrawFight(village,fight,state,training.Models[0],selected);
            for(int i=0;i<spells.Length;i++)
            {
                bool wind=i<3;
                var fx=spells[i];
                fx.enabled=(wind?fight.windTime:fight.trailTime)>0 && fight.result==0;
                if(!fx.enabled)continue;
                float x=wind?fight.windX:Lerp(fight.trailStart,fight.trailEnd,(i-3)/6f);
                float y=wind?.45f+i*.54f:.2f;
                fx.transform.position=new Vector3(Round(x*32)/32,Floor+Round(y*32)/32,0);
                fx.sprite=training.BattleEffect(!wind || fight.combined,1+(FloorToInt(fight.time*18)+i*2)%6);
                fx.flipX=wind?i%2==0:fight.fireDir<0;
                fx.color=new Color(1,1,1,wind?.9f:.55f*Clamp01(fight.trailTime*2));
            }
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
