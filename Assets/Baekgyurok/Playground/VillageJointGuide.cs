using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        SpriteRenderer jointHud,jointShade;
        Texture2D jointCanvas;
        readonly Sprite[] prayer=new Sprite[3];
        readonly Sprite[] brace=new Sprite[6];
        readonly Sprite[] briefing=new Sprite[3];
        readonly Sprite[] reassurance=new Sprite[4];
        readonly Sprite[] stoneCast=new Sprite[4];
        readonly Sprite[] strideCast=new Sprite[16],chargeWater=new Sprite[24];
        const float PalmOpen=.24f;
        // First three cells are the approved full bodies. Paired cells start with Gangrim.
        const int Drive=0, OpenHand=2, PushOff=3, Plant=5, SwordBrake=7, SpearBrake=11, GatherHand=13;
        readonly Sprite[] chargeDust=new Sprite[24];
        readonly SpriteRenderer[] chargeWake=new SpriteRenderer[4];
        readonly Sprite[] stormReady=new Sprite[6];
        // Grounded sword 0-2, guard 3-5, spear idle 6, vault and landing 7-18.
        readonly Sprite[] laneChange=new Sprite[19];
        readonly Sprite[] guardStep=new Sprite[8];
        readonly Sprite[] shelter=new Sprite[12];
        readonly Sprite[] recovery=new Sprite[5];
        Color32[] jointInk,jointPixels,fireTitle,stormTitle;
        const int TitleWidth=240,TitleHeight=80;
        float[] paperGrain;

        // Use the equipped fighter's original effect-free full bodies. Ihyeon's
        // normal FlameRush already owns the windup, contact hold and recovery.
        void ShowStoneCast(float age)
        {
            int frame=age<.055f?0:age<.115f?1:age<.17f?2:age<.36f?3:age<.42f?2:age<.48f?1:0;
            training.Acting(1,stoneCast[frame]);
        }

        void ShowJointPoses()
        {
            var step=fight.joint.step;
            float t=fight.joint.age;
            var stone=fight.secondSpell;
            if(step==JointStep.None && fight.result==0 && stone.id==SpellId.Thunderstone &&
                stone.reaction==ResonanceId.None && !stone.ended && stone.age<.55f &&
                !training.Attacking(1) && !state[1].moving && state[1].dash<=0 && state[1].y<=0 &&
                !state[1].combat.fighter.Down)
                ShowStoneCast(stone.age);
            if(step==JointStep.Burn && t>=SealTime-.32f)
            {
                // Read the pressure wave before the whiteout. Set the ferrule down once.
                float lead=SealTime-t;
                training.Acting(0,lead>.21f?laneChange[1]:lead>.12f?shelter[3]:
                    lead>.04f?shelter[6]:shelter[5]);
                training.Acting(1,lead>.19f?shelter[8]:lead>.08f?laneChange[18]:shelter[11]);
                return;
            }
            if(step==JointStep.Finish)
            {
                float shock=fight.endTime-SealBreakDelay;
                if(fight.endTime>=EdictStart)return;
                // Ease the blade down, exhale, then lift the chin for the reply.
                Sprite sword=shock<0?shelter[5]:shock<.76f?shelter[4]:shock<.96f?shelter[5]:
                    shock<1.12f?shelter[6]:shock<1.24f?shelter[3]:shock<1.43f?shelter[7]:
                    shock<1.72f?shelter[0]:shock<2.02f?shelter[2]:shock<2.34f?recovery[0]:
                    shock<3.18f?recovery[1]:shock<3.69f?recovery[0]:
                    shock<4.48f?shelter[1]:shock<5.34f?shelter[2]:shock<5.87f?shelter[1]:shelter[0];
                // Keep the butt planted through both breaths. Recover after Gangrim.
                Sprite spear=shock<1.42f?shelter[11]:shock<1.61f?recovery[2]:
                    shock<1.91f?recovery[3]:shock<2.81f?recovery[4]:shock<3.38f?recovery[3]:
                    shock<4.13f?recovery[4]:shock<5.14f?recovery[3]:
                    shock<5.46f?recovery[2]:shock<5.93f?shelter[9]:shelter[8];
                training.Acting(0,sword);
                training.Acting(1,spear);
                return;
            }
            if(step>=JointStep.Rally && step<=JointStep.Stunned)
            {
                if(step==JointStep.Advance)
                {
                    // Keep the extended pose through slow motion, then plant before the input hold.
                    float remaining=ClashRun-t;
                    int swordFrame=remaining>.57f?Drive:remaining>.45f?Plant:remaining>.33f?SwordBrake:
                        remaining>.23f?SwordBrake+1:remaining>.14f?SwordBrake+2:SwordBrake+3;
                    int spearFrame=remaining>.51f?Drive+1:remaining>.36f?Plant+1:remaining>.22f?SpearBrake:
                        remaining>.08f?SpearBrake+1:GatherHand;
                    training.Acting(0,strideCast[swordFrame]);
                    training.Acting(1,strideCast[spearFrame]);
                    return;
                }
                // One planted step per fighter, with a short weapon recovery before the prompt.
                if(step==JointStep.Stunned && t>ShockApproachStart)
                {
                    int Cel(float start,float end,float u)=>Min(3,FloorToInt(4*InverseLerp(start,end,u)));
                    float sword=GuardStride(0,t), spear=GuardStride(1,t);
                    training.Acting(0,sword<.09f?laneChange[1]:
                        sword<.18f?strideCast[SwordBrake+2]:sword<.26f?strideCast[SwordBrake+1]:
                        sword<.62f?guardStep[Cel(.26f,.62f,sword)]:
                        sword<.94f?strideCast[SwordBrake+Cel(.62f,.94f,sword)]:laneChange[1]);
                    if(spear>0)
                        training.Acting(1,spear<.1f?laneChange[17]:spear<.21f?laneChange[16]:
                            spear<.7f?guardStep[4+Cel(.21f,.7f,spear)]:
                            spear<.85f?laneChange[16]:laneChange[17]);
                    return;
                }
                if(step==JointStep.Rally || step==JointStep.Assault)
                    for(int i=0;i<2;i++)
                        if(state[i].moving && state[i].y<=0)
                            training.PresentJointRun(i,FloorToInt(fight.poseTime*14+i*3)%8);
                // Stay low while waiting. Only the confirmed click starts the full lift.
                if(step==JointStep.Stone)
                {
                    training.Acting(0,stormReady[t<.13f?0:1]);
                    training.Acting(1,strideCast[GatherHand]);
                }
                else if(step==JointStep.Blade)
                    training.Acting(0,stormReady[t<.22f?1:2]);
                else if(step==JointStep.Cut)
                {
                    float swing=t-BladeRelease;
                    if(swing<-.10f)
                        training.Acting(0,stormReady[t<.15f?2:t<.33f?3:t<.49f?4:5]);
                    else if(swing<.18f)
                        training.PresentWindCast(swing<0?82:swing<.055f?83:swing<.115f?84:85);
                }
                // The shared spell clock continues across an immediate partner click.
                // Hold the open palm through the wait and release it on the sword stroke.
                if(step==JointStep.Blade || step==JointStep.Cut)
                {
                    float reach=step==JointStep.Blade?t:stone.age;
                    int pose=reach<.06f?GatherHand:reach<.15f?GatherHand+1:reach<PalmOpen?GatherHand+2:OpenHand;
                    if(step==JointStep.Cut && t>=BladeRelease+.07f)
                        pose=t<BladeRelease+.12f?GatherHand+2:t<BladeRelease+.18f?GatherHand+1:GatherHand;
                    training.Acting(1,strideCast[pose]);
                }
                if(step==JointStep.Assault)
                {
                    if(t<GuardBreak+.035f)training.Acting(0,village.rite.LastGuard(t));
                    else training.Acting(0,brace[t<BraceLanding?0:t<1.23f?1:t<1.39f?2:3]);
                    if(t>=GuardBreak)training.PresentBriefSpear(t<1.06f?66:t<1.43f?65:64);
                }
                if(step==JointStep.Brief)
                {
                    ShowBriefing(t);
                }
                return;
            }
            if(step>=JointStep.Rush && step<=JointStep.Burn && training.FlameRush(1))
            {
                float clock=state[1].combat.clock;
                // Grounded Hwando cels only. Keep the blade clear of the spear at contact.
                int pose=clock<.11f?40:clock<.18f?65:clock<.25f?64:
                    clock<.34f?100:clock<.43f?64:clock<.51f?65:clock<.58f?66:40;
                training.PresentWindCast(pose);
            }
            if((step==JointStep.Travel && t>=.92f) || step==JointStep.Flame)
            {
                // Keep the spear low after the landing, including a delayed partner input.
                int spear=step==JointStep.Flame?17:
                    t<1.04f?17:t<VaultStart?16:
                    t<VaultEnd?7+Min(8,FloorToInt(Vault(t)*9)):
                    t<VaultEnd+.13f?16:t<VaultEnd+.26f?17:
                    t<2.68f?6:t<2.82f?18:17;
                training.Acting(1,laneChange[spear]);
            }
            if(step==JointStep.Travel && t<1.08f)
                training.Acting(0,prayer[t<.14f || t>.96f?0:t<.32f || t>.8f?1:2]);
            else if(step==JointStep.Travel && t<2.32f)
            {
                // Face the threat through the backstep, then absorb the stop on bent knees.
                int guard=t<1.32f?(t<LaneCutIn?1:0):
                    t<LaneCutOut?(t<1.4f?3:t<1.51f?4:t<1.65f?5:t<1.78f?4:3):
                    t<1.96f?1:t<2.09f?0:t<2.22f?1:2;
                training.Acting(0,laneChange[guard]);
            }
            if(step==JointStep.Burn && !training.FlameRush(1) && t<1.28f)
                training.PresentBriefSpear(t<.63f?65:t<.98f?64:t<1.16f?65:66);
        }

        // Sample full-body cels from the shared dialogue clock, including late snapshots.
        void ShowBriefing(float t)
        {
            if(t>=BriefEnd-.13f)
            {
                training.Acting(0,strideCast[PushOff]);
                training.Acting(1,strideCast[PushOff+1]);
                return;
            }
            // The sword stays grounded through the stumble and the raised palm.
            if(t<3.32f)
            {
                Sprite pose=t<.53f?brace[3]:t<.88f?brace[4]:t<1.13f?brace[5]:
                    t<1.26f?brace[4]:t<1.59f?reassurance[0]:t<2.46f?reassurance[1]:
                    t<2.79f?brace[5]:t<3.08f?brace[1]:briefing[1];
                training.Acting(0,pose);
            }
            else if(t<4.89f)training.Acting(0,briefing[1]);
            else if(t>=12.79f && t<15.13f)
                training.Acting(0,t<13.54f || t>=15.02f?briefing[1]:
                    t<13.83f || t>=14.88f?briefing[2]:reassurance[3]);
            else if(t>=15.13f)
            {
                if(t<15.31f)training.PresentWindCast(40);
                else
                    training.Acting(0,stormReady[t<15.4f?1:t<15.49f?2:t<16.22f?3:t<16.3f?2:t<16.39f?1:0]);
            }
            else if(t>=9.28f && t<12.79f)
                training.Acting(0,stormReady[t<9.46f || t>=12.62f?1:0]);
            else if(t>=4.89f && t<9.28f)training.Acting(0,briefing[1]);

            if(t<CheckStart)training.PresentBriefSpear(64);
            else if(t<CheckArrival)
            {
                float stride=SmoothStep(0,1,InverseLerp(CheckStart,CheckArrival,t));
                training.PresentJointRun(1,Min(7,FloorToInt(stride*8)));
            }
            else if(t>=1.18f && t<2.82f)
            {
                if(t>=1.37f && t<2.54f)training.Acting(1,reassurance[2]);
                else training.PresentVillageWatch(t<1.28f || t>2.69f?1:2);
            }
            else training.PresentBriefSpear(40);
        }

        // Reconstruct the wake from the shared charge clock, including late snapshots.
        void ShowChargeWake()
        {
            foreach(var part in chargeWake)part.enabled=false;
            if(fight.joint.step!=JointStep.Advance)return;
            float t=fight.joint.age;
            int dir=fight.joint.facing;
            for(int i=0;i<2;i++)
            {
                var body=training.BattleBody(i);
                float span=i==0?2.14f:IhyeonBriefDistance-4.08f;
                for(int j=0;j<2;j++)
                {
                    var part=chargeWake[i*2+j];
                    bool dust=j==0;
                    float sample=dust?0:.19f;
                    float age=t-sample;
                    if(age<0)continue;
                    float lag=Round((ClashStride(t)-ClashStride(sample))*span*32);
                    var sheet=dust?chargeDust:chargeWater;
                    float u=age/(dust?.64f:.5f);
                    if(u>=1)continue;
                    part.sprite=sheet[FloorToInt(u*sheet.Length)];
                    lag+=dust?3:13;
                    float alpha=(1-u*u)*.88f;
                    part.color=dust?new Color(.84f,.66f,.65f,alpha):new Color(.8f,.88f,1,alpha);
                    part.transform.position=body.transform.position+new Vector3(-dir*lag/32,0,0);
                    part.sortingLayerID=body.sortingLayerID;
                    part.sortingOrder=body.sortingOrder-1;
                    part.flipX=dir<0;
                    part.enabled=true;
                }
            }
        }

        void PrepareJoint()
        {
            var stones=Resources.Load<Texture2D>("IhyeonStone");
            var strideSheet=Resources.Load<Texture2D>("JointBrake56");
            var laneSheet=Resources.Load<Texture2D>("JointVault56");
            var stepSheet=Resources.Load<Texture2D>("JointStep56");
            var shelterSheet=Resources.Load<Texture2D>("JointShelter56");
            var recoverySheet=Resources.Load<Texture2D>("JointRecover56");
            for(int i=0;i<recovery.Length;i++)
                recovery[i]=Sprite.Create(recoverySheet,new Rect(i*144,0,144,56),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<shelter.Length;i++)
                shelter[i]=Sprite.Create(shelterSheet,new Rect(0,shelterSheet.height-(i+1)*56,144,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<guardStep.Length;i++)
                guardStep[i]=Sprite.Create(stepSheet,new Rect(i%4*144,(1-i/4)*56,144,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<laneChange.Length;i++)
                laneChange[i]=Sprite.Create(laneSheet,new Rect(0,laneSheet.height-(i+1)*56,144,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<strideCast.Length;i++)
                strideCast[i]=Sprite.Create(strideSheet,new Rect(0,strideSheet.height-(i+1)*56,128,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            var water=Resources.Load<Texture2D>("JointSplash");
            var grit=Resources.Load<Texture2D>("HeukgwiDust");
            for(int i=0;i<chargeDust.Length;i++)
            {
                int frame=i+3;
                chargeDust[i]=Sprite.Create(grit,new Rect(frame%5*176,grit.height-(1+frame/5)*80+18,176,62),
                    new Vector2(.5f,0),64,0,SpriteMeshType.FullRect);
            }
            for(int i=0;i<chargeWater.Length;i++)
                chargeWater[i]=Sprite.Create(water,new Rect(i%4*44,(5-i/4)*25,44,25),
                    new Vector2(.5f,.22f),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<chargeWake.Length;i++)
            {
                var part=new GameObject("Joint charge wake").AddComponent<SpriteRenderer>();
                part.transform.SetParent(runtimeRoot,false);
                part.enabled=false;
                chargeWake[i]=part;
            }
            for(int i=0;i<stoneCast.Length;i++)
                stoneCast[i]=Sprite.Create(stones,new Rect(i*144,0,144,128),
                    new Vector2(.5f,.125f),32,0,SpriteMeshType.FullRect);
            var readySheet=Resources.Load<Texture2D>("GangrimStormReady");
            for(int i=0;i<stormReady.Length;i++)
                stormReady[i]=Sprite.Create(readySheet,new Rect(i%3*96,(1-i/3)*84,96,84),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            var impacts=Resources.Load<Texture2D>("GangrimBrace");
            for(int i=0;i<brace.Length;i++)
                brace[i]=Sprite.Create(impacts,new Rect(0,(brace.Length-1-i)*56,144,56),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            var poses=Resources.Load<Texture2D>("JointBrief");
            var gestures=Resources.Load<Texture2D>("JointReassure56");
            for(int i=0;i<reassurance.Length;i++)
                reassurance[i]=Sprite.Create(gestures,new Rect(i*144,0,144,56),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            for(int i=0;i<briefing.Length;i++)
                briefing[i]=Sprite.Create(poses,new Rect(0,(briefing.Length-1-i)*56,144,56),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            var sheet=Resources.Load<Texture2D>("GangrimPrayer56");
            for(int i=0;i<prayer.Length;i++)
                prayer[i]=Sprite.Create(sheet,new Rect(64*i,0,64,56),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            fireTitle=Resources.Load<Texture2D>("PurgatoryTitle").GetPixels32();
            stormTitle=Resources.Load<Texture2D>("StormResonanceTitle").GetPixels32();
            paperGrain=new float[fireTitle.Length];
            for(int p=0;p<paperGrain.Length;p++)
                paperGrain[p]=PerlinNoise((p%TitleWidth)*.11f,(p/TitleWidth)*.26f);
            jointInk=Resources.Load<Texture2D>("ResonanceGuide").GetPixels32();
            // Carry the first lesson's mouse lettering through the entire reveal.
            for(int y=80;y<103;y++)
            {
                int row=jointInk.Length-(y+1)*768;
                System.Array.Copy(jointInk,row+420,jointInk,row+127,39);
            }
            jointPixels=new Color32[640*256];
            jointCanvas=new Texture2D(640,256,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
            jointHud=new GameObject("Resonance guide").AddComponent<SpriteRenderer>();
            jointHud.transform.SetParent(runtimeRoot,false);
            jointHud.sprite=Sprite.Create(jointCanvas,new Rect(0,0,640,256),Vector2.up,32,0,SpriteMeshType.FullRect);
            jointHud.sortingOrder=90;
            var inkShader=Resources.Load<Shader>("ResonanceInk");
            if(inkShader && inkShader.isSupported)titleInkMaterial=new Material(inkShader);
            for(int i=0;i<titleWakes.Length;i++)
            {
                var wake=new GameObject("Resonance ink wake").AddComponent<SpriteRenderer>();
                wake.transform.SetParent(jointHud.transform,false);
                if(titleInkMaterial)wake.sharedMaterial=titleInkMaterial;
                wake.sortingOrder=89;
                wake.enabled=false;
                titleWakes[i]=wake;
            }
            jointHud.enabled=false;
            jointShade=new GameObject("Resonance focus").AddComponent<SpriteRenderer>();
            jointShade.transform.SetParent(runtimeRoot,false);
            jointShade.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),Vector2.one*.5f,1,0,SpriteMeshType.FullRect);
            jointShade.transform.localScale=new Vector3(22,13,1);
            jointShade.sortingOrder=-3;
            jointShade.enabled=false;
        }

        void JointPart(int u,int v,int w,int h,int x,int y,float opacity=1,bool trimOnly=false)
        {
            for(int j=0;j<h;j++)
            {
                int src=jointInk.Length-(v+j+1)*768+u;
                int dst=(255-y-j)*640+x;
                for(int i=0;i<w;i++)
                {
                    var ink=jointInk[src+i];
                    if(ink.a==0 || (trimOnly && ink.r<80))continue;
                    ink.a=(byte)RoundToInt(ink.a*opacity);
                    jointPixels[dst+i]=ink;
                }
            }
        }

        // C guide atlas: the action and the owner are independent (both use D and LMB).
        void DrawJointCue(JointStep step,float age,float scale)
        {
            const int panelY=42;
            bool complete=false;
            switch(step)
            {
                case JointStep.Stone:
                case JointStep.Wind:
                case JointStep.Flame:
                    break;
                case JointStep.Blade:
                    // The next input is live immediately. Only the outgoing owner holds the seal.
                    if((!online || selected==1) && age<SealDuration)
                    {
                        step=JointStep.Stone;
                        complete=true;
                    }
                    else if(!online || selected==1)age-=SealDuration;
                    break;
                case JointStep.Cut:
                    step=JointStep.Blade;
                    complete=true;
                    break;
                case JointStep.Travel:
                    step=JointStep.Wind;
                    complete=true;
                    break;
                case JointStep.Impact:
                    age+=RushContact;
                    goto case JointStep.Rush;
                case JointStep.Rush:
                    step=JointStep.Flame;
                    complete=true;
                    break;
                default:return;
            }
            int actor=step==JointStep.Stone || step==JointStep.Flame?1:0;
            bool wait=online && selected!=actor;
            if(complete && (wait || age>=SealDuration))return;
            bool mouse=step==JointStep.Blade || step==JointStep.Flame;
            int u=(step==JointStep.Stone || step==JointStep.Blade?384:0)+(wait?192:0);
            int row=mouse?56:0;
            float open=complete?1:Clamp01(age*7);
            int half=RoundToInt(96*open*(2-open));
            float opacity=complete?1-InverseLerp(.46f,SealDuration,age):wait?.84f:1;
            JointPart(u+96-half,row,2*half,56,320-half,panelY,opacity);
            if(wait)return;

            if(complete)
            {
                float fall=Clamp01(age/.09f);
                int frame=age<.09f?Min(2,(int)(fall*3)):age<.145f?3:4;
                int drop=frame==3?2:-RoundToInt(16*(1-fall*fall));
                JointPart(385+64*frame,509,63,63,373,panelY-23+drop,opacity);
                if(age>=.105f)return;
            }
            float phase=Repeat(age,1.28f);
            bool pressed=complete || (phase>.82f && phase<.96f);
            int x=Clamp(320+RoundToInt((state[actor].x-view.transform.position.x)*32/scale),32,608);
            int head=RoundToInt(180-(Floor+1.84f-view.transform.position.y)*32/scale);
            int y=head-40+RoundToInt(2*Sin(age*5))+(pressed?2:0);
            int cap=mouse || actor==1?384:0;
            JointPart(cap+(pressed?64:0),mouse?160:116,64,40,x-32,Clamp(y,0,216),open);
        }


        // Both clients sample the same spell sheets and the lesson clock, never local input time.
        Material titleInkMaterial;
        readonly SpriteRenderer[] titleWakes=new SpriteRenderer[4];

        void PaintJointTitle(float age,bool storm=false)
        {
            const int top=40;
            float t=age-(storm?.29f:.38f);
            float duration=storm?1.14f:1.91f;
            if(t<=0 || t>=duration)return;
            float progress=t/(storm?.24f:.39f);
            float flash=1-Clamp01(Abs(t-(storm?.40f:.54f))/.13f);
            float fade=SmoothStep(0,1,(duration-t)/.28f);
            float sweep=(t-(storm?.26f:.4f))/(storm?.32f:.54f);
            var sheet=storm?stormTitle:fireTitle;
            for(int p=0;p<sheet.Length;p++)
            {
                Color32 ink=sheet[p];
                if(ink.a==0)continue;
                int x=p%TitleWidth,y=p/TitleWidth;
                float grain=paperGrain[p];
                float across=(x-y*.28f+grain*28)/TitleWidth;
                bool seal=x>=(storm?186:163) && x<=(storm?204:179) && y>=21 && y<=38 &&
                    ink.r>65 && ink.g<ink.r*.63f && ink.b<ink.r*.48f;
                bool lettering=ink.r>100 && ink.g>75 && !seal;
                float delay=lettering?.27f:0;
                float edge=storm?across:Abs(across-.5f)*1.55f;
                float reveal=SmoothStep(0,1,(progress-delay-edge*.72f)/.26f);
                float dry=SmoothStep(0,1,(duration-t-.13f*grain)/.16f);
                if(lettering && y<53)
                {
                    float light=Clamp01((ink.r-110)/145f);
                    float ramp=Clamp01(.58f*light+.42f*InverseLerp(12,52,y));
                    Color shade=storm?Color.Lerp(new Color(.18f,.57f,1),new Color(.95f,1,1),ramp):
                        Color.Lerp(new Color(1,.24f,.05f),new Color(1,.96f,.61f),ramp);
                    float glint=Clamp01(1-Abs(across-sweep)*7);
                    Color tone=Color.Lerp(shade,Color.white,Max(glint,.54f*flash));
                    tone.a=ink.a/255f;
                    ink=tone;
                }
                ink.a=(byte)RoundToInt(ink.a*reveal*dry);
                if(ink.a!=0)jointPixels[(256-top-TitleHeight+y)*640+200+x]=ink;
            }
            // Gold flourishes from the C guide flank the common heading.
            float trim=SmoothStep(0,1,progress-.4f)*fade;
            JointPart(29,10,22,10,278,top+14,trim,true);
            JointPart(141,10,22,10,340,top+14,trim,true);
            if(!titleInkMaterial)return;
            for(int i=0;i<titleWakes.Length;i++)
            {
                int side=i%2==0?-1:1;
                float u=(t-.03f*i)/(storm?.56f:1.05f);
                if(u<=0 || u>=1)continue;
                float reach=1-Pow(1-u,3);
                var part=titleWakes[i];
                part.enabled=true;
                part.sprite=spellFrames[(int)(storm?Art.Discharge:Art.SealWrap),FloorToInt(u*35)];
                int dx=RoundToInt(storm?48+reach*72:30+reach*61);
                int dy=RoundToInt((i<2?12:32)-(storm?16:42)*u);
                part.transform.localPosition=new Vector3(320+side*dx,-top-40-dy,0)/32;
                part.flipX=side<0;
                part.transform.localScale=storm?new Vector3(2,1,1):new Vector3(1,.5f,1);
                float a=SmoothStep(0,1,u*6)*SmoothStep(0,1,(1-u)*2)*fade;
                part.color=storm?new Color(.36f,.82f,1,a):new Color(1,i<2?.77f:.42f,.33f,a*.72f);
            }
        }


        void ShowJoint()
        {
            var step=fight.joint.step;
            float t=step==JointStep.Finish?fight.endTime:fight.joint.age;
            jointHud.enabled=false;
            foreach(var wake in titleWakes)wake.enabled=false;
            jointShade.enabled=step!=JointStep.None && (step!=JointStep.Finish || t<1.35f);
            if(jointShade.enabled)
            {
                float shade=step==JointStep.Rally?.42f*SmoothStep(0,1,t*2):
                    step==JointStep.Travel?.42f+.31f*(1-SmoothStep(0,1,InverseLerp(.32f,.69f,t))):
                    step==JointStep.Advance?.42f+.24f*ClashStride(t)+.19f*Exp(-Pow((t-.64f)/.14f,2)):
                    step==JointStep.Stone || step==JointStep.Blade?.66f:
                    step==JointStep.Cut?.66f+.14f*SmoothStep(0,1,t/BladeRelease):
                    step==JointStep.Lightning?.8f-.22f*SmoothStep(0,1,t/ShockDrop):
                    step==JointStep.Stunned?.58f-.16f*SmoothStep(0,1,t/1.35f):
                    step==JointStep.Rush?.42f+.38f*SmoothStep(0,1,t/RushContact):
                    step==JointStep.Impact?.8f:step==JointStep.Burn?.8f-.60f*SmoothStep(0,1,InverseLerp(.16f,.37f,t))+.22f*SmoothStep(0,1,InverseLerp(.37f,.78f,t)):.42f;
                if(step==JointStep.Burn)shade+=.67f*Gather(t);
                if(step==JointStep.Finish)shade=.65f*(1-SmoothStep(0,1,InverseLerp(.18f,1.35f,t)));
                jointShade.sortingOrder=-3;
                float exposure=Clamp01(jointExposure*.55f);
                Color tint=Color.Lerp(new Color(.025f,.012f,.06f),jointHue,.105f*exposure);
                tint.a=Clamp01(shade)*(1-.62f*exposure);
                jointShade.color=tint;
            }
            if(step==JointStep.None || step==JointStep.Rally || step==JointStep.Assault ||
                step==JointStep.Advance || step==JointStep.Finish && t>=5.6f ||
                step==JointStep.Burn && t>2.47f)return;

            jointHud.enabled=true;
            jointHud.transform.position=view.transform.position+new Vector3(-10,180/32f,10);
            bool screenSpace=step==JointStep.Brief || step==JointStep.Wind || step==JointStep.Flame || step==JointStep.Travel ||
                step==JointStep.Finish || step>=JointStep.Stone && step<=JointStep.Lightning ||
                step==JointStep.Rush || step==JointStep.Impact || step==JointStep.Burn && t<.56f;
            float scale=screenSpace?view.orthographicSize/5.625f:1;
            jointHud.transform.localScale=new Vector3(scale,scale,1);
            if(screenSpace)
                jointHud.transform.position=view.transform.position+new Vector3(-10*scale,180/32f*scale,10);
            else if(view.orthographicSize<5.625f)
                jointHud.transform.position=new Vector3(-10,180/32f,0);
            System.Array.Clear(jointPixels,0,jointPixels.Length);
            if(step!=JointStep.Cut || t<.29f)DrawJointCue(step,t,scale);
            if(step==JointStep.Cut)PaintJointTitle(Min(t,BladeRelease),true);
            if(step==JointStep.Lightning)PaintJointTitle(BladeRelease+t,true);
            int X(int i)=>Clamp(320+RoundToInt((state[i].x-(screenSpace?view.transform.position.x:0))*32/scale),34,606);
            void Say(int id,int who,float age,float left)
            {
                int row=jointInk.Length-((12+id)*56+19)*768;
                int width=0,visible=0,cost=0;
                for(int i=0;i<64 && jointInk[row+i].a>0;i++)
                {
                    width+=jointInk[row+i].a;
                    if(cost<=age*24)visible=width;
                    cost+=jointInk[row-768+i].a;
                }
                // Project the hat top first, then leave a fixed gap for the tail.
                int anchor=step==JointStep.Brief
                    ?RoundToInt(180-(Floor+56f/32-view.transform.position.y)*32/scale)-20
                    :screenSpace?RoundToInt(180-(Floor+2.7f-view.transform.position.y)*32/scale):195;
                PixelStorySequence.PaintSpeech(jointPixels,jointInk,12+id,id==6?320-190*fight.joint.facing:X(who),
                    id==6?160:anchor,age,left,width,visible,
                    who==0?new Color32(255,207,109,255):new Color32(89,239,221,255),id==1||id==5||id==6||id==12,id==1||id==10);
            }
            if(step==JointStep.Brief)
            {
                if(t>=0.56f && t<2.65f)Say(1,1,t-0.56f,2.65f-t);
                if(t>=2.84f && t<4.48f)Say(2,0,t-2.84f,4.48f-t);
                if(t>=4.92f && t<6.88f)Say(3,0,t-4.92f,6.88f-t);
                if(t>=7f && t<9.16f)Say(4,0,t-7f,9.16f-t);
                if(t>=9.28f && t<10.46f)Say(9,0,t-9.28f,10.46f-t);
                if(t>=10.6f && t<13.24f)Say(10,1,t-10.6f,13.24f-t);
                if(t>=13.76f && t<15.14f)Say(11,0,t-13.76f,15.14f-t);
                if(t>=15.68f && t<16.9f)Say(12,0,t-15.68f,16.9f-t);
            }
            if(step==JointStep.Travel && t>LaneCutOut && t<3.24f)Say(5,0,t-LaneCutOut,3.24f-t);
            if(step==JointStep.Rush || step==JointStep.Impact || step==JointStep.Burn && t<.22f)
                Say(6,1,step==JointStep.Rush?t:step==JointStep.Impact?t+RushContact:t+RushContact+.13f,
                    step==JointStep.Burn?.22f-t:1);
            if(step==JointStep.Burn)PaintJointTitle(t);
            if(step==JointStep.Finish && t>1.45f)
            {
                if(t<3.12f)Say(7,1,t-1.45f,3.12f-t);
                else Say(8,0,t-3.12f,5.6f-t);
            }
            jointCanvas.SetPixels32(jointPixels);
            jointCanvas.Apply(false);
        }
    }
}
