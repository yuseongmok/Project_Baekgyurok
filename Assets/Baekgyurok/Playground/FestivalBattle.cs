using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalNetwork.cs와 FestivalView.cs가 공유하는 GDD-013 전투방 진행
    /// 사자와 귀문은 재사용하고 적 편성, 발판과 폭죽만 방 단위로 교체
    /// </summary>
    public sealed class FestivalBattle : MonoBehaviour
    {
        // GDD-013 일반 전투방 한 곳의 최대 복제 자리
        internal const int MaxEnemies = 12, MaxCrates = 4;

        [System.Serializable]
        private sealed class Room
        {
            // 두루마리에 방 번호와 함께 표시할 장소명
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
        [SerializeField] private Room[] rooms;
        private readonly Fuse[] fuses = new Fuse[MaxCrates];
        private Room Current => rooms[Number - 1];
        internal int Number { get; private set; }
        internal string Location => Current.location;
        internal float Blackout => passage.Blackout;
        internal bool Travelling => passage.travel > 0;
        internal bool HasNext => Number < rooms.Length;
        internal int Remaining { get; private set; }
        private FestivalPassage passage;


        // 저장된 방 입장과 귀문 통과, 게스트의 스냅샷 수신에 동일한 배치 적용
        internal void Enter(int number)
        {
            if (Number == number) return;
            if (Number != 0)
            {
                foreach (var actor in Current.enemies) actor.gameObject.SetActive(false);
                foreach (var crate in Current.crates) crate.gameObject.SetActive(false);
            }
            gates.gameObject.SetActive(false);
            passage = default;
            System.Array.Clear(fuses, 0, fuses.Length);
            Number = number;
            Remaining = Current.enemies.Length;
            foreach (var crate in Current.crates) crate.gameObject.SetActive(true);
        }


        // 동료 연결이 끊기면 출현 시각은 유지하고 재집결 필요
        internal FestivalPassage CancelGathering()
        {
            passage.left = passage.right = passage.travel = 0;
            return passage;
        }


        // 본부의 개인 수련을 반영한 환도 시험 상태
        internal FestivalMotion Spawn(int slot, PlayerRef player = default, NetworkRunner runner = null) =>
            fighters[slot].MarketSpawn(player, runner);


        // 게스트는 예측하는 틱의 방 번호로 발판 판정
        internal FestivalMotion Predict(int number, FestivalMotion state, PlayerCommand input, float dt) =>
            fighters[1].MarketStep(state, input, dt, rooms[number - 1].platforms);


        // 호스트와 로컬 미리보기 모두 강림의 이번 틱 F 입력만 사용
        internal void Step(ref FestivalMotion first, ref FestivalMotion second, PlayerCommand host, PlayerCommand guest, float dt)
        {
            // 귀문 이동 중에는 양쪽 입력과 전투 시계를 함께 정지
            if (Travelling)
            {
                AdvancePassage(ref first, ref second, dt);
                return;
            }

            first = fighters[0].MarketStep(first, host, dt, Current.platforms);
            second = fighters[1].MarketStep(second, guest, dt, Current.platforms);
            TickEnemies(first.x >= 0 || second.x >= 0 || Remaining < Current.enemies.Length, dt);
            for (int i = 0; i < Current.crates.Length; i++) TickCrate(i, dt);
            first = fighters[0].Result(first);
            second = fighters[1].Result(second);
            CountLiving();

            // 집결한 문에서 강림의 이동이 승인된 경우에만 암전 시작
            if (Remaining == 0 && gates.Step(ref passage, first, second, host.Talk, dt) && HasNext)
                AdvancePassage(ref first, ref second, dt);
        }


        // 암전 중 한 틱에 두 사자와 다음 방의 첫 편성을 교체하고 밝아질 때까지 고정
        private void AdvancePassage(ref FestivalMotion first, ref FestivalMotion second, float dt)
        {
            // Enter에서 초기화되는 귀문 상태와 이동 시간을 분리
            float next = passage.travel + dt;
            if (passage.travel < FestivalPassage.SwapAt && next >= FestivalPassage.SwapAt)
            {
                Enter(Number + 1);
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
                    if (alive >= Current.limit || (i >= Current.initial && !reinforce)) break;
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
                actor.Display(frame, true);
            }
            for (int i = 0; i < Current.crates.Length; i++) fuses[i].time = times[i];
            CountLiving();
        }


        // 호스트와 동료 화면의 공통 표시
        internal void Display(bool remote)
        {
            if (!remote)
                foreach (var actor in Current.enemies)
                    if (actor.gameObject.activeSelf) actor.Display(default, false);
            for (int i = 0; i < Current.crates.Length; i++) Current.crates[i].Display(fuses[i].time);
            if (Remaining == 0) gates.Display(passage);
        }


        // 미니맵은 현재 방의 실제 배치와 게스트가 받은 개방률을 사용
        internal System.ReadOnlySpan<YokaiActor> Enemies => Current.enemies;
        internal Vector2 GatePositions => gates.Positions;
        internal int OpenGate => passage.left >= 1 ? 1 : passage.right >= 1 ? 2 : 0;
        internal Vector2[] Platforms => Current.platforms;


        // 사자의 무장 표시는 몸의 위치와 시선을 적용한 뒤 갱신
        internal void Dress(FestivalMotion first, FestivalMotion second)
        {
            fighters[0].Display(first);
            fighters[1].Display(second);
        }
    }
}
