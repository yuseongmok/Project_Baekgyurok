using Fusion;
using Shot = Baekgyurok.Playground.TrainingPlayground.JointStep;
using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class VillageRite
    {
        static readonly int JointRadiance=Shader.PropertyToID("_JointRadiance");
        static readonly int JointSource=Shader.PropertyToID("_JointSource");

        internal void LightResonance(Vector2 point,Color color,float power,float radius)
        {
            var radiance=new Vector4(color.r,color.g,color.b,power);
            if(villageDepth)
            {
                villageDepth.SetVector(JointRadiance,radiance);
                villageDepth.SetVector(JointSource,new Vector4(320+32*point.x,180-32*point.y,1/(32*radius),0));
            }
            if(moonlitFiend)
            {
                moonlitFiend.SetVector(JointRadiance,radiance);
                float side=(point.x-fiend.transform.position.x)*(fiend.flipX?-1:1);
                moonlitFiend.SetVector(JointSource,new Vector4(Clamp(side,-1,1),Clamp01(1-Abs(side)/radius),0,0));
            }
        }


        internal Sprite LastGuard(float t)
        {
            if(t<.32f)return action[Min(3,FloorToInt(t*12))];
            if(t<TrainingPlayground.GuardBreak)return lockFrames[Clamp(FloorToInt((t-.5f)*16),0,5)];
            return action[recoverFrames[GuardKey(t-TrainingPlayground.GuardBreak,recoverKeys)]];
        }

        // Sample the shared lesson clock directly, including indefinite input holds.
        internal void ApplyHitCamera(Vector3 offset,TrainingPlayground.Encounter encounter,float shake)
        {
            var step=encounter.joint.step;
            float t=step==Shot.Finish?encounter.endTime:encounter.joint.age;
            int dir=encounter.joint.facing;
            float boss=encounter.x*dir;
            float x=0,y=0,z=1;
            Vector2 impulse=default;
            float Ease(float start,float end)=>SmoothStep(0,1,InverseLerp(start,end,t));
            switch(step)
            {
                case Shot.Rally:
                    // Close on the inhale, then let the expanding wave reveal the lane.
                    float roar=t-HeukgwiTiming.RoarStart;
                    float pressure=Ease(HeukgwiTiming.RoarStart,HeukgwiTiming.RoarStart+.29f);
                    z=1+Ease(.04f,HeukgwiTiming.RoarStart)-.5f*pressure;
                    x=boss-.55f-2.85f*PixelCameraMotion.Follow(t/1.68f,.18f,.025f);
                    y=-1.85f+.52f*Ease(.04f,.37f)-.51f*Ease(.72f,1.52f);
                    impulse=PixelCameraMotion.Recoil(roar,.46f,new Vector2(-6,9));
                    break;
                case Shot.Assault:
                    float contact=t-TrainingPlayground.GuardContact;
                    float releaseTime=t-TrainingPlayground.GuardBreak;
                    float landing=t-TrainingPlayground.BraceLanding;
                    float strike=PixelCameraMotion.Follow(InverseLerp(.17f,.65f,t),.18f,.045f);
                    // Hold the blade contact through the lock. Chase the throw only after it breaks.
                    float follow=PixelCameraMotion.Follow(InverseLerp(TrainingPlayground.GuardBreak,1.43f,t),.09f,.055f);
                    float skid=Ease(TrainingPlayground.BraceLanding,1.58f);
                    x=Lerp(3.3f,1.25f,strike)-5.05f*follow-1.18f*skid;
                    y=-1.84f+.19f*strike+.34f*PixelCameraMotion.Punch(releaseTime,.14f,.02f,.17f)
                        -.24f*PixelCameraMotion.Punch(landing,.055f,.03f,.28f)+.11f*skid;
                    z=1.5f+.5f*Ease(.33f,.53f)+.48f*PixelCameraMotion.Punch(contact,.032f,.19f,.13f);
                    impulse=PixelCameraMotion.Recoil(contact,.20f,new Vector2(-12,5))
                        +PixelCameraMotion.Recoil(releaseTime,.27f,new Vector2(-12,3))
                        +PixelCameraMotion.Recoil(landing,.29f,new Vector2(-3,-10));
                    break;
                case Shot.Brief:
                    // Cut between lines on the charge cue and the call to advance.
                    // Keep integer magnification through each shot, easing only the framing.
                    bool close=t<4.61f || (t>=9.22f && t<15.32f);
                    z=close?2:1;
                    x=-4.98f+.36f*Ease(2.56f,4.46f)-.36f*Ease(9.22f,10.65f)
                        +.28f*Ease(13.21f,15.14f);
                    y=-1.54f+.14f*Ease(9.22f,10.65f);
                    break;
                case Shot.Advance:
                    // Catch up after the push-off, then settle before the first input.
                    float drive=PixelCameraMotion.Follow(t/TrainingPlayground.ClashRun,.085f,.045f);
                    x=Lerp(-1.72f,-.66f,drive);
                    y=-1.62f-.35f*PixelCameraMotion.Punch(t,.23f,.12f,.54f);
                    z=1+.5f*Ease(.055f,.29f)+.5f*Ease(.38f,.88f);
                    impulse=PixelCameraMotion.Recoil(t-.16f,.24f,new Vector2(-5,-3));
                    break;
                case Shot.Stone:
                case Shot.Blade:
                    x=-.66f;
                    y=-1.62f;
                    z=2;
                    if(step==Shot.Blade)
                        impulse=PixelCameraMotion.Recoil(t,.18f,new Vector2(1,-4));
                    break;
                case Shot.Cut:
                    // Load against the cut. Do not fire the impact until resonance is confirmed.
                    float draw=Ease(.05f,TrainingPlayground.BladeRelease-.06f);
                    x=-.66f-.62f*draw;
                    y=-1.62f+.27f*draw;
                    z=2;
                    break;
                case Shot.Lightning:
                    // Hold the first flash on the blade, then follow the six-way release.
                    float spread=PixelCameraMotion.Follow(t/.53f,.24f,.065f);
                    x=-1.28f+1.24f*spread;
                    y=-1.35f-.27f*spread+.18f*PixelCameraMotion.Punch(t,.055f,.04f,.2f);
                    z=2+.5f*PixelCameraMotion.Punch(t,.028f,.085f,.13f)-.5f*Ease(.19f,.37f);
                    impulse=PixelCameraMotion.Recoil(t,.21f,new Vector2(11,6))
                        +PixelCameraMotion.Recoil(t-.11f,.13f,new Vector2(-4,3))
                        +PixelCameraMotion.Recoil(t-.25f,.2f,new Vector2(3,-6))
                        +PixelCameraMotion.Recoil(t-.48f,.18f,new Vector2(1,-3));
                    break;
                case Shot.Stunned:
                    x=Lerp(-.04f,boss-2.3f,Ease(.66f,1.5f));
                    y=-1.62f;
                    z=1.5f;
                    break;
                case Shot.Wind:
                    x=boss-2.3f;
                    y=-1.62f;
                    z=1.5f;
                    break;
                case Shot.Travel:
                    // Gather on the palms, lift with the wind, then make room for the vault.
                    float palms=PixelCameraMotion.Punch(t,.29f,.13f,.31f);
                    float retreat=PixelCameraMotion.Follow(InverseLerp(.72f,2.31f,t),.06f,.045f);
                    x=boss-2.3f-.52f*Ease(0,.32f)-1.88f*retreat;
                    y=-1.62f-.26f*palms+.86f*Ease(.36f,1.08f)-.67f*Ease(1.65f,2.24f);
                    z=1.5f+.5f*palms;
                    impulse=PixelCameraMotion.Recoil(t-.34f,.29f,new Vector2(-2,7))
                        +PixelCameraMotion.Recoil(t-.76f,.39f,new Vector2(2,4));
                    break;
                case Shot.Flame:
                case Shot.Rush:
                case Shot.Impact:
                    // No drift during partner input. Trail the spear, then brake on contact.
                    float dash=step==Shot.Flame?0:step==Shot.Impact?1:Ease(.045f,.18f);
                    float catchUp=step==Shot.Impact?Ease(0,.13f):0;
                    x=boss-4.7f+1.02f*dash-.29f*catchUp;
                    y=-1.43f-.26f*dash+.15f*catchUp;
                    z=1.5f;
                    if(step==Shot.Rush)impulse=PixelCameraMotion.Recoil(t,.16f,new Vector2(-5,-2));
                    if(step==Shot.Impact)impulse=PixelCameraMotion.Recoil(t,.13f,new Vector2(12,4));
                    break;
                case Shot.Burn:
                    float release=Ease(.24f,.47f);
                    float strain=Ease(3.15f,4.24f);
                    float surge=PixelCameraMotion.Follow(t/.54f,.18f,.035f);
                    // Draw in on the silhouette, then lock the frame through the silent hold.
                    float tighten=Ease(4.24f,TrainingPlayground.SealTime-.09f);
                    x=boss-3.97f+1.31f*surge+.92f*strain-.64f*tighten;
                    y=-1.54f+.91f*surge-.63f*release+.34f*strain-.72f*tighten;
                    z=1.5f-.5f*release+.5f*strain;
                    impulse=PixelCameraMotion.Recoil(t-.31f,.28f,new Vector2(3,11));
                    break;
                case Shot.Finish:
                    float shock=t-TrainingPlayground.SealBreakDelay;
                    // Let the shock front cross the frame before revealing the whole village.
                    float blast=SmoothStep(0,1,InverseLerp(.12f,.38f,shock));
                    float lift=SmoothStep(0,1,InverseLerp(0,.35f,shock));
                    float rest=Ease(.94f,1.39f);
                    float settle=Ease(.91f,1.39f);
                    x=boss-2.38f+.62f*lift-2.96f*settle;
                    y=-1.64f+1.08f*lift-1.14f*settle;
                    z=1+.5f*(1-blast+rest);
                    impulse=PixelCameraMotion.Recoil(shock,.36f,new Vector2(-4,13))
                        +PixelCameraMotion.Recoil(shock-.07f,.24f,new Vector2(-8,-3))
                        +PixelCameraMotion.Recoil(shock-.14f,.21f,new Vector2(5,4));
                    if(t>=TrainingPlayground.EdictStart && t<TrainingPlayground.SummonsStart)
                    {
                        float age=TrainingPlayground.EdictBeat(t-TrainingPlayground.EdictStart);
                        float Rise(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,age));
                        float reveal=Rise(0,3.18f);
                        float answer=Rise(14.12f,15.46f);
                        float approach=1.5f-.5f*reveal;
                        float anchor=3*(1-1/approach);
                        x=x*anchor-2.2f*answer;
                        y=y*anchor-2.04f*answer;
                        // Leave room for recoil even at the widest part of the pullback.
                        z=approach+answer+.04f*reveal*(1-answer)*Clamp01(shake);
                        Vector2 Toll(float at,float strength)
                        {
                            float dt=t-TrainingPlayground.EdictStart-at;
                            return strength*(PixelCameraMotion.Recoil(dt,.49f,new Vector2(1,-6))
                                +PixelCameraMotion.Recoil(dt-.14f,.8f,new Vector2(-1,3)));
                        }
                        impulse=Toll(1.36f,1.3f)+Toll(3.12f,.64f)+Toll(TrainingPlayground.EdictOrderHit,.9f)
                            +Toll(TrainingPlayground.EdictReturnHit,1.12f)+Toll(TrainingPlayground.EdictRelease,.85f);
                    }
                    if(t>=TrainingPlayground.SummonsStart)
                    {
                        float u=t-TrainingPlayground.SummonsStart;
                        // Cut on the gate flare and in the gaps between balloons.
                        // Hold integer scale through each line so the speaker stays readable.
                        float Pan(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,u));
                        if(u<.32f)
                        {
                            x=-2.2f;
                            y=-2.04f;
                            z=2;
                        }
                        else if(u<8.38f)
                        {
                            float arrival=PixelCameraMotion.Follow(InverseLerp(.72f,1.72f,u),.06f,.026f);
                            x=-3.60f-.74f*Pan(.54f,.96f)
                                +.23f*arrival+.20f*Pan(2.75f,3.53f)-.43f*Pan(5.68f,6.52f);
                            y=-2.08f+.10f*arrival;
                            z=2;
                        }
                        else if(u<13.97f)
                        {
                            // Stay on the messenger and Gangrim through the lowered gaze.
                            x=-5.76f+.19f*Pan(8.98f,10.07f)-.09f*Pan(11.02f,11.78f);
                            y=-2.31f-.06f*Pan(9.16f,10.05f);
                            z=3;
                        }
                        else
                        {
                            x=-3.54f+.75f*Pan(14.34f,15.17f);
                            y=-2.19f;
                            z=2.5f;
                        }
                        impulse=PixelCameraMotion.Recoil(u-.32f,.26f,new Vector2(-5,2))
                            +PixelCameraMotion.Recoil(u-8.46f,.2f,new Vector2(0,2));
                    }
                    break;
            }
            bool cinematic=step!=Shot.None;
            if(cinematic)
            {
                impulse.x*=dir;
                float peak=step==Shot.Finish?1-Ease(TrainingPlayground.SealBreakDelay+.025f,.18f):
                    step==Shot.Burn?Ease(4.24f,TrainingPlayground.SealTime-.09f):0;
                z+=.5f*peak;
                Vector2 kick=Vector2.ClampMagnitude((Vector2)offset*32+impulse*shake,13*shake);
                // Never round the wide lane-change shot up to a tighter pixel scale.
                bool closeHands=step==Shot.Travel && t<.74f;
                bool summons=step==Shot.Finish && t>=TrainingPlayground.EdictStart;
                float limit=summons?5:step>=Shot.Stunned?(peak>0 || closeHands?2:1.5f):2.5f;
                TrackingCenter=PixelCameraMotion.Frame(lens,new Vector2(x*dir,y),z,kick,limit,
                    summons && t<TrainingPlayground.SummonsStart);
            }
            else
            {
                lens.orthographicSize=5.625f;
                lens.transform.position=Vector3.back*10+offset;
            }
            playerHud.FollowShake(cinematic?Vector3.down*20:offset);
            bossGauge.FollowShake(cinematic?Vector3.up*20:offset);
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
        static readonly int ImpactId=Shader.PropertyToID("_BattleImpact");
        static readonly int GustId=Shader.PropertyToID("_BattleGust");

        // 현세 배경의 월드 픽셀 좌표. 공유된 전투 시각만 샘플링해 지연된 프레임도 같은 위치에서 재생한다.
        void ReactVillage(TrainingPlayground.Encounter f)
        {
            if(!villageShade)return;
            Vector4 impact=default, gust=default;
            if(f.result==0 && f.phase>=0)
            {
                bool roar=f.pattern==HeukgwiMove.Barrage && f.phase<HeukgwiTiming.Howl;
                bool wave=!roar && (f.pattern==HeukgwiMove.Slash || f.pattern==HeukgwiMove.Barrage);
                bool slam=f.pattern==HeukgwiMove.Slam;
                float age=roar?f.phase-HeukgwiTiming.RoarStart:HeukgwiTiming.Age(f);
                float duration=roar?HeukgwiTiming.RoarRest-HeukgwiTiming.RoarStart:slam?1f:wave?HeukgwiTiming.Active(f.pattern):.72f;
                if(age>=0 && age<duration)
                {
                    float origin=320+Round(f.x*32);
                    if(slam)origin=320+Round(f.target*32)+18*f.dir;
                    if(!slam && !wave && !roar)origin+=36*f.dir;
                    float radius=wave?Round(32*HeukgwiTiming.Front(age,HeukgwiTiming.BarrageShot(f))):
                        Round(age*(roar?640:slam?520:340));
                    float fade=1-SmoothStep(0,1,InverseLerp(duration*.78f,duration,age));
                    float power=roar?.9f:slam?1:HeukgwiTiming.Finale(f)?1:wave?.72f:.65f;
                    impact=new Vector4(origin,radius,power*fade,roar?4:slam?2:wave?3:1);

                    // 혼등의 매듭은 고정한다. 파면이 등불에 도달한 뒤에만 감쇠 진동한다.
                    float offset=444-origin;
                    float distance=wave || (!slam && !roar)?offset*f.dir:Abs(offset);
                    float passed=radius-distance;
                    if(passed>=0 && distance>=-14)
                    {
                        float beat=wave?passed/630f:age-Max(0,distance)/(roar?640:slam?520:340);
                        float swing=Sin(beat*19)*Exp(-beat*4)*power*fade;
                        float sign=wave || (!slam && !roar)?f.dir:Sign(offset);
                        gust.z=Round(8*sign*swing);
                        gust.w=Abs(swing);
                    }
                    gust.x=age;
                    gust.y=f.dir;
                }
            }
            villageShade.SetVector(ImpactId,impact);
            villageShade.SetVector(GustId,gust);
        }

        internal void DrawFight(MortalVillage scene, TrainingPlayground.Encounter fight,
            TrainingPlayground.Motion[] players, MonsterState boss, int local)
        {
            // 대기와 공격은 같은 월드 픽셀 기준점을 공유한다.
            Sprite idle=BreathPose(fight.poseTime);
            if (boss.Defeated && fight.endTime>=fight.finishHold) idle=heukgwi[44];
            // 공격 예고와 발톱 판정 중에는 실제 공격 실루엣을 유지한다.
            int reaction=RecoilFrame(fight);
            fiend.sprite = reaction<0 ? AttackPose(fight,idle) : recoilFrames[reaction];
            bool vanishing=fight.joint.step==TrainingPlayground.JointStep.Finish;
            if(vanishing)fiend.sprite=ResistVortex(TrainingPlayground.SealTime);
            else if(fight.joint.step==TrainingPlayground.JointStep.Burn)
                fiend.sprite=ResistVortex(fight.joint.age);
            fiend.flipX = fight.dir > 0;
            fiend.transform.position = At(320 + Round(fight.x * 32), 289);
            var beat=fight.joint.step;
            float ageJoint=fight.joint.age;
            if(beat>=TrainingPlayground.JointStep.Advance && beat<=TrainingPlayground.JointStep.Cut)
            {
                float leap=beat==TrainingPlayground.JointStep.Advance?TrainingPlayground.ClashStride(ageJoint):1;
                int airborne=beat==TrainingPlayground.JointStep.Advance?Min(9,FloorToInt(leap*10)):
                    beat==TrainingPlayground.JointStep.Stone?9+Min(1,FloorToInt(ageJoint*1.4f)):
                    beat==TrainingPlayground.JointStep.Blade?11+Min(1,FloorToInt(ageJoint*1.6f)):13;
                fiend.sprite=heukgwi[airborne];
                fiend.transform.position+=Vector3.up*(Round(14*Sin(PI*leap)+6*leap)/32);
            }
            if(beat==TrainingPlayground.JointStep.Lightning)
                fiend.sprite=ageJoint<.78f?recoilFrames[ageJoint<.08f?1:ageJoint<.16f?2:
                    ageJoint<.34f?3:ageJoint<.45f?2:ageJoint<.57f?3:ageJoint<.69f?2:1]:collapse[0];
            if(beat==TrainingPlayground.JointStep.Stunned)
                fiend.sprite=collapse[ageJoint<.16f?1:ageJoint<TrainingPlayground.KneeContact?2:
                    ageJoint<.49f?3:ageJoint<.70f?4:ageJoint<.81f?3:4];
            if(beat>=TrainingPlayground.JointStep.Wind && beat<=TrainingPlayground.JointStep.Impact)
                fiend.sprite=collapse[beat==TrainingPlayground.JointStep.Wind?4:
                    beat==TrainingPlayground.JointStep.Travel && ageJoint<.7f?3:2];
            if(fight.joint.step==TrainingPlayground.JointStep.Assault)
            {
                float t=fight.joint.age;
                float leap=InverseLerp(.17f,TrainingPlayground.GuardContact,t);
                fiend.sprite=t<.17f?attackFrames[SlamStart]:t<TrainingPlayground.GuardContact?
                    heukgwi[FloorToInt(leap*14)]:t<TrainingPlayground.GuardBreak?
                    heukgwi[14+Clamp(FloorToInt((t-.5f)*16),0,5)]:
                    heukgwi[34+GuardKey(t-TrainingPlayground.GuardBreak,recoilKeys)];
                fiend.transform.position+=Vector3.up*(Round(18*Sin(PI*leap))/32);
            }
            shade.transform.position = fiend.transform.position + Vector3.down * (3f / 32);
            DrawClaws(fight);
            ReactVillage(fight);
            float alpha = boss.Defeated ? Clamp01(1 - Max(0,fight.endTime-fight.finishHold) * 1.6f) : 1;
            if(vanishing)alpha=1-SmoothStep(0,1,fight.endTime/.72f);
            if(moonlitFiend)moonlitFiend.SetFloat("_Disperse",vanishing?Clamp01(fight.endTime/.72f):0);
            shade.color = new Color(1,1,1,.86f * alpha);
            // 눈의 발광과 피격이 겹치면 공격 예고를 우선한다.
            float age=HeukgwiTiming.Age(fight);
            bool warning=fight.phase>=0 && age>=-HeukgwiTiming.Lock && age<0;
            float flash=Max(fight.magic.WhiteAt(fight.time),
                Max(fight.blade.WhiteAt(fight.time),fight.spear.WhiteAt(fight.time)));
            if(vanishing)flash=HitCue.WhitePulse(HitWeight.Finish,fight.endTime);
            else if(beat==TrainingPlayground.JointStep.Burn && fight.firstSpell.pulses>0)
                flash=HitCue.WhitePulse(HitWeight.Pulse,TrainingPlayground.VortexHitAge(fight.firstSpell));
            else if(warning)flash*=.26f;
            else if(fight.phase>=0 && age>=0 && age<.18f)flash*=.55f;
            if(beat==TrainingPlayground.JointStep.Lightning)
            {
                float spark=Max(Clamp01(1-Abs(ageJoint-.24f)/.057f),Clamp01(1-Abs(ageJoint-.48f)/.05f));
                flash=Max(flash,Max(.96f*(1-SmoothStep(0,1,ageJoint/.085f)),spark*.43f));
            }
            if(beat==TrainingPlayground.JointStep.Stunned)
                flash=Max(flash,.17f*Clamp01(1-Abs(ageJoint-.72f)/.052f));
            // Project the existing discharge atlas through the current full-body cel.
            if(moonlitFiend)
            {
                bool shocked=beat==TrainingPlayground.JointStep.Lightning || beat==TrainingPlayground.JointStep.Stunned;
                float elapsed=ageJoint+(beat==TrainingPlayground.JointStep.Stunned?TrainingPlayground.ShockDrop:0);
                float strength=shocked?TrainingPlayground.ShockEnergy(elapsed):0;

                moonlitFiend.SetVector("_Shock",new Vector4(elapsed,strength,fiend.sprite.pivot.x,fiend.sprite.pivot.y));
            }
            bool burning=beat==TrainingPlayground.JointStep.Burn;
            float silhouette=vanishing?1:burning?TrainingPlayground.SealSilhouette(ageJoint):0;
            if(burning)flash*=(1-.66f*LastStrain(ageJoint))*(1-silhouette);
            LightFiend(fight.time,1-.8f*flash);
            if(moonlitFiend)moonlitFiend.SetFloat("_Silhouette",silhouette);
            if(moonlitFiend)moonlitFiend.SetFloat("_HitWhite",flash);
            fiend.color=new Color(1,1,1+(WarningFlash(fight)?.18f:0),alpha);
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
            playerHud.Cooldowns(local==0 ? c.drawCooldown : c.flameCooldown, local==0 ? fight.firstSpell.cooldown : fight.secondSpell.cooldown);
            playerHud.Sample(scene,4,local);
        }
    }

    public sealed partial class HwandoTraining
    {
        readonly Material[] battleRims=new Material[2];
        static readonly int RimId=Shader.PropertyToID("_Rim");

        internal void PresentWindCast(int slot)=>Acting(0,fighters[0].frames[slot]);
        readonly Sprite[] villageSpearWatch=new Sprite[4];

        internal void PrepareVillageWatch()
        {
            if(villageSpearWatch[0])return;
            var sheet=Resources.Load<Texture2D>("IhyeonWatchC2");
            for(int i=0;i<villageSpearWatch.Length;i++)
                villageSpearWatch[i]=Sprite.Create(sheet,new Rect(i*96,0,96,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
        }
        internal void PresentVillageWatch(int frame)=>Acting(1,villageSpearWatch[frame]);
        internal void PresentBriefSpear(int slot)=>Acting(1,slot==40?villageSpearWatch[0]:fighters[1].spears[slot]);
        internal void PresentJointRun(int i,int frame)=>Acting(i,fighters[i].Sheet(combat[i])[47+frame]);

        internal SpriteRenderer BattleBody(int i)=>fighters[i].overlay.enabled?fighters[i].overlay:fighters[i].actor;

        internal void RegisterJointLight(PixelStageLight light)
        {
            foreach(var fighter in fighters)
            {
                light.Add(fighter.actor,PixelStageLight.Surface.Actor);
                light.Add(fighter.overlay,PixelStageLight.Surface.Actor);
            }
        }

        internal void SetupRims()
        {
            var shader=Resources.Load<Shader>("VillageRim");
            if(!shader || !shader.isSupported)return;
            for(int i=0;i<2;i++)
                fighters[i].overlay.sharedMaterial=battleRims[i]=new Material(shader);
        }

        internal void BattleTint(int i,Color color,float light,float opacity)
        {
            fighters[i].steel.SetViewOpacity(opacity);
            fighters[i].fire?.SetViewOpacity(opacity);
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
            public HeukgwiMove pattern, previousPattern;
            public int completedMoves, movesSinceHowl;
            // 각 공격의 마지막 접점을 스냅샷에 보존한다.
            public HitCue blade, spear, magic, clawA, clawB;
            public SwingCue bladeSwing, spearSwing;
            // 확정 시점의 공격 종류. 이후의 콤보 입력과 무관하게 재생한다.
            public int bladeMove, spearMove;
            // 공격자별 이펙트와 독립적으로 호스트가 선택한 흑귀 피격 자세.
            public HitCue recoil;
            public float pause, poseTime, finishHold;
            public int dir, struck, result;
            public SpellCast firstSpell,secondSpell;
            public JointLesson joint;
            public NetworkBool started;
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
        readonly SpriteRenderer[] spells = new SpriteRenderer[SpellLayers*2];


        float JointFocus(int actor)
        {
            var step=fight.joint.step;
            float t=step==JointStep.Finish?fight.endTime:fight.joint.age;
            float Window(float start,float end)=>SmoothStep(0,1,(t-start)/.2f)*SmoothStep(0,1,(end-t)/.2f);
            if(step==JointStep.Brief)
                return actor==1?Window(.13f,2.79f)+Window(10.46f,13.48f):
                    Window(2.72f,4.78f)+Window(9.1f,10.55f)+Window(13.55f,BriefEnd);
            if(step==JointStep.Finish)
                return actor==1?Window(1.42f,3.12f):Window(3.12f,5.58f);
            int active=step==JointStep.Stone || step==JointStep.Flame?1:
                step==JointStep.Blade || step==JointStep.Wind?0:-1;
            return actor==active?SmoothStep(0,1,t/.19f):0;
        }


        VillageSealImpact sealImpact;
        PixelStageLight jointLight;
        float jointExposure;
        Color jointHue;

        // One world-space source follows the shared encounter, including held input steps.
        void SampleJointLight()
        {
            var step=fight.joint.step;
            float t=step==JointStep.Finish?fight.endTime:fight.joint.age;
            float Ease(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float x=fight.x, height=1.55f, radius=10, power=0;
            Color storm=new Color(.39f,.75f,1), flame=new Color(1,.43f,.09f);
            Color hue=new Color(.61f,.34f,1);
            switch(step)
            {
                case JointStep.Rally:
                case JointStep.Assault:
                    power=step==JointStep.Rally?.6f*Ease(0,.7f):.6f+.65f*Exp(-Abs(t-GuardContact)*16);
                    break;
                case JointStep.Brief:
                    power=.36f+.42f*Ease(4,15);
                    height=.95f;
                    break;
                case JointStep.Advance:
                case JointStep.Stone:
                    power=.78f;
                    break;
                case JointStep.Blade:
                case JointStep.Cut:
                    x=fight.secondSpell.x;
                    height=.86f;
                    hue=storm;
                    power=step==JointStep.Blade?.7f*Ease(0,.21f):.7f+.48f*Ease(.28f,BladeRelease);
                    break;
                case JointStep.Lightning:
                    x=fight.secondSpell.x;
                    hue=Color.Lerp(storm,Color.white,.52f*(1-Ease(0,.16f)));
                    power=.38f+1.45f*(1-Ease(0,.38f))+.63f*Exp(-Abs(t-.26f)*28);
                    radius=14;
                    break;
                case JointStep.Stunned:
                    hue=storm;
                    power=(.38f+.21f*Sin(t*33))*(1-Ease(.4f,1.35f));
                    break;
                case JointStep.Wind:
                case JointStep.Travel:
                case JointStep.Flame:
                    hue=new Color(.31f,1,.84f);
                    x=step==JointStep.Wind || (step==JointStep.Travel && t<.36f)?state[0].x:fight.firstSpell.x;
                    power=step==JointStep.Wind?.48f*Ease(0,.28f):step==JointStep.Travel?.48f+.48f*Ease(.21f,.47f):.96f;
                    break;
                case JointStep.Rush:
                case JointStep.Impact:
                    x=step==JointStep.Rush?state[1].x+fight.joint.facing*.85f:fight.x;
                    hue=Color.Lerp(flame,new Color(1,.87f,.5f),step==JointStep.Impact?1:Ease(.05f,RushContact));
                    power=step==JointStep.Impact?1.63f:.86f+.77f*Ease(0,RushContact);
                    break;
                case JointStep.Burn:
                    radius=13;
                    height=2.48f;
                    float pulse=1-SmoothStep(0,1,VortexHitAge(fight.firstSpell)/.16f);
                    hue=Color.Lerp(flame,new Color(1,.85f,.46f),.74f*(1-Ease(0,.36f))+.21f*pulse);
                    power=(1.06f+.3f*pulse+.06f*Sin(t*17)+.35f*(1-Ease(0,.34f)))*(1-.64f*Gather(t));
                    break;
                case JointStep.Finish:
                    radius=15;
                    hue=Color.Lerp(new Color(1,.88f,.63f),flame,Ease(SealBreakDelay,.52f));
                    power=t<SealBreakDelay?.38f:1.21f*(1-Ease(SealBreakDelay,.38f))+.88f*(1-Ease(.16f,1.86f));
                    break;
            }
            jointHue=hue;
            jointExposure=power;
            var source=new Vector2(x,Floor+height);
            village.rite.LightResonance(source,hue,power,radius);
            jointLight.Sample(source,hue,radius,power);
        }


        void BindVillage()
        {
            village.battle = this;
            sealImpact?.Dispose();
            sealImpact=new VillageSealImpact(view);
            feedback?.Dispose();
            feedback=new HitFeedback(runtimeRoot,5);
            training.lessonActive = training.villageBattle = true;
            training.PrepareVillageWatch();
            training.BuildContacts();
            training.SetupRims();
            jointLight?.Dispose();
            jointLight=new PixelStageLight();
            training.RegisterJointLight(jointLight);
            if(recallGate)RegisterEnvoyLight();
            training.SetVillageTrailSize();
            foreach(var marker in markers)marker.GetComponent<SpriteRenderer>().sortingOrder=14;
            runtimeRoot.gameObject.SetActive(false);
            PrepareCombatAudio();
            LoadSpells();
            PrepareJoint();
            foreach(var a in actors) a.gameObject.SetActive(false);
            for(int i=0;i<spells.Length;i++)
            {
                var fx = spells[i] = new GameObject("Spell FX").AddComponent<SpriteRenderer>();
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
            if(fight.joint.step==JointStep.Stone || fight.joint.step==JointStep.Blade)
            {
                AdvanceBattle(Time.deltaTime,
                    new PlayerCommand{PrimaryClick=Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame},
                    new PlayerCommand{Spell=k!=null && k.dKey.wasPressedThisFrame});
                return;
            }
            if(fight.joint.step==JointStep.Wind || fight.joint.step==JointStep.Flame)
            {
                AdvanceBattle(Time.deltaTime,new PlayerCommand{Spell=k!=null && k.dKey.wasPressedThisFrame},
                    new PlayerCommand{PrimaryClick=Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame});
                return;
            }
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
            fight.pattern=ChooseAttack();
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
                if(fight.joint.step==JointStep.Finish && fight.endTime>=EdictStart && fight.endTime<SummonsStart)
                    state[1].facing=fight.joint.facing;
                if(fight.joint.step==JointStep.Finish && fight.endTime>=SummonsStart)
                    AdvanceSummons(fight.endTime-SummonsStart);
                if(host.Reset && fight.joint.step!=JointStep.Finish) BeginBattle();
                return;
            }
            dt=Min(.05f,dt);
            AgeImpacts(dt);
            training.bossX=fight.x;
            fight.pause=Max(0,fight.pause-dt);
            fight.flash=Max(0,fight.flash-dt);
            if(fight.joint.step!=JointStep.None)
            {
                RunJoint(dt,host,guest);
                return;
            }
            fight.firstSpell.cooldown=Max(0,fight.firstSpell.cooldown-dt);
            fight.secondSpell.cooldown=Max(0,fight.secondSpell.cooldown-dt);
            training.spellContacts[0]=training.spellContacts[1]=default;
            var previousX=new Vector2(state[0].x,state[1].x);
            StepFighter(0,host,ref fight.first,ref fight.second,dt);
            StepFighter(1,guest,ref fight.second,ref fight.first,dt);
            TickSpells(dt);
            if(fight.pause<=0)fight.poseTime+=dt;
            if(TryStartJoint())return;
            else if(training.Models[0].SuppressedSeconds<=0 && (fight.pause<=0 || HeukgwiTiming.Committed(fight)))AttackParty(dt,previousX);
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
            if(m.dash>0)return;
            bool free=!training.Attacking(i);
            switch(self.action)
            {
                case 1 when m.charges>0:
                    input.Dash=true;
                    break;
                case 2 when free && Max(m.combat.drawCooldown,m.combat.flameCooldown)<=dt: input.Skill=true; break;
                case 3 when free && (i==0?fight.firstSpell.cooldown:fight.secondSpell.cooldown)<=0: input.Spell=true; break;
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
                int facing=input.Direction==0?m.facing:input.Direction;
                ref var cast=ref (i==0?ref fight.firstSpell:ref fight.secondSpell);
                SpellSystem.Cast(ref cast,i==0?SpellId.Vortex:SpellId.Thunderstone,i,
                    Clamp(m.x+facing*.8f,-Limit,Limit),facing,m.combat.fighter.CooldownReductionPercent);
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


        static readonly Color32[] ClawImpactInk={
            new(4,3,12,255),new(35,15,57,255),new(87,37,148,255),new(147,64,244,255),
            new(217,166,255,255),new(251,237,255,255),new(187,118,255,255)
        };

        void Claw(int i,ref Survivor survivor,float age,float dt,float previousX)
        {
            ref var m=ref state[i];
            if((fight.struck&(1<<i))!=0 || survivor.grace>0 || m.combat.fighter.Down)return;
            bool dodging=m.dash>0 || m.dashSample>=0;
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
                    // 발사 틱에 대시로 칼날을 지나친 경우도 회피로 기록한다.
                    float from=dodging?(previousX-fight.x)*fight.dir:ahead;
                    int shot=HeukgwiTiming.BarrageShot(fight);
                    if(age<HeukgwiTiming.GroundContact || m.y>(empowered?2.45f:2.05f) ||
                        Max(from,ahead)<HeukgwiTiming.Front(age-dt,shot)-.66f ||
                        Min(from,ahead)>HeukgwiTiming.Front(age,shot)+.38f)return;
                    break;
            }
            if(dodging)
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


        float ViewOpacity(int owner) => owner == selected ? 1f : .75f;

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
            ShowJointPoses();
            ShowChargeWake();
            if(fight.joint.step==JointStep.Rush || fight.joint.step==JointStep.Impact)
            {
                training.BattleBody(0).sortingOrder=2;
                training.BattleBody(1).sortingOrder=3;
            }
            training.RenderTrails(Time.deltaTime);
            for(int i=0;i<2;i++)
            {
                float grace=i==0?fight.first.grace:fight.second.grace;
                // 화면에서 실제로 가까운 순서대로 표식을 벌려, 서로 교차할 때도 위치가 뒤집히지 않는다.
                float dx=state[1].x-state[0].x;
                float dy=Abs(state[0].y-state[1].y);
                float crowd=Clamp01((1.75f-Abs(dx))/.92f)*Clamp01(2-dy);
                float near=Clamp01((3.25f-Abs(fight.x-state[i].x))/1.6f);
                float rim=state[i].combat.fighter.Down?0:Max(crowd,near)*(i==selected?.89f:.68f);
                if(i==1 && fight.joint.step>=JointStep.Rush && fight.joint.step<=JointStep.Burn)
                    rim*=fight.joint.step==JointStep.Burn?SmoothStep(.08f,1,InverseLerp(.6f,1.12f,fight.joint.age)):.08f;
                if(i==0 && fight.joint.step==JointStep.Travel)
                    rim*=SmoothStep(0,1,InverseLerp(1.08f,1.19f,fight.joint.age));
                if(fight.joint.step!=JointStep.None)
                    rim=Max(.28f*JointFocus(i),rim*.32f);
                int side=(dx<0?-1:1)*(i==0?-1:1);
                float spread=dy<.5f?Max(0,(18-Abs(dx)*32)*.5f):0;
                markers[i].localPosition=new Vector3(side*Ceil(spread),64+Round(5*near),0)/32;
                if(fight.joint.step>=JointStep.Rally && fight.joint.step<=JointStep.Finish)
                    markers[i].localPosition=Vector3.up*20;
                training.BattleTint(i,state[i].combat.fighter.Down ? new Color(.46f,.53f,.7f,.62f) :
                    grace>.68f && grace<=.8f ? new Color(1,.74f,.70f) :
                    grace>0 && FloorToInt(grace*12)%2==1 ? new Color(1,1,1,.82f) : Color.white,rim,ViewOpacity(i));
            }
            village.rite.DrawFight(village,fight,state,training.Models[0],selected);
            // The recall sequence selects its final full-body cels in ShowSummons.
            if(fight.joint.step!=JointStep.Finish || fight.endTime<EdictStart)
                SampleJointLight();
            village.rite.ShowFooting(training.BattleBody(0),training.BattleBody(1),fight.time);
            // 표식 바로 아래에 눈이 겹치는 경우에만 두 표식을 함께 올린다.
            if(village.rite.SignalNear(markers[0].position) || village.rite.SignalNear(markers[1].position))
                for(int i=0;i<2;i++)markers[i].localPosition+=Vector3.up*(14f/32);
            RenderImpacts();
            MixCombatAudio();
            ShowSpells();
            ShowJoint();
            ShowSummons();
            sealImpact.Sample(fight.joint.step,fight.joint.age,fight.endTime);
        }

        void RenderImpacts()
        {
            // 동시 타격 시 가장 강한 진동 하나만 카메라에 반영한다.
            training.ShowContact(0,fight.blade,fight.bladeMove,fight.time,ViewOpacity(0));
            training.ShowContact(1,fight.spear,fight.spearMove,fight.time,ViewOpacity(1));
            Vector2 kick=default;
            if(fight.joint.step==JointStep.Assault)
            {
                float t=fight.joint.age;
                float elapsed=t<GuardBreak?t-GuardContact:t-GuardBreak;
                if(elapsed>=0 && elapsed<.23f)
                    kick=new Vector2(Sin(elapsed*94)*3,Cos(elapsed*78)*5)*(1-elapsed/.23f);
            }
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
                float opacity=i<2?ViewOpacity(i):1f;
                if(i==2 && cue.element==Element.전기 && cue.weight==HitWeight.Pulse)opacity=ViewOpacity(1);
                if(i==2 && cue.element==Element.바람)opacity=ViewOpacity(0);
                var delta=feedback.Render(i,training.showWake?cue:default,fight.time,i<2,1.5f,i>=3?ClawImpactInk:null,opacity);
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
            if(training.showWake && fight.result==0)
                kick.y+=ResonanceKick(fight.firstSpell)+ResonanceKick(fight.secondSpell);
            if(fight.joint.step==JointStep.Stunned)
            {
                float fall=fight.joint.age-KneeContact;
                if(fall>=0 && fall<.19f)kick.y+=3*Cos(64*fall)*Pow(1-fall/.19f,2);
            }
            if(fight.joint.step==JointStep.Burn)kick*=1-Gather(fight.joint.age);
            // The final wave is sampled once in ApplyHitCamera, including its mirrored echoes.
            if(fight.joint.step==JointStep.Finish)kick=Vector2.zero;
            kick=Vector2.ClampMagnitude(kick,7);
            var shift=new Vector3(Round(kick.x*impactShake),Round(kick.y*impactShake),0)/32;
            village.rite.ApplyHitCamera(shift,fight,impactShake);
        }


        void BattleNotice()
        {
            if(!Fighting)return;
            if(fight.joint.step==JointStep.Finish)return;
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
