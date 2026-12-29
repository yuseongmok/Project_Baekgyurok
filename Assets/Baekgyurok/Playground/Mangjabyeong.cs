using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// 배회하다 플레이어를 감지하면 추격하고 두 가지 베기로 공격하는 망자병
    ///
    /// 연관 스크립트
    /// - VillageGangrim.cs에서 위치와 명중 여부를 받고 확정된 공격 피해 전달
    /// - MonsterState.cs에 체력을 보관하고 MangjabyeongMotion.cs의 시간으로 이동과 공격 판정
    /// - HitFeedback.cs에 확정된 명중을 전달하여 타격 파편 표시
    /// - MonsterHealthBar.cs에 위치와 체력을 전달하여 발밑 체력바 표시
    /// </summary>
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed class Mangjabyeong : MonoBehaviour
    {
        // 행동 이름은 Mangjabyeong.controller의 상태 이름과 동일
        private enum Act
        {
            Idle, Walk, Chase, Ready, Slash, Lunge, Hit, HitSheathed, Death,
            Sheathe, RunSheathe, Unsheathe, ReturnIdle, ReturnIdleDown
        }

        // 대상

        // 감지하고 공격할 플레이어
        [SerializeField] private VillageGangrim[] players;

        // 데이터 표의 요괴 ID, 4002는 망자병
        [SerializeField] private int monsterId = 4002;

        // 배회와 감지, GDD에 없는 조정 가능한 초기값

        // 시작 위치에서 좌우로 돌아다니는 거리 (유닛)
        [SerializeField, Min(1)] private float roamRange = 2.5f;

        // 배회 중 멈춰 서는 최소와 최대 시간 (초)
        [SerializeField] private Vector2 restSeconds = new Vector2(1, 2.5f);

        // 바라보는 쪽의 감지 거리 (유닛)
        [SerializeField, Min(0)] private float sightRange = 3.5f;

        // 등 뒤의 감지 거리 (유닛)
        [SerializeField, Min(0)] private float backRange = 1.8f;

        // 추격을 포기하는 거리 (유닛)
        [SerializeField, Min(0)] private float loseRange = 6.5f;

        // 감지한 뒤 추격하기 전에 멈칫하는 시간 (초)
        [SerializeField, Min(0)] private float noticeSeconds = .35f;

        // 공격, GDD에 없는 조정 가능한 초기값

        // 공격이 끝난 뒤 다음 공격까지의 시간 (초)
        [SerializeField, Min(0)] private float attackInterval = 1.2f;

        // 이 거리 이하는 전방 베기, 초과는 전진 베기 (유닛)
        [SerializeField, Min(0)] private float slashRange = 2.6f;

        // 전방 베기의 공격력 계수 (%)
        [SerializeField, Min(0)] private float slashPercent = 100;

        // 전진 베기의 공격력 계수 (%)
        [SerializeField, Min(0)] private float lungePercent = 100;

        // 판정 규격

        // 칼끝에 더하는 플레이어 몸 절반의 폭 (유닛)
        private const float BodyHalf = .3f;

        // 플레이어가 이보다 높이 뛰면 피하는 전방 베기 높이 (유닛)
        private const float SlashHeight = 1.9f;

        // 플레이어가 이보다 높이 뛰면 피하는 전진 베기 높이 (유닛)
        private const float LungeHeight = 1.2f;

        // 전진 베기가 플레이어 앞에서 멈추는 거리 (유닛)
        private const float StopRange = 1;

        // 추격 중 멈춰 서는 거리와 기다리다 다시 쫓는 거리 (유닛)
        private const float NearRange = 1.2f, FarRange = 2.4f;

        // 넉백으로 밀려나는 속도 (유닛/초)
        private const float KnockSpeed = 4;

        // 애니메이터 식별자

        // 행동 순서에 대응하는 상태
        private static readonly int[] States = System.Array.ConvertAll(System.Enum.GetNames(typeof(Act)),
            name => Animator.StringToHash("Base Layer." + name));

        // 추격 상태가 걷기로 자동 전환되지 않도록 함께 맞추는 매개변수
        private static readonly int Chasing = Animator.StringToHash("Chasing");

        // 사망 상태가 걷기로 자동 전환되지 않도록 함께 맞추는 매개변수
        private static readonly int Dead = Animator.StringToHash("Dead");

        // 구성 요소

        // 망자병 그림
        private SpriteRenderer body;

        // 행동과 시각에 맞춰 직접 재생하는 애니메이터
        private Animator animator;

        // 0번은 맞은 자리, 1번은 때린 자리의 파편
        private HitFeedback feedback;

        // 발밑을 따라다니는 체력바
        private MonsterHealthBar healthBar;

        // 플레이어별 명중 기록 자리
        private int[] slots;

        // 개체 상태

        // 체력과 능력치, 상태이상
        private MonsterState combat;

        // 현재 행동
        private Act act;

        // 현재 행동을 시작한 뒤 지난 시간 (초)
        private float clock;

        // 히트스톱의 남은 시간 (초)
        private float pause;

        // 가로 위치와 배회 중심, 배회 목적지, 바닥 높이 (유닛)
        private float x, home, goal, floor;

        // 바라보는 방향, 1은 오른쪽이고 -1은 왼쪽
        private int facing, startFacing;

        // 배회 휴식과 감지 후 멈칫, 공격 대기의 남은 시간 (초)
        private float rest, notice, cooldown;

        // 아직 밀려나지 않은 넉백 거리 (유닛), 부호는 방향
        private float knock;

        // 플레이어를 발견하여 쫓는 상태
        private bool engaged;

        // 현재 쫓거나 공격하는 플레이어 번호, -1은 없음
        private int target;

        // 이번 공격 판정이 끝난 플레이어 비트
        private int struck;

        // 칼을 뽑아 든 상태, 추격과 전진 베기 뒤에는 칼집에 넣은 상태
        private bool drawn;

        // 연출

        // 타격 연출의 기준 시각 (초)
        private float now;

        // 맞은 순간과 때린 순간의 기록
        private HitCue hurt, dealt;

        // 마지막으로 확인한 플레이어의 재시작 횟수
        private int restarts;


        // 생명주기

        // 비활성 프리팹의 전투 대상 연결 후 명중 자리 등록
        internal void Activate(VillageGangrim player)
        {
            players = new[] { player };
            gameObject.SetActive(true);
        }


        // 씬에 놓인 위치를 배회 중심으로 사용
        private void OnEnable()
        {
            body = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            feedback = new HitFeedback(transform.parent, 2);
            healthBar = new MonsterHealthBar(transform.parent);
            home = transform.position.x;
            floor = transform.position.y;
            startFacing = body.flipX ? -1 : 1;

            // 한 번 휘두를 때 중복 피해를 막는 플레이어별 자리 배정
            slots = new int[players.Length];
            for (int i = 0; i < players.Length; i++) slots[i] = players[i].Join();

            Respawn();
        }


        // 비활성화 시 빌린 자리와 효과 반환
        private void OnDisable()
        {
            for (int i = 0; i < players.Length; i++)
                if (players[i]) players[i].Leave(slots[i]);

            feedback.Dispose();
            healthBar.Dispose();
            body.enabled = true;
            body.color = Color.white;
            body.flipX = startFacing < 0;
            animator.speed = 1;
            transform.position = new Vector3(home, floor, 0);
        }


        // 플레이어 이동이 끝난 뒤 피격과 행동, 표시 순서로 처리
        private void Update()
        {
            // 플레이어의 순간이동을 막는 프레임 시간 상한과 동일
            float dt = Mathf.Min(Time.deltaTime, .05f);
            now += dt;

            if (players.Length > 0 && restarts != players[0].Restarts) Respawn();
            ReceiveStrikes();
            Step(dt);
            Present(dt);
        }


        // 체력과 위치를 처음 상태로 복구
        private void Respawn()
        {
            combat = MonsterState.Create(CombatAssets.Load().Database, monsterId);
            restarts = players.Length > 0 ? players[0].Restarts : 0;
            x = home;
            facing = startFacing;
            target = -1;
            engaged = false;
            pause = notice = cooldown = knock = 0;
            drawn = true;
            rest = restSeconds.x;
            hurt = dealt = default;
            PickGoal();
            Enter(Act.Idle);
        }


        // 행동 결정

        // 히트스톱을 제외한 시간만큼 현재 행동 진행
        private void Step(float dt)
        {
            if (pause > 0)
            {
                pause -= dt;
                return;
            }

            // 이동 거리 계산에 쓰는 이전 시각
            float before = clock;
            clock += dt;
            combat.Advance(dt);
            cooldown = Mathf.Max(0, cooldown - dt);
            switch (act)
            {
                case Act.Death:
                    SlideBack(dt);
                    return;
                case Act.Hit:
                case Act.HitSheathed:
                    SlideBack(dt);
                    if (clock >= MangjabyeongMotion.Seconds(MangjabyeongMotion.HitTicks)) Stand();
                    return;
                case Act.Slash:
                case Act.Lunge:
                    StepAttack(before);
                    return;
                case Act.Unsheathe:
                    // 발도 중 대상이 움직였으면 공격 직전 거리로 다시 선택
                    if (clock < Length(act)) return;
                    drawn = true;
                    Think(dt);
                    return;
                case Act.ReturnIdle:
                case Act.ReturnIdleDown:
                    if (clock < Length(act)) return;
                    drawn = true;
                    Enter(Act.Idle);
                    return;
                default:
                    Think(dt);
                    return;
            }
        }


        // 감지 여부에 따라 배회와 추격, 공격 선택
        private void Think(float dt)
        {
            // 납도 중에는 대상이 이동하거나 사라져도 발과 시선 고정
            if ((act == Act.Sheathe || act == Act.RunSheathe) && clock < Length(act))
            {
                notice = Mathf.Max(0, notice - dt);
                return;
            }

            target = Nearest();

            // 발견하기 전에는 시야에 들어온 경우에만 반응
            if (!engaged)
            {
                if (target < 0 || !Sees(players[target].X))
                {
                    Roam(dt);
                    return;
                }

                engaged = true;
                notice = noticeSeconds;
            }

            // 대상이 쓰러지거나 멀어지면 배회 중심으로 복귀
            if (target < 0 || Mathf.Abs(players[target].X - x) > loseRange)
            {
                engaged = false;
                rest = restSeconds.x;
                goal = home;
                if (drawn)
                {
                    Continue(Act.Idle);
                    return;
                }

                // 이미 서 있다면 달리기를 멈추는 세 장을 건너뛰고 같은 자세에서 검을 뽑음
                bool chasing = act == Act.Chase;
                Enter(target < 0 ? Act.ReturnIdleDown : Act.ReturnIdle);
                if (!chasing) clock = MangjabyeongMotion.ReturnIdleStandingStart;
                return;
            }

            // 겹친 상태에서 좌우로 떨리지 않을 만큼 떨어진 경우에만 방향 전환
            float offset = players[target].X - x, distance = Mathf.Abs(offset);
            if (distance > .1f) facing = offset > 0 ? 1 : -1;

            // 발견한 직후 멈칫하며 칼을 넣어 추격 예고, 이미 가까우면 칼을 든 채 대기
            if (notice > 0)
            {
                notice -= dt;
                if (drawn && distance <= slashRange)
                {
                    Continue(Act.Idle);
                    return;
                }

                drawn = false;
                Continue(Act.Sheathe);
                return;
            }

            if (cooldown <= 0)
            {
                Attack(distance <= slashRange ? Act.Slash : Act.Lunge);
                return;
            }

            // 전방 베기 거리 안에서는 다음 공격까지 칼을 든 채 대기
            if (drawn)
            {
                if (distance <= slashRange)
                {
                    Stand();
                    return;
                }

                drawn = false;
                Enter(Act.RunSheathe);
                return;
            }

            // 칼을 넣은 뒤에만 추격 시작과 정지 거리를 적용
            bool running = act == Act.Chase;
            if (distance <= (running ? NearRange : FarRange))
            {
                Stand();
                return;
            }

            float speed = MangjabyeongMotion.ChaseStep * MangjabyeongMotion.ChaseRate / MangjabyeongMotion.PixelsPerUnit;
            Move(facing * Mathf.Min(speed * dt, distance - NearRange));
            Continue(Act.Chase);
        }


        // 전방 베기는 칼을 뽑은 상태에서, 칼집에서 뽑으며 베는 전진 베기는 칼을 넣은 상태에서 시작
        private void Attack(Act nextAttack)
        {
            struck = 0;
            if (nextAttack == Act.Slash && !drawn)
            {
                Enter(Act.Unsheathe);
                return;
            }

            // 납도가 끝나면 현재 거리로 공격을 다시 선택
            if (nextAttack == Act.Lunge && drawn)
            {
                drawn = false;
                Enter(Act.Sheathe);
                return;
            }

            Enter(nextAttack);
        }


        // 칼을 들었거나 칼집에 넣은 현재 상태 그대로 대기
        private void Stand()
        {
            Continue(drawn ? Act.Idle : Act.Ready);
        }


        // 배회 중심 주변의 임의 지점까지 걷고 잠시 멈추기를 반복
        private void Roam(float dt)
        {
            if (rest > 0)
            {
                rest -= dt;
                Continue(Act.Idle);
                return;
            }

            // 목적지를 지나치지 않는 한 프레임 이동량
            float speed = MangjabyeongMotion.WalkStep * MangjabyeongMotion.WalkRate / MangjabyeongMotion.PixelsPerUnit;
            float offset = goal - x;
            if (Mathf.Abs(offset) >= .01f)
            {
                facing = offset > 0 ? 1 : -1;
                Move(facing * Mathf.Min(speed * dt, Mathf.Abs(offset)));
                Continue(Act.Walk);
                return;
            }

            rest = Random.Range(restSeconds.x, restSeconds.y);
            PickGoal();
        }


        // 제자리에서 맴돌지 않도록 한 걸음 이상 떨어진 배회 목적지 선택
        private void PickGoal()
        {
            goal = home + Random.Range(-roamRange, roamRange);
            if (Mathf.Abs(goal - x) < 1) goal = x + (x > home ? -1 : 1);
            goal = Mathf.Clamp(goal, -TrainingPlayground.Limit, TrainingPlayground.Limit);
        }


        // 전투불능을 제외한 가장 가까운 플레이어 번호, GDD-006 일반 요괴 대상 선정
        private int Nearest()
        {
            // 가장 가까운 번호와 거리
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < players.Length; i++)
            {
                float distance = Mathf.Abs(players[i].X - x);
                if (players[i].Down || distance >= best) continue;
                nearest = i;
                best = distance;
            }

            return nearest;
        }


        // 바라보는 쪽은 멀리, 등 뒤는 가까이에서만 감지
        private bool Sees(float playerX)
        {
            float ahead = (playerX - x) * facing;
            return ahead >= 0 ? ahead <= sightRange : -ahead <= backRange;
        }


        // 새 행동을 처음부터 시작
        private void Enter(Act next)
        {
            act = next;
            clock = 0;
        }


        // 같은 행동이면 재생 위치를 유지하고 다른 행동이면 새로 시작
        private void Continue(Act next)
        {
            if (act != next) Enter(next);
        }


        // 전장 경계 안에서 이동
        private void Move(float distance)
        {
            x = Mathf.Clamp(x + distance, -TrainingPlayground.Limit, TrainingPlayground.Limit);
        }


        // 공격

        // GDD-006에 따라 시작할 때 정한 방향과 대상을 끝까지 유지
        private void StepAttack(float before)
        {
            bool slash = act == Act.Slash;
            int[] ticks = slash ? MangjabyeongMotion.SlashTicks : MangjabyeongMotion.LungeTicks;
            if (!slash) Advance(before);

            // 이번 프레임에 지나간 타격 구간의 칼 길이
            float reach = MangjabyeongMotion.Reach(ticks,
                slash ? MangjabyeongMotion.SlashReach : MangjabyeongMotion.LungeReach, before, clock);
            if (reach > 0) Cut(reach + BodyHalf, slash ? SlashHeight : LungeHeight, slash ? slashPercent : lungePercent);

            // 일섬은 착지 후 제자리에서 칼을 끝까지 넣은 뒤 행동 선택
            if (clock < MangjabyeongMotion.Seconds(ticks)) return;

            cooldown = attackInterval * Random.Range(.8f, 1.2f);
            // 전방 베기 직후에는 대기 자세를 거치기 전에 납도 여부를 결정
            if (slash) Think(0);
            else Stand();
        }


        // 플레이어를 뚫고 지나가지 않도록 앞에서 멈추는 전진
        private void Advance(float before)
        {
            float distance = MangjabyeongMotion.LungeDistance(clock) - MangjabyeongMotion.LungeDistance(before);

            // 회피하여 등 뒤로 넘어간 플레이어는 전진을 막지 않음
            float ahead = target < 0 ? -1 : (players[target].X - x) * facing;
            if (ahead >= 0) distance = Mathf.Min(distance, Mathf.Max(0, ahead - StopRange));
            Move(facing * distance);
        }


        // 칼이 닿은 플레이어마다 한 번만 피해 적용
        private void Cut(float reach, float height, float percent)
        {
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                int bit = 1 << i;
                float ahead = (player.X - x) * facing;
                if ((struck & bit) != 0 || player.Down || ahead < -BodyHalf || ahead > reach || player.Y > height) continue;

                // GDD-005 대시 무적으로 피한 공격은 대시가 끝나도 다시 맞지 않음
                if (player.Evading)
                {
                    struck |= bit;
                    continue;
                }

                if (!player.TakeHit(combat.Attack, percent, facing)) continue;
                struck |= bit;

                // 때린 순간을 함께 멈추어 타격감 전달
                dealt.Record(now, new Vector2(player.X, floor + player.Y + .85f), facing, Element.검기, HitWeight.Heavy);
                pause = .03f;
            }
        }


        // 피격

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


        // 플레이어의 칼에 맞으면 행동을 끊고 경직 또는 사망
        private void ReceiveStrikes()
        {
            for (int i = 0; i < players.Length; i++)
            {
                if (!players[i].Strike(slots[i], x, ref combat, out var weight, out float stop)) continue;

                // 맞은 쪽을 바라보며 뒤로 밀려남
                int push = players[i].Facing;
                bool heavy = weight >= HitWeight.Heavy;
                facing = -push;
                knock = push * (heavy ? .5f : .25f);
                pause = stop;
                hurt.Record(now, new Vector2(x - push * .25f, floor + 1.1f), push, Element.검기, weight);

                // 시야 밖에서 맞아도 교전으로 전환하고 경직이 끝날 때까지 칼 상태 유지
                engaged = true;
                drawn = SwordDrawn();
                notice = 0;
                cooldown = Mathf.Max(cooldown, .4f);
                Enter(combat.Defeated ? Act.Death : drawn ? Act.Hit : Act.HitSheathed);
            }
        }


        // 넉백 거리를 짧은 시간에 나누어 이동
        private void SlideBack(float dt)
        {
            float step = Mathf.MoveTowards(knock, 0, KnockSpeed * dt);
            Move(knock - step);
            knock = step;
        }


        // 표시

        // 행동 시각으로 자세를 직접 지정하여 판정과 그림의 어긋남 방지
        private void Present(float dt)
        {
            transform.position = new Vector3(Mathf.Round(x * 32) / 32, floor, 0);
            body.flipX = facing < 0;

            // 반복 동작은 이어서, 단발 동작은 자동 전환 직전인 마지막 자세까지 재생
            float length = Length(act), time = clock / length;
            time = act <= Act.Ready ? Mathf.Repeat(time, 1) : Mathf.Min(time, .999f);
            animator.speed = 0;
            animator.SetBool(Chasing, act == Act.Chase);
            animator.SetBool(Dead, act == Act.Death);
            animator.Play(States[(int)act], 0, time);

            // 소멸이 끝난 망자병은 다시 시작할 때까지 숨김
            body.enabled = act != Act.Death || clock < length;

            // GDD-006 히트 플래시와 파편
            float age = now - hurt.time;
            float flash = hurt.weight != HitWeight.None && hurt.Flash > 0 ? Mathf.Clamp01(1 - age / hurt.Flash) : 0;
            body.color = new Color(1 + flash * .96f, 1 - flash * .17f, 1 - flash * .09f);
            feedback.Render(0, hurt, now);
            feedback.Render(1, dealt, now);
            healthBar.Show(transform.position, combat.Health, combat.MaxHealth, dt);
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
