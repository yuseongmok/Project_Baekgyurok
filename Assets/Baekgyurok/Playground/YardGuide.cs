using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        // Galmuri labels, caps and seal share one point-filtered native atlas.
        [SerializeField] Texture2D yardGuide;
        enum GuideKey { Attack, Jump, Dash, Skill, Left, Right, Wait }
        const float SpeechEnd=2.72f, SealDuration=.62f;
        float completedAt, pressedAt;
        GuideKey pressedKey;
        int GuideStep => (int)lesson-(int)(Solo?Lesson.Strike:Lesson.Duel);

        int GuideActor => Solo?1:0;
        GuideKey NextKey(){
            var m=state[GuideActor];
            switch(GuideStep){
                case 0:
                    float dx;
                    if(Solo){
                        // Point to the nearer practice target, including a turn after overshooting it.
                        dx=(m.x<0?-4.5f:4.5f)-m.x;
                    }else dx=state[1].x-m.x;
                    if(Abs(dx)>2.1f || (Solo && dx*m.facing<-.3f))
                        return dx<0?GuideKey.Left:GuideKey.Right;
                    return GuideKey.Attack;
                case 1:return m.y>0?GuideKey.Attack:GuideKey.Jump;
                case 2:return GuideKey.Dash;
                default:return m.combat.drawCooldown>.001f&&!training.Drawing(GuideActor)?GuideKey.Wait:GuideKey.Skill;
            }
        }

        void CaptureGuideKey(Keyboard k){
            if(k==null||pending!=Lesson.Free)return;
            var key=NextKey();
            bool down=key switch{
                GuideKey.Left=>k.leftArrowKey.wasPressedThisFrame,
                GuideKey.Right=>k.rightArrowKey.wasPressedThisFrame,
                GuideKey.Jump=>k.spaceKey.wasPressedThisFrame,
                GuideKey.Attack=>k.aKey.wasPressedThisFrame,
                GuideKey.Dash=>k.shiftKey.wasPressedThisFrame,
                GuideKey.Skill=>k.sKey.wasPressedThisFrame,
                _=>false
            };
            if(!down)return;
            pressedKey=key;
            pressedAt=elapsedLesson;
        }

        void GuidePart(int u,int v,int w,int h,int x,int y,float alpha=1){
            float size=view.pixelRect.width/640f;
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTextureWithTexCoords(new Rect(x*size,y*size,w*size,h*size),yardGuide,
                new Rect(u/768f,(640-v-h)/640f,w/768f,h/640f));
            GUI.color=Color.white;
        }

        void DrawCompletion(int row,int variant,int panelY,float age){
            if(age<0||age>=SealDuration)return;
            GuidePart(variant*192,row*56,192,56,224,panelY);
            // The visible frame ends at x=402. Keep the binding and key labels clear.
            const int x=404;
            int y=panelY+8;
            float a=1-InverseLerp(.46f,SealDuration,age);
            const float impact=.09f;
            float fall=Clamp01(age/impact);
            int frame=age<impact?Min(2,(int)(fall*3)):age<.145f?3:4;
            int drop=frame==3?2:-RoundToInt(16*(1-fall*fall));
            GuidePart(385+64*frame,509,63,63,x-31,y-31+drop,a);
            float p=InverseLerp(impact,.39f,age);
            if(p<=0||p>=1)return;
            for(int i=0;i<12;i++){
                float angle=i*2.4f;
                int r=RoundToInt(17+(8+i%4*3)*p*(2-p));
                int side=1+i%3;
                GuidePart(384,600,side,side,x+RoundToInt(Cos(angle)*r),
                    y+RoundToInt(Sin(angle)*r+6*p*p),1-p);
            }
        }

        void DrawGuide(){
            int step=GuideStep;
            int cue=(Solo?5:23)+step;
            float t=elapsedLesson;
            bool success=pending!=Lesson.Free;
            float age=t-completedAt;
            int row=step+(Solo?0:4);
            if(t<SpeechEnd || (success && completedAt<SpeechEnd)){
                if(t<SpeechEnd)Talk(cue,cue,SpeechEnd+.18f);
                if(success)DrawCompletion(row,0,48,age);
                return;
            }
            var key=NextKey();
            bool actual=t-pressedAt<.105f;
            if(actual)key=pressedKey;
            int variant=key==GuideKey.Wait?3:key==GuideKey.Right?2:
                key==GuideKey.Left || (step==1&&key==GuideKey.Attack)?1:0;
            var point=view.WorldToViewportPoint(actors[GuideActor].transform.position);
            int x=Clamp(RoundToInt(point.x*640),34,606);
            int head=RoundToInt((1-point.y)*360)-56;
            int y=head-36+RoundToInt(2*Sin(t*5));
            // Keep the action path clear during a jump directly below the title.
            int panelY=Clamp(head-98,4,108);
            if(success){
                DrawCompletion(row,step==1?1:0,Max(40,panelY),age);
                return;
            }
            float open=Clamp01((t-SpeechEnd)*7);
            int half=RoundToInt(96*open*(2-open));
            if(half>0)GuidePart(variant*192+96-half,row*56,2*half,56,320-half,panelY);
            if(key==GuideKey.Wait)return;
            float phase=Repeat(t-SpeechEnd,1.28f);
            bool down=actual||(phase>.82f&&phase<.96f);
            int band=(Solo?0:2)+(down?1:0);
            GuidePart((int)key*64,448+44*band,64,40,x-32,Max(2,y-4),open);
        }
    }
}
