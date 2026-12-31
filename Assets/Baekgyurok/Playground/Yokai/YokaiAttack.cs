using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// YokaiActor.cs가 시작한 한 번의 공격에 대한 이동량, 타격 범위와 대상별 명중 기록
    /// YokaiView.cs는 같은 판정 위치를 읽어 투사체와 충격파 표시
    /// </summary>
    internal sealed class YokaiAttack
    {
        // 시전별 상태

        // 현재 사용 중인 원본과 타격 순서
        internal YokaiMove Move { get; private set; }
        private int pulse, struck;

        // 이동형 판정의 직전 위치와 이번 위치 (월드 유닛)
        private float previous;
        internal float Center { get; private set; }

        // 공격 시작 시 고정한 진행 방향과 목표 지점
        private int direction;
        private float destination;

        // 현재 판정의 반경과 높이 (유닛)
        internal float Radius { get; private set; }
        internal float Height { get; private set; }

        // 공격 시점과 특수 효과
        internal bool Active => Radius > 0;
        internal bool FirstFrame { get; private set; }


        // 공격 도중 추격 방향이나 대상이 바뀌지 않도록 시작 위치 기록
        internal void Begin(YokaiMove move, int facing, float x, float targetX)
        {
            Move = move;
            direction = facing;
            destination = targetX;
            Center = move.delivery == Delivery.Drop ? destination : x;
            pulse = -1;
            struck = 0;
            Radius = 0;
        }


        // 중단된 공격과 사망 후 잔여 판정 제거
        internal void Cancel()
        {
            Move = null;
            Radius = 0;
        }


        // FestivalYokai.cs에서 수신한 호스트의 타격 범위만 표시하고 게스트의 명중 판정 생략
        internal void RestoreView(YokaiMove move, float center, float radius)
        {
            Move = move;
            Center = center;
            Radius = radius;
        }


        // 공격 자세와 동기화할 지상 이동량 (유닛)
        internal float Travel(float before, float time, float ahead)
        {
            // 기존 전진 베기는 프레임별 칼의 위치 유지
            float distance = Move.delivery == Delivery.Lunge
                ? MangjabyeongMotion.LungeDistance(time) - MangjabyeongMotion.LungeDistance(before)
                : Move.advance * (Progress(time) - Progress(before));

            // 회피로 등 뒤에 넘어간 대상은 진행을 막지 않음
            if (ahead >= 0) distance = Mathf.Min(distance, Mathf.Max(0, ahead - 1));

            // 후딜 중에는 바라보는 방향의 반대로 물러남
            if (Move.retreat > 0 && Move.recovery > 0)
                distance -= Move.retreat * (Recovery(time) - Recovery(before));

            return distance * direction;
        }


        // 도약과 돌진은 예고 후반부터 타격 시작까지 전진
        private float Progress(float time)
        {
            return Mathf.Clamp01((time / Mathf.Max(.01f, Move.windup) - .5f) * 2);
        }


        // 후딜 진행률
        private float Recovery(float time)
        {
            return Mathf.Clamp01(1 - (Move.Duration - time) / Move.recovery);
        }


        // 긴 프레임이 유효 구간을 건너뛰는 경우까지 포함해 판정 갱신
        internal void Sample(float before, float time, float x, float targetX)
        {
            Radius = 0;
            FirstFrame = false;
            Height = Move.height;
            if (Move.delivery is Delivery.Slash or Delivery.Lunge)
            {
                // 망자병 두 외형에 같은 칼끝 판정 적용
                bool slash = Move.delivery == Delivery.Slash;
                Forward(x, slash
                    ? MangjabyeongMotion.Reach(MangjabyeongMotion.SlashTicks, MangjabyeongMotion.SlashReach, before, time)
                    : MangjabyeongMotion.Reach(MangjabyeongMotion.LungeTicks, MangjabyeongMotion.LungeReach, before, time));
                return;
            }

            // 한 타격이 시작할 때만 대상 기록 초기화
            if (time < Move.windup) return;

            // 한 프레임의 양끝에 서로 다른 타격이 걸리면 새 타격 우선
            int index = Mathf.Min(Move.hits - 1, Mathf.FloorToInt((time - Move.windup) / Move.Period));
            float start = Move.windup + index * Move.Period;
            if (before >= start + Move.active) return;

            FirstFrame = pulse != index;
            if (FirstFrame)
            {
                struck = 0;
                pulse = index;
                if (Move.delivery != Delivery.Drop) Center = x;
            }

            // 움직이는 판정의 지나간 구간까지 포함
            previous = Center;
            float elapsed = Mathf.Min(Move.active, time - start);
            switch (Move.delivery)
            {
                case Delivery.Bolt:
                case Delivery.Wave:
                    Center = x + direction * Move.reach * elapsed / Move.active;
                    Radius = .25f;
                    break;
                case Delivery.Homing:
                    // 추적 부적은 처음 정한 플레이어만 추적
                    Center = Mathf.MoveTowards(Center, targetX,
                        Move.reach * (elapsed - Mathf.Max(0, before - start)) / Move.active);
                    Radius = .25f;
                    break;
                case Delivery.Drop:
                    Center = previous = destination;
                    Radius = Move.reach;
                    break;
                case Delivery.Blast:
                case Delivery.Rally:
                    Center = previous = x;
                    Radius = Move.reach;
                    break;
                default:
                    if (Move.bilateral)
                    {
                        Center = previous = x;
                        Radius = Move.reach;
                    }
                    else Forward(x, Move.reach);
                    break;
            }
        }


        // 몸 중심에서 정면 끝까지의 구간
        private void Forward(float x, float reach)
        {
            Radius = reach * .5f;
            Center = previous = x + direction * Radius;
        }


        // 한 타격당 한 번만 접촉 처리하고 대시로 피한 경우도 소모
        internal bool Contact(int index, float x, float playerX, float playerY)
        {
            // 플레이어 신체 반폭 (유닛)
            const float half = .3f;

            // 같은 공격의 양방향 충격파도 겹친 대상은 한 번만 판정
            int bit = 1 << index;
            if (!Active || playerY > Height || (struck & bit) != 0) return false;

            // 양방향 파동은 발원점을 기준으로 반대편까지 검사
            if (Move.bilateral && Move.delivery == Delivery.Wave)
                playerX = x + direction * Mathf.Abs(playerX - x);
            if (playerX < Mathf.Min(previous, Center) - Radius - half ||
                playerX > Mathf.Max(previous, Center) + Radius + half) return false;

            struck |= bit;
            return true;
        }
    }
}
