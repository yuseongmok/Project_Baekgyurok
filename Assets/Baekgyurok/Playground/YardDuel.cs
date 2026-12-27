using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        internal bool sparring;
        internal readonly Vector2[] partners=new Vector2[2];
        internal readonly bool[] evading=new bool[2];
        internal bool Miss(int attacker,int target,float altitude){
            return sparring&&(target==attacker||evading[target]||Abs(altitude-partners[target].y)>1.4f
                || (Drawing(attacker)&&partners[target].y>0));
        }
        internal float BladeTarget(int j)=>sparring?partners[j].x:TargetX(j);
    }

    public sealed partial class TrainingPlayground
    {
        float partnerHold,reply;
        int winningSide;
        void BeforeBout(float dt){
            partnerHold=Max(0,partnerHold-dt);
            reply=Max(0,reply-dt);
            for(int j=0;j<2;j++){
                training.partners[j]=new Vector2(state[j].x,state[j].y);
                training.evading[j]=state[j].dash>0;
            }
        }
        void GuideBout(int i,ref PlayerCommand cmd){
            var m=state[i];
            float dx=state[1-i].x-m.x;
            int face=dx>0?1:-1;
            if(i==1&&!online){
                if(cmd.Direction!=0||cmd.Jump||cmd.Attack||cmd.Skill||cmd.Dash)partnerHold=2.4f;
                if(partnerHold<=0){
                    if(Abs(dx)>1.75f)cmd.Direction=face;
                    else if(reply<=0 && elapsedLesson>.45f && !training.Attacking(1)){
                        cmd.Attack=true;
                        reply=lesson==Lesson.Evade?.85f:1.55f;
                    }
                }
            }
            if(cmd.Direction==0&&!training.Attacking(i)&&m.dash<=0)state[i].facing=face;
            if(i==0){
                if(lesson!=Lesson.Counter||m.y>0||m.dash>0)cmd.Skill=false;
                else if(cmd.Skill)cmd.Direction=face;
            }
        }
        void ResolveBout(Motion before){
            ref var g=ref state[0];
            ref var h=ref state[1];
            g.x=Clamp(g.x,-6,6);
            h.x=Clamp(h.x,-6,6);
            if(Abs(g.x-h.x)<.94f&&g.dash<=0&&h.dash<=0&&Abs(g.y-h.y)<1f){
                float mid=Clamp((g.x+h.x)*.5f,-5.5f,5.5f);
                int side=g.x<=h.x?1:-1;
                g.x=mid-.47f*side;
                h.x=mid+.47f*side;
            }
            bool hit=(g.combat.hits&2)!=0;
            if(lesson==Lesson.Duel&&hit&&g.combat.move>=0&&g.combat.move<3)CompleteStep(Lesson.High);
            else if(lesson==Lesson.High&&g.combat.move==3&&g.combat.frame>=27){
                reply=.5f;
                CompleteStep(Lesson.Evade);
            }else if(lesson==Lesson.Evade&&g.dashCount!=before.dashCount)CompleteStep(Lesson.Counter);
            else if(lesson==Lesson.Counter&&training.Drawing(0)&&hit){
                winningSide=g.facing;
                float mid=Clamp(h.x-winningSide*1.125f,-5.5f,5.5f);
                g.x=mid-winningSide*1.125f;
                h.x=mid+winningSide*1.125f;
                g.facing=winningSide;
                h.facing=-winningSide;
                training.Cancel(0);
                training.Cancel(1);
                g.combat=training.combat[0];
                h.combat=training.combat[1]=HwandoTraining.Combat.Empty;
                g.moving=h.moving=false;
                g.dashSample=h.dashSample=-1;
                Change(Lesson.Victory);
            }
        }
    }
}
