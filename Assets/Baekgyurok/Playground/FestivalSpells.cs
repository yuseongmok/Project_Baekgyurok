using Baekgyurok.Combat;
using Baekgyurok.Data;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// FestivalBattle.cs에서 SpellSystem.cs의 시전 및 공명 상태를 한 틱에 한 번만 진행
    /// </summary>
    public sealed partial class FestivalBattle
    {
        // 출격 내 공용 충전 규칙
        private GameDatabase database;


        // GDD-009 동료 검기 접촉은 적의 유무와 무관하게 시전당 한 번만 처리
        private void TickSpell(ref FestivalMotion caster, ref FestivalMotion partner, float dt)
        {
            ref var cast = ref caster.spell;
            if (cast.serial == 0) return;
            if (cast.ended)
            {
                cast.age += dt;
                return;
            }

            // 공명 성공 충전은 대상 수와 무관하게 두 사람에게 적용
            int other = 1 - cast.owner;
            if (!database) database = CombatAssets.Load().Database;
            var rules = database.CombatRuleTable[1];
            if (cast.reaction == ResonanceId.None && SpellSystem.TryReact(ref cast, other, fighters[other].SpellContact(cast)))
            {
                caster.combat.fighter.Gauge = Mathf.Min(100, caster.combat.fighter.Gauge + rules.ResonanceChargePercent);
                partner.combat.fighter.Gauge = Mathf.Min(100, partner.combat.fighter.Gauge + rules.ResonanceChargePercent);
            }

            // 뇌검산개는 즉시, 검기 회오리는 마지막 지속 타격 뒤에만 방출
            var rule = SpellSystem.Rule(cast.id);
            var reaction = SpellSystem.Reaction(cast.reaction);
            bool joint = cast.reaction != ResonanceId.None;
            int count = SpellSystem.Advance(ref cast, dt, FestivalMotion.Limit);
            float radius = rule.radius * (joint ? reaction.radiusScale : 1);
            ref var fighter = ref caster.combat.fighter;
            float original = fighter.Attack;
            if (joint) fighter.Attack = (original + partner.combat.fighter.Attack) * .5f;

            foreach (var enemy in Current.enemies)
            {
                if (!enemy.gameObject.activeSelf || enemy.Defeated) continue;
                float dx = enemy.MarketX - cast.x;
                if (Mathf.Abs(dx) <= radius)
                {
                    if (cast.id == SpellId.Vortex && !cast.ended) enemy.Gather(cast.x, dt);
                    for (int i = 0; i < count; i++)
                        enemy.SpellHit(ref cast, ref fighter, joint ? reaction.element : rule.element,
                            joint ? reaction.power : rule.power, joint ? 25 : rules.SpellStatusPercent);
                }

                // 독립된 각 검기는 대상별 한 번, 전기 제압은 한 대상에 두 번까지만 적용
                if (!cast.ended || reaction.rays == 0) continue;
                int hits = 0;
                var offset = new Vector2(dx, 0);
                for (int ray = 0; ray < reaction.rays; ray++)
                {
                    var direction = SpellSystem.Ray(ray, reaction.rays);
                    float along = Mathf.Clamp(Vector2.Dot(offset, direction), 0, SpellSystem.RayLength);
                    if ((offset - direction * along).sqrMagnitude > .75f * .75f) continue;
                    float power = reaction.finish > 0 ? reaction.finish : reaction.power;
                    enemy.SpellHit(ref cast, ref fighter, reaction.element, power, hits++ < 2 ? 100 : 0);
                }
            }
            fighter.Attack = original;
        }
    }


    /// <summary>
    /// YokaiActor.cs의 실제 체력에 요술과 공명을 적용하고 Sajatal.cs의 협동 판정에 피해 전달
    /// </summary>
    public sealed partial class YokaiActor
    {
        // GDD-009 일반 및 정예에만 회오리의 집결 효과 적용
        internal void Gather(float center, float dt)
        {
            if (rank is Rank.일반 or Rank.정예) x = Mathf.MoveTowards(x, center, 3 * dt);
        }


        // GDD-006 시전당 첫 일반 요술 명중만 충전, 파생 검기는 재공명하지 않음
        internal void SpellHit(ref SpellCast cast, ref FighterState caster, Element element, float power, float status)
        {
            if (Defeated || lion.act == LionAct.Change) return;
            bool joint = cast.reaction != ResonanceId.None;
            var rules = data.CombatRuleTable[1];
            float before = combat.Health;
            float charge = joint || cast.charged ? 0 : rules.SpellChargePercent;
            if (combat.ReceiveHit(data, ref caster, element, power, charge, status) <= 0) return;
            cast.charged = true;
            if (MonsterId == SajatalState.Id) LionDamage(before, joint, cast.owner);
            threat[cast.owner] += (before - combat.Health) / combat.MaxHealth;
            hurt.Record(now, new Vector2(x, origin.y + 1), cast.direction, element,
                Defeated ? HitWeight.Finish : joint ? HitWeight.Resonance : HitWeight.Pulse);
            if (Defeated) Die();
            else if (!joint && rank is Rank.일반 or Rank.정예) engaged = true;
        }
    }
}
