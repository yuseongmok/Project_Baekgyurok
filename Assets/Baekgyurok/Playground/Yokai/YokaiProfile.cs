using Baekgyurok.Data;
using UnityEngine;

namespace Baekgyurok.Playground
{
    /// <summary>
    /// GDD-013 요괴 한 종의 공통 원본
    /// GameDatabase.cs에서 등급과 능력치를 조회하고 YokaiActor.cs에 이동과 기술 목록 제공
    /// </summary>
    [CreateAssetMenu(menuName = "Baekgyurok/Yokai Profile")]
    public sealed class YokaiProfile : ScriptableObject
    {
        // 원본 연결

        // Monster.csv의 ID, 표시명과 등급의 단일 출처
        [SerializeField] internal int monsterId;

        // 단일 그림 또는 시트가 비어 있을 때 사용할 기본 자세
        [SerializeField] internal Sprite body;

        // 사자탈 전용 두 번째 장단의 부서진 탈
        [SerializeField] internal Sprite secondPhase;

        // 기본 모습과 별도로 제공하는 망자병의 환도 애니메이터
        [SerializeField] internal RuntimeAnimatorController swordController;

        // 비어 있는 동작은 기본 그림과 이동 연출로 표시
        [SerializeField] internal Sprite[] idle, walk, chase, hit, death;

        // 반복 동작의 초당 프레임 수
        [SerializeField, Min(1)] internal int idleRate = 6, walkRate = 10, chaseRate = 12;

        // 투명 여백 보정 (픽셀), 배회와 추격 중 뜨는 높이 (유닛)
        [SerializeField] internal int bottomPadding;

        // 공격 준비 중 바닥 범위 표시만 숨김
        [SerializeField] internal bool hideRangeWarning;
        [SerializeField, Min(0)] internal float hover;

        // 아래 수치는 전투 테스트용 초기값, 이동 거리 단위는 유닛

        // 배회 반경과 정지 시간 범위 (초)
        [SerializeField, Min(1)] internal float roamRange = 2.5f;
        [SerializeField] internal Vector2 restSeconds = new Vector2(1, 2.5f);

        // 걷기와 추격 속도 (유닛/초)
        [SerializeField, Min(.01f)] internal float walkSpeed = .9375f, chaseSpeed = 3;

        // 전방 감지, 후방 감지, 추격 해제 거리
        [SerializeField, Min(0)] internal float sightRange = 3.5f, backRange = 1.8f, loseRange = 6.5f;

        // 추격 정지 거리와 원거리형의 후퇴 시작 거리
        [SerializeField, Min(0)] internal float stopRange = 1.2f, retreatRange;

        // 첫 발견 대기와 행동 종료 후 공통 대기 (초)
        [SerializeField, Min(0)] internal float noticeSeconds = .35f, attackInterval = 1.2f;
        // 공격과 스킬 종료 후 추격 전에 대기 동작을 한 번 재생
        [SerializeField] internal bool idleAfterAttack;

        // 야차처럼 같은 등급 내에서도 경직에 강한 경우의 추가 보정
        [SerializeField, Range(0, 1)] internal float staggerScale = 1;

        // 공격과 스킬은 실행 가능한 순서대로 순환
        [SerializeField] internal YokaiMove[] moves;


        // 잘못된 등급이나 다른 종의 패턴을 활성화 전에 차단
        public Monster Resolve(GameDatabase data)
        {
            // 사자탈의 연계와 구조 판정은 Sajatal.cs에서 직접 진행
            if (monsterId == SajatalState.Id && body && secondPhase)
            {
                var boss = data.MonsterTable[monsterId];
                if (boss.Rank != Rank.지역보스 || !boss.PhaseThresholdPercent.Value.HasValue)
                    throw new System.InvalidOperationException("사자탈 페이즈 설정 확인 필요");
                for (int id = 7027; id <= 7033; id++)
                    if (data.MonsterAttackTable[id].MonsterId != monsterId)
                        throw new System.InvalidOperationException($"사자탈 기술 확인 필요 {id}");
                return boss;
            }

            if (!data.MonsterTable.TryGet(monsterId, out var monster) ||
                monster.Rank is not (Rank.일반 or Rank.정예 or Rank.상급) ||
                !body || moves == null || moves.Length == 0)
                throw new System.InvalidOperationException($"요괴 원본 확인 필요 {name}");

            // 사거리와 동작 구성 검증, 사망 및 피격 시트는 선택 사항
            bool basic = false, skill = false;
            foreach (var move in moves)
            {
                if (move == null || !data.MonsterAttackTable.TryGet(move.patternId, out var row) ||
                    row.MonsterId != monsterId || move.range <= move.minRange || move.Duration <= 0 ||
                    move.hits < 1 || move.active <= 0 || move.reach <= 0)
                    throw new System.InvalidOperationException($"요괴 기술 연결 확인 필요 {name} / {move?.patternId}");

                if (move.skill) skill = true;
                else basic = true;
            }

            if (!basic || !skill) throw new System.InvalidOperationException($"기본 공격 또는 스킬 누락 {name}");
            return monster;
        }
    }


    // 직렬화된 기존 기술과 새 기술의 번호 충돌 방지
    internal enum Delivery
    {
        Melee = 0, Slash = 1, Lunge = 2, Bolt = 3, Homing = 4, Wave = 5,
        Blast = 6, Rally = 7, Drop = 8
    }


    /// <summary>
    /// MonsterAttack.csv의 한 패턴을 YokaiAttack.cs가 재생할 수 있는 단위로 구성
    /// 망자병의 두 동작은 MangjabyeongMotion.cs의 기존 프레임을 판정에도 사용
    /// </summary>
    [System.Serializable]
    internal sealed class YokaiMove
    {
        // 패턴 선택

        // 같은 원본 행동의 기본 공격과 스킬은 ID 공유 가능
        [SerializeField] internal int patternId;

        // 스킬 표시와 판정 방식
        [SerializeField] internal bool skill;
        [SerializeField] internal Delivery delivery;

        // GDD-006 상급 패턴별 원거리 대상 우선 여부
        [SerializeField] internal bool farthest;

        // 근거리 기술과 전진 기술을 나누는 최소 거리 (유닛)
        [SerializeField, Min(0)] internal float minRange;

        // 시전 가능 거리 (유닛)
        [SerializeField, Min(.1f)] internal float range = 1.8f;

        // 동작과 타격

        // 선딜, 타격 한 회의 유효 시간, 타격 시작 간격, 후딜 (초)
        [SerializeField, Min(0)] internal float windup = .5f, recovery = .4f;
        [SerializeField, Min(.05f)] internal float active = .15f, interval = .3f;

        // 한 시전의 연타 수
        [SerializeField, Min(1)] internal int hits = 1;

        // 판정 거리와 높이 (유닛), 이동형 판정은 진행 거리
        [SerializeField, Min(.01f)] internal float reach = 1.8f, height = 1.6f;

        // 전진과 착지 후 후퇴 거리, 준비 중 도약 높이 (유닛)
        [SerializeField, Min(0)] internal float advance, retreat, jump;

        // 강화형은 이동속도와 함께 공격력 또는 공격속도를 강화
        [SerializeField] internal bool haste;

        // 양방향 공격 여부
        [SerializeField] internal bool bilateral;

        // 명중 시 공포 부여 또는 실타래 안에서 이동 제한
        [SerializeField] internal bool fear, snare;

        // 공격별 단발 그림, 없으면 기본 자세와 예고 연출 사용
        [SerializeField] internal Sprite[] frames;

        // 첫 타격부터 재생할 선택 효과 (초당 25장)
        [SerializeField] internal Sprite[] effectFrames;

        // 유효 구간이 겹치지 않는 타격 시작 간격 (초)
        internal float Period => Mathf.Max(interval, active);

        // 단발 동작의 총 시간 (초)
        internal float Duration => delivery switch
        {
            Delivery.Slash => MangjabyeongMotion.Seconds(MangjabyeongMotion.SlashTicks),
            Delivery.Lunge => MangjabyeongMotion.Seconds(MangjabyeongMotion.LungeTicks),
            _ => windup + (hits - 1) * Period + active + recovery
        };
    }
}
