using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalNetwork.cs에서 전달받은 플레이어별 입력으로 야시장 이동 상태 계산
    /// </summary>
    public struct FestivalMotion : INetworkStruct
    {
        // GDD-013 야시장 입구의 바닥 기준 좌표와 중앙 가판대 위 발판
        internal const float Limit = 19, PlatformHalf = 2.5f, PlatformHeight = 2;
        // GDD-005 이동 및 회피 초기값
        private const float DashSeconds = .2f, Recharge = 1.5f, Buffer = .15f, Coyote = .1f;

        // 위치와 동작 재생 정보
        internal float x, y, vy, air, landing, dashPhase;
        // 시선과 점프 횟수
        internal int facing, jumps;
        // 달리기 및 발판 접지 여부
        internal NetworkBool running, onPlatform;
        // 꼭두각시의 실타래는 보행에만 적용
        internal NetworkBool snared;
        // 대시 잔량과 행동 예약 시간
        private int charges;
        private float dash, refill, buffered, grace;
        // GDD-005 가장 최근 이동 행동 한 건만 예약
        private NetworkBool pendingDash;
        // 환도 공격과 개인별 피격 시간도 이동과 같은 틱에 복원
        internal HwandoTraining.Combat combat;
        internal float invincible, stunned, fear;
        // GDD-004 동료 구조와 GDD-008 개인 요술
        internal const float RescueSeconds = 3;
        internal float rescue, spellBuffer;
        internal SpellCast spell;
        internal bool CanDash => charges > 0 && dash <= 0;
        internal bool Dashing => dash > 0;


        // 입구에서 두 사자 모두 시장 안쪽을 향하도록 배치
        internal static FestivalMotion Spawn(int index) => new FestivalMotion
        {
            x = index == 0 ? -12 : -10, facing = 1, charges = 2, dashPhase = -1,
            combat = HwandoTraining.Combat.Empty
        };


        // 조작 중이던 공격과 예약 입력은 비우고 개인 전투 능력치와 재사용 시간은 유지
        internal FestivalMotion AtEntrance(int index)
        {
            var next = Spawn(index);
            next.charges = charges;
            next.refill = refill;
            next.combat.fighter = combat.fighter;
            next.combat.weapon = combat.weapon;
            next.combat.drawCooldown = combat.drawCooldown;
            next.combat.windCooldown = combat.windCooldown;
            next.combat.flameCooldown = combat.flameCooldown;
            next.spell.cooldown = spell.cooldown;
            return next;
        }


        // 현재 가로 위치에서 하강 중 처음 통과하는 발판의 높이
        private float Surface(Vector2[] platforms, float previousY, bool centerStand)
        {
            // 평지에서는 전투방 배경의 중앙 좌판 판정 제외
            float height = centerStand && Mathf.Abs(x) <= PlatformHalf && previousY >= PlatformHeight ? PlatformHeight : 0;
            foreach (var top in platforms)
                if (Mathf.Abs(x - top.x) <= PlatformHalf && previousY >= top.y && top.y > height) height = top.y;
            return height;
        }


        // 이전 상태의 복사본에서 한 틱 이동 후 예측 가능한 결과 반환
        internal FestivalMotion Step(PlayerCommand input, float dt, Vector2[] platforms, bool locked, bool glide,
            float limit = Limit, bool centerStand = true)
        {
            // 이동과 단발 입력 예약
            int direction = locked ? 0 : Mathf.Clamp(input.Direction, -1, 1);
            if (locked) buffered = 0;
            if (input.Dash || input.Jump)
            {
                pendingDash = input.Dash;
                buffered = Buffer;
            }
            else buffered = Mathf.Max(0, buffered - dt);
            landing = Mathf.Max(0, landing - dt);
            air += dt;
            if (charges < 2 && (refill -= dt) <= 0)
            {
                charges++;
                refill += Recharge;
            }

            // 발판 이탈 후 짧은 시간 동안 첫 점프 보존
            if (grace > 0 && (grace -= dt) <= 0) jumps = 1;

            // 대시 진행 중에는 방향 고정
            if (dash <= 0 && !locked)
            {
                if (direction != 0) facing = direction;
                if (buffered > 0 && pendingDash && charges > 0)
                {
                    if (charges-- == 2) refill = Recharge;
                    dash = DashSeconds;
                    vy = landing = buffered = 0;
                }
                else if (buffered > 0 && !pendingDash && onPlatform && input.Climb < 0)
                {
                    onPlatform = false;
                    y -= 1f / 32;
                    jumps = 1;
                    buffered = 0;
                }
                else if (buffered > 0 && !pendingDash && jumps < 2)
                {
                    jumps++;
                    vy = 9;
                    onPlatform = false;
                    air = grace = landing = buffered = 0;
                }
            }

            // 본부와 같은 감속 대시 후 남은 틱 시간에 일반 이동
            float burst = Mathf.Min(dt, dash);
            float time = dt - burst;
            dashPhase = burst > 0 ? 1 - (dash - burst * .5f) / DashSeconds : -1;
            dash = Mathf.Max(0, dash - burst);
            if (dash < .00001f) dash = 0;
            // 발판 경계를 넘기 전 가로 위치
            float oldX = x;
            // 기본 보행 속도에 사자 수련 배율만 적용
            float speed = (snared ? 2.5f : 5) * (combat.armed ? combat.fighter.MoveSpeedPercent / 100f : 1);
            x = Mathf.Clamp(x + facing * 14 * burst * (1.55f - 1.1f * dashPhase) + direction * speed * time, -limit, limit);
            float surface = Surface(platforms, y, centerStand);
            if (onPlatform && surface < y)
            {
                onPlatform = false;
                grace = Coyote;
            }

            // 위로 통과할 수 있는 발판과 바닥에 하강 중에만 착지
            float oldY = y;
            if (!input.Hold && vy > 4.5f) vy = 4.5f;
            vy = glide ? 0 : vy - 26 * time;
            y += vy * time;
            if (y <= surface)
            {
                onPlatform = surface > 0;
                y = surface;
                if (oldY > y) landing = 2f / 12;
                vy = grace = 0;
                jumps = 0;
            }
            running = x != oldX && burst == 0;
            if (running) landing = 0;
            return this;
        }
    }
}
