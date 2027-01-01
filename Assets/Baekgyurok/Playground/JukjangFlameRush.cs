using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // GDD-007 p.22. Rare spear, no persistent fire field.
        const int FlameMove=6;
        public const int FlameFrames=12, FlameDistance=128;
        static readonly float[] flameEnds={.055f,.11f,.16f,.20f,.24f,.28f,.32f,.36f,.415f,.475f,.54f,.61f};
        public bool FlameRush(int i)=>combat[i].move==FlameMove;
        public bool FlameGlide(int i)=>FlameRush(i) && combat[i].clock<flameEnds[7];
        static int RushOffset(float time){
            float t=Mathf.InverseLerp(flameEnds[2],flameEnds[7],time);
            return Mathf.RoundToInt(FlameDistance*t*(2-t));
        }

        bool StepFlame(int i,bool tap,int dir,ref int facing,ref float x,float limit,float dt,float y){
            ref var c=ref combat[i];
            if(!FlameRush(i)){
                if(!tap || c.move>=0 || c.flameCooldown>0 || !fighters[i].flame[0])return false;
                if(dir!=0)facing=dir;
                Begin(ref c,FlameMove);
                c.flameCooldown=SkillCooldown(i);
            }
            float before=c.clock;
            c.clock+=dt;
            float start=x;
            x=Mathf.Clamp(x+facing*(RushOffset(c.clock)-RushOffset(before))/32f,-limit,limit);
            if(c.clock>=flameEnds[2] && before<flameEnds[7] && y<=.99f){
                if(villageBattle)Contact(i,start,x,facing,.25f,2.5f,true);
                for(int j=0;j<targets.Length;j++){
                    if(Models[j].Defeated)continue;
                    if((c.hits & (1<<j))!=0 || (TargetX(j)-start)*facing<-.25f ||
                        (TargetX(j)-x)*facing>2.5f)continue;
                    c.hits|=1<<j;
                    ref var hit=ref impacts[j];
                    hit.damage=PracticeHit(i,j,Data.Family.창,true);
                    hit.attacker=i;
                    hit.facing=facing;
                    hit.spark=RushHit;
                    hit.height=y+.28f;
                    hit.flash=.36f;
                }
            }
            if(c.clock>=flameEnds[FlameFrames-1])Cancel(i);
            else{
                int key=0;
                while(c.clock>=flameEnds[key])key++;
                c.frame=key+(y>0?FlameFrames:0);
            }
            return true;
        }
    }
}
