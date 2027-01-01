using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed partial class HwandoTraining
    {
        // 0..31 attacks, 32..34 props, 35..38 recovery, 40..79 armed locomotion.
        // Extra space below both somersaults for the downward sword tip.
        public static int BottomPadding(int slot)=>slot>=72 && slot<80?24:16;
        public static readonly (string name,int count)[] Actions={
            ("Idle",7),("Run",8),("Rise",3),("Apex",2),("Fall",4),
            ("Land",2),("Dash",6),("DoubleJump",8)
        };
        static readonly float[] keyEnds={.085f,.19f,.26f,.35f,.50f,.68f,.84f,1};
        static readonly float[][] followTiming={
            null,
            new[]{.08f,.18f,.26f,.35f,.47f,.69f,.84f,1f},
            new[]{.09f,.20f,.30f,.37f,.49f,.74f,.89f,1f},
            new[]{.08f,.17f,.24f,.34f,.46f,.62f,.80f,1f}
        };
        static readonly int[] stepPixels={4,3,8};
        public float Advance(int i,float dt){
            if(UsingSkill(i) || !GroundedStrike(i))return 0;
            var f=combat[i];
            if(f.ranged || f.move==3)return 0;
            int distance=f.spear?spearSteps[f.move]:f.club?6:stepPixels[f.move];
            int Offset(float t)=>Mathf.RoundToInt(distance*Mathf.InverseLerp(f.club?.36f:f.spear?.24f:.17f,f.club?.51f:f.spear?.42f:.37f,t/f.Length));
            return (Offset(f.clock+dt*f.fighter.AttackSpeedPercent/100f)-Offset(f.clock))/32f;
        }
        // Animator updates the unarmed sprite after Update. Match its exact frame here.
        public void Sync(){
            for(int i=0;i<fighters.Length;i++){
                var f=fighters[i];
                if(!combat[i].armed || combat[i].move>=0 || !f.actor.gameObject.activeSelf)continue;
                var src=f.actor.sprite;
                if(!src)continue;
                if(!f.cache.TryGetValue(src,out int index)){
                    if(!f.motion.TryGetValue(src.name,out index))index=40;
                    f.cache[src]=index;
                }
                var armed=villageBattle && i==1 && combat[i].spear && index>=40 && index<47
                    ? villageSpearWatch[0] : f.Sheet(combat[i])[index];
                f.overlay.sprite=armed;
                f.overlay.enabled=f.actor.forceRenderingOff=true;
            }
        }

        sealed class Fighter
        {
            public PixelVoltTrail volt;
            public PixelFrostSeal frost;
            public PixelVenomTrail venom;
            public PixelSwordTrail steel;
            public PixelFireTrail fire;
            public PixelWindTrail gust;
            public readonly Sprite[] flame=new Sprite[FlameFrames*2];
            public readonly Sprite[] wind=new Sprite[WindFrames];
            public readonly Sprite[] draw=new Sprite[DrawFrames*2];
            public readonly Sprite[] frames=new Sprite[112];
            public readonly Sprite[] clubs=new Sprite[112];
            public readonly Sprite[] spears=new Sprite[112];
            public readonly Sprite[] bows=new Sprite[112];
            public readonly SpriteRenderer[] arrows=new SpriteRenderer[5];
            public readonly Sprite[] charms=new Sprite[112];
            public readonly SpriteRenderer[] papers=new SpriteRenderer[6];
            public readonly Sprite[] knives=new Sprite[112];
            public readonly SpriteRenderer[] blades=new SpriteRenderer[8];
            public Sprite[] Sheet(Combat c)=>c.knife?knives:c.charm?charms:c.bow?bows:c.spear?spears:c.club?clubs:frames;
            public readonly System.Collections.Generic.Dictionary<string,int> motion=new();
            public readonly System.Collections.Generic.Dictionary<Sprite,int> cache=new();
            public SpriteRenderer actor,overlay;
        }
        // All mutable gameplay data is restored from Fusion before each simulation tick.
        public struct Arrow : INetworkStruct
        {
            public float x,y,slope;
            public int dir;
        }
        public struct Combat : INetworkStruct
        {
            // 개인별로 복제되는 전투 능력치와 사용 중인 장비
            public Baekgyurok.Combat.FighterState fighter;
            public NetworkBool queued,airUsed,landed;
            public int weapon,queuedFacing,bridge,move,hits,frame;
            public float clock,stop;
            public float drawCooldown,windCooldown,flameCooldown;
            public bool hwando=>weapon==1 || weapon==2;
            public bool armed => weapon!=0;
            public bool club=>weapon==3 || weapon==4;
            public bool spear=>weapon==5 || weapon==6;
            public Arrow first,second,venomA,venomB,venomC;
            public float volleyCooldown;
            public float bowCooldown;
            public bool bow=>weapon==7 || weapon==8;
            public CharmVolley volley,previousVolley;
            public float charmFollow;
            public float charmCooldown,wardCooldown;
            public float shieldTime => fighter.ShieldSeconds;
            public float shieldFraction => fighter.ShieldFraction;
            public bool charm=>weapon==9 || weapon==10;
            public KnifeFlight firstKnife,secondKnife,thirdKnife;
            public float knifeCooldown,boltCooldown;
            public ThunderFan fan;
            public bool knife=>weapon==11 || weapon==12;
            public bool ranged=>bow || charm || knife;
            public float Length=>move==BoltMove?BoltDuration:move==WardMove?WardDuration:move==VolleyMove?VolleyTime:move==FlameMove?flameEnds[FlameFrames-1]:move==WindMove?windEnds[WindFrames-1]:move==DrawMove?drawEnds[DrawFrames-1]:knife?.5f:charm?(move==0?.40f:.45f):bow?.6f:spear?spearDuration[move]:club?(move==0?.8f:move==1?1f:.6f):duration[move];
            public static Combat Empty => new Combat { move=-1, bridge=-1, frame=-1 };
        }
        public struct Impact : INetworkStruct
        {
            public float flash,height;
            public float damage;
            public int attacker,facing,spark,seals;
        }
        public readonly Combat[] combat={Combat.Empty,Combat.Empty};
        public readonly Impact[] impacts=new Impact[2];
        sealed class Target
        {
            public SpriteRenderer body,spark;
        }
        readonly Fighter[] fighters={new Fighter(),new Fighter()};
        readonly Target[] targets={new Target(),new Target()};
        readonly SpriteRenderer[] pickups;
        static readonly float[] bowTiming={.08f,.19f,.30f,.45f,.54f,.67f,.83f,1};
        static readonly float[] clubTiming={.12f,.26f,.40f,.49f,.60f,.74f,.87f,1f};
        static readonly int[] spearSteps={4,5,9};
        static readonly float[] spearDuration={.38f,.40f,.52f,.34f};
        static readonly float[] spearTiming={.08f,.19f,.30f,.39f,.54f,.67f,.83f,1};
        // Shift the attack cell origin left to reserve space for the extended tip.
        // The pivot moves with it, keeping the actor's feet fixed in world space.
        public const int SpearPadding=22;
        // 대련에서는 훈련용 표적의 체력을 차감하지 않고 기존 환도 피해를 표시한다.
        static readonly int[] sparringDamage = { 9, 10, 15, 10 };
        static readonly float[] spearReach={2.90f,3.00f,3.18f,2.95f};
        static readonly float[] duration={.35f,.35f,.5f,.32f};

        public static readonly Vector4 InitialPickups=new Vector4(-2.75f,2.75f,-.75f,.75f);
        public Vector4 pickupPositions=InitialPickups;
        public static readonly Vector2 InitialSpears=new Vector2(-6.25f,6.25f);
        public Vector2 spearPositions=InitialSpears;
        public static readonly Vector2 InitialBows=new Vector2(-8,8);
        public Vector2 bowPositions=InitialBows;
        float PickupX(int slot)=>slot>=10?knifePositions[slot-10]:slot>=8?charmPositions[slot-8]:slot>=6?bowPositions[slot-6]:slot>=4?spearPositions[slot-4]:pickupPositions[slot];
        internal bool villageBattle;
        internal float bossX;
        float TargetX(int i)=>villageBattle ? (i==0?bossX:1000) : i==0?-4.5f:4.5f;
        public HwandoTraining(Transform root,SpriteRenderer[] actors,Texture2D[] sheets,float floor,Texture2D[] clubs=null,Texture2D[] spears=null,Texture2D[] bows=null,Texture2D[] charms=null,Texture2D[] knives=null,Texture2D[] drawCut=null,Texture2D[] windStrike=null,Texture2D[] flameRush=null)
        {
            // 단독 환도 테스트에서는 교체 무기와 타격 모형 제외
            if (actors.Length == 1)
            {
                fighters = new[] { new Fighter() };
                targets = System.Array.Empty<Target>();
            }
            else BuildBursts();
            bool hasClubs=clubs?.Length==2 && clubs[0] && clubs[1];
            bool hasSpears=hasClubs && spears?.Length==2 && spears[0] && spears[1];
            bool hasBows=hasSpears && bows?.Length==2 && bows[0] && bows[1];
            bool hasCharms=hasBows && charms?.Length==2 && charms[0] && charms[1];
            bool hasKnives=hasCharms && knives?.Length==2 && knives[0] && knives[1];
            pickups=new SpriteRenderer[actors.Length==1?0:hasKnives?12:hasCharms?10:hasBows?8:hasSpears?6:hasClubs?4:2];
            SpriteRenderer Place(string name,float x,int order){
                var r=new GameObject(name).AddComponent<SpriteRenderer>();
                r.transform.SetParent(root,false);
                r.transform.position=new Vector3(x,floor,0);
                r.sortingOrder=order;
                return r;
            }
            for(int i=0;i<fighters.Length;i++){
                var f=fighters[i];
                f.steel=new PixelSwordTrail(root,actors[i].name);
                if(hasClubs)f.gust=new PixelWindTrail(root,actors[i].name);
                if(hasSpears)f.fire=new PixelFireTrail(root,actors[i].name);
                if(flameRush?.Length==2 && flameRush[i]){
                    for(int j=0;j<f.flame.Length;j++){
                        var area=new Rect(j%4*256,j/4*128,256,128);
                        f.flame[j]=Sprite.Create(flameRush[i],area,new Vector2(.5f,.125f),32,0,SpriteMeshType.FullRect);
                    }
                }
                if(windStrike?.Length==2 && windStrike[i]){
                    for(int j=0;j<f.wind.Length;j++){
                        var area=new Rect(j%4*256,j/4*128,256,128);
                        f.wind[j]=Sprite.Create(windStrike[i],area,new Vector2(WindPivot/256f,16/128f),32,0,SpriteMeshType.FullRect);
                    }
                }
                if(drawCut?.Length==fighters.Length && drawCut[i]){
                    for(int j=0;j<f.draw.Length;j++){
                        var area=new Rect(j%4*256,j/4*128,256,128);
                        f.draw[j]=Sprite.Create(drawCut[i],area,new Vector2(DrawPivot/256f,16/128f),32,0,SpriteMeshType.FullRect);
                    }
                }
                for(int j=0;j<f.frames.Length;j++){
                    var rect=new Rect(j%8*144,j/8*128,144,128);
                    f.frames[j]=Sprite.Create(sheets[i],rect,new Vector2(.5f,BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                    if(hasKnives && (j<16 || j>=24 && j<96 || j>=104))
                        f.knives[j]=Sprite.Create(knives[i],rect,new Vector2(.5f,BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                    if(hasCharms && (j<20 || j>=24 && j<=36 || j>=40 && j<96 || j>=104))
                        f.charms[j]=Sprite.Create(charms[i],rect,new Vector2(.5f,BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                    if(hasBows && (j<88 || j>=104))
                        f.bows[j]=Sprite.Create(bows[i],rect,new Vector2(.5f,BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                    if(hasSpears && (j<=32 || j>=40)){
                        float pivot=j<32 || j>=80 ? (72-SpearPadding)/144f : .5f;
                        f.spears[j]=Sprite.Create(spears[i],rect,new Vector2(pivot,BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                    }
                    if(hasClubs && (j<22 || j>=24 && j<=32 || j>=40 && j<96 || j>=104))
                        f.clubs[j]=Sprite.Create(clubs[i],rect,new Vector2(.5f,BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                }
                int slot=40;
                foreach(var action in Actions)
                    for(int k=1;k<=action.count;k++)
                        f.motion.Add(actors[i].name+"_"+action.name+"_"+k.ToString("00"),slot++);
                f.actor=actors[i];
                f.overlay=Place("Hwando "+actors[i].name,0,4);
                if (targets.Length == 0) continue;

                pickups[i]=Place("Hwando pickup",pickupPositions[i],1);
                pickups[i].sprite=f.frames[32];
                if(hasClubs){
                    pickups[i+2]=Place("Yukmo pickup",pickupPositions[i+2],1);
                    pickups[i+2].sprite=f.clubs[32];
                }
                if(hasSpears){
                    pickups[i+4]=Place("Jukjang pickup",spearPositions[i],1);
                    pickups[i+4].sprite=f.spears[32];
                }
                if(hasBows){
                    pickups[i+6]=Place("Mokgung pickup",bowPositions[i],1);
                    pickups[i+6].sprite=f.bows[32];
                    for(int a=0;a<f.arrows.Length;a++){
                        var arrow=f.arrows[a]=Place("Mokgung arrow",0,5);
                        arrow.sprite=f.bows[33];
                        arrow.enabled=false;
                    }
                    f.venom=new PixelVenomTrail(root,actors[i].name,f.arrows);
                }
                if(hasCharms){
                    f.frost=new PixelFrostSeal(root,actors[i].name,f.papers);
                    pickups[i+8]=Place("Hosinbu pickup",charmPositions[i],1);
                    pickups[i+8].sprite=f.charms[32];
                    for(int n=0;n<f.papers.Length;n++){
                        f.papers[n]=Place("Hosinbu flight",0,5);
                        f.papers[n].enabled=false;
                    }
                }
                if(hasKnives){
                    f.volt=new PixelVoltTrail(root,actors[i].name,f.blades);
                    pickups[i+10]=Place("Eunjangdo pickup",knifePositions[i],1);
                    pickups[i+10].sprite=f.knives[32];
                    for(int n=0;n<f.blades.Length;n++){
                        f.blades[n]=Place("Eunjangdo flight",0,5);
                        f.blades[n].enabled=false;
                    }
                }
                targets[i].body=Place("Straw target",TargetX(i),-1);
                targets[i].body.sprite=f.frames[34];
                targets[i].spark=Place("Impact",TargetX(i),6);
                targets[i].spark.enabled=false;
            }
        }
        public void Dispose(){
            ReleaseContacts();
            foreach(var sprite in bursts)if(sprite)Object.Destroy(sprite);
            Object.Destroy(burstSheet);
            foreach(var pose in villageSpearWatch)if(pose)Object.Destroy(pose);
            foreach(var f in fighters){
                f.volt?.Dispose();f.frost?.Dispose();f.venom?.Dispose();
                f.steel.Dispose();
                f.fire?.Dispose();
                f.gust?.Dispose();
                foreach(var sprite in f.flame)if(sprite)Object.Destroy(sprite);
                foreach(var sprite in f.wind)if(sprite)Object.Destroy(sprite);
                foreach(var sprite in f.draw)if(sprite)Object.Destroy(sprite);
                foreach(var sprite in f.frames)Object.Destroy(sprite);
                foreach(var sprite in f.clubs)if(sprite)Object.Destroy(sprite);
                foreach(var sprite in f.knives)if(sprite)Object.Destroy(sprite);
                foreach(var sprite in f.charms)if(sprite)Object.Destroy(sprite);
                foreach(var sprite in f.bows)if(sprite)Object.Destroy(sprite);
                foreach(var sprite in f.spears)if(sprite)Object.Destroy(sprite);
            }
        }
        bool Available(int slot)=>combat[0].weapon!=slot+1 && combat[1].weapon!=slot+1;

        public void ClearTrails(){
            foreach(var f in fighters){f.volt?.Clear();f.frost?.Clear();f.venom?.Clear();f.steel.Clear();f.fire?.Clear();f.gust?.Clear();}
        }
        public void RenderTrails(float dt){
            for(int i=0;i<fighters.Length;i++){
                var f=fighters[i];
                bool enabled=showWake && f.actor.gameObject.activeInHierarchy;
                f.volt?.Render(f.actor,combat[i],Bolting(i),enabled,dt);
                f.frost?.Render(f.actor,combat[i],Warding(i),enabled,dt);
                f.venom?.Render(f.actor,combat[i],PoisonVolley(i),enabled,dt);
                f.steel.Render(f.actor,combat[i],Drawing(i),enabled,dt);
                f.fire?.Render(f.actor,combat[i],FlameRush(i),enabled,dt);
                f.gust?.Render(f.actor,combat[i],WindStrike(i),enabled,dt);
            }
        }
        internal bool lessonActive;
        public void Present(int i){
            var f=fighters[i];
            var c=combat[i];
            bool visible=c.armed && f.actor.gameObject.activeSelf;
            f.overlay.enabled=f.actor.forceRenderingOff=visible;
            if(visible){
                f.overlay.transform.position=f.actor.transform.position;
                f.overlay.flipX=f.actor.flipX;
                f.overlay.sortingOrder=f.actor.sortingOrder;
                if(FlameRush(i))f.overlay.sprite=f.flame[c.frame];
                else if(WindStrike(i))f.overlay.sprite=f.wind[c.frame];
                else if(Drawing(i))f.overlay.sprite=f.draw[c.frame+DrawFrames];
                else if(Bolting(i))f.overlay.sprite=f.knives[c.frame];
                else if(Warding(i))f.overlay.sprite=f.charms[c.frame];
                else if(c.move>=0){
                    int slot=c.frame+((c.hwando || c.knife || c.charm || c.bow && !PoisonVolley(i) || !showWake && !c.bow && !c.spear && !c.club) && c.frame<32?80:0);
                    f.overlay.sprite=f.Sheet(c)[slot];
                }
            }
            if (targets.Length == 0) return;
            for(int slot=i;slot<pickups.Length;slot+=2){
                var p=pickups[slot];
                p.enabled=!lessonActive && Available(slot);
                var pos=p.transform.position;
                pos.x=PickupX(slot);
                p.transform.position=pos;
            }
            var target=targets[i];
            for(int a=0;a<f.arrows.Length;a++){
                var r=f.arrows[a];
                if(!r)continue;
                Arrow shot=BowShot(c,a);
                r.enabled=shot.dir!=0 && f.actor.gameObject.activeSelf;
                if(!r.enabled)continue;
                r.sprite=f.bows[33];
                r.flipX=shot.dir<0;
                r.transform.position=new Vector3(shot.x,target.body.transform.position.y+shot.y,0);
                r.transform.rotation=Quaternion.Euler(0,0,shot.dir*Mathf.Atan(shot.slope)*Mathf.Rad2Deg);
            }
            ShowKnives(i,target.body.transform.position.y);
            ShowCharm(i,target.body.transform.position.y);
            target.body.enabled=!sparring && !villageBattle;
            // 현세에서는 두 무기의 접점을 각각 ShowContact에서 표시한다.
            if(villageBattle)return;
            var hit=impacts[i];
            target.body.color=hit.flash>.27f ? new Color(1,.45f,.35f):Color.white;
            bool elemental=hit.spark>=GustHit && hit.spark<=FinisherHit;
            int age=Mathf.Clamp(Mathf.FloorToInt((.36f-hit.flash)*30),0,10);
            int recoil=showWake && elemental && age<3?(3-age)*hit.facing:0;
            var anchor=target.body.transform.position;
            anchor.x=BladeTarget(i);
            target.body.transform.position=anchor+Vector3.right*(recoil/32f);
            if(elemental){
                target.spark.enabled=showWake && age<ImpactFrames;
                if(target.spark.enabled){
                    target.spark.sprite=bursts[hit.spark-GustHit,age];
                    target.spark.flipX=hit.facing<0;
                    target.spark.transform.position=anchor+new Vector3(-hit.facing*.25f,.5f+hit.height,0);
                    if(age<3)target.body.color=hit.spark>=KnifeHit?new Color(1,.87f,.32f):hit.spark>=SealHit?new Color(.53f,.79f,1):hit.spark>=PoisonHit?new Color(.87f,.52f,1):hit.spark>=CrossHit?new Color(.86f,.87f,1):hit.spark<=WaveHit?new Color(.48f,1,.83f):new Color(1,.66f,.32f);
                }
                return;
            }
            bool shards=hit.spark==BowImpact;
            target.spark.enabled=shards?showWake && hit.flash>.20f:hit.flash>.28f;
            if(target.spark.enabled){
                var shooter=fighters[hit.attacker];
                int phase=Mathf.Clamp(Mathf.FloorToInt((.36f-hit.flash)/.04f),0,3);
                target.spark.sprite=shards?shooter.bows[BowImpact+phase]:shooter.frames[hit.spark];
                target.spark.flipX=hit.facing<0;
                target.spark.transform.position=target.body.transform.position+new Vector3(-hit.facing*.25f,.5f+hit.height,0);
            }
        }
        internal void Acting(int i,Sprite pose,bool outsideShot=false){
            var body=fighters[i].overlay;
            body.forceRenderingOff=outsideShot;
            if(body.enabled && pose)body.sprite=pose;
        }
        public Sprite CurrentBody(int i){
            var f=fighters[i];
            return combat[i].armed && f.overlay.sprite ? f.overlay.sprite : f.actor.sprite;
        }
        public bool Attacking(int i)=>combat[i].move>=0;
        public bool GroundedStrike(int i)=>Attacking(i) && (combat[i].move<3 || combat[i].landed);
        public bool Diving(int i)=>combat[i].club && combat[i].move==3 && !combat[i].landed;
        public float DiveVelocity(int i)=>combat[i].clock<.15f?0f:-16f;
        public void Drop(int i,float x){
            ref var f=ref combat[i];
            if(!f.armed || Attacking(i))return;
            if(f.knife)knifePositions[f.weapon-11]=x;
            else if(f.charm)charmPositions[f.weapon-9]=x;
            else if(f.bow)bowPositions[f.weapon-7]=x;
            else if(f.spear)spearPositions[f.weapon-5]=x;
            else pickupPositions[f.weapon-1]=x;
            f.charmFollow=0;
            Equip(ref f,0);
        }
        public void Cancel(int i){
            ref var f=ref combat[i];
            if(f.move==BoltMove && f.fan.age<0)f.fan=default;
            f.move=-1;
            f.bridge=-1;
            f.stop=0;
            f.queuedFacing=0;
            f.queued=false;
            f.frame=-1;
        }
        public bool Paused(int i,float dt,bool tap,int dir){
            ref var f=ref combat[i];
            // Read raw input before ground movement is locked, including hit stop.
            // Releasing a tapped direction keeps it buffered until the next cut.
            f.flameCooldown=Mathf.Max(0,f.flameCooldown-dt);
            f.windCooldown=Mathf.Max(0,f.windCooldown-dt);
            f.drawCooldown=Mathf.Max(0,f.drawCooldown-dt);
            FlyKnife(ref f.firstKnife,i,dt*KnifeSpeed);
            FlyKnife(ref f.secondKnife,i,dt*KnifeSpeed);
            FlyKnife(ref f.thirdKnife,i,dt*KnifeSpeed);
            f.boltCooldown=Mathf.Max(0,f.boltCooldown-dt);
            AdvanceFan(ref f.fan,i,dt);
            f.knifeCooldown=Mathf.Max(0,f.knifeCooldown-dt);
            AdvanceVolley(ref f.previousVolley,i,dt);
            AdvanceVolley(ref f.volley,i,dt);
            f.wardCooldown=Mathf.Max(0,f.wardCooldown-dt);
            f.fighter.AdvanceShield(dt);
            f.charmFollow=Mathf.Max(0,f.charmFollow-dt);
            f.charmCooldown=Mathf.Max(0,f.charmCooldown-dt);
            f.bowCooldown=Mathf.Max(0,f.bowCooldown-dt);
            f.volleyCooldown=Mathf.Max(0,f.volleyCooldown-dt);
            Fly(ref f.venomA,i,dt*VolleySpeed,true);
            Fly(ref f.venomB,i,dt*VolleySpeed,true);
            Fly(ref f.venomC,i,dt*VolleySpeed,true);
            Fly(ref f.first,i,dt*22);
            Fly(ref f.second,i,dt*22);
            if(!f.knife && !f.bow && (f.move==0 || f.move==1 && !f.club && !f.charm)){
                if(tap)f.queued=true;
                if(f.queued && dir!=0)f.queuedFacing=dir;
            }
            if(f.stop<=0)return false;
            f.stop-=dt;
            return true;
        }
        const int BowImpact=36;
        // Sweep the arrow tip in travel order, including the first bow-length.
        void Fly(ref Arrow a,int owner,float distance,bool volley=false){
            if(a.dir==0)return;
            for(int index=0;index<2;index++){
                int j=a.dir>0?index:1-index;
                if(Models[j].Defeated)continue;
                float d=(TargetX(j)-a.x)*a.dir;
                if(d<-.25f || d>distance+.25f)continue;
                float height=a.y+a.slope*Mathf.Clamp(d,0,distance);
                if(height<0 || height>1.65f)continue;
                // GDD-007 normal shot 140%. Air coefficient pending.
                impacts[j]=new Impact{seals=impacts[j].seals,attacker=owner,damage=PracticeHit(owner,j,Data.Family.활,volley,0,!volley && a.slope!=0),facing=a.dir,
                    spark=volley?VolleyHit:PoisonHit,flash=.36f,height=height-.5f};
                a=default;
                return;
            }
            a.x+=distance*a.dir;
            a.y+=distance*a.slope;
            if(Mathf.Abs(a.x)>9.5f || a.y<0)a=default;
        }
        int Nearby(float x){
            int slot=-1;
            float best=1.151f;
            for(int j=0;j<pickups.Length;j++){
                float distance=Mathf.Abs(x-PickupX(j));
                if(Available(j) && distance<best){slot=j;best=distance;}
            }
            return slot;
        }
        internal void ResumeStrike(int i,int move)=>Begin(ref combat[i],move);

        static void Begin(ref Combat f,int move,float elapsed=0){
            f.move=move;
            f.landed=false;
            f.clock=elapsed;
            f.hits=0;
            f.queued=false;
            f.queuedFacing=0;
            if(f.charm){f.charmCooldown=f.Length-elapsed;f.charmFollow=0;}
            if(f.knife)f.knifeCooldown=f.Length;
            if(f.bow && move!=VolleyMove)f.bowCooldown=f.Length;
            if(move==3)f.airUsed=true;
        }
        public void Tick(int i,float x,float y,ref int facing,bool dash,bool tap,float dt){
            ref var f=ref combat[i];
            if(UsingSkill(i)){
                // A plunge crosses the floor during physics, after StepSkill.
                if(y==0 && WindStrike(i) && f.frame<6 && f.clock>=windEnds[5])
                    AdvanceWind(i,x,facing,0);
                return;
            }
            if(y==0){
                f.airUsed=false;
                // Finish a late jump shot from a planted stance without firing twice.
                if(f.move==3 && (f.charm || f.knife))f.landed=true;
                else if(f.move==3 && f.bow)f.move=0;
                else if(f.move==3 && !f.club)Cancel(i);
                if(Diving(i)){
                    f.landed=true;
                    f.clock=.49f*f.Length;
                }
            }
            if(dash)tap=false;
            if(tap && !f.armed){
                int slot=Nearby(x);
                if(y>0 || slot<0)return;
                Equip(ref f,slot+1);
            }else if(tap){
                if(!Attacking(i) && !f.airUsed && (!f.knife || f.knifeCooldown<.0001f)
                    && (!f.charm || f.charmCooldown<.0001f)
                    && (!f.bow || f.bowCooldown<.0001f))Begin(ref f,y>0?3:f.charm && f.charmFollow>0?1:0);
            }
            if(!f.armed)return;
            if(Attacking(i)){
                f.clock+=dt*f.fighter.AttackSpeedPercent/100f;
                float length=f.Length;
                if(Diving(i))f.clock=Mathf.Min(f.clock,.48f*length);
                if(f.clock>=length){
                    if(f.queued){
                        // If recovery has already begun, retrace its intermediate
                        // pose instead of teleporting from guard to full extension.
                        int recovery=35+2*f.move;
                        bool late=!f.ranged && !f.club && !f.spear && f.frame==recovery+1;
                        bool turn=f.queuedFacing!=0 && f.queuedFacing!=facing;
                        if(turn)facing=f.queuedFacing;
                        Begin(ref f,f.move+1,f.clock-length);
                        f.bridge=late && !turn?recovery:-1;
                    }
                    else{
                        if(f.charm && f.move==0)f.charmFollow=.32f;
                        Cancel(i);
                    }
                }
            }
            if(!Attacking(i))return;
            float phase=f.clock/f.Length;
            int key=0;
            var timing=f.knife?knifeTiming:f.charm?charmTiming:f.bow?bowTiming:f.spear?spearTiming:f.club?clubTiming:followTiming[f.move] ?? keyEnds;
            while(key<7 && phase>=timing[key])key++;
            bool recover=!f.ranged && !f.club && !f.spear && f.move<2 && !f.queued && key>=6;
            int frameSlot=recover?35+2*f.move+key-6:f.move*8+key;
            if(!f.ranged && !f.club && !f.spear && f.move<2 && key>=6 && f.queued){
                int start=35+2*f.move;
                if(f.frame==start || f.frame==start+1)frameSlot=f.frame;
            }
            if(f.bridge>=0){
                frameSlot=f.bridge;
                if(key>=1)f.bridge=-1;
            }
            f.frame=(f.charm && f.move==1 || f.ranged && f.landed)?key:frameSlot;
            if(f.knife){
                ThrowKnives(ref f,i,x,y,facing,key);
                return;
            }
            if(f.charm){
                if(key>=4 && f.hits==0){
                    f.hits=1;
                    ReleaseCharms(ref f,i,x,y,facing);
                }
                return;
            }
            if(f.bow){
                if(key>=4 && f.hits==0){
                    f.hits=1;
                    // At 22 units/s a shot leaves the room before a third release.
                    ref Arrow shot=ref (f.first.dir==0?ref f.first:ref f.second);
                    shot=new Arrow{x=x,y=y+(f.move==3?1.08f:1.03f),dir=facing,
                        slope=f.move==3?-.306f:0};
                    Fly(ref shot,i,.75f);
                }
                return;
            }
            // The high extension on cuts 1 and 3 precedes contact. Keep the
            // collision window and hit stop on the actual crossing frame.
            int firstContact=f.spear || f.club || f.move==0 || f.move==2?4:3;
            if(key<firstContact || key>4)return;
            if(villageBattle && y<=2.1f && (f.spear || f.hwando))
                Contact(i,x,x,facing,.3f,f.spear?spearReach[f.move]:2.25f,f.spear);
            for(int j=0;j<targets.Length;j++){
                if(!sparring && Models[j].Defeated)continue;
                ref var target=ref impacts[j];
                if(Miss(i,j,y))continue;
                float ahead=(BladeTarget(j)-x)*facing;
                float reach=f.spear?spearReach[f.move]:f.club?1.85f:2.25f;
                if((f.hits & (1<<j))!=0 || ahead<-.3f || ahead>reach || (!sparring && y>(villageBattle?2.1f:.99f)))continue;
                f.hits|=1<<j;
                target.damage=sparring ? sparringDamage[f.move] : PracticeHit(i,j,f.spear?Data.Family.창:f.club?Data.Family.둔기:Data.Family.도검,false,f.move,f.move==3);
                target.flash=.36f;
                target.attacker=i;
                target.spark=f.hwando?CrossHit+f.move:f.club?(f.move==0?GustHit:SmashHit):f.spear?(f.move==2?PierceHit:ThrustHit):f.move<2?33:39;
                target.height=f.hwando?y+(f.move==2?.12f:.31f):f.club?(f.move==0?.32f:-.1875f):f.spear?y+(f.move==1?.69f:f.move==2?.125f:.32f):y;
                target.facing=facing;
                if(!villageBattle) f.stop=f.club?.075f:f.move==2?.06f:.03f;
            }
        }
        public bool showWake=true;
        static readonly string[] WeaponNames={"Hwando","Yukmo","Jukjang","Mokgung","Hosinbu","Eunjangdo"};
        public string WeaponHint(int i,TrainingPlayground.Motion motion){
            if(combat[i].armed)return "Attack "+WeaponNames[(combat[i].weapon-1)/2];
            int slot=motion.y>0 || motion.dash>0?-1:Nearby(motion.x);
            return slot<0?"Pick up":"Pick up "+WeaponNames[slot/2];
        }
        public void Hints(int selected,Camera view,TrainingPlayground.Motion[] state,bool online=false){
            GUI.Box(new Rect(634,48,126,23),showWake?"[V] Trails ON":"[V] Trails OFF");
            void Label(Vector3 pos,string text,float height){
                var point=view.WorldToViewportPoint(pos+Vector3.up*height);
                GUI.Box(new Rect(point.x*900-48,(1-point.y)*506-22,96,22),text);
            }
            for(int i=0;i<2;i++){
                var f=combat[i];
                if(!online || fighters[i].actor.gameObject.activeSelf){
                    // 확정된 개인별 측정치 표시
                    var stats=state[i].combat.fighter;
                    GUI.Box(new Rect(14+664*i,124,208,42),
                        $"{i+1}P   HP {stats.Health:0.#}/{stats.MaxHealth:0.#}   F {stats.Gauge:0.#}%\nHits {stats.HitSequence}   DMG {stats.TotalDamage:0.##}");
                }
                if(f.shieldTime>0 && (!online || selected==i))
                    GUI.Box(new Rect(285+170*i,99,160,22),$"Shield {f.shieldFraction*100:0.#}%  {f.shieldTime:0.0}s");
                string key=selected==i?"A":"K";
                if((f.hwando && fighters[i].draw[0] || f.club && fighters[i].wind[0] || f.spear && fighters[i].flame[0] || f.bow && fighters[i].bows[8] || f.charm && fighters[i].charms[8] || f.knife && fighters[i].knives[8]) && (!online || selected==i)){
                    float cooldown=f.knife?f.boltCooldown:f.charm?f.wardCooldown:f.bow?f.volleyCooldown:f.spear?f.flameCooldown:f.club?f.windCooldown:f.drawCooldown;
                    string ready=cooldown>0?cooldown.ToString("0.0")+"s":"Ready";
                    GUI.Box(new Rect(285+170*i,74,160,22),$"[{(selected==i?"S":"O")}] {(f.knife?"Volt Rush":f.charm?"Frost Ward":f.bow?"Venom Volley":f.spear?"Flame Rush":f.club?"Wind Strike":"Draw Cut")}  {ready}");
                }
                if(!online || selected==i)GUI.Box(new Rect(285+170*i,48,160,23),$"{i+1}P  [{key}] {WeaponHint(i,state[i])}");
                var target=targets[i];
                // 모형 선택 및 남은 체력은 확정 상태에서 표시
                var model=Models[i];
                if(model.MonsterId!=0)
                    GUI.Box(new Rect(14+664*i,168,208,42),
                        $"#{model.MonsterId}   HP {model.Health:0.#}/{model.MaxHealth:0.#}\n"+
                        (model.Defeated?"Defeated  [R]":$"DEF {model.Defense}   Break {model.Suppression:0}%"));
                if(impacts[i].seals>0)Label(target.body.transform.position,$"Seal {impacts[i].seals}/3",1.75f);
                if(impacts[i].flash>0)Label(target.body.transform.position,impacts[i].damage>0?$"-{impacts[i].damage:0.##}":"--",2.5f-impacts[i].flash);
            }
            GUI.Box(new Rect(140,48,135,23),"[B] Drop weapon");
            if(!online || selected==0)GUI.Box(new Rect(14,48,122,23),"[M] Model + reset");
        }
    }
}
