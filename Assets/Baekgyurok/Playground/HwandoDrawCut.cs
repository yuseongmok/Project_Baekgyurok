using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // GDD-007 p.14, rare Hwando. Positions in native 32 PPU pixels.
        const int DrawMove=4;
        public const int DrawPivot=174, DrawFrames=12, DrawDistance=144;
        static readonly float[] drawEnds={.055f,.112f,.166f,.201f,.236f,.273f,.316f,.366f,.416f,.464f,.513f,.57f};
        public static int DrawOffset(float time){
            float t=Mathf.InverseLerp(drawEnds[2],drawEnds[5],time);
            return Mathf.RoundToInt(DrawDistance*t*(2-t));
        }
        public bool Drawing(int i)=>combat[i].move==DrawMove;

        public bool DrawGlide(int i)=>Drawing(i) && combat[i].clock<drawEnds[5];
        public bool StepDrawCut(int i,bool tap,int dir,ref int facing,ref float x,float limit,float dt,float y=0){
            ref var c=ref combat[i];
            if(!Drawing(i)){
                if(!tap || !c.hwando || c.move>=0 || c.drawCooldown>.0001f || !fighters[i].draw[0])return false;
                if(dir!=0)facing=dir;
                Begin(ref c,DrawMove);
                c.drawCooldown=SkillCooldown(i);
            }
            float from=c.clock;
            c.clock+=dt;
            if(c.clock>=drawEnds[DrawFrames-1]){
                Cancel(i);
                return true;
            }
            int key=0;
            while(c.clock>=drawEnds[key])key++;
            c.frame=key;
            if(c.clock<drawEnds[2] || from>=drawEnds[5])return true;
            float start=x;
            x=Mathf.Clamp(x+facing*(DrawOffset(c.clock)-DrawOffset(from))/32f,-limit,limit);
            // Sweep the full displacement and blade, even across a long tick.
            if(!sparring && y>.99f)return true;
            if(villageBattle)Contact(i,start,x,facing,.25f,1.85f,false);
            for(int j=0;j<targets.Length;j++){
                if(!sparring && Models[j].Defeated)continue;
                if(Miss(i,j,y) || (c.hits & (1<<j))!=0 || (BladeTarget(j)-start)*facing<-.25f ||
                   (BladeTarget(j)-x)*facing>1.85f)continue;
                c.hits|=1<<j;
                ref var hit=ref impacts[j];
                hit.damage=sparring ? 28 : PracticeHit(i,j,Data.Family.도검,true);
                hit.attacker=i;
                hit.facing=facing;
                hit.spark=DrawHit;
                hit.height=.42f+y;
                hit.flash=.36f;
            }
            return true;
        }
    }
}
