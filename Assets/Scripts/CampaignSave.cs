using System;
using System.Collections.Generic;
using UnityEngine;

namespace Baekgyurok
{
    /// <summary>
    /// RoomSession.cs가 소유하고 SaveFiles.cs가 슬롯 단위로 기록하는 호스트 진행도
    /// </summary>
    [Serializable]
    internal sealed class CampaignSave
    {
        // 슬롯 정보

        // 저장 형식과 소유 계정
        public int version;
        public string owner;

        // 마지막 저장 시각
        public long utcTicks;

        // HallNetwork.cs의 본부 상자 비트 마스크
        public int destroyedCrates;

        // GDD-004 스토리 진행과 일반 모드의 도전 식별자
        public bool storyComplete;
        public string challengeId = "";

        // 진행 중인 빌드와 지역 진입 직전 복사본
        public RunState current = new();
        public RunState entry;

        // 본부는 0, 출격 후 지역과 방 번호는 1부터 시작
        public int region, stage;

        // 전야제 진행 중인 방과 개방된 귀문, 소모한 방을 한 슬롯에 보관
        public Playground.FestivalRoute festival;


        // 호스트가 선택한 새 슬롯에 스토리 시작 상태 구성
        internal static CampaignSave New(string playerId)
        {
            // 플레이어별 기록은 본부 스폰 시 생성
            return new CampaignSave { version = 1, owner = playerId };
        }


        // 파일 손상과 잘못된 체크포인트 감지
        internal bool Valid(string playerId)
        {
            // JsonUtility가 비어 있는 참조를 객체로 복원할 수 있어 지역 번호로 진입 여부 판별
            return version == 1 && owner == playerId && utcTicks > 0 && utcTicks <= DateTime.MaxValue.Ticks
                && region >= 0 && stage >= 0 && current != null && current.Valid()
                && (region == 0 ? stage == 0 : stage > 0 && entry != null && entry.Valid())
                && (region != 1 || festival.Valid(stage))
                && (string.IsNullOrEmpty(challengeId) || storyComplete && Guid.TryParseExact(challengeId, "N", out _));
        }


        // GDD-004 지역 진입 직전의 개인 장비와 공동 증강을 독립적으로 보존
        internal void EnterRegion(int number)
        {
            // 순차 진행과 완료 지역 재입장 제한
            if (region != 0 || number <= 0 || number != current.cleared + 1)
                throw new InvalidOperationException("진입할 수 없는 지역입니다.");

            // 이후 획득한 장비가 복구 원본을 변경하지 않도록 깊은 복사
            entry = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(current));
            region = number;
            stage = 1;
            festival = default;
        }


        // GDD-004·011 성공 시 성장 유지, 실패 시 모드별 복구
        internal void ReturnToHall(bool success)
        {
            // 미출격 상태의 중복 정산 방지
            if (region == 0) return;

            // 일반 실패 시 새 도전으로 전환하고 스토리 실패 시 진입 전 상태 복원
            if (success) current.cleared = region;
            else if (string.IsNullOrEmpty(challengeId)) current = entry;
            else StartChallenge();

            // 시도 단위 상태 해제
            region = stage = 0;
            festival = default;
            entry = null;
        }


        // 스토리 완료 후 별도 일반 도전 시작
        internal void StartChallenge()
        {
            // GDD-012 일반 모드 해금 조건
            if (!storyComplete) throw new InvalidOperationException("스토리 완료가 필요합니다.");

            // 개인 영구 기록과 분리된 런 상태 초기화
            challengeId = Guid.NewGuid().ToString("N");
            current = new RunState();
            region = stage = 0;
            festival = default;
            entry = null;
        }
    }

    /// <summary>
    /// CampaignSave.cs의 공동 진행과 HallNetwork.cs에서 식별한 참가자별 임시 상태
    /// </summary>
    [Serializable]
    internal sealed class RunState
    {
        // GDD-004 완료 지역과 공동 공명 증강 ID
        public int cleared;
        public List<string> augments = new();

        // 퇴장한 동료의 상태도 같은 슬롯 안에 보관
        public List<PlayerBuild> players = new();


        // 캐릭터나 PlayerRef 대신 개인 ID로 기존 기록 복원
        internal PlayerBuild Player(string id)
        {
            // 기존 동료 재참가
            foreach (var player in players)
                if (player.id == id) return player;

            // 신규 동료에게 이전 동료의 장비나 재화 이전 금지
            var added = new PlayerBuild { id = id };
            players.Add(added);
            return added;
        }


        // 중복 개인 키와 잘못된 위치 및 재화 검출
        internal bool Valid()
        {
            // 필수 컬렉션 검사
            if (cleared < 0 || players == null || augments == null) return false;

            // 플레이어마다 하나의 기록만 허용
            var ids = new HashSet<string>();
            foreach (var player in players)
                if (player == null || !Guid.TryParseExact(player.id, "N", out _) || !ids.Add(player.id)
                    || player.coins < 0 || !float.IsFinite(player.hallX) || !(player.stairs >= 0 && player.stairs <= 1)
                    || player.marketRoom < 0 || !float.IsFinite(player.marketHealth) || player.marketHealth < 0
                    || (player.marketRoom > 0 && player.marketDown != (player.marketHealth == 0))
                    || !float.IsFinite(player.marketSpellCooldown) || player.marketSpellCooldown < 0
                    || !float.IsFinite(player.marketDrawCooldown) || player.marketDrawCooldown < 0
                    || player.equipment == null) return false;
            return true;
        }
    }

    /// <summary>
    /// HallNetwork.cs의 안전한 본부 복귀 위치와 CampaignSave.cs의 개인 빌드
    /// </summary>
    [Serializable]
    internal sealed class PlayerBuild
    {
        // 로컬 프로필의 영속 식별자
        public string id;

        // 공중 동작이나 대화 진행은 저장하지 않고 바닥 위치와 방향만 복원
        public float hallX, stairs;
        public int facing;

        // GDD-011·012 출격 상태
        public int coins;
        public float ultimateGauge;
        // 전야제 방 입장 시의 개인 상태, 이전 저장 파일은 방 번호 0
        public int marketRoom;
        public float marketHealth, marketDrawCooldown;
        public bool marketDown;
        public float marketSpellCooldown;
        public bool initialBenefitsGranted;
        public List<SavedEquipment> equipment = new();
    }

    /// <summary>
    /// CampaignSave.cs의 무기·요술·요기 인스턴스와 귀속 개조 보존
    /// </summary>
    [Serializable]
    internal sealed class SavedEquipment
    {
        // 장착 위치와 종류 및 인스턴스 식별자
        public string slot, contentId, instanceId;

        // 등급 및 선택 개조 ID
        public int grade;
        public List<string> modifications = new();
    }
}
