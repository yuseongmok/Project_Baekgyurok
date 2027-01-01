using Baekgyurok.Combat;
using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// VillageGangrim.cs의 환도 판정과 피격을 FestivalMotion.cs의 이동에 연결
    /// FestivalBattle.cs에서 두 사자의 타격을 모두 처리한 뒤 확정된 상태를 회수
    /// </summary>
    public sealed partial class VillageGangrim
    {
        // 0은 기존 단독 테스트, 1과 2는 야시장 강림 및 이현의 독립 무기 슬롯
        [SerializeField] private int festivalSlot;
        internal bool InFestival => festivalSlot > 0;


        // 출격용 시험 무기는 개인 저장 장비와 분리하고 기존 수련과 게이지 유지
        internal FestivalMotion MarketSpawn(PlayerRef player, NetworkRunner runner)
        {
            // 개인별 전투 초기값
            var state = FestivalMotion.Spawn(festivalSlot - 1);
            var room = RoomSession.Current;
            PlayerBuild saved = null;
            if (room && room.Host && player != PlayerRef.None)
            {
                // 본부를 거쳐 온 개인의 기존 상태만 조회
                string id = festivalSlot == 1 ? room.Files.Profile.Id :
                    RoomSession.GuestId(runner.GetPlayerConnectionToken(player));
                foreach (var build in room.Campaign.current.players)
                    if (build.id == id) saved = build;
            }
            state.combat.fighter = FighterState.Create(training.Database,
                room && player != PlayerRef.None ? room.TrainingFor(player) : default, festivalSlot, saved?.ultimateGauge ?? 0);
            training.Equip(ref state.combat, festivalSlot);
            // 기존 세이브 또는 새 동료는 기본 출격 상태로 시작
            if (saved != null && room.Campaign.region == 1 && saved.marketRoom == room.Campaign.stage)
            {
                state.combat.fighter.Health = Mathf.Min(saved.marketHealth, state.combat.fighter.MaxHealth);
                state.combat.drawCooldown = saved.marketDrawCooldown;
                state.spell.cooldown = saved.marketSpellCooldown;
            }
            return state;
        }


        // 이번 틱의 이동과 환도 공격을 먼저 진행하고 요괴의 명중 판정 준비
        internal FestivalMotion MarketStep(FestivalMotion state, PlayerCommand input, float dt, Vector2[] platforms,
            bool captive = false, float streetLimit = 0)
        {
            // 이동, 발도, 평타 전진과 요술 설치에 동일한 거리 경계 적용
            float limit = streetLimit > 0 ? streetLimit : FestivalMotion.Limit;

            // 네트워크 재시뮬레이션 때도 직전 스냅샷에서 복원
            training.combat[0] = state.combat;
            grace = Mathf.Max(0, state.invincible - dt);
            fear = Mathf.Max(0, state.fear - dt);
            stun = Mathf.Max(0, state.stunned - dt);
            before = new TrainingPlayground.Motion { x = state.x, y = state.y, combat = state.combat };
            if (stun > 0 || state.combat.fighter.Down || captive) input = default;

            // 개인 D 쿨타임은 공명과 방 이동으로 초기화하지 않음
            state.spell.cooldown = Mathf.Max(0, state.spell.cooldown - dt);
            state.spellBuffer = captive || state.combat.fighter.Down ? 0 :
                input.Spell ? .15f : Mathf.Max(0, state.spellBuffer - dt);
            if (captive) training.Cancel(0);
            if (state.spellBuffer > 0 && stun <= 0 && !training.Attacking(0) && !state.Dashing &&
                !input.Dash && !input.Skill && !input.Jump && !input.Attack && state.rescue == 0)
            {
                // 현세 마을과 같은 설치 위치 및 개인 요술
                int direction = input.Direction == 0 ? state.facing : input.Direction;
                float x = Mathf.Clamp(state.x + direction * .8f, -limit, limit);
                if (SpellSystem.Cast(ref state.spell, festivalSlot == 1 ? SpellId.Vortex : SpellId.Thunderstone,
                    festivalSlot - 1, x, direction, state.combat.fighter.CooldownReductionPercent))
                    state.spellBuffer = 0;
            }

            // 평타와 발도 중 대시 캔슬, 히트스톱 중에는 연계 입력만 수집
            if (training.Attacking(0) && input.Dash && state.CanDash) training.Cancel(0);
            if (!captive && !state.combat.fighter.Down && !training.Paused(0, dt, input.Attack, input.Direction))
            {
                // GDD-007 발도 전진 구간에는 야시장 경계 사용
                bool drawing = training.StepDrawCut(0, input.Skill && !state.Dashing && !input.Dash && !input.Jump,
                    input.Direction, ref state.facing, ref state.x, limit, dt, state.y);
                if (training.GroundedStrike(0))
                    state.x = Mathf.Clamp(state.x + state.facing * training.Advance(0, dt), -limit, limit);

                // 발판 위 평타는 지상 연격으로 처리하고 실제 검의 높이는 별도로 유지
                bool locked = drawing || training.Attacking(0) || stun > 0;
                state = state.Step(locked ? default : input, dt, platforms, locked, training.DrawGlide(0), limit, streetLimit <= 0);
                training.Tick(0, state.x, state.onPlatform ? 0 : state.y, ref state.facing,
                    state.dashPhase >= 0, input.Attack && !drawing, dt);
            }

            // 요괴가 참조할 이동 종료 지점과 실제 무적 구간
            motion = new TrainingPlayground.Motion
            {
                x = state.x, y = state.y, vy = state.vy, facing = state.facing,
                dashSample = state.dashPhase, combat = training.combat[0]
            };
            return Result(state);
        }


        // 요괴 및 폭죽의 피해와 넉백까지 반영한 개인 상태
        internal FestivalMotion Result(FestivalMotion state)
        {
            state.x = motion.x;
            state.y = motion.y;
            state.vy = motion.vy;
            state.combat = motion.combat;
            state.invincible = grace;
            state.stunned = stun;
            state.fear = fear;
            if (Down)
            {
                state.onPlatform = state.running = false;
                state.dashPhase = -1;
            }
            return state;
        }


        // 환도 평타와 발도의 유효 프레임에서만 폭죽 점화
        internal bool LightsFuse(float x) => !Down && training.BladeTouches(0, before, motion, x);


        // 환도 판정과 동료의 지상 설치 영역이 겹치는지 확인
        internal WeaponContact SpellContact(SpellCast cast)
        {
            float radius = SpellSystem.Rule(cast.id).radius;
            return new WeaponContact
            {
                valid = !Down && training.BladeTouches(0, before, motion, cast.x, radius),
                left = cast.x - radius, right = cast.x + radius, element = Data.Element.검기
            };
        }


        // 화면 갱신에서는 공격이나 피해를 계산하지 않고 무장과 피격 색상만 적용
        internal void Display(FestivalMotion state)
        {
            training.combat[0] = state.combat;
            training.Present(0);
            training.Tint(0, BodyColor(state.combat.fighter.Down, state.invincible));
        }
    }
}
