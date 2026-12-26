using System;
using System.Collections.Generic;
using System.Linq;
using Baekgyurok.Data;

namespace Baekgyurok.Editor
{
    /// <summary>
    /// CombatImporter.cs에서 저장 전에 GameDatabase.cs의 참조와 성장 단계 검증
    /// </summary>
    internal static class CombatValidator
    {
        // GDD-006 공통 데이터 및 GDD-013 요괴 연결 검사
        internal static void Validate(GameDatabase data)
        {
            // 강림과 이현은 하나의 초기값 공유
            Require(data.PlayerStatTable.Count == 1 && data.PlayerStatTable.TryGet(1, out var player)
                && player.CooldownReductionPercent <= 60, "PlayerStat 공용 ID 1 또는 쿨감 상한 오류");
            Require(data.CombatRuleTable.Count == 1 && data.CombatRuleTable.TryGet(1, out var rule)
                && rule.UltimateCostPercent == 100, "CombatRule 공용 ID 1 또는 궁극기 전량 소모 오류");

            // GDD-012 수련별 세 단계 누적값 필수
            Require(data.TrainingBonusTable.Count == 3 && data.TrainingBonusTable.All(x => x.Key >= 1 && x.Key <= 3),
                "TrainingBonus 수련 1~3단계 필요");

            // 등급별 무기와 스킬 구성
            ValidateWeapons(data);

            // 등급과 지역 기준값 누락 차단
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
                Require(data.MonsterGradeTable.TryGet(rank, out _), $"MonsterGrade {rank} 누락");

            foreach (var monster in data.MonsterTable)
            {
                Require(data.RegionScaleTable.TryGet(monster.Region, out _), $"Monster {monster.Id} 지역 누락");
                Require(monster.HealthOverride.Value != 0 && !(monster.PhaseThresholdPercent.Value > 100),
                    $"Monster {monster.Id} 체력 또는 전환점 오류");
                Require(data.MonsterAttackTable.Any(x => x.MonsterId == monster.Id), $"Monster {monster.Id} 패턴 누락");
            }

            // 주인이 없는 공격 및 개조 차단
            foreach (var attack in data.MonsterAttackTable)
                Require(data.MonsterTable.TryGet(attack.MonsterId, out _), $"MonsterAttack {attack.Id} 요괴 누락");

            foreach (var mod in data.UniqueModTable)
                Require(data.WeaponTable.TryGet(mod.WeaponId, out _), $"UniqueMod {mod.Id} 무기 누락");
        }


        // GDD-007 최초 등급별 계열과 속성 배치 및 고유 기술 연결
        private static void ValidateWeapons(GameDatabase data)
        {
            // 각 기술의 소유 무기와 해금 등급
            var unlocks = new Dictionary<int, Grade>();
            foreach (Grade grade in Enum.GetValues(typeof(Grade)))
            {
                // GDD-008 보물부터 궁극기 해금
                Require(data.WeaponGradeTable.TryGet(grade, out var row) && row.UltimateUnlocked == (grade >= Grade.보물),
                    $"WeaponGrade {grade} 궁극기 해금 오류");

                // 등급마다 각 계열 및 속성 한 개씩
                foreach (Family family in Enum.GetValues(typeof(Family)))
                    Require(data.WeaponAttackTable.TryGet(family, out _) &&
                        data.WeaponTable.Count(x => x.InitialGrade == grade && x.Family == family) == 1,
                        $"Weapon {grade} {family} 계열 배치 또는 평타 오류");

                foreach (Element element in Enum.GetValues(typeof(Element)))
                    Require(data.ElementStatusTable.TryGet(element, out _) &&
                        data.WeaponTable.Count(x => x.InitialGrade == grade && x.Element == element) == 1,
                        $"Weapon {grade} {element} 속성 배치 또는 상태이상 오류");
            }

            // 무기별 고유 개조와 기술 연결
            foreach (var weapon in data.WeaponTable)
            {
                Require(data.UniqueModTable.Count(x => x.WeaponId == weapon.Id) == 3, $"Weapon {weapon.Id} 고유 개조 수 오류");
                Link(data, unlocks, weapon, weapon.SkillId, Slot.S);
                Link(data, unlocks, weapon, weapon.UltimateId, Slot.F);
                Link(data, unlocks, weapon, weapon.PassiveId, Slot.P);
            }

            // 고립된 기술과 잠금 중인 등급의 수치 차단
            Require(unlocks.Count == data.SkillTable.Count, "Skill 참조되지 않은 기술 존재");
            foreach (var effect in data.SkillEffectTable)
            {
                Require(unlocks.TryGetValue(effect.SkillId, out var first) && effect.Grade >= first,
                    $"SkillEffect {effect.Key} 기술 누락 또는 잠긴 등급");
                ValidateEffect(effect);
            }
        }


        // 기술의 슬롯, 최초 사용 가능 등급 및 모든 성장 단계 확인
        private static void Link(GameDatabase data, Dictionary<int, Grade> unlocks, Weapon weapon, int id, Slot slot)
        {
            // 국보 시작 무기는 국보 효과만 사용
            Grade first = slot == Slot.F && weapon.InitialGrade < Grade.보물 ? Grade.보물 : weapon.InitialGrade;
            Require(data.SkillTable.TryGet(id, out var skill) && skill.Slot == slot && unlocks.TryAdd(id, first),
                $"Weapon {weapon.Id} {slot} 기술 참조 오류 {id}");
            Require(slot == Slot.S ? skill.CooldownSeconds.Value > 0 : !skill.CooldownSeconds.HasValue,
                $"Skill {id} 쿨타임 오류");

            // 부가 효과만 남고 주 피해가 사라진 등급 검출
            for (Grade grade = first; grade <= Grade.국보; grade++)
                Require(data.SkillEffectTable.Any(x => x.SkillId == id && x.Grade == grade &&
                    (slot == Slot.P || x.Kind == EffectKind.피해율 || x.Kind == EffectKind.초당피해율)),
                    $"SkillEffect {id} {grade} 기본 효과 누락");
        }


        // 수치 없는 특수 동작과 미정 장판을 일반 수치 효과에서 구분
        private static void ValidateEffect(SkillEffect effect)
        {
            // 발생 여부만 지정된 추가 동작
            bool flag = effect.Kind is EffectKind.추가검기 or EffectKind.화상가능 or EffectKind.사거리증가와밀어내기
                or EffectKind.파갑적용 or EffectKind.확정치명 or EffectKind.동료보호막 or EffectKind.스킬로발동
                or EffectKind.혼란확정 or EffectKind.화상확정 or EffectKind.상태이상제거 or EffectKind.출혈확정;

            // 미정인 장판 피해는 지속시간만 기록 가능
            if (effect.Kind != EffectKind.장판초당피해율)
                Require(effect.Value.HasValue != flag, $"SkillEffect {effect.Key} 효과 수치 오류");

            if (effect.Kind is EffectKind.초당피해율 or EffectKind.장판초당피해율)
                Require(effect.DurationSeconds.Value > 0, $"SkillEffect {effect.Key} 지속시간 누락");

            if (effect.Kind is EffectKind.최대중첩 or EffectKind.발동타수)
                Require(effect.Value.Value > 0 && effect.Value.Value % 1 == 0, $"SkillEffect {effect.Key} 정수 필요");

            Require(effect.IntervalSeconds.Value != 0, $"SkillEffect {effect.Key} 간격 오류");
        }


        // 첫 오류에서 저장 경로 진입 차단
        private static void Require(bool valid, string message)
        {
            if (!valid)
                throw new FormatException(message);
        }
    }
}
