using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // GDD-007 p.30, rare Hosinbu. Shield capacity is a fraction of each recipient's max HP.
        const int WardMove=8;
        const float WardDuration=.68f,WardRelease=.27f,WardRadius=3f;
        static readonly float[] wardEnds={.06f,.13f,.21f,WardRelease,.34f,.43f,.55f,WardDuration};
        public bool Warding(int i)=>combat[i].move==WardMove;
        public bool WardGlide(int i)=>Warding(i) && combat[i].clock<.43f;

        // 기존 보호막 흡수 경로도 개인 런타임의 잔량 사용
        public float AbsorbWard(int i,float damage,float maxHp) =>
            combat[i].fighter.AbsorbShield(damage,maxHp);

        bool StepWard(int i,bool tap,int dir,ref int facing,float x,float y,float dt){
            ref var c=ref combat[i];
            if(!Warding(i)){
                if(!tap || c.move>=0 || c.wardCooldown>0 || !fighters[i].charms[8])return false;
                if(dir!=0)facing=dir;
                Begin(ref c,WardMove);
                c.wardCooldown=SkillCooldown(i);
            }
            float previous=c.clock;
            c.clock+=dt;
            if(previous<WardRelease && c.clock>=WardRelease){
                // 장착 무기의 현재 등급에 대응하는 보호막 수치
                var ward=Database.SkillEffectTable[(Database.WeaponTable[c.fighter.WeaponId].SkillId,c.fighter.Grade,Data.EffectKind.보호막비율)];
                for(int j=0;j<combat.Length;j++){
                    combat[j].fighter.ShieldFraction=ward.Value.Value.Value/100f;
                    combat[j].fighter.ShieldSeconds=ward.DurationSeconds.Value.Value;
                }
                for(int j=0;j<targets.Length;j++){
                    if(Models[j].Defeated)continue;
                    float dx=TargetX(j)-x;
                    float dy=Mathf.Max(0,y+.85f-1.65f);
                    if(dx*dx+dy*dy>WardRadius*WardRadius)continue;
                    ref var hit=ref impacts[j];
                    hit.damage=PracticeHit(i,j,Data.Family.부적,true);
                    hit.attacker=i;
                    hit.facing=dx<0?-1:1;
                    hit.flash=.36f;
                    hit.height=Mathf.Min(.45f+y,1.05f);
                    hit.spark=WardHit;
                }
            }
            if(c.clock>=WardDuration){Cancel(i);return true;}
            int k=0;
            while(c.clock>=wardEnds[k])k++;
            c.frame=(y>0?88:8)+k;
            return true;
        }
    }
}
