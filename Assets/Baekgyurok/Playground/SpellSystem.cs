using Fusion;
using UnityEngine;
using Baekgyurok.Data;
using Baekgyurok.Combat;

namespace Baekgyurok.Playground
{
    public enum SpellId { None, Vortex, Thunderstone }
    public enum ResonanceId { None, FireVortex, StormBlades, BladeVortex }

    // GDD-008/009. Distances in world units are playtest parameters.
    public readonly struct SpellRule
    {
        public readonly SpellId id;
        public readonly Element element;
        public readonly float cooldown, duration, radius, power, speed;
        public readonly int hits;
        public SpellRule(SpellId id,Element element,float cd,float seconds,float range,int hits,float power,float speed)
        {
            this.id=id; this.element=element; cooldown=cd; duration=seconds;
            radius=range; this.hits=hits; this.power=power; this.speed=speed;
        }
    }

    public readonly struct ReactionRule
    {
        public readonly SpellId source;
        public readonly Element trigger, element;
        public readonly ResonanceId id;
        public readonly float duration, radiusScale, power, finish;
        public readonly int hits, rays;
        public ReactionRule(SpellId source,Element trigger,ResonanceId id,Element element,
            float seconds,float scale,int hits,float power,float finish,int rays=0)
        {
            this.source=source; this.trigger=trigger; this.id=id; this.element=element;
            duration=seconds; radiusScale=scale; this.hits=hits; this.power=power;
            this.finish=finish; this.rays=rays;
        }
    }

    public struct WeaponContact
    {
        public float left,right;
        public Element element;
        public bool valid;
    }

    public struct SpellCast : INetworkStruct
    {
        public SpellId id;
        public ResonanceId reaction;
        public int serial,owner,direction,pulses;
        public float x,age,cooldown;
        public NetworkBool ended,charged;
    }

    public static class SpellSystem
    {
        static readonly SpellRule[] spells={
            new SpellRule(SpellId.Vortex,Element.바람,9,4,1.5f,8,50,.6f),
            new SpellRule(SpellId.Thunderstone,Element.전기,10,5,1.5f,5,80,0)
        };
        static readonly ReactionRule[] reactions={
            new ReactionRule(SpellId.Vortex,Element.화염,ResonanceId.FireVortex,Element.화염,5,1.3f,10,80,400),
            new ReactionRule(SpellId.Thunderstone,Element.검기,ResonanceId.StormBlades,Element.전기,0,1,0,180,0,6),
            new ReactionRule(SpellId.Vortex,Element.검기,ResonanceId.BladeVortex,Element.검기,4,1,8,90,150,4)
        };
        public static SpellRule Rule(SpellId id)
        {
            foreach(var rule in spells)if(rule.id==id)return rule;
            return default;
        }
        public static ReactionRule Reaction(ResonanceId id)
        {
            foreach(var rule in reactions)if(rule.id==id)return rule;
            return default;
        }
        public static bool Cast(ref SpellCast cast,SpellId id,int owner,float x,int facing,float reduction)
        {
            var rule=Rule(id);
            if(rule.id==SpellId.None || cast.cooldown>0 || (cast.serial!=0 && !cast.ended))return false;
            cast=new SpellCast{id=id,owner=owner,serial=cast.serial+1,x=x,direction=facing,
                cooldown=StatCalculator.CooldownSeconds(rule.cooldown,reduction)};
            return true;
        }
        public static bool TryReact(ref SpellCast cast,int attacker,WeaponContact hit)
        {
            if(!hit.valid || attacker==cast.owner || cast.ended || cast.reaction!=ResonanceId.None)return false;
            float radius=Rule(cast.id).radius;
            if(hit.right<cast.x-radius || hit.left>cast.x+radius)return false;
            foreach(var rule in reactions)
            {
                if(rule.source!=cast.id || rule.trigger!=hit.element)continue;
                cast.reaction=rule.id;
                cast.pulses=0;
                cast.age=0;
                return true;
            }
            return false;
        }
        // Advances an installation once per authoritative tick, independent of target count.
        public static int Advance(ref SpellCast cast,float dt,float limit)
        {
            if(cast.serial==0 || cast.ended)return 0;
            var rule=Rule(cast.id);
            var reaction=Reaction(cast.reaction);
            bool joint=cast.reaction!=ResonanceId.None;
            float duration=joint?reaction.duration:rule.duration;
            int count=joint?reaction.hits:rule.hits;
            cast.age=Mathf.Min(duration,cast.age+dt);
            if(cast.reaction!=ResonanceId.FireVortex)
                cast.x=Mathf.Clamp(cast.x+cast.direction*rule.speed*dt,-limit,limit);
            int previous=cast.pulses;
            while(cast.pulses<count && cast.age+.00001f>=duration*(cast.pulses+1)/count)
                cast.pulses++;
            if(cast.age+.00001f>=duration)
            {
                cast.ended=true;
                cast.age=0;
            }
            return cast.pulses-previous;
        }

        public const float RayLength=5f;
        public static Vector2 Ray(int index,int count)
        {
            float angle=2*Mathf.PI*index/count;
            return new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        }
    }
}
