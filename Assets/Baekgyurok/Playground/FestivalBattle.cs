using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalNetwork.cs와 FestivalView.cs가 공유하는 GDD-013 전투방 진행
    /// 사자와 귀문은 재사용하고 적 편성, 발판과 폭죽만 방 단위로 교체
    /// </summary>
    public sealed partial class FestivalBattle : MonoBehaviour
    {
        // GDD-013 일반 전투방 한 곳의 최대 복제 자리
        internal const int MaxEnemies = 12, MaxCrates = 4;

        [System.Serializable]
        private sealed class Room
        {
            // 씬 편성을 식별하는 장소명
            public string location;
            // 배열 앞쪽부터 입장 시 배치하고 이후에는 동시 상한 내에서 증원
            [Min(1)] public int initial = 3, limit = 6;
            public YokaiActor[] enemies;
            public FestivalFireworks[] crates;
            // 배경에 그려진 중앙 좌판 외의 추가 발판 윗면 중심
            public Vector2[] platforms;
        }

        // 상자별 점화, 연속 폭발 및 중복 명중 방지 기록
        private struct Fuse
        {
            internal bool ignited;
            internal float time;
            internal int affected, pulses;
        }

        [SerializeField] private VillageGangrim[] fighters;
        [SerializeField] private FestivalGates gates;
        // FestivalRoute의 고유 전투방 ID 순서로 배치한 야시장 편성
        [SerializeField] private Room[] rooms;
        // 두 상점은 같은 배경에서 전투용 오브젝트와 추가 발판만 제외
        private readonly Room shop = new Room
        {
            initial = 0, enemies = System.Array.Empty<YokaiActor>(),
            crates = System.Array.Empty<FestivalFireworks>(), platforms = System.Array.Empty<Vector2>()
        };
        private readonly Fuse[] fuses = new Fuse[MaxCrates];
        // 씬 직접 실행으로 거리를 둘러볼 때만 빈 편성과 확장된 이동 범위 사용
        private float streetLimit;
        internal bool Exploring => streetLimit > 0;
        internal float MoveLimit => Exploring ? streetLimit : FestivalMotion.Limit;
        private Room Current => Exploring ? shop : Layout(Route);
        internal FestivalRoute Route { get; private set; }
        internal int Number => Route.number;
        internal float Blackout => Finished ? Mathf.SmoothStep(0, 1, (passage.resultAge - .8f) / .4f) : passage.Blackout;
        internal bool Travelling => passage.travel > 0;
        internal int Remaining { get; private set; }
        // GDD-004 두 사자가 함께 쓰러지면 귀문 선택보다 먼저 임무 실패
        internal bool Failed => passage.failed;
        internal bool Finished => Failed || Route.Won;
        internal bool ReturnReady => passage.resultAge >= 1.2f;
        private FestivalPassage passage;
        // 이동 승인부터 암전 중 방 교체까지 고정하는 귀문 목적지
        private int destination;
        // 방 단위로 복제하는 사자탈 상태
        internal SajatalState Lion => passage.lion;
        internal YokaiActor Boss => Route.current is FestivalRoute.Lion or FestivalRoute.Puppet ? Current.enemies[0] : null;


        // 예측과 실제 전투에 같은 고유 방의 지형 적용
        private Room Layout(FestivalRoute route) => route.Shop ? shop : rooms[route.current - 1];


        // 저장된 방 입장과 귀문 통과, 게스트의 스냅샷 수신에 동일한 배치 적용
        internal void Enter(FestivalRoute route)
        {
            // 같은 방의 전멸과 귀문 개방은 이미 진행 중인 사망 연출 유지
            if (Route.current == route.current)
            {
                Route = route;
                return;
            }
            LoadRoom(route);
        }


        // 새 방 입장과 같은 방 재시험에 공통으로 사용하는 전투 상태 초기화
        internal void LoadRoom(FestivalRoute route, float previewLimit = 0)
        {
            // 퇴장한 방의 공격 판정과 폭죽 해제
            if (Number != 0)
            {
                foreach (var actor in Current.enemies) actor.gameObject.SetActive(false);
                foreach (var crate in Current.crates) crate.gameObject.SetActive(false);
            }
            gates.gameObject.SetActive(false);
            streetLimit = previewLimit;
            destination = 0;
            passage = route.Complete ? FestivalGates.Ready(route.Shop, route.Two) : default;
            System.Array.Clear(fuses, 0, fuses.Length);
            Route = route;
            Remaining = route.Complete ? 0 : Current.enemies.Length;
            if (route.Complete) return;
            foreach (var crate in Current.crates) crate.gameObject.SetActive(true);
        }


        // 동료 연결이 끊기면 출현 시각은 유지하고 재집결 필요
        internal FestivalPassage CancelGathering()
        {
            destination = 0;
            if (!Route.Shop) passage.left = passage.right = 0;
            passage.travel = 0;
            return passage;
        }


        // 본부의 개인 수련을 반영한 환도 시험 상태
        internal FestivalMotion Spawn(int slot, PlayerRef player = default, NetworkRunner runner = null) =>
            fighters[slot].MarketSpawn(player, runner);


        // 게스트는 예측하는 틱의 방 번호로 발판 판정
        internal FestivalMotion Predict(FestivalRoute route, FestivalMotion state, PlayerCommand input, float dt, bool captive) =>
            fighters[1].MarketStep(state, input, dt, Layout(route).platforms, captive);


        // 호스트와 로컬 미리보기 모두 강림의 이번 틱 F 입력만 사용
        internal void Step(ref FestivalMotion first, ref FestivalMotion second, PlayerCommand host, PlayerCommand guest, float dt)
        {
            if (Finished)
            {
                Finish(dt);
                return;
            }
            // 귀문 이동 중에는 양쪽 입력과 전투 시계를 함께 정지
            if (Travelling)
            {
                AdvancePassage(ref first, ref second, dt);
                return;
            }

            // 마을과 같은 구조 범위, A 유지 중 평타 및 요술과 중복 방지
            bool rescueFirst = CanRescue(second, first, guest) && !Lion.Captive(1);
            bool rescueSecond = CanRescue(first, second, host) && !Lion.Captive(0);
            first = fighters[0].MarketStep(first, rescueSecond ? default : host, dt, Current.platforms, Lion.Captive(0), streetLimit);
            second = fighters[1].MarketStep(second, rescueFirst ? default : guest, dt, Current.platforms, Lion.Captive(1), streetLimit);
            // 마지막 처치 후에도 사망 애니메이션 시계만 계속 진행
            TickEnemies(first.x >= 0 || second.x >= 0 || Remaining < Current.enemies.Length, dt);
            // 정리된 방을 다시 불러왔을 때 비활성 폭죽은 점화 금지
            for (int i = 0; i < Current.crates.Length; i++)
                if (Current.crates[i].gameObject.activeSelf) TickCrate(i, dt);
            first = fighters[0].Result(first);
            second = fighters[1].Result(second);
            TickSpell(ref first, ref second, dt);
            TickSpell(ref second, ref first, dt);
            // 빈 거리를 전투방 전멸로 처리하지 않도록 귀문과 진행 갱신 생략
            if (Exploring) return;
            if (Route.current == FestivalRoute.Lion) passage.lion = Boss.lion;
            if (Route.current == FestivalRoute.Puppet)
            {
                first.snared = Boss.Snares(first.x, first.y);
                second.snared = Boss.Snares(second.x, second.y);
            }
            Rescue(ref first, ref second, rescueSecond, dt);
            Rescue(ref second, ref first, rescueFirst, dt);
            if (first.combat.fighter.Down && second.combat.fighter.Down)
            {
                passage.failed = true;
                return;
            }

            // 증원까지 모두 처치한 첫 틱에만 방을 소비하고 두 목적지 확정
            if (!Route.Complete)
            {
                CountLiving();
                if (Remaining > 0) return;
                Route = Route.Clear();
            }

            // 실제로 집결한 쪽의 목적지만 이동에 사용
            if (Route.left == 0) return;
            int choice = gates.Step(ref passage, first, second, host.Talk, Route.Two, Route.Shop, dt);
            if (choice == 0) return;
            destination = choice == 1 ? Route.left : Route.right;
            AdvancePassage(ref first, ref second, dt);
        }


        // 최종 판정 뒤에는 사망과 귀환 연출만 재생
        internal void Finish(float dt)
        {
            passage.resultAge += dt;
            if (Route.Won && Boss.gameObject.activeSelf) Boss.MarketTick(dt);
        }


        // GDD-005 구조 도중 이동, 점프, 대시 또는 피격 시 중단
        private static bool CanRescue(FestivalMotion helper, FestivalMotion fallen, PlayerCommand input) =>
            fallen.combat.fighter.Down && !helper.combat.fighter.Down && input.HoldingAttack &&
            !input.Dash && !input.Jump && input.Direction == 0 && !helper.Dashing &&
            helper.combat.move < 0 && helper.stunned <= 0 && helper.y == 0 && Mathf.Abs(helper.x - fallen.x) < 1.45f;


        // GDD-004 제한 시간 없이 3초 유지 후 최대 체력 30%와 2초 무적
        private static void Rescue(ref FestivalMotion helper, ref FestivalMotion fallen, bool holding, float dt)
        {
            helper.rescue = holding && !helper.combat.fighter.Down && helper.stunned <= 0 ? helper.rescue + dt : 0;
            if (helper.rescue + .00001f < FestivalMotion.RescueSeconds) return;
            helper.rescue = 0;
            fallen.combat.fighter.Health = fallen.combat.fighter.MaxHealth * .3f;
            fallen.invincible = 2;
        }


        // 암전 중 한 틱에 두 사자와 다음 방의 첫 편성을 교체하고 밝아질 때까지 고정
        private void AdvancePassage(ref FestivalMotion first, ref FestivalMotion second, float dt)
        {
            // Enter에서 초기화되는 귀문 상태와 이동 시간을 분리
            float next = passage.travel + dt;
            if (passage.travel < FestivalPassage.SwapAt && next >= FestivalPassage.SwapAt)
            {
                Enter(Route.Move(destination));
                first = first.AtEntrance(0);
                second = second.AtEntrance(1);
                for (int i = 0; i < Current.initial; i++) Current.enemies[i].gameObject.SetActive(true);
            }
            passage.travel = next >= FestivalPassage.Duration ? 0 : next;
        }


        // 중앙 진입 또는 첫 처치로 증원, 동시 등장 상한으로 대기 중인 적도 남은 수에 포함
        private void TickEnemies(bool reinforce, float dt)
        {
            int alive = 0;
            var enemies = Current.enemies;
            for (int i = 0; i < enemies.Length; i++)
            {
                var actor = enemies[i];
                if (!actor.gameObject.activeSelf)
                {
                    if (Route.Complete || alive >= Current.limit || (i >= Current.initial && !reinforce)) break;
                    actor.gameObject.SetActive(true);
                }
                actor.MarketTick(dt);
                if (!actor.Defeated) alive++;
            }
        }


        // GDD-013 사자의 환도와 요괴의 화염구 등이 각 폭죽을 독립적으로 점화
        private void TickCrate(int index, float dt)
        {
            var crate = Current.crates[index];
            ref var fuse = ref fuses[index];
            if (!fuse.ignited)
            {
                fuse.ignited = fighters[0].LightsFuse(crate.X) || fighters[1].LightsFuse(crate.X);
                foreach (var enemy in Current.enemies)
                    if (enemy.gameObject.activeSelf && enemy.LightsFuse(index, crate.X)) fuse.ignited = true;
                return;
            }

            // 연속 폭발 전체에서 대상마다 최대 한 번 피해
            fuse.time = Mathf.Min(FestivalFireworks.End, fuse.time + dt);
            while (fuse.pulses < FestivalFireworks.Bursts && fuse.time >= FestivalFireworks.BurstTime(fuse.pulses))
            {
                fuse.pulses++;
                for (int i = 0; i < fighters.Length; i++)
                {
                    var player = fighters[i];
                    if (player.Down || !InBlast(ref fuse, i, player.X - crate.X, player.Y)) continue;
                    player.ReceiveDamage(10, player.X < crate.X ? -1 : 1);
                }
                for (int i = 0; i < Current.enemies.Length; i++)
                {
                    var enemy = Current.enemies[i];
                    if (enemy.gameObject.activeSelf && !enemy.Defeated && InBlast(ref fuse, i + 2, enemy.MarketX - crate.X, 0))
                        enemy.Blast(80, enemy.MarketX < crate.X ? -1 : 1);
                }
            }
        }


        // 대시로 회피한 경우에도 같은 상자의 뒤이은 섬광이 재타격하지 않도록 기록
        private static bool InBlast(ref Fuse fuse, int slot, float dx, float y)
        {
            int bit = 1 << slot;
            if ((fuse.affected & bit) != 0 || dx * dx + y * y > FestivalFireworks.Radius * FestivalFireworks.Radius)
                return false;
            fuse.affected |= bit;
            return true;
        }


        // 미등장 개체도 남은 요괴 수에 포함
        private void CountLiving()
        {
            Remaining = Current.enemies.Length;
            foreach (var actor in Current.enemies)
                if (actor.gameObject.activeSelf && actor.Defeated) Remaining--;
        }


        // 방 번호와 같은 틱의 개체별 표시 상태와 귀문 진행률 반환
        internal FestivalPassage Publish(NetworkArray<FestivalEnemy> frames, NetworkArray<float> times)
        {
            var enemies = Current.enemies;
            for (int i = 0; i < enemies.Length; i++)
                frames.Set(i, enemies[i].gameObject.activeSelf ? enemies[i].Capture() : default);
            for (int i = 0; i < Current.crates.Length; i++) times.Set(i, fuses[i].time);
            return passage;
        }


        // 게스트는 AI를 실행하지 않고 호스트가 전달한 자세와 체력만 복원
        internal void Receive(NetworkArray<FestivalEnemy> frames, NetworkArray<float> times, FestivalPassage state)
        {
            passage = state;
            for (int i = 0; i < Current.enemies.Length; i++)
            {
                var frame = frames[i];
                if (frame.facing == 0) continue;
                var actor = Current.enemies[i];
                if (!actor.gameObject.activeSelf) actor.gameObject.SetActive(true);
                if (Route.current == FestivalRoute.Lion) actor.lion = state.lion;
                actor.Display(frame, true);
            }
            for (int i = 0; i < Current.crates.Length; i++) fuses[i].time = times[i];
            if (Route.Complete) Remaining = 0;
            else CountLiving();
        }


        // 호스트와 동료 화면의 공통 표시
        internal void Display(bool remote)
        {
            if (!remote)
                foreach (var actor in Current.enemies)
                    if (actor.gameObject.activeSelf) actor.Display(default, false);
            for (int i = 0; i < Current.crates.Length; i++)
                if (Current.crates[i].gameObject.activeSelf) Current.crates[i].Display(fuses[i].time);
            if (Route.left != 0) gates.Display(passage, Route.Two);
        }


        // 미니맵은 현재 방의 실제 배치와 게스트가 받은 개방률을 사용
        internal System.ReadOnlySpan<YokaiActor> Enemies => Current.enemies;
        internal Vector2 GatePositions => gates.Positions;
        internal int OpenGate => (passage.left >= 1 ? 1 : 0) | (passage.right >= 1 ? 2 : 0);
        internal Vector2[] Platforms => Current.platforms;


        // 사자의 무장 표시는 몸의 위치와 시선을 적용한 뒤 갱신
        internal void Dress(FestivalMotion first, FestivalMotion second)
        {
            fighters[0].Display(first);
            fighters[1].Display(second);
        }
    }
}
