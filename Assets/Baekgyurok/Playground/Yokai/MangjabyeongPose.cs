using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// 기존 망자병 전용 검집 연결 동작과 Animator 재생
    /// YokaiActor.cs의 공통 행동 전환 중 MangjabyeongMotion.cs에 정의된 납도와 발도만 대기
    /// </summary>
    internal sealed class MangjabyeongPose
    {
        // 행동 이름은 Mangjabyeong.controller의 상태 이름과 동일
        private enum Act
        {
            Idle, Walk, Chase, Ready, Slash, Lunge, Hit, HitSheathed, Death,
            Sheathe, RunSheathe, Unsheathe, ReturnIdle, ReturnIdleDown
        }

        // 애니메이터 식별자

        // 행동 순서에 대응하는 상태
        private static readonly int[] States = System.Array.ConvertAll(System.Enum.GetNames(typeof(Act)),
            name => Animator.StringToHash("Base Layer." + name));

        // 추격 상태가 걷기로 자동 전환되지 않도록 함께 맞추는 매개변수
        private static readonly int Chasing = Animator.StringToHash("Chasing");

        // 사망 상태가 걷기로 자동 전환되지 않도록 함께 맞추는 매개변수
        private static readonly int Dead = Animator.StringToHash("Dead");

        // 전용 연결 동작과 재생 위치
        private Act act;
        private float clock;
        private bool drawn = true;

        // 야시장 동료 화면에서 납도와 발도 중간 자세까지 동일하게 복원
        internal int Pose => (int)act;
        internal float Seconds => clock;
        internal bool Drawn => drawn;


        // 게스트 전용 표시 상태 복원
        internal void Restore(int pose, float seconds, bool unsheathed)
        {
            act = (Act)pose;
            clock = seconds;
            drawn = unsheathed;
        }


        // 칼을 넣고 뽑는 중에는 이동과 재탐색 보류
        internal bool Busy(float dt)
        {
            if (act < Act.Sheathe) return false;

            clock += dt;
            if (clock < Length(act)) return true;

            drawn = act != Act.Sheathe && act != Act.RunSheathe;
            act = drawn ? Act.Idle : Act.Ready;
            clock = 0;
            return false;
        }


        // 현재 자세에서 요청한 자세로 즉시 넘어갈 수 있는지 확인
        internal bool Prepare(YokaiAct next, YokaiMove move, bool engaged, bool down, bool noticed)
        {
            // 추격을 끝내면 달리던 자세에 맞춰 검을 뽑고 복귀
            if (!engaged && !drawn)
            {
                clock = act == Act.Chase ? 0 : MangjabyeongMotion.ReturnIdleStandingStart;
                act = down ? Act.ReturnIdleDown : Act.ReturnIdle;
                return false;
            }

            // 전진 베기와 추격은 납도 후 시작
            if (drawn && (next == YokaiAct.Chase || move?.delivery == Delivery.Lunge))
            {
                act = noticed || move != null ? Act.Sheathe : Act.RunSheathe;
                drawn = false;
                clock = 0;
                return false;
            }

            // 가까운 적을 베기 전에는 발도
            if (!drawn && move?.delivery == Delivery.Slash)
            {
                act = Act.Unsheathe;
                clock = 0;
                return false;
            }

            return true;
        }


        // 피격으로 동작이 끊긴 순간의 칼 위치 보존
        internal void Interrupt()
        {
            drawn = SwordDrawn();
            act = drawn ? Act.Hit : Act.HitSheathed;
            clock = 0;
        }


        // 칼이 오가는 동작은 피격 직전 프레임에서 칼끝이 검집을 벗어났는지 확인
        private bool SwordDrawn()
        {
            switch (act)
            {
                case Act.Sheathe:
                    return MangjabyeongMotion.BladeFree(MangjabyeongMotion.SheatheTicks,
                        MangjabyeongMotion.SheathePullOut, clock / Length(act));
                case Act.RunSheathe:
                    return MangjabyeongMotion.BladeFree(MangjabyeongMotion.RunSheatheTicks,
                        MangjabyeongMotion.RunSheathePullOut, clock / Length(act));
                case Act.Unsheathe:
                    return MangjabyeongMotion.BladeFree(MangjabyeongMotion.UnsheatheTicks,
                        MangjabyeongMotion.UnsheathePullOut, clock / Length(act));
                case Act.ReturnIdle:
                case Act.ReturnIdleDown:
                    return MangjabyeongMotion.BladeFree(MangjabyeongMotion.ReturnIdleTicks,
                        MangjabyeongMotion.ReturnIdlePullOut, clock / Length(act));
                case Act.Lunge:
                    return MangjabyeongMotion.BladeFree(MangjabyeongMotion.LungeTicks,
                        MangjabyeongMotion.LungePullOut, clock / Length(act));
                default:
                    return drawn;
            }
        }


        // 공통 상태의 시간을 그대로 사용하고 연결 동작만 별도 시각으로 재생
        internal void Play(Animator animator, YokaiAct state, YokaiMove move, float seconds)
        {
            if (act < Act.Sheathe)
            {
                act = state switch
                {
                    YokaiAct.Death => Act.Death,
                    YokaiAct.Hit => drawn ? Act.Hit : Act.HitSheathed,
                    YokaiAct.Chase => Act.Chase,
                    YokaiAct.Walk => Act.Walk,
                    YokaiAct.Attack or YokaiAct.Skill => move.delivery == Delivery.Lunge ? Act.Lunge : Act.Slash,
                    _ => drawn ? Act.Idle : Act.Ready
                };
                clock = seconds;
            }

            // 반복 동작은 이어서, 단발 동작은 자동 전환 직전인 마지막 자세까지 재생
            float length = Length(act), time = clock / length;
            time = act <= Act.Ready ? Mathf.Repeat(time, 1) : Mathf.Min(time, .999f);
            animator.speed = 0;
            animator.SetBool(Chasing, act == Act.Chase);
            animator.SetBool(Dead, act == Act.Death);
            animator.Play(States[(int)act], 0, time);
        }


        // 행동 한 번 또는 한 주기의 길이 (초)
        private static float Length(Act act)
        {
            switch (act)
            {
                case Act.Idle:
                case Act.Ready: return MangjabyeongMotion.LoopFrames / (float)MangjabyeongMotion.IdleRate;
                case Act.Walk: return MangjabyeongMotion.LoopFrames / (float)MangjabyeongMotion.WalkRate;
                case Act.Chase: return MangjabyeongMotion.LoopFrames / (float)MangjabyeongMotion.ChaseRate;
                case Act.Slash: return MangjabyeongMotion.Seconds(MangjabyeongMotion.SlashTicks);
                case Act.Lunge: return MangjabyeongMotion.Seconds(MangjabyeongMotion.LungeTicks);
                case Act.Hit:
                case Act.HitSheathed: return MangjabyeongMotion.Seconds(MangjabyeongMotion.HitTicks);
                case Act.Sheathe: return MangjabyeongMotion.Seconds(MangjabyeongMotion.SheatheTicks);
                case Act.RunSheathe: return MangjabyeongMotion.Seconds(MangjabyeongMotion.RunSheatheTicks);
                case Act.Unsheathe: return MangjabyeongMotion.Seconds(MangjabyeongMotion.UnsheatheTicks);
                case Act.ReturnIdle:
                case Act.ReturnIdleDown: return MangjabyeongMotion.Seconds(MangjabyeongMotion.ReturnIdleTicks);
                default: return MangjabyeongMotion.Seconds(MangjabyeongMotion.DeathTicks);
            }
        }
    }
}
