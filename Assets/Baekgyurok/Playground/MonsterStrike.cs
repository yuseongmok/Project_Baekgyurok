using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// 움직이는 요괴에 대한 환도 평타와 발도의 명중 판정
    ///
    /// 연관 스크립트
    /// - VillageGangrim.cs에서 이번 프레임의 이동 전후 상태와 요괴 위치를 전달받음
    /// - TrainingCombat.cs의 피해 계산을 호출하여 MonsterState.cs의 체력 변경
    /// - HwandoTraining.cs와 HwandoDrawCut.cs의 타격 구간과 거리를 동일하게 사용
    /// </summary>
    public sealed partial class HwandoTraining
    {
        // 발밑에서 이 높이를 넘게 떠 있으면 칼이 닿지 않는 요괴 키 (유닛)
        private const float MonsterHeight = 1.6f;


        // 야시장 폭죽과 요괴에 같은 환도 타격 구간과 발도 이동 경로 적용
        internal bool BladeTouches(int i, TrainingPlayground.Motion before, TrainingPlayground.Motion now, float targetX,
            float radius = 0)
        {
            // 바닥의 대상과 높이 비교
            ref var c = ref combat[i];
            if (!c.hwando || c.move < 0 || now.y > MonsterHeight) return false;

            // 바라보는 방향을 기준으로 한 거리
            float ahead = (targetX - now.x) * now.facing;
            bool skill = Drawing(i);
            if (skill)
            {
                // 발도는 이번 프레임에 지나간 경로 전체를 판정
                float from = before.combat.move == DrawMove ? before.combat.clock : 0;
                if (c.clock < drawEnds[2] || from >= drawEnds[5] ||
                    (targetX - before.x) * now.facing < -.25f - radius || ahead > 1.85f + radius) return false;
            }
            else
            {
                // 2타만 한 프레임 먼저 닿는 기존 타격 구간
                int key = c.frame - c.move * 8;
                if (key < (c.move == 1 ? 3 : 4) || key > 4 || ahead < -.3f - radius || ahead > 2.25f + radius) return false;
            }

            return true;
        }


        // 휘두름마다 요괴 한 마리에 한 번만 피해를 주고 실제로 피해가 들어간 경우에만 참 반환
        internal bool StrikeMonster(int i, int slot, TrainingPlayground.Motion before, TrainingPlayground.Motion now,
            float targetX, ref MonsterState target, out HitWeight weight)
        {
            weight = HitWeight.None;
            // 현재 휘두름과 이미 맞은 대상 확인
            ref var c = ref combat[i];
            int bit = 1 << slot;
            if (target.Defeated || (c.hits & bit) != 0 || !BladeTouches(i, before, now, targetX)) return false;

            // 계수가 미정인 공중 공격은 피해가 없으므로 반응도 생략
            bool skill = Drawing(i);
            c.hits |= bit;
            float damage = PracticeHit(i, ref target, Family.도검, skill, c.move, c.move == 3);
            if (damage <= 0) return false;

            // GDD-006 히트스톱 초기값, 일반 0.03 / 강력 0.06 / 치명타 0.08초
            bool critical = c.fighter.LastCritical, heavy = skill || c.move == 2;
            c.stop = critical ? .08f : heavy ? .06f : .03f;
            weight = target.Defeated ? HitWeight.Finish : skill ? HitWeight.Skill : critical ? HitWeight.Critical :
                heavy ? HitWeight.Heavy : c.move == 1 ? HitWeight.Follow : HitWeight.Light;

            // GDD-006 일반과 정예 처치만 충전, 상급은 미정
            if (target.Defeated)
            {
                // 등급별 처치 보너스 (%)
                var rules = Database.CombatRuleTable[1];
                float gain = Database.MonsterTable[target.MonsterId].Rank switch
                {
                    Rank.일반 => rules.NormalKillChargePercent,
                    Rank.정예 => rules.EliteKillChargePercent,
                    _ => 0
                };
                c.fighter.Gauge = Mathf.Min(100, c.fighter.Gauge + gain);
            }
            return true;
        }


        // 피격 점멸과 전투불능 색을 무장한 몸에 적용
        internal void Tint(int i, Color color)
        {
            fighters[i].overlay.color = color;
        }
    }
}
