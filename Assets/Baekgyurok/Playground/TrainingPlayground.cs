using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    // Local sandbox only. No network ownership or gameplay state.
    public sealed class TrainingPlayground : MonoBehaviour
    {
        public SpriteRenderer[] actors;
        public const float MarkerHeight = 56f / 32f + .22f;
        public Transform[] markers;
        public Camera view;
        public Sprite[] dashSmoke;
        public Sprite[] dashDust;
        public Texture2D[] hwando;
        HwandoTraining training;
        public float speed = 5, jump = 9, gravity = 26, dashSpeed = 14;
        const float Floor = -3.25f;
        const float Limit = 8.6f;
        public const float DashTime = .2f;
        const float Recharge = 1.5f;
        struct Motion
        {
            public float x, y, vy, dash, cooldown, airTime, landing;
            public int jumps, charges, facing;
        }
        readonly Motion[] state = new Motion[2];
        readonly Animator[] animators = new Animator[2];
        readonly int[] airState = new int[2];
        readonly int[] idleState = new int[2];
        readonly DashTrail[] trails = new DashTrail[2];
        static readonly int Dash = Animator.StringToHash("Base Layer.Dash");
        static readonly int Run = Animator.StringToHash("Base Layer.Run");
        static readonly int Rise = Animator.StringToHash("Base Layer.Rise");
        static readonly int DoubleJump = Animator.StringToHash("Base Layer.DoubleJump");
        static readonly int Apex = Animator.StringToHash("Base Layer.Apex");
        static readonly int Fall = Animator.StringToHash("Base Layer.Fall");
        static readonly int Land = Animator.StringToHash("Base Layer.Land");
        static readonly int Running = Animator.StringToHash("Running");
        void Awake()
        {
            if(hwando?.Length==2 && hwando[0] && hwando[1])
                training=new HwandoTraining(transform,actors,hwando,Floor);
            for (int i=0; i<2; i++)
            {
                animators[i]=actors[i].GetComponent<Animator>();
                trails[i]=new DashTrail(transform,actors[i],dashSmoke,dashDust);
                idleState[i]=Animator.StringToHash("Base Layer."+actors[i].name+"Idle");
            }
        }
        int selected;
        bool showHelp = true;
        void Start() => ResetActors();

        public void ResetActors()
        {
            training?.Reset();
            for (int i=0; i<2; i++)
            {
                state[i] = new Motion { x = i==0 ? -1.75f : 1.75f, facing = 1, charges = 2 };
                trails[i].Clear();
                animators[i].Play(idleState[i],0,0);
                Present(i);
            }
        }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.tabKey.wasPressedThisFrame) selected = 1-selected;
                if (k.vKey.wasPressedThisFrame && training!=null) training.showWake=!training.showWake;
                if (k.hKey.wasPressedThisFrame) showHelp = !showHelp;
                if (k.rKey.wasPressedThisFrame) { ResetActors(); return; }
            }
            for (int i=0; i<2; i++)
            {
                bool main = i==selected;
                int dir=0;
                bool press=false, hold=false, dash=false;
                if (k!=null)
                {
                    dir = ((main ? k.rightArrowKey : k.lKey).isPressed ? 1:0)
                        - ((main ? k.leftArrowKey : k.jKey).isPressed ? 1:0);
                    var key=main ? k.spaceKey : k.iKey;
                    press=key.wasPressedThisFrame;
                    hold=key.isPressed;
                    dash=(main ? k.shiftKey : k.uKey).wasPressedThisFrame;
                }
                bool attack=k!=null && (main?k.aKey:k.kKey).wasPressedThisFrame;
                float dt=Mathf.Min(Time.deltaTime,.05f);
                ref Motion m=ref state[i];
                if(training!=null){
                    if(m.dash<=0 && (dash && m.charges>0 || press && m.jumps<2)) training.Cancel(i);
                    if(training.Paused(i,dt,attack,dir))continue;
                    if(training.GroundedStrike(i)){
                        dir=0;
                        float step=training.Advance(i,dt);
                        m.x=Mathf.Clamp(m.x+m.facing*step,-Limit,Limit);
                    }
                }
                Step(i,dir,press,hold,dash,dt);
                training?.Tick(i,m.x,m.y,ref m.facing,m.dash>0,attack,dt);
            }
        }

        internal void Step(int i,int dir,bool press,bool hold,bool dash,float dt)
        {
            ref Motion m=ref state[i];
            bool wasAboveFloor=m.y>0;
            m.airTime+=dt;
            m.landing=Mathf.Max(0,m.landing-dt);
            if (m.charges<2 && (m.cooldown-=dt)<=0)
            {
                m.charges++;
                m.cooldown+=Recharge;
            }
            if (m.dash<=0)
            {
                if (dir!=0 && !(training?.Attacking(i)??false)) m.facing=dir;
                if (dash && m.charges>0)
                {
                    if (m.charges==2) m.cooldown=Recharge;
                    m.charges--;
                    trails[i].Start(training?.CurrentBody(i) ?? actors[i].sprite, actors[i].transform.position, m.facing, m.y<=0);
                    m.dash=DashTime;
                    m.airTime=.25f;
                    m.landing=0;
                    m.vy=0;
                }
                else if (press && m.jumps<2)
                {
                    m.vy=jump;
                    m.jumps++;
                    m.airTime=m.landing=0;
                }
            }
            float burst=Mathf.Min(m.dash,dt);
            float elapsed=DashTime-m.dash;
            float tick=dt;
            m.dash-=burst;
            if(m.dash<.00001f)m.dash=0;
            dt-=burst;
            float oldX=m.x;
            // Front-load the dash burst while preserving the total distance.
            float distance=burst*(1.55f-.55f*(2*elapsed+burst)/DashTime);
            m.x=Mathf.Clamp(m.x+m.facing*dashSpeed*distance+dir*speed*dt,-Limit,Limit);
            if (!hold && m.vy>0) m.vy=Mathf.Min(m.vy,jump*.5f);
            m.vy-=gravity*dt;
            m.y+=m.vy*dt;
            if (m.y<=0)
            {
                if (wasAboveFloor) m.landing=2f/12;
                m.y=m.vy=0;
                m.jumps=0;
            }
            float dashSample=burst>0 ? (elapsed+burst*.5f)/DashTime : -1;
            Present(i, m.x!=oldX && dir!=0 && burst==0, dashSample);
            trails[i].Tick(tick,burst>0,actors[i].transform.position);
        }

        void Present(int i, bool moving=false, float dashSample=-1)
        {
            Motion m=state[i];
            var actor=actors[i];
            actor.transform.position=new Vector3(Mathf.Round(m.x*32)/32,Floor+Mathf.Round(m.y*32)/32,0);
            actor.flipX=m.facing<0;
            actor.sortingOrder=i==selected ? 3:2;
            var animator=animators[i];
            // Follow vertical velocity, so variable-height jumps and late air jumps
            // do not wait for a fixed clip or delay landing and movement inputs.
            int pose=0;
            if (dashSample>=0) pose=Dash;
            else if (m.y>0)
            {
                if (m.jumps==2 && m.airTime<.25f && m.dash<=0) pose=DoubleJump;
                else if (m.vy>1.65f) pose=Rise;
                else pose=m.vy < -1.65f ? Fall : Apex;
            }
            else if (m.landing>0 && !moving) pose=Land;
            if (moving) state[i].landing=0;
            animator.SetBool(Running,pose==0 && moving);
            // Sample the movement interval directly, including its last partial step.
            if (pose==Dash)
            {
                animator.speed=0;
                animator.Play(Dash,0,dashSample);
                airState[i]=Dash;
            }
            else if (pose!=airState[i])
            {
                animator.Play(pose!=0 ? pose : moving ? Run : idleState[i],0,0);
                airState[i]=pose;
            }
            if(pose!=Dash) animator.speed=pose==0 && moving ? speed/5f : 1;
            bool overlap=Mathf.Abs(state[0].x-state[1].x)<.55f;
            markers[i].localPosition=new Vector3(overlap ? (i==0 ? -.22f:.22f):0,MarkerHeight,0);
        }

        void LateUpdate()
        {
            training?.Sync();
            // Keep a 16:9 playfield without cropping either end of the floor.
            float ratio=(float)Screen.width/Mathf.Max(1,Screen.height)*9/16;
            view.rect=ratio>1 ? new Rect((1-1/ratio)/2,0,1/ratio,1) : new Rect(0,(1-ratio)/2,1,ratio);
        }

        void OnGUI()
        {
            if (!showHelp) return;
            var area=view.pixelRect;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(area.x,area.y,0),Quaternion.identity,Vector3.one*(area.width/900));
            GUI.Box(new Rect(12,10,876,32),"");
            string main=selected==0 ? "1P Gangrim" : "2P Ihyeon";
            GUI.Label(new Rect(24,16,854,24),$"{main}   Arrows / Space / Shift / A     |     Other   J L / I / U / K     |     Tab  Swap     R  Reset     H  Hide      |      Dash   1P {state[0].charges}/2    2P {state[1].charges}/2");
            training?.Hints(selected,view);
            GUI.matrix=old;
        }
        void OnDestroy() => training?.Dispose();
    }
}
