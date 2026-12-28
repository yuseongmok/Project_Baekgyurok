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
            public AudioClip slash, third, draw, steel;
            public AudioClip thrust, thrustTwo, thrustThree, rush, flame;
            public AudioClip hit, growl, jump, dash;
            public AudioClip rake, slamRise, slam, clawWave, barrage;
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

        readonly Voice[] voices=new Voice[14];
        readonly float[] lastLeap=new float[2], lastEvade=new float[2];
        readonly float[] lastSwing=new float[2], lastContact=new float[2];
        float lastGrowl, lastMagic;
        bool bossPreparing, clawSound;


        // 컷신 중 디코딩을 준비해 첫 타격이 늦어지지 않게 한다.
        void PrepareCombatAudio()
        {
            var s=battleSounds;
            if(s==null)return;
            foreach(var clip in new[]{s.slash,s.third,s.draw,s.steel,s.thrust,s.thrustTwo,
                s.thrustThree,s.rush,s.flame,s.hit,s.growl,s.jump,s.dash,
                s.rake,s.slamRise,s.slam,s.clawWave,s.barrage})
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
            bool slam=fight.pattern==HeukgwiMove.Slam;
            bool volley=fight.pattern==HeukgwiMove.Barrage;
            bool live=fight.result==0 && fight.phase>=0;
            bool prepare=live && (slam || volley) && fight.phase<.55f;
            if(prepare && !bossPreparing)
            {
                if(slam)PlayBossCue(11,s.slamRise,fight.phase,.20f,1.23f,.45f,1.04f);
                else PlayBossCue(11,s.barrage,fight.phase,.28f,2.65f,.43f,1);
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

            var s=battleSounds;
            bool blade=NewContact(0,fight.blade);
            bool spear=NewContact(1,fight.spear);
            bool together=Abs(fight.blade.time-fight.spear.time)<.09f;
            float mix=together?.72f:1;
            if(blade)PlaySegment(2,s.steel,fight.blade.point.x,.23f,.32f,.55f*mix,1.07f);
            if(spear)PlaySegment(3,s.flame,fight.spear.point.x,.29f,.4f,.25f*mix,1.08f);

            // 회오리의 반복 피해는 제외하고 공명 폭발과 화염돌진만 강조한다.
            bool magic=fight.magic.weight>=HitWeight.Skill && fight.magic.time>lastMagic &&
                fight.time-fight.magic.time<.16f;
            if(magic)
            {
                lastMagic=fight.magic.time;
                PlaySegment(6,s.flame,fight.magic.point.x,.235f,.51f,.27f,.88f,fight.magic.weight==HitWeight.Resonance?-1:1);
            }
            if(blade || spear || magic)
            {
                var cue=blade && (!spear || fight.blade.weight>=fight.spear.weight)?fight.blade:fight.spear;
                if(magic && (!blade && !spear || fight.magic.weight>cue.weight))cue=fight.magic;
                bool strong=cue.weight>=HitWeight.Heavy;
                if(voices[4].duration==0 || AudioSettings.dspTime-voices[4].start>.08)
                    PlaySegment(4,s.hit,cue.point.x,.067f,.22f,strong?.86f:.68f,strong?.81f:.94f);
                if(strong && (cue.time-lastGrowl>1.25f || cue.weight==HitWeight.Finish))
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
            bossPreparing=clawSound=false;
            lastLeap[0]=lastLeap[1]=lastEvade[0]=lastEvade[1]=0;
            lastSwing[0]=lastSwing[1]=lastContact[0]=lastContact[1]=lastGrowl=lastMagic=0;
        }
    }
}
