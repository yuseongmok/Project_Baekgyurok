using UnityEngine;
using Fusion;

namespace Baekgyurok.Playground
{

    public sealed class IdlePlayground : NetworkBehaviour
    {
        public SpriteRenderer[] actorPrefabs;
        readonly SpriteRenderer[] actors = new SpriteRenderer[2];
        readonly Transform[] markers = new Transform[2];
        readonly GameObject[] roots = new GameObject[2];
        PlayerRef displayedGuest;
        float guestNoticeUntil;
        Font noticeFont;
        GUIStyle noticeStyle;
        string GuestNotice => Time.unscaledTime < guestNoticeUntil ? "게스트가 방을 나갔습니다." : null;
        public Camera view;
        public Sprite[] dashSmoke;
        public Sprite[] dashDust;
        public float speed = 5, jump = 9, gravity = 26, dashSpeed = 14;
        const float Floor = -3.25f;
        const float Limit = 8.6f;
        public const float DashTime = .2f;
        const float Recharge = 1.5f;
        public struct Motion : INetworkStruct
        {
            public float x, y, vy, dash, cooldown, airTime, landing;
            public int jumps, charges, facing, dashCount, direction;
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
        // Keep presentation outside simulation so Fusion rollback cannot duplicate instances.
        void CreateActor(int i)
        {
            var prefab = actorPrefabs[i];
            var root = roots[i] = new GameObject(i == 0 ? "Host" : "Guest");
            root.transform.SetParent(transform, false);
            var actor = actors[i] = Instantiate(prefab, root.transform);
            actor.name = prefab.name;
            markers[i] = actor.transform.Find(i == 0 ? "P1" : "P2");
            animators[i] = actor.GetComponent<Animator>();
            trails[i] = new DashTrail(root.transform, actor, dashSmoke, dashDust);
            idleState[i] = Animator.StringToHash("Base Layer." + prefab.name + "Idle");
            airState[i] = 0;
            Present(i);
        }

        void RemoveActor(int i)
        {
            if (!roots[i]) return;
            roots[i].SetActive(false);
            Destroy(roots[i]);
            roots[i] = null;
            actors[i] = null;
            markers[i] = null;
            animators[i] = null;
            trails[i] = null;
        }

        void SyncGuest()
        {
            if (displayedGuest == Guest) return;
            guestNoticeUntil = HasStateAuthority && displayedGuest != PlayerRef.None && Guest == PlayerRef.None
                ? Time.unscaledTime + 4f : 0f;
            RemoveActor(1);
            displayedGuest = Guest;
            if (displayedGuest != PlayerRef.None) CreateActor(1);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            RemoveActor(0);
            RemoveActor(1);
            displayedGuest = PlayerRef.None;
            guestNoticeUntil = 0f;
            if (noticeFont) Destroy(noticeFont);
            noticeStyle = null;
        }
        [Networked] public Motion Gangrim { get; set; }
        [Networked] public Motion Ihyeon { get; set; }
        [Networked] public PlayerRef Guest { get; set; }
        int selected;

        static Motion Initial(int index) => new Motion
        {
            x = index == 0 ? -1.75f : 1.75f, facing = 1, charges = 2
        };

        public override void Spawned()
        {
            selected = HasStateAuthority ? 0 : 1;
            if (HasStateAuthority)
            {
                Gangrim = Initial(0);
                Ihyeon = Initial(1);
            }
            else Runner.SetIsSimulated(Object, true);
            state[0] = Gangrim;
            state[1] = Ihyeon;
            displayedGuest = PlayerRef.None;
            CreateActor(0);
            SyncGuest();
        }

        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority)
            {
                var other = PlayerRef.None;
                foreach (var player in Runner.ActivePlayers)
                    if (player != Runner.LocalPlayer) other = player;
                if (Guest != other)
                {
                    Guest = other;
                    Ihyeon = Initial(1);
                }
                Gangrim = Simulate(Gangrim, Runner.LocalPlayer);
            }
            // The guest predicts only their own motion. The host supplies both authoritative states.
            if (Guest != PlayerRef.None && (HasStateAuthority || Guest == Runner.LocalPlayer))
                Ihyeon = Simulate(Ihyeon, Guest);
        }

        Motion Simulate(Motion m, PlayerRef player)
        {
            Runner.TryGetInputForPlayer(player, out PlayerCommand input);
            int dir = Mathf.Clamp(input.Direction, -1, 1);
            float dt = Runner.DeltaTime;
            bool press = input.Jump, hold = input.Hold, dash = input.Dash;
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
                if (dir!=0) m.facing=dir;
                if (dash && m.charges>0)
                {
                    if (m.charges==2) m.cooldown=Recharge;
                    m.charges--;
                    m.dashCount++;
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
            m.direction = m.x != oldX && burst == 0 ? dir : 0;
            if (m.direction != 0) m.landing = 0;
            return m;
        }

        public override void Render()
        {
            var previous0 = state[0];
            var previous1 = state[1];
            state[0] = Gangrim;
            state[1] = Ihyeon;
            SyncGuest();
            for (int i = 0; i < 2; i++)
            {
                if (!actors[i]) continue;
                var m = state[i];
                var previous = i == 0 ? previous0 : previous1;
                if (m.dashCount != previous.dashCount && m.dash > 0)
                    trails[i].Start(actors[i].sprite, actors[i].transform.position, m.facing, m.y <= 0);
                Present(i, m.direction != 0, m.dash > 0 ? 1 - m.dash / DashTime : -1);
                trails[i].Tick(Time.deltaTime, m.dash > 0, actors[i].transform.position);
            }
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

            animator.SetBool(Running,pose==0 && moving);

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
            if (markers[i])
            {
                bool overlap=actors[1] && Mathf.Abs(state[0].x-state[1].x)<.55f;
                markers[i].localPosition=new Vector3(overlap ? (i==0 ? -.22f:.22f):0,2.22f,0);
            }
        }

        void LateUpdate()
        {
            // Keep a 16:9 playfield without cropping either end of the floor.
            float ratio=(float)Screen.width/Mathf.Max(1,Screen.height)*9/16;
            view.rect=ratio>1 ? new Rect((1-1/ratio)/2,0,1/ratio,1) : new Rect(0,(1-ratio)/2,1,ratio);
        }

        void OnGUI()
        {
            var room = RoomSession.Current;
            if (!room) return;
            var area = view.pixelRect;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(area.x,area.y,0), Quaternion.identity, Vector3.one * (area.width / 960));
            GUI.Box(new Rect(12,10,936,40), "");
            if (GUI.Button(new Rect(20,16,170,28), $"ROOM   {room.Code}   [Copy]"))
                GUIUtility.systemCopyBuffer = room.Code;
            string role = room.Host ? "Host / Gangrim" : "Guest / Ihyeon";
            string players = Object && Object.IsValid && Guest != PlayerRef.None ? "2/2" : "1/2";
            GUI.Label(new Rect(204,20,740,26), $"{role}   {players}     |     Left / Right     Space  Jump     Shift  Dash  {state[selected].charges}/2     |     Esc  Leave");
            if (room.Host && GuestNotice != null)
            {
                if (noticeStyle == null)
                {
                    noticeFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 18);
                    noticeStyle = new GUIStyle(GUI.skin.box)
                    {
                        font = noticeFont, fontSize = 18, alignment = TextAnchor.MiddleCenter
                    };
                    noticeStyle.normal.textColor = Color.white;
                }
                GUI.Box(new Rect(320, 62, 320, 44), GuestNotice, noticeStyle);
            }
            GUI.matrix = old;
        }
    }
}
