using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// 마을 테스트 씬에서 강림 한 명의 입력과 동작, 요괴와 주고받는 타격 처리
    ///
    /// 연관 스크립트
    /// - TrainingPlayground.cs의 이동과 HwandoTraining.cs의 무기 처리를 훈련장과 공유
    /// - MonsterStrike.cs로 요괴 명중을 판정하고 결과를 YokaiActor.cs에 전달
    /// - YokaiActor.cs에서 확정된 공격을 받아 FighterState.cs의 체력 변경
    /// - VillagePlayerHud.cs에 현재 체력을 전달하여 강림의 체력 UI만 표시
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed partial class VillageGangrim : MonoBehaviour
    {
        // 훈련장과 공유하는 무장 동작과 대시 효과

        [SerializeField] private Texture2D hwando;
        [SerializeField] private Texture2D drawCut;
        [SerializeField] private Sprite[] dashSmoke;
        [SerializeField] private Sprite[] dashDust;

        // 훈련장 이동 설정

        [SerializeField] private float speed;
        [SerializeField] private float jump;
        [SerializeField] private float gravity;
        [SerializeField] private float dashSpeed;

        // 로컬 캐릭터 상태

        private static readonly int Idle = Animator.StringToHash("Base Layer.GangrimIdle");
        private SpriteRenderer body;
        private Animator animator;
        private Transform effects;
        private HwandoTraining training;
        private DashTrail trail;
        private VillagePlayerHud hud;
        private TrainingPlayground.Motion motion;
        private int airPose;
        private float floor;

        // 요괴 전투 상태

        // 발도가 지나간 경로를 판정하는 이동 직전 상태
        private TrainingPlayground.Motion before;

        // GDD-005 피격 무적과 경직의 남은 시간 (초)
        private float grace, stun;

        // GDD-006 공포가 남아 있는 시간 (초)
        private float fear;

        // 환도 명중 비트와 같은 순서의 전장 참여 개체, 주변 강화 대상 조회에도 사용
        private readonly YokaiActor[] opponents = new YokaiActor[32];
        internal System.ReadOnlySpan<YokaiActor> Opponents => opponents;

        // 다시 시작할 때 돌아갈 위치와 방향
        private float startX;
        private int startFacing;

        // 요괴에게 제공하는 상태

        // 바닥 기준 위치 (유닛)
        internal float X => motion.x;
        internal float Y => motion.y;

        // 바라보는 방향, 1은 오른쪽이고 -1은 왼쪽
        internal int Facing => motion.facing;

        // 전투불능이거나 씬에서 꺼진 상태
        internal bool Down => !isActiveAndEnabled || motion.combat.fighter.Down;

        // GDD-005 대시 무적
        internal bool Evading => motion.dash > 0 || motion.dashSample >= 0;

        // R 키로 다시 시작한 횟수, 요괴도 함께 초기화하는 기준
        internal int Restarts { get; private set; }


        // 씬 시작 위치를 기준으로 환도 장착
        private void OnEnable()
        {
            body = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            floor = transform.position.y;
            effects = new GameObject("Gangrim Effects").transform;
            effects.SetParent(transform.parent, false);

            training = new HwandoTraining(effects, new[] { body }, new[] { hwando }, floor,
                drawCut: new[] { drawCut });
            if (!InFestival)
            {
                trail = new DashTrail(effects, body, dashSmoke, dashDust);
                hud = new VillagePlayerHud();
            }
            startX = transform.position.x;
            startFacing = body.flipX ? -1 : 1;
            Spawn();
        }


        // 시작 위치에서 체력과 무기, 이동 상태를 처음으로 복구
        private void Spawn()
        {
            motion = new TrainingPlayground.Motion
            {
                x = startX, facing = startFacing, charges = 2,
                dashSample = -1, combat = HwandoTraining.Combat.Empty
            };
            motion.combat.fighter = FighterState.Create(training.Database, default, 1);
            training.Equip(ref motion.combat, 1);
            training.combat[0] = motion.combat;
            before = motion;
            grace = stun = fear = 0;
            airPose = 0;
        }


        // 요괴와 주고받는 타격

        // 한 번의 휘두름에 요괴마다 한 번만 맞도록 비어 있는 자리 배정
        internal int Join(YokaiActor actor)
        {
            for (int slot = 0; slot < opponents.Length; slot++)
            {
                if (opponents[slot]) continue;

                // 같은 프레임에 교체된 이전 요괴의 피격 기록 제거
                opponents[slot] = actor;
                motion.combat.hits &= ~(1 << slot);
                if (training != null) training.combat[0].hits &= ~(1 << slot);
                return slot;
            }

            throw new System.InvalidOperationException("환도 동시 판정 대상 32개 초과");
        }


        // 사라진 요괴의 자리 반환
        internal void Leave(int slot)
        {
            opponents[slot] = null;
        }


        // 이번 프레임의 칼이 요괴에 닿았으면 피해를 확정하고 타격 세기와 정지 시간 반환
        internal bool Strike(int slot, float targetX, ref MonsterState target, out HitWeight weight, out float stop)
        {
            weight = HitWeight.None;
            stop = 0;
            if (Down) return false;

            bool hit = training.StrikeMonster(0, slot, before, motion, targetX, ref target, out weight);
            motion.combat = training.combat[0];
            stop = motion.combat.stop;
            return hit;
        }


        // 무적이 아니면 요괴의 공격을 받아 체력을 줄이고 경직과 넉백 적용
        internal bool TakeHit(float attack, float percent, int push, bool inflictFear)
        {
            // 공포는 부여한 타격 이후의 피해에만 반영
            var effect = training.Database.ElementStatusTable[Element.독기];
            float damage = DamageCalculator.Hit(attack, percent, motion.combat.fighter.Defense,
                fear > 0 ? effect.DamageTakenPercent : 0);
            return ReceiveDamage(damage, push, inflictFear ? effect.DurationSeconds : 0);
        }


        // 요괴 공격 및 폭죽의 확정 피해에 같은 회피와 경직 규칙 적용
        internal bool ReceiveDamage(float damage, int push, float fearSeconds = 0)
        {
            if (Down || grace > 0 || Evading) return false;

            // GDD-005 일반 공격의 경직 0.2초와 피격 후 무적 0.8초
            grace = .8f;
            stun = .2f;
            training.Cancel(0);
            motion.combat = training.combat[0];
            ref var fighter = ref motion.combat.fighter;
            fighter.TakeDamage(damage);
            if (fearSeconds > 0) fear = fearSeconds;
            training.combat[0] = motion.combat;

            // 넉백 거리는 흑귀 전투와 같은 초기값
            float limit = InFestival ? FestivalMotion.Limit : TrainingPlayground.Limit;
            motion.x = Mathf.Clamp(motion.x + push * .38f, -limit, limit);
            if (!fighter.Down) return true;

            // 쓰러진 뒤에는 이동 처리가 멈추므로 바닥에 내려놓음
            motion.y = motion.vy = 0;
            motion.moving = false;
            return true;
        }


        // 마을의 주 조작 키와 패드 입력 결합
        private static PlayerCommand ReadInput()
        {
            var input = TrainingPlayground.ReadBattle(Keyboard.current, true);
            var pad = Gamepad.current;
            if (pad == null) return input;

            if (input.Direction == 0)
            {
                bool left = pad.dpad.left.isPressed || pad.leftStick.left.isPressed;
                bool right = pad.dpad.right.isPressed || pad.leftStick.right.isPressed;
                input.Direction = (right ? 1 : 0) - (left ? 1 : 0);
            }

            input.Jump = input.Jump || pad.buttonSouth.wasPressedThisFrame;
            input.Hold = input.Hold || pad.buttonSouth.isPressed;
            input.Dash = input.Dash || pad.rightShoulder.wasPressedThisFrame;
            input.Attack = input.Attack || pad.buttonWest.wasPressedThisFrame;
            input.Skill = input.Skill || pad.buttonNorth.wasPressedThisFrame;
            return input;
        }


        // 훈련장과 동일한 이동, 공격, 대시 처리
        private void Update()
        {
            if (InFestival) return;
            int previousDash = motion.dashCount;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var input = ReadInput();

            // 전투를 처음부터 다시 시험
            if (input.Reset)
            {
                training.ClearTrails();
                trail.Clear();
                Spawn();
                previousDash = 0;
                Restarts++;
            }

            // 경직 중에는 모든 조작 차단
            fear = Mathf.Max(0, fear - dt);
            grace = Mathf.Max(0, grace - dt);
            if (stun > 0)
            {
                stun -= dt;
                input = default;
            }

            before = motion;
            // GDD-013 실타래 내부에서만 보행 감속, 중첩과 대시 거리 변경 방지
            float walk = speed;
            foreach (var opponent in opponents)
            {
                if (!opponent || !opponent.Snares(X, Y)) continue;
                walk *= .5f;
                break;
            }

            TrainingPlayground.StepMotion(ref motion, training, 0, input, dt, walk, jump, gravity, dashSpeed);

            if (previousDash != motion.dashCount)
                trail.Start(training.CurrentBody(0), transform.position, motion.facing, motion.y <= 0);

            transform.position = new Vector3(Mathf.Round(motion.x * 32) / 32,
                floor + Mathf.Round(motion.y * 32) / 32, 0);
            body.flipX = motion.facing < 0;
            TrainingPlayground.AnimateMotion(animator, ref airPose, Idle, motion, motion.moving, motion.dashSample, speed);
            trail.Tick(dt, motion.dashSample >= 0, transform.position);
            training.Present(0);
            training.Tint(0, BodyColor(Down, grace));
        }


        // 전투불능과 피격 직후, 무적 점멸에 맞는 몸 색
        private static Color BodyColor(bool down, float grace)
        {
            if (down) return new Color(.46f, .53f, .7f, .62f);
            if (grace > .68f) return new Color(1, .74f, .7f);
            return grace > 0 && Mathf.FloorToInt(grace * 12) % 2 == 1 ? new Color(1, 1, 1, .5f) : Color.white;
        }


        // 애니메이터 평가 후 무장 프레임과 검 궤적, 이번 프레임의 피해까지 반영한 체력 갱신
        private void LateUpdate()
        {
            training.Sync();
            training.RenderTrails(Time.deltaTime);
            if (InFestival) return;

            // 0번은 강림
            hud.SetHealth(false, motion.combat.fighter.Health, motion.combat.fighter.MaxHealth);
            hud.SampleHealth(0);
        }


        // 재활성화 시 잔상과 공중 위치 누적 방지
        private void OnDisable()
        {
            training?.Dispose();
            hud?.Release();
            if (effects) Destroy(effects.gameObject);
            body.forceRenderingOff = false;
            transform.position = new Vector3(transform.position.x, floor, 0);
        }
    }
}
