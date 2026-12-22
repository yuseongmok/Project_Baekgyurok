using Fusion;
using UnityEngine;

namespace Baekgyurok.Playground
{
    public sealed class HwandoTraining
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
            if(!GroundedStrike(i))return 0;
            var f=combat[i];
            int Offset(float t)=>Mathf.RoundToInt(stepPixels[f.move]*Mathf.InverseLerp(.17f,.37f,t/duration[f.move]));
            return (Offset(f.clock+dt)-Offset(f.clock))/32f;
        }
        // Animator updates the unarmed sprite after Update. Match its exact frame here.
        public void Sync(){
            for(int i=0;i<2;i++){
                var f=fighters[i];
                if(!combat[i].armed || combat[i].move>=0 || !f.actor.gameObject.activeSelf)continue;
                var src=f.actor.sprite;
                if(!src)continue;
                if(!f.cache.TryGetValue(src,out var armed)){
                    if(!f.motion.TryGetValue(src.name,out armed))armed=f.frames[40];
                    f.cache[src]=armed;
                }
                f.overlay.sprite=armed;
                f.overlay.enabled=f.actor.forceRenderingOff=true;
            }
        }

        sealed class Fighter
        {
            public readonly Sprite[] frames=new Sprite[112];
            public readonly System.Collections.Generic.Dictionary<string,Sprite> motion=new();
            public readonly System.Collections.Generic.Dictionary<Sprite,Sprite> cache=new();
            public SpriteRenderer actor,overlay;
        }
        // All mutable gameplay data is restored from Fusion before each simulation tick.
        public struct Combat : INetworkStruct
        {
            public NetworkBool queued,airUsed;
            public int weapon,queuedFacing,bridge,move,hits,frame;
            public float clock,stop;
            public bool armed => weapon!=0;
            public static Combat Empty => new Combat { move=-1, bridge=-1, frame=-1 };
        }
        public struct Impact : INetworkStruct
        {
            public float flash,height;
            public int damage,attacker,facing,spark;
        }
        public readonly Combat[] combat={Combat.Empty,Combat.Empty};
        public readonly Impact[] impacts=new Impact[2];
        sealed class Target
        {
            public SpriteRenderer body,spark;
        }
        readonly Fighter[] fighters={new Fighter(),new Fighter()};
        readonly Target[] targets={new Target(),new Target()};
        readonly SpriteRenderer[] pickups=new SpriteRenderer[2];
        static readonly float[] duration={.35f,.35f,.5f,.32f};
        static readonly int[] power={9,10,15,10};

        static float PickupX(int i)=>i==0?-2.75f:2.75f;
        static float TargetX(int i)=>i==0?-4.5f:4.5f;

        public HwandoTraining(Transform root,SpriteRenderer[] actors,Texture2D[] sheets,float floor)
        {
            SpriteRenderer Place(string name,float x,int order){
                var r=new GameObject(name).AddComponent<SpriteRenderer>();
                r.transform.SetParent(root,false);
                r.transform.position=new Vector3(x,floor,0);
                r.sortingOrder=order;
                return r;
            }
            for(int i=0;i<2;i++){
                var f=fighters[i];
                for(int j=0;j<f.frames.Length;j++){
                    var rect=new Rect(j%8*144,j/8*128,144,128);
                    f.frames[j]=Sprite.Create(sheets[i],rect,new Vector2(.5f,BottomPadding(j)/128f),32,0,SpriteMeshType.FullRect);
                }
                int slot=40;
                foreach(var action in Actions)
                    for(int k=1;k<=action.count;k++)
                        f.motion.Add(actors[i].name+"_"+action.name+"_"+k.ToString("00"),f.frames[slot++]);
                f.actor=actors[i];
                f.overlay=Place("Hwando "+actors[i].name,0,4);
                pickups[i]=Place("Hwando pickup",PickupX(i),1);
                pickups[i].sprite=f.frames[32];
                targets[i].body=Place("Straw target",TargetX(i),-1);
                targets[i].body.sprite=f.frames[34];
                targets[i].spark=Place("Impact",TargetX(i),6);
                targets[i].spark.enabled=false;
            }
        }
        public void Dispose(){
            foreach(var f in fighters)
                foreach(var sprite in f.frames)Object.Destroy(sprite);
        }
        bool Available(int slot)=>combat[0].weapon!=slot+1 && combat[1].weapon!=slot+1;

        public void Present(int i){
            var f=fighters[i];
            var c=combat[i];
            bool visible=c.armed && f.actor.gameObject.activeSelf;
            f.overlay.enabled=f.actor.forceRenderingOff=visible;
            if(visible){
                f.overlay.transform.position=f.actor.transform.position;
                f.overlay.flipX=f.actor.flipX;
                f.overlay.sortingOrder=f.actor.sortingOrder;
                if(c.move>=0)f.overlay.sprite=f.frames[c.frame+(!showWake && c.frame<32?80:0)];
            }
            pickups[i].enabled=Available(i);
            var target=targets[i];
            var hit=impacts[i];
            target.body.color=hit.flash>.27f ? new Color(1,.45f,.35f):Color.white;
            target.spark.enabled=hit.flash>.28f;
            if(target.spark.enabled){
                target.spark.sprite=fighters[hit.attacker].frames[hit.spark];
                target.spark.flipX=hit.facing<0;
                target.spark.transform.position=target.body.transform.position+new Vector3(-hit.facing*.25f,.5f+hit.height,0);
            }
        }
        public Sprite CurrentBody(int i){
            var f=fighters[i];
            return combat[i].armed && f.overlay.sprite ? f.overlay.sprite : f.actor.sprite;
        }
        public bool Attacking(int i)=>combat[i].move>=0;
        public bool GroundedStrike(int i)=>Attacking(i) && combat[i].move<3;
        public void Cancel(int i){
            ref var f=ref combat[i];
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
            if(f.move==0 || f.move==1){
                if(tap)f.queued=true;
                if(f.queued && dir!=0)f.queuedFacing=dir;
            }
            if(f.stop<=0)return false;
            f.stop-=dt;
            return true;
        }
        int Nearby(float x){
            for(int j=0;j<2;j++)
                if(Available(j) && Mathf.Abs(x-PickupX(j))<=1.15f)return j;
            return -1;
        }
        static void Begin(ref Combat f,int move,float elapsed=0){
            f.move=move;
            f.clock=elapsed;
            f.hits=0;
            f.queued=false;
            f.queuedFacing=0;
            if(move==3)f.airUsed=true;
        }
        public void Tick(int i,float x,float y,ref int facing,bool dash,bool tap,float dt){
            ref var f=ref combat[i];
            if(y==0){
                f.airUsed=false;
                if(f.move==3)Cancel(i);
            }
            if(dash)tap=false;
            if(tap && !f.armed){
                int slot=Nearby(x);
                if(y>0 || slot<0)return;
                f.weapon=slot+1;
            }else if(tap){
                if(!Attacking(i) && !f.airUsed)Begin(ref f,y>0?3:0);
            }
            if(!f.armed)return;
            if(Attacking(i)){
                f.clock+=dt;
                float length=duration[f.move];
                if(f.clock>=length){
                    if(f.queued){
                        // If recovery has already begun, retrace its intermediate
                        // pose instead of teleporting from guard to full extension.
                        int recovery=35+2*f.move;
                        bool late=f.frame==recovery+1;
                        bool turn=f.queuedFacing!=0 && f.queuedFacing!=facing;
                        if(turn)facing=f.queuedFacing;
                        Begin(ref f,f.move+1,f.clock-length);
                        f.bridge=late && !turn?recovery:-1;
                    }
                    else Cancel(i);
                }
            }
            if(!Attacking(i))return;
            float phase=f.clock/duration[f.move];
            int key=0;
            var timing=followTiming[f.move] ?? keyEnds;
            while(key<7 && phase>=timing[key])key++;
            bool recover=f.move<2 && !f.queued && key>=6;
            int frameSlot=recover?35+2*f.move+key-6:f.move*8+key;
            if(f.move<2 && key>=6 && f.queued){
                int start=35+2*f.move;
                if(f.frame==start || f.frame==start+1)frameSlot=f.frame;
            }
            if(f.bridge>=0){
                frameSlot=f.bridge;
                if(key>=1)f.bridge=-1;
            }
            f.frame=frameSlot;
            // The high extension on cuts 1 and 3 precedes contact. Keep the
            // collision window and hit stop on the actual crossing frame.
            int firstContact=f.move==0 || f.move==2?4:3;
            if(key<firstContact || key>4)return;
            for(int j=0;j<targets.Length;j++){
                ref var target=ref impacts[j];
                float ahead=(TargetX(j)-x)*facing;
                if((f.hits & (1<<j))!=0 || ahead<-.3f || ahead>2.25f || y>.99f)continue;
                f.hits|=1<<j;
                target.damage=power[f.move];
                target.flash=.36f;
                target.attacker=i;
                target.spark=f.move<2?33:39;
                target.height=y;
                target.facing=facing;
                f.stop=f.move==2?.06f:.03f;
            }
        }
        public bool showWake=true;
        public void Hints(int selected,Camera view,bool online=false){
            GUI.Box(new Rect(634,48,126,23),showWake?"[V] Trails ON":"[V] Trails OFF");
            void Label(Vector3 pos,string text,float height){
                var point=view.WorldToViewportPoint(pos+Vector3.up*height);
                GUI.Box(new Rect(point.x*900-48,(1-point.y)*506-22,96,22),text);
            }
            for(int i=0;i<2;i++){
                var f=combat[i];
                string key=selected==i?"A":"K";
                string action=f.armed?"Attack":"Pick up";
                if(!online || selected==i)GUI.Box(new Rect(285+170*i,48,160,23),$"{i+1}P   [{key}] {action}  Hwando");
                var target=targets[i];
                if(impacts[i].flash>0)Label(target.body.transform.position,"-"+impacts[i].damage,2.5f-impacts[i].flash);
                if(pickups[i].enabled)Label(pickups[i].transform.position,"HWANDO",.7f);
            }
        }
    }
}
