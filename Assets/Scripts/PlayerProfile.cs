using System;
using System.Collections.Generic;
using UnityEngine;

namespace Baekgyurok
{
    /// <summary>
    /// GDD-012 개인 영구 성장과 최초 보상 처리, 변경 성공 시 SaveFiles.cs로 즉시 저장
    /// </summary>
    [Serializable]
    internal sealed class PlayerProfile
    {
        // GDD-012 사자 수련 6종, 출격 준비 4종, 유료 시설 4종
        internal enum Training { Combat, Health, Defense, Agility, Spirit, Focus }
        internal enum Preparation { Coins, Gauge, Spell, Relic }
        internal enum Facility { Resonance, Weapon, Relic, Gate }

        // GDD-012 단계별 비용과 시설 해금 비용
        static readonly int[] LevelCosts = { 10, 20, 30 };
        static readonly int[] FacilityCosts = { 20, 30, 30, 50 };

        // 파일 형식과 로컬 프로필 ID
        [SerializeField] int version;
        [SerializeField] string playerId;

        // 현재 보유 및 누적 공적
        [SerializeField] int merit, lifetime;

        // 단계 및 영구 해금 기록
        [SerializeField] int[] training, preparation;
        [SerializeField] bool[] facilities;

        // 스토리 공통 또는 일반 모드 도전별 지급 식별자
        [SerializeField] List<string> rewards;

        // 세션에서 사용할 개인 정보와 누적 기반 공훈
        internal string Id => playerId;
        internal int Merit => merit;
        internal int Lifetime => lifetime;
        internal string Title => lifetime >= 600 ? "백귀의 영웅" : lifetime >= 300 ? "공훈 사자" :
            lifetime >= 150 ? "정예 사자" : lifetime >= 50 ? "숙련 사자" : "신참 사자";


        // 최초 실행 시 개인 성장 초기화
        internal static PlayerProfile New()
        {
            // 슬롯 생성이나 캐릭터 변경 시에는 재발급하지 않는 ID
            return new PlayerProfile
            {
                version = 1, playerId = Guid.NewGuid().ToString("N"),
                training = new int[6], preparation = new int[4],
                facilities = new bool[FacilityCosts.Length], rewards = new List<string>()
            };
        }


        // 역직렬화 후 개인 기록 범위 검사
        internal bool Valid()
        {
            // 단계 수 및 누적 공적 역전 검사
            return version == 1 && Guid.TryParseExact(playerId, "N", out _) && merit >= 0 && lifetime >= merit
                && training?.Length == 6 && preparation?.Length == 4 && facilities?.Length == FacilityCosts.Length
                && rewards != null && Array.TrueForAll(training, ValidLevel) && Array.TrueForAll(preparation, ValidLevel);
        }


        // 미구매부터 최대 단계까지 허용
        static bool ValidLevel(int level) => level >= 0 && level <= LevelCosts.Length;


        // 개인 수련 단계 조회
        internal int Level(Training item) => training[(int)item];


        // 개인 출격 준비 단계 조회
        internal int Level(Preparation item) => preparation[(int)item];


        // 공동 이용과 구분되는 개인 영구 해금 여부
        internal bool Unlocked(Facility item) => facilities[(int)item];


        // 확정된 상급 요괴 또는 지역 보스 보상만 개인별 1회 기록
        internal static bool Award(SaveFiles files, string challengeId, string rewardId, bool regionBoss)
        {
            // 스토리는 슬롯이나 방에 무관한 고유 보상 ID, 일반은 도전마다 별도 키 사용
            if (string.IsNullOrWhiteSpace(rewardId)) throw new ArgumentException(nameof(rewardId));
            string key = (string.IsNullOrEmpty(challengeId) ? "story" : challengeId) + "/" + rewardId;
            if (files.Profile.rewards.Contains(key)) return false;

            // GDD-012 상급 요괴 10, 지역 보스 30 공적과 지급 이력 동시 기록
            var next = Copy(files);
            int amount = regionBoss ? 30 : 10;
            next.rewards.Add(key);
            next.merit += amount;
            next.lifetime += amount;
            files.StoreProfile(next);
            return true;
        }


        // 본부의 사자 수련 구매
        internal static bool Upgrade(SaveFiles files, Training item) => Upgrade(files, (int)item, false);


        // 본부의 출격 준비 구매
        internal static bool Upgrade(SaveFiles files, Preparation item) => Upgrade(files, (int)item, true);


        // 잔액 및 최대 단계 확인 후 결제와 강화 동시 기록
        static bool Upgrade(SaveFiles files, int index, bool prepare)
        {
            // 구매 가능 여부 확인
            var next = Copy(files);
            var levels = prepare ? next.preparation : next.training;
            int level = levels[index];
            if (level >= LevelCosts.Length || next.merit < LevelCosts[level]) return false;

            // 단계별 비용 차감
            next.merit -= LevelCosts[level];
            levels[index]++;
            files.StoreProfile(next);
            return true;
        }


        // 유료 시설 영구 해금
        internal static bool Unlock(SaveFiles files, Facility item)
        {
            // 중복 구매와 잔액 부족 차단
            int cost = FacilityCosts[(int)item];
            if (files.Profile.Unlocked(item) || files.Profile.merit < cost) return false;

            // 개인 해금만 기록
            var next = Copy(files);
            next.merit -= cost;
            next.facilities[(int)item] = true;
            files.StoreProfile(next);
            return true;
        }


        // GDD-012 수련과 출격 준비만 초기화하고 해금 및 누적 공적 보존
        internal static void RefundUpgrades(SaveFiles files)
        {
            // 단계별 사용액 전액 환급
            var next = Copy(files);
            foreach (var levels in new[] { next.training, next.preparation })
            {
                foreach (int level in levels)
                    for (int i = 0; i < level; i++) next.merit += LevelCosts[i];
                Array.Clear(levels, 0, levels.Length);
            }
            files.StoreProfile(next);
        }


        // 파일 교체에 실패해도 원래 프로필을 보존하기 위한 변경용 복사본
        static PlayerProfile Copy(SaveFiles files) =>
            JsonUtility.FromJson<PlayerProfile>(JsonUtility.ToJson(files.Profile));
    }
}
