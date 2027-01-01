using Fusion;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        public enum JointStep { None, Rally, Assault, Brief, Advance, Stone, Blade, Cut, Lightning, Stunned, Wind, Travel, Flame, Rush, Impact, Burn, Finish }
        internal const float GuardContact=.56f, GuardBreak=.82f, BriefEnd=16.9f;
        internal const float BladeRelease=.69f;
        const float RushContact=.19f;
        internal const float ClashRun=1.15f, ShockDrop=.91f, KneeContact=.38f;
        internal static float ClashStride(float age)
        {
            // Cover most of the distance before the slow final reach.
            float u=Clamp01(age/ClashRun);
            return 1-Pow(1-u,3);
        }

        public struct JointLesson : INetworkStruct
        {
            public JointStep step;
            public float age;
            public int facing;
            public void Enter(JointStep next){step=next;age=0;}
        }

        // Only the authority (or local simulation) advances this sequence.
        bool TryStartJoint()
        {
            ref var boss=ref training.Models[0];
            if(boss.Health>boss.MaxHealth*.4f || fight.result!=0)return false;
            boss.Health=Max(1,boss.Health);
            fight.finishHold=0;
            // Preserve the normal rescue rules. Both players must participate.
            if(state[0].combat.fighter.Down || state[1].combat.fighter.Down)return true;
            SettleBattle();
            training.ClearTrails();
            fight.first.buffer=fight.second.buffer=fight.first.link=fight.second.link=0;
            fight.first.stun=fight.second.stun=0;
            fight.firstSpell=new SpellCast{serial=fight.firstSpell.serial,ended=true,age=10};
            fight.secondSpell=new SpellCast{serial=fight.secondSpell.serial,ended=true,age=10};
            state[1].combat.flameCooldown=training.combat[1].flameCooldown=0;
            fight.recoil=default;
            fight.pause=0;
            fight.pattern=HeukgwiMove.Barrage;
            fight.phase=0;
            fight.origin=fight.x;
            int dir=fight.x>=0?1:-1;
            fight.dir=-dir;
            fight.target=fight.x-dir*2.3f;
            fight.joint=new JointLesson{step=JointStep.Rally,facing=dir};
            return true;
        }

        void ApproachJoint(int player,float destination,float dt,float speed)
        {
            ref var m=ref state[player];
            float dx=destination-m.x;
            m.x=MoveTowards(m.x,destination,speed*dt);
            m.vy=Min(0,m.vy)-gravity*dt;
            m.y=Max(0,m.y+m.vy*dt);
            if(m.y==0)m.vy=0;
            m.moving=m.x!=destination;
            m.landing=0;
            m.facing=m.moving?(dx<0?-1:1):fight.joint.facing;
        }

        // Allow the full-length spear to clear Gangrim's cape in both directions.
        const float IhyeonBriefDistance=6.38f;
        internal const float BraceLanding=1.14f;
        const float CheckStart=.06f, CheckArrival=.66f;
        const float ShockApproachStart=1.08f, ShockApproachEnd=1.8f;
        static float GuardStride(int player,float age)=>
            InverseLerp(ShockApproachStart+player*.065f,ShockApproachEnd-player*.015f,age);

        void StepIntoGuard(int player,float destination,float age,float dt)
        {
            // Sample the same weight transfer as the cels, without storing a new network origin.
            float Progress(float time)=>SmoothStep(0,1,InverseLerp(.11f,.88f,GuardStride(player,time)));
            float before=Progress(age-dt), now=Progress(age);
            ref var m=ref state[player];
            m.x=now>=1?destination:Lerp(m.x,destination,InverseLerp(before,1,now));
            m.moving=now>before && now<1;
            m.facing=fight.joint.facing;
            m.landing=0;
        }
        const float WindOffset=2.3f;

        internal const float LaneCutIn=1.19f, LaneCutOut=1.88f;
        const float RearGuard=8.42f;
        const float SpearMark=5.1f;
        const float VaultStart=1.28f, VaultDuration=.58f, VaultHeight=2.32f;
        const float VaultEnd=VaultStart+VaultDuration;
        static float Vault(float age)=>InverseLerp(VaultStart,VaultEnd,age);

        // Exchange lanes during the wind shot, before accepting the spear input.
        void ClearFlameLane(int dir,float age)
        {
            ref var lead=ref state[0];
            float load=SmoothStep(0,1,InverseLerp(1.06f,LaneCutIn,age));
            float slide=SmoothStep(0,1,InverseLerp(LaneCutIn,LaneCutOut,age));
            float plant=SmoothStep(0,1,InverseLerp(LaneCutOut,2.14f,age));
            float distance=Lerp(WindOffset+.3f*load,RearGuard-.48f,slide)+.48f*plant;
            lead.x=fight.x-dir*distance;
            lead.y=lead.vy=0;
            lead.facing=dir;
            lead.moving=false;

            // Sample the same grounded handoff on every replay, including late snapshots.
            ref var spear=ref state[1];
            float u=Vault(age);
            // A short loading step, then carry forward momentum through touchdown.
            float space=SmoothStep(0,1,InverseLerp(.92f,1.18f,age));
            float brake=Clamp01((age-VaultEnd)/.16f);
            spear.x=fight.x-dir*(SpearMark+space*(1-u)+.12f*u*(1-brake)*(1-brake));
            spear.y=4*VaultHeight*u*(1-u);
            spear.vy=u>0 && u<1?4*VaultHeight*(1-2*u)/VaultDuration:0;
            spear.facing=dir;
            spear.moving=false;
        }
        void RunJoint(float dt,PlayerCommand host,PlayerCommand guest)
        {
            ref var lesson=ref fight.joint;
            ref var boss=ref training.Models[0];
            // Stretch only the gathering beat. Pose, wind, camera and audio sample this same clock.
            float beatDelta=dt;
            if(lesson.step==JointStep.Travel && lesson.age<.32f)
                beatDelta-=.6f*Min(dt,(.32f-lesson.age)/.4f);
            lesson.age+=beatDelta;
            float t=lesson.age;
            int dir=lesson.facing;
            bool slow=lesson.step==JointStep.Wind || lesson.step==JointStep.Flame || lesson.step==JointStep.Stunned;
            fight.poseTime+=beatDelta*(slow?.22f:1);
            training.bossX=fight.x;
            training.spellContacts[0]=training.spellContacts[1]=default;
            if(lesson.step==JointStep.Rally)
            {
                fight.phase=t<HeukgwiTiming.Howl?t:-1;
                fight.x=Lerp(fight.origin,dir*6.7f,SmoothStep(0,1,t/1.48f));
                ApproachJoint(0,0,dt,8);
                ApproachJoint(1,-8*dir,dt,10);
                if(t>=1.72f)lesson.Enter(JointStep.Assault);
                return;
            }
            if(lesson.step==JointStep.Assault)
            {
                float leap=InverseLerp(.17f,GuardContact,t);
                float slip=SmoothStep(0,1,InverseLerp(GuardContact+.08f,GuardBreak,t));
                float launch=InverseLerp(GuardBreak,BraceLanding,t);
                float skid=InverseLerp(BraceLanding,1.56f,t);
                fight.x=dir*(Lerp(6.7f,98/32f,leap*leap)-.24f*slip+
                    .88f*SmoothStep(0,1,InverseLerp(GuardBreak,1.37f,t)));
                state[0].x=-dir*(.24f*slip+2.48f*launch+1.24f*skid*(2-skid));
                state[0].y=.44f*4*launch*(1-launch);
                if(t>=1.58f){state[0].y=0;lesson.Enter(JointStep.Brief);}
                return;
            }
            if(lesson.step==JointStep.Brief)
            {
                // Absolute marks keep the braking stride identical on replay and late snapshots.
                float approach=SmoothStep(0,1,InverseLerp(CheckStart,CheckArrival,t));
                float halfStep=SmoothStep(0,1,InverseLerp(1.22f,1.59f,t))
                    -SmoothStep(0,1,InverseLerp(2.46f,2.82f,t));
                state[1].x=dir*(Round(halfStep*6)/32f-Lerp(8,IhyeonBriefDistance,approach));
                state[1].moving=t>CheckStart && t<CheckArrival;
                state[1].facing=dir;
                state[0].facing=t>12.78f && t<15.13f?-dir:dir;
                if(t>=BriefEnd)lesson.Enter(JointStep.Advance);
                return;
            }
            if(lesson.step==JointStep.Advance)
            {
                float progress=ClashStride(t);
                fight.x=dir*Lerp(3.7025f,2.68f,progress);
                state[0].x=dir*Lerp(-3.96f,-1.82f,progress);
                state[1].x=dir*Lerp(-IhyeonBriefDistance,-4.08f,progress);
                state[0].moving=state[1].moving=t<ClashRun;
                if(t>=ClashRun)lesson.Enter(JointStep.Stone);
                return;
            }
            if(lesson.step==JointStep.Stone)
            {
                float drift=1-1/(1+t*.85f);
                fight.x=dir*Lerp(2.68f,2.4f,drift);
                if(guest.Spell && SpellSystem.Cast(ref fight.secondSpell,SpellId.Thunderstone,1,0,dir,
                    state[1].combat.fighter.CooldownReductionPercent))
                    lesson.Enter(JointStep.Blade);
                return;
            }
            if(lesson.step==JointStep.Blade)
            {
                // Hold the installation until the partner acts. No free damage during input waits.
                fight.secondSpell.age=Min(.58f,t);
                if(host.PrimaryClick)lesson.Enter(JointStep.Cut);
                return;
            }
            if(lesson.step==JointStep.Cut)
            {
                fight.secondSpell.age=Min(.68f,fight.secondSpell.age+dt);
                if(t<BladeRelease)return;
                StepFighter(0,new PlayerCommand{Attack=t-dt<BladeRelease},ref fight.first,ref fight.second,dt);
                TickCast(ref fight.secondSpell,dt);
                boss.Health=Max(1,boss.Health);
                if(fight.secondSpell.reaction==ResonanceId.StormBlades)
                    lesson.Enter(JointStep.Lightning);
                else if(t>BladeRelease+.8f)
                {
                    training.Cancel(0);
                    state[0].combat=training.combat[0];
                    lesson.Enter(JointStep.Blade);
                }
                return;
            }
            if(lesson.step==JointStep.Lightning || lesson.step==JointStep.Stunned)
            {
                fight.secondSpell.age+=dt;
                fight.secondSpell.cooldown=Max(0,fight.secondSpell.cooldown-dt);
                if(lesson.step==JointStep.Lightning)
                {
                    StepFighter(0,default,ref fight.first,ref fight.second,dt);
                    boss.Health=Max(1,boss.Health);
                    if(t>=ShockDrop)lesson.Enter(JointStep.Stunned);
                }
                else if(t>ShockApproachStart)
                {
                    StepIntoGuard(0,fight.x-dir*WindOffset,t,dt);
                    StepIntoGuard(1,fight.x-dir*SpearMark,t,dt);
                    if(t>=ShockApproachEnd)lesson.Enter(JointStep.Wind);
                }
                return;
            }
            if(lesson.step==JointStep.Wind)
            {
                if(!host.Spell)return;
                StepFighter(0,new PlayerCommand{Spell=true},ref fight.first,ref fight.second,dt);
                if(!fight.firstSpell.ended)lesson.Enter(JointStep.Travel);
                return;
            }
            if(lesson.step==JointStep.Flame)
            {
                if(!guest.PrimaryClick)return;
                lesson.Enter(JointStep.Rush);
            }
            if(lesson.step==JointStep.Impact)
            {
                if(t>=.13f)lesson.Enter(JointStep.Burn);
                return;
            }
            // Hold the spell clock through the palms meeting, then ease into the approach.
            if(lesson.step==JointStep.Travel)
            {
                ClearFlameLane(dir,t);
                if(t<.36f)return;
            }
            float delta=lesson.step==JointStep.Travel && t>2.21f?dt*.55f:dt;
            fight.firstSpell.cooldown=Max(0,fight.firstSpell.cooldown-delta);
            if(lesson.step==JointStep.Rush || lesson.step==JointStep.Burn)
            {
                bool launch=lesson.step==JointStep.Rush && lesson.age==0;
                StepFighter(1,new PlayerCommand{Skill=launch,Direction=launch?dir:0},ref fight.second,ref fight.first,delta);
                if(launch && !training.FlameRush(1)){lesson.Enter(JointStep.Flame);return;}
                if(training.FlameRush(1))
                {
                    float follow=SmoothStep(0,1,InverseLerp(.115f,.46f,state[1].combat.clock));
                    state[0].x=fight.x-dir*Lerp(RearGuard,6.16f,follow);
                }
                else if(lesson.step==JointStep.Burn && t>=.6f)
                {
                    // Recover outside the foreground fire after the full spear travel.
                    float retreat=SmoothStep(0,1,InverseLerp(.6f,1.12f,t));
                    float endOffset=SpearMark-HwandoTraining.FlameDistance/32f;
                    state[1].x=fight.x-dir*Lerp(endOffset,3.28f,retreat);
                }
                boss.Health=Max(1,boss.Health);
            }
            TickSpells(delta);
            if(lesson.step==JointStep.Travel && Abs(fight.x-fight.firstSpell.x)<=.08f)
                lesson.Enter(JointStep.Flame);
            if(lesson.step==JointStep.Rush && fight.firstSpell.reaction==ResonanceId.FireVortex)
                lesson.Enter(JointStep.Impact);
            if(lesson.step==JointStep.Burn && fight.firstSpell.ended)
            {
                boss.Health=0;
                fight.result=1;
                fight.finishHold=.24f;
                lesson.Enter(JointStep.Finish);
            }
            else
            {
                boss.Health=Max(1,boss.Health);
                fight.finishHold=0;
                if(fight.firstSpell.ended)TryStartJoint();
            }
        }

    }
}
