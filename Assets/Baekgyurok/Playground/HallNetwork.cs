using Fusion;
using UnityEngine;
using Baekgyurok.Combat;
using Baekgyurok.Data;
using Walker = Baekgyurok.Playground.HeadquartersHall.Walker;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// RoomSession.cs의 호스트 슬롯에서 본부 상태를 복원하고 HeadquartersHall.cs의 이동 결과 동기화
    /// </summary>
    [RequireComponent(typeof(HeadquartersHall), typeof(NetworkObject))]
    public sealed class HallNetwork : NetworkBehaviour
    {
        [Networked] public Walker Gangrim { get; set; }
        [Networked] public Walker Ihyeon { get; set; }
        [Networked] public PlayerRef Guest { get; set; }
        [Networked] public int DestroyedCrates { get; set; }

        // 귀문 연출과 출격 허용 시점을 일치시키는 호스트 진행률
        [Networked] private float Opening { get; set; }
        // 씬 전환 요청 이후 추가 입력 차단
        [Networked] private NetworkBool Departing { get; set; }
        // GDD-004 같은 스토리 진행에서 이미 클리어한 전야제 귀문 비활성
        [Networked] private NetworkBool FestivalCleared { get; set; }

        // 프로필별 수련과 저장된 개인 게이지의 본부 스냅샷
        [Networked] public FighterState GangrimStats { get; set; }
        [Networked] public FighterState IhyeonStats { get; set; }

        // 호스트에서만 수련 수치 계산에 사용
        private GameDatabase database;
        HeadquartersHall hall;
        PlayerRef displayedGuest;

        // 상태 권한에서만 유지하는 현 참가자별 본부 기록
        RoomSession room;
        PlayerBuild hostBuild, guestBuild;
        PlayerRef returningGuest;


        // 본부 스폰 시 호스트 슬롯에서 공동 상태와 개별 위치 복원
        public override void Spawned()
        {
            hall = GetComponent<HeadquartersHall>();
            room = RoomSession.Current;
            if (HasStateAuthority)
            {
                database = CombatAssets.Load().Database;
                DestroyedCrates = hall.CrateMask;
                if (room && room.Host)
                {
                    hostBuild = room.Campaign.current.Player(room.Files.Profile.Id);
                    FestivalCleared = room.Campaign.current.cleared >= 1;
                    DestroyedCrates = room.Campaign.destroyedCrates;
                }
                // 훈련장 동행자만 무철 옆에서 복귀하고 이후 접속자는 저장 위치를 쓴다.
                returningGuest = PlayerRef.None;
                if (hall.FromTraining)
                    foreach (var player in Runner.ActivePlayers)
                        if (player != Runner.LocalPlayer) returningGuest = player;
                Gangrim = hall.FromTraining ? hall.HallSpawn(0) : Restore(0, hostBuild);
                Ihyeon = hall.HallSpawn(1);
                GangrimStats = RestoreStats(Runner.LocalPlayer, hostBuild);
            }
            else Runner.SetIsSimulated(Object, true);
        }


        // 본부 입장 시 권한 측이 수련을 한 번만 적용
        private FighterState RestoreStats(PlayerRef player, PlayerBuild build)
        {
            // 이전 동료의 개인 상태가 빈 슬롯에 남지 않도록 제거
            if (player == PlayerRef.None) return default;

            return FighterState.Create(database, room ? room.TrainingFor(player) : default,
                player.RawEncoded, build?.ultimateGauge ?? 0);
        }


        // 이전 공격이나 대화는 재개하지 않고 위치와 방향만 적용
        static Walker Restore(int index, PlayerBuild build)
        {
            // 새 동료는 기존 기본 위치에서 시작
            var state = HeadquartersHall.Initial(index);
            if (build == null || build.facing == 0) return state;

            // 본부 이동 범위 안으로 제한
            state.x = Mathf.Clamp(build.hallX, -HeadquartersHall.Limit, HeadquartersHall.Limit);
            state.dir = build.facing > 0 ? 1 : -1;
            state.stairs = build.stairs;
            return state;
        }


        // 위치가 바뀐 경우에만 호스트 저장 예약
        void Capture(PlayerBuild build, Walker state)
        {
            if (build == null || build.hallX == state.x && build.stairs == state.stairs && build.facing == state.dir) return;

            // 점프 높이와 속도는 저장 대상에서 제외
            build.hallX = state.x;
            build.stairs = state.stairs;
            build.facing = state.dir;
            room.MarkChanged();
        }


        // 참가자 교체 및 입력 처리 후 상태 권한의 결과만 기록
        public override void FixedUpdateNetwork()
        {
            if (Departing) return;
            // 게스트의 대화 입력과 분리된 강림의 단발 F 입력
            bool depart = false;
            if (HasStateAuthority)
            {
                var other = PlayerRef.None;
                foreach (var player in Runner.ActivePlayers)
                    if (player != Runner.LocalPlayer) other = player;
                if (Guest != other || other != PlayerRef.None && guestBuild == null && room)
                {
                    // 교체된 동료에게 이전 집결의 개방 상태가 승계되지 않도록 초기화
                    Opening = 0;
                    Guest = other;
                    guestBuild = null;
                    if (room && room.Host && other != PlayerRef.None)
                    {
                        // PlayerRef는 재접속 때 달라질 수 있어 연결 시 받은 ID로 조회
                        string id = RoomSession.GuestId(Runner.GetPlayerConnectionToken(other));
                        if (id != null && id != room.Files.Profile.Id)
                            guestBuild = room.Campaign.current.Player(id);
                    }
                    Ihyeon = other != PlayerRef.None && other == returningGuest
                        ? hall.HallSpawn(1) : Restore(1, guestBuild);
                    returningGuest = PlayerRef.None;
                    IhyeonStats = RestoreStats(other, guestBuild);
                }
                Runner.TryGetInputForPlayer(Runner.LocalPlayer, out PlayerCommand host);
                depart = host.Talk && Opening >= 1;
                Gangrim = Simulate(0, Gangrim, host);
            }
            // Only predict our own slot. The host commits shared crate hits.
            if (Guest != PlayerRef.None && (HasStateAuthority || Guest == Runner.LocalPlayer))
            {
                Runner.TryGetInputForPlayer(Guest, out PlayerCommand guest);
                Ihyeon = Simulate(1, Ihyeon, guest);
            }

            // 재시뮬레이션이나 클라이언트 예측 결과는 파일에 반영하지 않음
            if (!HasStateAuthority || !Runner.IsForward || !room || !room.Host) return;
            Capture(hostBuild, Gangrim);
            Capture(guestBuild, Ihyeon);
            if (room.Campaign.destroyedCrates != DestroyedCrates)
            {
                room.Campaign.destroyedCrates = DestroyedCrates;
                room.MarkChanged();
            }

            // GDD-004 두 사람의 이번 틱 이동과 접속 상태를 모두 확인한 뒤 출격
            bool together = !FestivalCleared && Guest != PlayerRef.None && guestBuild != null &&
                Gangrim.stairs >= 1 && Ihyeon.stairs >= 1;
            Opening = GuimunPortal.Progress(Opening, together, Runner.DeltaTime);
            if (depart && together && room.Campaign.region == 0 && room.Campaign.current.cleared == 0)
                Departing = TrainingRoute.EnterFestival(Runner);
        }

        Walker Simulate(int index, Walker state, PlayerCommand input)
        {
            var result = hall.AdvancePlayer(index, state, input, Runner.DeltaTime, DestroyedCrates, out int crates);
            if (HasStateAuthority) DestroyedCrates = crates;
            return result;
        }

        public override void Render()
        {
            hall.ShowSession(Gangrim, Ihyeon, DestroyedCrates, Guest != PlayerRef.None, displayedGuest != Guest, Opening, Departing, FestivalCleared);
            displayedGuest = Guest;
        }
    }

    public sealed partial class HeadquartersHall
    {
        internal Walker AdvancePlayer(int i, Walker state, PlayerCommand input, float dt, int crates, out int result)
        {
            walkers[i] = state;
            destroyedCrates = crates;
            if (!HandleTalk(i, input.Attack || input.Talk, input.Cancel, dt))
            {
                int move = Mathf.Clamp(input.Direction, -1, 1);
                walkers[i].climb = Mathf.Clamp(input.Climb, -1, 1);
                if (!HandleStrike(i, input.Attack, input.Dash, move, dt))
                    Step(i, move, input.Jump, input.Hold, input.Dash, dt);
            }
            result = destroyedCrates;
            return walkers[i];
        }

        internal void ShowSession(Walker host, Walker guest, int crates, bool present, bool changed, float opening, bool departing, bool cleared)
        {
            gateProgress = opening;
            festivalCleared = cleared;
            if (departing) travelling = true;
            walkers[0] = host;
            walkers[1] = guest;
            destroyedCrates = crates;
            paired = present;
            if (changed)
            {
                visuals[1].trail.Clear();
                trails[1]?.Clear();
                visuals[1].pose = null;
            }
            players[1].gameObject.SetActive(present);
            Present(Time.deltaTime);
        }

        GUIStyle roomStyle;
        void DrawRoom(Rect area)
        {
            var room = RoomSession.Current;
            if (!room) return;
            if (roomStyle == null)
            {
                if (!font) font = Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},18);
                roomStyle = new GUIStyle(GUI.skin.box){font=font,alignment=TextAnchor.MiddleCenter};
            }
            float s = area.width / 640f;
            roomStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10*s));
            GUI.BeginGroup(new Rect(area.x,Screen.height-area.yMax,area.width,area.height));
            string status = paired ? "2/2" : "참가 대기  1/2";
            GUI.Box(new Rect(6*s,6*s,219*s,21*s), $"방 코드  {room.Code}    ·    {PlayerName(selected)}    ·    {status}", roomStyle);
            // 개인 공적과 호스트 저장 상태를 로컬 화면에만 표시
            var profile = room.Files.Profile;
            string owner = room.Host ? $"슬롯 {room.Slot:00}" : "동료";
            GUI.Box(new Rect(231*s,6*s,185*s,21*s), $"{owner}  ·  {profile.Title}  ·  공적 {profile.Merit}", roomStyle);
            if (room.SaveFailed)
            {
                GUI.Box(new Rect(155*s,30*s,330*s,21*s), "저장 실패 · 저장 공간을 확인하세요. 재시도 중", roomStyle);
                if (GUI.Button(new Rect(503*s,30*s,131*s,21*s), "저장 없이 나가기", roomStyle)) room.Leave(true);
            }
            else if (room.Files.ProfileRecovered)
                GUI.Box(new Rect(155*s,30*s,330*s,21*s), "개인 기록을 직전 백업에서 복구했습니다.", roomStyle);
            if (GUI.Button(new Rect(560*s,6*s,74*s,21*s),"방 나가기",roomStyle)) room.Leave();
            if (paired)
            {
                float other = walkers[1-selected].x;
                float offset = other - view.transform.position.x;
                if (Mathf.Abs(offset) > 10)
                {
                    int distance = Mathf.RoundToInt(Mathf.Abs(other-walkers[selected].x)*32);
                    string label = $"{PlayerName(1-selected)}  {distance}px";
                    GUI.Box(new Rect((offset<0?4:541)*s,168*s,95*s,21*s),
                        offset<0?"◀ "+label:label+" ▶",roomStyle);
                }
            }
            GUI.EndGroup();
        }
    }
}
