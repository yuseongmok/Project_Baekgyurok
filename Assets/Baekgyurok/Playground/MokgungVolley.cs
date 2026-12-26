using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // GDD-007 p.26. The rare bow releases three independent, non-homing shots.
        const int VolleyMove=7;
        const float VolleyTime=.76f, VolleySpeed=25f;
        static readonly float[] volleyEnds={.05f,.10f,.145f,.19f,.24f,.285f,.33f,.38f,.425f,.47f,.52f,.56f,.60f,.65f,.71f,VolleyTime};
        public bool PoisonVolley(int i)=>combat[i].move==VolleyMove;
        public static Arrow BowShot(Combat c,int slot)=>slot switch {
            0=>c.first,1=>c.second,2=>c.venomA,3=>c.venomB,_=>c.venomC
        };
        static float Retreat(float t){
            float u=Mathf.Clamp01(t/.54f);
            return 2.5f*u*(2-u);
        }
        bool StepVolley(int i,bool tap,int dir,ref int facing,ref float x,float limit,float dt,float y){
            ref var c=ref combat[i];
            if(!PoisonVolley(i)){
                if(!tap || c.move>=0 || c.volleyCooldown>0 || !fighters[i].bows[8])return false;
                if(dir!=0)facing=dir;
                Begin(ref c,VolleyMove);
                c.volleyCooldown=SkillCooldown(i);
            }
            float previous=c.clock;
            c.clock+=dt;
            x=Mathf.Clamp(x-facing*(Retreat(c.clock)-Retreat(previous)),-limit,limit);
            for(int n=0;n<3;n++){
                float release=volleyEnds[3+n*3];
                if(previous>=release || c.clock<release)continue;
                float distance=float.PositiveInfinity;
                for(int j=0;j<targets.Length;j++){
                    float d=(TargetX(j)-x)*facing;
                    if(d>0)distance=Mathf.Min(distance,d);
                }
                float height=y+.94f;
                float slope=float.IsInfinity(distance)?-.32f:(.88f-height)/Mathf.Max(.25f,distance);
                var shot=new Arrow{x=x,y=height,dir=facing,slope=slope};
                Fly(ref shot,i,.75f+VolleySpeed*(c.clock-release),true);
                if(n==0)c.venomA=shot;
                else if(n==1)c.venomB=shot;
                else c.venomC=shot;
            }
            if(c.clock>=VolleyTime){Cancel(i);return true;}
            int key=0;
            while(c.clock>=volleyEnds[key])key++;
            c.frame=8+key;
            return true;
        }
    }
}
