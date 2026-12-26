using System;
using Baekgyurok.Data;
using Fusion;

namespace Baekgyurok.Combat
{
    /// <summary>
    /// StatCalculator.cs의 지역별 능력치로 초기화하는 요괴별 전투 상태
    /// TrainingPlayground.cs에서 모형별로 복제하며 TrainingCombat.cs의 확정 타격만 반영
    /// </summary>
    public struct MonsterState : INetworkStruct
    {
        // 개체별 초기값과 현재 상태

        // 0은 방어 전 피해만 측정하는 무제한 허수아비
        public int MonsterId;

        // 지역 보정 후 체력과 능력치
        public float MaxHealth, Health, Attack, Defense;

        // GDD-006 상태별 남은 시간 (초)
        public float Bleed, Burn, Fear, Confusion, Freeze, Stun;

        // 지역 보스 제압 누적량과 남은 시간 (초)
        public float Suppression, SuppressedSeconds;

        public bool Defeated => MonsterId != 0 && Health <= 0;


        // 새 모형에 이전 상태가 남지 않도록 전체 교체
        public static MonsterState Create(GameDatabase data, int id)
        {
            if (id == 0) return default;

            // 등급과 지역 및 개별 지정값 반영
            var stats = StatCalculator.Monster(data, id);
            return new MonsterState
            {
                MonsterId = id, MaxHealth = stats.MaxHealth, Health = stats.MaxHealth,
                Attack = stats.Attack, Defense = stats.Defense
            };
        }


        // GDD-006 공격 판정에서 중복을 제거한 단일 타격에 피해와 부여 확률 적용
        public float ReceiveHit(GameDatabase data, ref FighterState attacker, Element element,
            float coefficientPercent, float chargePercent, float statusChancePercent)
        {
            // 사망 이후에는 공격도 게이지 충전도 허용하지 않음
            if (Defeated || attacker.Down) return 0;

            // 타격 직전의 공포와 출혈만 피해 및 치명타 확률에 반영
            float damage = attacker.ResolveHit(coefficientPercent, Defense, chargePercent,
                Fear > 0 ? data.ElementStatusTable[Element.독기].DamageTakenPercent : 0,
                Bleed > 0 ? data.ElementStatusTable[Element.검기].CriticalChancePoints : 0);
            if (MonsterId == 0) return damage;

            // 생존한 대상에게만 상태 부여
            Health = Math.Max(0, Health - damage);
            if (!Defeated && attacker.Roll(statusChancePercent))
                ApplyStatus(data, element);

            return damage;
        }


        // GDD-006 동일 상태는 갱신하고 다른 상태의 남은 시간 유지
        public void ApplyStatus(GameDatabase data, Element element)
        {
            if (MonsterId == 0 || Defeated) return;

            // 현재 모형 등급
            var rank = data.MonsterTable[MonsterId].Rank;

            // 속성별 기본 지속시간
            float seconds = data.ElementStatusTable[element].DurationSeconds;

            // 빙결과 기절은 보스 제압으로 전환
            if (element is Element.냉기 or Element.전기)
            {
                if (rank == Rank.지역보스)
                {
                    if (SuppressedSeconds > 0) return;

                    Suppression = Math.Min(100, Suppression + (element == Element.냉기 ? 15 : 20));
                    if (Suppression >= 100) SuppressedSeconds = 3;
                    return;
                }

                // 저항은 부여 확률과 별개인 제어 지속시간 보정
                seconds *= rank == Rank.정예 ? 0.7f : rank == Rank.상급 ? 0.4f : 1f;
            }

            // 혼란의 강도와 시간 보정 분배는 미정이므로 기본 시간만 기록
            switch (element)
            {
                case Element.검기: Bleed = seconds; break;
                case Element.화염: Burn = seconds; break;
                case Element.독기: Fear = seconds; break;
                case Element.바람: Confusion = seconds; break;
                case Element.냉기: Freeze = seconds; break;
                case Element.전기: Stun = seconds; break;
            }
        }


        // 시뮬레이션 틱에서만 상태 시간 진행
        public void Advance(float seconds)
        {
            if (MonsterId == 0 || seconds <= 0) return;

            // 개별 상태 만료
            Bleed = Math.Max(0, Bleed - seconds);
            Burn = Math.Max(0, Burn - seconds);
            Fear = Math.Max(0, Fear - seconds);
            Confusion = Math.Max(0, Confusion - seconds);
            Freeze = Math.Max(0, Freeze - seconds);
            Stun = Math.Max(0, Stun - seconds);

            // 제압이 끝나는 틱에서만 누적량 소거
            if (SuppressedSeconds <= 0) return;
            SuppressedSeconds = Math.Max(0, SuppressedSeconds - seconds);
            if (SuppressedSeconds == 0) Suppression = 0;
        }
    }
}
