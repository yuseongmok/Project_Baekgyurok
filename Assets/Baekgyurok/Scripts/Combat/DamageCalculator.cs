using System;
using Baekgyurok.Data;

namespace Baekgyurok.Combat
{
    /// <summary>
    /// GameDatabase.cs의 무기별 계수와 StatCalculator.cs의 최종 능력치로 단일 타격 피해 계산
    /// 치명타 판정과 실제 체력 변경은 호출부에서 처리
    /// </summary>
    public static class DamageCalculator
    {
        // GDD-006 피해량 계산 및 방어 공식

        // 방어 감소 적용 후 음수 방어력으로 인한 피해 증폭 방지
        public static float DefenseMultiplier(float defense) => 100f / (100f + Math.Max(0f, defense));


        // 계수와 치명타 피해는 100이 기본 배율이며 피해 증가는 0이 기본값
        public static float Hit(float attack, float coefficientPercent, float defense,
            float damageIncreasePercent = 0f, float criticalMultiplierPercent = 100f)
        {
            // 피해 증가 합산 방식은 호출부에서 결정한 최종 증가율 사용
            float raw = attack * (coefficientPercent / 100f) * (1f + damageIncreasePercent / 100f);

            // 미정인 최소 피해와 반올림을 적용하지 않은 실수 결과
            return raw * (criticalMultiplierPercent / 100f) * DefenseMultiplier(defense);
        }


        // 치명타가 확정된 타격에만 플레이어의 치명타 피해 배율 반영
        public static float PlayerHit(PlayerStat attacker, float coefficientPercent, float defense,
            bool critical, float damageIncreasePercent = 0f) =>
            Hit(attacker.Attack, coefficientPercent, defense, damageIncreasePercent,
                critical ? attacker.CriticalDamagePercent : 100f);


        // GDD-007 타격별 기초 계수 조회

        // 지상은 0부터 시작하는 콤보 순서, 공중은 단일 계수 사용
        public static float? BasicCoefficientPercent(GameDatabase data, int weaponId, Grade grade,
            int hitIndex, bool airborne = false)
        {
            // 무기의 최초 등급 미만은 존재하지 않는 성장 형태
            var weapon = data.WeaponTable[weaponId];
            if (grade < weapon.InitialGrade)
                throw new ArgumentOutOfRangeException(nameof(grade));

            // 콤보 범위를 벗어난 타격은 중복 계산하지 않도록 차단
            var attack = data.WeaponAttackTable[weapon.Family];
            if (hitIndex < 0 || hitIndex >= (airborne ? 1 : attack.CoefficientsPercent.Length))
                throw new ArgumentOutOfRangeException(nameof(hitIndex));

            // 공중 계수가 미정이면 null 유지
            float? coefficient = airborne ? attack.AirCoefficientPercent.Value : attack.CoefficientsPercent[hitIndex];
            return coefficient * data.WeaponGradeTable[grade].BasicDamagePercent / 100f;
        }


        // S/F/P에서 선택한 피해 효과 한 타 또는 초당 계수만 조회
        public static float? SkillCoefficientPercent(GameDatabase data, int skillId, Grade grade, EffectKind kind)
        {
            // 피해 증가율, 발동 타수, 보호막 등을 공격 계수로 오인하는 호출 차단
            if (!(kind is EffectKind.피해율 or EffectKind.전이피해율 or EffectKind.최종피해율
                or EffectKind.지속피해율 or EffectKind.폭발피해율 or EffectKind.최대차지피해율
                or EffectKind.초당피해율 or EffectKind.장판초당피해율))
                throw new ArgumentOutOfRangeException(nameof(kind));

            // 잠긴 궁극기와 미정 장판은 계수 없음, 평타 등급 배율 제외
            return data.SkillEffectTable.TryGet((skillId, grade, kind), out var effect) ? effect.Value.Value : null;
        }


        // GDD-006·009 공명 기준 공격력 및 피해량

        // 공동 증강까지만 반영한 방어력 적용 전 공명 피해
        public static float ResonanceBeforeDefense(float gangrimAttack, float ihyeonAttack,
            float coefficientPercent, float sharedIncreasePercent = 0f)
        {
            // 두 사자의 최종 공격력 평균
            float average = (gangrimAttack + ihyeonAttack) / 2f;
            return average * (coefficientPercent / 100f) * (1f + sharedIncreasePercent / 100f);
        }
    }
}
