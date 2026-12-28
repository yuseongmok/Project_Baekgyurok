using System;
using Baekgyurok.Data;
using Fusion;

namespace Baekgyurok.Combat
{
    /// <summary>
    /// HallNetwork.cs와 TrainingPlayground.cs가 개인별로 복제하는 전투 스냅샷
    /// StatCalculator.cs에서 초기화하고 DamageCalculator.cs로 타격당 피해 확정
    /// </summary>
    public struct FighterState : INetworkStruct
    {
        // 개인 상태와 계산 결과

        // 현재 체력과 상한
        public float Health, MaxHealth;

        // 호신결계의 최대 체력 대비 잔량과 남은 초
        public float ShieldFraction, ShieldSeconds;

        // 최종 공격력과 방어력
        public float Attack, Defense;

        // 이동 및 공격 속도 백분율
        public float MoveSpeedPercent, AttackSpeedPercent;

        // 치명타 확률과 배율 및 쿨감 백분율
        public float CriticalChancePercent, CriticalDamagePercent, CooldownReductionPercent;

        // 장비 교체와 독립된 개인 게이지
        public float Gauge;

        // 동일한 정의를 쓰는 두 무기도 구분할 장비 식별자
        public int WeaponId, InstanceId;

        // 현재 무기의 등급
        public Grade Grade;

        // 재시뮬레이션에서 같은 치명타를 재현하는 난수 상태
        private NetworkRNG random;

        // 공격자별로 확정된 타격 순번과 누적 피해
        public int HitSequence;
        // 연출에 동일한 치명타 결과를 전달한다. 추가 난수 소비 없음.
        public NetworkBool LastCritical;

        // 연무장 측정용 누적 피해량
        public float TotalDamage;

        public bool Down => Health <= 0;


        // 스폰 및 훈련 초기화 시 개인 성장과 게이지 반영
        public static FighterState Create(GameDatabase data, TrainingLevels levels, int seed, float gauge = 0)
        {
            // 로컬 파일에서 받은 레벨을 권한 측의 데이터로 환산
            var stats = StatCalculator.Player(data, levels);
            return new FighterState
            {
                Health = stats.MaxHealth, MaxHealth = stats.MaxHealth, Attack = stats.Attack,
                Defense = stats.Defense, AttackSpeedPercent = stats.AttackSpeedPercent,
                MoveSpeedPercent = stats.MoveSpeedPercent, CriticalChancePercent = stats.CriticalChancePercent,
                CriticalDamagePercent = stats.CriticalDamagePercent, CooldownReductionPercent = stats.CooldownReductionPercent,
                Gauge = Math.Clamp(gauge, 0, 100), random = new NetworkRNG(seed)
            };
        }


        // 장착과 해제 시 개인 상태 유지
        public void Equip(GameDatabase data, int instance, int weaponId, Grade grade)
        {
            if (instance <= 0 || !data.WeaponTable.TryGet(weaponId, out var weapon) ||
                grade < weapon.InitialGrade || !data.WeaponGradeTable.TryGet(grade, out _))
                throw new ArgumentException("무기 인스턴스 또는 등급 오류");

            InstanceId = instance;
            WeaponId = weaponId;
            Grade = grade;
        }


        // 드롭 시 소유 정보만 제거
        public void Unequip()
        {
            InstanceId = WeaponId = 0;
            Grade = default;
        }


        // GDD-008 보물 이상 및 충전 완료 시 한 번만 소비
        public bool TrySpendUltimate(GameDatabase data)
        {
            if (Down || WeaponId == 0 || !data.WeaponGradeTable[Grade].UltimateUnlocked ||
                Gauge < data.CombatRuleTable[1].UltimateCostPercent) return false;

            Gauge = 0;
            return true;
        }


        // 판정이 유효한 타격에서만 호출하며 피해 증가와 충전량은 기술별로 전달
        public float ResolveHit(float coefficientPercent, float defense, float chargePercent,
            float increasePercent = 0, float extraCriticalPoints = 0)
        {
            if (Down) return 0;

            // 치명타 판정과 단일 타격 피해
            bool critical = Roll(CriticalChancePercent + extraCriticalPoints);
            LastCritical = critical;

            // 피해는 정수화하지 않고 게이지와 별도로 누적
            float damage = DamageCalculator.Hit(Attack, coefficientPercent, defense, increasePercent,
                critical ? CriticalDamagePercent : 100f);
            TotalDamage += damage;
            HitSequence++;
            Gauge = Math.Clamp(Gauge + chargePercent, 0f, 100f);
            return damage;
        }


        // 확률 판정은 공격자별로 복원 가능한 난수 상태 사용
        internal bool Roll(float chancePercent) =>
            random.NextSingleExclusive() * 100f < StatCalculator.Chance(chancePercent);


        // 호신결계의 남은 시간과 잔량을 같은 틱에 만료
        public void AdvanceShield(float seconds)
        {
            ShieldSeconds = Math.Max(0, ShieldSeconds - seconds);
            if (ShieldSeconds == 0) ShieldFraction = 0;
        }


        // 방어 처리 후 보호막 잔량을 우선 소모
        public float AbsorbShield(float damage, float maxHealth)
        {
            if (ShieldSeconds <= 0 || maxHealth <= 0 || damage <= 0) return damage;

            // 보호막이 피해보다 작으면 남은 양을 체력에 전달
            float blocked = Math.Min(damage, ShieldFraction * maxHealth);
            ShieldFraction = Math.Max(0, ShieldFraction - blocked / maxHealth);
            if (ShieldFraction < 0.000001f) ShieldSeconds = ShieldFraction = 0;

            return damage - blocked;
        }


        // 방어 배율 적용이 끝난 피해를 보호막과 체력에 한 번만 반영
        public void TakeDamage(float damage)
        {
            if (!Down && damage > 0 && float.IsFinite(damage))
                Health = Math.Max(0f, Health - AbsorbShield(damage, MaxHealth));
        }
    }
}
