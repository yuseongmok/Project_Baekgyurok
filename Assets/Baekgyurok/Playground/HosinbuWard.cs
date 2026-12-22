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

        public float AbsorbWard(int i,float damage,float maxHp){
            ref var player=ref combat[i];
            if(player.shieldTime<=0 || maxHp<=0 || damage<=0)return damage;
            float blocked=Mathf.Min(damage,player.shieldFraction*maxHp);
            player.shieldFraction=Mathf.Max(0,player.shieldFraction-blocked/maxHp);
            if(player.shieldFraction<.000001f)player.shieldTime=player.shieldFraction=0;
            return damage-blocked;
        }

        bool StepWard(int i,bool tap,int dir,ref int facing,float x,float y,float dt){
            ref var c=ref combat[i];
            if(!Warding(i)){
                if(!tap || c.move>=0 || c.wardCooldown>0 || !fighters[i].charms[8])return false;
                if(dir!=0)facing=dir;
                Begin(ref c,WardMove);
                c.wardCooldown=10;
            }
            float previous=c.clock;
            c.clock+=dt;
            if(previous<WardRelease && c.clock>=WardRelease){
                for(int j=0;j<combat.Length;j++){
                    combat[j].shieldFraction=.10f;
                    combat[j].shieldTime=5;
                }
                for(int j=0;j<targets.Length;j++){
                    float dx=TargetX(j)-x;
                    float dy=Mathf.Max(0,y+.85f-1.65f);
                    if(dx*dx+dy*dy>WardRadius*WardRadius)continue;
                    ref var hit=ref impacts[j];
                    hit.damage=25;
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
