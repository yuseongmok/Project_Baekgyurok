using System;
using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEditor;
using UnityEngine;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// GameDatabase.cs에 저장된 GDD 초기값으로 StatCalculator.cs와 DamageCalculator.cs의 계산 예시 검증
    /// 밸런스 변경 후에도 일반 CSV 가져오기와 독립적으로 실행
    /// </summary>
    public static class CombatCalculationChecks
    {
        // 저장된 원본으로 GDD 초기값 회귀 검사 실행
        [MenuItem("Baekgyurok/Data/Check GDD Calculation Examples")]
        public static void Run()
        {
            // 가져오기 누락과 계산식 오류 구분
            CombatImporter.Verify();

            // 기존 에셋을 읽기 전용으로 사용
            var data = CombatAssets.Load().Database;
            CheckTraining(data);
            CheckDamage(data);
            Debug.Log("GDD 계산 검증 통과 | 수련, 상한, 지역, 평타, 기술, 방어, 공명");
        }


        // GDD-012 누적 수련과 GDD-007·010 최종 상한
        private static void CheckTraining(GameDatabase data)
        {
            for (int level = 0; level <= 3; level++)
            {
                // 모든 단계가 동일 레벨일 때의 최종 누적 수치
                var stats = StatCalculator.Player(data, new TrainingLevels
                {
                    MartialArts = level, Vitality = level, Protection = level,
                    Agility = level, Spirit = level, Focus = level
                });
                Equal("무예", stats.Attack, 10 + level * 0.3f);
                Equal("체력", stats.MaxHealth, 100 + level * 5);
                Equal("호신", stats.Defense, level * 3);
                Equal("경공 공격", stats.AttackSpeedPercent, 100 + level * 3);
                Equal("경공 이동", stats.MoveSpeedPercent, 100 + level * 3);
                Equal("영력", stats.CooldownReductionPercent, level * 2);
                Equal("집중", stats.CriticalChancePercent, 5 + level * 2);
                Equal("치명타 피해 유지", stats.CriticalDamagePercent, 150);
            }

            // 무예만 최대 강화한 뒤 개조와 요기 증가율 합산
            var boosted = StatCalculator.Player(data, new TrainingLevels { MartialArts = 3 }, new StatBonuses
            {
                WeaponAttackPercent = 30, YogiAttackPercent = 40,
                CriticalChancePoints = 110, CooldownReductionPoints = 65
            });
            Equal("수련 후 합산", boosted.Attack, 18.53f);
            Equal("수련 독립", boosted.MaxHealth, 100);
            Equal("치확 상한", boosted.CriticalChancePercent, 100);
            Equal("쿨감 상한", boosted.CooldownReductionPercent, 60);
            Equal("발도참 쿨감", StatCalculator.CooldownSeconds(data.SkillTable[2001].CooldownSeconds.Value.Value,
                boosted.CooldownReductionPercent), 2.4f);
            Equal("상태 부여 상한", StatCalculator.Chance(101), 100);
            Equal("기본값 보존", StatCalculator.Player(data).Attack, 10);
        }


        // GDD-006·007·009 타격 단위, 방어, 공명 및 지역 예시
        private static void CheckDamage(GameDatabase data)
        {
            // 제5지역 보스의 소수 공격력 유지
            var boss = StatCalculator.Monster(data, 4017);
            Equal("5지역 체력", boss.MaxHealth, 12900);
            Equal("5지역 공격력", boss.Attack, 52.5f);
            Equal("사자탈 방어", StatCalculator.Monster(data, 4013).Defense, 20);

            // GDD 예시의 표기 반올림과 계산값 구분
            var player = StatCalculator.Player(data);
            Equal("치명타", DamageCalculator.PlayerHit(player, 300, 10, true, 20), 540f / 11f);
            Equal("비치명타", DamageCalculator.PlayerHit(player, 300, 10, false, 20), 360f / 11f);
            Equal("방어 하한", DamageCalculator.DefenseMultiplier(-10), 1);
            Equal("방어 400", DamageCalculator.DefenseMultiplier(400), 0.2f);
            Equal("공명", DamageCalculator.ResonanceBeforeDefense(30, 20, 500, 20), 150);

            // 현재 등급 배율은 평타에만 적용
            Equal("환도 마지막 평타", DamageCalculator.BasicCoefficientPercent(data, 1001, Grade.국보, 2).Value, 195);
            Equal("발도참", DamageCalculator.SkillCoefficientPercent(data, 2001, Grade.국보, EffectKind.피해율).Value, 400);
            Equal("천섬 한 타", DamageCalculator.SkillCoefficientPercent(data, 3001, Grade.보물, EffectKind.피해율).Value, 160);

            // 잠금과 미정 상태를 0 피해로 바꾸지 않음
            if (DamageCalculator.BasicCoefficientPercent(data, 1001, Grade.희귀, 0, true).HasValue ||
                DamageCalculator.SkillCoefficientPercent(data, 3001, Grade.명품, EffectKind.피해율).HasValue ||
                DamageCalculator.SkillCoefficientPercent(data, 2009, Grade.국보, EffectKind.장판초당피해율).HasValue)
                throw new InvalidOperationException("잠금 또는 미정 계수 처리 오류");
        }


        // 단정밀도 연산 오차만 허용
        private static void Equal(string label, float actual, float expected)
        {
            if (!(Math.Abs(actual - expected) < 0.0001f))
                throw new InvalidOperationException($"{label} 예상 {expected}, 실제 {actual}");
        }
    }
}
