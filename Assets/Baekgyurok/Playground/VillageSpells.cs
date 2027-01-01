using UnityEngine;
using Baekgyurok.Data;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        internal readonly WeaponContact[] spellContacts=new WeaponContact[2];

        // Capture the same swept interval used by the weapon, even on a miss.
        void Contact(int i,float start,float end,int facing,float back,float reach,bool spear)
        {
            float a=start-facing*back,b=end+facing*reach;
            spellContacts[i]=new WeaponContact{valid=true,left=Min(a,b),right=Max(a,b),
                element=Database.WeaponTable[StarterIds[spear?2:0]].Element};
        }
    }

    public sealed partial class TrainingPlayground
    {
        void TickSpells(float dt)
        {
            TickCast(ref fight.firstSpell,dt);
            TickCast(ref fight.secondSpell,dt);
        }

        void TickCast(ref SpellCast cast,float dt)
        {
            if(cast.serial==0)return;
            if(cast.ended){cast.age+=dt;return;}
            var rule=SpellSystem.Rule(cast.id);
            int partner=1-cast.owner;
            if(SpellSystem.TryReact(ref cast,partner,training.spellContacts[partner]))
            {
                float bonus=training.Database.CombatRuleTable[1].ResonanceChargePercent;
                for(int i=0;i<2;i++)
                {
                    ref var fighter=ref state[i].combat.fighter;
                    fighter.Gauge=Min(100,fighter.Gauge+bonus);
                    training.combat[i].fighter=fighter;
                }
            }
            var reaction=SpellSystem.Reaction(cast.reaction);
            bool joint=cast.reaction!=ResonanceId.None;
            if(reaction.rays>0)
            {
                // Each piercing blade intersects the boss at most once. Only two
                // electric hits per cast can add suppression (20 each).
                var target=new Vector2(fight.x-cast.x,0);
                int hits=0;
                for(int j=0;j<reaction.rays;j++)
                {
                    Vector2 ray=SpellSystem.Ray(j,reaction.rays);
                    float along=Clamp(Vector2.Dot(target,ray),0,SpellSystem.RayLength);
                    if((target-ray*along).sqrMagnitude>.75f*.75f)continue;
                    MagicHit(ref cast,reaction.element,reaction.power,HitWeight.Resonance,hits++<2?100:0);
                }
                cast.pulses=hits;
                cast.ended=true;
                return;
            }
            int pulses=SpellSystem.Advance(ref cast,dt,Limit);
            float range=rule.radius*(joint?reaction.radiusScale:1);
            bool inside=Abs(fight.x-cast.x)<=range;
            for(int pulse=0;inside && pulse<pulses;pulse++)
                MagicHit(ref cast,joint?reaction.element:rule.element,
                    joint?reaction.power:rule.power,HitWeight.Pulse,
                    joint?25:training.Database.CombatRuleTable[1].SpellStatusPercent);
            if(!cast.ended)return;
            if(inside && reaction.finish>0)
                MagicHit(ref cast,reaction.element,reaction.finish,HitWeight.Resonance,100);
        }

        void MagicHit(ref SpellCast cast,Element element,float power,HitWeight weight,float status)
        {
            int i=cast.owner;
            ref var fighter=ref state[i].combat.fighter;
            bool joint=cast.reaction!=ResonanceId.None;
            float attack=fighter.Attack;
            if(joint)fighter.Attack=(attack+state[1-i].combat.fighter.Attack)*.5f;
            float charge=joint || cast.charged?0:training.Database.CombatRuleTable[1].SpellChargePercent;
            float damage=training.Models[0].ReceiveHit(training.Database,ref fighter,element,power,charge,status);
            fighter.Attack=attack;
            training.combat[i].fighter=fighter;
            if(damage<=0)return;
            cast.charged=true;
            BossImpact(ref fight.magic,weight,cast.direction,element,1.2f);
        }
    }
}