using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;

namespace Baekgyurok.Playground
{
    // 모든 비보스 요괴의 상호 배타적인 행동
    internal enum YokaiAct { Idle, Walk, Chase, Attack, Skill, Hit, Death }


    /// <summary>
    /// GDD-006 비보스 요괴 한 개체의 생명주기, 행동 전환과 피해 확정
    /// YokaiProfile.cs의 원본에서 MonsterState.cs를 생성하고 VillageGangrim.cs와 명중 기록 공유
    /// YokaiAttack.cs에 타격 구간 계산을 맡기고 결과를 YokaiView.cs에 전달
    /// </summary>
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
    public sealed partial class YokaiActor : MonoBehaviour
    {
        // 생성 시 주입하는 원본과 대상

        // 씬에 직접 배치할 때도 같은 원본과 플레이어 목록 사용
        [SerializeField] private YokaiProfile profile;
        [SerializeField] private VillageGangrim[] players;

        // 환도 애니메이터를 사용하는 외형
        [SerializeField] private bool useSword;

        // 공유 원본은 읽기 전용, 시전과 체력은 개체마다 독립
        private GameDatabase data;
        private Rank rank;
        private MonsterState combat;
        private readonly YokaiAttack attack = new YokaiAttack();

        // 표시와 전용 연결 동작
        private YokaiView view;
        private MangjabyeongPose sword;

        // 플레이어별 명중 자리와 최근 피해량
        private int[] slots;
        private float[] threat;

        // 개체별 행동과 이동 상태

        // 행동 시각, 전투 시각, 히트스톱과 피격 경직 (초)
        private YokaiAct act;
        private float clock, now, pause, stagger;

        // 배회와 추격 위치 (유닛)
        private Vector3 origin;
        private float x, goal, knock;
        private int facing, startFacing;

        // 감지 상태, 고정 대상과 다음 패턴 순번
        private bool engaged;
        private int target, nextMove, restarts;

        // 배회 정지, 감지 대기, 공격 대기, 아군 강화 잔여 시간 (초)
        private float rest, notice, cooldown, powerTime, hasteTime;
        // 공격 후 추격과 재사용 대기를 시작하기까지 남은 시간
        private float recovery;

        // 공격 판정의 데이터 표와 명중 효과
        private MonsterAttack pattern;
        private HitCue hurt, dealt;

        // 진행과 처치 결과 확인용 상태
        public bool Defeated => combat.Defeated;
        public int MonsterId => combat.MonsterId;
        public event System.Action<YokaiActor> Died;
#if UNITY_EDITOR
        // FestivalRoomTest.cs에서 지정한 다음 한 번의 사자탈 등장에만 적용
        internal bool TestSecondPhaseOnSpawn { private get; set; }
#endif


        // GDD-013 실타래의 활성 범위에서만 이동 제한
        internal bool Snares(float playerX, float playerY)
        {
            return attack.Active && attack.Move.snare && playerY <= attack.Height &&
                Mathf.Abs(playerX - attack.Center) <= attack.Radius;
        }


        // 생명주기

        // 비활성 원본에 전투 대상을 먼저 전달하고 한 번만 초기화
        public void Activate(YokaiProfile source, bool swordSkin, params VillageGangrim[] targets)
        {
            if (gameObject.activeSelf) throw new System.InvalidOperationException("비활성 요괴에만 원본 지정 가능");

            profile = source;
            useSword = swordSkin;
            players = targets;
            gameObject.SetActive(true);
        }


        // 잘못된 원본은 명중 자리 등록 전에 차단
        private void OnEnable()
        {
            data = CombatAssets.Load().Database;
            market = players.Length > 0 && players[0] && players[0].InFestival;
            rank = profile.Resolve(data).Rank;
            origin = transform.position;
            startFacing = GetComponent<SpriteRenderer>().flipX ? -1 : 1;
            slots = new int[players.Length];
            threat = new float[players.Length];
            for (int i = 0; i < players.Length; i++) slots[i] = players[i].Join(this);

            view = new YokaiView(this, profile, useSword);
            Respawn();
        }


        // 비활성 직후 슬롯과 표시 자원 반환
        private void OnDisable()
        {
            if (view == null) return;

            for (int i = 0; i < players.Length; i++)
                if (players[i]) players[i].Leave(slots[i]);

            view.Dispose(startFacing);
            view = null;
            transform.position = origin;
        }


        // 재시작 시 진행 중인 타격과 강화, 위협도까지 초기화
        private void Respawn()
        {
            combat = MonsterState.Create(data, profile.monsterId);
            if (market) now = 0;
            lion = default;
            if (profile.monsterId == SajatalState.Id)
            {
                phaseHealth = combat.MaxHealth * data.MonsterTable[profile.monsterId].PhaseThresholdPercent.Value.Value / 100f;
#if UNITY_EDITOR
                // 첫 체력바와 외형 표시 전에 실제 전환 체력과 두 번째 장단 적용
                if (TestSecondPhaseOnSpawn)
                {
                    TestSecondPhaseOnSpawn = false;
                    combat.Health = phaseHealth;
                    lion.second = true;
                }
#endif
            }
            restarts = players.Length > 0 ? players[0].Restarts : 0;
            x = origin.x;
            facing = startFacing;
            target = -1;
            nextMove = 0;
            engaged = false;
            pause = notice = cooldown = recovery = knock = powerTime = hasteTime = 0;
            rest = profile.restSeconds.x;
            hurt = dealt = default;
            System.Array.Clear(threat, 0, threat.Length);
            sword = useSword && profile.swordController ? new MangjabyeongPose() : null;
            PickGoal();
            Enter(YokaiAct.Idle);
            Present(0);
        }


        // 플레이어의 이번 프레임 입력이 확정된 뒤 한 번만 판정
        private void Update()
        {
            if (market) return;
            // 강림과 같은 시간 상한
            float dt = Mathf.Min(Time.deltaTime, .05f);
            now += dt;
            if (players.Length > 0 && players[0] && restarts != players[0].Restarts) Respawn();

            if (!Defeated) ReceiveStrikes();
            if (!isActiveAndEnabled) return;
            Step(dt);
            if (isActiveAndEnabled) Present(dt);
        }


        // 히트스톱과 제어 상태 동안 중단된 행동 시각 유지
        private void Step(float dt)
        {
            if (MonsterId == SajatalState.Id && !Defeated)
            {
                StepLion(dt);
                return;
            }
            if (pause > 0)
            {
                pause -= dt;
                return;
            }

            // GDD-006 최근 피해량은 최대 체력 대비 비율로 감쇠
            for (int i = 0; i < threat.Length; i++)
                threat[i] = Mathf.Max(0, threat[i] - dt * .1f);

            powerTime -= dt;
            hasteTime -= dt;
            combat.Advance(dt);
            if (!Defeated && (combat.Freeze > 0 || combat.Stun > 0)) return;

            // 넉백과 동작 시간 진행
            float remaining = Mathf.MoveTowards(knock, 0, 4 * dt);
            Move(knock - remaining);
            knock = remaining;

            // 고수귀의 공속 강화는 행동과 재사용 대기에만 반영
            float before = clock;
            float actionDt = hasteTime > 0 ? dt * 1.2f : dt;
            clock += attack.Move == null ? dt : actionDt;
            // 대기 동작은 공속과 무관하게 재생하고 피격과 사망 연출은 우선한다.
            if (recovery > 0 && !Defeated)
            {
                recovery = Mathf.Max(0, recovery - dt);
                if (act != YokaiAct.Hit || clock >= stagger) Continue(YokaiAct.Idle);
                return;
            }
            cooldown = Mathf.Max(0, cooldown - actionDt);

            if (Defeated) return;
            if (act == YokaiAct.Hit && clock < stagger) return;
            if (attack.Move != null)
            {
                StepAttack(before);
                return;
            }

            notice = Mathf.Max(0, notice - dt);
            if (sword != null && sword.Busy(dt)) return;
            Think(dt);
        }


        // 배회, 추격과 시전

        // 행동이 바뀔 때만 시각 초기화, 중단된 기술의 판정 폐기
        private void Enter(YokaiAct next)
        {
            if (next != YokaiAct.Attack && next != YokaiAct.Skill) attack.Cancel();
            act = next;
            clock = 0;
        }


        // 반복 동작은 진행 중인 프레임 유지
        private void Continue(YokaiAct next)
        {
            if (act != next) Enter(next);
        }


        // GDD-006 혼합형 어그로, 시전 중에는 호출하지 않음
        private int SelectTarget(bool farthest)
        {
            // 감지 가능한 플레이어끼리만 비교
            int best = -1;
            float score = float.NegativeInfinity;
            for (int i = 0; i < players.Length; i++)
            {
                if (!players[i] || players[i].Down) continue;

                // 정예는 최근 피해 비율이 높을수록 가산점 부여
                float ahead = (players[i].X - x) * facing;
                float distance = Mathf.Abs(ahead);
                if (distance > (engaged ? profile.loseRange : ahead < 0 ? profile.backRange : profile.sightRange)) continue;

                float candidate = rank == Rank.상급 && farthest ? distance : -distance;
                if (rank == Rank.정예) candidate += threat[i] * profile.loseRange;
                if (candidate <= score) continue;
                best = i;
                score = candidate;
            }

            return best;
        }


        // 사거리 안의 다음 기술을 찾고 모두 멀면 추격
        private void Think(float dt)
        {
            // 상급은 예정된 패턴의 기준으로 대상을 먼저 선정
            var moves = profile.moves;
            target = SelectTarget(moves[nextMove].farthest);
            if (target < 0)
            {
                if (engaged)
                {
                    engaged = false;
                    rest = profile.restSeconds.x;
                    goal = origin.x;
                    Continue(YokaiAct.Idle);
                    sword?.Prepare(act, null, false, System.Array.TrueForAll(players, p => !p || p.Down), false);
                    return;
                }

                Roam(dt);
                return;
            }

            // 최초 발견과 방향 고정
            if (!engaged)
            {
                engaged = true;
                notice = profile.noticeSeconds;
            }

            // 사거리로 선택한 행동과 해당 기술의 목표를 한 쌍으로 유지
            int choice = -1;
            for (int n = 0; n < moves.Length; n++)
            {
                int index = (nextMove + n) % moves.Length;
                // 상급은 차순위 기술을 검토할 때도 해당 패턴의 대상 규칙 사용
                var candidate = moves[index];
                int aim = rank == Rank.상급 && candidate.farthest != moves[nextMove].farthest
                    ? SelectTarget(candidate.farthest) : target;
                if (aim < 0) continue;

                float gap = Mathf.Abs(players[aim].X - x);
                if (gap > candidate.range || (candidate.minRange > 0 && gap <= candidate.minRange)) continue;

                target = aim;
                choice = index;
                break;
            }

            // 공격 전까지만 선택된 목표를 향해 방향 변경
            float offset = players[target].X - x, distance = Mathf.Abs(offset);
            if (distance > .1f) facing = offset > 0 ? 1 : -1;

            // 원거리형은 너무 가까워지면 뒤로 이동하되 벽에서 무한 대기 방지
            float speed = profile.chaseSpeed * SpeedScale;
            if (distance < profile.retreatRange && (cooldown > 0 || notice > 0))
            {
                Move(-facing * Mathf.Min(speed * dt, profile.retreatRange - distance));
                Continue(YokaiAct.Walk);
                return;
            }

            if (notice > 0)
            {
                Continue(YokaiAct.Idle);
                if (distance > moves[0].range) sword?.Prepare(YokaiAct.Chase, null, true, false, true);
                return;
            }

            // 대기 종료 시 원본의 공격 순서 적용
            if (choice >= 0 && cooldown <= 0)
            {
                var move = moves[choice];
                YokaiAct next = move.skill ? YokaiAct.Skill : YokaiAct.Attack;
                if (sword != null && !sword.Prepare(next, move, true, false, false))
                {
                    Continue(YokaiAct.Idle);
                    return;
                }

                pattern = data.MonsterAttackTable[move.patternId];
                nextMove = (choice + 1) % moves.Length;
                attack.Begin(move, facing, x, players[target].X);
                Enter(next);
                return;
            }

            // 1차 사거리를 기준으로 대기와 추격 사이의 떨림 방지
            float stop = Mathf.Min(profile.stopRange, moves[0].range);
            if (choice >= 0 && distance <= (act == YokaiAct.Chase ? stop : moves[0].range))
            {
                Continue(YokaiAct.Idle);
                return;
            }

            if (sword != null && !sword.Prepare(YokaiAct.Chase, null, true, false, false))
            {
                Continue(YokaiAct.Idle);
                return;
            }

            Move(facing * Mathf.Min(speed * dt, Mathf.Max(0, distance - stop)));
            Continue(YokaiAct.Chase);
        }


        // 이동속도 강화는 중복으로 곱하지 않음
        private float SpeedScale => powerTime > 0 || hasteTime > 0 ? 1.2f : 1;


        // 배회 중심 주변의 임의 지점까지 걷고 잠시 멈추기를 반복
        private void Roam(float dt)
        {
            if (rest > 0)
            {
                rest -= dt;
                Continue(YokaiAct.Idle);
                return;
            }

            // 목적지를 지나치지 않는 한 프레임 이동량
            float speed = profile.walkSpeed * SpeedScale;
            float offset = goal - x;
            if (Mathf.Abs(offset) >= .01f)
            {
                facing = offset > 0 ? 1 : -1;
                Move(facing * Mathf.Min(speed * dt, Mathf.Abs(offset)));
                Continue(YokaiAct.Walk);
                return;
            }

            // 목적지에서 이동이 멈춘 첫 프레임부터 대기 자세로 전환
            Continue(YokaiAct.Idle);
            rest = Random.Range(profile.restSeconds.x, profile.restSeconds.y);
            PickGoal();
        }


        // 제자리에서 맴돌지 않도록 한 걸음 이상 떨어진 배회 목적지 선택
        private void PickGoal()
        {
            goal = origin.x + Random.Range(-profile.roamRange, profile.roamRange);
            if (Mathf.Abs(goal - x) < 1) goal = x + (x > origin.x ? -1 : 1);
            goal = Mathf.Clamp(goal, -ArenaLimit, ArenaLimit);
        }


        // 전장 경계 안에서 이동
        private void Move(float distance)
        {
            x = Mathf.Clamp(x + distance, -ArenaLimit, ArenaLimit);
        }


        // 공격과 피격

        // 선딜과 후딜에는 피해 없이 이동만 진행
        private void StepAttack(float before)
        {
            // 시전 중 전투불능이 되어도 다른 대상으로 바꾸지 않음
            var move = attack.Move;
            float targetX = players[target] ? players[target].X : x;
            Move(attack.Travel(before, clock, (targetX - x) * facing));
            attack.Sample(before, clock, x, targetX);

            if (attack.Active && !move.snare)
            {
                if (move.delivery == Delivery.Rally)
                {
                    if (attack.FirstFrame && players[target]) Rally(move);
                }
                else
                {
                    DamagePlayers();
                    if (move.delivery == Delivery.Blast)
                    {
                        Die();
                        return;
                    }
                }
            }

            if (clock < move.Duration) return;
            cooldown = pattern.CooldownSeconds.Value ?? profile.attackInterval * Random.Range(.8f, 1.2f);
            if (profile.idleAfterAttack) recovery = profile.idle.Length / (float)profile.idleRate;
            Enter(YokaiAct.Idle);
        }


        // 같은 전장의 생존 개체만 강화, 시간과 배율은 전투 테스트값
        private void Rally(YokaiMove move)
        {
            foreach (var ally in players[target].Opponents)
            {
                if (!ally || ally.Defeated || Mathf.Abs(ally.x - x) > move.reach) continue;

                if (move.haste) ally.hasteTime = 4;
                else ally.powerTime = 4;
            }
        }


        // GDD-005 대시 무적과 피격 무적은 강림의 최종 피격 경로에서 확인
        private void DamagePlayers()
        {
            for (int i = 0; i < players.Length; i++)
            {
                var player = players[i];
                if (!player || player.Down || !attack.Contact(i, x, player.X, player.Y)) continue;

                // 미정 계수는 기존 망자병과 같은 전투 테스트값
                float power = combat.Attack * (powerTime > 0 ? 1.2f : 1);
                int push = player.X < x ? -1 : 1;
                if (!player.TakeHit(power, pattern.CoefficientPercent.Value ?? 100, push, attack.Move.fear)) continue;

                dealt.Record(now, new Vector2(player.X, origin.y + player.Y + .85f), push, Element.검기, HitWeight.Heavy);
                pause = .03f;
            }
        }


        // 실제로 받은 피해만 위협도에 반영하고 사망 즉시 나머지 판정 종료
        private void ReceiveStrikes()
        {
            if (lion.act == LionAct.Change) return;
            for (int i = 0; i < players.Length; i++)
            {
                float health = combat.Health;
                if (!players[i] || !players[i].Strike(slots[i], x, ref combat, out var weight, out float stop)) continue;
                if (MonsterId == SajatalState.Id) LionDamage(health, false, i);

                threat[i] += (health - combat.Health) / combat.MaxHealth;
                int push = players[i].Facing;
                pause = stop;
                hurt.Record(now, new Vector2(x - push * .25f, origin.y + 1.1f), push, Element.검기, weight);
                engaged = true;
                notice = 0;

                // GDD-006 등급별 경직과 넉백 감소율은 테스트값
                bool heavy = weight >= HitWeight.Heavy;
                float scale = rank == Rank.상급 ? (heavy ? .35f : 0) : rank == Rank.정예 && !heavy ? .5f : 1;
                knock = rank == Rank.지역보스 ? 0 : push * (heavy ? .5f : .25f) * (rank == Rank.일반 ? 1 : rank == Rank.정예 ? .5f : .2f);
                if (Defeated)
                {
                    facing = -push;
                    Die();
                    return;
                }

                // 경직에 면역인 경우 진행 중인 기술과 방향을 그대로 유지
                if (rank == Rank.지역보스)
                {
                    if (lion.act == LionAct.Change) return;
                    continue;
                }
                stagger = YokaiView.HitSeconds * scale * profile.staggerScale;
                if (stagger <= 0) continue;

                facing = -push;
                sword?.Interrupt();
                cooldown = Mathf.Max(cooldown, .4f);
                Enter(YokaiAct.Hit);
            }
        }


        // 일반 처치와 자폭에 같은 종료 통지를 정확히 한 번 전달
        private void Die()
        {
            if (act == YokaiAct.Death) return;

            combat.Health = 0;
            if (MonsterId == SajatalState.Id) lion.act = LionAct.Rest;
            sword?.Interrupt();
            Enter(YokaiAct.Death);
            Died?.Invoke(this);
        }


        // 판정이 끝난 시점의 상태만 표시기에 전달
        private void Present(float dt)
        {
            view.Show(new Vector3(x, origin.y, origin.z), facing, act, attack, sword, clock, now,
                combat, hurt, dealt, dt, powerTime > 0 || hasteTime > 0);
            if (MonsterId == SajatalState.Id) view.ShowLion(lion);
        }
    }
}
