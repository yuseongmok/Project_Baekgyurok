using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        enum Lesson { Free, Pass, Strike, Air, Dodge, Skill, Regroup, Warning, Duel, High, Evade, Counter, Victory }
        Lesson lesson;
        float elapsedLesson, skipHold;
        [SerializeField] NightYard pavilion;
        [SerializeField] Texture2D yardLetters;
        Texture2D speech;
        Color32[] glyphs,strip;
        readonly PixelCinema reportShot=new PixelCinema(640,360);
        bool Solo=>lesson>=Lesson.Strike && lesson<=Lesson.Skill;
        bool Sparring=>lesson>=Lesson.Duel && lesson<=Lesson.Counter;
        const float Briefing=40.4f;
        void BeginLesson(){
            training.lessonActive=true;
            selected=1;
            state[0].x=-TossMark;
            state[1].x=TossMark;
            state[1].facing=-1;
            CreateProps();
            Change(Lesson.Pass);
            DrawActors();
        }
        Lesson pending;
        void CompleteStep(Lesson next){
            pending=next;
        }
        void Change(Lesson next){
            pending=Lesson.Free;
            lesson=next;
            elapsedLesson=0;
            foreach(var marker in markers)marker.gameObject.SetActive(Solo||Sparring||next==Lesson.Free);
        }
        void FinishLesson(){
            Change(Lesson.Free);
            training.lessonActive=false;
            training.sparring=false;
            training.ClearTrails();
            ReleaseProps();
            showHelp=true;
            ResetActors();
        }
        void Arm(int i){
            state[i].combat = InitialCombat(i);
            training.Equip(ref state[i].combat, i + 1);
            training.combat[i]=state[i].combat;
        }
        void ToMark(int i,float x,float dt){
            ref var m=ref state[i];
            float distance=x-m.x;
            m.x=MoveTowards(m.x,x,speed*dt);
            m.moving=m.x!=x;
            m.facing=m.moving?(distance>0?1:-1):i==0?1:-1;
        }
        // Only the local story route calls this. Ordinary training and Fusion
        // keep their own equipment, input mapping and target simulation.
        bool DirectLesson(float dt,Keyboard k){
            skipHold=k!=null&&k.backspaceKey.isPressed?skipHold+dt:0;
            if(skipHold>=1){FinishLesson();return true;}
            elapsedLesson+=dt;
            if(pending!=Lesson.Free&&elapsedLesson>=2.65f)Change(pending);
            float t=elapsedLesson;
            if(Solo||Sparring)return false;
            AgeImpacts(dt);
            switch(lesson){
                case Lesson.Pass:
                    if(t>=TossEnd&&!state[1].combat.armed)Arm(1);
                    if(t>12.5f){
                        state[1].facing=1;
                        Change(Lesson.Strike);
                    }
                    break;
                case Lesson.Regroup:
                    if(training.Attacking(1)||state[1].y>0||state[1].dash>0||state[1].landing>0){
                        Simulate(1,default,dt);
                    }else{
                        ToMark(1,1.85f,dt);
                        if(!state[1].moving)Change(Lesson.Warning);
                    }
                    break;
                case Lesson.Warning:
                    if(t>36.6f&&!state[0].combat.armed)Arm(0);
                    if(t>=Briefing){
                        selected=0;
                        Arm(1);
                        training.sparring=true;
                        Change(Lesson.Duel);
                    }
                    break;
                case Lesson.Victory:
                    if(t>12.9f){FinishLesson();return true;}
                    break;
            }
            DrawActors();
            return true;
        }
        void CheckLesson(Motion before){
            var m=state[1];
            switch(lesson){
                case Lesson.Strike:
                    if(m.combat.move>=0&&m.combat.move<3&&m.combat.hits!=0)CompleteStep(Lesson.Air);
                    break;
                case Lesson.Air:
                    if(m.combat.move==3&&m.combat.frame>=27)CompleteStep(Lesson.Dodge);
                    break;
                case Lesson.Dodge:
                    if(m.dashCount!=before.dashCount)CompleteStep(Lesson.Skill);
                    break;
                case Lesson.Skill:
                    if(training.Drawing(1)&&m.combat.clock>=.2f)CompleteStep(Lesson.Regroup);
                    break;
            }
        }
        void FrameYard(){
            bool close=lesson==Lesson.Pass||lesson==Lesson.Warning||lesson==Lesson.Victory;
            float focus=320+(state[0].x+state[1].x)*16;
            float t=elapsedLesson;
            if(lesson==Lesson.Warning)
                focus+=PixelCinema.Pan(t,12,18,0,-28)+PixelCinema.Pan(t,21,23,0,52)+PixelCinema.Pan(t,24,27,0,-24);
            reportShot.Focus(focus,233,close?2:1);
            view.orthographicSize=5.625f/reportShot.Scale;
            var pos=view.transform.position;
            pos.x=close?(reportShot.Left-160)/32f:0;
            pos.y=close?(90-reportShot.Top)/32f:0;
            view.transform.position=pos;
            appliedKick=Vector3.zero;
            if(pavilion)pavilion.Reframe(pos.x,close);
            if(lesson!=Lesson.Free)ShowProps();
        }
        // Rows also drive the Galmuri atlas. Times are local to each beat.
        static readonly (float start,int actor,string line)[] lines={
            (.7f,0,"자, 이현. 받아라."),
            (3.1f,1,"이게…… 제 무기입니까?"),
            (5.4f,0,"그래. 앞으로 네 목숨줄이 될 녀석이지."),
            (8.5f,1,"……목검이 말입니까?"),
            (10.6f,0,"훈련용이다, 인마."),
            (.1f,0,"저 허수아비부터 베어 봐."),
            (.1f,0,"좋아. 이번엔 뛰어올라서 베어 봐."),
            (.1f,0,"맞아 가며 싸울 셈이냐? 빠르게 피해 봐."),
            (.1f,0,"이젠 목검에 깃든 영력을 끌어내 봐."),
            (.5f,0,"우리 사자들은 영력이 깃든 병장기를 다룬다."),
            (3.9f,0,"망자를 인도하다 보면 별일이 다 생기거든."),
            (7.2f,1,"별일이라면…… 어떤 일이요?"),
            (9.8f,0,"다들 순순히 저승으로 가는 건 아니니까."),
            (13.1f,0,"세상에 선인이 있듯 악인도 있지."),
            (16.1f,0,"죽어서까지 뒤틀린 악의를 놓지 못한 자는……"),
            (20.1f,0,"끔찍한 모습의 요괴로 변한다."),
            (22.7f,1,"히익……!"),
            (24.3f,0,"그런 놈들을 지옥으로 돌려보내는 것도 우리 일이다."),
            (28.1f,0,"정 안 되면 소멸시켜야 할 때도 있고."),
            (31.4f,0,"그러니 너도 네 몸 하나쯤은 지킬 줄 알아야지."),
            (35.1f,1,"네, 넵!"),
            (36.7f,0,"자, 그럼 대련이다!"),
            (38.7f,1,"……예?"),
            (.1f,0,"어디, 한 번 막아 봐라."),
            (.1f,0,"발이 너무 뻔한데? 위에서도 한 수!"),
            (.1f,0,"자, 들어와 봐!"),
            (.1f,0,"빈틈이다."),
            (1.3f,0,"죽었다."),
            (3.2f,1,"……벌써요?"),
            (5.3f,0,"뭐, 처음치곤 제법인데?"),
            (7.8f,1,"가, 감사합니다!"),
            (9.8f,0,"가자. 이제 실전이다.")
        };
        void Speak(int id,int actor,float age,float left){
            if(!speech){
                glyphs=yardLetters.GetPixels32();
                strip=new Color32[640*72];
                speech=new Texture2D(640,72,TextureFormat.RGBA32,false){
                    filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            }
            int row=glyphs.Length-(id*56+19)*768;
            int width=0,units=0,count=0;
            for(int i=0;i<64 && glyphs[row+i].a!=0;i++){
                width+=glyphs[row+i].a;
                units+=glyphs[row-768+i].a;
            }
            float rate=Min(1f,Max(1,(age+left-.74f)*24)/Max(1,units));
            int weight=0;
            for(int i=0;i<64 && glyphs[row+i].a!=0 && weight*rate<=age*24;i++){
                count+=glyphs[row+i].a;
                weight+=glyphs[row-768+i].a;
            }
            var point=view.WorldToViewportPoint(actors[actor].transform.position+Vector3.up*1.75f);
            int x=Clamp(RoundToInt(point.x*640),12,628);
            int y=Clamp(RoundToInt((1-point.y)*360)-76,6,282);
            System.Array.Clear(strip,0,strip.Length);
            PixelStorySequence.PaintSpeech(strip,glyphs,id,x,55,age,left,width,count,
                actor==1?new Color32(89,239,221,255):new Color32(255,207,109,255),id==17||id==21||id==22,id==23||id==29);
            speech.SetPixels32(strip);speech.Apply(false);
            float scale=view.pixelRect.width/640;
            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(0,y*scale,640*scale,72*scale),speech);
        }


        void Talk(int first,int last,float end){
            for(int j=last;j>=first;j--){
                var line=lines[j];
                float age=elapsedLesson-line.start;
                if(age<0)continue;
                float left=(j<last?lines[j+1].start:end)-elapsedLesson-.18f;
                if(left>0)Speak(j,line.actor,age,left);
                break;
            }
        }
        void DrawLesson(System.Action<float,float,float,float,Color> fill,
            System.Action<float,float,float,string,int,Color> label){
            Color gold=new Color(1,.76f,.43f),jade=new Color(.36f,.93f,.87f);
            Color paper=new Color(1,.93f,.81f),ink=new Color(.085f,.045f,.10f,.93f);
            float t=elapsedLesson;
            if(lesson==Lesson.Pass)Talk(0,4,12.5f);
            if(lesson==Lesson.Warning)Talk(9,22,Briefing);
            if(lesson==Lesson.Victory)Talk(27,31,12.25f);
            if(Solo||Sparring){
                int step=(int)lesson-(int)(Solo?Lesson.Strike:Lesson.Duel);
                int cue=(Solo?5:23)+step;
                Talk(cue,cue,2.9f);
                Color accent=Solo?jade:gold;
                string goal=lesson switch{
                    Lesson.Strike=>"← →  허수아비에 접근해  A  로 베기",
                    Lesson.Air=>"Space  점프 후 공중에서  A  로 베기",
                    Lesson.Dodge=>"← →  방향을 잡고  Shift  로 대시",
                    Lesson.Skill=>"S  목검의 영력으로 발도참 사용",
                    Lesson.Duel=>"← →  이현에게 접근해  A  로 한 합 겨루기",
                    Lesson.High=>"Space  점프 후  A  공중 베기",
                    Lesson.Evade=>"Shift  대시로 이현의 반격 피하기",
                    _=>state[0].combat.drawCooldown>0?"영력 회복 중……":"이현을 향해  S  발도참으로 대련 마무리"
                };
                fill(148,9,344,43,ink);fill(148,9,2,43,accent);
                label(148,10,344,(Solo?"이현   ·   목검 수련":"강림   ·   사제 대련")+"     "+(step+1)+" / 4",10,accent);
                label(148,28,344,pending==Lesson.Free?goal:"성공",11,pending==Lesson.Free?paper:accent);
                fill(86,327,468,23,ink);
                label(86,327,468,Solo?"← → 이동     Space 점프     Shift 대시     A 공격     S 무기 스킬":
                    "강림   ← →  Space  Shift  A  S       /       이현   J L  I  U  K  O",10,paper);
            }
            if(skipHold>0||lesson==Lesson.Pass&&t<2.8f){
                fill(493,9,138,19,ink);
                label(493,7,138,"Backspace 꾹  ·  건너뛰기",9,paper);
                fill(493,27,138*Clamp01(skipHold),2,gold);
            }
            float black=lesson==Lesson.Pass?1-InverseLerp(0,.66f,t):lesson==Lesson.Victory?InverseLerp(12,12.85f,t):0;
            if(black>0)fill(0,0,640,360,new Color(0,0,0,black));
        }
        void DisposeReport(){
            ReleaseProps();
            if(speech)Destroy(speech);
        }
    }
}

