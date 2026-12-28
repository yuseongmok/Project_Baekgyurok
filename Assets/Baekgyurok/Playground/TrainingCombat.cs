using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// HwandoTraining.cs의 물리 슬롯을 콘텐츠 ID에 연결
    /// TrainingPlayground.cs의 틱별 상태에 확정된 훈련 피해와 게이지 기록
    /// </summary>
    public sealed partial class HwandoTraining
    {
        // 무기와 모형의 정의

        // 각 무기에 두 개씩 존재하는 훈련용 인스턴스의 정의 ID
        private static readonly int[] StarterIds = { 1001, 1005, 1009, 1013, 1017, 1021 };

        // 전투 정의는 씬 초기화 시 한 번 로드
        internal readonly GameDatabase Database = CombatAssets.Load().Database;

        // 게스트는 이동과 연출만 예측하고 실제 피해는 호스트가 확정
        internal bool Predicting;

        // 등급별 대표 모형으로만 사용하며 전리품이나 보스 AI를 생성하지 않음
        private static readonly int[] ModelIds = { 0, 4001, 4009, 4012, 4013 };

        // 모형 좌우의 독립 체력과 상태 시간
        internal readonly MonsterState[] Models = new MonsterState[2];


        // 호스트가 훈련을 다시 시작할 때 선택한 모형 복원
        internal MonsterState ResetModel(bool next)
        {
            // 기본 허수아비 다음부터 일반, 정예, 상급, 보스 순서
            int index = System.Array.IndexOf(ModelIds, Models[0].MonsterId);
            if (next) index = (index + 1) % ModelIds.Length;

            return Models[0] = Models[1] = MonsterState.Create(Database, ModelIds[index]);
        }


        // 장비 인스턴스와 희귀 시작 무기 정의를 동시에 복원
        internal void Equip(ref Combat state, int slot)
        {
            // 슬롯은 1부터 시작하며 0은 비무장
            state.weapon = slot;
            if (slot == 0)
            {
                state.fighter.Unequip();
                return;
            }

            // 같은 무기를 고른 두 사자도 별개의 인스턴스 유지
            var weapon = Database.WeaponTable[StarterIds[(slot - 1) / 2]];
            state.fighter.Equip(Database, slot, weapon.Id, weapon.InitialGrade);
        }


        // 시전 시점의 개인 및 무기 쿨타임 감소 적용
        private float SkillCooldown(int actor)
        {
            // 장착한 무기의 고유 기술 조회
            ref var fighter = ref combat[actor].fighter;

            // GDD-007 S의 기본 쿨타임은 가져오기에서 필수 검사
            var skill = Database.SkillTable[Database.WeaponTable[fighter.WeaponId].SkillId];
            return StatCalculator.CooldownSeconds(skill.CooldownSeconds.Value.Value, fighter.CooldownReductionPercent);
        }


        // 투사체의 발사 계열을 사용하여 장비 교체 뒤에도 원래 무기 계수 적용
        private float PracticeHit(int actor, int target, Family family, bool skill, int step = 0, bool airborne = false)
        {
            return PracticeHit(actor, ref Models[target], family, skill, step, airborne);
        }


        // 훈련용 모형과 MonsterStrike.cs의 움직이는 요괴가 함께 사용하는 피해 확정
        private float PracticeHit(int actor, ref MonsterState target, Family family, bool skill, int step, bool airborne)
        {
            // 게스트의 임시 접촉은 네트워크 상태에 합산하지 않음
            if (Predicting || target.Defeated) return 0;

            // 연무장은 계열별 최초 희귀 무기만 제공
            var weapon = Database.WeaponTable[StarterIds[(int)family - 1]];

            // 미정 공중 계수를 지상 계수로 대체하지 않음
            float? coefficient = skill
                ? DamageCalculator.SkillCoefficientPercent(Database, weapon.SkillId, weapon.InitialGrade, EffectKind.피해율)
                : DamageCalculator.BasicCoefficientPercent(Database, weapon.Id, weapon.InitialGrade, airborne ? 0 : step, airborne);
            if (!coefficient.HasValue) return 0;

            // 명중 유형에 따른 충전량 및 상태 부여 확률
            var rules = Database.CombatRuleTable[1];
            return target.ReceiveHit(Database, ref combat[actor].fighter, weapon.Element, coefficient.Value,
                skill ? rules.SkillChargePercent : rules.BasicChargePercent,
                skill ? rules.SkillStatusPercent : rules.BasicStatusPercent);
        }
    }
}
