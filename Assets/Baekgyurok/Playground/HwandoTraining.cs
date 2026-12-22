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
            var f=fighters[i];
            int Offset(float t)=>Mathf.RoundToInt(stepPixels[f.move]*Mathf.InverseLerp(.17f,.37f,t/duration[f.move]));
            return (Offset(f.clock+dt)-Offset(f.clock))/32f;
        }
        // Animator updates the unarmed sprite after Update. Match its exact frame here.
        public void Sync(){
            foreach(var f in fighters){
                if(!f.armed || f.move>=0)continue;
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
            public bool armed,queued,airUsed;
            public int queuedFacing;
            public int bridge=-1;
            public int move=-1,hits;
            public float clock,stop;
        }
        sealed class Target
        {
            public SpriteRenderer body,spark;
            public float flash;
            public int damage;
        }
        readonly Fighter[] fighters={new Fighter(),new Fighter()};
        readonly Target[] targets={new Target(),new Target()};
        readonly SpriteRenderer[] pickups=new SpriteRenderer[2];
        static readonly float[] duration={.35f,.35f,.5f,.32f};
        static readonly int[] power={9,10,15,10};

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
                int side=i==0?-1:1;
                pickups[i]=Place("Hwando pickup",side*2.75f,1);
                pickups[i].sprite=f.frames[32];
                targets[i].body=Place("Straw target",side*4.5f,-1);
                targets[i].body.sprite=f.frames[34];
                targets[i].spark=Place("Impact",side*4.5f,6);
                targets[i].spark.enabled=false;
            }
        }
        public void Dispose(){
            foreach(var f in fighters)
                foreach(var sprite in f.frames)Object.Destroy(sprite);
        }
        public void Reset(){
            for(int i=0;i<2;i++){
                Cancel(i);
                var f=fighters[i];
                f.armed=f.airUsed=f.overlay.enabled=false;
                pickups[i].enabled=true;
                targets[i].flash=0;
                targets[i].spark.enabled=false;
                targets[i].body.color=Color.white;
            }
        }
        public Sprite CurrentBody(int i){
            var f=fighters[i];
            return f.armed && f.overlay.sprite ? f.overlay.sprite : f.actor.sprite;
        }
        public bool Attacking(int i)=>fighters[i].move>=0;
        public bool GroundedStrike(int i)=>Attacking(i) && fighters[i].move<3;
        public void Cancel(int i){
            var f=fighters[i];
            f.move=-1;
            f.bridge=-1;
            f.stop=0;
            f.queuedFacing=0;
            f.queued=f.actor.forceRenderingOff=false;
        }
        public bool Paused(int i,float dt,bool tap,int dir){
            var target=targets[i];
            target.flash=Mathf.Max(0,target.flash-dt);
            target.spark.enabled=target.flash>.28f;
            target.body.color=target.flash>.27f ? new Color(1,.45f,.35f):Color.white;
            var f=fighters[i];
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
                if(pickups[j].enabled && Mathf.Abs(x-pickups[j].transform.position.x)<=1.15f)return j;
            return -1;
        }
        static void Begin(Fighter f,int move,float elapsed=0){
            f.move=move;
            f.clock=elapsed;
            f.hits=0;
            f.queued=false;
            f.queuedFacing=0;
            if(move==3)f.airUsed=true;
        }
        public void Tick(int i,float x,float y,ref int facing,bool dash,bool tap,float dt){
            var f=fighters[i];
            if(y==0){
                f.airUsed=false;
                if(f.move==3)Cancel(i);
            }
            if(dash)tap=false;
            if(tap && !f.armed){
                int slot=Nearby(x);
                if(y>0 || slot<0)return;
                pickups[slot].enabled=false;
                f.armed=true;
            }else if(tap){
                if(!Attacking(i) && !f.airUsed)Begin(f,y>0?3:0);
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
                        bool late=f.overlay.sprite==f.frames[recovery+1];
                        bool turn=f.queuedFacing!=0 && f.queuedFacing!=facing;
                        if(turn){
                            facing=f.queuedFacing;
                            f.actor.flipX=facing<0;
                        }
                        Begin(f,f.move+1,f.clock-length);
                        f.bridge=late && !turn?recovery:-1;
                    }
                    else Cancel(i);
                }
            }
            f.overlay.enabled=true;
            f.overlay.transform.position=f.actor.transform.position;
            f.overlay.flipX=facing<0;
            f.overlay.sortingOrder=f.actor.sortingOrder;
            f.actor.forceRenderingOff=true;
            if(!Attacking(i))return;
            float phase=f.clock/duration[f.move];
            int key=0;
            var timing=followTiming[f.move] ?? keyEnds;
            while(key<7 && phase>=timing[key])key++;
            bool recover=f.move<2 && !f.queued && key>=6;
            int frameSlot=recover?35+2*f.move+key-6:(showWake?0:80)+f.move*8+key;
            if(f.move<2 && key>=6 && f.queued){
                int start=35+2*f.move;
                if(f.overlay.sprite==f.frames[start] || f.overlay.sprite==f.frames[start+1])
                    frameSlot=f.overlay.sprite==f.frames[start]?start:start+1;
            }
            if(f.bridge>=0){
                frameSlot=f.bridge;
                if(key>=1)f.bridge=-1;
            }
            f.overlay.sprite=f.frames[frameSlot];
            // The high extension on cuts 1 and 3 precedes contact. Keep the
            // collision window and hit stop on the actual crossing frame.
            int firstContact=f.move==0 || f.move==2?4:3;
            if(key<firstContact || key>4)return;
            for(int j=0;j<targets.Length;j++){
                var target=targets[j];
                float ahead=(target.body.transform.position.x-x)*facing;
                if((f.hits & (1<<j))!=0 || ahead<-.3f || ahead>2.25f || y>.99f)continue;
                f.hits|=1<<j;
                target.damage=power[f.move];
                target.flash=.36f;
                target.spark.sprite=f.frames[f.move==0 || f.move==1?33:39];
                target.spark.flipX=facing<0;
                target.spark.enabled=true;
                target.spark.transform.position=target.body.transform.position+
                    new Vector3(-facing*.25f,.5f+y,0);
                f.stop=f.move==2?.06f:.03f;
            }
        }
        public bool showWake=true;
        public void Hints(int selected,Camera view){
            GUI.Box(new Rect(634,48,126,23),showWake?"[V] Trails ON":"[V] Trails OFF");
            void Label(Vector3 pos,string text,float height){
                var point=view.WorldToViewportPoint(pos+Vector3.up*height);
                GUI.Box(new Rect(point.x*900-48,(1-point.y)*506-22,96,22),text);
            }
            for(int i=0;i<2;i++){
                var f=fighters[i];
                string key=selected==i?"A":"K";
                string action=f.armed?"Attack":"Pick up";
                GUI.Box(new Rect(285+170*i,48,160,23),$"{i+1}P   [{key}] {action}  Hwando");
                var target=targets[i];
                if(target.flash>0)Label(target.body.transform.position,"-"+target.damage,2.5f-target.flash);
                if(pickups[i].enabled)Label(pickups[i].transform.position,"HWANDO",.7f);
            }
        }
    }
}
