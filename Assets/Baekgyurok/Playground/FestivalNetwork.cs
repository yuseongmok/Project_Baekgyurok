using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// RoomSession.cs의 출격 기록과 두 플레이어의 입력을 관리하고 FestivalView.cs에 진행 상태 전달
    /// </summary>
    [RequireComponent(typeof(NetworkObject), typeof(FestivalView))]
    public sealed class FestivalNetwork : NetworkBehaviour
    {
        // 이현의 씬 준비를 확인한 접속자
        [Networked] private PlayerRef Partner { get; set; }
        // 강림과 이현의 독립된 위치 및 동작
        [Networked] private FestivalMotion Gangrim { get; set; }
        [Networked] private FestivalMotion Ihyeon { get; set; }
        // 호스트가 확정한 개체별 표시 상태와 폭죽 점화 후 경과 시간
        [Networked] private int Number { get; set; }
        [Networked] private FestivalPassage Passage { get; set; }
        [Networked, Capacity(FestivalBattle.MaxEnemies)] private NetworkArray<FestivalEnemy> Enemies => default;
        [Networked, Capacity(FestivalBattle.MaxCrates)] private NetworkArray<float> Fuses => default;
        private FestivalBattle battle;
        // 호스트에서 재접속과 다른 동료의 신규 참가를 구분
        private string partnerId;
        // 화면 표시 전용 참조
        private FestivalView stage;


        // 호스트에서만 첫 진입 기록 생성, 저장 슬롯을 다시 열면 원본 보존
        public override void Spawned()
        {
            stage = GetComponent<FestivalView>();
            battle = GetComponent<FestivalBattle>();
            if (!HasStateAuthority)
            {
                Runner.SetIsSimulated(Object, true);
                RPC_Ready();
                return;
            }

            Gangrim = battle.Spawn(0, Runner.LocalPlayer, Runner);
            Ihyeon = battle.Spawn(1);
            // GDD-004 씬 로드 성공 후 첫 조작 전에 본부에서 확정한 빌드 보존
            var room = RoomSession.Current;
            if (room && room.Host && room.Campaign.region == 0)
            {
                room.Campaign.EnterRegion(1);
                room.MarkChanged();
                room.Flush();
            }
            Number = room && room.Host ? room.Campaign.stage : 1;
            battle.Enter(Number);
        }


        // 새 방의 첫 조작 전에 호스트 슬롯에 두 사람의 입장 상태를 함께 기록
        private void SaveEntrance()
        {
            var room = RoomSession.Current;
            if (!room || !room.Host) return;
            var campaign = room.Campaign;
            campaign.stage = Number;
            Record(campaign.current.Player(room.Files.Profile.Id), Gangrim);
            if (!string.IsNullOrEmpty(partnerId)) Record(campaign.current.Player(partnerId), Ihyeon);
            room.MarkChanged();
            room.Flush();
        }


        // 출격 원본은 그대로 두고 개인 ID에 연결된 현재 진행만 변경
        private void Record(PlayerBuild build, FestivalMotion state)
        {
            build.marketRoom = Number;
            build.marketHealth = state.combat.fighter.Health;
            build.marketDrawCooldown = state.combat.drawCooldown;
            build.ultimateGauge = state.combat.fighter.Gauge;
        }


        // 두 사자의 씬 준비가 끝나면 즉시 조작 시작
        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_Ready(RpcInfo info = default)
        {
            if (info.Source == PlayerRef.None || info.Source == Runner.LocalPlayer ||
                !Runner.IsPlayerValid(info.Source)) return;
            if (Partner != PlayerRef.None) return;
            string id = RoomSession.GuestId(Runner.GetPlayerConnectionToken(info.Source));
            if (partnerId == null || partnerId != id) Ihyeon = battle.Spawn(1, info.Source, Runner);
            partnerId = id;
            Partner = info.Source;
        }


        // 호스트는 양쪽 이동을 확정하고 게스트는 자기 이동만 예측
        public override void FixedUpdateNetwork()
        {
            // 복제 대상이 아닌 요괴 AI와 폭죽 명중 기록은 호스트의 진행 틱에서만 변경
            if (HasStateAuthority && !Runner.IsForward) return;
            if (Partner == PlayerRef.None) return;
            if (HasStateAuthority && !Runner.IsPlayerValid(Partner))
            {
                Partner = PlayerRef.None;
                Passage = battle.CancelGathering();
                return;
            }

            // 두루마리 표시는 전투 진행과 독립
            float dt = Runner.DeltaTime;
            if (HasStateAuthority)
            {
                Runner.TryGetInputForPlayer(Runner.LocalPlayer, out PlayerCommand host);
                Runner.TryGetInputForPlayer(Partner, out PlayerCommand guest);
                // 양쪽의 명중과 피격이 반영된 최종 결과만 한 틱에 게시
                var first = Gangrim;
                var second = Ihyeon;
                battle.Step(ref first, ref second, host, guest, dt);
                Gangrim = first;
                Ihyeon = second;
                Passage = battle.Publish(Enemies, Fuses);
                if (Number != battle.Number)
                {
                    Number = battle.Number;
                    SaveEntrance();
                }
            }
            else if (Partner == Runner.LocalPlayer && Passage.travel == 0)
            {
                Runner.TryGetInputForPlayer(Partner, out PlayerCommand guest);
                Ihyeon = battle.Predict(Number, Ihyeon, guest, dt);
            }
        }


        // 씬과 캐릭터의 표시만 갱신
        public override void Render()
        {
            bool paired = Partner != PlayerRef.None;
            if (!HasStateAuthority && Number > 0)
            {
                battle.Enter(Number);
                if (paired) battle.Receive(Enemies, Fuses, Passage);
            }
            if (paired) battle.Display(!HasStateAuthority);
            stage.Show(Gangrim, Ihyeon, paired);
        }
    }
}
