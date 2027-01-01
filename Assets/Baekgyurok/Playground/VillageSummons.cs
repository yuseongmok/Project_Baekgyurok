using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    public sealed partial class VillageRite
    {
        static readonly int EdictGrade=Shader.PropertyToID("_EdictGrade");
        internal Vector2 TrackingCenter { get; private set; }
        internal void GradeEdict(float weight)
        {
            if(!villageDepth)return;
            villageDepth.SetFloat(EdictGrade,weight);
        }
    }

    public sealed partial class TrainingPlayground
    {
        // KingEdict contains complete coloured lettering. Reveal only the occupied span of each row.
        static readonly (float start,float end,int top,int height,float y,int span)[] decree={
            (3f,8.54f,0,144,90,186),
            (8.84f,16.59f,144,54,74,158),(12.7f,16.59f,198,90,106,164),
            (16.93f,24.32f,288,54,74,110),(20.14f,24.32f,342,90,106,146)
        };
        // Syllable boundaries on the original 640 px lettering sheet, including spaces.
        static readonly int[][] inkStops={
            new[]{228,245,261,279,297,314,331,347,364,381,397,414},
            new[]{242,259,279,297,315,331,350,367,384,399},
            new[]{242,259,276,293,311,328,350,367,384,402},
            new[]{266,286,303,320,339,357,374},
            new[]{248,266,283,301,320,339,357,375,393}
        };
        static readonly int Brush=Shader.PropertyToID("_Brush");
        static readonly int BrushPath=Shader.PropertyToID("_BrushPath");
        static readonly int BrushTime=Shader.PropertyToID("_BrushTime");
        static readonly string[] inkRows={"저승의모든사자는들으라","지금이시각을기하여","비상소집령을내린다","전사자는즉시","저승으로귀환하라"};
        sealed class PenTiming
        {
            // Timing guides only. Visibility is always limited to the original sheet alpha.
            internal readonly Vector4[] segments=new Vector4[24], times=new Vector4[24];
            internal int count;
            internal float duration;
            internal PenTiming(string notation)
            {
                foreach(string stroke in notation.Split(';'))
                {
                    Vector2 last=default;
                    bool first=true;
                    foreach(string point in stroke.Split(' '))
                    {
                        var pair=point.Split(',');
                        Vector2 next=new Vector2(int.Parse(pair[0]),int.Parse(pair[1]));
                        if(!first)
                        {
                            float travel=Vector2.Distance(last,next);
                            segments[count]=new Vector4(last.x,last.y,next.x,next.y);
                            times[count++]=new Vector4(duration,travel,0,0);
                            duration+=travel;
                        }
                        first=false;
                        last=next;
                    }
                    duration+=2.4f;
                }
                duration+=4;
            }
        }
        readonly PenTiming[][] pens=new PenTiming[inkRows.Length][];
        readonly float[] rowLengths=new float[inkRows.Length];
        void LoadPenTiming()
        {
            var guides=new System.Collections.Generic.Dictionary<char,PenTiming>();
            foreach(string row in Resources.Load<TextAsset>("KingEdictTiming").text.Split('\n'))
                if(row.Length>2)guides.Add(row[0],new PenTiming(row.Substring(2).Trim()));
            for(int r=0;r<inkRows.Length;r++)
            {
                rowLengths[r]=0;
                pens[r]=new PenTiming[inkRows[r].Length];
                for(int g=0;g<pens[r].Length;g++)
                {
                    pens[r][g]=guides[inkRows[r][g]];
                    rowLengths[r]+=pens[r][g].duration;
                }
            }
        }
        SpriteRenderer[] royalInk;
        Material edictInk;
        MaterialPropertyBlock inkState;
        static readonly int InkPhase=Shader.PropertyToID("_InkPhase");

        // Shared timing for the lettering accents, camera recoil and sound.
        internal const float EdictOrderHit=11.43f, EdictReturnHit=21.05f, EdictRelease=23.95f;
        internal static float EdictBeat(float elapsed)
        {
            // Stretch only the writing passages, preserving the final reaction and gate beats.
            elapsed-=Clamp01((elapsed-3.2f)/3.3f)
                +2.6f*Clamp01((elapsed-8.84f)/5.31f)
                +2.1f*Clamp01((elapsed-16.93f)/4.76f);
            float Hold(float at)=>Clamp01((elapsed-at)/2.5f)*1.5f;
            return elapsed-Hold(4)-Hold(9.7f)-Hold(15.2f);
        }
        bool edictActive;
        internal float EdictWindPause=>fight.joint.step==JointStep.Finish?
            Clamp(fight.endTime-EdictStart-.72f,0,23.8f):0;

        internal float EdictDistance
        {
            get
            {
                if(fight.joint.step!=JointStep.Finish)return 0;
                float elapsed=fight.endTime-EdictStart;
                return SmoothStep(0,1,InverseLerp(.16f,1.48f,elapsed))
                    *(1-SmoothStep(0,1,InverseLerp(EdictRelease,29.35f,elapsed)));
            }
        }

        // Let the messenger lead the village bed out; the portal has its own voices.
        internal float PassageFade=>fight.joint.step==JointStep.Finish
            ?SmoothStep(0,1,InverseLerp(CourtCut-.4f,CourtBlack,fight.endTime-SummonsStart)):0;

        void PrepareEdict(System.Func<string,int,SpriteRenderer> layer)
        {
            LoadPenTiming();
            var text=Resources.Load<Texture2D>("KingEdict");
            inkState=new MaterialPropertyBlock();
            edictInk=new Material(Resources.Load<Shader>("EdictInk"));
            edictInk.SetTexture("_Ash",Resources.Load<Texture2D>("SpellSealAsh"));
            royalInk=new SpriteRenderer[decree.Length];
            for(int i=0;i<decree.Length;i++)
            {
                var line=decree[i];
                var label=royalInk[i]=layer("Yeomra edict",86);
                label.sharedMaterial=edictInk;
                label.sprite=Sprite.Create(text,new Rect(0,text.height-line.top-line.height,640,line.height),
                    Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
                label.enabled=false;
            }
        }

        void HideEdict()
        {
            if(!edictActive)return;
            edictActive=false;
            foreach(var ink in royalInk)ink.enabled=false;
            village.rite.GradeEdict(0);
        }

        void ShowEdict(float elapsed)
        {
            edictActive=true;
            float u=EdictBeat(elapsed);
            float Fade(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,u));
            float weight=Fade(1.38f,4.12f)*(1-Fade(14.12f,19.92f));
            float Strike(float at)=>SmoothStep(0,1,InverseLerp(at-.08f,at,elapsed))
                *(1-SmoothStep(0,1,InverseLerp(at,at+.61f,elapsed)));
            float pulse=Strike(1.36f)+Strike(3.12f)+Strike(EdictOrderHit)+Strike(EdictReturnHit)+Strike(EdictRelease);
            village.rite.GradeEdict(weight);
            Vector2 source=new Vector2(-83,121)/32f;
            // Keep the words in the two players' shared field of view, above the skyline.
            float scale=view.orthographicSize/5.625f;
            Vector3 center=village.rite.TrackingCenter;
            for(int i=0;i<decree.Length;i++)
            {
                var line=decree[i];
                var label=royalInk[i];
                // Speed up the pen and line break together, keeping the scatter and audio on scene time.
                const float penSpeed=1.56f;
                float commandStart=i>0 && i%2==0?decree[i-1].start:line.start;
                float age=(elapsed-commandStart)*penSpeed-(line.start-commandStart);
                label.enabled=age>=0 && elapsed<line.end;
                if(!label.enabled)continue;
                label.transform.localScale=Vector3.one*scale;
                label.transform.position=center+Vector3.up*((180-line.y-26)*scale/32);
                float write=i switch {0=>5.35f,1=>3.65f,2=>4.35f,3=>2.95f,_=>3.95f};
                float scatter=Clamp01(1-(line.end-elapsed)/1.12f);
                var stops=inkStops[i];
                float cursor=Clamp01(age/write)*rowLengths[i];
                int glyph=0;
                while(glyph<pens[i].Length-1 && cursor>=pens[i][glyph].duration)
                    cursor-=pens[i][glyph++].duration;
                var pen=pens[i][glyph];
                inkState.SetVector(Brush,new Vector4(stops[glyph],stops[glyph+1],cursor,pen.count));
                inkState.SetVectorArray(BrushPath,pen.segments);
                inkState.SetVectorArray(BrushTime,pen.times);
                inkState.SetVector(InkPhase,new Vector4(Clamp01(age/write),scatter,line.span,line.top+line.height*.5f));
                label.SetPropertyBlock(inkState);
            }
            ShowEdictReaction(u);
            float reflected=SmoothStep(0,1,InverseLerp(.24f,1,weight));
            var crimson=new Color(1,.095f,.045f);
            jointLight.Sample(source,crimson,18,reflected*(.98f+.27f*pulse));
            village.rite.LightResonance(source,crimson,reflected*(.56f+.14f*pulse),16);
        }
        internal const float EdictStart=6.4f, SummonsStart=EdictStart+30.2f;
        // Entire 144x56 cels. Ihyeon looks left while his spear stays to the right.
        // Only the arrival of the portal turns his actual weapon facing.
        const int SkyGaze=8;
        readonly Sprite[] edictReaction=new Sprite[SkyGaze+1];
        void ShowEdictReaction(float beat)
        {
            int notice=beat switch
            {
                <.36f => 0,
                <1.26f => 1,
                <1.54f => 2,
                <14.12f => 3,
                <14.44f => 2,
                <14.82f => 1,
                _ => 0
            };
            int glance=beat switch
            {
                <.89f => 4,
                <1.06f => 5,
                <1.24f => 6,
                <2.14f => 7,
                <14.66f => SkyGaze,
                _ => 7
            };
            training.Acting(0,edictReaction[notice]);
            if(glance==4)training.PresentVillageWatch(0);
            else training.Acting(1,edictReaction[glance]);
        }
        const float GateX=-7.85f, CourtCut=16f, CourtBlack=CourtCut+.32f, SummonsEnd=CourtCut+2f;
        const int EnvoyPoseCount=12;
        readonly Sprite[] escortFrames=new Sprite[2*EnvoyPoseCount];
        // Each officer has three rows of complete cels, including the turn toward the gate.
        static readonly (float at,int cel)[] reportMotion={
            // Finish calling out before doubling over. Recover during Gangrim's question.
            (1.31f,4),(1.53f,5),(1.69f,7),(1.88f,6),(2.18f,7),(2.43f,5),
            (2.92f,7),(3.16f,6),(3.66f,7),(4.05f,5),(4.46f,7),(4.83f,5),
            (5.24f,8),(5.71f,9),(5.97f,11),
            // Keep the hand at the chest. Bow once when announcing the king.
            (8.22f,9),(8.53f,10),(9.14f,9),(9.46f,11),
            (10.98f,9),(11.21f,11),(13.68f,9),(14.02f,8),
            (15.72f,5),(16.02f,4)
        };
        static readonly (float at,int cel)[] guardMotion={
            // Check the village, then hold a quiet watch at the threshold.
            (1.52f,4),(1.66f,5),(1.86f,6),(2.31f,7),(2.52f,8),(2.74f,9),
            (5.06f,8),(5.29f,7),(5.49f,6),
            (6.41f,7),(6.59f,8),(6.87f,9),
            // Look back for acknowledgement, then face the gate until departure.
            (9.62f,8),(9.82f,7),(10.02f,6),(10.76f,7),(10.92f,8),
            (11.09f,9)
        };

        static int MessengerCel(int actor,float time,float arrival,float exit)
        {
            int first=actor*EnvoyPoseCount;
            if(time>=exit)return first+(1+FloorToInt((time-exit)*14))%4;
            var poses=actor==0?reportMotion:guardMotion;
            for(int k=poses.Length-1;k>=0;k--)
                if(time>=poses[k].at)return first+poses[k].cel;
            return first+FloorToInt(Max(0,time-arrival)*(actor==0?13:15))%4;
        }
        readonly SpriteRenderer[] envoys=new SpriteRenderer[2];
        SpriteRenderer recallGate,passageVeil,courtFade,courtTitle;
        GuimunPortal recallPortal;
        Color32[] recallInk;
        readonly int[] recallWidths=new int[10];
        readonly int[,] recallReveal=new int[10,64];
        readonly System.Collections.Generic.List<float> recallKeys=new();
        int nextRecallKey;

        static bool UrgentLine(int index)=>index==0 || index==2 || index==4 || index==6;

        // Slot zero is reserved by PaintSpeech. Rows follow EdictDialogue.png. Negative times precede the gate.
        static readonly (float start,float end,int actor)[] dispatch={
            (1.04f,2.90f,2),    // 강림님! 무사하셨군요!
            (3.02f,5.85f,0),    // 저승에 대체 무슨 일이 벌어진 거야?
            (5.98f,8.31f,2),    // 설명드릴 시간이 없습니다!
            (8.46f,11.03f,2),   // 대왕께서 대좌에 납시었습니다.
            (11.16f,13.90f,2),  // 어서 이동하셔야 합니다!
            (14.05f,CourtCut,0),  // ……가자, 이현아.
            (0,0,1),            // Unused row 7 in EdictDialogue.
            (-5.38f,-3.24f,1),  // ……방금, 이건……?
            (-2.92f,-.54f,0)    // ……대왕께서 직접……?
        };

        const float SwordTurn=.32f, SpearTurn=.51f;
        readonly Sprite[] gateWatch=new Sprite[4];
        const float LookToPartner=14.47f;
        readonly Sprite[] commandPoses=new Sprite[20];

        // Reverse the original draw, lower the gaze through the turn, then signal on "가자".
        void ShowRecallOrder(float t)
        {
            if(t<8.94f)return;
            int cel;
            if(t<9.54f)cel=11-Clamp(FloorToInt((t-8.94f)*20),0,11);
            else if(t<13.84f)
                cel=t<9.73f?14:t<9.88f?13:t<10.24f?12:t<10.55f?13:14;
            else if(t<LookToPartner)cel=t<14.26f?13:12;
            else
                cel=t<14.56f?12:t<14.66f?13:t<14.78f?14:
                    t<14.86f?19:t<14.97f?18:t<15.48f?17:t<15.61f?18:t<15.76f?19:14;
            training.Acting(0,commandPoses[cel]);
        }

        // Complete armed cels only. Both clients sample the same time even after a skipped frame.
        void ShowGateWatch(float t)
        {
            if(t<SwordTurn)training.Acting(0,edictReaction[0]);
            if(t<SpearTurn)training.Acting(1,edictReaction[t<.37f?7:6]);
            if(t>=SwordTurn && t<2.18f)
            {
                int blade=t<.41f?0:t<.50f?1:t<.61f?2:
                    t<1.18f?3:t<1.28f?2:t<1.41f?1:0;
                training.Acting(0,gateWatch[blade]);
            }
            if(t>=SpearTurn)
            {
                int spear=t<.59f?0:t<.70f?1:t<.82f?2:
                    t<1.44f?3:t<1.63f?2:t<1.87f?1:0;
                training.PresentVillageWatch(spear);
            }
        }

        void AdvanceSummons(float t)
        {
            int dir=fight.joint.facing;
            for(int i=0;i<2;i++)
            {
                ref var m=ref state[i];
                bool turn=i==1?t>=SpearTurn:t>=SwordTurn && t<LookToPartner;
                m.facing=turn?-dir:dir;
                m.moving=false;
            }
        }

        void PrepareSummons()
        {
            SpriteRenderer Layer(string label,int order)
            {
                var layer=new GameObject(label).AddComponent<SpriteRenderer>();
                layer.transform.SetParent(runtimeRoot,false);
                layer.sortingOrder=order;
                return layer;
            }
            var reactionSheet=Resources.Load<Texture2D>("EdictReaction56");
            for(int i=0;i<SkyGaze;i++)
                edictReaction[i]=Sprite.Create(reactionSheet,new Rect(i%4*144,(1-i/4)*56,144,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            edictReaction[SkyGaze]=Sprite.Create(Resources.Load<Texture2D>("IhyeonEdictSky56"),
                new Rect(0,0,144,56),new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            var watch=Resources.Load<Texture2D>("GateWatch56");
            for(int i=0;i<gateWatch.Length;i++)
            {
                gateWatch[i]=Sprite.Create(watch,new Rect(i%4*144,(2-i/4)*56,144,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            }
            // Original full figures: AmbushCast 72–83, QuartersC 0–4, RiteCast 9–11.
            var order=Resources.Load<Texture2D>("SummonsOrder56");
            for(int i=0;i<commandPoses.Length;i++)
            {
                Rect region=i<12?new Rect(i*128,112,128,56):
                    i<17?new Rect((i-12)*64,56,64,56):new Rect((i-17)*128,0,128,56);
                commandPoses[i]=Sprite.Create(order,region,new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            }
            var sheet=Resources.Load<Texture2D>("EnvoyPair56");
            for(int i=0;i<escortFrames.Length;i++)
                escortFrames[i]=Sprite.Create(sheet,new Rect(i%4*64,sheet.height-(i/4+1)*56,64,56),
                    new Vector2(.5f,0),32,0,SpriteMeshType.FullRect);
            envoys[0]=Layer("Summons messenger",1);
            envoys[1]=Layer("Summons escort",0);
            RegisterEnvoyLight();
            recallGate=Layer("Return passage",-2);
            recallPortal=recallGate.gameObject.AddComponent<GuimunPortal>();
            recallPortal.vista=village.rite.portal.vista;
            recallPortal.PrepareRite(Resources.Load<Texture2D>("HeukgwiE/VillageHeukgwi"));
            passageVeil=Layer("Return passage near face",18);
            passageVeil.sprite=recallGate.sprite;
            var lines=Resources.Load<Texture2D>("SummonsLines");
            recallInk=Resources.Load<Texture2D>("EdictDialogue").GetPixels32();
            PrepareEdict(Layer);
            for(int i=0;i<dispatch.Length;i++)
            {
                var cue=dispatch[i];
                if(cue.end<=cue.start)continue;
                int id=i+1;
                PixelStorySequence.ScheduleSpeech(recallInk,(cue.start,cue.end,id,cue.actor),
                    UrgentLine(i),1.02f,PixelStorySequence.DefaultHold,recallWidths,recallReveal,recallKeys);
            }
            recallKeys.Sort();
            courtFade=Layer("Crossing",94);
            courtFade.sprite=jointShade.sprite;
            courtFade.transform.localScale=new Vector3(24,15,1);
            courtTitle=Layer("Court destination",95);
            courtTitle.sprite=Sprite.Create(lines,new Rect(0,40,89,16),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
        }

        void RegisterEnvoyLight()
        {
            foreach(var npc in envoys)jointLight.Add(npc,PixelStageLight.Surface.Actor);
        }

        void LightReturnPassage(float t)
        {
            float Fade(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            float open=Fade(0,.25f)*(1-Fade(19.13f,19.24f));
            float settle=Fade(1.65f,3.32f);
            float focus=Fade(7.94f,8.63f)*(1-Fade(13.87f,14.68f));
            float returnLight=Fade(15.98f,18.24f);
            float Crossing(float at)=>Fade(at-.14f,at)*(1-Fade(at,at+.29f));
            float crossing=.44f*Crossing(12.51f);
            float pulse=.022f*Sin(t*4.2f)+.012f*Sin(t*7.4f);
            // Keep the portal opaque. Dim its radiance without exposing the village through it.
            Color gate=Color.Lerp(Color.white,new Color(.46f,.39f,.55f),settle);
            gate=Color.Lerp(gate,Color.white,.68f*returnLight+.28f*crossing);
            gate*=1-.22f*focus+pulse;
            gate.a=open;
            recallGate.color=gate;
            passageVeil.transform.position=recallGate.transform.position;
            passageVeil.color=new Color(gate.r,gate.g,gate.b,open*(.22f*crossing+.74f*Fade(18.27f,18.56f)));

            Vector2 origin=recallGate.transform.position;
            Color light=Color.Lerp(new Color(1,.54f,.25f),new Color(1,.39f,.24f),settle);
            float intensity=open*Fade(.12f,.78f)*(1+pulse);
            // A broad grazing light on fabric, a shorter pool along the wet lane.
            light=Color.Lerp(light,new Color(1,.14f,.045f),Clamp01(returnLight+crossing));
            float actors=intensity*(.89f-.31f*settle+.72f*returnLight+.76f*crossing);
            float ground=intensity*(.67f-.45f*settle-.06f*focus+.62f*returnLight+.51f*crossing);
            jointLight.Sample(origin,light,14f,actors);
            if(t>=12.16f && t<19.13f)
            {
                Texture portal=recallGate.sprite.texture;
                jointLight.CrossPassage(envoys[1],portal,Fade(12.16f,12.45f));
            }
            village.rite.LightResonance(origin,light,ground,8f);
        }

        void ShowSummons()
        {
            float t=fight.endTime-SummonsStart;
            if(fight.joint.step!=JointStep.Finish || fight.endTime<EdictStart)
            {
                nextRecallKey=0;
                if(royalInk!=null)HideEdict();
                if(recallGate && recallGate.enabled)
                {
                    passageVeil.enabled=recallGate.enabled=courtFade.enabled=courtTitle.enabled=false;
                    foreach(var npc in envoys)npc.enabled=false;
                    for(int i=0;i<2;i++)training.BattleBody(i).forceRenderingOff=false;
                }
                return;
            }
            if(!recallGate)PrepareSummons();
            if(t<0)
            {
                courtFade.enabled=courtTitle.enabled=recallGate.enabled=passageVeil.enabled=false;
                foreach(var npc in envoys)npc.enabled=false;
                ShowEdict(fight.endTime-EdictStart);
                SpeakSummons(t);
                return;
            }
            HideEdict();
            float elapsed=t;
            t=Min(t,CourtCut);
            ShowGateWatch(t);
            ShowRecallOrder(t);
            int dir=fight.joint.facing;
            float Ease(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
            passageVeil.enabled=recallGate.enabled=true;
            recallGate.transform.position=new Vector3(dir*GateX,Floor+1.48f,0);
            // Stay on the intact portal track, well before the hostile breach.
            if(t<19.24f)recallPortal.SampleRite(t+Min(t,.9f)*.65f,t-40);
            for(int i=0;i<2;i++)
            {
                float arrival=i==0?.72f:1.16f, exit=i==0?16.17f:12.16f;
                float distance=i==0?2.32f:1.12f;
                float approach=Clamp01((t-arrival)/(i==0?.82f:.50f));
                float back=Clamp01((t-exit)/(i==0?.61f:.37f));
                float stride=1-(1-approach)*(1-approach)-back*(.48f+.52f*back);
                var npc=envoys[i];
                npc.enabled=stride>0;
                npc.transform.position=new Vector3(dir*Round((GateX+distance*stride)*32)/32,
                    Floor+Round(11*Ease(exit+.12f,exit+.46f))/32,0);
                npc.flipX=(t>=exit?-dir:dir)<0;
                npc.sprite=escortFrames[MessengerCel(i,t,arrival,exit)];
                float alpha=t<exit?SmoothStep(0,1,stride*3):1-SmoothStep(0,1,InverseLerp(.70f,1,back));
                npc.color=new Color(.94f,.94f,1,alpha);
            }
            LightReturnPassage(t);
            t=elapsed;
            courtFade.enabled=courtTitle.enabled=true;
            courtFade.transform.position=courtTitle.transform.position=view.transform.position+Vector3.forward*10;
            float dark=Ease(CourtCut,CourtBlack);
            courtFade.color=new Color(0,0,0,dark);
            courtTitle.transform.localScale=Vector3.one*(view.orthographicSize/5.625f*2);
            Color title=Color.Lerp(new Color(1,.62f,.31f,0),new Color(1,.86f,.64f),Ease(CourtBlack+.08f,CourtBlack+.8f));
            title.a*=1-Ease(SummonsEnd-.32f,SummonsEnd);
            courtTitle.color=title;
            SpeakSummons(t);
        }

        void SpeakSummons(float t)
        {
            int frame=RoundToInt(t*24);
            int before=nextRecallKey;
            while(nextRecallKey<recallKeys.Count && recallKeys[nextRecallKey]<=frame/24f)
                nextRecallKey++;
            for(int i=0;i<dispatch.Length;i++)
            {
                var cue=dispatch[i];
                if(cue.end<=cue.start)continue;
                if(t<cue.start || t>=cue.end)continue;
                float scale=view.orthographicSize/5.625f;
                float x=cue.actor==2?envoys[0].transform.position.x:state[cue.actor].x;
                int anchor=320+RoundToInt((x-view.transform.position.x)*32/scale);
                int top=RoundToInt(180-(Floor+56f/32-view.transform.position.y)*32/scale)-20;
                int width=recallWidths[i+1];
                int visible=recallReveal[i+1,Clamp(frame-CeilToInt(cue.start*24),0,63)];
                if(nextRecallKey>before && t-recallKeys[nextRecallKey-1]<.075f && battleSounds!=null)
                    PlaySegment(21+nextRecallKey%2,battleSounds.summonsTyping,x,.044f,.165f,.13f,1);
                Color32 color=cue.actor==2?new Color32(188,199,255,255):
                    cue.actor==0?new Color32(255,207,109,255):new Color32(89,239,221,255);
                System.Array.Clear(jointPixels,0,jointPixels.Length);
                PixelStorySequence.PaintSpeech(jointPixels,recallInk,i+1,anchor,top,t-cue.start,
                    cue.end-t,width,visible,color,UrgentLine(i),i==7);
                jointCanvas.SetPixels32(jointPixels);
                jointCanvas.Apply(false);
                jointHud.enabled=true;
                jointHud.transform.position=view.transform.position+new Vector3(-10*scale,5.625f*scale,10);
                jointHud.transform.localScale=new Vector3(scale,scale,1);
                break;
            }
        }
    }
}
