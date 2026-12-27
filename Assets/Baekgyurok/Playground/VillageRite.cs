using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    [RequireComponent(typeof(Camera))]
    public sealed class VillageRite : MonoBehaviour
    {
        public Texture2D ambush;
        public Sprite[] rush;
        public SpriteRenderer fiend, sparks, shade;
        readonly Sprite[] action=new Sprite[72];
        public Texture2D cast, rim, lines;
        public SpriteRenderer book, bubble;
        public GuimunPortal portal;
        public AudioSource type;
        readonly Sprite[] poses=new Sprite[48], highlights=new Sprite[36];
        readonly PixelCinema shot=new PixelCinema(640,360);
        readonly Color32[] strip=new Color32[640*72];
        Color32[] glyphs;
        Camera lens;
        Texture2D speech;
        Sprite caption;
        SpriteRenderer gate;
        int tick=-1;
        SpriteRenderer groundLight, clashLight;
        Sprite pool, flare;
        SpriteRenderer[] soul;
        Vector3 home;
        Color[] spiritColors;

        // Fixed 32 PPU falloff, stepped to preserve the cobbles and the sprite edges.
        static SpriteRenderer LightSurface(string label,int order,int w,int h,out Sprite sprite){
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float u=2f*x/w-1,v=2f*y/h-1;
                float strength=Clamp01(1-Sqrt(u*u+v*v));
                if(w>h)strength*=.76f+.24f*Sin(y*3.3f+x*.09f);
                pixels[y*w+x]=new Color32(255,255,255,(byte)(Round(15*strength*strength)*17));
            }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            sprite=Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            var surface=new GameObject(label).AddComponent<SpriteRenderer>();
            surface.sortingOrder=order;
            surface.sprite=sprite;
            surface.enabled=false;
            return surface;
        }

        void LightRite(MortalVillage scene,float t){
            float s=t-Impact;
            if(soul==null){
                Transform root=scene.soulGlow.transform.parent;
                home=root.position;
                soul=root.GetComponentsInChildren<SpriteRenderer>();
                spiritColors=new Color[soul.Length];
                for(int i=0;i<soul.Length;i++)spiritColors[i]=soul[i].color;
            }
            float recoil=SmoothStep(0,1,InverseLerp(-1.02f,.35f,s));
            float rise=Sin(PI*recoil);
            scene.soulGlow.transform.parent.position=home+new Vector3(-Round(157*recoil),
                Round(24*rise+3*recoil),0)/32;
            for(int i=0;i<soul.Length;i++){
                Color c=soul[i]==scene.soulGlow?soul[i].color:spiritColors[i];
                c.a*=1-.32f*recoil-.70f*rise;
                soul[i].color=c;
            }
            float flash=s<0?0:1-SmoothStep(0,1,s/.24f);
            float open=SmoothStep(0,1,(t-Gate)/1.65f);
            float danger=SmoothStep(0,1,(s+1.45f)/.65f);
            float fall=SmoothStep(0,1,(s+.52f)/.56f);
            Color tint=Color.Lerp(Color.white,new Color(.49f,.36f,.52f),danger)*(1-.24f*fall-.38f*flash);
            tint.a=SmoothStep(0,1,(t-Gate)/.62f);
            gate.color=tint;
            groundLight.enabled=open>0;
            groundLight.color=Color.Lerp(new Color(1,.39f,.14f,open*(.72f-.47f*danger)),new Color(1,.87f,.64f,.96f),flash);
            clashLight.enabled=flash>0;
            clashLight.color=new Color(1,.81f,.53f,flash*.52f);
        }
        static readonly float[] start={0,1.1f,4.45f,7.25f,10.9f,12.96f,15.15f,17.3f,20.65f,24.6f,33.7f,36.6f};
        static readonly float[] end={0,2.65f,6.95f,9.95f,12.2f,14.26f,16.65f,20.25f,24.15f,28.15f,36.3f,38.6f};

        static Sprite Frame(Texture2D atlas,int i)=>Sprite.Create(atlas,
            new Rect(i%12*128,atlas.height-(1+i/12)*84,128,84),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);

        void Awake(){
            lens=GetComponent<Camera>();
            groundLight=LightSurface("Guimun reflection",-3,220,36,out pool);
            groundLight.transform.position=At(358,284);
            clashLight=LightSurface("Blade flash",4,68,68,out flare);
            clashLight.transform.position=At(335,252);
            for(int i=0;i<action.Length;i++)action[i]=Frame(ambush,i);
            fiend.sprite=action[24];
            fiend.sortingOrder=0; // Keep the guarding blade in front of the claws.
            sparks.sprite=action[36];
            sparks.enabled=fiend.enabled=shade.enabled=false;
            for(int i=0;i<poses.Length;i++)poses[i]=Frame(cast,i);
            for(int i=0;i<highlights.Length;i++)highlights[i]=Frame(rim,i);
            glyphs=lines.GetPixels32();
            speech=new Texture2D(640,72,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            bubble.sprite=caption=Sprite.Create(speech,new Rect(0,0,640,72),Vector2.up,32,0,SpriteMeshType.FullRect);
            book.sprite=poses[36];
            portal.ResetGate();
            gate=portal.GetComponent<SpriteRenderer>();
            gate.enabled=book.enabled=bubble.enabled=false;
        }

        void OnDestroy(){
            if(pool){Destroy(pool.texture);Destroy(pool);}
            if(flare){Destroy(flare.texture);Destroy(flare);}
            if(groundLight)Destroy(groundLight.gameObject);
            if(clashLight)Destroy(clashLight.gameObject);
            foreach(var s in action)if(s)Destroy(s);
            foreach(var s in poses)if(s)Destroy(s);
            foreach(var s in highlights)if(s)Destroy(s);
            if(caption)Destroy(caption);
            if(speech)Destroy(speech);
        }

        void Pose(MortalVillage.Reaper actor,int index){
            actor.body.sprite=poses[index];
            actor.light.sprite=highlights[index];
        }
        static Vector3 At(float x,float y)=>new Vector3((x-320)/32,(180-y)/32,0);

        // Contact frames share the same centre as the loose ledger.
        const float Release=2.88f, Catch=3.38f, Gate=27.8f;
        public void Sample(MortalVillage scene,float t){
            int scale=t>=.95f&&t<27.5f?2:1;
            shot.Focus(PixelCinema.Pan(t,9.98f,11.3f,265,333),236,scale);
            if(t>=30.7f){
                scale=2;
                shot.Focus(PixelCinema.Pan(t,32.8f,34.1f,312,323)+Round(PixelCinema.Kick(t,Impact,3,.19f)),218,scale);
            }
            lens.orthographicSize=5.625f/scale;
            lens.transform.position=At(shot.Left+320/scale,shot.Top+180/scale)+Vector3.back*10;
            if(t<3.65f)Pose(scene.reapers[0],Clamp(8+FloorToInt((t-Release)*13),0,11));
            float q=Clamp01((t-Release)/(Catch-Release));
            book.enabled=t>=Release&&t<Catch;
            if(book.enabled){
                book.sprite=poses[36+FloorToInt(q*12)];
                book.transform.position=At(Round(219+62*q),Round(252+q-52*q*(1-q))+56);
            }
            if(t>=Catch-.39f){
                int k=t<Catch?Clamp(5+FloorToInt((t-Catch)*13),0,4):
                    t<9.6f?Min(12,5+FloorToInt((t-Catch)*12)):
                    t<27.25f?Min(16,13+FloorToInt((t-9.6f)*9)):
                    t<29.9f?Min(22,17+FloorToInt((t-27.25f)*9)):t<30.05f?23:16;
                Pose(scene.reapers[1],12+k);
            }
            for(int i=4;i<=6;i++){
                float age=t-start[i];
                if(age>0&&age<1.5f){
                    if(age<.30f)Pose(scene.reapers[1],27);
                    float f=Sin(PI*age/1.5f);
                    scene.soulGlow.color=Color.Lerp(scene.soulGlow.color,new Color(1,.82f,.48f,1),f*(i-3)/3);
                }
            }
            LightRite(scene,t);
            Intercept(scene,t);
            int frame=FloorToInt(t*24);
            if(frame==tick)return;
            tick=frame;
            gate.enabled=t>=Gate;
            if(gate.enabled){
                portal.SampleRite(t-Gate);
            }
            bubble.enabled=false;
            for(int i=1;i<start.Length;i++)if(t>=start[i]&&t<end[i]){
                Say(i,t-start[i],end[i]-t);
                break;
            }
        }

        const float Impact=32.1f;
        static void Mark(MortalVillage.Reaper actor,float x){
            actor.body.transform.parent.position=At(Round(x),289);
        }
        // Relative to blade contact. Crouch, wind up, jump, claw, bind, recoil, land.
        static readonly float[] poseEnds={
            -.98f,-.87f,-.78f,-.69f,-.59f,-.53f,-.47f,-.40f,-.34f,-.27f,-.20f,-.13f,-.07f,-.02f,
            .16f,.26f,.46f,.54f,.62f,.72f,.81f,.91f,1.04f
        };
        void Intercept(MortalVillage scene,float t){
            var g=scene.reapers[0];
            var h=scene.reapers[1];
            float s=t-Impact;
            // Hold both sides on the contact cel, then release into the push back.
            if(s>0&&s<.47f)s=Max(0,s-.08f)*(.47f/.39f);
            g.light.enabled=s<-.31f;
            h.light.enabled=t<Impact-.94f;
            fiend.enabled=s>=-1.39f;
            sparks.enabled=t>=Impact&&t<Impact+.27f;
            shade.enabled=s>-.35f;
            if(!fiend.enabled){
                Mark(g,199);
                Mark(h,299);
                return;
            }
            // The talons reach (335,252) on the same held frame as the blade.
            float leap=SmoothStep(0,1,InverseLerp(-.53f,0,s));
            float knock=SmoothStep(0,1,InverseLerp(.47f,.93f,s));
            float brace=PixelCinema.Pan(s,.11f,.29f,0,5)-PixelCinema.Pan(s,.31f,.5f,0,5);
            float x=381+14*SmoothStep(0,1,InverseLerp(-1.12f,-.53f,s))-19*leap+46*knock-brace;
            float y=217+PixelCinema.Pan(s,-1.12f,-.53f,0,13)+51*leap*leap+7*SmoothStep(0,1,InverseLerp(.12f,.22f,s))
                -13*Sin(PI*leap)-24*Sin(PI*knock)+knock;
            fiend.transform.position=s< -1.12f?At(372,230):At(Round(x),Round(y));
            fiend.color=new Color(1,1,1,s< -1.12f?SmoothStep(0,1,(s+1.39f)*7):SmoothStep(.45f,1,(s+1.12f)*6));
            shade.transform.position=At(Round(x),294);
            shade.color=new Color(1,1,1,.82f*InverseLerp(241,286,y));
            int poseIndex=0;
            while(poseIndex<poseEnds.Length && s>=poseEnds[poseIndex])poseIndex++;
            if(s>=1.18f){
                float phase=Abs(Repeat(s-1.18f,2.4f)-1.2f);
                poseIndex=phase<.22f?26:phase<.60f?25:phase<.98f?24:23;
            }
            // The original four rows retain both actors and the contact sparks.
            int cell=poseIndex<12?24+poseIndex:poseIndex<15?44+poseIndex-12:48+poseIndex-15;
            fiend.sprite=action[s< -1.12f?47:cell];
            if(sparks.enabled){
                sparks.sprite=action[36+Min(7,FloorToInt((t-Impact)*30))];
                sparks.transform.position=At(335,308);
            }

            React(h,t);
            float advance=Clamp01((s+.31f)/.31f);
            Mark(g,199+115*(1-Pow(1-advance,1.6f))-brace-4*knock);
            if(g.light.enabled)return;
            if(s<-.105f){
                g.body.sprite=rush[Clamp(FloorToInt((s+.31f)*29),0,5)];
                return;
            }
            int block=s<0?Clamp(FloorToInt((s+.105f)*36),0,3):s<.13f?4:s<.2f?5:
                s<.32f?6:s<.4f?7:s<.47f?8:s<.66f?9:s<.86f?10:11;
            if(s>=4.43f&&s<5.95f)block=10;
            g.body.sprite=action[block];
        }

        // Use the dialogue clock, independent of the contact hold on the two combatants.
        static readonly float[] recoilEnds={
            -.87f,-.76f,-.67f,-.59f,-.49f,-.38f,-.27f,-.18f,-.09f,.14f,.23f,.35f,.65f,1.22f
        };
        static readonly float[] readyEnds={.11f,.24f,.33f,.44f,.53f,.61f,.69f,.78f,.9f};
        void React(MortalVillage.Reaper actor,float t){
            float sinceHit=t-Impact;
            float command=t-start[11];
            float retreat=PixelCinema.Pan(sinceHit,-.42f,.16f,299,259);
            float step=PixelCinema.Pan(command,.43f,.78f,0,4);
            Mark(actor,retreat+step);
            if(actor.light.enabled)return;
            int pose=0;
            while(pose<recoilEnds.Length&&sinceHit>=recoilEnds[pose])pose++;
            if(command>=0){
                int key=0;
                while(key<readyEnds.Length&&command>=readyEnds[key])key++;
                pose=14+key;
            }
            actor.body.sprite=action[pose<12?12+pose:60+pose-12];
        }

        void Say(int id,float age,float left){
            int row=glyphs.Length-(id*56+19)*768;
            int width=0,weight=0,count=0;
            for(int i=0;i<64&&glyphs[row+i].a!=0;i++){
                width+=glyphs[row+i].a;
                if(weight<=age*24)count=width;
                weight+=glyphs[row-768+i].a;
            }
            bool junior=id>=3&&id<=9;
            int x=shot.ScreenX(junior?299:id>=10?310:199);
            int y=Clamp(shot.ScreenY(233)-76,6,282);
            System.Array.Clear(strip,0,strip.Length);
            PixelStorySequence.PaintSpeech(strip,glyphs,id,x,55,age,left,width,count,
                junior?new Color32(89,239,221,255):new Color32(255,207,109,255),id==6||id==11,false);
            speech.SetPixels32(strip);
            speech.Apply(false);
            bubble.enabled=true;
            bubble.transform.localScale=Vector3.one/shot.Scale;
            bubble.transform.position=At(shot.Left,shot.Top+y/shot.Scale);
            if(count<width&&tick%3==0&&!type.isPlaying)type.Play();
        }
    }
}



