using Fusion;
using Baekgyurok.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground : NetworkBehaviour
    {
        public SpriteRenderer[] actors;
        public const float MarkerHeight = 56f / 32f + .22f;
        public Transform[] markers;
        public Camera view;
        public Sprite[] dashSmoke;
        public Sprite[] dashDust;
        public Texture2D[] hwando,drawCut,windStrike,flameRush;
        public Texture2D[] yukmo;
        public Texture2D[] jukjang,mokgung,hosinbu,eunjangdo;
        HwandoTraining training;
        public float speed = 5, jump = 9, gravity = 26, dashSpeed = 14;
        float Floor => village ? -109f/32 : -3.25f;
        internal const float Limit = 8.6f;
        public const float DashTime = .2f;
        const float Recharge = 1.5f;
        public struct Motion : INetworkStruct
        {
            public float x, y, vy, dash, cooldown, airTime, landing;
            public int jumps, charges, facing, dashCount;
            public NetworkBool moving;
            public float dashSample;
            public HwandoTraining.Combat combat;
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
        Transform runtimeRoot;
        void Awake() { BuildRuntime(); if(village) BindVillage(); }

        void BuildRuntime()
        {
            runtimeRoot=new GameObject("Training runtime").transform;
            runtimeRoot.SetParent(transform,false);
            if(hwando?.Length==2 && hwando[0] && hwando[1])
                training=new HwandoTraining(runtimeRoot,actors,hwando,Floor,yukmo,jukjang,mokgung,hosinbu,eunjangdo,drawCut,windStrike,flameRush);
            for (int i=0; i<2; i++)
            {
                animators[i]=actors[i].GetComponent<Animator>();
                trails[i]=new DashTrail(runtimeRoot,actors[i],dashSmoke,dashDust);
                idleState[i]=Animator.StringToHash("Base Layer."+actors[i].name+"Idle");
            }
        }
#if UNITY_EDITOR
        // Unity restores these value fields across a script reload, but skips Awake
        // and discards the non-serializable renderer pools and readonly caches.
        Vector4 savedPickups;
        Vector2 savedSpears,savedBows,savedCharms,savedKnives;
        Vector2Int savedWeapons;
        bool savedLocal;

        void BeforeReload()
        {
            if(!this || !runtimeRoot)return;
            savedLocal=!online && training!=null;
            if(savedLocal){
                savedWeapons=new Vector2Int(training.combat[0].weapon,training.combat[1].weapon);
                savedPickups=training.pickupPositions;
                savedSpears=training.spearPositions;
                savedBows=training.bowPositions;
                savedCharms=training.charmPositions;
                savedKnives=training.knifePositions;
            }
            runtimeRoot.gameObject.SetActive(false);
            training?.Dispose();
            training=null;
            Destroy(runtimeRoot.gameObject);
        }

        void OnEnable()
        {
            if(!Application.isPlaying)return;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload-=BeforeReload;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload+=BeforeReload;
            if(animators[0])return;
            BuildRuntime();
            if(village){BindVillage();return;}
            if(online)return; // Fusion supplies the authoritative state in Restore.
            if(savedLocal && training!=null){
                training.pickupPositions=savedPickups;
                training.spearPositions=savedSpears;
                training.bowPositions=savedBows;
                training.charmPositions=savedCharms;
                training.knifePositions=savedKnives;
            }
            for(int i=0;i<2;i++){
                var m=Initial(i);
                var actor=actors[i];
                m.x=actor.transform.position.x;
                m.y=Mathf.Max(0,actor.transform.position.y-Floor);
                m.facing=actor.flipX?-1:1;
                if(savedLocal)training.Equip(ref m.combat,savedWeapons[i]);
                state[i]=m;
                if(training!=null)training.combat[i]=m.combat;
            }
            DrawActors();
        }
#endif
        [Networked] public Motion Gangrim { get; set; }
        [Networked] public Motion Ihyeon { get; set; }
        [Networked] public PlayerRef Guest { get; set; }
        [Networked] public HwandoTraining.Impact LeftHit { get; set; }
        [Networked] public HwandoTraining.Impact RightHit { get; set; }

        // 늦게 참가한 사자에게도 모형별 체력과 상태 시간 복원
        [Networked] public MonsterState LeftModel { get; set; }
        [Networked] public MonsterState RightModel { get; set; }

        [Networked] public Vector4 PickupPositions { get; set; }
        [Networked] public Vector2 SpearPositions { get; set; }
        [Networked] public Vector2 BowPositions { get; set; }
        [Networked] public Vector2 CharmPositions { get; set; }
        [Networked] public Vector2 KnifePositions { get; set; }

        int selected;
        bool showHelp = true;
        bool visit, returning;
        GUIStyle yardStyle;
        static readonly string[] WeaponTitles={"환도","육모방망이","죽장","목궁","호신부","은장도"};
        bool online;
        PlayerRef displayedGuest;
        float guestNoticeUntil;
        Font noticeFont;
        GUIStyle noticeStyle;
        readonly int[] shownDash = new int[2];

        // 새 훈련에서 개인별 체력과 게이지 초기화
        private Motion Initial(int i) => new Motion {
            x=i==0 ? -1.75f : 1.75f, facing=1, charges=2, dashSample=-1,
            combat=InitialCombat(i)
        };

        // 참가 전 빈 슬롯과 독립 실행에서는 미수련 기본값 사용
        private HwandoTraining.Combat InitialCombat(int i)
        {
            // 동작과 쿨타임 초기화
            var combat = HwandoTraining.Combat.Empty;
            if (training == null) return combat;

            // 호스트가 승인한 개인별 수련 복원
            var room = RoomSession.Current;

            // 실제 참가자가 있는 경우에만 해당 토큰 참조
            var levels = online && room && (i == 0 || Guest != PlayerRef.None)
                ? room.TrainingFor(i == 0 ? Runner.LocalPlayer : Guest) : default;
            combat.fighter = FighterState.Create(training.Database, levels, i + 1);
            return combat;
        }


        void Start()
        {
            online=online || RoomSession.Current;
            if(village)return;
            var arrival=TrainingRoute.Arrive(false,out int slot,out _);
            visit=pavilion || gameObject.scene.path==TrainingRoute.Yard;
            if (!online){
                selected=slot;
                ResetActors();
                if(visit && arrival==TrainingRoute.Arrival.Story && training!=null)BeginLesson();
            }
            else if (!Object || !Object.IsValid) actors[1].gameObject.SetActive(false);
        }

        public override void Spawned()
        {
            online=true;
            selected=HasStateAuthority ? 0 : 1;
            if (HasStateAuthority)
            {
                Gangrim=Initial(0);
                Ihyeon=Initial(1);
                PickupPositions=HwandoTraining.InitialPickups;
                SpearPositions=HwandoTraining.InitialSpears;
                BowPositions=HwandoTraining.InitialBows;
                CharmPositions=HwandoTraining.InitialCharms;
                KnifePositions=HwandoTraining.InitialKnives;
                if ((pavilion || gameObject.scene.path == TrainingRoute.Yard) && RoomSession.Current && RoomSession.Current.StartYardLesson)
                {
                    RoomSession.Current.StartYardLesson = false;
                    Stage = (int)Lesson.Pass;
                }
            }
            else
            {
                Runner.SetIsSimulated(Object,true);
                if (pavilion || gameObject.scene.path == TrainingRoute.Yard || village) RPC_YardReady();
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (HasStateAuthority)
            {
                var other=PlayerRef.None;
                foreach (var player in Runner.ActivePlayers)
                    if (player!=Runner.LocalPlayer) other=player;
                if (Guest!=other)
                {
                    if ((Stage != 0 || village) && Guest != PlayerRef.None)
                    {
                        InterruptLesson();
                        return;
                    }
                    Guest=other;
                    if (LeftHit.attacker == 1) LeftHit = default;
                    if (RightHit.attacker == 1) RightHit = default;
                    Ihyeon=Initial(1);
                }
            }
            // Rebuild the working state on prediction and resimulation. Resolve a
            // contested pickup in host-first order, then replicate the winning slot.
            Restore();
            training.Predicting = !HasStateAuthority;
            float dt=Runner.DeltaTime;
            if(village){NetworkBattle(dt);return;}
            if (Stage != 0)
            {
                if (!HasStateAuthority) return;
                TickLesson(dt);
                Gangrim=state[0];
                Ihyeon=state[1];
                PublishTraining();
                return;
            }
            AgeImpacts(dt);
            if (HasStateAuthority)
            {
                Runner.TryGetInputForPlayer(Runner.LocalPlayer,out PlayerCommand host);
                if (host.Reset || host.ChangeModel)
                {
                    LeftModel = RightModel = training.ResetModel(host.ChangeModel);
                    Gangrim=Initial(0);
                    Ihyeon=Initial(1);
                    PickupPositions=HwandoTraining.InitialPickups;
                    SpearPositions=HwandoTraining.InitialSpears;
                    BowPositions=HwandoTraining.InitialBows;
                    CharmPositions=HwandoTraining.InitialCharms;
                    KnifePositions=HwandoTraining.InitialKnives;
                    LeftHit=RightHit=default;
                    return;
                }
                Simulate(0,host,dt);
                Gangrim=state[0];
            }
            if (Guest!=PlayerRef.None && (HasStateAuthority || Guest==Runner.LocalPlayer))
            {
                Runner.TryGetInputForPlayer(Guest,out PlayerCommand guest);
                Simulate(1,guest,dt);
                Ihyeon=state[1];
            }
            // A ward cast by the guest can also change the host's shield this tick.
            if(HasStateAuthority){
                state[0].combat=training.combat[0];
                Gangrim=state[0];
            }
            // 공유 장비와 피격 결과는 호스트만 확정
            if (HasStateAuthority) PublishTraining();
        }

        void PublishTraining()
        {
            PickupPositions=training.pickupPositions;
            SpearPositions=training.spearPositions;
            BowPositions=training.bowPositions;
            CharmPositions=training.charmPositions;
            KnifePositions=training.knifePositions;
            LeftHit=training.impacts[0];
            RightHit=training.impacts[1];
            LeftModel=training.Models[0];
            RightModel=training.Models[1];
        }

        void Restore()
        {
            state[0]=Gangrim;
            state[1]=Ihyeon;
            for (int i=0;i<2;i++) training.combat[i]=state[i].combat;
            training.pickupPositions=PickupPositions;
            training.spearPositions=SpearPositions;
            training.bowPositions=BowPositions;
            training.charmPositions=CharmPositions;
            training.knifePositions=KnifePositions;
            training.impacts[0]=LeftHit;
            training.impacts[1]=RightHit;
            training.Models[0]=LeftModel;
            training.Models[1]=RightModel;
        }

        public override void Render()
        {
            Restore();
            if(village){fight=SharedFight;return;}
            if (displayedGuest!=Guest)
            {
                guestNoticeUntil=HasStateAuthority && Guest==PlayerRef.None ? Time.unscaledTime+4 : 0;
                displayedGuest=Guest;
                trails[1].Clear();
                shownDash[1]=0;
            }
            actors[1].gameObject.SetActive(Guest!=PlayerRef.None);
            if (!HasStateAuthority) ReadLesson();
            DrawActors();
        }

        public void ResetActors()
        {
            if (online) return;
            training?.ClearTrails();
            training?.ResetModel(false);
            if(training!=null)training.showWake=true;
            if(training!=null) training.pickupPositions=HwandoTraining.InitialPickups;
            if(training!=null) training.spearPositions=HwandoTraining.InitialSpears;
            if(training!=null) training.bowPositions=HwandoTraining.InitialBows;
            if(training!=null) training.charmPositions=HwandoTraining.InitialCharms;
            if(training!=null) training.knifePositions=HwandoTraining.InitialKnives;
            for (int i=0; i<2; i++)
            {
                state[i]=Initial(i);
                if(training!=null){
                    training.combat[i]=state[i].combat;
                    training.impacts[i]=default;
                }
                shownDash[i]=0;
                trails[i].Clear();
                animators[i].Play(idleState[i],0,0);
            }
            DrawActors();
        }

        void AgeImpacts(float dt)
        {
            if(training==null)return;
            for(int i=0;i<2;i++)
            {
                training.impacts[i].flash=Mathf.Max(0,training.impacts[i].flash-dt);
                if (!training.Predicting) training.Models[i].Advance(dt);
            }
        }

        void Update()
        {
            var k=Keyboard.current;
            if (online && k != null && k.escapeKey.wasPressedThisFrame && RoomSession.Current)
                RoomSession.Current.Leave();
            if(village)
            {
                if(returning)return;
                if(fight.joint.step==JointStep.Finish && fight.endTime>=SummonsStart+SummonsEnd)
                {
                    if(online && (!Object || !Object.IsValid || !HasStateAuthority || !Runner || !Runner.IsRunning))return;
                    if(!online && RoomSession.Current)return;
                    returning=TrainingRoute.EnterCourt(online?Runner:null);
                    return;
                }
                if(k!=null && k.vKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.altKey.isPressed)
                    training.showWake=!training.showWake;
                if(k!=null && k.f8Key.wasPressedThisFrame)
                    impactShake=impactShake>.5f?.5f:impactShake>0?0:1;
                if(!online)LocalBattle(k);
                return;
            }
            if(returning)return;
            float dt=Mathf.Min(Time.deltaTime,.05f);
            if(online && Object && Object.IsValid && Stage!=0){
                if((Solo||Sparring)&&selected==GuideActor)CaptureGuideKey(k);
                return;
            }
            if(!online && lesson!=Lesson.Free && DirectLesson(dt,k))return;
            if(k!=null){
                if(visit && lesson==Lesson.Free && k.eKey.wasPressedThisFrame && (!online || (Object && Object.IsValid && HasStateAuthority))){
                    returning=TrainingRoute.Travel(true,selected,online?Runner:null);
                    if(village)
            {
                if(k!=null && k.vKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.altKey.isPressed)
                    training.showWake=!training.showWake;
                if(k!=null && k.f8Key.wasPressedThisFrame)
                    impactShake=impactShake>.5f?.5f:impactShake>0?0:1;
                if(!online)LocalBattle(k);
                return;
            }
            if(returning)return;
                }
                if(k.vKey.wasPressedThisFrame && !k.ctrlKey.isPressed && !k.altKey.isPressed && training!=null) training.showWake=!training.showWake;
                if(k.hKey.wasPressedThisFrame) showHelp=!showHelp;
            }
            if(online)return;
            if(k!=null && k.tabKey.wasPressedThisFrame && lesson==Lesson.Free)selected=1-selected;
            if(k!=null && lesson==Lesson.Free && k.rKey.wasPressedThisFrame){ ResetActors(); return; }
            if(k!=null && lesson==Lesson.Free && k.mKey.wasPressedThisFrame){ training?.ResetModel(true); ResetActors(); return; }
            AgeImpacts(dt);
            var chiefBefore=state[0];
            if(Sparring)BeforeBout(dt);
            for(int i=Solo?1:0;i<2;i++){
                bool main=i==selected;
                PlayerCommand input=default;
                if(k!=null){
                    input.Direction=((main?k.rightArrowKey:k.lKey).isPressed?1:0)
                        -((main?k.leftArrowKey:k.jKey).isPressed?1:0);
                    var key=main?k.spaceKey:k.iKey;
                    input.Jump=key.wasPressedThisFrame;
                    input.Hold=key.isPressed;
                    input.Dash=(main?k.shiftKey:k.uKey).wasPressedThisFrame;
                    input.Drop=lesson==Lesson.Free && main && k.bKey.wasPressedThisFrame;
                    input.Skill=(!Solo||lesson==Lesson.Skill) && (main?k.sKey:k.oKey).wasPressedThisFrame;
                    input.Attack=(main?k.aKey:k.kKey).wasPressedThisFrame;
                }
                var before=state[i];
                if(Sparring)GuideBout(i,ref input);
                if(pending!=Lesson.Free && i==selected)input=default;
                Simulate(i,input,dt);
                if(Solo)CheckLesson(before);
            }
            if(Sparring)ResolveBout(chiefBefore);
            DrawActors();
        }

        void Simulate(int i,PlayerCommand input,float dt)
        {
            StepMotion(ref state[i], training, i, input, dt, speed, jump, gravity, dashSpeed);
        }


        // 훈련장과 단독 테스트 씬에서 공유하는 이동 및 무기 처리
        internal static void StepMotion(ref Motion m, HwandoTraining training, int i, PlayerCommand input,
            float dt, float speed, float jump, float gravity, float dashSpeed)
        {
            if (training != null && m.combat.fighter.Down) return;
            int dir=Mathf.Clamp(input.Direction,-1,1);
            bool press=input.Jump,hold=input.Hold,dash=input.Dash,attack=input.Attack;
            if(training!=null){
                if(input.Drop && m.y==0 && m.dash<=0){
                    training.Drop(i,m.x);
                    attack=false;
                }
                if(training.Attacking(i)){
                    press=false;
                    if(dash && m.dash<=0 && m.charges>0)training.Cancel(i);
                }
                if(training.Paused(i,dt,attack,dir)){
                    m.combat=training.combat[i];
                    return;
                }
                if(training.StepSkill(i,input.Skill && !input.Drop && !dash && !press && m.dash<=0,
                    dir,ref m.facing,ref m.x,Limit,dt,m.y)){
                    dir=0;
                    dash=press=attack=false;
                    if(training.PoisonVolley(i)){
                        hold=true;
                        if(training.combat[i].clock<=dt){
                            m.vy=7.7f;
                            m.jumps=Mathf.Max(1,m.jumps);
                            m.airTime=m.landing=0;
                        }
                    }
                    if(m.y>0 && training.WindStrike(i))m.vy=Mathf.Min(m.vy,-24f);
                }
                if(training.Diving(i)){
                    dir=0;
                    m.vy=training.DiveVelocity(i);
                }
                if(training.GroundedStrike(i)){
                    dir=0;
                    m.x=Mathf.Clamp(m.x+m.facing*training.Advance(i,dt),-Limit,Limit);
                }
            }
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
            float tick=dt;
            m.dash-=burst;
            if(m.dash<.00001f)m.dash=0;
            dt-=burst;
            float oldX=m.x;
            // Front-load the dash burst while preserving the total distance.
            float distance=burst*(1.55f-.55f*(2*elapsed+burst)/DashTime);
            // 경공은 일반 이동에 적용하고 대시 거리 유지
            float movement = training != null ? m.combat.fighter.MoveSpeedPercent / 100f : 1f;
            m.x=Mathf.Clamp(m.x+m.facing*dashSpeed*distance+dir*speed*movement*dt,-Limit,Limit);
            if (!hold && m.vy>0) m.vy=Mathf.Min(m.vy,jump*.5f);
            if(m.y>0 && training!=null && (training.DrawGlide(i) || training.FlameGlide(i) || training.WardGlide(i) || training.BoltGlide(i)))m.vy=0;
            else m.vy-=gravity*dt;
            m.y+=m.vy*dt;
            if (m.y<=0)
            {
                if (wasAboveFloor) m.landing=2f/12;
                m.y=m.vy=0;
                m.jumps=0;
            }
            m.dashSample=burst>0 ? (elapsed+burst*.5f)/DashTime : -1;
            m.moving=m.x!=oldX && dir!=0 && burst==0;
            if(m.moving)m.landing=0;
            if(training!=null){
                training.Tick(i,m.x,m.y,ref m.facing,m.dash>0,attack,tick);
                m.combat=training.combat[i];
            }
        }

        void DrawActors()
        {
            for(int i=0;i<2;i++){
                var m=state[i];
                if(actors[i].gameObject.activeSelf){
                    if(shownDash[i]!=m.dashCount && m.dashSample>=0)
                        trails[i].Start(training?.CurrentBody(i) ?? actors[i].sprite,actors[i].transform.position,m.facing,m.y<=0);
                    if(m.dashCount==0 && shownDash[i]!=0)trails[i].Clear();
                    shownDash[i]=m.dashCount;
                    Present(i,m.moving,m.dashSample);
                    trails[i].Tick(Time.deltaTime,m.dashSample>=0,actors[i].transform.position,Fighting?ViewOpacity(i):1f);
                }
                training?.Present(i);
            }
        }

        void Present(int i, bool moving=false, float dashSample=-1)
        {
            Motion m=state[i];
            var actor=actors[i];
            actor.transform.position=new Vector3(Mathf.Round(m.x*32)/32,Floor+Mathf.Round(m.y*32)/32,0);
            actor.flipX=m.facing<0;
            actor.sortingOrder=i==selected ? 3:2;
            AnimateMotion(animators[i], ref airState[i], idleState[i], m, moving, dashSample, speed);
            bool overlap=actors[1].gameObject.activeSelf && Mathf.Abs(state[0].x-state[1].x)<.55f;
            markers[i].localPosition=new Vector3(overlap ? (i==0 ? -.22f:.22f):0,MarkerHeight,0);
        }


        // 무장 프레임의 기준이 되는 이동 애니메이션
        internal static void AnimateMotion(Animator animator, ref int airPose, int idlePose,
            Motion m, bool moving, float dashSample, float speed)
        {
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
            // Sample the movement interval directly, including its last partial step.
            if (pose==Dash)
            {
                animator.speed=0;
                animator.Play(Dash,0,dashSample);
                airPose=Dash;
            }
            else if (pose!=airPose)
            {
                animator.Play(pose!=0 ? pose : moving ? Run : idlePose,0,0);
                airPose=pose;
            }
            if(pose!=Dash) animator.speed=pose==0 && moving ? speed/5f : 1;
        }

        Vector3 appliedKick;
        void OnDisable(){
            HideSealShell();
            HideStormDepth();
            sealImpact?.Stop();
            if(village)StopCombatAudio();
            if(view)view.transform.position-=appliedKick;
            appliedKick=Vector3.zero;
        }

        void LateUpdate()
        {
            if(village)return;
            training?.Sync();
            training?.RenderTrails(Time.deltaTime);
            if(visit){
                FrameYard();
            }
            var kick=training?.ImpactKick()??Vector3.zero;
            view.transform.position+=kick-appliedKick;
            appliedKick=kick;
            // Keep a 16:9 playfield without cropping either end of the floor.
            float ratio=(float)Screen.width/Mathf.Max(1,Screen.height)*9/16;
            view.rect=ratio>1 ? new Rect((1-1/ratio)/2,0,1/ratio,1) : new Rect(0,(1-ratio)/2,1,ratio);
        }

        void DrawYard(Rect area)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(yardStyle==null){
                noticeFont=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Apple SD Gothic Neo","Noto Sans CJK KR"},24);
                yardStyle=new GUIStyle(GUIStyle.none){font=noticeFont,alignment=TextAnchor.MiddleCenter};
            }
            float scale=area.width/640f;
            var previous=GUI.color;
            var gold=new Color(1,.76f,.43f);
            var paper=new Color(1,.93f,.81f);
            void Fill(float x,float y,float w,float h,Color tint){
                GUI.color=tint;
                GUI.DrawTexture(new Rect(x*scale,y*scale,w*scale,h*scale),Texture2D.whiteTexture);
            }
            void Label(float x,float y,float width,string text,int size,Color tint){
                GUI.color=Color.white;
                yardStyle.normal.textColor=tint;
                yardStyle.fontSize=Mathf.Max(9,Mathf.RoundToInt(scale*size));
                GUI.Label(new Rect(x*scale,y*scale,width*scale,22*scale),text,yardStyle);
            }
            GUI.BeginGroup(new Rect(area.x,Screen.height-area.yMax,area.width,area.height));
            if(lesson!=Lesson.Free){
                DrawLesson(Fill,Label);
            }else if(showHelp){
                var shade=new Color(.06f,.035f,.09f,.86f);
                var combat=state[selected].combat;
                int weapon=combat.weapon;
                string name=selected==0?"강림":"이현";
                string equipment=weapon>0?WeaponTitles[(weapon-1)/2]:"맨손";
                Fill(9,9,149,23,shade);
                Fill(9,9,2,23,gold);
                Label(9,9,149,$"훈련장   ·   {name}   /   {equipment}",10,paper);
                Fill(478,9,153,23,shade);
                Label(478,9,153,online && selected==1?"방장이 본부 복귀 가능":online?"[E] 함께 본부로 복귀":"[E] 저승본부로 복귀",10,gold);
                Fill(55,327,530,23,shade);
                float cooldown=combat.hwando?combat.drawCooldown:combat.club?combat.windCooldown:
                    combat.spear?combat.flameCooldown:combat.bow?combat.volleyCooldown:
                    combat.charm?combat.wardCooldown:combat.boltCooldown;
                string skill=cooldown>0?$"고유기 {cooldown:0.0}초":"고유기";
                string action=weapon>0?$"A 공격   S {skill}   B 내려놓기":"무기 앞에서 A 장착";
                Label(55,327,530,"← → 이동   Space 점프 ×2   Shift 대시   "+action+(online?"":"   Tab 교대")+"   H 숨기기",10,paper);
            }
            GUI.EndGroup();
            GUI.color=previous;
        }

        void OnGUI()
        {
            if(village){BattleNotice();return;}
            if(visit){DrawYard(view.pixelRect);return;}
            if (!showHelp) return;
            var area=view.pixelRect;
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.TRS(new Vector3(area.x,area.y,0),Quaternion.identity,Vector3.one*(area.width/900));
            GUI.Box(new Rect(12,10,876,32),"");
            if(online){
                var room=RoomSession.Current;
                if(room){
                    if(GUI.Button(new Rect(16,13,155,26),$"ROOM  {room.Code}  [Copy]"))
                        GUIUtility.systemCopyBuffer=room.Code;
                    string role=room.Host?"Host / Gangrim":"Guest / Ihyeon";
                    string reset=room.Host?"R Reset    ":"";
                    GUI.Label(new Rect(180,16,700,24),$"{role}   {(actors[1].gameObject.activeSelf?2:1)}/2    |    Arrows    Space Jump    Shift Dash {state[selected].charges}/2    |    {reset}H Hide    Esc Leave");
                    if(Time.unscaledTime<guestNoticeUntil){
                        if(noticeStyle==null){
                            noticeFont=Font.CreateDynamicFontFromOSFont(
                                new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" },18);
                            noticeStyle=new GUIStyle(GUI.skin.box){
                                font=noticeFont,fontSize=18,alignment=TextAnchor.MiddleCenter
                            };
                            noticeStyle.normal.textColor=Color.white;
                        }
                        GUI.Box(new Rect(290,78,320,40),"게스트가 방을 나갔습니다.",noticeStyle);
                    }
                    training?.Hints(selected,view,state,true);
                }
                GUI.matrix=old;
                return;
            }
            string main=selected==0 ? "1P Gangrim" : "2P Ihyeon";
            GUI.Label(new Rect(24,16,854,24),$"{main}   Arrows / Space / Shift / A     |     Other   J L / I / U / K     |     Tab  Swap     R  Reset     H  Hide      |      Dash   1P {state[0].charges}/2    2P {state[1].charges}/2");
            training?.Hints(selected,view,state);
            GUI.matrix=old;
        }
        void OnDestroy()
        {
            foreach(var frame in prayerGust)if(frame)Destroy(frame);
            if(prayerWindSheet)Destroy(prayerWindSheet);
            if(sealMaterial)Destroy(sealMaterial);
            sealImpact?.Dispose();
            jointLight?.Dispose();
            if(edictInk)Destroy(edictInk);
            if(titleInkMaterial)Destroy(titleInkMaterial);
            if(stormArc)Destroy(stormArc);
            if(stormBlade)Destroy(stormBlade);
            if(jointShade)Destroy(jointShade.sprite);
            if(jointHud)Destroy(jointHud.sprite);
            if(jointCanvas)Destroy(jointCanvas);
            foreach(var frame in escortFrames)if(frame)Destroy(frame);
            if(courtTitle)Destroy(courtTitle.sprite);
            foreach(var pose in prayer)if(pose)Destroy(pose);
            foreach(var pose in brace)if(pose)Destroy(pose);
            foreach(var pose in briefing)if(pose)Destroy(pose);
            foreach(var pose in stoneCast)if(pose)Destroy(pose);
            foreach(var pose in strideCast)if(pose)Destroy(pose);
            foreach(var frame in chargeWater)if(frame)Destroy(frame);
            foreach(var frame in chargeDust)if(frame)Destroy(frame);
            foreach(var pose in stormReady)if(pose)Destroy(pose);
            foreach(var sprite in spellFrames)if(sprite)Destroy(sprite);
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload-=BeforeReload;
#endif
            training?.Dispose();
            feedback?.Dispose();
            DisposeReport();
            if(noticeFont)Destroy(noticeFont);
        }
    }
}
