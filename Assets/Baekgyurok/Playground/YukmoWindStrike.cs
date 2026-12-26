using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // GDD-007 p.18: rare Yukmo. Both the art and hit sweep use these
        // floor-relative pixel positions. A negative front means no hit.
        const int WindMove=5;
        public const int WindFrames=16, WindPivot=72;
        static readonly float[] windEnds={
            .06f,.125f,.20f,.28f,.335f,.38f,.425f,.47f,
            .515f,.56f,.605f,.65f,.695f,.74f,.795f,.86f
        };
        public static int WindFront(int key)=>key<6 || key>13?-1:48+(key-6)*16;
        public bool WindStrike(int i)=>combat[i].move==WindMove;
        public bool UsingSkill(int i)=>Drawing(i) || WindStrike(i) || FlameRush(i) || PoisonVolley(i) || Warding(i) || Bolting(i);

        public bool StepSkill(int i,bool tap,int dir,ref int facing,ref float x,float limit,float dt,float y=0){
            ref var c=ref combat[i];
            if(c.knife)return StepBolt(i,tap,dir,ref facing,x,y,dt);
            if(c.charm)return StepWard(i,tap,dir,ref facing,x,y,dt);
            if(c.bow)return StepVolley(i,tap,dir,ref facing,ref x,limit,dt,y);
            if(c.spear)return StepFlame(i,tap,dir,ref facing,ref x,limit,dt,y);
            if(!c.club)return StepDrawCut(i,tap,dir,ref facing,ref x,limit,dt,y);
            if(!WindStrike(i)){
                if(!tap || c.move>=0 || c.windCooldown>.0001f || !fighters[i].wind[0])return false;
                if(dir!=0)facing=dir;
                Begin(ref c,WindMove);
                c.windCooldown=SkillCooldown(i);
            }
            if(y>0){
                c.frame=y>1.8f?4:5;
                c.clock=windEnds[5];
                return true;
            }
            return AdvanceWind(i,x,facing,dt);
        }

        bool AdvanceWind(int i,float x,int facing,float dt){
            ref var c=ref combat[i];
            int previous=c.frame;
            c.clock+=dt;
            if(c.clock>=windEnds[WindFrames-1]){
                Cancel(i);
                return true;
            }
            int key=0;
            while(c.clock>=windEnds[key])key++;
            c.frame=key;
            int front=WindFront(Mathf.Min(key,13));
            if(front<0 || previous>=13 || key==previous)return true;
            int back=Mathf.Max(0,WindFront(previous));
            for(int j=0;j<targets.Length;j++){
                if(Models[j].Defeated)continue;
                float distance=(TargetX(j)-x)*facing*32;
                if((c.hits & (1<<j))!=0 || distance<back-8 || distance>front+8)continue;
                c.hits|=1<<j;
                ref var hit=ref impacts[j];
                hit.damage=PracticeHit(i,j,Data.Family.둔기,true);
                hit.attacker=i;
                hit.facing=facing;
                hit.spark=WaveHit;
                hit.height=.12f;
                hit.flash=.36f;
            }
            return true;
        }
    }
}
