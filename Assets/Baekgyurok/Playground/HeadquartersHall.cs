using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    // A direct scene launch keeps the two-keyboard-layout preview.
    public sealed partial class HeadquartersHall : MonoBehaviour
    {
        public Camera view;
        public Transform[] planes;
        public float[] scroll;
        public SpriteRenderer[] players;
        public Transform[] markers;
        public Sprite[] smoke,dust;
        public GuimunPortal portal;
        public const float Floor=-109f/32;
        public const int Steps=10,Rise=9,CommandOffset=7,LandingY=289-Steps*Rise+CommandOffset,GateY=LandingY-58;
        public const int Width=2304,Pan=(Width-640)/2;
        internal const float Limit=(Width/2-36)/32f;
        const float DashTime=.2f;
        public Transform[] stations;
        static readonly string[] Facilities={
            "무철의 훈련장   ·   조작과 전투 연습",
            "철산의 지옥불 대장간   ·   무기 관리와 개조",
            "서겸의 명부관리소   ·   백귀록과 요괴 기록",
            "태겸의 사령부   ·   임무 관리와 귀문 출격",
            "덕수의 행정보급소   ·   공적과 영구 성장",
            "연화의 의무실   ·   생존 능력 성장"
        };
        bool showSigns=true;
        Font font;
        GUIStyle caption;
        int selected;
        float cameraPixel;
        Transform pool;
        public struct Walker : Fusion.INetworkStruct {
            public float x,y,vy,dash,cooldown,landing,air,idle,stairs;
            public int climb;
            public int dir,jumps,charges;
            public float strike,dashPhase;
            public Fusion.NetworkBool running;
            public int contact,page,letters;
            public float nextLetter;
        }
        class Visual {
            public Animator animator;
            public DashTrail trail;
            public string pose;
        }
        readonly Visual[] visuals=new Visual[2];
        bool online,paired;
        int destroyedCrates;
        bool fromTraining, travelling;
        // 호스트 슬롯의 전야제 완료 상태
        bool festivalCleared;
        // 온라인은 호스트가 확정한 진행률만 표시
        float? gateProgress;
        internal bool FromTraining => fromTraining;
        internal int CrateMask => destroyedCrates;
        internal Walker HallSpawn(int i)
        {
            var actor = Initial(i);
            if (fromTraining && drill)
                actor.x = drill.transform.position.x + (i == 0 ? -1f : 1f);
            return actor;
        }
        internal static Walker Initial(int i)=>new Walker{
            x=(i==0?-53:53)/32f,dir=i==0?1:-1,charges=2,strike=-1,dashPhase=-1,contact=-1
        };
        readonly Walker[] walkers=new Walker[2];

        void OnEnable(){
            if(visuals[0]!=null)return;
            online=RoomSession.Current;
            if(pool)Destroy(pool.gameObject);
            pool=new GameObject("Dash particles").transform;
            pool.SetParent(transform,false);
            ResetHall();
            fromTraining=TrainingRoute.Arrive(true,out int returningSlot,out int broken)==TrainingRoute.Arrival.Returning;
            if(fromTraining){
                if(!online)selected=returningSlot;
                destroyedCrates=broken;
                for(int i=0;i<boxes.Length;i++)
                    if(boxes[i] && (broken&(1<<i))!=0)boxes[i].enabled=false;
                for(int i=0;i<2;i++)walkers[i]=HallSpawn(i);
                cameraPixel=Mathf.Clamp(walkers[selected].x*32,-Pan,Pan);
                FrameView(0);
            }
        }
        public void ResetHall(){
            EndTalk(0); EndTalk(1);
            ResetObjects(); destroyedCrates=0;
            selected=online && !RoomSession.Current.Host?1:0;
            cameraPixel=0;
            if(portal)portal.ResetGate();
            for(int i=0;i<2;i++){
                var actor=players[i];
                var trail=visuals[i]?.trail ?? new DashTrail(pool,actor,smoke,dust);
                trail.Clear();
                walkers[i]=Initial(i);
                visuals[i]=new Visual{
                    animator=actor.GetComponent<Animator>(),trail=trail};
                Pose(i,false,-1);
            }
            players[1].gameObject.SetActive(!online);
            FrameView(0);
        }
        void Update(){
            var keys=Keyboard.current;
            if(travelling)return;
            if(keys!=null && ((keys.eKey.wasPressedThisFrame && CanTrain()) ||
                (keys.tKey.wasPressedThisFrame && CanTravel()))){
                var network=online?GetComponent<HallNetwork>():null;
                if(!online || (network && network.Object && network.Object.IsValid && network.HasStateAuthority))
                    travelling=TrainingRoute.Travel(false,selected,network?network.Runner:null,destroyedCrates);
                if(travelling)return;
            }
            if(online){
                if(keys!=null && keys.hKey.wasPressedThisFrame)showSigns=!showSigns;
                return;
            }
            if(keys!=null && keys.rKey.wasPressedThisFrame){ResetHall();return;}
            if(keys!=null && keys.tabKey.wasPressedThisFrame)selected=1-selected;
            if(keys!=null && keys.f2Key.wasPressedThisFrame)TogglePortraits();
            if(keys!=null && keys.hKey.wasPressedThisFrame)showSigns=!showSigns;
            float dt=Mathf.Min(.05f,Time.deltaTime);
            // 직접 실행 시 기본 조작 대상인 강림만 출격 가능
            bool depart=selected==0 && keys!=null && keys.fKey.wasPressedThisFrame && portal && portal.IsOpen;
            for(int i=0;i<2;i++){
                bool main=i==selected;
                bool talk=keys!=null && (main?keys.fKey:keys.enterKey).wasPressedThisFrame;
                if(HandleTalk(i,talk,keys!=null && keys.escapeKey.wasPressedThisFrame,dt))continue;
                if(keys==null){walkers[i].climb=0;Step(i,0,false,false,false,dt);continue;}
                walkers[i].climb=((main?keys.upArrowKey:keys.oKey).isPressed?1:0)
                    -((main?keys.downArrowKey:keys.kKey).isPressed?1:0);
                var jump=main?keys.spaceKey:keys.iKey;
                int move=((main?keys.rightArrowKey:keys.lKey).isPressed?1:0)
                         -((main?keys.leftArrowKey:keys.jKey).isPressed?1:0);
                if(HandleStrike(i, main?keys.aKey.wasPressedThisFrame:keys.pKey.wasPressedThisFrame, (main?keys.shiftKey:keys.uKey).wasPressedThisFrame,move,dt))continue;
                Step(i,move,jump.wasPressedThisFrame,jump.isPressed,
                    (main?keys.shiftKey:keys.uKey).wasPressedThisFrame,dt);
            }
            Present(dt);
            if(depart && walkers[0].stairs>=1 && walkers[1].stairs>=1)
                travelling=TrainingRoute.EnterFestival(null);
        }
        void Step(int i,int move,bool jump,bool hold,bool dash,float dt){
            ref var p=ref walkers[i];
            var other=walkers[1-i];
            p.idle=move==0 && p.climb==0 && !jump && !hold && !dash && p.dash==0?p.idle+dt:0;
            // A solo explorer can cross the entire hall. Manual input always wins.
            float separation=other.x-p.x;
            if(!online && walkers[i].contact<0 && p.idle>.75f && other.idle<.75f && Mathf.Abs(separation)>7.5f)
                move=separation>0?1:-1;
            float previous=p.stairs;
            if(p.y==0 && p.dash==0 && !dash && !jump && p.climb!=0 && Mathf.Abs(p.x)*32<=80){
                p.stairs=Mathf.Clamp01(p.stairs+p.climb*dt*12.6f/Steps);
                if(previous==0 && p.stairs>0)p.dir=p.x>0?-1:1;
            }
            p.air+=dt;
            p.landing=Mathf.Max(0,p.landing-dt);
            if(p.charges<2 && (p.cooldown-=dt)<=0){p.charges++;p.cooldown+=1.5f;}
            if(p.dash<=0){
                if(move!=0)p.dir=move;
                if(dash && p.charges>0){
                    if(p.charges--==2)p.cooldown=1.5f;
                    p.vy=p.landing=0;p.dash=DashTime;p.air=.25f;
                }else if(jump && p.jumps<2){
                    p.jumps++;p.vy=9;p.landing=p.air=0;
                }
            }
            float burst=Mathf.Min(dt,p.dash),elapsed=DashTime-p.dash;
            float time=dt-burst,old=p.x;
            p.dash=Mathf.Max(0,p.dash-burst);
            if(p.dash<.00001f)p.dash=0;
            float travel=burst*(1.55f-.55f*(2*elapsed+burst)/DashTime);
            p.x=Mathf.Clamp(p.x+p.dir*14*travel+move*5*time,
                online?-Limit:Mathf.Max(-Limit,other.x-17.5f),online?Limit:Mathf.Min(Limit,other.x+17.5f));
            float edge=(80-48*p.stairs)/32;
            if(p.stairs>0 && Mathf.Abs(p.x)>edge){
                if(move==0 && burst==0)p.x=Mathf.Clamp(p.x,-edge,edge);
                else{
                    // Leaving the side of a tread converts its height into a fall.
                    p.y+=StairHeight(p.stairs);
                    p.stairs=0;
                    p.jumps=Mathf.Max(1,p.jumps);
                }
            }
            if(!hold && p.vy>4.5f)p.vy=4.5f;
            bool inAir=p.y>0;
            p.vy-=26*time;p.y+=p.vy*time;
            if(p.y<=0){
                if(inAir)p.landing=2f/12;
                p.y=p.vy=0;p.jumps=0;
            }
            bool running=(move!=0 && old!=p.x || p.stairs!=previous) && burst==0;
            if(running)p.landing=0;
            p.running=running;
            p.dashPhase=burst>0?(elapsed+burst*.5f)/DashTime:-1;
        }
        static float StairHeight(float progress)=>Mathf.Max(0,Mathf.Round(progress*Steps)*Rise-CommandOffset)/32f;
        void Pose(int i,bool running,float dash){
            var p=walkers[i];var a=players[i];var v=visuals[i];
            a.transform.position=new Vector3(Mathf.Round(p.x*32)/32,Floor+StairHeight(p.stairs)+Mathf.Round(p.y*32)/32,0);
            a.flipX=p.dir<0;a.sortingOrder=i==selected?3:2;
            string pose=dash>=0?"Dash":p.y>0?
                (p.jumps==2 && p.air<.25f?"DoubleJump":p.vy>1.65f?"Rise":p.vy< -1.65f?"Fall":"Apex"):
                p.landing>0?"Land":running?"Run":i==0?"GangrimIdle":"IhyeonIdle";
            v.animator.SetBool("Running",pose=="Run");
            v.animator.speed=dash>=0?0:1;
            if(v.pose!=pose || dash>=0)v.animator.Play("Base Layer."+pose,0,Mathf.Max(0,dash));
            v.pose=pose;
        }
        void FrameView(float dt){
            if(portal)portal.Advance(walkers[0].stairs,online && !paired?0:walkers[1].stairs,dt,gateProgress);
            float a=walkers[0].x*32,b=walkers[1].x*32;
            float target=Mathf.Clamp(online?walkers[selected].x*32:(a+b)*.5f,-Pan,Pan);
            cameraPixel=Mathf.Lerp(cameraPixel,target,1-Mathf.Exp(-8*dt));
            if(!online)cameraPixel=Mathf.Clamp(cameraPixel,Mathf.Max(a,b)-288,Mathf.Min(a,b)+288);
            int px=Mathf.RoundToInt(cameraPixel);
            view.transform.position=new Vector3(px/32f,0,-10);
            for(int j=0;j<planes.Length;j++)
                planes[j].localPosition=Vector3.right*((px-Mathf.Round(px*scroll[j]))/32f);
            bool overlap=(!online || paired) && Mathf.Abs(a-b)<18;
            for(int i=0;i<2;i++)markers[i].localPosition=new Vector3(
                overlap?(i==0?-7:7)/32f:0,63/32f,0);
            float aspect=Screen.width/(float)Mathf.Max(1,Screen.height)*9/16;
            view.rect=aspect>1?new Rect((1-1/aspect)/2,0,1/aspect,1):new Rect(0,(1-aspect)/2,1,aspect);
        }
        float DistanceTo(float x)=>online?Mathf.Abs(walkers[selected].x-x):
            Mathf.Min(Mathf.Abs(walkers[0].x-x),Mathf.Abs(walkers[1].x-x));
        bool CanTravel(){
            if(online && (!RoomSession.Current || !RoomSession.Current.Host))return false;
            var p=walkers[selected];
            return !travelling && walkers[0].contact<0 && walkers[1].contact<0 &&
                   p.y<=0 && p.stairs<=0 && p.dash<=0 && p.strike<0;
        }
        bool CanTrain()=>CanTravel() && (Nearby(selected)==0 || (!online && Nearby(1-selected)==0));
        void OnGUI(){
            if(visuals[0]==null || !view)return;
            var area=view.pixelRect;
            if(area.width<1)return;
            DrawConversations(area);
            if(online && walkers[selected].contact<0)DrawRoom(area);
            if(ShowingPortraits || !showSigns || stations==null)return;
            if(caption==null){
                if(!font)font=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},18);
                caption=new GUIStyle(GUI.skin.box){font=font,alignment=TextAnchor.MiddleCenter};
                caption.normal.textColor=new Color(1,.88f,.67f);
            }
            if(CanTravel() && !CanTrain()){
                float s=area.width/640f;
                caption.fontSize=Mathf.Max(9,Mathf.RoundToInt(10*s));
                GUI.Box(new Rect(area.x+(online?454:536)*s,Screen.height-area.yMax+6*s,98*s,21*s),
                    online?"[T] 함께 훈련장":"[T] 훈련장",caption);
            }
            int first=-1,second=-1;
            for(int i=0;i<stations.Length;i++){
                float sx=stations[i].position.x;
                if (i == 5 && medic && DistanceTo(medic.transform.position.x) <= 1.5f) sx = medic.transform.position.x;
                if(i==1 && smith && DistanceTo(smith.transform.position.x)<=1.5f)sx=smith.transform.position.x;
                bool atGate=i==3 && DistanceTo(0)<=2.5f;
                if(!atGate && DistanceTo(sx)>1.5f)continue;
                if(first<0)first=i;else second=i;
            }
            for(int i=0;i<stations.Length;i++){
                if(i!=first && i!=second)continue;
                float x=stations[i].position.x;
                bool gate=i==3 && DistanceTo(0)<=2.5f;
                if(gate)x=0;
                float scale=area.width/640;
                caption.fontSize=Mathf.Max(9,Mathf.RoundToInt(9*scale));
                float left=second>=0?(i==first?114:338):Mathf.Clamp((x-view.transform.position.x)*32+320-94,3,449);
                string text=!gate?Facilities[i]:
                    festivalCleared?"전야제   ·   집행 완료":
                    travelling?"전야제 진입 중":
                    portal && portal.IsOpen && (!online || paired) && walkers[0].stairs>=1 && walkers[1].stairs>=1?
                        (selected==0?"[F] 제1장 전야제 출격":online?"강림의 출격 대기 중":"[Tab] 강림으로 전환"):
                    (!online || paired) && walkers[0].stairs>=1 && walkers[1].stairs>=1?"귀문   ·   봉인 해제 중":
                    walkers[online?selected:0].stairs>=1 || (!online && walkers[1].stairs>=1)?"귀문   ·   동료 대기 중":
                    online?"귀문 계단   ↑ ↓": "귀문 계단   ↑ ↓   /   O K";
                GUI.Box(new Rect(area.x+left*scale,Screen.height-area.yMax+319*scale,
                    188*scale,21*scale),text,caption);
            }
        }
        void OnDestroy(){DisposeObjects();if(c3Font)Destroy(c3Font);if(font)Destroy(font);}
    }
}
