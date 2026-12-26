using System;
using Baekgyurok.Data;

namespace Baekgyurok.Combat
{
    // GDD-012 각 수련의 독립 레벨, 0은 미수련
    public struct TrainingLevels
    {
        public int MartialArts { get; set; }
        public int Vitality { get; set; }
        public int Protection { get; set; }
        public int Agility { get; set; }
        public int Spirit { get; set; }
        public int Focus { get; set; }
    }

    // 현재 적용 중인 보정만 전달하며 피해 증가와 공격력을 분리
    public struct StatBonuses
    {
        // GDD-012 합산 대상
        public float WeaponAttackPercent { get; set; }
        public float YogiAttackPercent { get; set; }
        public float InscriptionAttackPercent { get; set; }
        public float BuffAttackPercent { get; set; }

        // 중첩 정책이 필요한 효과는 외부에서 확정한 순증가량
        public float HealthPercent { get; set; }
        public float Defense { get; set; }
        public float AttackSpeedPercent { get; set; }
        public float MoveSpeedPercent { get; set; }
        public float CriticalChancePoints { get; set; }
        public float CriticalDamagePoints { get; set; }
        public float CooldownReductionPoints { get; set; }
    }

    /// <summary>
    /// GameDatabase.cs의 공용 원본에서 수련과 현재 보정을 적용한 개인별 능력치 계산
    /// DamageCalculator.cs에 최종 공격력과 방어력 및 치명타 피해 제공
    /// </summary>
    public static class StatCalculator
    {
        // GDD-012 영구 수련과 현재 빌드

        // 레벨별 누적값을 각 항목에서 한 번씩만 적용
        public static PlayerStat Player(GameDatabase data, TrainingLevels levels = default, StatBonuses bonuses = default)
        {
            // 강림과 이현의 공용 원본
            var basis = data.PlayerStatTable[1];

            // 영구 수련으로 보정된 기본 공격력
            float trainedAttack = Scale(basis.Attack, Training(data, levels.MartialArts)?.AttackPercent ?? 0);

            // 장비와 버프의 공격력 증가율만 합산
            float attackBonus = bonuses.WeaponAttackPercent + bonuses.YogiAttackPercent
                + bonuses.InscriptionAttackPercent + bonuses.BuffAttackPercent;

            // 체력과 경공의 누적 효과
            float trainedHealth = Scale(basis.MaxHealth, Training(data, levels.Vitality)?.HealthPercent ?? 0);

            // 공격과 이동에 동일한 경공 보정 적용
            float speed = Training(data, levels.Agility)?.SpeedPercent ?? 0;

            // GDD-007·010 최종 쿨감 및 치명타 확률 상한 적용
            return new PlayerStat(
                basis.Id,
                Scale(trainedHealth, bonuses.HealthPercent),
                Scale(trainedAttack, attackBonus),
                Math.Max(0, basis.Defense + (Training(data, levels.Protection)?.Defense ?? 0) + bonuses.Defense),
                Scale(Scale(basis.AttackSpeedPercent, speed), bonuses.AttackSpeedPercent),
                Scale(Scale(basis.MoveSpeedPercent, speed), bonuses.MoveSpeedPercent),
                Chance(basis.CriticalChancePercent + (Training(data, levels.Focus)?.CriticalPoints ?? 0) + bonuses.CriticalChancePoints),
                basis.CriticalDamagePercent + bonuses.CriticalDamagePoints,
                CooldownReduction(basis.CooldownReductionPercent + (Training(data, levels.Spirit)?.CooldownPoints ?? 0)
                    + bonuses.CooldownReductionPoints));
        }


        // 미수련과 잘못된 레벨 구분
        private static TrainingBonus Training(GameDatabase data, int level)
        {
            if (level == 0)
                return null;

            return data.TrainingBonusTable.TryGet(level, out var result)
                ? result : throw new ArgumentOutOfRangeException(nameof(level), level, "수련 레벨 오류");
        }


        // GDD-006 요괴 등급 및 지역별 난이도

        // 개별 지정값을 우선하고 체력과 공격력에만 지역 배율 적용
        public static (float MaxHealth, float Attack, float Defense) Monster(GameDatabase data, int monsterId)
        {
            // 개별 요괴 정의
            var monster = data.MonsterTable[monsterId];

            // 개별 보정이 없을 때의 등급 기준
            var basis = data.MonsterGradeTable[monster.Rank];

            // 방어력의 지역 배율은 미정이므로 기준 방어력 반환
            var region = data.RegionScaleTable[monster.Region];
            return (
                (monster.HealthOverride.Value ?? basis.MaxHealth) * region.HealthPercent / 100f,
                (monster.AttackOverride.Value ?? basis.Attack) * region.AttackPercent / 100f,
                monster.DefenseOverride.Value ?? basis.Defense);
        }


        // GDD-007·010 상한과 백분율 변환

        // 치명타와 상태이상 부여 확률의 공통 범위
        public static float Chance(float percent) => Math.Clamp(percent, 0f, 100f);


        // 재사용 대기시간 감소율 상한
        public static float CooldownReduction(float percent) => Math.Clamp(percent, 0f, 60f);


        // 스킬과 요술의 재사용 대기시간을 초 단위로 계산
        public static float CooldownSeconds(float baseSeconds, float reductionPercent) =>
            baseSeconds * (100f - CooldownReduction(reductionPercent)) / 100f;


        // 기준값에 백분율 증감 적용
        private static float Scale(float basis, float percent) => basis * (100f + percent) / 100f;
    }
}
