using Fusion;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// VillageBattle.cs의 무기 동작과 HitFeedback.cs의 확정된 접촉을 각각 한 번 재생한다.
    /// 원음의 시작 위치와 길이는 초 단위이며 파일 자체는 수정하지 않는다.
    /// </summary>
    public sealed partial class TrainingPlayground
    {
        // 헛스윙도 전달하기 위한 동작 시작 기록. 명중은 별도의 HitCue가 담당한다.
        public struct SwingCue : INetworkStruct
        {
            public float time, x;
            public int move;
        }

        // 현세 마을에서만 참조하는 기존 음원.
        [System.Serializable]
        sealed class BattleSounds
        {
            public AudioClip slash, third, draw, steel, thunder, wind;
            public AudioClip thrust, thrustTwo, thrustThree, rush, flame;
            public AudioClip hit, growl, jump, dash;
            public AudioClip rake, slamRise, slam, clawWave, barrage;
            public AudioClip summonsBell, passageOpen, march, summonsTyping, passageTravel;
        }

        [SerializeField] BattleSounds battleSounds;
        [SerializeField,Range(0,1)] float partnerVolume=.55f;

        // 소스는 공격마다 만들지 않고 공격자별로 분리한다.
        struct Voice
        {
            public AudioSource source;
            public double start;
            public float volume, duration;
        }

        readonly Voice[] voices=new Voice[23];
        readonly float[] lastLeap=new float[2], lastEvade=new float[2];
        readonly float[] lastSwing=new float[2], lastContact=new float[2];
        float lastGrowl, lastMagic;
        readonly int[] heardCast=new int[2],heardJoint=new int[2];

        void MixCast(SpellCast cast)
        {
            int i=cast.owner;
            if(cast.serial==0){heardCast[i]=heardJoint[i]=0;return;}
            bool joint=cast.reaction!=ResonanceId.None;
            if(heardCast[i]!=cast.serial)
            {
                heardCast[i]=cast.serial;
                bool wind=cast.id==SpellId.Vortex;
                if(!joint && !cast.ended && cast.age<.25f)
                    PlaySegment(14+i,wind?battleSounds.dash:battleSounds.steel,cast.x,
                        0,.34f,.29f,wind?.84f:1.32f,i);
            }
            if(!joint || heardJoint[i]==cast.serial)return;
            heardJoint[i]=cast.serial;
            if(cast.age>.25f)return;
            bool fire=cast.reaction==ResonanceId.FireVortex;
            PlaySegment(14+i,fire?battleSounds.rush:battleSounds.draw,cast.x,
                .08f,.61f,.48f,fire?.86f:1.14f);
        }
        bool bossPreparing, clawSound;
        int guardCue;


        // 컷신 중 디코딩을 준비해 첫 타격이 늦어지지 않게 한다.
        void PrepareCombatAudio()
        {
            var s=battleSounds;
            if(s==null)return;
            foreach(var clip in new[]{s.wind,s.thunder,s.slash,s.third,s.draw,s.steel,s.thrust,s.thrustTwo,
                s.thrustThree,s.rush,s.flame,s.hit,s.growl,s.jump,s.dash,
                s.rake,s.slamRise,s.slam,s.clawWave,s.barrage,s.summonsTyping,s.passageTravel})
                if(clip && clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
            for(int i=0;i<voices.Length;i++)
            {
                var source=runtimeRoot.gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                source.spatialBlend=0;
                source.dopplerLevel=0;
                voices[i]=new Voice{source=source};
            }
        }


        // 화면 중심에서의 위치로 좌우를 정하고, 조작 캐릭터와 멀어지면 감쇠한다.
        void PlaySegment(int slot,AudioClip clip,float x,float offset,float length,float gain,float pitch,int owner=-1)
        {
            // 지연된 스냅샷은 현재 동작까지 진행된 지점에서 시작해 피격보다 뒤늦게 휘두르지 않는다.
            if(slot<2)
            {
                float elapsed=Max(0,fight.time-lastSwing[slot])*pitch;
                offset+=elapsed;
                length-=elapsed;
            }
            if(!clip || length<.025f || offset>=clip.length || clip.loadState!=AudioDataLoadState.Loaded)return;
            ref var voice=ref voices[slot];
            var source=voice.source;
            source.Stop();
            source.clip=clip;
            source.pitch=pitch;
            source.panStereo=Clamp((x-view.transform.position.x)/(view.orthographicSize*view.aspect),-1,1)*.68f;
            if(slot<4)owner=slot%2;
            if(owner>=0 && owner!=selected)gain*=partnerVolume;
            voice.volume=gain*Lerp(1,.64f,InverseLerp(1,13,Abs(state[selected].x-x)));
            voice.duration=Min(length,clip.length-offset)/pitch;
            voice.start=AudioSettings.dspTime;
            source.volume=voice.volume;
            source.timeSamples=RoundToInt(offset*clip.frequency);
            source.Play();
            source.SetScheduledEndTime(voice.start+voice.duration);
        }


        // 무기 소리의 주된 파형이 공격 동작 중간에 오도록 앞 무음을 건너뛴다.
        void PlaySwing(int i,SwingCue cue)
        {
            if(cue.time<=lastSwing[i])return;
            lastSwing[i]=cue.time;
            if(i==1 && (fight.joint.step==JointStep.Rush || fight.joint.step==JointStep.Impact))return;
            if(fight.time-cue.time>.26f)return;
            var s=battleSounds;
            float x=cue.x;
            if(i==0)
            {
                switch(cue.move)
                {
                    case 0: PlaySegment(i,s.slash,x,.105f,.25f,.64f,1.06f);break;
                    case 1: PlaySegment(i,s.slash,x,.123f,.27f,.68f,.94f);break;
                    case 2: PlaySegment(i,s.third,x,.43f,.39f,.38f,.96f);break;
                    case 3: PlaySegment(i,s.slash,x,.112f,.29f,.68f,1.11f);break;
                    case 4: PlaySegment(i,s.draw,x,.108f,.62f,.36f,1.03f);break;
                }
            }
            else
            {
                switch(cue.move)
                {
                    case 0: PlaySegment(i,s.thrust,x,.13f,.38f,.34f,1.03f);break;
                    case 1: PlaySegment(i,s.thrustTwo,x,.068f,.34f,.15f,1.06f);break;
                    case 2: PlaySegment(i,s.thrustThree,x,.125f,.43f,.33f,.98f);break;
                    case 3: PlaySegment(i,s.thrust,x,.13f,.36f,.35f,1.12f);break;
                    case 4: PlaySegment(i,s.rush,x,.06f,.63f,.28f,1);break;
                }
            }
        }


        // 동시 명중은 속성음을 모두 살리되 몸체 충격음은 한 번만 남긴다.
        bool NewContact(int i,HitCue cue)
        {
            if(cue.weight==HitWeight.None || cue.time<=lastContact[i])return false;
            lastContact[i]=cue.time;
            return fight.time-cue.time<.16f;
        }


        // 각 클라이언트에서 승인된 이동만 한 번 재생한다.
        void PlayMovement(int i,in Survivor actor)
        {
            var leap=actor.leap;
            if(leap.time>lastLeap[i])
            {
                lastLeap[i]=leap.time;
                if(fight.time-leap.time<.16f)
                    PlaySegment(7+i,battleSounds.jump,leap.x,.335f,.32f,.96f,leap.move==2?1.15f:1,i);
            }
            var evade=actor.evade;
            if(evade.time<=lastEvade[i])return;
            lastEvade[i]=evade.time;
            if(fight.time-evade.time>=.16f)return;
            if(lastSwing[i]<evade.time && voices[i].duration>0)
                voices[i].duration=Min(voices[i].duration,(float)(AudioSettings.dspTime-voices[i].start)+.055f);
            PlaySegment(9+i,battleSounds.dash,evade.x,.505f,.375f,.235f,1.14f,i);
        }


        // 공격과 같은 시계를 사용한다. 늦게 도착한 프레임은 지난 음원 구간을 건너뛴다.
        void PlayBossCue(int slot,AudioClip clip,float elapsed,float offset,float length,float gain,float pitch)
        {
            float skip=Max(0,elapsed)*pitch;
            PlaySegment(slot,clip,fight.x,offset+skip,length-skip,gain,pitch);
        }

        void MixHeukgwi()
        {
            var s=battleSounds;
            if(fight.joint.step!=JointStep.Assault)guardCue=0;
            else
            {
                float t=fight.joint.age;
                int cue=t>=GuardBreak?3:t>=GuardContact?2:t>=.16f?1:0;
                if(cue>guardCue)
                {
                    guardCue=cue;
                    if(cue==1)PlayBossCue(12,s.rake,t-.16f,.08f,.67f,.46f,1);
                    if(cue==2)PlayBossCue(13,s.steel,t-GuardContact,.02f,.52f,.66f,.94f);
                    if(cue==3)PlaySegment(12,s.slam,state[0].x,.47f,.82f,.42f,.87f);
                }
            }
            bool slam=fight.pattern==HeukgwiMove.Slam;
            bool volley=fight.pattern==HeukgwiMove.Barrage;
            bool live=fight.joint.step==JointStep.None && fight.result==0 && fight.phase>=0;
            bool prepare=live && (slam || volley) && fight.phase<.55f;
            if(prepare && !bossPreparing)
            {
                if(slam)PlayBossCue(11,s.slamRise,fight.phase,.20f,1.23f,.45f,1.04f);
                else PlayBossCue(11,s.barrage,fight.phase,.28f,HeukgwiTiming.RoarRest,.43f,1);
            }
            bossPreparing=prepare;

            float age=HeukgwiTiming.Age(fight);
            bool rake=fight.pattern==HeukgwiMove.Rake;
            bool last=HeukgwiTiming.Finale(fight);
            int shot=HeukgwiTiming.BarrageShot(fight);
            float pitch=shot switch {1=>1.12f,2=>1.24f,3=>.86f,_=>1};
            // 할퀴기와 참격은 강한 파형을 발동에 맞추고 내려찍기는 착지 순간 첫 타음을 낸다.
            float lead=slam?0:rake?.33f:.30f/pitch;
            float elapsed=age+lead;
            bool playing=live && elapsed>=0 && age<.20f;
            if(playing && !clawSound)
            {
                if(slam)
                {
                    // 첫 접촉은 짧고 선명하게, 뒤쪽의 강한 구간은 낮은 잔향으로 겹친다.
                    PlayBossCue(12,s.slam,elapsed,.018f,.24f,.25f,1.09f);
                    PlayBossCue(13,s.slam,elapsed,.48f,.98f,.13f,.81f);
                }
                else if(rake)PlayBossCue(12,s.rake,elapsed,.10f,1.35f,.49f,1);
                else
                {
                    PlayBossCue(12,s.clawWave,elapsed,.08f,volley && !last?.65f:1.24f,
                        last?.61f:volley?.55f:.52f,pitch);
                    // 양손 발사 때만 낮은 할퀴기 소리를 겹쳐 두 원음의 강세를 발사 시각에 맞춘다.
                    if(last)PlayBossCue(13,s.rake,elapsed,.43f-lead*.78f,.96f,.28f,.78f);
                }
            }
            clawSound=playing;
        }

        // 전투 시각은 중복 방지에, 오디오 시각은 짧은 잔향의 감쇠에 사용한다.
        JointStep audibleStep;
        int heardBeats;

        // Sample confirmed phases, not local button presses. Skip stale events on late snapshots.
        void MixResonance()
        {
            var step=fight.joint.step;
            if(step!=audibleStep)
            {
                audibleStep=step;
                heardBeats=0;
            }
            float t=step==JointStep.Finish?fight.endTime:fight.joint.age;
            var s=battleSounds;
            float x=fight.x;
            int dir=fight.joint.facing;
            void Cue(int bit,int channel,float at,AudioClip clip,float origin,float start,float length,float level,float pitch,int owner=-1)
            {
                float late=t-at;
                if(late<0 || (heardBeats & (1<<bit))!=0)return;
                heardBeats|=1<<bit;
                if(late>.19f)return;
                float skip=late*pitch;
                PlaySegment(16+channel,clip,origin,start+skip,length-skip,level,pitch,owner);
            }
            switch(step)
            {
                case JointStep.Rally:
                    Cue(0,0,.07f,s.growl,x,2.46f,1.76f,.39f,.9f);
                    break;
                case JointStep.Brief:
                    Cue(0,0,4.56f,s.slamRise,x,.16f,1.9f,.32f,.79f);
                    Cue(1,0,15.25f,s.wind,x,.04f,.78f,.58f,.65f);
                    break;
                case JointStep.Advance:
                    Cue(0,0,.01f,s.dash,state[0].x,.5f,.44f,.27f,1,0);
                    Cue(1,1,.06f,s.dash,state[1].x,.51f,.44f,.23f,1.12f,1);
                    Cue(2,2,.04f,s.rake,x,.08f,.71f,.35f,.83f);
                    break;
                case JointStep.Blade:
                    Cue(0,0,0,s.thunder,fight.secondSpell.x,.23f,.7f,.54f,1.13f,1);
                    break;
                case JointStep.Cut:
                    Cue(0,1,.06f,s.draw,state[0].x,.06f,.6f,.37f,1.13f,0);
                    break;
                case JointStep.Lightning:
                    float stone=fight.secondSpell.x;
                    Cue(0,0,0,s.thunder,stone,.46f,.52f,.91f,.89f);
                    Cue(1,1,.04f,s.steel,stone-3.4f*dir,.12f,.62f,.58f,1.16f);
                    Cue(2,2,.11f,s.steel,stone+3.4f*dir,.16f,.59f,.52f,.94f);
                    Cue(3,3,.25f,s.thunder,x,.35f,.63f,.31f,1.22f);
                    Cue(4,4,.48f,s.thunder,x,.44f,.5f,.23f,.83f);
                    break;
                case JointStep.Stunned:
                    Cue(0,0,KneeContact,s.slam,x,.5f,.49f,.16f,.9f);
                    break;
                case JointStep.Travel:
                    Cue(0,0,.27f,s.wind,state[0].x,.17f,.97f,.87f,1.07f,0);
                    Cue(1,1,.76f,s.wind,state[0].x+1.2f*dir,.08f,1.1f,.71f,.78f);
                    Cue(2,2,1.67f,s.wind,x,.04f,1.12f,.62f,.71f);
                    break;
                case JointStep.Rush:
                    Cue(0,0,0,s.rush,state[1].x,.13f,.63f,.55f,1.12f,1);
                    break;
                case JointStep.Impact:
                    Cue(0,1,0,s.flame,x,.26f,.61f,.74f,.78f);
                    break;
                case JointStep.Burn:
                    Cue(0,2,0,s.rush,x,.45f,1.18f,.46f,.75f);
                    for(int i=0;i<4;i++)
                        Cue(1+i,3+i%2,.18f+i*1.08f,s.wind,x+(i%2==0?-1.6f:1.6f),.03f,1.05f,.65f,.69f+.04f*i);
                    int pulse=fight.firstSpell.pulses;
                    if(pulse>0 && pulse<=9)
                    {
                        float strike=t-VortexHitAge(fight.firstSpell);
                        // Shared pulse index selects a fixed accent even after a delayed snapshot.
                        var accent=pulse switch
                        {
                            1 => (s.flame,.19f,.36f,.39f,1.12f,-.7f),
                            2 => (s.rush, .61f,.22f,.25f,1.18f,1.4f),
                            3 => (s.flame,.28f,.49f,.52f,.86f,.25f),
                            4 => (s.wind, .12f,.36f,.57f,1.23f,-1.6f),
                            5 => (s.flame,.23f,.31f,.46f,1.04f,.8f),
                            6 => (s.slam, .48f,.42f,.31f,1.12f,-.2f),
                            7 => (s.rush, .14f,.28f,.32f,.97f,-1.1f),
                            8 => (s.flame,.31f,.27f,.4f,1.19f,1.2f),
                            _ => (s.flame,.21f,.46f,.56f,.78f,0f)
                        };
                        var (clip,offset,length,level,pitch,side)=accent;
                        Cue(5+pulse,pulse%2,strike,clip,x+side*dir,offset,length,level,pitch);
                    }
                    Cue(15,2,3.42f,s.growl,x,2.61f,.92f,.28f,.83f);
                    break;
                case JointStep.Finish:
                    Cue(0,0,SealBreakDelay,s.slam,x,.47f,1.44f,.52f,.81f);
                    Cue(1,1,SealBreakDelay,s.flame,x,.23f,.72f,.72f,.65f);
                    Cue(2,2,SealBreakDelay+.07f,s.wind,x-4*dir,.13f,1.12f,.83f,.77f);
                    Cue(3,3,SealBreakDelay+.14f,s.wind,x+4*dir,.15f,1.09f,.76f,.67f);
                    float passage=GateX*dir;
                    // The decree is heard by both reapers. Keep its tolls centred on the listener.
                    float sky=view.transform.position.x;
                    // Wall-clock times include the extended reading holds in EdictBeat.
                    Cue(18,0,EdictStart+1.36f,s.slam,sky,.47f,1.49f,.49f,.53f);
                    Cue(19,1,EdictStart+.68f,s.wind,sky,.16f,1.84f,.19f,.58f);
                    Cue(20,2,EdictStart+3.12f,s.summonsBell,sky,0,4.28f,.37f,.75f);
                    Cue(21,0,EdictStart+3.12f,s.slam,sky,.46f,.92f,.19f,.65f);
                    Cue(22,1,EdictStart+9.12f,s.wind,sky,.18f,1.74f,.21f,.68f);
                    Cue(23,3,EdictStart+EdictOrderHit,s.summonsBell,sky,0,3.86f,.46f,.68f);
                    Cue(24,0,EdictStart+EdictOrderHit,s.slam,sky,.44f,1.4f,.37f,.59f);
                    Cue(25,1,EdictStart+19.83f,s.wind,sky,.09f,1.65f,.28f,.62f);
                    Cue(26,2,EdictStart+EdictReturnHit,s.summonsBell,sky,0,3.62f,.51f,.60f);
                    Cue(27,0,EdictStart+EdictReturnHit,s.slam,sky,.44f,1.44f,.49f,.55f);
                    Cue(28,4,EdictStart+EdictRelease,s.passageTravel,sky,.12f,1.87f,.26f,.65f);
                    Cue(29,3,EdictStart+EdictRelease,s.slam,sky,.47f,1.36f,.34f,.48f);
                    Cue(4,0,SummonsStart,s.passageOpen,passage,0,2.18f,.46f,1.16f);
                    Cue(5,1,SummonsStart+.4f,s.summonsBell,passage,0,4.9f,.23f,.91f);
                    Cue(6,2,SummonsStart+.72f,s.march,passage,.12f,1.14f,.49f,1.23f);
                    Cue(7,3,SummonsStart+1.16f,s.dash,passage,0,.33f,.16f,.83f);
                    Cue(8,1,SummonsStart+8.46f,s.summonsBell,passage,0,4.9f,.36f,.96f);
                    Cue(9,2,SummonsStart+12.16f,s.dash,passage,0,.33f,.15f,.91f);
                    Cue(13,4,SummonsStart+12.34f,s.passageTravel,passage,.1f,.62f,.17f,1.16f);
                    break;
            }
        }


        void MixCombatAudio()
        {
            if(battleSounds==null)return;
            if(fight.bladeSwing.time==0 && fight.spearSwing.time==0 && fight.magic.time==0 &&
                fight.first.leap.time==0 && fight.second.leap.time==0 &&
                fight.first.evade.time==0 && fight.second.evade.time==0 &&
                (lastSwing[0]>0 || lastSwing[1]>0 || lastMagic>0 || lastLeap[0]>0 || lastLeap[1]>0 ||
                    lastEvade[0]>0 || lastEvade[1]>0))StopCombatAudio();
            MixHeukgwi();
            PlayMovement(0,fight.first);
            PlayMovement(1,fight.second);
            PlaySwing(0,fight.bladeSwing);
            PlaySwing(1,fight.spearSwing);
            MixResonance();
            if(fight.joint.step==JointStep.None)
            {
                MixCast(fight.firstSpell);
                MixCast(fight.secondSpell);
            }

            var s=battleSounds;
            bool blade=NewContact(0,fight.blade);
            bool spear=NewContact(1,fight.spear);
            bool together=Abs(fight.blade.time-fight.spear.time)<.09f;
            float mix=together?.72f:1;
            if(blade)PlaySegment(2,s.steel,fight.blade.point.x,.23f,.32f,.55f*mix,1.07f);
            if(spear)PlaySegment(3,s.flame,fight.spear.point.x,.29f,.4f,.25f*mix,1.08f);

            // 공명 시네마틱에서는 전용 음원과 공통 피격음만 겹친다.
            bool finale=fight.joint.step==JointStep.Finish;
            bool held=finale && fight.endTime<SealBreakDelay;
            bool magic=!held && fight.magic.weight>=HitWeight.Skill && fight.magic.time>lastMagic &&
                fight.time-fight.magic.time<.16f;
            if(magic)
            {
                lastMagic=fight.magic.time;
                if(fight.joint.step==JointStep.None)
                    PlaySegment(6,fight.magic.element==Baekgyurok.Data.Element.전기?s.steel:s.flame,fight.magic.point.x,.235f,.51f,.27f,.88f,fight.magic.weight==HitWeight.Resonance?-1:1);
            }
            if(blade || spear || magic)
            {
                var cue=blade && (!spear || fight.blade.weight>=fight.spear.weight)?fight.blade:fight.spear;
                if(magic && (!blade && !spear || fight.magic.weight>cue.weight))cue=fight.magic;
                bool strong=cue.weight>=HitWeight.Heavy;
                if(voices[4].duration==0 || AudioSettings.dspTime-voices[4].start>.08)
                    PlaySegment(4,s.hit,cue.point.x,.067f,.22f,strong?.86f:.68f,strong?.81f:.94f);
                if(strong && fight.joint.step!=JointStep.Rally && (cue.time-lastGrowl>1.25f || cue.weight==HitWeight.Finish))
                {
                    lastGrowl=cue.time;
                    PlaySegment(5,s.growl,fight.x,2.76f,.39f,.22f,1.15f);
                }
            }

            // 짧은 꼬리를 페이드아웃하고 겹치는 소스의 합산 레벨을 제한한다.
            double now=AudioSettings.dspTime;
            int active=0;
            for(int i=0;i<voices.Length;i++)
                if(now-voices[i].start<voices[i].duration)active++;
            float headroom=active>2?Sqrt(2f/active):1;
            if(fight.joint.step==JointStep.Burn)headroom*=FinaleBedGain;
            if(held)headroom=0;
            for(int i=0;i<voices.Length;i++)
            {
                ref var voice=ref voices[i];
                if(voice.duration<=0)continue;
                float left=voice.duration-(float)(now-voice.start);
                voice.source.volume=voice.volume*headroom*SmoothStep(0,1,left/Min(.11f,voice.duration*.4f));
                if(left<=0)voice.duration=0;
            }
        }


        // 장면을 떠나거나 다시 도전할 때 이전 타격의 잔향을 지운다.
        void StopCombatAudio()
        {
            for(int i=0;i<voices.Length;i++)
            {
                if(voices[i].source)voices[i].source.Stop();
                voices[i].duration=0;
            }
            audibleStep=JointStep.None;
            heardBeats=0;
            bossPreparing=clawSound=false;
            lastLeap[0]=lastLeap[1]=lastEvade[0]=lastEvade[1]=0;
            lastSwing[0]=lastSwing[1]=lastContact[0]=lastContact[1]=lastGrowl=lastMagic=0;
        }
    }
}
