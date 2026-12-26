using System;
using UnityEngine;

namespace Baekgyurok.Data
{
    // GDD-006·007 기획 용어와 CSV 열거값

    public enum Grade
    {
        희귀 = 1,
        명품 = 2,
        보물 = 3,
        국보 = 4
    }

    public enum Family
    {
        도검 = 1,
        둔기 = 2,
        창 = 3,
        활 = 4,
        부적 = 5,
        암기 = 6
    }

    public enum Element
    {
        검기 = 1,
        냉기 = 2,
        화염 = 3,
        전기 = 4,
        바람 = 5,
        독기 = 6
    }

    public enum Slot
    {
        S = 1,
        F = 2,
        P = 3
    }

    public enum Rank
    {
        일반 = 1,
        정예 = 2,
        상급 = 3,
        지역보스 = 4
    }

    public enum EffectKind
    {
        피해율 = 1,
        추가검기 = 2,
        피해증가율 = 3,
        화상가능 = 4,
        초당피해율 = 5,
        빙결제압증가율 = 6,
        전이피해율 = 7,
        발동타수 = 8,
        사거리증가와밀어내기 = 9,
        넉백증가율 = 10,
        방어감소량 = 11,
        파갑적용 = 12,
        평타피해증가율 = 13,
        최대중첩 = 14,
        최종피해율 = 15,
        장판초당피해율 = 16,
        이속증가율 = 17,
        확정치명 = 18,
        초기화초 = 19,
        지속피해율 = 20,
        보호막비율 = 21,
        동료보호막 = 22,
        쿨감초 = 23,
        평타공속증가율 = 24,
        스킬로발동 = 25,
        치확증가포인트 = 26,
        혼란확정 = 27,
        치피증가포인트 = 28,
        최대차지피해율 = 29,
        차지초 = 30,
        화상확정 = 31,
        폭발피해율 = 32,
        공명피해증가율 = 33,
        표식초 = 34,
        상태이상제거 = 35,
        초당회복율 = 36,
        직접피해감소율 = 37,
        적공격감소율 = 38,
        상태지속감소율 = 39,
        추가감소포인트 = 40,
        충전증가율 = 41,
        충전포인트 = 42,
        출혈확정 = 43
    }

    /// <summary>
    /// GDD-012 사자 수련의 레벨별 누적 효과
    /// CombatCsv.cs가 읽은 수련별 열을 StatCalculator.cs에 제공
    /// </summary>
    [Serializable]
    public sealed class TrainingBonus : ICombatRow<int>
    {
        // 누적 수련량

        // 수련 레벨
        [field: SerializeField] public int Key { get; private set; }

        // 무예의 기본 공격력 증가율
        [field: SerializeField] public float AttackPercent { get; private set; }

        // 체력의 최대 체력 증가율
        [field: SerializeField] public float HealthPercent { get; private set; }

        // 호신의 방어력 가산값
        [field: SerializeField] public float Defense { get; private set; }

        // 경공의 공격 및 이동 속도 증가율
        [field: SerializeField] public float SpeedPercent { get; private set; }

        // 영력의 쿨타임 감소 증가분 (%p)
        [field: SerializeField] public float CooldownPoints { get; private set; }

        // 집중의 치명타 확률 증가분 (%p)
        [field: SerializeField] public float CriticalPoints { get; private set; }


        // 레벨별 최종 누적 수치 보관
        public TrainingBonus(int level, float attack, float health, float defense, float speed, float cooldown, float critical)
        {
            Key = level;
            AttackPercent = attack;
            HealthPercent = health;
            Defense = defense;
            SpeedPercent = speed;
            CooldownPoints = cooldown;
            CriticalPoints = critical;
        }
    }

    // 행 식별 및 미정 수치

    public interface ICombatRow<TKey>
    {
        TKey Key { get; }
    }

    [Serializable]
    public struct OptionalNumber
    {
        // 빈칸과 명시적인 0 구별
        [field: SerializeField] public bool HasValue { get; private set; }

        // 원본 수치
        [SerializeField] private float number;

        public float? Value => HasValue ? number : null;


        // CSV에서 수치가 지정된 경우만 생성
        public OptionalNumber(float value)
        {
            HasValue = true;
            number = value;
        }
    }

    /// <summary>
    /// GDD-006 플레이어 기본 능력치
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class PlayerStat : ICombatRow<int>
    {
        // 원본 데이터

        // 공용 능력치 ID
        [field: SerializeField] public int Id { get; private set; }

        // 최대 체력
        [field: SerializeField] public float MaxHealth { get; private set; }

        // 통합 공격력
        [field: SerializeField] public float Attack { get; private set; }

        // 방어력
        [field: SerializeField] public float Defense { get; private set; }

        // 공격 속도 (%)
        [field: SerializeField] public float AttackSpeedPercent { get; private set; }

        // 이동 속도 (%)
        [field: SerializeField] public float MoveSpeedPercent { get; private set; }

        // 치명타 확률 (%)
        [field: SerializeField] public float CriticalChancePercent { get; private set; }

        // 치명타 피해 (%)
        [field: SerializeField] public float CriticalDamagePercent { get; private set; }

        // 재사용 대기시간 감소 (%)
        [field: SerializeField] public float CooldownReductionPercent { get; private set; }

        public int Key => Id;


        // CSV 한 행의 기본값 저장
        public PlayerStat(
            int id,
            float maxHealth,
            float attack,
            float defense,
            float attackSpeedPercent,
            float moveSpeedPercent,
            float criticalChancePercent,
            float criticalDamagePercent,
            float cooldownReductionPercent)
        {
            Id = id;
            MaxHealth = maxHealth;
            Attack = attack;
            Defense = defense;
            AttackSpeedPercent = attackSpeedPercent;
            MoveSpeedPercent = moveSpeedPercent;
            CriticalChancePercent = criticalChancePercent;
            CriticalDamagePercent = criticalDamagePercent;
            CooldownReductionPercent = cooldownReductionPercent;
        }
    }

    /// <summary>
    /// GDD-007 등급별 성능 및 궁극기 해금
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class WeaponGrade : ICombatRow<Grade>
    {
        // 원본 데이터

        // 현재 등급
        [field: SerializeField] public Grade Grade { get; private set; }

        // 평타 피해 배율 (%)
        [field: SerializeField] public float BasicDamagePercent { get; private set; }

        // 궁극기 해금
        [field: SerializeField] public bool UltimateUnlocked { get; private set; }

        public Grade Key => Grade;


        // CSV 한 행의 기본값 저장
        public WeaponGrade(
            Grade grade,
            float basicDamagePercent,
            bool ultimateUnlocked)
        {
            Grade = grade;
            BasicDamagePercent = basicDamagePercent;
            UltimateUnlocked = ultimateUnlocked;
        }
    }

    /// <summary>
    /// GDD-007 계열별 기본 공격 및 공중 공격
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class WeaponAttack : ICombatRow<Family>
    {
        // 원본 데이터

        // 기본 모션 계열
        [field: SerializeField] public Family Family { get; private set; }

        // 지상 공격
        [field: SerializeField] public string Ground { get; private set; }

        // 순서별 지상 피해 계수 (%)
        [SerializeField] private float[] coefficientsPercent;

        public ReadOnlySpan<float> CoefficientsPercent => coefficientsPercent;

        // 전체 주기 (초)
        [field: SerializeField] public float PeriodSeconds { get; private set; }

        // 공중 공격
        [field: SerializeField] public string Air { get; private set; }

        // 공중 피해 계수 (%)
        [field: SerializeField] public OptionalNumber AirCoefficientPercent { get; private set; }

        public Family Key => Family;


        // CSV 한 행의 기본값 저장
        public WeaponAttack(
            Family family,
            string ground,
            float[] coefficientsPercent,
            float periodSeconds,
            string air,
            OptionalNumber airCoefficientPercent)
        {
            Family = family;
            Ground = ground;
            this.coefficientsPercent = (float[])coefficientsPercent.Clone();
            PeriodSeconds = periodSeconds;
            Air = air;
            AirCoefficientPercent = airCoefficientPercent;
        }
    }

    /// <summary>
    /// GDD-006 속성 및 상태이상
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class ElementStatus : ICombatRow<Element>
    {
        // 원본 데이터

        // 공격 속성
        [field: SerializeField] public Element Element { get; private set; }

        // 대응 상태이상
        [field: SerializeField] public string Status { get; private set; }

        // 기본 지속시간 (초)
        [field: SerializeField] public float DurationSeconds { get; private set; }

        // 초당 피해 계수 (%)
        [field: SerializeField] public float DamagePerSecondPercent { get; private set; }

        // 피격 치명타 확률 증가 (%p)
        [field: SerializeField] public float CriticalChancePoints { get; private set; }

        // 이동과 공격 속도 감소 (%)
        [field: SerializeField] public float SlowPercent { get; private set; }

        // 받는 피해 증가 (%)
        [field: SerializeField] public float DamageTakenPercent { get; private set; }

        public Element Key => Element;


        // CSV 한 행의 기본값 저장
        public ElementStatus(
            Element element,
            string status,
            float durationSeconds,
            float damagePerSecondPercent,
            float criticalChancePoints,
            float slowPercent,
            float damageTakenPercent)
        {
            Element = element;
            Status = status;
            DurationSeconds = durationSeconds;
            DamagePerSecondPercent = damagePerSecondPercent;
            CriticalChancePoints = criticalChancePoints;
            SlowPercent = slowPercent;
            DamageTakenPercent = damageTakenPercent;
        }
    }

    /// <summary>
    /// GDD-007 무기 정의
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class Weapon : ICombatRow<int>
    {
        // 원본 데이터

        // 무기 ID
        [field: SerializeField] public int Id { get; private set; }

        // 무기명
        [field: SerializeField] public string Name { get; private set; }

        // 기본 공격 계열
        [field: SerializeField] public Family Family { get; private set; }

        // 고정 속성
        [field: SerializeField] public Element Element { get; private set; }

        // 최초 등급
        [field: SerializeField] public Grade InitialGrade { get; private set; }

        // 고유 스킬 ID
        [field: SerializeField] public int SkillId { get; private set; }

        // 궁극기 ID
        [field: SerializeField] public int UltimateId { get; private set; }

        // 패시브 ID
        [field: SerializeField] public int PassiveId { get; private set; }

        public int Key => Id;


        // CSV 한 행의 기본값 저장
        public Weapon(
            int id,
            string name,
            Family family,
            Element element,
            Grade initialGrade,
            int skillId,
            int ultimateId,
            int passiveId)
        {
            Id = id;
            Name = name;
            Family = family;
            Element = element;
            InitialGrade = initialGrade;
            SkillId = skillId;
            UltimateId = ultimateId;
            PassiveId = passiveId;
        }
    }

    /// <summary>
    /// GDD-007 무기 고유 기술
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class Skill : ICombatRow<int>
    {
        // 원본 데이터

        // 기술 ID
        [field: SerializeField] public int Id { get; private set; }

        // 기술명
        [field: SerializeField] public string Name { get; private set; }

        // 기술 구분
        [field: SerializeField] public Slot Slot { get; private set; }

        // 기본 재사용 대기시간 (초)
        [field: SerializeField] public OptionalNumber CooldownSeconds { get; private set; }

        // 기술 동작과 발동 조건
        [field: SerializeField] public string Behavior { get; private set; }

        public int Key => Id;


        // CSV 한 행의 기본값 저장
        public Skill(
            int id,
            string name,
            Slot slot,
            OptionalNumber cooldownSeconds,
            string behavior)
        {
            Id = id;
            Name = name;
            Slot = slot;
            CooldownSeconds = cooldownSeconds;
            Behavior = behavior;
        }
    }

    /// <summary>
    /// GDD-007 등급별 기술 효과
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class SkillEffect : ICombatRow<(int, Grade, EffectKind)>
    {
        // 원본 데이터

        // 기술 ID
        [field: SerializeField] public int SkillId { get; private set; }

        // 현재 등급
        [field: SerializeField] public Grade Grade { get; private set; }

        // 효과 종류와 단위
        [field: SerializeField] public EffectKind Kind { get; private set; }

        // 효과별 수치
        [field: SerializeField] public OptionalNumber Value { get; private set; }

        // 타격이나 발사 수
        [field: SerializeField] public OptionalNumber Count { get; private set; }

        // 효과 지속시간 (초)
        [field: SerializeField] public OptionalNumber DurationSeconds { get; private set; }

        // 효과 간격 (초)
        [field: SerializeField] public OptionalNumber IntervalSeconds { get; private set; }

        // 부가 조건
        [field: SerializeField] public string Note { get; private set; }

        public (int, Grade, EffectKind) Key => (SkillId, Grade, Kind);


        // CSV 한 행의 기본값 저장
        public SkillEffect(
            int skillId,
            Grade grade,
            EffectKind kind,
            OptionalNumber value,
            OptionalNumber count,
            OptionalNumber durationSeconds,
            OptionalNumber intervalSeconds,
            string note)
        {
            SkillId = skillId;
            Grade = grade;
            Kind = kind;
            Value = value;
            Count = count;
            DurationSeconds = durationSeconds;
            IntervalSeconds = intervalSeconds;
            Note = note;
        }
    }

    /// <summary>
    /// GDD-007 고유 개조 참조
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class UniqueMod : ICombatRow<int>
    {
        // 원본 데이터

        // 개조 ID
        [field: SerializeField] public int Id { get; private set; }

        // 무기 ID
        [field: SerializeField] public int WeaponId { get; private set; }

        // 기획서 명칭
        [field: SerializeField] public string Name { get; private set; }

        // 효과와 검토 사항
        [field: SerializeField] public string Description { get; private set; }

        public int Key => Id;


        // CSV 한 행의 기본값 저장
        public UniqueMod(
            int id,
            int weaponId,
            string name,
            string description)
        {
            Id = id;
            WeaponId = weaponId;
            Name = name;
            Description = description;
        }
    }

    /// <summary>
    /// GDD-006 요괴 등급별 기본 능력치
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class MonsterGrade : ICombatRow<Rank>
    {
        // 원본 데이터

        // 요괴 등급
        [field: SerializeField] public Rank Rank { get; private set; }

        // 기준 체력
        [field: SerializeField] public float MaxHealth { get; private set; }

        // 기준 공격력
        [field: SerializeField] public float Attack { get; private set; }

        // 기준 방어력
        [field: SerializeField] public float Defense { get; private set; }

        public Rank Key => Rank;


        // CSV 한 행의 기본값 저장
        public MonsterGrade(
            Rank rank,
            float maxHealth,
            float attack,
            float defense)
        {
            Rank = rank;
            MaxHealth = maxHealth;
            Attack = attack;
            Defense = defense;
        }
    }

    /// <summary>
    /// GDD-006 지역별 난이도 상승
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class RegionScale : ICombatRow<int>
    {
        // 원본 데이터

        // 지역 번호
        [field: SerializeField] public int Region { get; private set; }

        // 체력 배율 (%)
        [field: SerializeField] public float HealthPercent { get; private set; }

        // 공격력 배율 (%)
        [field: SerializeField] public float AttackPercent { get; private set; }

        public int Key => Region;


        // CSV 한 행의 기본값 저장
        public RegionScale(
            int region,
            float healthPercent,
            float attackPercent)
        {
            Region = region;
            HealthPercent = healthPercent;
            AttackPercent = attackPercent;
        }
    }

    /// <summary>
    /// GDD-013 전야제 요괴 및 GDD-002 지역 보스
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class Monster : ICombatRow<int>
    {
        // 원본 데이터

        // 요괴 ID
        [field: SerializeField] public int Id { get; private set; }

        // 요괴명
        [field: SerializeField] public string Name { get; private set; }

        // 지역 번호
        [field: SerializeField] public int Region { get; private set; }

        // 기준 등급
        [field: SerializeField] public Rank Rank { get; private set; }

        // 방별 종류 상한
        [field: SerializeField] public OptionalNumber RoomLimit { get; private set; }

        // 개별 체력
        [field: SerializeField] public OptionalNumber HealthOverride { get; private set; }

        // 개별 공격력
        [field: SerializeField] public OptionalNumber AttackOverride { get; private set; }

        // 개별 방어력
        [field: SerializeField] public OptionalNumber DefenseOverride { get; private set; }

        // 페이즈 전환 체력 비율 (%)
        [field: SerializeField] public OptionalNumber PhaseThresholdPercent { get; private set; }

        public int Key => Id;


        // CSV 한 행의 기본값 저장
        public Monster(
            int id,
            string name,
            int region,
            Rank rank,
            OptionalNumber roomLimit,
            OptionalNumber healthOverride,
            OptionalNumber attackOverride,
            OptionalNumber defenseOverride,
            OptionalNumber phaseThresholdPercent)
        {
            Id = id;
            Name = name;
            Region = region;
            Rank = rank;
            RoomLimit = roomLimit;
            HealthOverride = healthOverride;
            AttackOverride = attackOverride;
            DefenseOverride = defenseOverride;
            PhaseThresholdPercent = phaseThresholdPercent;
        }
    }

    /// <summary>
    /// GDD-013 전투 패턴 및 GDD-002 임시 패턴
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class MonsterAttack : ICombatRow<int>
    {
        // 원본 데이터

        // 패턴 ID
        [field: SerializeField] public int Id { get; private set; }

        // 요괴 ID
        [field: SerializeField] public int MonsterId { get; private set; }

        // 패턴명
        [field: SerializeField] public string Name { get; private set; }

        // 임시 패턴
        [field: SerializeField] public bool Draft { get; private set; }

        // 전조
        [field: SerializeField] public string Warning { get; private set; }

        // 기본 행동
        [field: SerializeField] public string Behavior { get; private set; }

        // 두 번째 페이즈 행동
        [field: SerializeField] public string PhaseTwo { get; private set; }

        // 피해 계수 (%)
        [field: SerializeField] public OptionalNumber CoefficientPercent { get; private set; }

        // 재사용 대기시간 (초)
        [field: SerializeField] public OptionalNumber CooldownSeconds { get; private set; }

        public int Key => Id;


        // CSV 한 행의 기본값 저장
        public MonsterAttack(
            int id,
            int monsterId,
            string name,
            bool draft,
            string warning,
            string behavior,
            string phaseTwo,
            OptionalNumber coefficientPercent,
            OptionalNumber cooldownSeconds)
        {
            Id = id;
            MonsterId = monsterId;
            Name = name;
            Draft = draft;
            Warning = warning;
            Behavior = behavior;
            PhaseTwo = phaseTwo;
            CoefficientPercent = coefficientPercent;
            CooldownSeconds = cooldownSeconds;
        }
    }

    /// <summary>
    /// GDD-006·008 기본 확률과 궁극기 충전 초기값
    /// CombatCsv.cs에서 읽은 값을 GameDatabase.cs에 읽기 전용으로 제공
    /// </summary>
    [Serializable]
    public sealed class CombatRule : ICombatRow<int>
    {
        // 원본 데이터

        // 공통 규칙 ID
        [field: SerializeField] public int Id { get; private set; }

        // 평타 상태이상 확률 (%)
        [field: SerializeField] public float BasicStatusPercent { get; private set; }

        // 스킬 상태이상 확률 (%)
        [field: SerializeField] public float SkillStatusPercent { get; private set; }

        // 요술 상태이상 확률 (%)
        [field: SerializeField] public float SpellStatusPercent { get; private set; }

        // 궁극기 상태이상 확률 (%)
        [field: SerializeField] public float UltimateStatusPercent { get; private set; }

        // 평타 충전 (%)
        [field: SerializeField] public float BasicChargePercent { get; private set; }

        // 스킬 충전 (%)
        [field: SerializeField] public float SkillChargePercent { get; private set; }

        // 요술 충전 (%)
        [field: SerializeField] public float SpellChargePercent { get; private set; }

        // 일반 처치 충전 (%)
        [field: SerializeField] public float NormalKillChargePercent { get; private set; }

        // 정예 처치 충전 (%)
        [field: SerializeField] public float EliteKillChargePercent { get; private set; }

        // 공명 개인별 충전 (%)
        [field: SerializeField] public float ResonanceChargePercent { get; private set; }

        // 궁극기 소모 (%)
        [field: SerializeField] public float UltimateCostPercent { get; private set; }

        public int Key => Id;


        // CSV 한 행의 기본값 저장
        public CombatRule(
            int id,
            float basicStatusPercent,
            float skillStatusPercent,
            float spellStatusPercent,
            float ultimateStatusPercent,
            float basicChargePercent,
            float skillChargePercent,
            float spellChargePercent,
            float normalKillChargePercent,
            float eliteKillChargePercent,
            float resonanceChargePercent,
            float ultimateCostPercent)
        {
            Id = id;
            BasicStatusPercent = basicStatusPercent;
            SkillStatusPercent = skillStatusPercent;
            SpellStatusPercent = spellStatusPercent;
            UltimateStatusPercent = ultimateStatusPercent;
            BasicChargePercent = basicChargePercent;
            SkillChargePercent = skillChargePercent;
            SpellChargePercent = spellChargePercent;
            NormalKillChargePercent = normalKillChargePercent;
            EliteKillChargePercent = eliteKillChargePercent;
            ResonanceChargePercent = resonanceChargePercent;
            UltimateCostPercent = ultimateCostPercent;
        }
    }
}
